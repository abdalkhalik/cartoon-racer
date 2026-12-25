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
        static readonly Dictionary<int, Material> RealWaterMaterials = new Dictionary<int, Material>();
        static readonly List<Pose> _realLanternPoses = new List<Pose>(16);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            RealWaterMaterials.Clear();
            _realLanternPoses.Clear();
        }

        static Material GetRealWaterMaterial(int waterKind)
        {
            // Keep calm flat inland ponds, brooks and bayou pools free of ocean wave bounce.
            Shader.SetGlobalVector("_CRWave0", Vector4.zero);
            Shader.SetGlobalVector("_CRWave1", Vector4.zero);
            Shader.SetGlobalVector("_CRWave2", Vector4.zero);
            Shader.SetGlobalVector("_CRWave3", Vector4.zero);

            Material cached;
            if (RealWaterMaterials.TryGetValue(waterKind, out cached) && cached != null)
                return cached;

            Material template = Resources.Load<Material>("CRMats/CR_Water");
            Material m;
            if (template != null)
            {
                m = new Material(template);
            }
            else
            {
                Shader sh = Shader.Find("CartoonRacer/Water");
                if (sh == null)
                {
                    Color fb = waterKind == 2 ? new Color(0.14f, 0.12f, 0.08f)
                        : (waterKind == 1 ? new Color(0.14f, 0.30f, 0.30f) : new Color(0.16f, 0.34f, 0.28f));
                    return MatFactory.Solid(fb, smoothness: 0.86f, metallic: 0.08f);
                }
                m = new Material(sh);
            }

            m.enableInstancing = true;
            if (m.HasProperty("_RealWater"))
                m.SetFloat("_RealWater", WaterSkyDecorator.RealRipples);
            if (m.HasProperty("_RippleNormalMap"))
                m.SetTexture("_RippleNormalMap", FXTextures.WaterRippleNormal);

            if (waterKind == 0)
            {
                // Sunny Meadow duck pond: mossy green-slate pond water mirroring May sky.
                m.name = "CR_Water_RealMeadowPond";
                m.SetColor("_ShallowColor", new Color(0.25f, 0.33f, 0.21f));
                m.SetColor("_DeepColor", new Color(0.08f, 0.16f, 0.13f));
                m.SetColor("_AccentColor", new Color(0.14f, 0.21f, 0.13f));
                m.SetColor("_SkyTintColor", new Color(0.66f, 0.77f, 0.84f));
                m.SetColor("_FoamColor", new Color(0.76f, 0.78f, 0.70f));
                m.SetColor("_SunGlintColor", new Color(1.00f, 0.94f, 0.78f));
                m.SetFloat("_WaveAmp", 0f);
                m.SetFloat("_RippleScale", 0.095f);
                m.SetFloat("_RippleStrength", 0.20f);
                m.SetColor("_BankMirror", new Color(0.21f, 0.27f, 0.13f, 0.17f));
                m.SetVector("_RippleSpeedA", new Vector4(0.014f, 0.008f, 0f, 0f));
                m.SetVector("_RippleSpeedB", new Vector4(-0.010f, 0.012f, 0f, 0f));
                m.SetFloat("_FresnelPower", 3.8f);
                m.SetFloat("_FresnelStrength", 0.86f);
                m.SetFloat("_GlintPower", 70f);
                m.SetFloat("_GlintIntensity", 0.82f);
                m.SetFloat("_FoamScale", 0.16f);
                m.SetFloat("_FoamSpeed", 0.14f);
                m.SetFloat("_FoamStrength", 0.12f);
            }
            else if (waterKind == 1)
            {
                // Pine Hollow forest stream: cool tannin woodland brook with brisk ripples.
                m.name = "CR_Water_RealForestStream";
                m.SetColor("_ShallowColor", new Color(0.24f, 0.29f, 0.22f));
                m.SetColor("_DeepColor", new Color(0.07f, 0.14f, 0.15f));
                m.SetColor("_AccentColor", new Color(0.15f, 0.18f, 0.12f));
                m.SetColor("_SkyTintColor", new Color(0.65f, 0.72f, 0.70f));
                m.SetColor("_FoamColor", new Color(0.84f, 0.87f, 0.83f));
                m.SetColor("_SunGlintColor", new Color(0.95f, 0.93f, 0.80f));
                m.SetFloat("_WaveAmp", 0f);
                m.SetFloat("_RippleScale", 0.135f);
                m.SetFloat("_RippleStrength", 0.36f);
                m.SetColor("_BankMirror", new Color(0.13f, 0.18f, 0.10f, 0.30f));
                m.SetVector("_RippleSpeedA", new Vector4(0.032f, 0.018f, 0f, 0f));
                m.SetVector("_RippleSpeedB", new Vector4(-0.018f, 0.036f, 0f, 0f));
                m.SetFloat("_FresnelPower", 3.6f);
                m.SetFloat("_FresnelStrength", 0.80f);
                m.SetFloat("_GlintPower", 64f);
                m.SetFloat("_GlintIntensity", 0.70f);
                m.SetFloat("_FoamScale", 0.20f);
                m.SetFloat("_FoamSpeed", 0.26f);
                m.SetFloat("_FoamStrength", 0.28f);
            }
            else
            {
                // Croc Creek swamp water: dark murky peat-brown bayou mirroring humid mist.
                m.name = "CR_Water_RealSwamp";
                m.SetColor("_ShallowColor", new Color(0.25f, 0.21f, 0.13f));
                m.SetColor("_DeepColor", new Color(0.11f, 0.09f, 0.05f));
                m.SetColor("_AccentColor", new Color(0.18f, 0.15f, 0.09f));
                m.SetColor("_SkyTintColor", new Color(0.62f, 0.67f, 0.61f));
                m.SetColor("_FoamColor", new Color(0.46f, 0.49f, 0.34f));
                m.SetColor("_SunGlintColor", new Color(0.88f, 0.85f, 0.70f));
                m.SetFloat("_WaveAmp", 0f);
                m.SetFloat("_RippleScale", 0.068f);
                m.SetFloat("_RippleStrength", 0.20f);
                m.SetColor("_BankMirror", new Color(0.19f, 0.21f, 0.13f, 0.15f));
                m.SetVector("_RippleSpeedA", new Vector4(0.008f, 0.005f, 0f, 0f));
                m.SetVector("_RippleSpeedB", new Vector4(-0.006f, 0.009f, 0f, 0f));
                m.SetFloat("_FresnelPower", 3.5f);
                m.SetFloat("_FresnelStrength", 0.78f);
                m.SetFloat("_GlintPower", 48f);
                m.SetFloat("_GlintIntensity", 0.52f);
                m.SetFloat("_FoamScale", 0.14f);
                m.SetFloat("_FoamSpeed", 0.08f);
                m.SetFloat("_FoamStrength", 0.16f);
            }

            RealWaterMaterials[waterKind] = m;
            return m;
        }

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

            // ---- 9B. Real-look English country lane details & verge scatter (no colliders, own RNG) ----
            if (SceneryMeshBuilder.BakeSurfaces)
                PlaceMeadowRealDetails(root, shadowTr, detailTr, mat, def, half, centers, rights, field, ponds, lane, placed, layoutSeed);

            // ---- 10. Horizon ring & static batching ----
            SceneryHorizon.Build(root, def, field, mat);
            if (shadowTr.childCount > 0) RealGround.Combine(shadowRoot);
            if (detailTr.childCount > 0) RealGround.Combine(detailRoot);
        }

        static void BuildMeadowWalls(Transform sceneryRoot, Transform shadowTr, Transform detailTr,
                                     Material mat, float half, List<Vector3> centers, List<Vector3> rights,
                                     TrackField field, int worldSeed)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
            {
                BuildMeadowWallsReal(sceneryRoot, shadowTr, mat, half, centers, rights, field, worldSeed);
                return;
            }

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

            bool real = SceneryMeshBuilder.BakeSurfaces;
            Material waterMat = real
                ? GetRealWaterMaterial(0)
                : MatFactory.Solid(new Color(0.18f, 0.47f, 0.56f), smoothness: 0.86f, metallic: 0.08f);

            for (int pIdx = 0; pIdx < ponds.Count; pIdx++)
            {
                var pond = ponds[pIdx];
                Mesh waterMesh = GreenWorldMeshes.BuildPondWaterMesh(pond, worldSeed + pIdx * 97);
                var wGo = Build.MeshObject("DuckPond_" + pIdx, root, waterMesh, waterMat, addCollider: false);
                wGo.isStatic = true;
                var wMr = wGo.GetComponent<MeshRenderer>();
                if (wMr != null)
                {
                    wMr.shadowCastingMode = ShadowCastingMode.Off;
                    if (real) wMr.receiveShadows = true;
                }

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
                nearBaker.Add(segMesh, p, rot, new Vector3(1.0f, yScale, 1.0f), normalUpBias: 0.35f, fit: GroundFit.Drape);
            else if (!SceneryMeshBuilder.BakeSurfaces)
                farBaker.Add(segMesh, p, rot, new Vector3(1.08f, yScale * 1.05f, 1.0f), normalUpBias: 0.35f);
            else if (dist <= 104f && (hashKey & 1) == 0)
                farBaker.Add(segMesh, p, rot, new Vector3(1.08f, yScale * 1.05f, 1.85f), normalUpBias: 0.35f, fit: GroundFit.Drape);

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
                    float yaw = Random.Range(0f, 360f);
                    Mesh hTree = (SceneryMeshBuilder.BakeSurfaces && dist > 78f)
                        ? FoliageMeshes.MeadowFarBroadleaf(hashKey % 3)
                        : FoliageMeshes.BroadleafTree(sp, hashKey % 3);
                    var tGo = PlaceSceneryMesh("Trunk", shadowTr, hTree,
                        mat, tp, Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: true);
                    AddSimpleCapsuleCollider(tGo, new Vector3(0f, 2.2f, 0f), 0.48f, 4.4f);
                    placed.Add(new PlacedFootprint(tp.x, tp.z, 3.8f * sc));
                }
                else
                {
                    float yaw = Random.Range(0f, 360f);
                    float sc = Random.Range(1.05f, 1.38f);
                    if (!SceneryMeshBuilder.BakeSurfaces || (dist <= 104f && (hashKey & 1) == 0))
                    {
                        farBaker.Add(FoliageMeshes.MeadowFarBroadleaf(hashKey % 3), tp,
                            Quaternion.Euler(0f, yaw, 0f), Vector3.one * (SceneryMeshBuilder.BakeSurfaces ? sc * 1.15f : sc), normalUpBias: 0.35f,
                            fit: GroundFit.Root);
                    }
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
                int tVar = Random.Range(0, 3);
                float tYaw = Random.Range(0f, 360f);
                Mesh treeMesh;
                if (SceneryMeshBuilder.BakeSurfaces)
                {
                    float gDist, gBaseY;
                    int gWp;
                    field.QueryTrack(p.x, p.z, out gDist, out gBaseY, out gWp);
                    treeMesh = gDist > 78f
                        ? FoliageMeshes.MeadowFarBroadleaf(tVar)
                        : FoliageMeshes.BroadleafTree(sp, tVar);
                }
                else
                {
                    treeMesh = FoliageMeshes.BroadleafTree(sp, tVar);
                }
                var go = PlaceSceneryMesh("Trunk", shadowTr, treeMesh,
                    mat, p, Quaternion.Euler(0f, tYaw, 0f), Vector3.one * sc, castShadows: true);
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
                    int bVar = (b == 0) ? Random.Range(0, 3) : Random.Range(0, 4);
                    float bYaw = Random.Range(0f, 360f);
                    float bSc = Random.Range(0.95f, 1.45f);
                    if (SceneryMeshBuilder.BakeSurfaces)
                    {
                        float bDist, bBaseY;
                        int bWp;
                        field.QueryTrack(bp.x, bp.z, out bDist, out bBaseY, out bWp);
                        if (bDist > 78f) continue;
                    }
                    Mesh bush = (b == 0) ? FoliageMeshes.FloweringBush(bVar) : FoliageMeshes.GreenBush(bVar);
                    PlaceSceneryMesh("Bush", shadowTr, bush, mat, bp,
                        Quaternion.Euler(0f, bYaw, 0f), Vector3.one * bSc, true);
                }
            }
        }

        static void PlaceMeadowFlowerMeadows(Transform chunkTr, Material mat, float half, TrackField field,
                                             List<GreenWorldLayout.PondSite> ponds, GreenWorldLayout.MeadowLanePath lane,
                                             List<PlacedFootprint> placed, int layoutSeed)
        {
            // In real-look mode, natural 3-8 m grouped patches in PlaceMeadowRealDetails replace single evenly spread flowers.
            if (SceneryMeshBuilder.BakeSurfaces) return;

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
                        int flVar = Random.Range(0, 4);
                        float flYaw = Random.Range(0f, 360f);
                        float flSc = Random.Range(0.95f, 1.48f);
                        if (!SceneryMeshBuilder.BakeSurfaces)
                        {
                            PlaceSceneryMesh("Wildflower", detailTr, FoliageMeshes.WildflowerClump(flVar), mat,
                                fp, Quaternion.Euler(0f, flYaw, 0f), Vector3.one * flSc, false);
                        }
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
                    float yaw = Random.Range(0f, 360f);
                    bool emit = true;
                    if (SceneryMeshBuilder.BakeSurfaces && dist > 80f)
                    {
                        emit = dist <= 125f ? (((i + k) & 1) == 0) : (((i + k) % 3) == 0);
                        sc *= 1.22f;
                    }
                    if (emit)
                    {
                        farBaker.Add(FoliageMeshes.MeadowFarBroadleaf(variant), p,
                            Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, normalUpBias: 0.35f, fit: GroundFit.Root);
                    }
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
            _realLanternPoses.Clear();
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

            // ---- 7B. Real-look Pine Hollow log piles, porch lanterns & woodland verge scatter ----
            if (SceneryMeshBuilder.BakeSurfaces)
                PlaceForestRealDetails(root, shadowTr, mat, def, half, centers, rights, field, stream, cabinCenters, placed, layoutSeed);

            // ---- 8. Serrated evergreen horizon ring & static batching ----
            SceneryHorizon.Build(root, def, field, mat);
            if (shadowTr.childCount > 0) RealGround.Combine(shadowRoot);
            if (detailTr.childCount > 0) RealGround.Combine(detailRoot);
        }

        static void BuildForestLogWalls(Transform sceneryRoot, Transform shadowTr, Material mat,
                                        float half, List<Vector3> centers, List<Vector3> rights,
                                        TrackField field, int worldSeed)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
            {
                BuildForestLogWallsReal(sceneryRoot, shadowTr, mat, half, centers, rights, field, worldSeed);
                return;
            }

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
                bool real = SceneryMeshBuilder.BakeSurfaces;
                Material waterMat = real
                    ? GetRealWaterMaterial(1)
                    : MatFactory.Solid(new Color(0.14f, 0.38f, 0.44f), smoothness: 0.88f, metallic: 0.10f);
                var sGo = Build.MeshObject("ForestStream", root, streamMesh, waterMat, addCollider: false);
                sGo.isStatic = true;
                var mr = sGo.GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    if (real) mr.receiveShadows = true;
                }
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

                float cabScale = Random.Range(0.95f, 1.10f);
                var cabGo = PlaceSceneryMesh("ChocolateRock", shadowTr, GreenWorldMeshes.LogCabin(k & 1), mat,
                    pos, rot, Vector3.one * cabScale, true);
                AddSimpleBoxCollider(cabGo, new Vector3(0f, 3.0f, 0f), new Vector3(9.0f, 6.0f, 7.8f));
                placed.Add(new PlacedFootprint(pos.x, pos.z, 8.5f));
                cabinCenters.Add(pos);
                if (SceneryMeshBuilder.BakeSurfaces)
                {
                    float zDoor = ((k & 1) == 0 ? 4.15f : 5.35f);
                    _realLanternPoses.Add(new Pose(pos + (cFwd * zDoor + cRight * 1.18f + Vector3.up * 2.55f) * cabScale, rot));
                }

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
                            int mVar = Random.Range(0, 3);
                            float mYaw = Random.Range(0f, 360f);
                            float mSc = Random.Range(1.0f, 1.50f);
                            Mesh mMesh = SceneryMeshBuilder.BakeSurfaces
                                ? GreenWorldMeshes.ForestMushroomCluster(mVar)
                                : FoliageMeshes.MushroomCluster(mVar);
                            float effSc = SceneryMeshBuilder.BakeSurfaces ? (mSc * 0.80f) : mSc;
                            PlaceSceneryMesh("Mushrooms", detailTr, mMesh, mat,
                                mp, Quaternion.Euler(0f, mYaw, 0f), Vector3.one * effSc, false);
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
                        nearCanopyBaker.Add(treeMesh, p, rot, Vector3.one * sc, normalUpBias: 0.34f, fit: GroundFit.Root);
                    else
                        midCanopyBaker.Add(treeMesh, p, rot, Vector3.one * sc, normalUpBias: 0.34f, fit: GroundFit.Root);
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
                    if (SceneryMeshBuilder.BakeSurfaces && dist > 135f && ((hx + hz) % 3 == 0)) continue;

                    Vector3 p = new Vector3(jx, field.SampleVisualY(jx, jz), jz);
                    float rKind = SceneryNoise.Hash(hx, hz, layoutSeed + 307);
                    float rScale = SceneryNoise.Hash(hx, hz, layoutSeed + 349);
                    bool conifer = rKind < 0.74f;
                    Mesh farMesh = FoliageMeshes.ForestFarTree(conifer, ModHash(hx * 7 + hz * 17, 3));
                    float sc = (1.32f + rScale * 0.56f) * (SceneryMeshBuilder.BakeSurfaces && dist > 135f ? 1.14f : 1.0f);
                    float yaw = SceneryNoise.Hash(hx, hz, layoutSeed + 383) * 360f;

                    farBaker.Add(farMesh, p, Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, normalUpBias: 0.35f, fit: GroundFit.Root);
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

            // ---- 6B. Real-look ripe grain rows up to fence, ploughed Soil furrows, sacks & verge scatter ----
            if (SceneryMeshBuilder.BakeSurfaces)
                PlaceFarmRealDetails(root, shadowTr, mat, def, half, centers, rights, field, placed, GreenWorldLayout.LayoutSeed(def));

            // ---- 7. Rolling harvest-hill horizon ring & static batching ----
            SceneryHorizon.Build(root, def, field, mat);
            if (shadowTr.childCount > 0) RealGround.Combine(shadowRoot);
            if (detailTr.childCount > 0) RealGround.Combine(detailRoot);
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
                    float yaw = Random.Range(0f, 360f);
                    Mesh bgTree = SceneryMeshBuilder.BakeSurfaces
                        ? FoliageMeshes.MeadowFarBroadleaf((i + k) % 3)
                        : FoliageMeshes.BroadleafTree(sp, (i + k) % 3);
                    var go = PlaceSceneryMesh("Trunk", shadowTr, bgTree,
                        mat, p, Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: false);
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
            _realLanternPoses.Clear();
            int worldSeed = (def.Name != null ? def.Name.GetHashCode() : 71) ^ 0x5A09;
            int layoutSeed = GreenWorldLayout.LayoutSeed(def);

            var ponds = TrackTerrain.CurrentPonds ?? GreenWorldLayout.ComputeSwampPonds(field, centers, rights, layoutSeed);

            // ---- 1. Restyled weathered wooden bayou boardwalk-rail wall (visual only) ----
            BuildSwampBoardwalkWalls(root, shadowTr, detailTr, mat, half, centers, rights, field, worldSeed);

            // ---- 2. Unified glossy dark bayou water-channel & marsh-pool network ----
            Mesh waterNet = GreenWorldMeshes.BuildSwampWaterNetworkMesh(field, ponds, layoutSeed);
            if (waterNet != null)
            {
                bool real = SceneryMeshBuilder.BakeSurfaces;
                Material swampWaterMat = real
                    ? GetRealWaterMaterial(2)
                    : MatFactory.Solid(new Color(0.08f, 0.17f, 0.13f), smoothness: 0.86f, metallic: 0.08f);
                var wGo = Build.MeshObject("SwampWaterNetwork", root, waterNet, swampWaterMat, addCollider: false);
                wGo.isStatic = true;
                var wMr = wGo.GetComponent<MeshRenderer>();
                if (wMr != null)
                {
                    wMr.shadowCastingMode = ShadowCastingMode.Off;
                    if (real) wMr.receiveShadows = true;
                }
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

            // ---- 7B. Real-look swamp wooden boats, mud banks, croc signs/statues, lanterns & reed scatter ----
            if (SceneryMeshBuilder.BakeSurfaces)
                PlaceSwampRealDetails(root, shadowTr, detailTr, mat, def, half, centers, rights, field, ponds, placed, layoutSeed);

            // ---- 8. Misty cypress-bayou horizon ring & static batching ----
            SceneryHorizon.Build(root, def, field, mat);
            if (shadowTr.childCount > 0) RealGround.Combine(shadowRoot);
            if (detailTr.childCount > 0) RealGround.Combine(detailRoot);
        }

        static void BuildSwampBoardwalkWalls(Transform sceneryRoot, Transform shadowTr, Transform detailTr,
                                             Material mat, float half, List<Vector3> centers, List<Vector3> rights,
                                             TrackField field, int worldSeed)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
            {
                BuildSwampBoardwalkWallsReal(sceneryRoot, shadowTr, detailTr, mat, half, centers, rights, field, worldSeed);
                return;
            }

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
                        if (SceneryMeshBuilder.BakeSurfaces)
                        {
                            Vector3 shFwd = sRot * Vector3.forward;
                            Vector3 shRight = sRot * Vector3.right;
                            float zLantern = (shacksPlaced & 1) == 0 ? 4.45f : 4.05f;
                            _realLanternPoses.Add(new Pose(shackPos + shFwd * zLantern - shRight * 1.10f + Vector3.up * 4.10f, sRot));
                        }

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
                            islandFarBaker.Add(m, p, Quaternion.Euler(0f, yaw, 0f), Vector3.one * (sc * 1.12f), normalUpBias: 0.32f, fit: GroundFit.Root);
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
                                Quaternion.Euler(0f, yaw, 0f), Vector3.one * (0.98f + 0.36f * rPick), normalUpBias: 0.22f, fit: GroundFit.Root);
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
                    if (SceneryMeshBuilder.BakeSurfaces && dist > 125f && ((hx + hz) % 3 == 0)) continue;

                    Vector3 p = new Vector3(jx, field.SampleVisualY(jx, jz), jz);
                    float rPick = SceneryNoise.Hash(hx, hz, layoutSeed + 863);
                    float yaw = SceneryNoise.Hash(hx, hz, layoutSeed + 887) * 360f;
                    float sc = (1.24f + 0.54f * rPick) * (SceneryMeshBuilder.BakeSurfaces && dist > 125f ? 1.14f : 1.0f);
                    Mesh m = rPick < 0.20f
                        ? GreenWorldMeshes.DeadSnag(ModHash(hx + hz, 3))
                        : GreenWorldMeshes.MangroveTreeFar(ModHash(hx * 5 + hz * 11, 3));
                    islandFarBaker.Add(m, p, Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, normalUpBias: 0.32f, fit: GroundFit.Root);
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
            public Vector4[] Uvs;
            public int[] Tris;

            public Vector3[] LeafVerts;
            public Vector3[] LeafNorms;
            public Color32[] LeafColors;
            public Vector4[] LeafUvs;
            public int[] LeafTris;

            public RealGround.Shape Shape;
        }

        sealed class LeafChunkAccum
        {
            public readonly List<Vector3> Verts = new List<Vector3>(256);
            public readonly List<Vector3> Norms = new List<Vector3>(256);
            public readonly List<Color32> Colors = new List<Color32>(256);
            public readonly List<Vector4> Uvs = new List<Vector4>(256);
            public readonly List<int> Tris = new List<int>(512);

            public void AddTransformed(Vector3[] srcVerts, Vector3[] srcNorms, Color32[] srcColors,
                                       Vector4[] srcUvs, int[] srcTris,
                                       Vector3 pos, Quaternion rot, Vector3 scale)
            {
                if (srcVerts == null || srcTris == null || srcTris.Length == 0) return;
                int vCount = srcVerts.Length;
                bool hasNorms = srcNorms != null && srcNorms.Length == vCount;
                bool hasCols = srcColors != null && srcColors.Length == vCount;
                bool hasUvs = srcUvs != null && srcUvs.Length == vCount;

                float invSx = Mathf.Abs(scale.x) > 1e-5f ? (1f / scale.x) : 1f;
                float invSy = Mathf.Abs(scale.y) > 1e-5f ? (1f / scale.y) : 1f;
                float invSz = Mathf.Abs(scale.z) > 1e-5f ? (1f / scale.z) : 1f;
                Vector3 invScale = new Vector3(invSx, invSy, invSz);
                bool flip = (scale.x * scale.y * scale.z) < 0f;

                int baseIdx = Verts.Count;
                Color32 white32 = new Color32(255, 255, 255, 255);
                for (int i = 0; i < vCount; i++)
                {
                    Verts.Add(pos + rot * Vector3.Scale(srcVerts[i], scale));
                    if (hasNorms)
                    {
                        Vector3 n = rot * Vector3.Scale(srcNorms[i], invScale);
                        Norms.Add(n.sqrMagnitude > 1e-10f ? n.normalized : Vector3.up);
                    }
                    else
                    {
                        Norms.Add(Vector3.up);
                    }
                    Colors.Add(hasCols ? srcColors[i] : white32);
                    Uvs.Add(hasUvs ? srcUvs[i] : Vector4.zero);
                }

                if (!flip)
                {
                    for (int t = 0; t < srcTris.Length; t++)
                        Tris.Add(baseIdx + srcTris[t]);
                }
                else
                {
                    for (int t = 0; t < srcTris.Length; t += 3)
                    {
                        Tris.Add(baseIdx + srcTris[t]);
                        Tris.Add(baseIdx + srcTris[t + 2]);
                        Tris.Add(baseIdx + srcTris[t + 1]);
                    }
                }
            }

            public Mesh ToMesh(string name)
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

        /// <summary>
        /// Accumulates transformed copies of cached foliage/hedgerow meshes into a 4x4 spatial grid
        /// of static chunk meshes for fast load times, minimal draw calls and clean frustum culling.
        /// When <see cref="SceneryMeshBuilder.BakeSurfaces"/> is active, preserves full Vector4 UV0
        /// and splits submesh 1 leaf cards into their own chunk renderers using <see cref="RealLook.Leaves"/>.
        /// </summary>
        sealed class SpatialChunkBaker
        {
            readonly float _minX;
            readonly float _minZ;
            readonly float _invSpanX;
            readonly float _invSpanZ;
            readonly int _grid;
            readonly bool _real;
            readonly SceneryMeshBuilder[] _cells;
            readonly LeafChunkAccum[] _leafCells;
            readonly Dictionary<Mesh, UnpackedMeshData> _cache = new Dictionary<Mesh, UnpackedMeshData>();
            readonly List<Vector4> _uvScratch = new List<Vector4>(256);

            public SpatialChunkBaker(float minX, float maxX, float minZ, float maxZ, int grid = 4)
            {
                _minX = minX;
                _minZ = minZ;
                _invSpanX = 1f / Mathf.Max(1f, maxX - minX);
                _invSpanZ = 1f / Mathf.Max(1f, maxZ - minZ);
                _grid = Mathf.Max(1, grid);
                _real = SceneryMeshBuilder.BakeSurfaces;
                _cells = new SceneryMeshBuilder[_grid * _grid];
                _leafCells = _real ? new LeafChunkAccum[_grid * _grid] : null;
            }

            static void CompactSubmesh(Vector3[] srcV, Vector3[] srcN, Color32[] srcC, Vector4[] srcU, int[] srcT,
                                       out Vector3[] outV, out Vector3[] outN, out Color32[] outC, out Vector4[] outU, out int[] outT)
            {
                if (srcV == null || srcT == null || srcT.Length == 0)
                {
                    outV = null; outN = null; outC = null; outU = null; outT = null;
                    return;
                }
                int vCount = srcV.Length;
                bool hasN = srcN != null && srcN.Length == vCount;
                bool hasC = srcC != null && srcC.Length == vCount;
                bool hasU = srcU != null && srcU.Length == vCount;

                var remap = new int[vCount];
                for (int i = 0; i < vCount; i++) remap[i] = -1;

                int used = 0;
                for (int i = 0; i < srcT.Length; i++)
                {
                    int idx = srcT[i];
                    if (idx >= 0 && idx < vCount && remap[idx] < 0)
                        remap[idx] = used++;
                }

                outV = new Vector3[used];
                outN = hasN ? new Vector3[used] : null;
                outC = hasC ? new Color32[used] : null;
                outU = hasU ? new Vector4[used] : null;
                outT = new int[srcT.Length];

                for (int i = 0; i < vCount; i++)
                {
                    int dst = remap[i];
                    if (dst < 0) continue;
                    outV[dst] = srcV[i];
                    if (hasN) outN[dst] = srcN[i];
                    if (hasC) outC[dst] = srcC[i];
                    if (hasU) outU[dst] = srcU[i];
                }
                for (int i = 0; i < srcT.Length; i++)
                    outT[i] = remap[srcT[i]];
            }

            public void Add(Mesh mesh, Vector3 pos, Quaternion rot, Vector3 scale, float normalUpBias = 0.28f,
                            GroundFit fit = GroundFit.None)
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
                    Vector3[] allV = mesh.vertices;
                    Vector3[] allN = mesh.normals;
                    Color32[] allC = mesh.colors32;

                    if (!_real)
                    {
                        data = new UnpackedMeshData
                        {
                            Verts = allV,
                            Norms = allN,
                            Colors = allC,
                            Tris = mesh.triangles
                        };
                    }
                    else
                    {
                        _uvScratch.Clear();
                        mesh.GetUVs(0, _uvScratch);
                        Vector4[] allU = (_uvScratch.Count == allV.Length) ? _uvScratch.ToArray() : null;

                        int[] t0 = mesh.GetTriangles(0);
                        int[] t1 = mesh.subMeshCount > 1 ? mesh.GetTriangles(1) : null;

                        data = new UnpackedMeshData();
                        if (t1 == null || t1.Length == 0)
                        {
                            data.Verts = allV;
                            data.Norms = allN;
                            data.Colors = allC;
                            data.Uvs = allU;
                            data.Tris = t0;
                        }
                        else
                        {
                            CompactSubmesh(allV, allN, allC, allU, t0,
                                out data.Verts, out data.Norms, out data.Colors, out data.Uvs, out data.Tris);
                            CompactSubmesh(allV, allN, allC, allU, t1,
                                out data.LeafVerts, out data.LeafNorms, out data.LeafColors, out data.LeafUvs, out data.LeafTris);
                        }
                    }
                    _cache[mesh] = data;
                }

                bool hasSolid = data.Verts != null && data.Tris != null && data.Tris.Length > 0;
                bool hasLeaf = _real && data.LeafVerts != null && data.LeafTris != null && data.LeafTris.Length > 0;
                if (!hasSolid && !hasLeaf) return;

                int cx = Mathf.Clamp(Mathf.FloorToInt((pos.x - _minX) * _invSpanX * _grid), 0, _grid - 1);
                int cz = Mathf.Clamp(Mathf.FloorToInt((pos.z - _minZ) * _invSpanZ * _grid), 0, _grid - 1);
                int cellIdx = cz * _grid + cx;

                Vector3[] verts = data.Verts, norms = data.Norms, leafVerts = data.LeafVerts;
                Vector4[] uvs = data.Uvs;
                if (_real && fit != GroundFit.None)
                {
                    if (hasSolid && data.Shape == null) data.Shape = RealGround.Describe(verts, norms, uvs, data.Tris);
                    if (hasLeaf && fit == GroundFit.Drape) leafVerts = RealGround.DrapeLeaves(leafVerts, pos, rot, scale);
                    RealGround.FitPiece(fit, data.Shape, ref pos, ref rot, scale, ref verts, ref norms, ref uvs);
                }

                if (hasSolid)
                {
                    SceneryMeshBuilder b = _cells[cellIdx];
                    if (b == null)
                    {
                        b = new SceneryMeshBuilder();
                        _cells[cellIdx] = b;
                    }
                    b.AddTransformedMesh(verts, norms, data.Colors, data.Tris, pos, rot, scale, normalUpBias, uvs);
                }

                if (hasLeaf)
                {
                    LeafChunkAccum la = _leafCells[cellIdx];
                    if (la == null)
                    {
                        la = new LeafChunkAccum();
                        _leafCells[cellIdx] = la;
                    }
                    la.AddTransformed(leafVerts, data.LeafNorms, data.LeafColors, data.LeafUvs, data.LeafTris, pos, rot, scale);
                }
            }

            public void Emit(string prefix, Transform parent, Material mat, bool castShadows)
            {
                Material leafMat = _real ? RealLook.Leaves() : null;
                for (int cz = 0; cz < _grid; cz++)
                {
                    for (int cx = 0; cx < _grid; cx++)
                    {
                        int idx = cz * _grid + cx;
                        SceneryMeshBuilder b = _cells[idx];
                        if (b != null && b.TriangleCount > 0)
                        {
                            string chunkName = prefix + "_" + cx + "_" + cz;
                            PlaceSceneryMesh(chunkName, parent, b.ToMesh(chunkName), mat,
                                Vector3.zero, Quaternion.identity, Vector3.one, castShadows);
                        }

                        if (_leafCells != null)
                        {
                            LeafChunkAccum la = _leafCells[idx];
                            if (la != null && la.Tris.Count >= 3)
                            {
                                string leafName = prefix + "_Leaves_" + cx + "_" + cz;
                                PlaceSceneryMesh(leafName, parent, la.ToMesh(leafName), leafMat,
                                    Vector3.zero, Quaternion.identity, Vector3.one, castShadows);
                            }
                        }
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
            if (SceneryMeshBuilder.BakeSurfaces && RealMesh.HasLeaves(mesh))
                RealMesh.SetMaterials(mr, mesh, mat);
            else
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

        // =====================================================================================
        //  REAL-LOOK ROADSIDE WALL BUILDERS (BakeSurfaces = true only)
        // =====================================================================================

        static void SetWallSurf(SceneryMeshBuilder b, int surface, float tint = 0.55f, bool turn = false, float shade = 0f)
        {
            b.Surface = surface;
            b.SurfaceTint = tint;
            b.SurfaceTurn = turn;
            b.SurfaceShade = shade;
        }

        /// <summary>
        /// Real-look English country lane walls: dry-stone walls built of individual broken fieldstones
        /// (StoneBlock &amp; StonyDirt) topped with mossy coping stones (MossyRock), alternating with
        /// rustic oak post-and-wire fences along open meadow stretches.
        /// </summary>
        static void BuildMeadowWallsReal(Transform sceneryRoot, Transform shadowTr, Material mat,
                                         float half, List<Vector3> centers, List<Vector3> rights,
                                         TrackField field, int worldSeed)
        {
            int n = centers.Count;
            Vector3[] leftLine = ExtractWallPolyline(sceneryRoot, "Wall_L", centers, rights, -(half + 2.0f));
            Vector3[] rightLine = ExtractWallPolyline(sceneryRoot, "Wall_R", centers, rights, half + 2.0f);

            var wallBuilder = new SceneryMeshBuilder();
            Color[] stoneCols =
            {
                new Color(0.65f, 0.62f, 0.54f),
                new Color(0.57f, 0.55f, 0.49f),
                new Color(0.70f, 0.66f, 0.56f),
                new Color(0.51f, 0.50f, 0.44f)
            };
            Color[] mossCaps =
            {
                new Color(0.45f, 0.51f, 0.34f),
                new Color(0.56f, 0.58f, 0.46f),
                new Color(0.39f, 0.47f, 0.29f)
            };
            Color mossAO   = new Color(0.22f, 0.26f, 0.17f);
            Color barkMid  = new Color(0.42f, 0.34f, 0.23f);
            Color barkDark = new Color(0.20f, 0.16f, 0.11f);
            Color woodMid  = new Color(0.48f, 0.38f, 0.25f);
            Color wireDark = new Color(0.22f, 0.21f, 0.19f);

            for (int sideIdx = 0; sideIdx < 2; sideIdx++)
            {
                int sideSign = sideIdx == 0 ? -1 : 1;
                Vector3[] line = sideIdx == 0 ? leftLine : rightLine;
                bool[] openMask = ComputeZoneMask(centers, sideSign, openSlotsOutOfFive: 2, phaseA: 10, phaseB: 22);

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
                        // Dry-stone wall: 2 staggered courses of individual rough fieldstones + mossy coping stones!
                        Vector3 baseCenter = mid + outDir * 0.40f;
                        float groundY = Mathf.Min(mid.y, field.SampleVisualY(baseCenter.x, baseCenter.z)) - 0.28f;
                        float midJoinY = mid.y + 0.24f;
                        float upperTopY = mid.y + 0.58f;

                        // Lower course: 2 individual chipped stones along the segment
                        for (int k = 0; k < 2; k++)
                        {
                            float t = k == 0 ? 0.25f : 0.75f;
                            Vector3 sp = Vector3.Lerp(p0, p1, t) + outDir * (0.40f + (SceneryNoise.Hash(bSeed, k, 3) - 0.5f) * 0.04f);
                            int sSurf = ((i + k) % 3 == 0) ? RealLook.StonyDirt : RealLook.StoneBlock;
                            SetWallSurf(wallBuilder, sSurf, 0.58f, false, 0.26f);
                            Color sc = stoneCols[ModHash(bSeed + k * 29, stoneCols.Length)];
                            GreenWorldMeshes.AddChippedStoneBlock(wallBuilder,
                                new Vector3(sp.x, groundY, sp.z), fwd,
                                halfWidth: 0.38f, height: Mathf.Max(0.42f, midJoinY - groundY + 0.04f),
                                halfLength: segLen * 0.255f, topTaper: 0.91f,
                                sideCol: sc, topCol: Palette.Lighter(sc, 0.06f), baseAOCol: mossAO, seed: bSeed + k * 17);
                        }

                        // Upper course: 2 staggered chipped stones
                        for (int k = 0; k < 2; k++)
                        {
                            float t = k == 0 ? 0.42f : 0.92f;
                            Vector3 sp = Vector3.Lerp(p0, p1, t) + outDir * (0.40f + (SceneryNoise.Hash(bSeed, k + 5, 11) - 0.5f) * 0.04f);
                            float hVar = (SceneryNoise.Hash(bSeed, k + 9, 19) - 0.5f) * 0.06f;
                            SetWallSurf(wallBuilder, RealLook.StoneBlock, 0.58f, false, 0.14f);
                            Color sc = stoneCols[ModHash(bSeed + 53 + k * 37, stoneCols.Length)];
                            GreenWorldMeshes.AddChippedStoneBlock(wallBuilder,
                                new Vector3(sp.x, midJoinY, sp.z), fwd,
                                halfWidth: 0.35f, height: Mathf.Max(0.24f, upperTopY - midJoinY + hVar),
                                halfLength: segLen * 0.25f, topTaper: 0.88f,
                                sideCol: sc, topCol: Palette.Lighter(sc, 0.08f), baseAOCol: Palette.Darker(sc, 0.30f), seed: bSeed + 41 + k * 23);
                        }

                        // Upright mossy coping stones along the ridge (MossyRock)!
                        SetWallSurf(wallBuilder, RealLook.MossyRock, 0.60f, false, 0.08f);
                        for (int k = 0; k < 2; k++)
                        {
                            float t = k == 0 ? 0.24f : 0.74f;
                            Vector3 cp = Vector3.Lerp(p0, p1, t) + outDir * 0.40f;
                            float ch = 0.26f + (SceneryNoise.Hash(bSeed, k + 15, 31) - 0.5f) * 0.07f;
                            Color cc = mossCaps[ModHash(bSeed + 71 + k * 19, mossCaps.Length)];
                            GreenWorldMeshes.AddChippedStoneBlock(wallBuilder,
                                new Vector3(cp.x, upperTopY - 0.03f, cp.z), fwd,
                                halfWidth: 0.32f, height: ch, halfLength: segLen * 0.23f, topTaper: 0.74f,
                                sideCol: cc, topCol: Palette.Lighter(cc, 0.10f), baseAOCol: Palette.Darker(cc, 0.30f), seed: bSeed + 89 + k * 31);
                        }
                    }
                    else
                    {
                        // Open meadow stretch: low mossy stone kerb + rustic oak posts & post-and-wire / timber top rail!
                        Vector3 curbPos = mid + outDir * 0.36f;
                        float groundY = Mathf.Min(mid.y, field.SampleVisualY(curbPos.x, curbPos.z)) - 0.24f;
                        SetWallSurf(wallBuilder, RealLook.MossyRock, 0.58f, false, 0.24f);
                        Color sc = stoneCols[ModHash(bSeed, stoneCols.Length)];
                        GreenWorldMeshes.AddChippedStoneBlock(wallBuilder,
                            new Vector3(curbPos.x, groundY, curbPos.z), fwd,
                            halfWidth: 0.28f, height: Mathf.Max(0.32f, mid.y + 0.26f - groundY),
                            halfLength: segLen * 0.49f, topTaper: 0.80f,
                            sideCol: sc, topCol: mossCaps[0], baseAOCol: mossAO, seed: bSeed + 7);

                        // Top timber rail + 2 taut sagging steel wire strands (post-and-wire English fence)!
                        Vector3 w0 = p0 + outDir * 0.44f;
                        Vector3 w1 = p1 + outDir * 0.44f;
                        Vector3 wMid = (w0 + w1) * 0.5f;
                        SetWallSurf(wallBuilder, RealLook.Planks, 0.50f, false, 0.12f);
                        GreenWorldMeshes.AddOrientedBeam(wallBuilder,
                            new Vector3(w0.x, p0.y + 0.88f, w0.z),
                            new Vector3(w1.x, p1.y + 0.88f, w1.z),
                            0.044f, 0.058f, barkDark, woodMid, Vector3.up);

                        SetWallSurf(wallBuilder, RealLook.RustMetal, 0.55f, false, 0.18f);
                        float[] wireYs = { 0.44f, 0.66f };
                        for (int wr = 0; wr < 2; wr++)
                        {
                            float wy0 = p0.y + wireYs[wr];
                            float wy1 = p1.y + wireYs[wr];
                            float wyM = (wy0 + wy1) * 0.5f - 0.032f;
                            GreenWorldMeshes.AddOrientedBeam(wallBuilder, new Vector3(w0.x, wy0, w0.z), new Vector3(wMid.x, wyM, wMid.z), 0.014f, 0.014f, wireDark, wireDark, Vector3.up);
                            GreenWorldMeshes.AddOrientedBeam(wallBuilder, new Vector3(wMid.x, wyM, wMid.z), new Vector3(w1.x, wy1, w1.z), 0.014f, 0.014f, wireDark, wireDark, Vector3.up);
                        }

                        if ((i & 1) == 0)
                        {
                            Vector3 postPos = p0 + outDir * 0.44f;
                            float lean = (SceneryNoise.Hash(bSeed, 4, 23) - 0.5f) * 0.06f;
                            float postTopY = p0.y + 1.06f + (SceneryNoise.Hash(bSeed, 8, 29) - 0.5f) * 0.07f;
                            SetWallSurf(wallBuilder, RealLook.Bark, 0.54f, false, 0.22f);
                            GreenWorldMeshes.AddOrientedBeam(wallBuilder,
                                new Vector3(postPos.x, groundY, postPos.z),
                                new Vector3(postPos.x + outDir.x * lean, postTopY, postPos.z + outDir.z * lean),
                                0.095f, 0.095f, barkDark, barkMid, Vector3.up);
                        }
                    }
                }
            }

            SetWallSurf(wallBuilder, 0);
            if (wallBuilder.TriangleCount > 0)
            {
                PlaceSceneryMesh("MeadowStoneWall", shadowTr, wallBuilder.ToMesh("MeadowStoneWall"), mat,
                    Vector3.zero, Quaternion.identity, Vector3.one, castShadows: true);
            }
        }

        /// <summary>Real-look Pine Hollow log-rail roadside barrier with PineBark guard logs, Bark posts &amp; MossyRock edging stones.</summary>
        static void BuildForestLogWallsReal(Transform sceneryRoot, Transform shadowTr, Material mat,
                                            float half, List<Vector3> centers, List<Vector3> rights,
                                            TrackField field, int worldSeed)
        {
            int n = centers.Count;
            Vector3[] leftLine = ExtractWallPolyline(sceneryRoot, "Wall_L", centers, rights, -(half + 2.0f));
            Vector3[] rightLine = ExtractWallPolyline(sceneryRoot, "Wall_R", centers, rights, half + 2.0f);

            var builder = new SceneryMeshBuilder();
            Color barkDark  = new Color(0.18f, 0.13f, 0.09f);
            Color barkMid   = new Color(0.36f, 0.27f, 0.18f);
            Color barkSun   = new Color(0.47f, 0.36f, 0.24f);
            Color sawnTop   = new Color(0.68f, 0.55f, 0.36f);
            Color mossStone = new Color(0.30f, 0.40f, 0.22f);
            Color rockGrey  = new Color(0.41f, 0.42f, 0.39f);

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

                    Vector3 aPos = p0 + outDir * 0.42f;
                    Vector3 bPos = p1 + outDir * 0.42f;

                    // Lower damp bumper log + upper pine guard log (PineBark)
                    SetWallSurf(builder, RealLook.PineBark, 0.56f, false, 0.28f);
                    GreenWorldMeshes.AddOrientedBeam(builder,
                        new Vector3(aPos.x, p0.y + 0.28f, aPos.z),
                        new Vector3(bPos.x, p1.y + 0.28f, bPos.z),
                        0.155f, 0.145f, barkDark, barkMid, Vector3.up);
                    SetWallSurf(builder, RealLook.PineBark, 0.56f, false, 0.12f);
                    GreenWorldMeshes.AddOrientedBeam(builder,
                        new Vector3(aPos.x, p0.y + 0.84f, aPos.z),
                        new Vector3(bPos.x, p1.y + 0.84f, bPos.z),
                        0.140f, 0.135f, barkDark, barkSun, Vector3.up);

                    // Vertical bark-clad timber post every 2 waypoints with pale sawn top cap!
                    if ((i & 1) == 0)
                    {
                        float pGroundY = Mathf.Min(p0.y, field.SampleVisualY(aPos.x, aPos.z)) - 0.35f;
                        float hVar = (SceneryNoise.Hash(bSeed, 7, 13) - 0.5f) * 0.10f;
                        float topY = p0.y + 1.18f + hVar;
                        SetWallSurf(builder, RealLook.Bark, 0.55f, false, 0.22f);
                        builder.AddStoneBlock(
                            new Vector3(aPos.x, pGroundY, aPos.z), fwd,
                            halfWidth: 0.20f, height: Mathf.Max(1.0f, topY - pGroundY - 0.04f),
                            halfLength: 0.20f, topTaper: 0.90f,
                            sideCol: barkMid, topCol: sawnTop, baseAOCol: barkDark);
                        SetWallSurf(builder, RealLook.Planks, 0.42f, false, 0.06f);
                        builder.AddStoneBlock(
                            new Vector3(aPos.x, topY - 0.05f, aPos.z), fwd,
                            halfWidth: 0.18f, height: 0.05f, halfLength: 0.18f, topTaper: 0.96f,
                            sideCol: barkMid, topCol: sawnTop, baseAOCol: barkMid);
                    }

                    // Mossy woodland edging boulders tucked behind the log rail.
                    if ((i % 5 == 0) && SceneryNoise.Hash(bSeed, 3, 17) > 0.35f)
                    {
                        Vector3 sp = mid + outDir * 0.98f;
                        float sy = field.SampleVisualY(sp.x, sp.z) - 0.12f;
                        SetWallSurf(builder, RealLook.MossyRock, 0.60f, false, 0.18f);
                        builder.AddEdgingStone(new Vector3(sp.x, sy, sp.z), fwd,
                            rx: 0.46f, height: 0.44f, rz: 0.66f,
                            baseCol: rockGrey, topCol: mossStone, shadowCol: barkDark, seed: bSeed);
                    }
                }
            }

            SetWallSurf(builder, 0);
            if (builder.TriangleCount > 0)
            {
                PlaceSceneryMesh("ForestLogRail", shadowTr, builder.ToMesh("ForestLogRail"), mat,
                    Vector3.zero, Quaternion.identity, Vector3.one, castShadows: true);
            }
        }

        /// <summary>
        /// Real-look Croc Creek bayou boardwalk wall: individual weathered deck planks (Planks),
        /// sagging timber rails, waterlogged Bark pilings with dark wet lower bases, iron bolts
        /// (RustMetal), and identical hanging moss Random sequence to classic.
        /// </summary>
        static void BuildSwampBoardwalkWallsReal(Transform sceneryRoot, Transform shadowTr, Transform detailTr,
                                                 Material mat, float half, List<Vector3> centers, List<Vector3> rights,
                                                 TrackField field, int worldSeed)
        {
            int n = centers.Count;
            Vector3[] leftLine = ExtractWallPolyline(sceneryRoot, "Wall_L", centers, rights, -(half + 2.0f));
            Vector3[] rightLine = ExtractWallPolyline(sceneryRoot, "Wall_R", centers, rights, half + 2.0f);

            var builder = new SceneryMeshBuilder();
            Color wetPost   = new Color(0.13f, 0.11f, 0.08f);
            Color plankMid  = new Color(0.35f, 0.30f, 0.22f);
            Color plankSun  = new Color(0.47f, 0.41f, 0.31f);
            Color mossPlank = new Color(0.28f, 0.36f, 0.19f);
            Color ironDark  = new Color(0.19f, 0.16f, 0.13f);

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

                    // Individual weathered boardwalk deck planks outside the guardrail (2 separate boards per segment).
                    for (int k = 0; k < 2; k++)
                    {
                        float t = k == 0 ? 0.25f : 0.75f;
                        Vector3 dp = Vector3.Lerp(p0, p1, t) + outDir * (0.62f + (SceneryNoise.Hash(bSeed, k, 5) - 0.5f) * 0.06f);
                        float jy = (SceneryNoise.Hash(bSeed, k + 3, 13) - 0.5f) * 0.025f;
                        bool mossy = ((i + k) % 4 == 0);
                        Color topC = mossy ? Color.Lerp(plankSun, mossPlank, 0.38f) : plankSun;
                        SetWallSurf(builder, RealLook.Planks, 0.50f, false, mossy ? 0.20f : 0.12f);
                        builder.AddStoneBlock(
                            new Vector3(dp.x, mid.y + 0.06f + jy, dp.z), fwd,
                            halfWidth: 0.45f, height: 0.14f, halfLength: segLen * 0.24f, topTaper: 1.0f,
                            sideCol: plankMid, topCol: topC, baseAOCol: wetPost);
                    }

                    // Twin slightly sagging weathered timber guardrails
                    Vector3 rA = p0 + outDir * 0.36f;
                    Vector3 rB = p1 + outDir * 0.36f;
                    Vector3 rM = (rA + rB) * 0.5f;
                    SetWallSurf(builder, RealLook.Planks, 0.50f, false, 0.14f);
                    GreenWorldMeshes.AddOrientedBeam(builder, new Vector3(rA.x, p0.y + 0.94f, rA.z), new Vector3(rM.x, mid.y + 0.90f, rM.z), 0.072f, 0.068f, wetPost, plankSun, Vector3.up);
                    GreenWorldMeshes.AddOrientedBeam(builder, new Vector3(rM.x, mid.y + 0.90f, rM.z), new Vector3(rB.x, p1.y + 0.94f, rB.z), 0.072f, 0.068f, wetPost, plankSun, Vector3.up);
                    GreenWorldMeshes.AddOrientedBeam(builder, new Vector3(rA.x, p0.y + 0.50f, rA.z), new Vector3(rB.x, p1.y + 0.50f, rB.z), 0.064f, 0.056f, wetPost, plankMid, Vector3.up);

                    // Waterlogged dark-base bark pilings every 2 waypoints + iron bracket + hanging moss!
                    if ((i & 1) == 0)
                    {
                        Vector3 postPos = p0 + outDir * 0.36f;
                        float pGroundY = Mathf.Min(p0.y, field.SampleVisualY(postPos.x, postPos.z)) - 0.65f;
                        float hVar = (SceneryNoise.Hash(bSeed, 3, 11) - 0.5f) * 0.16f;
                        float postTopY = p0.y + 1.24f + hVar;
                        Color topC = (i % 4 == 0) ? Color.Lerp(plankSun, mossPlank, 0.35f) : plankSun;

                        SetWallSurf(builder, RealLook.Bark, 0.54f, false, 0.42f);
                        builder.AddStoneBlock(
                            new Vector3(postPos.x, pGroundY, postPos.z), fwd,
                            halfWidth: 0.15f, height: Mathf.Max(0.4f, p0.y + 0.35f - pGroundY),
                            halfLength: 0.15f, topTaper: 0.94f,
                            sideCol: wetPost, topCol: plankMid, baseAOCol: wetPost);
                        SetWallSurf(builder, RealLook.Bark, 0.54f, false, 0.16f);
                        builder.AddStoneBlock(
                            new Vector3(postPos.x, p0.y + 0.32f, postPos.z), fwd,
                            halfWidth: 0.14f, height: Mathf.Max(0.5f, postTopY - (p0.y + 0.32f)),
                            halfLength: 0.14f, topTaper: 0.88f,
                            sideCol: plankMid, topCol: topC, baseAOCol: wetPost);

                        // Rusted iron rail clamp plate
                        SetWallSurf(builder, RealLook.RustMetal, 0.55f, false, 0.24f);
                        builder.AddStoneBlock(
                            new Vector3(postPos.x, p0.y + 0.88f, postPos.z), fwd,
                            halfWidth: 0.165f, height: 0.10f, halfLength: 0.165f, topTaper: 1.0f,
                            sideCol: ironDark, topCol: ironDark, baseAOCol: ironDark);

                        // Exact same condition & Random call as classic so UnityEngine.Random sequence never drifts!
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

            SetWallSurf(builder, 0);
            if (builder.TriangleCount > 0)
            {
                PlaceSceneryMesh("SwampBoardwalkRail", shadowTr, builder.ToMesh("SwampBoardwalkRail"), mat,
                    Vector3.zero, Quaternion.identity, Vector3.one, castShadows: true);
            }
        }

        // =====================================================================================
        //  REAL-LOOK WORLD STORYTELLING DETAILS & VERGE SCATTER
        //  All use their own System.Random, add ZERO colliders, and stay strictly clear of road!
        // =====================================================================================

        static void AddOrganicGroundMat(SceneryMeshBuilder b, Vector3 center, float rx, float rz, float yawRad,
                                        float liftY, float dropEdgeY, int surf, float surfTint, float shade,
                                        Color centerCol, Color edgeCol, TrackField field, int seed)
        {
            const int segs = 9;
            float cosY = Mathf.Cos(yawRad);
            float sinY = Mathf.Sin(yawRad);
            var mid = new Vector3[segs];
            var rim = new Vector3[segs];

            Vector3 cPt = new Vector3(center.x, field.SampleVisualY(center.x, center.z) + liftY, center.z);
            for (int j = 0; j < segs; j++)
            {
                float a = (j / (float)segs) * (Mathf.PI * 2f);
                float wob = 0.80f + 0.38f * SceneryNoise.Hash(j, seed, 13);
                float lxM = Mathf.Cos(a) * rx * 0.58f * wob;
                float lzM = Mathf.Sin(a) * rz * 0.58f * wob;
                float lxR = Mathf.Cos(a) * rx * wob;
                float lzR = Mathf.Sin(a) * rz * wob;

                float mx = center.x + lxM * cosY - lzM * sinY;
                float mz = center.z + lxM * sinY + lzM * cosY;
                float ox = center.x + lxR * cosY - lzR * sinY;
                float oz = center.z + lxR * sinY + lzR * cosY;

                mid[j] = new Vector3(mx, field.SampleVisualY(mx, mz) + liftY * 0.82f, mz);
                rim[j] = new Vector3(ox, field.SampleVisualY(ox, oz) + dropEdgeY, oz);
            }

            SetWallSurf(b, surf, surfTint, false, shade);
            for (int j = 0; j < segs; j++)
            {
                int jn = (j + 1) % segs;
                b.AddFlatTriangle(cPt, mid[jn], mid[j], centerCol, centerCol, centerCol, normalUpBias: 0.75f);
                b.AddFlatQuad(mid[j], mid[jn], rim[jn], rim[j], centerCol, centerCol, edgeCol, edgeCol, normalUpBias: 0.65f);
            }
        }

        static void PlaceMeadowRealDetails(Transform root, Transform shadowTr, Transform detailTr, Material mat,
                                           TrackDefinition def, float half, List<Vector3> centers, List<Vector3> rights,
                                           TrackField field, List<GreenWorldLayout.PondSite> ponds,
                                           GreenWorldLayout.MeadowLanePath lane, List<PlacedFootprint> placed,
                                           int layoutSeed)
        {
            int n = centers.Count;
            bool isBest = LookSettings.Current == LookTier.Best;
            bool isDirtTrack = def != null && (def.Surface == SurfaceType.Dirt
                || string.Equals(def.Name, "Dirt Rally", System.StringComparison.OrdinalIgnoreCase)
                || string.Equals(def.Name, "Iron Valley", System.StringComparison.OrdinalIgnoreCase));

            var rng = new System.Random(layoutSeed ^ 0x2A71);

            // 1. Single natural roadside verge scatter right behind the kerb/wall (mostly grass & weeds, minimal pink!).
            if (isDirtTrack)
            {
                RealPlants.Scatter(root, def, centers, rights,
                    from: 1.1f, to: 5.2f,
                    kinds: new[] { RealPlants.CardDryGrass, RealPlants.CardGrass, RealPlants.CardLongGrass, RealPlants.CardBroadWeed },
                    perMetre: isBest ? 1.65f : 0.90f,
                    tint: new Color(0.90f, 0.89f, 0.72f),
                    groundY: p => (IsInsideAnyPond(ponds, p.x, p.z, 1.5f) || IsNearLane(lane, p.x, p.z, 1.8f))
                        ? float.NaN : field.SampleVisualY(p.x, p.z));
            }
            else
            {
                RealPlants.Scatter(root, def, centers, rights,
                    from: 0.9f, to: 4.4f,
                    kinds: new[] { RealPlants.CardGrass, RealPlants.CardLongGrass, RealPlants.CardGrass, RealPlants.CardBroadWeed, RealPlants.CardFlowers },
                    perMetre: isBest ? 1.75f : 0.95f,
                    tint: new Color(0.90f, 0.96f, 0.79f),
                    groundY: p => (IsInsideAnyPond(ponds, p.x, p.z, 1.5f) || IsNearLane(lane, p.x, p.z, 1.8f))
                        ? float.NaN : field.SampleVisualY(p.x, p.z));
            }

            const float slopePad = 78f;
            float minX = field.TrackMin.x - slopePad;
            float maxX = field.TrackMax.x + slopePad;
            float minZ = field.TrackMin.z - slopePad;
            float maxZ = field.TrackMax.z + slopePad;
            const int grid = 4;
            float invSpanX = 1f / Mathf.Max(1f, maxX - minX);
            float invSpanZ = 1f / Mathf.Max(1f, maxZ - minZ);

            var patchLeafCells = new SceneryMeshBuilder[grid * grid];
            var groundMatCells = new SceneryMeshBuilder[grid * grid];
            var microBaker = new SpatialChunkBaker(minX, maxX, minZ, maxZ, grid: grid);
            var hedgeJoinBaker = new SpatialChunkBaker(minX, maxX, minZ, maxZ, grid: grid);

            // 1B. Extend paddock hedgerow lines right down to JOIN roadside fences, walls & trees!
            {
                float cosA = GreenWorldLayout.MeadowPaddockCos;
                float sinA = GreenWorldLayout.MeadowPaddockSin;
                float cellW = GreenWorldLayout.MeadowPaddockW;
                float cellH = GreenWorldLayout.MeadowPaddockH;
                float rMinX = float.MaxValue, rMaxX = float.MinValue;
                float rMinZ = float.MaxValue, rMaxZ = float.MinValue;
                Vector2[] bC = { new Vector2(minX, minZ), new Vector2(maxX, minZ), new Vector2(maxX, maxZ), new Vector2(minX, maxZ) };
                for (int c = 0; c < 4; c++)
                {
                    float rx = bC[c].x * cosA - bC[c].y * sinA;
                    float rz = bC[c].x * sinA + bC[c].y * cosA;
                    if (rx < rMinX) rMinX = rx; if (rx > rMaxX) rMaxX = rx;
                    if (rz < rMinZ) rMinZ = rz; if (rz > rMaxZ) rMaxZ = rz;
                }
                int ixMin = Mathf.FloorToInt(rMinX / cellW);
                int ixMax = Mathf.CeilToInt(rMaxX / cellW);
                int izMin = Mathf.FloorToInt(rMinZ / cellH);
                int izMax = Mathf.CeilToInt(rMaxZ / cellH);
                Vector3 dirAlongZ = new Vector3(sinA, 0f, cosA).normalized;
                Vector3 dirAlongX = new Vector3(cosA, 0f, -sinA).normalized;
                Quaternion rotZ = Quaternion.LookRotation(dirAlongZ, Vector3.up);
                Quaternion rotX = Quaternion.LookRotation(dirAlongX, Vector3.up);
                float bay = FoliageMeshes.MeadowHedgeBayLength;

                for (int axis = 0; axis < 2; axis++)
                {
                    int iStart = axis == 0 ? ixMin : izMin;
                    int iEnd   = axis == 0 ? ixMax : izMax;
                    float rStart = axis == 0 ? rMinZ : rMinX;
                    float rEnd   = axis == 0 ? rMaxZ : rMaxX;
                    Vector3 dir = axis == 0 ? dirAlongZ : dirAlongX;
                    Quaternion rot = axis == 0 ? rotZ : rotX;

                    for (int lineIdx = iStart; lineIdx <= iEnd; lineIdx++)
                    {
                        float fixedCoord = lineIdx * (axis == 0 ? cellW : cellH);
                        int segIdx = 0;
                        for (float along = rStart; along < rEnd; along += bay)
                        {
                            segIdx++;
                            float rx = axis == 0 ? fixedCoord : along;
                            float rz = axis == 0 ? along : fixedCoord;
                            float wx = rx * cosA + rz * sinA;
                            float wz = -rx * sinA + rz * cosA;
                            Vector3 p = new Vector3(wx, 0f, wz);
                            Vector3 pMid = p + dir * (bay * 0.5f);

                            float dist, baseY;
                            int nearWp;
                            field.QueryTrack(pMid.x, pMid.z, out dist, out baseY, out nearWp);
                            if (dist < half + 3.4f || dist > half + 12.6f) continue;
                            if (!field.IsClearOfRoad(p, half + 3.2f) || !field.IsClearOfRoad(pMid, half + 3.2f)) continue;
                            if (!field.IsClearOfShortcut(pMid, 7.5f)) continue;
                            if (IsInsideAnyPond(ponds, pMid.x, pMid.z, 4.5f) || IsNearLane(lane, pMid.x, pMid.z, 5.0f)) continue;
                            if (!HasSpace(placed, pMid.x, pMid.z, 2.0f)) continue;

                            p.y = field.SampleVisualY(p.x, p.z);
                            float yScale = 0.88f + 0.22f * SceneryNoise.Hash(lineIdx * 31 + segIdx, 13, layoutSeed);
                            hedgeJoinBaker.Add(FoliageMeshes.MeadowHedgerowBay((segIdx + lineIdx) % 3),
                                p, rot, new Vector3(0.96f, yScale, 1.0f), normalUpBias: 0.35f, fit: GroundFit.Drape);
                            if (dist < half + 7.2f)
                            {
                                Vector3 bp = pMid;
                                bp.y = field.SampleVisualY(bp.x, bp.z);
                                hedgeJoinBaker.Add(FoliageMeshes.GreenBush((lineIdx + segIdx) & 3),
                                    bp, Quaternion.Euler(0f, SceneryNoise.Range(rng, 0f, 360f), 0f),
                                    Vector3.one * SceneryNoise.Range(rng, 0.95f, 1.32f), normalUpBias: 0.35f);
                            }
                        }
                    }
                }
            }

            // 1C. Grouped hedgerow & bramble bushes nestled right along the roadside stone walls & fences!
            int thicketStep = isBest ? Mathf.Max(14, n / 20) : Mathf.Max(20, n / 13);
            for (int i = 7; i < n; i += thicketStep)
            {
                int side = ((i / thicketStep) & 1) == 0 ? -1 : 1;
                int clusterSize = rng.Next(2, 4);
                Vector3 fwd = centers[(i + 1) % n] - centers[i];
                fwd.y = 0f;
                if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
                fwd.Normalize();

                for (int b = 0; b < clusterSize; b++)
                {
                    Vector3 bp = centers[i] + fwd * ((b - 1f) * SceneryNoise.Range(rng, 1.6f, 2.7f))
                               + rights[i] * (side * (half + SceneryNoise.Range(rng, 3.2f, 5.2f)));
                    if (!field.IsClearOfRoad(bp, half + 3.1f) || !field.IsClearOfShortcut(bp, 5.5f)) continue;
                    if (IsInsideAnyPond(ponds, bp.x, bp.z, 2.5f) || IsNearLane(lane, bp.x, bp.z, 3.5f)) continue;
                    bp.y = field.SampleVisualY(bp.x, bp.z);
                    bool hawthorn = !isDirtTrack && (b == 1) && (rng.Next(3) == 0);
                    Mesh bMesh = hawthorn ? FoliageMeshes.FloweringBush(2) : FoliageMeshes.GreenBush(rng.Next(4));
                    hedgeJoinBaker.Add(bMesh, bp, Quaternion.Euler(0f, SceneryNoise.Range(rng, 0f, 360f), 0f),
                        Vector3.one * SceneryNoise.Range(rng, 0.85f, 1.30f), normalUpBias: 0.35f);
                }
            }
            hedgeJoinBaker.Emit("MeadowWallBushesAndJoins", root, mat, castShadows: false);

            // 1D. Natural grouped slope ecology (3-8 m wide patches): tall grass & flower drifts, clover mats,
            //     sheep-grazed short grass clearings, molehills, half-buried field stones & worn sheep paths!
            Color[] driftFlowerTints =
            {
                new Color(0.95f, 0.89f, 0.56f),
                new Color(0.94f, 0.95f, 0.85f),
                new Color(0.89f, 0.85f, 0.86f)
            };
            Color tallGrassTint = isDirtTrack ? new Color(0.88f, 0.87f, 0.68f) : new Color(0.88f, 0.95f, 0.76f);
            Color cloverCenter  = new Color(0.28f, 0.43f, 0.19f);
            Color cloverEdge    = new Color(0.36f, 0.47f, 0.23f);
            Color grazedCenter  = isDirtTrack ? new Color(0.54f, 0.53f, 0.35f) : new Color(0.49f, 0.56f, 0.33f);
            Color grazedEdge    = new Color(0.40f, 0.49f, 0.27f);

            int patchCount = isBest ? 62 : 36;
            int patchWpStep = Mathf.Max(4, n / Mathf.Max(1, patchCount / 2));
            int patchIdx = 0;

            for (int i = 4; i < n; i += patchWpStep)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    patchIdx++;
                    float lat = rng.NextDouble() < 0.65
                        ? SceneryNoise.Range(rng, 5.2f, 28.0f)
                        : SceneryNoise.Range(rng, 28.0f, 66.0f);
                    Vector3 anchor = centers[i] + rights[i] * (side * (half + lat));
                    if (!field.IsClearOfRoad(anchor, half + 4.8f) || !field.IsClearOfShortcut(anchor, 7.0f)) continue;
                    if (IsInsideAnyPond(ponds, anchor.x, anchor.z, 4.5f) || IsNearLane(lane, anchor.x, anchor.z, 5.0f)) continue;
                    if (!HasFarmCropClearance(placed, anchor.x, anchor.z)) continue;

                    int cx = Mathf.Clamp(Mathf.FloorToInt((anchor.x - minX) * invSpanX * grid), 0, grid - 1);
                    int cz = Mathf.Clamp(Mathf.FloorToInt((anchor.z - minZ) * invSpanZ * grid), 0, grid - 1);
                    int cellIdx = cz * grid + cx;

                    float patchW = SceneryNoise.Range(rng, 3.2f, 7.8f);
                    float patchR = patchW * 0.5f;
                    float aspect = SceneryNoise.Range(rng, 0.65f, 1.35f);
                    float yaw = SceneryNoise.Range(rng, 0f, Mathf.PI * 2f);
                    float cosY = Mathf.Cos(yaw);
                    float sinY = Mathf.Sin(yaw);

                    int ecoType = patchIdx % 4;
                    if (ecoType <= 1)
                    {
                        SceneryMeshBuilder lb = patchLeafCells[cellIdx];
                        if (lb == null) { lb = new SceneryMeshBuilder(); patchLeafCells[cellIdx] = lb; }

                        int cards = isBest ? rng.Next(11, 18) : rng.Next(7, 12);
                        Color driftFlower = driftFlowerTints[patchIdx % driftFlowerTints.Length];
                        bool flowerDrift = !isDirtTrack && (ecoType == 0);

                        for (int c = 0; c < cards; c++)
                        {
                            float a = SceneryNoise.Range(rng, 0f, Mathf.PI * 2f);
                            float rFrac = Mathf.Sqrt((float)rng.NextDouble());
                            float lx = Mathf.Cos(a) * patchR * rFrac;
                            float lz = Mathf.Sin(a) * patchR * aspect * rFrac;
                            float wx = anchor.x + lx * cosY - lz * sinY;
                            float wz = anchor.z + lx * sinY + lz * cosY;
                            Vector3 probe = new Vector3(wx, 0f, wz);
                            if (!field.IsClearOfRoad(probe, half + 3.4f) || IsInsideAnyPond(ponds, wx, wz, 2.0f)) continue;

                            float gy = field.SampleVisualY(wx, wz);
                            Vector3 foot = new Vector3(wx, gy - 0.04f, wz);
                            float coreBoost = Mathf.Lerp(1.12f, 0.72f, rFrac);
                            float az = SceneryNoise.Range(rng, 0f, Mathf.PI * 2f);
                            Vector3 sideDir = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));

                            int cardKind;
                            Color cardTint;
                            float cardH;
                            if (flowerDrift && (c % 3 == 0))
                            {
                                cardKind = RealPlants.CardFlowers;
                                cardTint = SceneryNoise.JitterColor(driftFlower, 0.04f, rng);
                                cardH = SceneryNoise.Range(rng, 0.48f, 0.78f) * coreBoost;
                            }
                            else if (c % 4 == 1)
                            {
                                cardKind = RealPlants.CardBroadWeed;
                                cardTint = SceneryNoise.JitterColor(tallGrassTint, 0.05f, rng);
                                cardH = SceneryNoise.Range(rng, 0.40f, 0.64f) * coreBoost;
                            }
                            else
                            {
                                cardKind = isDirtTrack && (c % 2 == 0) ? RealPlants.CardDryGrass : RealPlants.CardLongGrass;
                                cardTint = SceneryNoise.JitterColor(tallGrassTint, 0.05f, rng);
                                cardH = SceneryNoise.Range(rng, 0.56f, 0.94f) * coreBoost;
                            }
                            float cardW = SceneryNoise.Range(rng, 0.75f, 1.18f) * coreBoost;
                            Vector3 up = Vector3.up * cardH + new Vector3(-sideDir.z, 0f, sideDir.x) * SceneryNoise.Range(rng, -0.10f, 0.10f);
                            lb.AddLeafCard(foot, up, sideDir * cardW, cardKind, cardTint,
                                foot - Vector3.up * 8.0f, swayFoot: 0f, swayTop: 0.52f, shade: 0.10f, bend: 0);
                        }
                    }
                    else if (ecoType == 2)
                    {
                        SceneryMeshBuilder gm = groundMatCells[cellIdx];
                        if (gm == null) { gm = new SceneryMeshBuilder(); groundMatCells[cellIdx] = gm; }
                        AddOrganicGroundMat(gm, anchor, patchR * 0.92f, patchR * 0.92f * aspect, yaw,
                            liftY: 0.035f, dropEdgeY: -0.04f, surf: RealLook.Grass, surfTint: 0.45f, shade: 0.12f,
                            centerCol: cloverCenter, edgeCol: cloverEdge, field: field, seed: layoutSeed + patchIdx * 37);

                        SceneryMeshBuilder lb = patchLeafCells[cellIdx];
                        if (lb == null) { lb = new SceneryMeshBuilder(); patchLeafCells[cellIdx] = lb; }
                        int cloverTufts = isBest ? 6 : 4;
                        for (int c = 0; c < cloverTufts; c++)
                        {
                            float a = SceneryNoise.Range(rng, 0f, Mathf.PI * 2f);
                            float rF = SceneryNoise.Range(rng, 0.08f, 0.68f);
                            float wx = anchor.x + Mathf.Cos(a) * patchR * rF;
                            float wz = anchor.z + Mathf.Sin(a) * patchR * aspect * rF;
                            float gy = field.SampleVisualY(wx, wz);
                            Vector3 foot = new Vector3(wx, gy - 0.02f, wz);
                            float az = SceneryNoise.Range(rng, 0f, Mathf.PI * 2f);
                            Vector3 sDir = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));
                            bool whiteClover = !isDirtTrack && (c & 1) == 0;
                            lb.AddLeafCard(foot, Vector3.up * SceneryNoise.Range(rng, 0.24f, 0.38f), sDir * SceneryNoise.Range(rng, 0.60f, 0.88f),
                                whiteClover ? RealPlants.CardFlowers : RealPlants.CardBroadWeed,
                                whiteClover ? new Color(0.92f, 0.95f, 0.86f) : new Color(0.74f, 0.88f, 0.64f),
                                foot - Vector3.up * 8.0f, swayFoot: 0f, swayTop: 0.28f, shade: 0.14f, bend: 0);
                        }
                    }
                    else
                    {
                        SceneryMeshBuilder gm = groundMatCells[cellIdx];
                        if (gm == null) { gm = new SceneryMeshBuilder(); groundMatCells[cellIdx] = gm; }
                        AddOrganicGroundMat(gm, anchor, patchR * 1.10f, patchR * 1.10f * aspect, yaw,
                            liftY: 0.028f, dropEdgeY: -0.04f, surf: RealLook.DryGrass, surfTint: 0.44f, shade: 0.10f,
                            centerCol: grazedCenter, edgeCol: grazedEdge, field: field, seed: layoutSeed + patchIdx * 53);

                        Vector3 mPos = anchor + new Vector3(SceneryNoise.Range(rng, -1.2f, 1.2f), 0f, SceneryNoise.Range(rng, -1.2f, 1.2f));
                        mPos.y = field.SampleVisualY(mPos.x, mPos.z);
                        microBaker.Add(GreenWorldMeshes.MeadowMolehillCluster(patchIdx & 1), mPos,
                            Quaternion.Euler(0f, SceneryNoise.Range(rng, 0f, 360f), 0f),
                            Vector3.one * SceneryNoise.Range(rng, 0.85f, 1.22f), normalUpBias: 0.25f);

                        if ((patchIdx & 1) == 0)
                        {
                            Vector3 stPos = anchor + new Vector3(SceneryNoise.Range(rng, -2.2f, 2.2f), 0f, SceneryNoise.Range(rng, -2.2f, 2.2f));
                            if (field.IsClearOfRoad(stPos, half + 4.2f))
                            {
                                stPos.y = field.SampleVisualY(stPos.x, stPos.z);
                                microBaker.Add(GreenWorldMeshes.MeadowFieldStoneCluster((patchIdx >> 1) & 1), stPos,
                                    Quaternion.Euler(0f, SceneryNoise.Range(rng, 0f, 360f), 0f),
                                    Vector3.one * SceneryNoise.Range(rng, 0.85f, 1.25f), normalUpBias: 0.20f);
                            }
                        }
                    }
                }
            }

            // 1E. Worn narrow sheep paths snaking across the slopes behind the fence (0.7..0.95 m trodden dirt trails)!
            Color sheepPathCol = new Color(0.54f, 0.45f, 0.33f);
            Color sheepPathEdge = new Color(0.38f, 0.44f, 0.26f);
            int pathCount = isBest ? 8 : 5;
            int pathStep = Mathf.Max(18, n / pathCount);
            for (int i = 10; i < n; i += pathStep)
            {
                int side = ((i / pathStep) & 1) == 0 ? 1 : -1;
                Vector3 fwd = centers[(i + 1) % n] - centers[i];
                fwd.y = 0f;
                if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
                fwd.Normalize();
                Vector3 outDir = rights[i] * side;

                Vector3 start = centers[i] + outDir * (half + SceneryNoise.Range(rng, 6.5f, 15.0f));
                if (!field.IsClearOfRoad(start, half + 5.5f) || IsInsideAnyPond(ponds, start.x, start.z, 5.0f)) continue;

                int cx = Mathf.Clamp(Mathf.FloorToInt((start.x - minX) * invSpanX * grid), 0, grid - 1);
                int cz = Mathf.Clamp(Mathf.FloorToInt((start.z - minZ) * invSpanZ * grid), 0, grid - 1);
                int cellIdx = cz * grid + cx;
                SceneryMeshBuilder gm = groundMatCells[cellIdx];
                if (gm == null) { gm = new SceneryMeshBuilder(); groundMatCells[cellIdx] = gm; }

                const int segs = 10;
                float segLen = SceneryNoise.Range(rng, 2.4f, 3.6f);
                Vector3 curDir = (fwd * SceneryNoise.Range(rng, 0.55f, 0.90f) + outDir * SceneryNoise.Range(rng, 0.35f, 0.85f)).normalized;
                float phase = SceneryNoise.Range(rng, 0f, 6.28f);
                Vector3 cur = start;
                Vector3 prevL = Vector3.zero, prevR = Vector3.zero;
                bool hasPrev = false;

                SetWallSurf(gm, RealLook.DirtRoad, tint: 0.52f, turn: false, shade: 0.14f);
                for (int s = 0; s <= segs; s++)
                {
                    if (!field.IsClearOfRoad(cur, half + 4.5f) || !field.IsClearOfShortcut(cur, 6.5f)
                        || IsInsideAnyPond(ponds, cur.x, cur.z, 3.0f) || IsNearLane(lane, cur.x, cur.z, 3.5f))
                        break;

                    Vector3 perp = Vector3.Cross(Vector3.up, curDir).normalized;
                    float hw = 0.42f * (0.85f + 0.30f * Mathf.Sin(s * 1.1f + phase));
                    Vector3 pL = cur - perp * hw;
                    Vector3 pR = cur + perp * hw;
                    pL.y = field.SampleVisualY(pL.x, pL.z) + 0.036f;
                    pR.y = field.SampleVisualY(pR.x, pR.z) + 0.036f;

                    if (hasPrev)
                    {
                        Color cStart = s == 1 ? sheepPathEdge : sheepPathCol;
                        Color cEnd   = s == segs ? sheepPathEdge : sheepPathCol;
                        AddFarmFieldQuad(gm, prevL, pL, pR, prevR, cStart, cEnd, cEnd, cStart, uvScale: 1.0f);
                    }
                    prevL = pL; prevR = pR; hasPrev = true;

                    float turn = Mathf.Sin(s * 0.72f + phase) * 18f;
                    curDir = (Quaternion.Euler(0f, turn, 0f) * curDir).normalized;
                    cur += curDir * segLen;
                }

                Vector3 stoneP = start + outDir * 1.4f;
                if (field.IsClearOfRoad(stoneP, half + 4.8f))
                {
                    stoneP.y = field.SampleVisualY(stoneP.x, stoneP.z);
                    microBaker.Add(GreenWorldMeshes.MeadowFieldStoneCluster(i & 1), stoneP,
                        Quaternion.Euler(0f, SceneryNoise.Range(rng, 0f, 360f), 0f), Vector3.one, normalUpBias: 0.20f);
                }
            }

            // Emit LODGroup-culled tall-grass/flower patch chunks & slope ground/micro chunks!
            var patchRoot = Build.Empty("MeadowReal_Patches", root).transform;
            Material leafMat = RealLook.Leaves();
            float patchCullDist = isBest ? 78f : 46f;
            for (int cz = 0; cz < grid; cz++)
            {
                for (int cx = 0; cx < grid; cx++)
                {
                    int idx = cz * grid + cx;
                    SceneryMeshBuilder lb = patchLeafCells[idx];
                    if (lb != null && lb.TriangleCount > 0)
                    {
                        Mesh lm = lb.ToMesh("MeadowPatch_" + cx + "_" + cz);
                        Mesh leafOnly = ExtractSingleSubmeshLeaves(lm, "MeadowPatchLeaf_" + cx + "_" + cz);
                        Build.SafeDestroy(lm);
                        if (leafOnly != null)
                        {
                            var go = new GameObject("MeadowPatch_" + cx + "_" + cz);
                            go.transform.SetParent(patchRoot, false);
                            var mf = go.AddComponent<MeshFilter>();
                            mf.sharedMesh = leafOnly;
                            var mr = go.AddComponent<MeshRenderer>();
                            mr.sharedMaterial = leafMat;
                            mr.shadowCastingMode = ShadowCastingMode.Off;
                            mr.receiveShadows = true;

                            var lodGroup = go.AddComponent<LODGroup>();
                            lodGroup.SetLODs(new[] { new LOD(0.01f, new Renderer[] { mr }) });
                            lodGroup.RecalculateBounds();
                            float size = Mathf.Max(1.0f, lodGroup.size);
                            float bias = Mathf.Max(0.25f, QualitySettings.lodBias);
                            float relH = Mathf.Clamp((size * bias) / (patchCullDist * 1.1547f), 0.01f, 0.95f);
                            lodGroup.SetLODs(new[] { new LOD(relH, new Renderer[] { mr }) });
                        }
                    }

                    SceneryMeshBuilder gm = groundMatCells[idx];
                    if (gm != null && gm.TriangleCount > 0)
                    {
                        SetWallSurf(gm, 0);
                        PlaceSceneryMesh("MeadowSlopeGround_" + cx + "_" + cz, detailTr,
                            gm.ToMesh("MeadowSlopeGround_" + cx + "_" + cz), mat,
                            Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
                    }
                }
            }
            microBaker.Emit("MeadowSlopeMicro", detailTr, mat, castShadows: false);

            // 2. Weathered English plank barns tucked in open outer meadows (no colliders, well clear of road!).
            int[] barnWps = { 44 % n, (n * 33) / 100, (n * 76) / 100 };
            int[] barnSides = { -1, 1, -1 };
            for (int k = 0; k < barnWps.Length; k++)
            {
                int wp = barnWps[k];
                Vector3 outDir = rights[wp] * barnSides[k];
                for (float off = 22f; off <= 46f; off += 6f)
                {
                    Vector3 cand = centers[wp] + outDir * (half + off);
                    if (!field.IsClearOfRoad(cand, half + 16f) || !field.IsClearOfShortcut(cand, 15f)) continue;
                    if (IsInsideAnyPond(ponds, cand.x, cand.z, 9f) || IsNearLane(lane, cand.x, cand.z, 9f)) continue;
                    if (!HasSpace(placed, cand.x, cand.z, 9.5f)) continue;

                    cand.y = field.SampleVisualY(cand.x, cand.z);
                    Quaternion rot = Quaternion.LookRotation(-outDir, Vector3.up) * Quaternion.Euler(0f, SceneryNoise.Range(rng, -22f, 22f), 0f);
                    PlaceSceneryMesh("MeadowPlankBarn", shadowTr, GreenWorldMeshes.MeadowPlankBarn(k & 1), mat, cand, rot, Vector3.one, true);
                    placed.Add(new PlacedFootprint(cand.x, cand.z, 7.5f));

                    // Park a wooden country cart beside the plank barn!
                    Vector3 cartPos = cand + (rot * Vector3.right) * 6.4f + (rot * Vector3.forward) * 2.5f;
                    if (field.IsClearOfRoad(cartPos, half + 8.5f) && !IsInsideAnyPond(ponds, cartPos.x, cartPos.z, 3.5f) && HasSpace(placed, cartPos.x, cartPos.z, 2.5f))
                    {
                        cartPos.y = field.SampleVisualY(cartPos.x, cartPos.z);
                        PlaceSceneryMesh("MeadowWoodenCart", shadowTr, GreenWorldMeshes.WoodenFarmCart(k & 1), mat,
                            cartPos, rot * Quaternion.Euler(0f, SceneryNoise.Range(rng, 25f, 65f), 0f), Vector3.one, true);
                        placed.Add(new PlacedFootprint(cartPos.x, cartPos.z, 2.4f));
                    }
                    break;
                }
            }

            // 3. Classic English five-bar oak farm gates standing at field entrances along the country lane (no colliders).
            int gateStep = Mathf.Max(26, n / 7);
            for (int i = 15; i < n; i += gateStep)
            {
                int side = ((i / gateStep) & 1) == 0 ? -1 : 1;
                Vector3 p = centers[i] + rights[i] * (side * (half + SceneryNoise.Range(rng, 7.5f, 13.5f)));
                if (!field.IsClearOfRoad(p, half + 6.8f) || !field.IsClearOfShortcut(p, 8.5f)) continue;
                if (IsInsideAnyPond(ponds, p.x, p.z, 4.5f) || !HasSpace(placed, p.x, p.z, 3.2f)) continue;

                p.y = field.SampleVisualY(p.x, p.z);
                Vector3 fwd = centers[(i + 1) % n] - centers[i];
                fwd.y = 0f;
                if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
                Quaternion rot = Quaternion.LookRotation(rights[i] * -side, Vector3.up) * Quaternion.Euler(0f, SceneryNoise.Range(rng, -15f, 15f), 0f);
                PlaceSceneryMesh("MeadowFiveBarGate", shadowTr, GreenWorldMeshes.MeadowFiveBarGate((i / gateStep) & 1), mat, p, rot, Vector3.one, true);
                placed.Add(new PlacedFootprint(p.x, p.z, 2.8f));
            }

            // 4. Galvanized milk churns on low roadside wooden stands near lane corners (no colliders).
            int churnStep = Mathf.Max(30, n / 6);
            for (int i = 20; i < n; i += churnStep)
            {
                int side = ((i / churnStep) & 1) == 0 ? 1 : -1;
                Vector3 p = centers[i] + rights[i] * (side * (half + SceneryNoise.Range(rng, 4.6f, 6.8f)));
                if (!field.IsClearOfRoad(p, half + 4.2f) || !field.IsClearOfShortcut(p, 6.0f)) continue;
                if (IsInsideAnyPond(ponds, p.x, p.z, 3.0f) || !HasSpace(placed, p.x, p.z, 1.8f)) continue;

                p.y = field.SampleVisualY(p.x, p.z);
                Quaternion rot = Quaternion.LookRotation(-rights[i] * side, Vector3.up) * Quaternion.Euler(0f, SceneryNoise.Range(rng, -20f, 20f), 0f);
                PlaceSceneryMesh("MilkChurns", shadowTr, GreenWorldMeshes.MilkChurnCluster((i / churnStep) & 1), mat, p, rot, Vector3.one, true);
                placed.Add(new PlacedFootprint(p.x, p.z, 1.6f));
            }

            // 5. Round straw bales & wooden country carts dotted in sunlit meadow paddocks (no colliders).
            int baleStep = Mathf.Max(28, n / 6);
            for (int i = 28; i < n; i += baleStep)
            {
                int side = ((i / baleStep) & 1) == 0 ? 1 : -1;
                Vector3 p = centers[i] + rights[i] * (side * (half + SceneryNoise.Range(rng, 14f, 32f)));
                if (!field.IsClearOfRoad(p, half + 11.5f) || !field.IsClearOfShortcut(p, 11f)) continue;
                if (IsInsideAnyPond(ponds, p.x, p.z, 5.0f) || IsNearLane(lane, p.x, p.z, 5.5f) || !HasSpace(placed, p.x, p.z, 3.8f)) continue;

                p.y = field.SampleVisualY(p.x, p.z);
                int bv = ((i / baleStep) % 3 == 0) ? 1 : 0;
                PlaceSceneryMesh("MeadowStrawBale", shadowTr, GreenWorldMeshes.HayBaleRound(bv), mat,
                    p, Quaternion.Euler(0f, SceneryNoise.Range(rng, 0f, 360f), 0f), Vector3.one * SceneryNoise.Range(rng, 0.95f, 1.12f), true);
                placed.Add(new PlacedFootprint(p.x, p.z, 2.8f));
            }
        }

        static bool HasFarmCropClearance(List<PlacedFootprint> placed, float x, float z)
        {
            for (int i = 0; i < placed.Count; i++)
            {
                float r = placed[i].Radius;
                if (r < 2.6f) continue; // let crops grow up around small fence posts & bales; clear barns, silos, trees & tractors
                float dx = x - placed[i].X;
                float dz = z - placed[i].Z;
                float minD = r + 0.65f;
                if (dx * dx + dz * dz < minD * minD) return false;
            }
            return true;
        }

        static void AddFarmFieldQuad(SceneryMeshBuilder b,
                                     Vector3 p00, Vector3 p01, Vector3 p11, Vector3 p10,
                                     Color c00, Color c01, Color c11, Color c10,
                                     float uvScale)
        {
            Vector3 nA = Vector3.Cross(p01 - p00, p11 - p00);
            Vector3 nB = Vector3.Cross(p11 - p00, p10 - p00);
            Vector3 n = (nA + nB);
            n = n.sqrMagnitude > 1e-8f ? n.normalized : Vector3.up;
            if (n.y < 0f)
            {
                n = -n;
                b.AddSmoothQuadWithUV(p00, p10, p11, p01, n, n, n, n, c00, c10, c11, c01,
                    new Vector2(p00.x * uvScale, p00.z * uvScale),
                    new Vector2(p10.x * uvScale, p10.z * uvScale),
                    new Vector2(p11.x * uvScale, p11.z * uvScale),
                    new Vector2(p01.x * uvScale, p01.z * uvScale));
            }
            else
            {
                b.AddSmoothQuadWithUV(p00, p01, p11, p10, n, n, n, n, c00, c01, c11, c10,
                    new Vector2(p00.x * uvScale, p00.z * uvScale),
                    new Vector2(p01.x * uvScale, p01.z * uvScale),
                    new Vector2(p11.x * uvScale, p11.z * uvScale),
                    new Vector2(p10.x * uvScale, p10.z * uvScale));
            }
        }

        /// <summary>Standing wheat along a line: cards side by side, each about as wide as high, so that the ears keep their shape.</summary>
        static void AddWheatStrip(SceneryMeshBuilder gb, System.Random rng, Vector3 foot, Vector3 along, float length, int count,
                                  float hLo, float hHi, Vector3 lean, float swayFoot, float shade, Color tintA, Color tintB)
        {
            float w = length / count;
            for (int i = 0; i < count; i++)
            {
                Vector3 p = foot + along * (((i + 0.5f) / count - 0.5f) * length + SceneryNoise.Range(rng, -0.10f, 0.10f));
                float flip = rng.NextDouble() < 0.5 ? -1f : 1f;
                gb.AddLeafCard(p, Vector3.up * SceneryNoise.Range(rng, hLo, hHi) + lean, along * (flip * w * 1.28f), RealPlants.CardGrain,
                    Color.Lerp(tintA, tintB, (float)rng.NextDouble()), p - Vector3.up * 8.0f, swayFoot, 0.58f, shade, 0);
            }
        }

        static void PlaceFarmRealDetails(Transform root, Transform shadowTr, Material mat, TrackDefinition def,
                                         float half, List<Vector3> centers, List<Vector3> rights,
                                         TrackField field, List<PlacedFootprint> placed, int layoutSeed)
        {
            int n = centers.Count;
            bool isBest = LookSettings.Current == LookTier.Best;
            var rng = new System.Random(layoutSeed ^ 0xFA91);

            // 1. Natural muted roadside verge grass & weeds along farm fences (no stray orange grain tufts on lawn!).
            RealPlants.Scatter(root, def, centers, rights,
                from: 1.3f, to: 5.2f,
                kinds: new[] { RealPlants.CardGrass, RealPlants.CardDryGrass, RealPlants.CardBroadWeed, RealPlants.CardFlowers },
                perMetre: isBest ? 1.85f : 1.0f,
                tint: new Color(0.86f, 0.85f, 0.72f),
                groundY: p => field.SampleVisualY(p.x, p.z));

            // 2. Closed Harvest Fields parcels within 90 m (62 m Balanced):
            //    - cropKind 0 (ripe wheat): slightly uneven closed raised slab (0.55..0.70 m, Thatch small tile,
            //      desaturated ripe wheat 0.72 0.60 0.36) + tractor tramline gaps + standing CardGrain ear rows
            //      along edges and every 2.5 m inside.
            //    - cropKind 2 (ploughed): continuous brown Soil furrow ridges.
            //    - cropKind 3 (stubble): closed pale DryGrass cut-stubble sheet with swath streaks.
            const float cosA = 0.9455f;
            const float sinA = 0.3256f;
            const float cellW = 62f;
            const float cellH = 52f;
            Vector3 dirRx = new Vector3(cosA, 0f, -sinA);
            Vector3 dirRz = new Vector3(sinA, 0f,  cosA);

            float maxSlabDist = isBest ? 90f : 62f;
            float maxCardDist = isBest ? 66f : 42f;
            float maxFurrowDist = isBest ? 74f : 48f;
            float maxStubbleDist = isBest ? 82f : 54f;

            float pad = maxSlabDist + 4f;
            float minX = field.TrackMin.x - pad;
            float maxX = field.TrackMax.x + pad;
            float minZ = field.TrackMin.z - pad;
            float maxZ = field.TrackMax.z + pad;

            float rMinX = float.MaxValue, rMaxX = float.MinValue;
            float rMinZ = float.MaxValue, rMaxZ = float.MinValue;
            Vector2[] bCorners = { new Vector2(minX, minZ), new Vector2(maxX, minZ), new Vector2(maxX, maxZ), new Vector2(minX, maxZ) };
            for (int c = 0; c < 4; c++)
            {
                float rx = bCorners[c].x * cosA - bCorners[c].y * sinA;
                float rz = bCorners[c].x * sinA + bCorners[c].y * cosA;
                if (rx < rMinX) rMinX = rx; if (rx > rMaxX) rMaxX = rx;
                if (rz < rMinZ) rMinZ = rz; if (rz > rMaxZ) rMaxZ = rz;
            }

            const float step = 2.5f;
            int nrx = Mathf.Max(2, Mathf.CeilToInt((rMaxX - rMinX) / step));
            int nrz = Mathf.Max(2, Mathf.CeilToInt((rMaxZ - rMinZ) / step));
            // Cap grid size safely for oversized custom tracks so memory & build time stay bounded.
            float stepActual = step;
            if (nrx > 220 || nrz > 220)
            {
                float scale = Mathf.Max(nrx / 220f, nrz / 220f);
                stepActual = step * scale;
                nrx = Mathf.Max(2, Mathf.CeilToInt((rMaxX - rMinX) / stepActual));
                nrz = Mathf.Max(2, Mathf.CeilToInt((rMaxZ - rMinZ) / stepActual));
            }

            // Cell classification: 0 = empty, 1 = wheat slab, 2 = wheat tractor tramline gap, 3 = ploughed soil, 4 = pale stubble
            var cellKind = new byte[nrx * nrz];
            var cellDist = new float[nrx * nrz];
            var cellAlongX = new byte[nrx * nrz];

            for (int iz = 0; iz < nrz; iz++)
            {
                float rz = rMinZ + (iz + 0.5f) * stepActual;
                int rowOff = iz * nrx;
                for (int ix = 0; ix < nrx; ix++)
                {
                    float rx = rMinX + (ix + 0.5f) * stepActual;
                    float wx = rx * cosA + rz * sinA;
                    float wz = -rx * sinA + rz * cosA;

                    float dist, baseY;
                    int nearWp;
                    field.QueryTrack(wx, wz, out dist, out baseY, out nearWp);
                    cellDist[rowOff + ix] = dist;
                    if (dist < half + 3.7f || dist > maxSlabDist) continue;

                    int cropKind;
                    float stripe, fieldMask;
                    GreenWorldLayout.SampleFarmField(wx, wz, layoutSeed, out cropKind, out stripe, out fieldMask);
                    if (cropKind == 1 || fieldMask < 0.14f) continue;

                    Vector3 probe = new Vector3(wx, 0f, wz);
                    if (!field.IsClearOfRoad(probe, half + 3.5f) || !field.IsClearOfShortcut(probe, 6.0f)) continue;
                    if (!HasFarmCropClearance(placed, wx, wz)) continue;

                    int pIx = Mathf.FloorToInt(rx / cellW);
                    int pIz = Mathf.FloorToInt(rz / cellH);
                    bool alongX = ((pIx + pIz) & 1) == 0;
                    cellAlongX[rowOff + ix] = alongX ? (byte)1 : (byte)0;

                    if (cropKind == 0)
                    {
                        float across = alongX ? (rz - pIz * cellH) : (rx - pIx * cellW);
                        float tramMod = ((across % 15.0f) + 15.0f) % 15.0f;
                        // Leave twin-wheel tractor tramlines (~2.4 m wide) every 15 m across the wheat field!
                        bool isTram = tramMod >= 6.4f && tramMod < 8.8f && fieldMask > 0.35f;
                        cellKind[rowOff + ix] = isTram ? (byte)2 : (byte)1;
                    }
                    else if (cropKind == 2 && dist <= maxFurrowDist)
                    {
                        cellKind[rowOff + ix] = 3;
                    }
                    else if (cropKind == 3 && dist <= maxStubbleDist)
                    {
                        cellKind[rowOff + ix] = 4;
                    }
                }
            }

            const int grid = 4;
            float invSpanX = 1f / Mathf.Max(1f, maxX - minX);
            float invSpanZ = 1f / Mathf.Max(1f, maxZ - minZ);
            var solidCells = new SceneryMeshBuilder[grid * grid];
            var grainCells = new SceneryMeshBuilder[grid * grid];

            // Ripe wheat palette: desaturated golden wheat (0.72, 0.60, 0.36) — never bright orange!
            Color wheatMain  = new Color(0.72f, 0.60f, 0.36f);
            Color wheatCrest = new Color(0.77f, 0.65f, 0.41f);
            Color wheatEdge  = new Color(0.56f, 0.46f, 0.27f);
            Color tramCol    = new Color(0.45f, 0.38f, 0.24f);
            Color grainCardA = new Color(1.00f, 0.97f, 0.88f);
            Color grainCardB = new Color(0.88f, 0.83f, 0.70f);
            Color soilDark   = new Color(0.24f, 0.17f, 0.11f);
            Color soilTop    = new Color(0.42f, 0.31f, 0.21f);
            Color stubbleA   = new Color(0.76f, 0.71f, 0.56f);
            Color stubbleB   = new Color(0.68f, 0.63f, 0.48f);
            Color stubbleRim = new Color(0.58f, 0.54f, 0.41f);

            // Cache corner terrain heights lazily for shared slab vertices.
            int vxCount = nrx + 1;
            int vzCount = nrz + 1;
            var groundCache = new float[vxCount * vzCount];
            var groundValid = new byte[vxCount * vzCount];

            System.Func<int, int, float> sampleCornerY = (gx, gz) =>
            {
                int vIdx = gz * vxCount + gx;
                if (groundValid[vIdx] != 0) return groundCache[vIdx];
                float rx = rMinX + gx * stepActual;
                float rz = rMinZ + gz * stepActual;
                float wx = rx * cosA + rz * sinA;
                float wz = -rx * sinA + rz * cosA;
                float gy = field.SampleVisualY(wx, wz);
                groundCache[vIdx] = gy;
                groundValid[vIdx] = 1;
                return gy;
            };

            System.Func<int, int, byte, bool> isInteriorCorner = (gx, gz, targetKind) =>
            {
                for (int dz = -1; dz <= 0; dz++)
                {
                    int cz = gz + dz;
                    if (cz < 0 || cz >= nrz) return false;
                    for (int dx = -1; dx <= 0; dx++)
                    {
                        int cx = gx + dx;
                        if (cx < 0 || cx >= nrx) return false;
                        if (cellKind[cz * nrx + cx] != targetKind) return false;
                    }
                }
                return true;
            };

            for (int iz = 0; iz < nrz; iz++)
            {
                float rz0 = rMinZ + iz * stepActual;
                float rz1 = rz0 + stepActual;
                float rzMid = 0.5f * (rz0 + rz1);
                int rowOff = iz * nrx;

                for (int ix = 0; ix < nrx; ix++)
                {
                    byte kind = cellKind[rowOff + ix];
                    if (kind == 0) continue;

                    float rx0 = rMinX + ix * stepActual;
                    float rx1 = rx0 + stepActual;
                    float rxMid = 0.5f * (rx0 + rx1);
                    float wxMid = rxMid * cosA + rzMid * sinA;
                    float wzMid = -rxMid * sinA + rzMid * cosA;
                    float dist = cellDist[rowOff + ix];

                    int chunkX = Mathf.Clamp(Mathf.FloorToInt((wxMid - minX) * invSpanX * grid), 0, grid - 1);
                    int chunkZ = Mathf.Clamp(Mathf.FloorToInt((wzMid - minZ) * invSpanZ * grid), 0, grid - 1);
                    int cellIdx = chunkZ * grid + chunkX;

                    SceneryMeshBuilder sb = solidCells[cellIdx];
                    if (sb == null) { sb = new SceneryMeshBuilder(); solidCells[cellIdx] = sb; }

                    float wx00 = rx0 * cosA + rz0 * sinA, wz00 = -rx0 * sinA + rz0 * cosA;
                    float wx10 = rx1 * cosA + rz0 * sinA, wz10 = -rx1 * sinA + rz0 * cosA;
                    float wx11 = rx1 * cosA + rz1 * sinA, wz11 = -rx1 * sinA + rz1 * cosA;
                    float wx01 = rx0 * cosA + rz1 * sinA, wz01 = -rx0 * sinA + rz1 * cosA;

                    float g00 = sampleCornerY(ix,     iz);
                    float g10 = sampleCornerY(ix + 1, iz);
                    float g11 = sampleCornerY(ix + 1, iz + 1);
                    float g01 = sampleCornerY(ix,     iz + 1);

                    bool alongX = cellAlongX[rowOff + ix] != 0;
                    Vector3 rowDir = alongX ? dirRx : dirRz;
                    Vector3 perpDir = alongX ? dirRz : dirRx;

                    if (kind == 1)
                    {
                        // Closed slightly uneven raised ripe wheat slab (0.55..0.70 m high, Thatch at small tile ~1.4 m!).
                        bool in00 = isInteriorCorner(ix,     iz,     1);
                        bool in10 = isInteriorCorner(ix + 1, iz,     1);
                        bool in11 = isInteriorCorner(ix + 1, iz + 1, 1);
                        bool in01 = isInteriorCorner(ix,     iz + 1, 1);

                        float h00 = in00 ? (0.55f + 0.15f * SceneryNoise.Fbm2D(wx00 * 0.09f, wz00 * 0.09f, 2, layoutSeed + 911)) : -0.05f;
                        float h10 = in10 ? (0.55f + 0.15f * SceneryNoise.Fbm2D(wx10 * 0.09f, wz10 * 0.09f, 2, layoutSeed + 911)) : -0.05f;
                        float h11 = in11 ? (0.55f + 0.15f * SceneryNoise.Fbm2D(wx11 * 0.09f, wz11 * 0.09f, 2, layoutSeed + 911)) : -0.05f;
                        float h01 = in01 ? (0.55f + 0.15f * SceneryNoise.Fbm2D(wx01 * 0.09f, wz01 * 0.09f, 2, layoutSeed + 911)) : -0.05f;

                        Color c00 = in00 ? Color.Lerp(wheatMain, wheatCrest, (h00 - 0.55f) * 6.5f) : wheatEdge;
                        Color c10 = in10 ? Color.Lerp(wheatMain, wheatCrest, (h10 - 0.55f) * 6.5f) : wheatEdge;
                        Color c11 = in11 ? Color.Lerp(wheatMain, wheatCrest, (h11 - 0.55f) * 6.5f) : wheatEdge;
                        Color c01 = in01 ? Color.Lerp(wheatMain, wheatCrest, (h01 - 0.55f) * 6.5f) : wheatEdge;

                        bool anyEdge = !(in00 && in10 && in11 && in01);
                        SetWallSurf(sb, RealLook.Thatch, tint: 0.36f, turn: false, shade: anyEdge ? 0.18f : 0.05f);
                        AddFarmFieldQuad(sb,
                            new Vector3(wx00, g00 + h00, wz00),
                            new Vector3(wx01, g01 + h01, wz01),
                            new Vector3(wx11, g11 + h11, wz11),
                            new Vector3(wx10, g10 + h10, wz10),
                            c00, c01, c11, c10, uvScale: 1.45f);

                        // Standing grain ear cards along parcel edges/tramlines AND every 2.5 m inside!
                        if (dist <= maxCardDist)
                        {
                            SceneryMeshBuilder gb = grainCells[cellIdx];
                            if (gb == null) { gb = new SceneryMeshBuilder(); grainCells[cellIdx] = gb; }

                            float gyMid = 0.25f * (g00 + g10 + g11 + g01);
                            bool edgeL = (ix == 0) || cellKind[rowOff + ix - 1] != 1;
                            bool edgeR = (ix == nrx - 1) || cellKind[rowOff + ix + 1] != 1;
                            bool edgeD = (iz == 0) || cellKind[(iz - 1) * nrx + ix] != 1;
                            bool edgeU = (iz == nrz - 1) || cellKind[(iz + 1) * nrx + ix] != 1;
                            bool onBoundary = edgeL || edgeR || edgeD || edgeU;

                            if (onBoundary)
                            {
                                // Standing wheat ear fringe right along the outer slab border & tramline walls!
                                Vector3 edgeTan = (edgeL || edgeR) ? dirRz : dirRx;
                                Vector3 edgeOut = Vector3.zero;
                                if (edgeL) edgeOut -= dirRx;
                                if (edgeR) edgeOut += dirRx;
                                if (edgeD) edgeOut -= dirRz;
                                if (edgeU) edgeOut += dirRz;
                                if (edgeOut.sqrMagnitude > 1e-4f) edgeOut.Normalize();

                                Vector3 foot = new Vector3(wxMid, gyMid - 0.04f, wzMid) + edgeOut * (stepActual * 0.26f);
                                AddWheatStrip(gb, rng, foot, edgeTan, stepActual, dist < 44f ? 3 : 2, 0.94f, 1.18f,
                                    edgeOut * 0.09f, 0f, 0.10f, grainCardA, grainCardB);
                            }
                            else
                            {
                                // Two rows in every cell near the road, one further out.
                                int rows = dist < 28f ? 2 : 1;
                                for (int r = 0; r < rows; r++)
                                {
                                    float off = (rows == 1 ? 0f : (r == 0 ? -0.62f : 0.62f)) + SceneryNoise.Range(rng, -0.24f, 0.24f);
                                    AddWheatStrip(gb, rng, new Vector3(wxMid, gyMid + 0.24f, wzMid) + perpDir * off, rowDir, stepActual,
                                        dist < 44f ? 3 : 2, 0.68f, 0.90f, perpDir * SceneryNoise.Range(rng, -0.10f, 0.10f), 0.08f, 0.08f,
                                        grainCardA, grainCardB);
                                }
                            }
                        }
                    }
                    else if (kind == 2)
                    {
                        // Tractor wheel-track tramline gap: pressed earth/straw floor sitting low between raised wheat blocks!
                        SetWallSurf(sb, RealLook.DryGrass, tint: 0.48f, turn: false, shade: 0.28f);
                        AddFarmFieldQuad(sb,
                            new Vector3(wx00, g00 + 0.04f, wz00),
                            new Vector3(wx01, g01 + 0.04f, wz01),
                            new Vector3(wx11, g11 + 0.04f, wz11),
                            new Vector3(wx10, g10 + 0.04f, wz10),
                            tramCol, tramCol, tramCol, tramCol, uvScale: 1.0f);
                    }
                    else if (kind == 3)
                    {
                        // Continuous ploughed brown Soil furrow ridges (2 parallel ridges per 2.5 m strip!).
                        float gyMid = 0.25f * (g00 + g10 + g11 + g01);
                        float halfLen = stepActual * 0.52f;
                        float halfW = stepActual * 0.25f;
                        const float ridgeH = 0.21f;

                        SetWallSurf(sb, RealLook.Soil, tint: 0.54f, turn: false, shade: 0.16f);
                        for (int r = -1; r <= 1; r += 2)
                        {
                            Vector3 rc = new Vector3(wxMid, gyMid - 0.04f, wzMid) + perpDir * (r * halfW);
                            Vector3 cA = rc - rowDir * halfLen;
                            Vector3 cB = rc + rowDir * halfLen;
                            Vector3 lA = cA - perpDir * halfW;
                            Vector3 rA = cA + perpDir * halfW;
                            Vector3 tA = cA + Vector3.up * ridgeH;
                            Vector3 lB = cB - perpDir * halfW;
                            Vector3 rB = cB + perpDir * halfW;
                            Vector3 tB = cB + Vector3.up * ridgeH;

                            if (Vector3.Cross(tA - lA, tB - lA).y >= 0f)
                            {
                                sb.AddFlatQuad(lA, tA, tB, lB, soilDark, soilTop, soilTop, soilDark);
                                sb.AddFlatQuad(tA, rA, rB, tB, soilTop, soilDark, soilDark, soilTop);
                            }
                            else
                            {
                                sb.AddFlatQuad(lA, lB, tB, tA, soilDark, soilDark, soilTop, soilTop);
                                sb.AddFlatQuad(tA, tB, rB, rA, soilTop, soilTop, soilDark, soilDark);
                            }
                        }
                    }
                    else if (kind == 4)
                    {
                        // Harvested pale stubble parcel: closed pale DryGrass sheet with cut-swath stripes!
                        bool in00 = isInteriorCorner(ix,     iz,     4);
                        bool in10 = isInteriorCorner(ix + 1, iz,     4);
                        bool in11 = isInteriorCorner(ix + 1, iz + 1, 4);
                        bool in01 = isInteriorCorner(ix,     iz + 1, 4);

                        float h00 = in00 ? 0.11f : -0.04f;
                        float h10 = in10 ? 0.11f : -0.04f;
                        float h11 = in11 ? 0.11f : -0.04f;
                        float h01 = in01 ? 0.11f : -0.04f;

                        int swathIdx = alongX ? iz : ix;
                        Color swCol = (swathIdx & 1) == 0 ? stubbleA : stubbleB;
                        Color c00 = in00 ? swCol : stubbleRim;
                        Color c10 = in10 ? swCol : stubbleRim;
                        Color c11 = in11 ? swCol : stubbleRim;
                        Color c01 = in01 ? swCol : stubbleRim;

                        SetWallSurf(sb, RealLook.DryGrass, tint: 0.34f, turn: false, shade: 0.08f);
                        AddFarmFieldQuad(sb,
                            new Vector3(wx00, g00 + h00, wz00),
                            new Vector3(wx01, g01 + h01, wz01),
                            new Vector3(wx11, g11 + h11, wz11),
                            new Vector3(wx10, g10 + h10, wz10),
                            c00, c01, c11, c10, uvScale: 1.35f);

                        // Sparse pale stubble wisps near the road edge of harvested fields.
                        if (dist < 40f && ((ix + iz) % 3 == 0))
                        {
                            SceneryMeshBuilder gb = grainCells[cellIdx];
                            if (gb == null) { gb = new SceneryMeshBuilder(); grainCells[cellIdx] = gb; }
                            float gyMid = 0.25f * (g00 + g10 + g11 + g01);
                            Vector3 foot = new Vector3(wxMid + SceneryNoise.Range(rng, -0.5f, 0.5f), gyMid + 0.06f, wzMid + SceneryNoise.Range(rng, -0.5f, 0.5f));
                            gb.AddLeafCard(foot, Vector3.up * SceneryNoise.Range(rng, 0.28f, 0.42f), rowDir * 1.15f,
                                RealPlants.CardDryGrass, new Color(0.84f, 0.80f, 0.66f),
                                foot - Vector3.up * 8.0f, swayFoot: 0f, swayTop: 0.30f, shade: 0.12f, bend: 0);
                        }
                    }
                }
            }

            // Emit spatial LODGroup-culled grain-ear chunks & solid wheat/soil/stubble parcel slabs!
            var grainRoot = Build.Empty("FarmReal_GrainRows", root).transform;
            Material leafMat = RealLook.Leaves();
            float grainCullDist = isBest ? 84f : 50f;
            for (int cz = 0; cz < grid; cz++)
            {
                for (int cx = 0; cx < grid; cx++)
                {
                    int idx = cz * grid + cx;
                    SceneryMeshBuilder gb = grainCells[idx];
                    if (gb != null && gb.TriangleCount > 0)
                    {
                        Mesh gm = gb.ToMesh("FarmGrain_" + cx + "_" + cz);
                        Mesh leafOnly = ExtractSingleSubmeshLeaves(gm, "FarmGrainLeaf_" + cx + "_" + cz);
                        Build.SafeDestroy(gm);
                        if (leafOnly != null)
                        {
                            var go = new GameObject("FarmGrain_" + cx + "_" + cz);
                            go.transform.SetParent(grainRoot, false);
                            var mf = go.AddComponent<MeshFilter>();
                            mf.sharedMesh = leafOnly;
                            var mr = go.AddComponent<MeshRenderer>();
                            mr.sharedMaterial = leafMat;
                            mr.shadowCastingMode = ShadowCastingMode.Off;
                            mr.receiveShadows = true;

                            var lodGroup = go.AddComponent<LODGroup>();
                            lodGroup.SetLODs(new[] { new LOD(0.01f, new Renderer[] { mr }) });
                            lodGroup.RecalculateBounds();
                            float size = Mathf.Max(1.0f, lodGroup.size);
                            float bias = Mathf.Max(0.25f, QualitySettings.lodBias);
                            float relH = Mathf.Clamp((size * bias) / (grainCullDist * 1.1547f), 0.01f, 0.95f);
                            lodGroup.SetLODs(new[] { new LOD(relH, new Renderer[] { mr }) });
                        }
                    }

                    SceneryMeshBuilder sb = solidCells[idx];
                    if (sb != null && sb.TriangleCount > 0)
                    {
                        SetWallSurf(sb, 0);
                        PlaceSceneryMesh("FarmFieldParcels_" + cx + "_" + cz, shadowTr,
                            sb.ToMesh("FarmFieldParcels_" + cx + "_" + cz), mat,
                            Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
                    }
                }
            }

            // 3. Weathered burlap grain sack stacks beside farm lanes & barn approaches (no colliders).
            int sackStep = Mathf.Max(26, n / 8);
            for (int i = 18; i < n; i += sackStep)
            {
                int side = ((i / sackStep) & 1) == 0 ? -1 : 1;
                Vector3 p = centers[i] + rights[i] * (side * (half + SceneryNoise.Range(rng, 5.2f, 9.2f)));
                if (!field.IsClearOfRoad(p, half + 4.8f) || !field.IsClearOfShortcut(p, 6.5f)) continue;
                if (!HasSpace(placed, p.x, p.z, 2.0f)) continue;

                p.y = field.SampleVisualY(p.x, p.z);
                PlaceSceneryMesh("GrainSacks", shadowTr, GreenWorldMeshes.GrainSackStack((i / sackStep) & 1), mat,
                    p, Quaternion.Euler(0f, SceneryNoise.Range(rng, 0f, 360f), 0f), Vector3.one, true);
                placed.Add(new PlacedFootprint(p.x, p.z, 1.8f));
            }
        }

        static Mesh ExtractSingleSubmeshLeaves(Mesh src, string name)
        {
            if (src == null) return null;
            int subIdx = src.subMeshCount > 1 ? 1 : 0;
            int[] tris = src.GetTriangles(subIdx);
            if (tris == null || tris.Length < 3) return null;

            var uvList = new List<Vector4>(src.vertexCount);
            src.GetUVs(0, uvList);
            var mesh = new Mesh { name = name };
            mesh.indexFormat = src.vertexCount > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(src.vertices);
            mesh.SetNormals(src.normals);
            mesh.SetColors(src.colors32);
            if (uvList.Count == src.vertexCount)
                mesh.SetUVs(0, uvList);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        static void PlaceForestRealDetails(Transform root, Transform shadowTr, Material mat, TrackDefinition def,
                                           float half, List<Vector3> centers, List<Vector3> rights,
                                           TrackField field, GreenWorldLayout.StreamPath stream,
                                           List<Vector3> cabinCenters, List<PlacedFootprint> placed, int layoutSeed)
        {
            int n = centers.Count;
            bool isBest = LookSettings.Current == LookTier.Best;
            var rng = new System.Random(layoutSeed ^ 0xF05E);

            // 1. Woodland ferns, moss grass & forest weeds along the road verge via RealPlants.Scatter!
            RealPlants.Scatter(root, def, centers, rights,
                from: 1.3f, to: 8.6f,
                kinds: new[] { RealPlants.CardFern, RealPlants.CardGrass, RealPlants.CardLongGrass, RealPlants.CardBroadWeed },
                perMetre: isBest ? 2.2f : 1.15f,
                tint: new Color(0.82f, 0.92f, 0.76f),
                groundY: p => IsNearStream(stream, p.x, p.z, 1.4f) ? float.NaN : field.SampleVisualY(p.x, p.z));

            // 2. Rich roadside woodland floor details within 12 m of the road:
            //    exposed gnarled pine roots, grouped fern thickets, mossy floor stones,
            //    fallen branches, fallen pine cones & small natural brown mushrooms!
            const float pad = 28f;
            float minX = field.TrackMin.x - pad;
            float maxX = field.TrackMax.x + pad;
            float minZ = field.TrackMin.z - pad;
            float maxZ = field.TrackMax.z + pad;
            const int grid = 4;
            float invSpanX = 1f / Mathf.Max(1f, maxX - minX);
            float invSpanZ = 1f / Mathf.Max(1f, maxZ - minZ);

            var microBaker = new SpatialChunkBaker(minX, maxX, minZ, maxZ, grid: grid);
            var fernGroupCells = new SceneryMeshBuilder[grid * grid];

            int microStep = isBest ? Mathf.Max(3, n / 64) : Mathf.Max(5, n / 38);
            Color fernTintA = new Color(0.80f, 0.92f, 0.72f);
            Color fernTintB = new Color(0.74f, 0.86f, 0.66f);

            for (int i = 2; i < n; i += microStep)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    // Concentrate all micro-props strictly within 2.8..12.0 m outside the road edge!
                    float off = SceneryNoise.Range(rng, 2.8f, 11.8f);
                    Vector3 anchor = centers[i] + rights[i] * (side * (half + off));
                    if (!field.IsClearOfRoad(anchor, half + 2.7f) || !field.IsClearOfShortcut(anchor, 4.8f)) continue;
                    if (IsNearStream(stream, anchor.x, anchor.z, 2.0f)) continue;
                    if (IsNearAnyPoint(cabinCenters, anchor.x, anchor.z, 7.2f)) continue;

                    anchor.y = field.SampleVisualY(anchor.x, anchor.z);
                    int cx = Mathf.Clamp(Mathf.FloorToInt((anchor.x - minX) * invSpanX * grid), 0, grid - 1);
                    int cz = Mathf.Clamp(Mathf.FloorToInt((anchor.z - minZ) * invSpanZ * grid), 0, grid - 1);
                    int cellIdx = cz * grid + cx;

                    int roll = (i + (side > 0 ? 3 : 0)) % 6;

                    if (roll == 0 || roll == 3)
                    {
                        // Grouped fern thicket (5-8 overlapping fronds in a 1.6-3.0 m shady cluster) + mossy stone!
                        SceneryMeshBuilder fb = fernGroupCells[cellIdx];
                        if (fb == null) { fb = new SceneryMeshBuilder(); fernGroupCells[cellIdx] = fb; }

                        int fronds = isBest ? rng.Next(6, 9) : rng.Next(4, 6);
                        for (int f = 0; f < fronds; f++)
                        {
                            float a = SceneryNoise.Range(rng, 0f, Mathf.PI * 2f);
                            float rD = SceneryNoise.Range(rng, 0.15f, 1.45f);
                            Vector3 fp = anchor + new Vector3(Mathf.Cos(a) * rD, 0f, Mathf.Sin(a) * rD);
                            if (!field.IsClearOfRoad(fp, half + 2.6f)) continue;
                            fp.y = field.SampleVisualY(fp.x, fp.z) - 0.04f;
                            float az = SceneryNoise.Range(rng, 0f, Mathf.PI * 2f);
                            Vector3 sideDir = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));
                            Vector3 leanDir = new Vector3(-sideDir.z, 0f, sideDir.x);
                            float fh = SceneryNoise.Range(rng, 0.56f, 0.94f);
                            float fw = SceneryNoise.Range(rng, 0.72f, 1.12f);
                            Color fc = SceneryNoise.JitterColor((f & 1) == 0 ? fernTintA : fernTintB, 0.04f, rng);
                            fb.AddLeafCard(fp, Vector3.up * fh + leanDir * SceneryNoise.Range(rng, -0.18f, 0.18f),
                                sideDir * fw, (f == fronds - 1) ? RealPlants.CardBroadWeed : RealPlants.CardFern,
                                fc, fp - Vector3.up * 6.0f, swayFoot: 0f, swayTop: 0.45f, shade: 0.14f, bend: 0);
                        }

                        if (rng.Next(2) == 0)
                        {
                            microBaker.Add(GreenWorldMeshes.ForestMossyStoneCluster(rng.Next(3)), anchor,
                                Quaternion.Euler(0f, SceneryNoise.Range(rng, 0f, 360f), 0f),
                                Vector3.one * SceneryNoise.Range(rng, 0.85f, 1.25f), normalUpBias: 0.22f);
                        }
                    }
                    else if (roll == 1)
                    {
                        // Exposed gnarled surface pine roots + fallen pine cones & small brown woodland mushrooms!
                        microBaker.Add(GreenWorldMeshes.ForestRootClaw(rng.Next(2)), anchor,
                            Quaternion.Euler(0f, SceneryNoise.Range(rng, 0f, 360f), 0f),
                            Vector3.one * SceneryNoise.Range(rng, 0.85f, 1.22f), normalUpBias: 0.18f);

                        Vector3 coneP = anchor + new Vector3(SceneryNoise.Range(rng, -0.9f, 0.9f), 0f, SceneryNoise.Range(rng, -0.9f, 0.9f));
                        coneP.y = field.SampleVisualY(coneP.x, coneP.z);
                        microBaker.Add(GreenWorldMeshes.ForestPineConeCluster(rng.Next(2)), coneP,
                            Quaternion.Euler(0f, SceneryNoise.Range(rng, 0f, 360f), 0f),
                            Vector3.one * SceneryNoise.Range(rng, 0.95f, 1.25f), normalUpBias: 0.15f);

                        if (rng.Next(3) != 0)
                        {
                            Vector3 mushP = anchor + new Vector3(SceneryNoise.Range(rng, -0.8f, 0.8f), 0f, SceneryNoise.Range(rng, -0.8f, 0.8f));
                            mushP.y = field.SampleVisualY(mushP.x, mushP.z);
                            microBaker.Add(GreenWorldMeshes.ForestMushroomCluster(rng.Next(3)), mushP,
                                Quaternion.Euler(0f, SceneryNoise.Range(rng, 0f, 360f), 0f),
                                Vector3.one * SceneryNoise.Range(rng, 0.78f, 1.12f), normalUpBias: 0.22f);
                        }
                    }
                    else if (roll == 2)
                    {
                        // Snapped fallen dead pine branch + small pine cone scatter!
                        microBaker.Add(GreenWorldMeshes.ForestFallenBranch(rng.Next(3)), anchor,
                            Quaternion.Euler(0f, SceneryNoise.Range(rng, 0f, 360f), 0f),
                            Vector3.one * SceneryNoise.Range(rng, 0.88f, 1.26f), normalUpBias: 0.18f);

                        if (rng.Next(2) == 0)
                        {
                            Vector3 coneP = anchor + new Vector3(SceneryNoise.Range(rng, -0.8f, 0.8f), 0f, SceneryNoise.Range(rng, -0.8f, 0.8f));
                            coneP.y = field.SampleVisualY(coneP.x, coneP.z);
                            microBaker.Add(GreenWorldMeshes.ForestPineConeCluster(rng.Next(2)), coneP,
                                Quaternion.Euler(0f, SceneryNoise.Range(rng, 0f, 360f), 0f),
                                Vector3.one * SceneryNoise.Range(rng, 0.90f, 1.20f), normalUpBias: 0.15f);
                        }
                    }
                    else if (roll == 4)
                    {
                        // Mossy woodland stones + tiny brown mushroom cluster tucked in their shade!
                        microBaker.Add(GreenWorldMeshes.ForestMossyStoneCluster(rng.Next(3)), anchor,
                            Quaternion.Euler(0f, SceneryNoise.Range(rng, 0f, 360f), 0f),
                            Vector3.one * SceneryNoise.Range(rng, 0.90f, 1.32f), normalUpBias: 0.22f);

                        Vector3 mushP = anchor + new Vector3(SceneryNoise.Range(rng, -0.65f, 0.65f), 0f, SceneryNoise.Range(rng, -0.65f, 0.65f));
                        mushP.y = field.SampleVisualY(mushP.x, mushP.z);
                        microBaker.Add(GreenWorldMeshes.ForestMushroomCluster(rng.Next(3)), mushP,
                            Quaternion.Euler(0f, SceneryNoise.Range(rng, 0f, 360f), 0f),
                            Vector3.one * SceneryNoise.Range(rng, 0.72f, 1.05f), normalUpBias: 0.22f);
                    }
                    else
                    {
                        // Fallen pine branch + small mossy stone & roots closer to the log rail (2.8..6.8 m)!
                        float nearOff = SceneryNoise.Range(rng, 2.8f, 6.8f);
                        Vector3 np = centers[i] + rights[i] * (side * (half + nearOff));
                        if (field.IsClearOfRoad(np, half + 2.6f) && !IsNearStream(stream, np.x, np.z, 1.8f))
                        {
                            np.y = field.SampleVisualY(np.x, np.z);
                            microBaker.Add(GreenWorldMeshes.ForestFallenBranch(rng.Next(3)), np,
                                Quaternion.Euler(0f, SceneryNoise.Range(rng, 0f, 360f), 0f),
                                Vector3.one * SceneryNoise.Range(rng, 0.80f, 1.15f), normalUpBias: 0.18f);
                            microBaker.Add(GreenWorldMeshes.ForestPineConeCluster(rng.Next(2)), np + new Vector3(0.45f, 0f, -0.35f),
                                Quaternion.Euler(0f, SceneryNoise.Range(rng, 0f, 360f), 0f), Vector3.one, normalUpBias: 0.15f);
                        }
                    }
                }
            }

            microBaker.Emit("ForestRoadsideMicro", root, mat, castShadows: false);

            var fernRoot = Build.Empty("ForestReal_FernGroups", root).transform;
            Material leafMat = RealLook.Leaves();
            float fernCullDist = isBest ? 68f : 40f;
            for (int cz = 0; cz < grid; cz++)
            {
                for (int cx = 0; cx < grid; cx++)
                {
                    int idx = cz * grid + cx;
                    SceneryMeshBuilder fb = fernGroupCells[idx];
                    if (fb == null || fb.TriangleCount == 0) continue;
                    Mesh fm = fb.ToMesh("ForestFerns_" + cx + "_" + cz);
                    Mesh leafOnly = ExtractSingleSubmeshLeaves(fm, "ForestFernsLeaf_" + cx + "_" + cz);
                    Build.SafeDestroy(fm);
                    if (leafOnly == null) continue;

                    var go = new GameObject("ForestFerns_" + cx + "_" + cz);
                    go.transform.SetParent(fernRoot, false);
                    var mf = go.AddComponent<MeshFilter>();
                    mf.sharedMesh = leafOnly;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = leafMat;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = true;

                    var lodGroup = go.AddComponent<LODGroup>();
                    lodGroup.SetLODs(new[] { new LOD(0.01f, new Renderer[] { mr }) });
                    lodGroup.RecalculateBounds();
                    float size = Mathf.Max(1.0f, lodGroup.size);
                    float bias = Mathf.Max(0.25f, QualitySettings.lodBias);
                    float relH = Mathf.Clamp((size * bias) / (fernCullDist * 1.1547f), 0.01f, 0.95f);
                    lodGroup.SetLODs(new[] { new LOD(relH, new Renderer[] { mr }) });
                }
            }

            // 3. Stacked timber log piles with rough PineBark & pale concentric-ringed cut ends (no colliders)!
            int pileStep = Mathf.Max(28, n / 7);
            for (int i = 16; i < n; i += pileStep)
            {
                int side = ((i / pileStep) & 1) == 0 ? 1 : -1;
                Vector3 p = centers[i] + rights[i] * (side * (half + SceneryNoise.Range(rng, 7.2f, 13.5f)));
                if (!field.IsClearOfRoad(p, half + 6.4f) || !field.IsClearOfShortcut(p, 8.5f)) continue;
                if (IsNearStream(stream, p.x, p.z, 4.5f) || !HasSpace(placed, p.x, p.z, 3.6f)) continue;

                p.y = field.SampleVisualY(p.x, p.z);
                Vector3 fwd = centers[(i + 1) % n] - centers[i];
                fwd.y = 0f;
                Quaternion rot = (fwd.sqrMagnitude > 0.01f ? Quaternion.LookRotation(fwd.normalized, Vector3.up) : Quaternion.identity)
                               * Quaternion.Euler(0f, SceneryNoise.Range(rng, -24f, 24f), 0f);
                PlaceSceneryMesh("ForestLogPile", shadowTr, GreenWorldMeshes.ForestLogPile((i / pileStep) & 1), mat,
                    p, rot, Vector3.one * SceneryNoise.Range(rng, 0.92f, 1.10f), true);
                placed.Add(new PlacedFootprint(p.x, p.z, 3.2f));
            }

            // 4. Soft warm cabin porch oil lanterns glowing in the forest mist (RealLook.Glow, 1 batched draw call)!
            EmitPorchLanterns(root, new Color(1.00f, 0.74f, 0.34f), 1.45f);
        }

        static void AddSwampPuddlePool(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<Color> cols, List<int> tris,
                                       Vector3 center, float rx, float rz, float yawRad, float waterY, int seed)
        {
            const int segs = 10;
            float cosY = Mathf.Cos(yawRad);
            float sinY = Mathf.Sin(yawRad);
            int baseIdx = verts.Count;

            verts.Add(new Vector3(center.x, waterY, center.z));
            norms.Add(Vector3.up);
            uvs.Add(new Vector2(center.x * 0.05f, center.z * 0.05f));
            cols.Add(new Color(0.68f, 0.04f, 0.80f, 0f));

            for (int j = 0; j < segs; j++)
            {
                float a = (j / (float)segs) * (Mathf.PI * 2f);
                float wob = 0.78f + 0.42f * SceneryNoise.Hash(j, seed, 17);
                float lx = Mathf.Cos(a) * rx * wob;
                float lz = Mathf.Sin(a) * rz * wob;
                float wx = center.x + lx * cosY - lz * sinY;
                float wz = center.z + lx * sinY + lz * cosY;
                verts.Add(new Vector3(wx, waterY, wz));
                norms.Add(Vector3.up);
                uvs.Add(new Vector2(wx * 0.05f, wz * 0.05f));
                cols.Add(new Color(0.24f, 0.22f, 0.76f, 0f));
            }

            for (int j = 0; j < segs; j++)
            {
                int jn = (j + 1) % segs;
                // Verified upward (+Y) winding matching BuildPondWaterMesh: (0, jn+1, j+1).
                tris.Add(baseIdx);
                tris.Add(baseIdx + 1 + jn);
                tris.Add(baseIdx + 1 + j);
            }
        }

        static void PlaceSwampRealDetails(Transform root, Transform shadowTr, Transform detailTr, Material mat,
                                          TrackDefinition def, float half, List<Vector3> centers, List<Vector3> rights,
                                          TrackField field, List<GreenWorldLayout.PondSite> ponds,
                                          List<PlacedFootprint> placed, int layoutSeed)
        {
            int n = centers.Count;
            bool isBest = LookSettings.Current == LookTier.Best;
            var rng = new System.Random(layoutSeed ^ 0x5A77);

            // 1. Thick bayou reeds, marsh sedge & ferns beside the muddy road verges via RealPlants.Scatter!
            RealPlants.Scatter(root, def, centers, rights,
                from: 1.4f, to: 8.2f,
                kinds: new[] { RealPlants.CardReeds, RealPlants.CardLongGrass, RealPlants.CardFern },
                perMetre: isBest ? 2.2f : 1.15f,
                tint: new Color(0.84f, 0.88f, 0.68f),
                groundY: p => GreenWorldLayout.SampleSwampWetness(p.x, p.z, layoutSeed) > 0.72f
                    ? float.NaN : field.SampleVisualY(p.x, p.z));

            // 2. Break up flat green ground between swamp trees with wet Mud flats, shallow standing brown water pools,
            //    tree roots standing in water, dead branches & stagnant olive-green algae patches!
            const float floorPad = 70f;
            float minX = field.TrackMin.x - floorPad;
            float maxX = field.TrackMax.x + floorPad;
            float minZ = field.TrackMin.z - floorPad;
            float maxZ = field.TrackMax.z + floorPad;
            const int grid = 4;
            float invSpanX = 1f / Mathf.Max(1f, maxX - minX);
            float invSpanZ = 1f / Mathf.Max(1f, maxZ - minZ);

            var mudCells = new SceneryMeshBuilder[grid * grid];
            var interTreeBaker = new SpatialChunkBaker(minX, maxX, minZ, maxZ, grid: grid);
            var poolVerts = new List<Vector3>(1024);
            var poolNorms = new List<Vector3>(1024);
            var poolUvs   = new List<Vector2>(1024);
            var poolCols  = new List<Color>(1024);
            var poolTris  = new List<int>(2048);

            Color mudCenter   = new Color(0.16f, 0.13f, 0.09f);
            Color mudEdge     = new Color(0.25f, 0.22f, 0.16f);
            Color algaeCenter = new Color(0.24f, 0.34f, 0.13f);
            Color algaeEdge   = new Color(0.32f, 0.39f, 0.15f);

            int marshPatchCount = isBest ? 64 : 38;
            int marshStep = Mathf.Max(3, n / Mathf.Max(1, marshPatchCount / 2));
            int mIdx = 0;

            for (int i = 3; i < n; i += marshStep)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    mIdx++;
                    float lat = rng.NextDouble() < 0.68
                        ? SceneryNoise.Range(rng, 4.8f, 26.0f)
                        : SceneryNoise.Range(rng, 26.0f, 62.0f);
                    Vector3 anchor = centers[i] + rights[i] * (side * (half + lat));
                    if (!field.IsClearOfRoad(anchor, half + 4.4f) || !field.IsClearOfShortcut(anchor, 6.8f)) continue;
                    if (IsInsideAnyPond(ponds, anchor.x, anchor.z, 3.5f)) continue;

                    float wet = GreenWorldLayout.SampleSwampWetness(anchor.x, anchor.z, layoutSeed);
                    if (wet > 0.62f) continue; // open channels already have water; dress the flat green areas between trees!

                    int cx = Mathf.Clamp(Mathf.FloorToInt((anchor.x - minX) * invSpanX * grid), 0, grid - 1);
                    int cz = Mathf.Clamp(Mathf.FloorToInt((anchor.z - minZ) * invSpanZ * grid), 0, grid - 1);
                    int cellIdx = cz * grid + cx;
                    SceneryMeshBuilder mb = mudCells[cellIdx];
                    if (mb == null) { mb = new SceneryMeshBuilder(); mudCells[cellIdx] = mb; }

                    float rx = SceneryNoise.Range(rng, 2.6f, 5.4f);
                    float rz = SceneryNoise.Range(rng, 2.2f, 4.6f);
                    float yaw = SceneryNoise.Range(rng, 0f, Mathf.PI * 2f);

                    // Broad wet dark Mud flat breaking up the green island turf between trunks & tufts!
                    AddOrganicGroundMat(mb, anchor, rx, rz, yaw,
                        liftY: 0.028f, dropEdgeY: -0.045f, surf: RealLook.Mud, surfTint: 0.58f, shade: 0.36f,
                        centerCol: mudCenter, edgeCol: mudEdge, field: field, seed: layoutSeed + mIdx * 41);

                    float gy = field.SampleVisualY(anchor.x, anchor.z);
                    bool addPool = (mIdx % 3 != 2);
                    if (addPool)
                    {
                        // Shallow reflective brown standing-water pool in the centre of the mud flat!
                        float prx = rx * SceneryNoise.Range(rng, 0.58f, 0.78f);
                        float prz = rz * SceneryNoise.Range(rng, 0.56f, 0.76f);
                        float poolY = gy + 0.045f;
                        AddSwampPuddlePool(poolVerts, poolNorms, poolUvs, poolCols, poolTris,
                            anchor, prx, prz, yaw, poolY, layoutSeed + mIdx * 67);

                        // Floating olive-green stagnant algae / duckweed patch on half of the pools!
                        if ((mIdx & 1) == 0)
                        {
                            Vector3 algPos = anchor + new Vector3(SceneryNoise.Range(rng, -prx * 0.35f, prx * 0.35f), 0f, SceneryNoise.Range(rng, -prz * 0.35f, prz * 0.35f));
                            AddOrganicGroundMat(mb, algPos, prx * 0.48f, prz * 0.44f, yaw + 0.8f,
                                liftY: 0.060f, dropEdgeY: 0.030f, surf: RealLook.Grass, surfTint: 0.30f, shade: 0.16f,
                                centerCol: algaeCenter, edgeCol: algaeEdge, field: field, seed: layoutSeed + mIdx * 89);
                        }

                        // Arched wet tree roots & cypress knees standing directly in the brown water!
                        if (rng.Next(3) != 0)
                        {
                            Vector3 rootPos = anchor + new Vector3(SceneryNoise.Range(rng, -prx * 0.4f, prx * 0.4f), 0f, SceneryNoise.Range(rng, -prz * 0.4f, prz * 0.4f));
                            rootPos.y = poolY;
                            interTreeBaker.Add(GreenWorldMeshes.SwampWaterRoots(mIdx % 3), rootPos,
                                Quaternion.Euler(0f, SceneryNoise.Range(rng, 0f, 360f), 0f),
                                Vector3.one * SceneryNoise.Range(rng, 0.88f, 1.24f), normalUpBias: 0.16f);
                        }
                    }

                    // Waterlogged forked dead branch half-submerged across mud flat / puddle edge!
                    if ((mIdx % 2 == 0) || !addPool)
                    {
                        Vector3 brPos = anchor + new Vector3(SceneryNoise.Range(rng, -rx * 0.45f, rx * 0.45f), 0f, SceneryNoise.Range(rng, -rz * 0.45f, rz * 0.45f));
                        brPos.y = field.SampleVisualY(brPos.x, brPos.z) + 0.03f;
                        interTreeBaker.Add(GreenWorldMeshes.SwampDeadBranch(mIdx & 1), brPos,
                            Quaternion.Euler(SceneryNoise.Range(rng, -6f, 6f), SceneryNoise.Range(rng, 0f, 360f), SceneryNoise.Range(rng, -6f, 6f)),
                            Vector3.one * SceneryNoise.Range(rng, 0.90f, 1.32f), normalUpBias: 0.16f, fit: GroundFit.Lean);
                    }
                }
            }

            if (poolTris.Count >= 3)
            {
                var poolMesh = new Mesh { name = "SwampInterTreePuddles" };
                poolMesh.indexFormat = poolVerts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                poolMesh.SetVertices(poolVerts);
                poolMesh.SetNormals(poolNorms);
                poolMesh.SetUVs(0, poolUvs);
                poolMesh.SetColors(poolCols);
                poolMesh.SetTriangles(poolTris, 0);
                poolMesh.RecalculateBounds();
                var pGo = Build.MeshObject("SwampInterTreePuddles", root, poolMesh, GetRealWaterMaterial(2), addCollider: false);
                pGo.isStatic = true;
                var pMr = pGo.GetComponent<MeshRenderer>();
                if (pMr != null)
                {
                    pMr.shadowCastingMode = ShadowCastingMode.Off;
                    pMr.receiveShadows = true;
                }
            }

            for (int cz = 0; cz < grid; cz++)
            {
                for (int cx = 0; cx < grid; cx++)
                {
                    int idx = cz * grid + cx;
                    SceneryMeshBuilder mb = mudCells[idx];
                    if (mb != null && mb.TriangleCount > 0)
                    {
                        SetWallSurf(mb, 0);
                        PlaceSceneryMesh("SwampMudAndAlgae_" + cx + "_" + cz, detailTr,
                            mb.ToMesh("SwampMudAndAlgae_" + cx + "_" + cz), mat,
                            Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
                    }
                }
            }
            interTreeBaker.Emit("SwampWaterRootsAndBranches", detailTr, mat, castShadows: false);

            // 3. Old weathered wooden boats of Planks moored along pond banks, plus standing roots & algae on hero ponds!
            if (ponds != null)
            {
                for (int pIdx = 0; pIdx < ponds.Count && pIdx < 7; pIdx++)
                {
                    var pond = ponds[pIdx];
                    float aBoat = (pIdx * 2.25f + 1.4f) % (Mathf.PI * 2f);
                    Vector3 bp = PondWorldPoint(pond, Mathf.Cos(aBoat) * (pond.RadiusX * 0.88f), Mathf.Sin(aBoat) * (pond.RadiusZ * 0.88f), pond.WaterY + 0.04f);
                    if (field.IsClearOfRoad(bp, half + 6.5f) && field.IsClearOfShortcut(bp, 8.0f) && HasSpace(placed, bp.x, bp.z, 3.0f))
                    {
                        Quaternion bRot = Quaternion.Euler(SceneryNoise.Range(rng, -5f, 5f), aBoat * Mathf.Rad2Deg + SceneryNoise.Range(rng, 25f, 75f), SceneryNoise.Range(rng, -7f, 7f));
                        PlaceSceneryMesh("SwampWoodenBoat", shadowTr, GreenWorldMeshes.SwampWoodenBoat(pIdx & 1), mat, bp, bRot, Vector3.one, true);
                        placed.Add(new PlacedFootprint(bp.x, bp.z, 2.8f));
                    }

                    // Sculpted wet Mud banks with emerging cypress knee roots along opposite pond margins!
                    for (int mb = 0; mb < 2; mb++)
                    {
                        float aMud = aBoat + 2.1f + mb * 1.9f;
                        Vector3 mp = PondWorldPoint(pond, Mathf.Cos(aMud) * (pond.RadiusX * 0.82f), Mathf.Sin(aMud) * (pond.RadiusZ * 0.82f), pond.WaterY + 0.02f);
                        if (!field.IsClearOfRoad(mp, half + 5.5f) || !HasSpace(placed, mp.x, mp.z, 2.4f)) continue;
                        PlaceSceneryMesh("SwampMudBank", shadowTr, GreenWorldMeshes.SwampMudBank((pIdx + mb) % 3), mat,
                            mp, Quaternion.Euler(0f, SceneryNoise.Range(rng, 0f, 360f), 0f), Vector3.one * SceneryNoise.Range(rng, 0.90f, 1.30f), true);
                        placed.Add(new PlacedFootprint(mp.x, mp.z, 2.2f));
                    }

                    // Standing water-roots wading directly inside hero pond shallows!
                    float aRoot = aBoat + 1.15f;
                    Vector3 wrp = PondWorldPoint(pond, Mathf.Cos(aRoot) * (pond.RadiusX * 0.68f), Mathf.Sin(aRoot) * (pond.RadiusZ * 0.68f), pond.WaterY + 0.02f);
                    if (field.IsClearOfRoad(wrp, half + 5.5f))
                    {
                        PlaceSceneryMesh("SwampPondRoots", shadowTr, GreenWorldMeshes.SwampWaterRoots(pIdx % 3), mat,
                            wrp, Quaternion.Euler(0f, SceneryNoise.Range(rng, 0f, 360f), 0f), Vector3.one * SceneryNoise.Range(rng, 0.95f, 1.25f), true);
                    }

                    // Carved mossy-stone / driftwood crocodile statue resting low on a hero pond bank (no text, no collider)!
                    if (pIdx < 5)
                    {
                        float aCroc = aBoat + 3.1f;
                        Vector3 cp = PondWorldPoint(pond, Mathf.Cos(aCroc) * (pond.RadiusX * 0.96f), Mathf.Sin(aCroc) * (pond.RadiusZ * 0.96f), pond.WaterY + 0.14f);
                        if (field.IsClearOfRoad(cp, half + 7.2f) && field.IsClearOfShortcut(cp, 8.5f) && HasSpace(placed, cp.x, cp.z, 2.6f))
                        {
                            Vector3 faceWater = pond.Center - cp;
                            faceWater.y = 0f;
                            Quaternion cRot = faceWater.sqrMagnitude > 0.01f ? Quaternion.LookRotation(faceWater.normalized, Vector3.up) : Quaternion.identity;
                            PlaceSceneryMesh("SwampCrocStatue", shadowTr, GreenWorldMeshes.SwampCrocSculpture(pIdx & 1), mat,
                                cp, cRot * Quaternion.Euler(0f, SceneryNoise.Range(rng, -25f, 25f), 0f), Vector3.one * SceneryNoise.Range(rng, 0.95f, 1.18f), true);
                            placed.Add(new PlacedFootprint(cp.x, cp.z, 2.4f));
                        }
                    }
                }
            }

            // 4. Weathered roadside bayou crocodile silhouette signs (strictly ZERO letters, no colliders)!
            int signStep = Mathf.Max(28, n / 7);
            for (int i = 12; i < n; i += signStep)
            {
                int side = ((i / signStep) & 1) == 0 ? 1 : -1;
                Vector3 p = centers[i] + rights[i] * (side * (half + SceneryNoise.Range(rng, 4.4f, 6.8f)));
                if (!field.IsClearOfRoad(p, half + 4.0f) || !field.IsClearOfShortcut(p, 6.0f)) continue;
                if (!HasSpace(placed, p.x, p.z, 1.6f)) continue;

                p.y = field.SampleVisualY(p.x, p.z);
                Vector3 fwd = centers[(i + 1) % n] - centers[i];
                fwd.y = 0f;
                Vector3 faceCar = (fwd.sqrMagnitude > 0.01f ? -fwd.normalized : Vector3.back);
                Quaternion rot = Quaternion.LookRotation((faceCar * 0.72f - rights[i] * (side * 0.69f)).normalized, Vector3.up);
                PlaceSceneryMesh("SwampCrocSign", shadowTr, GreenWorldMeshes.SwampCrocSign((i / signStep) & 1), mat,
                    p, rot, Vector3.one, true);
                placed.Add(new PlacedFootprint(p.x, p.z, 1.5f));
            }

            // 5. Extra roadside wet mud banks with cypress knees along damp ditches (no colliders).
            int mudStep = Mathf.Max(32, n / 6);
            for (int i = 22; i < n; i += mudStep)
            {
                int side = ((i / mudStep) & 1) == 0 ? -1 : 1;
                Vector3 p = centers[i] + rights[i] * (side * (half + SceneryNoise.Range(rng, 6.5f, 12.0f)));
                if (!field.IsClearOfRoad(p, half + 5.8f) || !field.IsClearOfShortcut(p, 7.5f)) continue;
                if (!HasSpace(placed, p.x, p.z, 2.4f)) continue;
                p.y = field.SampleVisualY(p.x, p.z);
                PlaceSceneryMesh("SwampMudBank", detailTr, GreenWorldMeshes.SwampMudBank((i / mudStep) % 3), mat,
                    p, Quaternion.Euler(0f, SceneryNoise.Range(rng, 0f, 360f), 0f), Vector3.one * SceneryNoise.Range(rng, 0.85f, 1.20f), false);
                placed.Add(new PlacedFootprint(p.x, p.z, 2.2f));
            }

            // 6. Warm bayou stilt-shack porch lanterns glowing softly through the mist (RealLook.Glow)!
            EmitPorchLanterns(root, new Color(1.00f, 0.72f, 0.30f), 1.50f);
        }

        static void EmitPorchLanterns(Transform root, Color glowCol, float strength)
        {
            if (_realLanternPoses.Count == 0) return;

            var glowRoot = Build.Empty("RealPorchLanterns", root);
            Material glowMat = RealLook.Glow(glowCol, strength);
            Mesh bulb = GreenWorldMeshes.PorchLanternBulb();
            for (int i = 0; i < _realLanternPoses.Count; i++)
            {
                Pose pose = _realLanternPoses[i];
                PlaceSceneryMesh("PorchLantern", glowRoot.transform, bulb, glowMat,
                    pose.position, pose.rotation, Vector3.one, castShadows: false);
            }
            if (glowRoot.transform.childCount > 0)
                StaticBatchingUtility.Combine(glowRoot);
            _realLanternPoses.Clear();
        }
    }
}
