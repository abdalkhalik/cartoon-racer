using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Scenery for the Phase 8 environments. Every prop is scattered through <see cref="Scatter"/>,
    /// which enforces the same "never place anything over the road" rule the original decorator
    /// learned the hard way — a fence rail cutting a corner reads as an invisible wall.
    /// </summary>
    public static class EnvironmentDecorator
    {
        public static void Decorate(Transform root, TrackDefinition def,
                                    List<Vector3> centers, List<Vector3> rights)
        {
            if (LightWorldHelper.IsLight)
            {
                LightWorldHelper.PrepareLandTrackForLight(root != null ? root.parent : null, def, centers, rights);
                LightWorldHelper.ResetCounters();
            }

            switch (def.Theme)
            {
                case TrackTheme.Volcano: GlacierVolcanoDecorator.DecorateVolcano(root, def, centers, rights); break;
                case TrackTheme.Dunes: DunesBeachDecorator.DecorateDunes(root, def, centers, rights); break;
                case TrackTheme.Forest: GreenWorldDecorator.DecorateForest(root, def, centers, rights); break;
                case TrackTheme.Glacier: GlacierVolcanoDecorator.DecorateGlacier(root, def, centers, rights); break;
                case TrackTheme.Beach: DunesBeachDecorator.DecorateBeach(root, def, centers, rights); break;
                case TrackTheme.Swamp: GreenWorldDecorator.DecorateSwamp(root, def, centers, rights); break;
                case TrackTheme.NeonCity: NeonMineDecorator.DecorateNeonCity(root, def, centers, rights); break;
                case TrackTheme.Mine: NeonMineDecorator.DecorateMine(root, def, centers, rights); break;
                case TrackTheme.Farm: GreenWorldDecorator.DecorateFarm(root, def, centers, rights); break;
                case TrackTheme.Mesa: MesaStylized(root, def, centers, rights); break;
                case TrackTheme.Riverside: RiversideStylized(root, def, centers, rights); break;
            }
        }

        // =============================================================================
        //  SHARED SCENERY-KIT PLACEMENT HELPERS (used by Mesa and Riverside)
        // =============================================================================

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

        static bool HasSpace(List<PlacedFootprint> placed, float x, float z, float radius)
        {
            for (int i = 0; i < placed.Count; i++)
            {
                float dx = x - placed[i].X;
                float dz = z - placed[i].Z;
                float minD = radius + placed[i].Radius;
                if (dx * dx + dz * dz < minD * minD)
                    return false;
            }
            return true;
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

        // =============================================================================
        //  SUNSET MESA — restyled sandstone walls, dense verge, clustered desert canyon
        // =============================================================================
        static void MesaStylized(Transform root, TrackDefinition def, List<Vector3> centers, List<Vector3> rights)
        {
            int n = centers.Count;
            if (n < 8) return;

            float half = def.Width * 0.5f;
            TrackField field = GetOrBuildField(def, centers);
            Material mat = MatFactory.Scenery(Color.white, 0f);

            var shadowRoot = Build.Empty("MesaProps_Shadow", root);
            var detailRoot = Build.Empty("MesaProps_Detail", root);
            Transform shadowTr = shadowRoot.transform;
            Transform detailTr = detailRoot.transform;

            var placedBig = new List<PlacedFootprint>(320);
            var realCliffFeet = SceneryMeshBuilder.BakeSurfaces ? new List<PlacedFootprint>(32) : null;
            int worldSeed = (def.Name != null ? def.Name.GetHashCode() : 42) ^ 0x5E5A;

            // ---- 1. RESTYLED ROADSIDE WALLS & ~40% RANCH FENCE RUNS (visual swap; Wall_L/R colliders intact) ----
            BuildMesaRoadsideWallsAndFences(root, shadowTr, detailTr, mat, half, centers, rights, field, placedBig, worldSeed);

            // ---- 2. HERO LANDMARK: Natural Stone Arch with a long sightline from the straight ----
            PlaceStoneArchLandmark(shadowTr, detailTr, mat, def, centers, rights, field, placedBig, realCliffFeet);

            // ---- 3. CLOSE-LOOMING CANYON WALLS, MIDGROUND CLUSTERS & BACKGROUND RANGES ----
            PlaceCloseLoomingFormations(shadowTr, detailTr, mat, half, centers, rights, field, placedBig, realCliffFeet);
            PlaceBackgroundMesas(shadowTr, mat, half, centers, rights, field, placedBig, worldSeed);
            PlaceMidgroundClusters(shadowTr, detailTr, mat, half, centers, rights, field, placedBig, worldSeed);
            PlaceInfieldDesertClusters(shadowTr, detailTr, mat, half, field, placedBig, worldSeed);

            // ---- 4. MIDGROUND SILHOUETTES: Hoodoo & rock-fin groups, boulder fields, cactus groves of 4-8, dead trees ----
            PlaceHoodooAndFinGroups(shadowTr, detailTr, mat, half, centers, rights, field, placedBig, worldSeed);
            PlaceBoulderFields(shadowTr, detailTr, mat, half, centers, rights, field, placedBig, worldSeed);
            PlaceSaguaroClusters(shadowTr, detailTr, mat, half, centers, rights, field, placedBig, worldSeed);
            PlaceDeadTrees(shadowTr, detailTr, mat, half, centers, rights, field, placedBig);

            // ---- 5. DENSE 0-15 m ROADSIDE VERGE: rock edging, shrubs, grass tufts, prickly pear, cairns, cart wheels, signs ----
            PlaceRoadsideVerge(shadowTr, detailTr, mat, half, centers, rights, field, placedBig, worldSeed);

            // ---- 5B. REAL-LOOK MESA LANDMARKS & DETAILS (petrol shack, water tower, telegraph poles, cliff rubble, verge grass) ----
            if (SceneryMeshBuilder.BakeSurfaces)
            {
                PlaceMesaRealLandmarksAndDetails(root, shadowTr, detailTr, mat, def, half, centers, rights, field, placedBig, realCliffFeet, worldSeed ^ 0x4E5A12);
                ApplyRealLeafMaterials(shadowTr, mat);
                ApplyRealLeafMaterials(detailTr, mat);
                RealPlants.Scatter(root, def, centers, rights, 2.2f, 12.5f,
                    new[] { RealPlants.CardDryGrass }, 0.42f, new Color(0.86f, 0.78f, 0.56f),
                    p => field.SampleVisualY(p.x, p.z) - 0.04f);
            }

            // ---- 6. HORIZON RING (~350-550 m out): two-layer atmospheric distant mesa silhouettes ----
            SceneryHorizon.Build(root, def, field, mat);

            // ---- 7. STATIC BATCHING: collapse scenery props into minimal draw calls ----
            if (shadowTr.childCount > 0) StaticBatchingUtility.Combine(shadowRoot);
            if (detailTr.childCount > 0) StaticBatchingUtility.Combine(detailRoot);
        }

        // -----------------------------------------------------------------------------
        //  RESTYLED GUARD WALLS (low chunky sandstone block wall + rough rock edging + ~40% ranch fence)
        // -----------------------------------------------------------------------------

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

        static bool[] ComputeOpenFenceMask(List<Vector3> centers, int sideSign)
        {
            int n = centers.Count;
            var isOpen = new bool[n];

            // Decide ~40% of each edge to use low rough rock edging + wooden ranch fence,
            // favouring open straights and gentle curves while sharper corners get chunky sandstone block walls.
            int phase = sideSign > 0 ? 18 : 6;
            const int blockLen = 22;

            for (int i = 0; i < n; i++)
            {
                Vector3 a = centers[i] - centers[(i - 3 + n) % n];
                Vector3 b = centers[(i + 3) % n] - centers[i];
                a.y = 0f;
                b.y = 0f;
                float turn = (a.sqrMagnitude > 0.01f && b.sqrMagnitude > 0.01f) ? Vector3.Angle(a, b) : 0f;

                int slot = ((i + phase) / blockLen) % 5;
                bool openZone = slot < 2; // 2 out of 5 stretches = 40%

                // Always showcase ranch fence + rock edging on the right side of the opening straight (wp 6..36),
                // and low sandstone block wall on the left side of that straight, echoing the concept art.
                if (i >= 6 && i <= 36)
                    openZone = sideSign > 0;
                else if (turn > 24f)
                    openZone = false;

                isOpen[i] = openZone;
            }

            // Smooth away tiny < 6-waypoint slivers so transitions look deliberate and handcrafted.
            var smoothed = new bool[n];
            for (int i = 0; i < n; i++)
            {
                int votes = 0;
                for (int k = -3; k <= 3; k++)
                    if (isOpen[(i + k + n) % n]) votes++;
                smoothed[i] = votes >= 4;
            }
            return smoothed;
        }

        static void BuildMesaRoadsideWallsAndFences(Transform sceneryRoot, Transform shadowTr, Transform detailTr,
                                                    Material mat, float half,
                                                    List<Vector3> centers, List<Vector3> rights,
                                                    TrackField field, List<PlacedFootprint> placedBig, int worldSeed)
        {
            int n = centers.Count;
            Vector3[] leftLine = ExtractWallPolyline(sceneryRoot, "Wall_L", centers, rights, -(half + 2.0f));
            Vector3[] rightLine = ExtractWallPolyline(sceneryRoot, "Wall_R", centers, rights, half + 2.0f);

            var blockBuilder = new SceneryMeshBuilder();
            var edgingBuilder = new SceneryMeshBuilder();
            bool real = SceneryMeshBuilder.BakeSurfaces;

            Color[] lowerTints =
            {
                new Color(0.706f, 0.412f, 0.259f), // warm weathered sandstone
                new Color(0.635f, 0.341f, 0.212f), // deeper terracotta block
                new Color(0.769f, 0.514f, 0.333f), // sunlit ochre sandstone
                new Color(0.600f, 0.306f, 0.192f)  // muted red-brown block
            };
            Color[] capTints =
            {
                new Color(0.894f, 0.784f, 0.604f), // pale cream-buff top course
                new Color(0.855f, 0.737f, 0.549f), // warm cream sandstone cap
                new Color(0.914f, 0.824f, 0.651f), // bright sand-cream capstone
                new Color(0.816f, 0.663f, 0.471f)  // golden buff capstone
            };
            Color[] edgeRockTints =
            {
                new Color(0.604f, 0.255f, 0.165f),
                new Color(0.745f, 0.396f, 0.231f),
                new Color(0.788f, 0.612f, 0.427f),
                new Color(0.494f, 0.200f, 0.135f)
            };

            for (int sideIdx = 0; sideIdx < 2; sideIdx++)
            {
                int sideSign = sideIdx == 0 ? -1 : 1;
                Vector3[] line = sideIdx == 0 ? leftLine : rightLine;
                bool[] openFence = ComputeOpenFenceMask(centers, sideSign);

                // ---- A. Low chunky 2-course sandstone block wall & rough rock edging along the exact wall line ----
                for (int i = 0; i < n; i++)
                {
                    int iNext = (i + 1) % n;
                    int iPrev = (i - 1 + n) % n;
                    Vector3 p0 = line[i];
                    Vector3 p1 = line[iNext];
                    Vector3 seg = p1 - p0;
                    float segLen = new Vector2(seg.x, seg.z).magnitude;
                    if (segLen < 0.75f) continue;

                    Vector3 fwd = new Vector3(seg.x, 0f, seg.z) / segLen;
                    Vector3 mid = (p0 + p1) * 0.5f;

                    Vector3 outDir = mid - centers[i];
                    outDir.y = 0f;
                    if (outDir.sqrMagnitude < 0.01f) outDir = rights[i] * sideSign;
                    outDir.Normalize();

                    int bSeed = worldSeed + sideIdx * 10007 + i * 97;

                    if (!openFence[i])
                    {
                        // Low chunky sandstone block wall (~0.84-0.94 m visible height, lighter top course).
                        bool isStartEnd = openFence[iPrev] || openFence[iNext];
                        float hNoise = (SceneryNoise.Hash(bSeed, 1, 5) - 0.5f) * 0.08f;
                        float wNoise = (SceneryNoise.Hash(bSeed, 2, 11) - 0.5f) * 0.07f;
                        float latJog = (SceneryNoise.Hash(bSeed, 3, 17) - 0.5f) * 0.05f;

                        Vector3 basePos = mid + outDir * (0.42f + latJog);
                        float groundY = Mathf.Min(mid.y, field.SampleVisualY(basePos.x, basePos.z)) - 0.26f;
                        float lowerTopY = mid.y + (isStartEnd ? 0.44f : 0.52f) + hNoise;
                        float lowerH = Mathf.Max(0.45f, lowerTopY - groundY);

                        Color lowCol = lowerTints[ModHash(bSeed, lowerTints.Length)];
                        Color lowTop = Color.Lerp(lowCol, capTints[0], 0.25f);
                        Color lowAO = Palette.Darker(lowCol, 0.42f);

                        if (real)
                        {
                            blockBuilder.Surface = (ModHash(bSeed, 3) == 0) ? RealLook.RedRock : RealLook.Sandstone;
                            blockBuilder.SurfaceTint = 0.50f;
                            blockBuilder.SurfaceTurn = false;
                            blockBuilder.SurfaceShade = 0.16f;
                        }
                        blockBuilder.AddStoneBlock(
                            new Vector3(basePos.x, groundY, basePos.z), fwd,
                            halfWidth: 0.36f + wNoise * 0.5f,
                            height: lowerH,
                            halfLength: segLen * 0.51f,
                            topTaper: 0.91f,
                            sideCol: lowCol, topCol: lowTop, baseAOCol: lowAO);

                        // Running-bond lighter top capstone course shifted half a waypoint along the wall.
                        if (!openFence[iNext])
                        {
                            Vector3 capPos = p1 + outDir * (0.42f - latJog * 0.5f);
                            Vector3 nextSeg = line[(i + 2) % n] - p0;
                            Vector3 capFwd = new Vector3(nextSeg.x, 0f, nextSeg.z);
                            if (capFwd.sqrMagnitude > 0.01f) capFwd.Normalize(); else capFwd = fwd;

                            bool capTaperEnd = openFence[(i + 2) % n] || openFence[iPrev];
                            float capBaseY = p1.y + (capTaperEnd ? 0.36f : 0.48f);
                            float capH = (capTaperEnd ? 0.24f : 0.35f) + (SceneryNoise.Hash(bSeed, 7, 23) - 0.5f) * 0.07f;

                            Color capCol = capTints[ModHash(bSeed + 31, capTints.Length)];
                            Color capTop = Color.Lerp(capCol, new Color(0.96f, 0.90f, 0.77f), 0.35f);
                            Color capAO = Palette.Darker(capCol, 0.34f);

                            if (real)
                            {
                                blockBuilder.Surface = RealLook.Sandstone;
                                blockBuilder.SurfaceTint = 0.48f;
                                blockBuilder.SurfaceShade = 0.06f;
                            }
                            blockBuilder.AddStoneBlock(
                                new Vector3(capPos.x, capBaseY, capPos.z), capFwd,
                                halfWidth: 0.39f + wNoise * 0.4f,
                                height: capH,
                                halfLength: Mathf.Clamp(segLen * 0.49f, 0.65f, 1.85f),
                                topTaper: 0.88f,
                                sideCol: capCol, topCol: capTop, baseAOCol: capAO);
                        }

                        // Occasional grounding verge stone tucked against the outside toe of the block wall.
                        if ((i % 4 == 0) && SceneryNoise.Hash(bSeed, 9, 29) > 0.35f)
                        {
                            Vector3 toePos = mid + outDir * (1.08f + SceneryNoise.Hash(bSeed, 13, 31) * 0.45f);
                            float toeY = field.SampleVisualY(toePos.x, toePos.z) - 0.14f;
                            Color rc = edgeRockTints[ModHash(bSeed + 19, edgeRockTints.Length)];
                            if (real)
                            {
                                edgingBuilder.Surface = (ModHash(bSeed + 19, 2) == 0) ? RealLook.RedRock : RealLook.Rubble;
                                edgingBuilder.SurfaceTint = 0.52f;
                                edgingBuilder.SurfaceShade = 0.16f;
                            }
                            edgingBuilder.AddEdgingStone(
                                new Vector3(toePos.x, toeY, toePos.z), fwd,
                                rx: 0.42f + SceneryNoise.Hash(bSeed, 17, 7) * 0.30f,
                                height: 0.38f + SceneryNoise.Hash(bSeed, 19, 13) * 0.32f,
                                rz: 0.65f + SceneryNoise.Hash(bSeed, 23, 3) * 0.45f,
                                baseCol: rc, topCol: Color.Lerp(rc, capTints[0], 0.28f),
                                shadowCol: Palette.Darker(rc, 0.46f), seed: bSeed + 55);
                        }
                    }
                    else
                    {
                        // Low rough sandstone rock edging along open ranch-fence stretches (~0.45-0.78 m tall).
                        int stonesInSeg = segLen > 3.6f ? 2 : 1;
                        for (int st = 0; st < stonesInSeg; st++)
                        {
                            float t = stonesInSeg == 1 ? 0.5f : (st == 0 ? 0.26f : 0.74f);
                            int sSeed = bSeed + st * 41;
                            Vector3 sp = Vector3.Lerp(p0, p1, t) + outDir * (0.48f + SceneryNoise.Hash(sSeed, 4, 9) * 0.32f);
                            float groundY = Mathf.Min(sp.y, field.SampleVisualY(sp.x, sp.z)) - 0.18f;
                            float stoneH = 0.48f + SceneryNoise.Hash(sSeed, 5, 13) * 0.34f;
                            float rx = 0.48f + SceneryNoise.Hash(sSeed, 6, 17) * 0.30f;
                            float rz = Mathf.Clamp(segLen * (stonesInSeg == 1 ? 0.44f : 0.28f), 0.55f, 1.35f)
                                     * (0.86f + SceneryNoise.Hash(sSeed, 7, 21) * 0.26f);

                            Color rc = edgeRockTints[ModHash(sSeed, edgeRockTints.Length)];
                            Color rTop = Color.Lerp(rc, capTints[0], 0.30f);
                            Color rAO = Palette.Darker(rc, 0.46f);

                            if (real)
                            {
                                int pickSurf = ModHash(sSeed, 3);
                                edgingBuilder.Surface = pickSurf == 0 ? RealLook.RedRock : (pickSurf == 1 ? RealLook.Cliff : RealLook.Rubble);
                                edgingBuilder.SurfaceTint = 0.52f;
                                edgingBuilder.SurfaceShade = 0.14f;
                            }
                            edgingBuilder.AddEdgingStone(
                                new Vector3(sp.x, groundY, sp.z), fwd,
                                rx: rx, height: stoneH, rz: rz,
                                baseCol: rc, topCol: rTop, shadowCol: rAO, seed: sSeed);
                        }
                    }
                }

                // ---- B. Weathered wooden ranch fence running right behind the rock edging (~40% of track, with gaps) ----
                float clearMargin = half + 2.65f;
                float wpCursor = 0f;
                int runBayCount = 0;
                bool hasPrevPost = false;
                Vector3 prevPostPos = Vector3.zero;

                while (wpCursor < n - 1.5f)
                {
                    int iCur = Mathf.FloorToInt(wpCursor) % n;
                    int iEnd = Mathf.CeilToInt(wpCursor + 1.5f) % n;

                    if (!openFence[iCur] || !openFence[iEnd])
                    {
                        if (hasPrevPost)
                        {
                            PlaceFenceEndPost(shadowTr, mat, prevPostPos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                            hasPrevPost = false;
                            runBayCount = 0;
                        }
                        wpCursor = Mathf.Floor(wpCursor) + 1f;
                        continue;
                    }

                    // Occasional natural 9 m rustic gaps inside long fence stretches.
                    if (runBayCount >= 6 && ((runBayCount + sideIdx * 3) % 10 == 0))
                    {
                        if (hasPrevPost)
                        {
                            PlaceFenceEndPost(shadowTr, mat, prevPostPos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                            hasPrevPost = false;
                        }
                        runBayCount = 0;
                        wpCursor += 3.0f;
                        continue;
                    }

                    // Step exact 1.5 waypoints (~4.5 m) so every bay links post-to-post cleanly.
                    Vector3 pA = SampleWallLineOutward(line, centers, rights, wpCursor, sideSign, 1.38f);
                    Vector3 pB = SampleWallLineOutward(line, centers, rights, wpCursor + 1.5f, sideSign, 1.38f);
                    Vector3 mid = (pA + pB) * 0.5f;

                    bool validBay = field.IsClearOfRoad(pA, clearMargin)
                        && field.IsClearOfRoad(pB, clearMargin)
                        && field.IsClearOfRoad(mid, clearMargin)
                        && field.IsClearOfShortcut(mid, 6.5f);

                    if (!validBay)
                    {
                        if (hasPrevPost)
                        {
                            PlaceFenceEndPost(shadowTr, mat, prevPostPos, Quaternion.identity);
                            hasPrevPost = false;
                            runBayCount = 0;
                        }
                        wpCursor += 1.5f;
                        continue;
                    }

                    pA.y = field.SampleVisualY(pA.x, pA.z);
                    pB.y = field.SampleVisualY(pB.x, pB.z);
                    Vector3 seg = pB - pA;
                    float len = seg.magnitude;
                    if (len < 1.8f || len > 8.0f)
                    {
                        if (hasPrevPost)
                        {
                            PlaceFenceEndPost(shadowTr, mat, prevPostPos, Quaternion.identity);
                            hasPrevPost = false;
                            runBayCount = 0;
                        }
                        wpCursor += 1.5f;
                        continue;
                    }

                    Quaternion rot = Quaternion.LookRotation(seg.normalized, Vector3.up);
                    float zScale = len / SceneryMeshes.FenceBayLength;
                    float yScale = Random.Range(0.93f, 1.07f);

                    var bayGo = PlaceSceneryMesh("FenceRail", shadowTr, SceneryMeshes.FenceSegment((iCur + sideIdx) % 3), mat,
                        pA, rot, new Vector3(1f, yScale, zScale), castShadows: true);
                    AddSimpleBoxCollider(bayGo,
                        new Vector3(0.05f, 0.72f, SceneryMeshes.FenceBayLength * 0.5f),
                        new Vector3(0.32f, 1.44f, SceneryMeshes.FenceBayLength));
                    placedBig.Add(new PlacedFootprint(mid.x, mid.z, 1.15f));

                    // Grass tufts & occasional tumbleweed tucked along the fence posts.
                    if ((runBayCount & 1) == 0)
                    {
                        Vector3 gp = pA + rights[iCur] * (sideSign * Random.Range(0.45f, 1.35f));
                        if (field.IsClearOfRoad(gp, half + 2.8f))
                        {
                            gp.y = field.SampleVisualY(gp.x, gp.z);
                            PlaceSceneryMesh("GrassTuft", detailTr, SceneryMeshes.GrassTuft(Random.Range(0, 3)), mat,
                                gp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                                Vector3.one * Random.Range(0.95f, 1.50f), castShadows: false);
                        }
                    }
                    if (runBayCount == 3 && Random.value < 0.55f)
                    {
                        Vector3 tp = pA + rights[iCur] * (sideSign * 1.10f);
                        if (field.IsClearOfRoad(tp, half + 2.9f))
                        {
                            tp.y = field.SampleVisualY(tp.x, tp.z);
                            PlaceSceneryMesh("Tumbleweed", detailTr, SceneryMeshes.Tumbleweed(Random.Range(0, 3)), mat,
                                tp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                                Vector3.one * Random.Range(0.85f, 1.25f), castShadows: false);
                        }
                    }

                    prevPostPos = pB;
                    hasPrevPost = true;
                    runBayCount++;
                    wpCursor += 1.5f;
                }

                if (hasPrevPost)
                    PlaceFenceEndPost(shadowTr, mat, prevPostPos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            }

            if (blockBuilder.TriangleCount > 0)
            {
                PlaceSceneryMesh("MesaBlockWall", shadowTr, blockBuilder.ToMesh("MesaBlockWall"), mat,
                    Vector3.zero, Quaternion.identity, Vector3.one, castShadows: true);
            }
            if (edgingBuilder.TriangleCount > 0)
            {
                PlaceSceneryMesh("MesaRockEdging", shadowTr, edgingBuilder.ToMesh("MesaRockEdging"), mat,
                    Vector3.zero, Quaternion.identity, Vector3.one, castShadows: true);
            }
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

        static int ModHash(int seed, int mod)
        {
            uint h = (uint)(seed * 374761393);
            h = (h ^ (h >> 13)) * 1274126177u;
            return (int)((h ^ (h >> 16)) % (uint)mod);
        }

        static void PlaceFenceEndPost(Transform shadowTr, Material mat, Vector3 pos, Quaternion rot)
        {
            var postGo = PlaceSceneryMesh("FencePost", shadowTr, SceneryMeshes.FenceEndPost(), mat,
                pos, rot, Vector3.one, castShadows: true);
            AddSimpleBoxCollider(postGo, new Vector3(0f, 0.70f, 0f), new Vector3(0.32f, 1.45f, 0.32f));
        }

        // -----------------------------------------------------------------------------
        //  1. HERO STONE ARCH LANDMARK
        // -----------------------------------------------------------------------------

        static void PlaceStoneArchLandmark(Transform shadowTr, Transform detailTr, Material mat,
                                           TrackDefinition def, List<Vector3> centers, List<Vector3> rights,
                                           TrackField field, List<PlacedFootprint> placedBig,
                                           List<PlacedFootprint> realCliffFeet = null)
        {
            int n = centers.Count;
            float half = def.Width * 0.5f;
            int viewWp = 12 % n;
            Vector3 eye = centers[viewWp];
            Vector3 fwd = centers[(viewWp + 2) % n] - eye;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            fwd.Normalize();

            bool found = false;
            Vector3 bestPos = Vector3.zero;
            float bestScore = float.MaxValue;

            int startK = Mathf.Min(28, n / 4);
            int endK = Mathf.Min(72, n / 2);
            for (int k = startK; k <= endK; k += 2)
            {
                int idx = (viewWp + k) % n;
                for (int side = -1; side <= 1; side += 2)
                {
                    for (float off = 32f; off <= 58f; off += 6f)
                    {
                        Vector3 cand = centers[idx] + rights[idx] * (side * (half + off));
                        if (!field.IsClearOfRoad(cand, half + 26f)) continue;
                        if (!field.IsClearOfShortcut(cand, 22f)) continue;

                        Vector3 delta = cand - eye;
                        delta.y = 0f;
                        float dist = delta.magnitude;
                        if (dist < 75f || dist > 165f) continue;

                        float ang = Vector3.Angle(fwd, delta);
                        if (ang < 11f || ang > 30f) continue;

                        Quaternion testRot = Quaternion.LookRotation(delta.normalized, Vector3.up)
                                           * Quaternion.Euler(0f, 14f, 0f);
                        Vector3 testRight = testRot * Vector3.right;
                        Vector3 legL = cand - testRight * 17f;
                        Vector3 legR = cand + testRight * 17f;
                        if (!field.IsClearOfRoad(legL, half + 12f) || !field.IsClearOfRoad(legR, half + 12f))
                            continue;
                        if (!field.IsClearOfShortcut(legL, 12f) || !field.IsClearOfShortcut(legR, 12f))
                            continue;

                        float score = Mathf.Abs(dist - 112f) * 0.6f + Mathf.Abs(ang - 19f) * 3.5f;
                        if (score < bestScore)
                        {
                            bestScore = score;
                            bestPos = cand;
                            found = true;
                        }
                    }
                }
            }

            if (!found)
            {
                int fallbackIdx = (viewWp + Mathf.Min(36, n / 4)) % n;
                for (int side = 1; side >= -1; side -= 2)
                {
                    Vector3 cand = centers[fallbackIdx] + rights[fallbackIdx] * (side * (half + 38f));
                    if (field.IsClearOfRoad(cand, half + 22f))
                    {
                        bestPos = cand;
                        found = true;
                        break;
                    }
                }
            }

            if (!found) return;

            float groundY = field.SampleVisualY(bestPos.x, bestPos.z);
            Vector3 archPos = new Vector3(bestPos.x, groundY - 0.8f, bestPos.z);

            Vector3 lookDir = archPos - eye;
            lookDir.y = 0f;
            if (lookDir.sqrMagnitude < 0.001f) lookDir = Vector3.forward;
            Quaternion archRot = Quaternion.LookRotation(lookDir.normalized, Vector3.up)
                               * Quaternion.Euler(0f, 14f, 0f);

            const float archScale = 1.15f;
            var archGo = PlaceSceneryMesh("StoneArch", shadowTr, SceneryMeshes.StoneArch(), mat,
                archPos, archRot, Vector3.one * archScale, castShadows: true);
            AddSimpleBoxCollider(archGo, new Vector3(-14.2f, 7.5f, 0.5f), new Vector3(6.8f, 16f, 6.8f));
            AddSimpleBoxCollider(archGo, new Vector3(13.8f, 7.5f, -0.5f), new Vector3(6.8f, 16f, 6.8f));
            placedBig.Add(new PlacedFootprint(archPos.x, archPos.z, 22f));

            Vector3 archRight = archRot * Vector3.right;
            for (int leg = -1; leg <= 1; leg += 2)
            {
                Vector3 foot = archPos + archRight * (leg * 16.5f);
                if (realCliffFeet != null)
                    realCliffFeet.Add(new PlacedFootprint(foot.x, foot.z, 6.5f));
                for (int b = 0; b < 2; b++)
                {
                    Vector3 bp = foot + new Vector3(Random.Range(-6f, 6f), 0f, Random.Range(-6f, 6f));
                    if (!field.IsClearOfRoad(bp, half + 8.5f)) continue;
                    bp.y = field.SampleVisualY(bp.x, bp.z);
                    float bs = Random.Range(1.2f, 1.9f);
                    var rockGo = PlaceSceneryMesh("ChocolateRock", shadowTr, SceneryMeshes.BoulderCluster(b + (leg > 0 ? 2 : 0)),
                        mat, bp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * bs, true);
                    AddSimpleBoxCollider(rockGo, new Vector3(0f, 0.7f, 0f), new Vector3(2.2f, 1.4f, 2.0f));
                }
                ScatterGroundDetailAround(shadowTr, detailTr, mat, field, half, foot, 5f, 12f, 2, 4);
            }
        }

        // -----------------------------------------------------------------------------
        //  2. CLOSE-LOOMING CANYON FORMATIONS, MIDGROUND CLUSTERS, BACKGROUND RANGES & INFIELD
        // -----------------------------------------------------------------------------

        static void PlaceCloseLoomingFormations(Transform shadowTr, Transform detailTr, Material mat, float half,
                                                List<Vector3> centers, List<Vector3> rights,
                                                TrackField field, List<PlacedFootprint> placedBig,
                                                List<PlacedFootprint> realCliffFeet = null)
        {
            int n = centers.Count;

            // Dramatic canyon cliffs looming close over the road (16-34 m from road edge),
            // including scenic framers ahead of the main chase camera viewpoints (12, 60, 110).
            int[] heroCliffs = { 21 % n, 54 % n, 76 % n, 104 % n, 132 % n };
            for (int h = 0; h < heroCliffs.Length; h++)
            {
                int wp = heroCliffs[h];
                float side = (h % 2 == 0) ? -1f : 1f;
                float xzScale = Random.Range(9.5f, 13.5f);
                float yScale = Random.Range(22f, 34f);
                float footprintR = xzScale * 1.48f;
                float dist = footprintR + Random.Range(10.5f, 17.5f);

                Vector3 p = centers[wp] + rights[wp] * (side * (half + dist));
                if (!field.IsClearOfRoad(p, half + 5.8f + footprintR)) continue;
                if (!field.IsClearOfShortcut(p, 12f + footprintR)) continue;
                if (!HasSpace(placedBig, p.x, p.z, footprintR * 0.92f)) continue;

                p.y = field.SampleVisualY(p.x, p.z) - 1.4f;
                bool useMesa = (h % 2 == 1);
                Mesh mesh = useMesa ? SceneryMeshes.Mesa(h % 4) : SceneryMeshes.Butte(h % 4);
                float xMul = Random.Range(0.84f, 1.12f);
                float zMul = Random.Range(0.76f, 1.04f);
                var go = PlaceSceneryMesh("MesaButte", shadowTr, mesh, mat,
                    p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                    new Vector3(xzScale * xMul, yScale, xzScale * zMul), castShadows: true);
                AddSimpleBoxCollider(go, new Vector3(0f, 0.45f, 0f),
                    useMesa ? new Vector3(1.60f, 0.90f, 1.40f) : new Vector3(1.35f, 0.90f, 1.25f));
                placedBig.Add(new PlacedFootprint(p.x, p.z, footprintR));

                // Dress the looming talus apron toe with boulders and desert scrub.
                Vector3 toRoad = (centers[wp] - p);
                toRoad.y = 0f;
                if (toRoad.sqrMagnitude > 0.01f) toRoad.Normalize();
                Vector3 toe = p + toRoad * (footprintR * 0.85f);
                if (realCliffFeet != null)
                    realCliffFeet.Add(new PlacedFootprint(toe.x, toe.z, footprintR * 0.45f));
                ScatterGroundDetailAround(shadowTr, detailTr, mat, field, half, toe, 1.5f, 8.5f, 2, 4);
            }

            // Additional close-looming canyon buttes around the rest of the lap.
            int step = Mathf.Max(26, n / 12);
            for (int i = 18; i < n; i += step)
            {
                float side = ((i / step) % 2 == 0) ? 1f : -1f;
                if (Random.value > 0.65f) continue;

                float xzScale = Random.Range(7.5f, 11.8f);
                float yScale = Random.Range(16f, 28f);
                float footprintR = xzScale * 1.42f;
                float dist = footprintR + Random.Range(9.5f, 18.0f);
                Vector3 p = centers[i] + rights[i] * (side * (half + dist));

                if (!field.IsClearOfRoad(p, half + 5.8f + footprintR)) continue;
                if (!field.IsClearOfShortcut(p, 12f + footprintR)) continue;
                if (!HasSpace(placedBig, p.x, p.z, footprintR * 0.90f)) continue;

                p.y = field.SampleVisualY(p.x, p.z) - 1.2f;
                float xMul = Random.Range(0.84f, 1.12f);
                float zMul = Random.Range(0.74f, 1.04f);
                var go = PlaceSceneryMesh("MesaButte", shadowTr, SceneryMeshes.Butte(Random.Range(0, 4)), mat,
                    p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                    new Vector3(xzScale * xMul, yScale, xzScale * zMul), castShadows: true);
                AddSimpleBoxCollider(go, new Vector3(0f, 0.45f, 0f), new Vector3(1.35f, 0.90f, 1.25f));
                placedBig.Add(new PlacedFootprint(p.x, p.z, footprintR));
            }
        }

        static void PlaceBackgroundMesas(Transform shadowTr, Material mat, float half,
                                         List<Vector3> centers, List<Vector3> rights,
                                         TrackField field, List<PlacedFootprint> placedBig, int worldSeed)
        {
            int n = centers.Count;
            Vector3 mid = field.TrackMid;

            // Clustered outer canyon rim ranges (85-265 m out): groups of 2-3 varied mesas
            // with scenic desert valleys & vistas left open between ranges.
            int clusterStep = Mathf.Max(14, n / 12);
            int clusterIdx = 0;

            for (int i = 4; i < n; i += clusterStep)
            {
                int wp = (i + Random.Range(0, Mathf.Max(1, clusterStep / 3))) % n;
                Vector3 c = centers[wp];
                Vector3 r = rights[wp];

                Vector3 fromMid = c - mid;
                fromMid.y = 0f;
                float outSign = Vector3.Dot(r, fromMid) >= 0f ? 1f : -1f;
                Vector3 outDir = r * outSign;
                Vector3 tangent = Vector3.Cross(Vector3.up, outDir).normalized;

                bool farBand = (clusterIdx & 1) == 1;
                float anchorDist = farBand ? Random.Range(148f, 245f) : Random.Range(86f, 138f);
                Vector3 anchor = c + outDir * (half + anchorDist);

                int countInRange = Random.Range(2, 4); // 2-3 mesas per range cluster
                for (int m = 0; m < countInRange; m++)
                {
                    float lateralOff = m == 0 ? 0f : (m == 1 ? Random.Range(28f, 52f) : Random.Range(-52f, -28f));
                    float depthOff = m == 0 ? 0f : Random.Range(-22f, 28f);
                    Vector3 p = anchor + tangent * lateralOff + outDir * depthOff;

                    float xzScale = m == 0
                        ? (farBand ? Random.Range(24f, 36f) : Random.Range(18f, 27f))
                        : (farBand ? Random.Range(16f, 25f) : Random.Range(12f, 19f));
                    float yScale = m == 0
                        ? (farBand ? Random.Range(42f, 64f) : Random.Range(28f, 46f))
                        : (farBand ? Random.Range(28f, 46f) : Random.Range(18f, 32f));
                    float footprintR = xzScale * 1.48f;

                    if (!field.IsClearOfRoad(p, half + 26f + footprintR * 0.72f)) continue;
                    if (!HasSpace(placedBig, p.x, p.z, footprintR * 0.80f)) continue;

                    p.y = field.SampleVisualY(p.x, p.z) - 2.4f;
                    Quaternion rot = Quaternion.LookRotation(tangent, Vector3.up)
                                   * Quaternion.Euler(0f, Random.Range(-35f, 35f), 0f);

                    int variant = (clusterIdx + m + worldSeed) & 3;
                    Mesh mesh = (m == 2 && Random.value < 0.5f)
                        ? SceneryMeshes.Butte(variant)
                        : SceneryMeshes.Mesa(variant);
                    float xMul = Random.Range(0.85f, 1.18f);
                    float zMul = Random.Range(0.72f, 1.06f);
                    var mesaGo = PlaceSceneryMesh("MesaButte", shadowTr, mesh, mat,
                        p, rot, new Vector3(xzScale * xMul, yScale, xzScale * zMul), castShadows: true);
                    AddSimpleBoxCollider(mesaGo, new Vector3(0f, 0.45f, 0f), new Vector3(1.60f, 0.90f, 1.40f));
                    placedBig.Add(new PlacedFootprint(p.x, p.z, footprintR));
                }

                clusterIdx++;
            }
        }

        static void PlaceMidgroundClusters(Transform shadowTr, Transform detailTr, Material mat, float half,
                                           List<Vector3> centers, List<Vector3> rights,
                                           TrackField field, List<PlacedFootprint> placedBig, int worldSeed)
        {
            int n = centers.Count;
            // Doubled midground density organized in distinct clusters (2-3 buttes/mesas per group)
            // with open pale-sand expanses preserved between groups.
            int step = Mathf.Max(14, n / 16);

            for (int i = 7; i < n; i += step)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float clusterMask = SceneryNoise.Value2D(i * 0.08f + side * 5.7f, 11.4f, worldSeed + 41);
                    if (clusterMask < 0.36f || Random.value > 0.66f) continue;

                    float anchorDist = Random.Range(36f, 84f);
                    Vector3 anchor = centers[i] + rights[i] * (side * (half + anchorDist));

                    int groupSize = Random.Range(2, 4); // 2-3 varied formations per cluster
                    int spawned = 0;

                    for (int k = 0; k < groupSize; k++)
                    {
                        Vector2 off = k == 0
                            ? Vector2.zero
                            : Random.insideUnitCircle.normalized * Random.Range(15f, 28f);
                        Vector3 p = anchor + new Vector3(off.x, 0f, off.y);

                        bool bigLeader = k == 0;
                        float xzScale = bigLeader ? Random.Range(9.0f, 14.5f) : Random.Range(5.5f, 9.8f);
                        float yScale = bigLeader ? Random.Range(16f, 30f) : Random.Range(9f, 20f);
                        float footprintR = xzScale * 1.42f;

                        if (!field.IsClearOfRoad(p, half + 10f + footprintR)) continue;
                        if (!field.IsClearOfShortcut(p, 12f + footprintR)) continue;
                        if (!HasSpace(placedBig, p.x, p.z, footprintR * 0.85f)) continue;

                        p.y = field.SampleVisualY(p.x, p.z) - 1.2f;
                        Mesh mesh = (bigLeader && Random.value < 0.42f)
                            ? SceneryMeshes.Mesa(Random.Range(0, 4))
                            : SceneryMeshes.Butte(Random.Range(0, 4));
                        float xMul = Random.Range(0.84f, 1.14f);
                        float zMul = Random.Range(0.74f, 1.04f);
                        var go = PlaceSceneryMesh("MesaButte", shadowTr, mesh, mat,
                            p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                            new Vector3(xzScale * xMul, yScale, xzScale * zMul), castShadows: true);
                        AddSimpleBoxCollider(go, new Vector3(0f, 0.45f, 0f), new Vector3(1.38f, 0.90f, 1.28f));
                        placedBig.Add(new PlacedFootprint(p.x, p.z, footprintR));
                        spawned++;
                    }

                    if (spawned > 0)
                        ScatterGroundDetailAround(shadowTr, detailTr, mat, field, half, anchor, 8f, 22f, 2, 4);
                }
            }
        }

        static void PlaceInfieldDesertClusters(Transform shadowTr, Transform detailTr, Material mat, float half,
                                               TrackField field, List<PlacedFootprint> placedBig, int worldSeed)
        {
            // Populates the broad central basin inside the track loop with distinct geological islands
            // separated by open desert flats so the high aerial view looks composed and rich, not barren.
            Vector3 mid = field.TrackMid;
            float spanX = (field.TrackMax.x - field.TrackMin.x) * 0.5f;
            float spanZ = (field.TrackMax.z - field.TrackMin.z) * 0.5f;

            // 1. 4 separated infield mesa/butte cluster islands across the basin.
            Vector2[] islandNorms =
            {
                new Vector2( 0.00f,  0.04f),
                new Vector2(-0.40f,  0.22f),
                new Vector2( 0.38f, -0.18f),
                new Vector2(-0.18f, -0.34f),
                new Vector2( 0.28f,  0.32f)
            };

            for (int k = 0; k < islandNorms.Length; k++)
            {
                Vector3 anchor = mid + new Vector3(
                    islandNorms[k].x * spanX * 0.85f + Random.Range(-14f, 14f),
                    0f,
                    islandNorms[k].y * spanZ * 0.85f + Random.Range(-12f, 12f));

                int count = (k < 2) ? 2 : 1;
                for (int m = 0; m < count; m++)
                {
                    Vector2 jitter = m == 0 ? Vector2.zero : Random.insideUnitCircle.normalized * Random.Range(20f, 34f);
                    Vector3 p = anchor + new Vector3(jitter.x, 0f, jitter.y);

                    bool isMesa = (m == 0 && k < 3);
                    float xzScale = isMesa ? Random.Range(14f, 21f) : Random.Range(8.5f, 13.5f);
                    float yScale = isMesa ? Random.Range(24f, 40f) : Random.Range(14f, 26f);
                    float footprintR = xzScale * 1.48f;

                    if (!field.IsClearOfRoad(p, half + 26f + footprintR)) continue;
                    if (!field.IsClearOfShortcut(p, 18f + footprintR)) continue;
                    if (!HasSpace(placedBig, p.x, p.z, footprintR * 0.95f)) continue;

                    p.y = field.SampleVisualY(p.x, p.z) - 1.8f;
                    Mesh mesh = isMesa ? SceneryMeshes.Mesa((k + m) % 4) : SceneryMeshes.Butte((k + m) % 4);
                    float xMul = Random.Range(0.84f, 1.14f);
                    float zMul = Random.Range(0.74f, 1.04f);
                    var go = PlaceSceneryMesh("MesaButte", shadowTr, mesh, mat,
                        p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                        new Vector3(xzScale * xMul, yScale, xzScale * zMul), castShadows: true);
                    AddSimpleBoxCollider(go, new Vector3(0f, 0.45f, 0f),
                        isMesa ? new Vector3(1.60f, 0.90f, 1.40f) : new Vector3(1.35f, 0.90f, 1.25f));
                    placedBig.Add(new PlacedFootprint(p.x, p.z, footprintR));
                }

                // Pair infield islands with a flanking hoodoo/fin garden, boulder field, or cactus grove.
                Vector3 flank = anchor + new Vector3(Random.Range(-28f, 28f), 0f, Random.Range(-24f, 24f));
                if (field.IsClearOfRoad(flank, half + 18f) && field.IsClearOfShortcut(flank, 14f))
                {
                    if (k % 3 == 0)
                        SpawnHoodooFinGroupAt(shadowTr, detailTr, mat, half, flank, field, placedBig, minSpires: 3, maxSpires: 5);
                    else if (k % 3 == 1)
                        SpawnBoulderFieldAt(shadowTr, detailTr, mat, half, flank, field, placedBig);
                    else
                        SpawnSaguaroGrovesAt(shadowTr, detailTr, mat, half, flank, field, placedBig, minCount: 5, maxCount: 8);
                }
            }

            // 2. Additional infield cactus groves, hoodoo groups and boulder fields in open pockets.
            for (int pIdx = 0; pIdx < 9; pIdx++)
            {
                float ang = (pIdx / 9f) * (Mathf.PI * 2f) + SceneryNoise.Hash(worldSeed, pIdx, 17) * 0.5f;
                float rFrac = Random.Range(0.22f, 0.62f);
                Vector3 p = mid + new Vector3(Mathf.Cos(ang) * spanX * rFrac, 0f, Mathf.Sin(ang) * spanZ * rFrac);
                if (!field.IsClearOfRoad(p, half + 16f) || !field.IsClearOfShortcut(p, 14f)) continue;
                if (!HasSpace(placedBig, p.x, p.z, 10f)) continue;

                int kind = pIdx % 3;
                if (kind == 0)
                    SpawnSaguaroGrovesAt(shadowTr, detailTr, mat, half, p, field, placedBig, minCount: 4, maxCount: 7);
                else if (kind == 1)
                    SpawnBoulderFieldAt(shadowTr, detailTr, mat, half, p, field, placedBig);
                else
                    SpawnHoodooFinGroupAt(shadowTr, detailTr, mat, half, p, field, placedBig, minSpires: 3, maxSpires: 5);
            }
        }

        // -----------------------------------------------------------------------------
        //  3. HOODOOS & ROCK FINS (thin standing spires 6-18 m in groups)
        // -----------------------------------------------------------------------------

        static void PlaceHoodooAndFinGroups(Transform shadowTr, Transform detailTr, Material mat, float half,
                                            List<Vector3> centers, List<Vector3> rights,
                                            TrackField field, List<PlacedFootprint> placedBig, int worldSeed)
        {
            int n = centers.Count;

            // Two scenic hero spire groups visible from main chase camera stretches.
            int[] heroSpots = { 24 % n, 68 % n, 118 % n };
            for (int h = 0; h < heroSpots.Length; h++)
            {
                int wp = heroSpots[h];
                float side = (h % 2 == 0) ? 1f : -1f;
                Vector3 anchor = centers[wp] + rights[wp] * (side * (half + Random.Range(22f, 36f)));
                if (field.IsClearOfRoad(anchor, half + 14f) && field.IsClearOfShortcut(anchor, 12f))
                    SpawnHoodooFinGroupAt(shadowTr, detailTr, mat, half, anchor, field, placedBig, minSpires: 3, maxSpires: 5);
            }

            // Clustered midground hoodoo & rock-fin spire gardens around the loop.
            int step = Mathf.Max(22, n / 12);
            for (int i = 11; i < n; i += step)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float mask = SceneryNoise.Value2D(i * 0.09f - side * 6.4f, 27.1f, worldSeed + 193);
                    if (mask < 0.44f || Random.value > 0.58f) continue;

                    float dist = Random.Range(22f, 78f);
                    Vector3 anchor = centers[i] + rights[i] * (side * (half + dist));
                    if (!field.IsClearOfRoad(anchor, half + 14f)) continue;
                    if (!field.IsClearOfShortcut(anchor, 12f)) continue;
                    if (!HasSpace(placedBig, anchor.x, anchor.z, 9f)) continue;

                    SpawnHoodooFinGroupAt(shadowTr, detailTr, mat, half, anchor, field, placedBig, minSpires: 3, maxSpires: 5);
                }
            }
        }

        static void SpawnHoodooFinGroupAt(Transform shadowTr, Transform detailTr, Material mat, float half,
                                          Vector3 anchor, TrackField field, List<PlacedFootprint> placedBig,
                                          int minSpires, int maxSpires)
        {
            int count = Random.Range(minSpires, maxSpires + 1);
            int spawned = 0;
            float baseYaw = Random.Range(0f, 360f);

            for (int k = 0; k < count; k++)
            {
                Vector2 jitter = k == 0
                    ? Vector2.zero
                    : Random.insideUnitCircle.normalized * Random.Range(3.8f, 9.8f);
                Vector3 p = anchor + new Vector3(jitter.x, 0f, jitter.y);

                bool isFin = (k == 0 && Random.value < 0.55f) || (k > 0 && Random.value < 0.45f);
                float yScale = isFin ? Random.Range(8.5f, 18.0f) : Random.Range(6.0f, 14.5f);
                float xzScale = isFin ? Random.Range(1.7f, 2.9f) : Random.Range(1.4f, 2.4f);
                float rad = xzScale * (isFin ? 2.2f : 1.35f);

                if (!field.IsClearOfRoad(p, half + 8.5f + rad)) continue;
                if (!field.IsClearOfShortcut(p, 9f + rad)) continue;
                if (!HasSpace(placedBig, p.x, p.z, rad * 0.78f)) continue;

                p.y = field.SampleVisualY(p.x, p.z) - 0.6f;
                // Align rock fins roughly along a shared geological strike angle for natural realism.
                float yaw = isFin ? (baseYaw + Random.Range(-18f, 18f)) : Random.Range(0f, 360f);
                Mesh mesh = isFin ? SceneryMeshes.RockFin(Random.Range(0, 4)) : SceneryMeshes.Hoodoo(Random.Range(0, 4));
                var go = PlaceSceneryMesh("MesaButte", shadowTr, mesh, mat,
                    p, Quaternion.Euler(0f, yaw, 0f),
                    new Vector3(xzScale, yScale, xzScale), castShadows: true);
                AddSimpleBoxCollider(go, new Vector3(0f, 0.45f, 0f),
                    isFin ? new Vector3(2.8f, 0.90f, 0.95f) : new Vector3(1.15f, 0.90f, 1.15f));
                placedBig.Add(new PlacedFootprint(p.x, p.z, rad * 0.85f));
                spawned++;
            }

            if (spawned > 0)
                ScatterGroundDetailAround(shadowTr, detailTr, mat, field, half, anchor, 2.5f, 11f, 2, 4);
        }

        // -----------------------------------------------------------------------------
        //  4. BOULDER FIELDS (grouped rocks & scree with open desert between fields)
        // -----------------------------------------------------------------------------

        static void PlaceBoulderFields(Transform shadowTr, Transform detailTr, Material mat, float half,
                                       List<Vector3> centers, List<Vector3> rights,
                                       TrackField field, List<PlacedFootprint> placedBig, int worldSeed)
        {
            int n = centers.Count;
            int step = Mathf.Max(14, n / 18);

            for (int i = 4; i < n; i += step)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float density = SceneryNoise.Value2D(i * 0.10f - side * 4.7f, 19.2f, worldSeed + 71);
                    if (density < 0.42f || Random.value > 0.62f) continue;

                    float dist = Random.Range(14f, 76f);
                    Vector3 anchor = centers[i] + rights[i] * (side * (half + dist));
                    if (!field.IsClearOfRoad(anchor, half + 9.5f)) continue;
                    if (!field.IsClearOfShortcut(anchor, 10f)) continue;
                    if (!HasSpace(placedBig, anchor.x, anchor.z, 5.5f)) continue;

                    SpawnBoulderFieldAt(shadowTr, detailTr, mat, half, anchor, field, placedBig);
                }
            }
        }

        static void SpawnBoulderFieldAt(Transform shadowTr, Transform detailTr, Material mat, float half,
                                        Vector3 anchor, TrackField field, List<PlacedFootprint> placedBig)
        {
            int count = Random.Range(4, 7); // 4-6 boulders/clusters per boulder field
            int spawned = 0;

            for (int k = 0; k < count; k++)
            {
                Vector2 off = k == 0 ? Vector2.zero : Random.insideUnitCircle * Random.Range(3.5f, 12.5f);
                Vector3 p = anchor + new Vector3(off.x, 0f, off.y);

                bool bigCluster = k < 2;
                float scale = bigCluster ? Random.Range(1.25f, 2.35f) : (k < 4 ? Random.Range(0.95f, 1.65f) : Random.Range(0.55f, 0.95f));
                float rad = (bigCluster ? 2.0f : 1.15f) * scale;

                if (!field.IsClearOfRoad(p, half + 5.0f + rad)) continue;
                if (!field.IsClearOfShortcut(p, 6.5f + rad)) continue;
                if (!HasSpace(placedBig, p.x, p.z, rad * 0.82f)) continue;

                p.y = field.SampleVisualY(p.x, p.z);
                if (bigCluster)
                {
                    var go = PlaceSceneryMesh("ChocolateRock", shadowTr,
                        SceneryMeshes.BoulderCluster(Random.Range(0, 4)), mat,
                        p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                        new Vector3(scale, scale * Random.Range(0.85f, 1.15f), scale), castShadows: true);
                    AddSimpleBoxCollider(go, new Vector3(0f, 0.72f, 0f), new Vector3(2.4f, 1.45f, 2.2f));
                    placedBig.Add(new PlacedFootprint(p.x, p.z, rad));
                }
                else if (k < 4)
                {
                    var go = PlaceSceneryMesh("ChocolateRock", shadowTr,
                        SceneryMeshes.Rock(Random.Range(0, 4)), mat,
                        p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                        new Vector3(scale, scale * Random.Range(0.75f, 1.15f), scale), castShadows: true);
                    AddSimpleBoxCollider(go, new Vector3(0f, 0.48f, 0f), new Vector3(1.45f, 0.95f, 1.35f));
                    placedBig.Add(new PlacedFootprint(p.x, p.z, rad));
                }
                else
                {
                    PlaceSceneryMesh("SmallRock", detailTr, SceneryMeshes.SmallRock(Random.Range(0, 4)), mat,
                        p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                        new Vector3(scale, scale * 0.75f, scale), castShadows: false);
                }
                spawned++;
            }

            if (spawned > 0)
                ScatterGroundDetailAround(shadowTr, detailTr, mat, field, half, anchor, 2.0f, 11.5f, 2, 4);
        }

        // -----------------------------------------------------------------------------
        //  5. CACTUS GROVES OF 4-8 (sage-green saguaros with open sand between groves)
        // -----------------------------------------------------------------------------

        static void PlaceSaguaroClusters(Transform shadowTr, Transform detailTr, Material mat, float half,
                                         List<Vector3> centers, List<Vector3> rights,
                                         TrackField field, List<PlacedFootprint> placedBig, int worldSeed)
        {
            int n = centers.Count;

            // Iconic foreground-midground saguaro groves framing the three chase camera sightlines.
            int[] heroWaypoints = { 16 % n, 64 % n, 114 % n };
            for (int h = 0; h < heroWaypoints.Length; h++)
            {
                int wp = heroWaypoints[h];
                float side = (h % 2 == 0) ? -1f : 1f;
                Vector3 anchor = centers[wp] + rights[wp] * (side * (half + 11.5f));
                SpawnSaguaroGrovesAt(shadowTr, detailTr, mat, half, anchor, field, placedBig, minCount: 4, maxCount: 6);
            }

            // Clustered midground cactus groves of 4-8 with open desert sand left between groves.
            int step = Mathf.Max(14, n / 16);
            for (int i = 5; i < n; i += step)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float density = SceneryNoise.Value2D(i * 0.085f + side * 7.1f, worldSeed * 0.001f, worldSeed);
                    if (density < 0.45f || Random.value > 0.62f) continue;

                    float dist = Random.Range(12f, 68f);
                    Vector3 center = centers[i] + rights[i] * (side * (half + dist));
                    if (!field.IsClearOfRoad(center, half + 8.5f)) continue;
                    if (!HasSpace(placedBig, center.x, center.z, 4.5f)) continue;

                    SpawnSaguaroGrovesAt(shadowTr, detailTr, mat, half, center, field, placedBig, minCount: 4, maxCount: 8);
                }
            }
        }

        static void SpawnSaguaroGrovesAt(Transform shadowTr, Transform detailTr, Material mat, float half,
                                         Vector3 clusterCenter, TrackField field, List<PlacedFootprint> placedBig,
                                         int minCount, int maxCount)
        {
            int count = Random.Range(minCount, maxCount + 1);
            int spawned = 0;

            for (int k = 0; k < count; k++)
            {
                Vector2 jitter = k == 0
                    ? Vector2.zero
                    : Random.insideUnitCircle * Random.Range(3.2f, 13.5f);
                Vector3 p = clusterCenter + new Vector3(jitter.x, 0f, jitter.y);

                if (!field.IsClearOfRoad(p, half + 5.2f)) continue;
                if (!field.IsClearOfShortcut(p, 7f)) continue;
                if (!HasSpace(placedBig, p.x, p.z, 2.2f)) continue;

                p.y = field.SampleVisualY(p.x, p.z);
                int variant = k < 2 ? Random.Range(0, 2) : Random.Range(0, 4);
                float scale = k == 0 ? Random.Range(1.02f, 1.30f) : Random.Range(0.74f, 1.12f);

                var cactusGo = PlaceSceneryMesh("Trunk", shadowTr, SceneryMeshes.Saguaro(variant), mat,
                    p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * scale, castShadows: true);
                AddSimpleCapsuleCollider(cactusGo, new Vector3(0f, 2.3f, 0f), 0.42f, 4.6f);
                placedBig.Add(new PlacedFootprint(p.x, p.z, 1.8f * scale));
                spawned++;
            }

            if (spawned > 0)
            {
                ScatterGroundDetailAround(shadowTr, detailTr, mat, field, half, clusterCenter, 1.8f, 10.5f, 2, 4);

                // Companion prickly pear or barrel cactus inside the grove.
                Vector3 cp = clusterCenter + new Vector3(Random.Range(-5.5f, 5.5f), 0f, Random.Range(-5.5f, 5.5f));
                if (field.IsClearOfRoad(cp, half + 4.4f) && HasSpace(placedBig, cp.x, cp.z, 1.0f))
                {
                    cp.y = field.SampleVisualY(cp.x, cp.z);
                    if (Random.value < 0.55f)
                    {
                        float s = Random.Range(0.95f, 1.45f);
                        PlaceSceneryMesh("PricklyPear", shadowTr, SceneryMeshes.PricklyPear(Random.Range(0, 3)),
                            mat, cp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * s, true);
                    }
                    else
                    {
                        float s = Random.Range(0.85f, 1.35f);
                        var barrel = PlaceSceneryMesh("Trunk", shadowTr, SceneryMeshes.BarrelCactus(Random.Range(0, 3)),
                            mat, cp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * s, true);
                        AddSimpleCapsuleCollider(barrel, new Vector3(0f, 0.45f, 0f), 0.46f, 0.95f);
                        placedBig.Add(new PlacedFootprint(cp.x, cp.z, 0.9f * s));
                    }
                }
            }
        }

        static void PlaceDeadTrees(Transform shadowTr, Transform detailTr, Material mat, float half,
                                   List<Vector3> centers, List<Vector3> rights,
                                   TrackField field, List<PlacedFootprint> placedBig)
        {
            int n = centers.Count;
            int step = Mathf.Max(18, n / 15);

            for (int i = 9; i < n; i += step)
            {
                float side = (i % 2 == 0) ? 1f : -1f;
                if (Random.value > 0.70f) continue;

                float dist = Random.Range(14f, 64f);
                Vector3 p = centers[i] + rights[i] * (side * (half + dist));
                if (!field.IsClearOfRoad(p, half + 7f)) continue;
                if (!field.IsClearOfShortcut(p, 8f)) continue;
                if (!HasSpace(placedBig, p.x, p.z, 3.2f)) continue;

                p.y = field.SampleVisualY(p.x, p.z);
                float scale = Random.Range(0.92f, 1.42f);
                var treeGo = PlaceSceneryMesh("Trunk", shadowTr, SceneryMeshes.DeadTree(Random.Range(0, 3)), mat,
                    p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * scale, castShadows: true);
                AddSimpleCapsuleCollider(treeGo, new Vector3(0f, 1.8f, 0f), 0.42f, 3.6f);
                placedBig.Add(new PlacedFootprint(p.x, p.z, 2.5f * scale));

                ScatterGroundDetailAround(shadowTr, detailTr, mat, field, half, p, 0.8f, 4.0f, 1, 2);
            }
        }

        // -----------------------------------------------------------------------------
        //  6. DENSE 0-15 m ROADSIDE VERGE (rocks, clumped shrubs & grass, prickly pear,
        //     small cairns, weathered cart wheels, wooden sign posts)
        // -----------------------------------------------------------------------------

        static void PlaceRoadsideVerge(Transform shadowTr, Transform detailTr, Material mat, float half,
                                       List<Vector3> centers, List<Vector3> rights,
                                       TrackField field, List<PlacedFootprint> placedBig, int worldSeed)
        {
            int n = centers.Count;

            // ---- A. Dense organic verge clumps (0-15 m outside walls -> half + 2.8 .. half + 17.0 m) ----
            const int step = 3; // every ~9 m along BOTH sides, with organic clustering pockets
            for (int i = 0; i < n; i += step)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float patch = SceneryNoise.Value2D(i * 0.15f + side * 11.3f, 5.7f, worldSeed + 313);
                    if (patch < 0.24f || Random.value > 0.78f) continue;

                    // Biased toward near-wall verge (1-6 m outside wall) and outer verge (6-15 m outside wall).
                    float vergeOff = Random.value < 0.58f
                        ? Random.Range(3.2f, 8.2f)
                        : Random.Range(8.2f, 16.8f);
                    Vector3 anchor = centers[i] + rights[i] * (side * (half + vergeOff));
                    if (!field.IsClearOfRoad(anchor, half + 3.2f)) continue;
                    if (!field.IsClearOfShortcut(anchor, 5.5f)) continue;

                    // 1-2 angular verge rocks (small rocks stay non-solid low-tri detail; >1 m rocks get solid BoxCollider).
                    int rocks = Random.value < 0.74f ? Random.Range(1, 3) : 0;
                    for (int r = 0; r < rocks; r++)
                    {
                        Vector3 rp = anchor + new Vector3(Random.Range(-2.4f, 2.4f), 0f, Random.Range(-2.4f, 2.4f));
                        float s = Random.Range(0.36f, 1.28f);
                        bool solid = s > 0.62f;
                        if (!field.IsClearOfRoad(rp, half + (solid ? 3.8f + s * 0.9f : 3.0f))) continue;
                        if (solid && !HasSpace(placedBig, rp.x, rp.z, s * 0.95f)) continue;

                        rp.y = field.SampleVisualY(rp.x, rp.z);
                        Mesh rockMesh = solid ? SceneryMeshes.Rock(Random.Range(0, 4)) : SceneryMeshes.SmallRock(Random.Range(0, 4));
                        var rockGo = PlaceSceneryMesh(solid ? "ChocolateRock" : "SmallRock",
                            solid ? shadowTr : detailTr, rockMesh, mat,
                            rp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                            new Vector3(s, s * Random.Range(0.72f, 1.12f), s), castShadows: solid);
                        if (solid)
                        {
                            AddSimpleBoxCollider(rockGo, new Vector3(0f, 0.48f, 0f), new Vector3(1.45f, 0.95f, 1.35f));
                            placedBig.Add(new PlacedFootprint(rp.x, rp.z, s * 0.95f));
                        }
                    }

                    // Clumped olive & grey-green shrubs + dry straw grass tufts.
                    int shrubs = Random.value < 0.78f ? Random.Range(1, 3) : 0;
                    int grasses = Random.Range(2, 5);
                    ScatterGroundDetailAround(shadowTr, detailTr, mat, field, half, anchor, 0.35f, 3.8f, shrubs, grasses);

                    // Foreground plant accents: prickly pear, barrel cactus, or tumbleweed.
                    float accent = Random.value;
                    if (accent < 0.22f)
                    {
                        Vector3 pp = anchor + new Vector3(Random.Range(-2.2f, 2.2f), 0f, Random.Range(-2.2f, 2.2f));
                        if (field.IsClearOfRoad(pp, half + 3.6f) && HasSpace(placedBig, pp.x, pp.z, 0.8f))
                        {
                            pp.y = field.SampleVisualY(pp.x, pp.z);
                            float s = Random.Range(0.90f, 1.40f);
                            PlaceSceneryMesh("PricklyPear", shadowTr, SceneryMeshes.PricklyPear(Random.Range(0, 3)),
                                mat, pp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * s, castShadows: true);
                        }
                    }
                    else if (accent < 0.31f)
                    {
                        Vector3 bp = anchor + new Vector3(Random.Range(-2.2f, 2.2f), 0f, Random.Range(-2.2f, 2.2f));
                        if (field.IsClearOfRoad(bp, half + 3.9f) && HasSpace(placedBig, bp.x, bp.z, 0.9f))
                        {
                            bp.y = field.SampleVisualY(bp.x, bp.z);
                            float s = Random.Range(0.85f, 1.30f);
                            var barrel = PlaceSceneryMesh("Trunk", shadowTr, SceneryMeshes.BarrelCactus(Random.Range(0, 3)),
                                mat, bp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * s, true);
                            AddSimpleCapsuleCollider(barrel, new Vector3(0f, 0.45f, 0f), 0.45f, 0.92f);
                            placedBig.Add(new PlacedFootprint(bp.x, bp.z, 0.85f * s));
                        }
                    }
                    else if (accent < 0.40f)
                    {
                        Vector3 tp = anchor + new Vector3(Random.Range(-2.8f, 2.8f), 0f, Random.Range(-2.8f, 2.8f));
                        if (field.IsClearOfRoad(tp, half + 3.2f))
                        {
                            tp.y = field.SampleVisualY(tp.x, tp.z);
                            PlaceSceneryMesh("Tumbleweed", detailTr, SceneryMeshes.Tumbleweed(Random.Range(0, 3)),
                                mat, tp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                                Vector3.one * Random.Range(0.78f, 1.22f), castShadows: false);
                        }
                    }
                }
            }

            // ---- B. Small stone cairns (~16 per lap, 2-10 m outside walls) ----
            int cairnStep = Mathf.Max(14, n / 16);
            for (int i = 14; i < n; i += cairnStep)
            {
                float side = ((i / cairnStep) % 2 == 0) ? -1f : 1f;
                Vector3 p = centers[i] + rights[i] * (side * (half + Random.Range(4.2f, 10.5f)));
                if (!field.IsClearOfRoad(p, half + 3.8f) || !field.IsClearOfShortcut(p, 6f)) continue;
                if (!HasSpace(placedBig, p.x, p.z, 1.1f)) continue;

                p.y = field.SampleVisualY(p.x, p.z);
                float sc = Random.Range(0.90f, 1.35f);
                var cairnGo = PlaceSceneryMesh("ChocolateRock", shadowTr, SceneryMeshes.Cairn(Random.Range(0, 3)), mat,
                    p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * sc, castShadows: true);
                AddSimpleBoxCollider(cairnGo, new Vector3(0f, 0.50f, 0f), new Vector3(0.85f, 1.00f, 0.85f));
                placedBig.Add(new PlacedFootprint(p.x, p.z, 1.0f * sc));
                ScatterGroundDetailAround(shadowTr, detailTr, mat, field, half, p, 0.5f, 2.2f, 0, 2);
            }

            // ---- C. Old weathered cart wheels (~9 per lap, leaning casually near verge boulders/fences) ----
            int wheelStep = Mathf.Max(22, n / 9);
            for (int i = 15; i < n; i += wheelStep)
            {
                float side = ((i / wheelStep) % 2 == 0) ? 1f : -1f;
                Vector3 p = centers[i] + rights[i] * (side * (half + Random.Range(4.0f, 8.8f)));
                if (!field.IsClearOfRoad(p, half + 3.8f) || !field.IsClearOfShortcut(p, 6f)) continue;
                if (!HasSpace(placedBig, p.x, p.z, 1.2f)) continue;

                p.y = field.SampleVisualY(p.x, p.z);
                float yaw = Random.Range(0f, 360f);
                float lean = Random.Range(20f, 34f);
                Quaternion rot = Quaternion.Euler(lean, yaw, Random.Range(-6f, 6f));
                float sc = Random.Range(0.95f, 1.22f);

                var wheelGo = PlaceSceneryMesh("CartWheel", shadowTr, SceneryMeshes.CartWheel((i / wheelStep) % 2), mat,
                    p, rot, Vector3.one * sc, castShadows: true);
                AddSimpleBoxCollider(wheelGo, new Vector3(0f, 0.55f, 0f), new Vector3(1.15f, 1.15f, 0.35f));
                placedBig.Add(new PlacedFootprint(p.x, p.z, 1.1f * sc));

                // Tuck a small backing stone & grass behind the leaning wheel so it looks naturally propped.
                Vector3 back = p - (Quaternion.Euler(0f, yaw, 0f) * Vector3.forward) * 0.45f;
                if (field.IsClearOfRoad(back, half + 3.3f))
                {
                    back.y = field.SampleVisualY(back.x, back.z);
                    PlaceSceneryMesh("SmallRock", detailTr, SceneryMeshes.SmallRock(Random.Range(0, 4)), mat,
                        back, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                        new Vector3(0.55f, 0.45f, 0.55f), castShadows: false);
                }
                ScatterGroundDetailAround(shadowTr, detailTr, mat, field, half, p, 0.5f, 2.0f, 0, 2);
            }

            // ---- D. Wooden ranch sign posts (~11 per lap, 2-6 m outside walls angled toward racers) ----
            int signStep = Mathf.Max(20, n / 11);
            for (int i = 17; i < n; i += signStep)
            {
                float side = ((i / signStep) % 2 == 0) ? 1f : -1f;
                Vector3 p = centers[i] + rights[i] * (side * (half + Random.Range(3.9f, 7.2f)));
                if (!field.IsClearOfRoad(p, half + 3.6f) || !field.IsClearOfShortcut(p, 6f)) continue;
                if (!HasSpace(placedBig, p.x, p.z, 1.0f)) continue;

                p.y = field.SampleVisualY(p.x, p.z);
                Vector3 fwd = centers[(i + 1) % n] - centers[i];
                fwd.y = 0f;
                if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
                Quaternion rot = Quaternion.LookRotation(fwd.normalized, Vector3.up)
                               * Quaternion.Euler(0f, Random.Range(-35f, 35f), 0f);
                float sc = Random.Range(0.95f, 1.18f);

                var signGo = PlaceSceneryMesh("SignPost", shadowTr, SceneryMeshes.SignPost((i / signStep) % 2), mat,
                    p, rot, Vector3.one * sc, castShadows: true);
                AddSimpleBoxCollider(signGo, new Vector3(0f, 1.05f, 0f), new Vector3(0.32f, 2.10f, 0.32f));
                placedBig.Add(new PlacedFootprint(p.x, p.z, 0.9f * sc));
                ScatterGroundDetailAround(shadowTr, detailTr, mat, field, half, p, 0.3f, 1.8f, 0, 2);
            }
        }

        static void ScatterGroundDetailAround(Transform shadowTr, Transform detailTr, Material mat,
                                              TrackField field, float half, Vector3 center,
                                              float minR, float maxR, int shrubCount, int grassCount)
        {
            for (int s = 0; s < shrubCount; s++)
            {
                if (!LightWorldHelper.KeepClutterOnLight()) continue;
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float rad = Random.Range(minR, maxR);
                Vector3 p = center + new Vector3(Mathf.Cos(ang) * rad, 0f, Mathf.Sin(ang) * rad);
                if (!field.IsClearOfRoad(p, half + 3.1f) || !field.IsClearOfShortcut(p, 5f)) continue;
                p.y = field.SampleVisualY(p.x, p.z);
                float sc = Random.Range(0.78f, 1.38f);
                PlaceSceneryMesh("Shrub", shadowTr, SceneryMeshes.Shrub(Random.Range(0, 4)), mat,
                    p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                    new Vector3(sc, sc * Random.Range(0.82f, 1.15f), sc), castShadows: true);
            }

            for (int g = 0; g < grassCount; g++)
            {
                if (!LightWorldHelper.KeepClutterOnLight()) continue;
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float rad = Random.Range(minR * 0.5f, maxR * 1.1f);
                Vector3 p = center + new Vector3(Mathf.Cos(ang) * rad, 0f, Mathf.Sin(ang) * rad);
                if (!field.IsClearOfRoad(p, half + 2.9f) || !field.IsClearOfShortcut(p, 4.5f)) continue;
                p.y = field.SampleVisualY(p.x, p.z);
                float sc = Random.Range(0.88f, 1.55f);
                PlaceSceneryMesh("GrassTuft", detailTr, SceneryMeshes.GrassTuft(Random.Range(0, 3)), mat,
                    p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                    new Vector3(sc, sc * Random.Range(0.85f, 1.25f), sc), castShadows: false);
            }
        }

        // -----------------------------------------------------------------------------
        //  7. REAL-LOOK MESA LANDMARKS & DETAILS (active ONLY when BakeSurfaces is true;
        //     uses its own System.Random, zero colliders, strictly clear of the road)
        // -----------------------------------------------------------------------------

        static readonly Dictionary<string, Mesh> MesaRealMeshCache = new Dictionary<string, Mesh>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetMesaRealCache()
        {
            MesaRealMeshCache.Clear();
        }

        static Mesh GetMesaRealMesh(string key, System.Func<Mesh> builder)
        {
            string cacheKey = key + "|R";
            Mesh mesh;
            if (MesaRealMeshCache.TryGetValue(cacheKey, out mesh) && mesh != null)
                return mesh;
            mesh = builder();
            if (mesh != null)
            {
                mesh.name = "MesaReal_" + cacheKey;
                MesaRealMeshCache[cacheKey] = mesh;
            }
            return mesh;
        }

        static void SetMesaSurf(SceneryMeshBuilder b, int surface, float tint = 0.50f, bool turn = false, float shade = 0f)
        {
            b.Surface = surface;
            b.SurfaceTint = tint;
            b.SurfaceTurn = turn;
            b.SurfaceShade = shade;
        }

        static void ApplyRealLeafMaterials(Transform root, Material solidMat)
        {
            if (root == null) return;
            int count = root.childCount;
            for (int i = 0; i < count; i++)
            {
                Transform child = root.GetChild(i);
                var mf = child.GetComponent<MeshFilter>();
                if (mf == null || !RealMesh.HasLeaves(mf.sharedMesh)) continue;
                var mr = child.GetComponent<MeshRenderer>();
                if (mr != null) RealMesh.SetMaterials(mr, mf.sharedMesh, solidMat);
            }
        }

        static void PlaceMesaRealLandmarksAndDetails(Transform sceneryRoot, Transform shadowTr, Transform detailTr,
                                                     Material mat, TrackDefinition def, float half,
                                                     List<Vector3> centers, List<Vector3> rights,
                                                     TrackField field, List<PlacedFootprint> placedBig,
                                                     List<PlacedFootprint> cliffFeet, int seed)
        {
            var rng = new System.Random(seed);
            bool isBest = LookSettings.Current == LookTier.Best;
            int n = centers.Count;
            var localPlaced = new List<PlacedFootprint>(64);

            // 1. Tin Petrol Shack (Corrugated, RustMetal, old pumps — zero text!) along a prominent straight!
            Vector3 shackPos = Vector3.zero;
            bool placedShack = false;
            int[] shackWps = { 22 % n, 30 % n, 66 % n, 92 % n, 118 % n, (n * 42) / 100, (n * 74) / 100 };
            for (int k = 0; k < shackWps.Length && !placedShack; k++)
            {
                int wp = shackWps[k];
                for (int sIdx = 0; sIdx < 2 && !placedShack; sIdx++)
                {
                    int side = ((k + sIdx) & 1) == 0 ? 1 : -1;
                    for (float off = 11.5f; off <= 17.5f && !placedShack; off += 3.0f)
                    {
                        Vector3 cand = centers[wp] + rights[wp] * (side * (half + off));
                        if (!field.IsClearOfRoad(cand, half + 9.5f) || !field.IsClearOfShortcut(cand, 12.0f)) continue;
                        if (!HasSpace(placedBig, cand.x, cand.z, 7.0f)) continue;

                        cand.y = field.SampleVisualY(cand.x, cand.z) - 0.08f;
                        Vector3 toRoad = centers[wp] - cand;
                        toRoad.y = 0f;
                        Quaternion rot = toRoad.sqrMagnitude > 0.01f
                            ? Quaternion.LookRotation(toRoad.normalized, Vector3.up)
                            : Quaternion.identity;

                        PlaceSceneryMesh("MesaPetrolShack", shadowTr,
                            GetMesaRealMesh("MesaPetrolShack", BuildMesaPetrolShack), mat,
                            cand, rot, Vector3.one * 1.08f, castShadows: true);
                        localPlaced.Add(new PlacedFootprint(cand.x, cand.z, 7.5f));
                        shackPos = cand;
                        placedShack = true;
                    }
                }
            }

            // 2. Wooden Water Tower standing proudly near the petrol shack or on a visible desert rise!
            bool placedTower = false;
            if (placedShack)
            {
                for (int a = 0; a < 10 && !placedTower; a++)
                {
                    float ang = (a / 10f) * (Mathf.PI * 2f) + 0.5f;
                    Vector3 cand = shackPos + new Vector3(Mathf.Cos(ang) * 14.5f, 0f, Mathf.Sin(ang) * 14.5f);
                    if (!field.IsClearOfRoad(cand, half + 11.5f) || !field.IsClearOfShortcut(cand, 12.0f)) continue;
                    if (!HasSpace(placedBig, cand.x, cand.z, 5.2f) || !HasSpace(localPlaced, cand.x, cand.z, 9.5f)) continue;

                    cand.y = field.SampleVisualY(cand.x, cand.z) - 0.12f;
                    PlaceSceneryMesh("MesaWaterTower", shadowTr,
                        GetMesaRealMesh("MesaWaterTower", BuildMesaWaterTower), mat,
                        cand, Quaternion.Euler(0f, SceneryNoise.Range(rng, 0f, 360f), 0f),
                        Vector3.one * 1.12f, castShadows: true);
                    localPlaced.Add(new PlacedFootprint(cand.x, cand.z, 5.2f));
                    placedTower = true;
                }
            }
            if (!placedTower)
            {
                int[] towerWps = { 34 % n, 74 % n, 112 % n, (n * 55) / 100 };
                for (int k = 0; k < towerWps.Length && !placedTower; k++)
                {
                    int wp = towerWps[k];
                    int side = (k & 1) == 0 ? -1 : 1;
                    Vector3 cand = centers[wp] + rights[wp] * (side * (half + 18.0f));
                    if (!field.IsClearOfRoad(cand, half + 12.0f) || !field.IsClearOfShortcut(cand, 12.0f)) continue;
                    if (!HasSpace(placedBig, cand.x, cand.z, 5.2f) || !HasSpace(localPlaced, cand.x, cand.z, 6.0f)) continue;

                    cand.y = field.SampleVisualY(cand.x, cand.z) - 0.12f;
                    PlaceSceneryMesh("MesaWaterTower", shadowTr,
                        GetMesaRealMesh("MesaWaterTower", BuildMesaWaterTower), mat,
                        cand, Quaternion.Euler(0f, SceneryNoise.Range(rng, 0f, 360f), 0f),
                        Vector3.one * 1.12f, castShadows: true);
                    localPlaced.Add(new PlacedFootprint(cand.x, cand.z, 5.2f));
                    placedTower = true;
                }
            }

            // 3. Leaning wooden telegraph poles with crossarms, insulators & sagging wires along roadside!
            Mesh telegraphMesh = BuildMesaTelegraphLineMesh(centers, rights, field, half, placedBig, localPlaced, seed + 211);
            if (telegraphMesh != null)
            {
                PlaceSceneryMesh("MesaTelegraphLine", shadowTr, telegraphMesh, mat,
                    Vector3.zero, Quaternion.identity, Vector3.one, castShadows: true);
            }

            // 4. Fallen fractured RedRock blocks & Rubble talus aprons at cliff feet and Stone Arch legs!
            if (cliffFeet != null)
            {
                int rubblePerFoot = isBest ? 2 : 1;
                for (int f = 0; f < cliffFeet.Count; f++)
                {
                    Vector3 footC = new Vector3(cliffFeet[f].X, 0f, cliffFeet[f].Z);
                    float footR = cliffFeet[f].Radius;
                    for (int r = 0; r < rubblePerFoot; r++)
                    {
                        float ang = SceneryNoise.Range(rng, 0f, Mathf.PI * 2f);
                        float dist = SceneryNoise.Range(rng, footR * 0.25f, footR * 0.95f);
                        Vector3 rp = footC + new Vector3(Mathf.Cos(ang) * dist, 0f, Mathf.Sin(ang) * dist);
                        if (!field.IsClearOfRoad(rp, half + 4.4f) || !field.IsClearOfShortcut(rp, 5.5f)) continue;

                        rp.y = field.SampleVisualY(rp.x, rp.z) - 0.08f;
                        int rv = (f + r) % 3;
                        float sc = SceneryNoise.Range(rng, 0.92f, 1.38f);
                        PlaceSceneryMesh("MesaCliffRubble", detailTr,
                            GetMesaRealMesh("MesaCliffRubble_" + rv, () => BuildMesaCliffRubble(rv)), mat,
                            rp, Quaternion.Euler(0f, SceneryNoise.Range(rng, 0f, 360f), 0f),
                            new Vector3(sc, sc * SceneryNoise.Range(rng, 0.78f, 1.15f), sc), castShadows: false);
                    }
                }
            }

            // 5. Sun-bleached dead desert wood logs & split gnarled snags along the verge (no colliders).
            int woodTarget = isBest ? 12 : 6;
            int woodPlaced = 0;
            for (int k = 0; k < 24 && woodPlaced < woodTarget; k++)
            {
                int wp = ((k * n) / 24 + 8) % n;
                int side = (k & 1) == 0 ? -1 : 1;
                Vector3 wpPos = centers[wp] + rights[wp] * (side * (half + SceneryNoise.Range(rng, 4.4f, 13.5f)));
                if (!field.IsClearOfRoad(wpPos, half + 3.6f) || !field.IsClearOfShortcut(wpPos, 5.5f)) continue;
                if (!HasSpace(placedBig, wpPos.x, wpPos.z, 1.8f) || !HasSpace(localPlaced, wpPos.x, wpPos.z, 2.5f)) continue;

                wpPos.y = field.SampleVisualY(wpPos.x, wpPos.z) - 0.05f;
                int wv = woodPlaced % 3;
                PlaceSceneryMesh("MesaBleachedWood", detailTr,
                    GetMesaRealMesh("MesaBleachedWood_" + wv, () => BuildMesaBleachedWood(wv)), mat,
                    wpPos, Quaternion.Euler(0f, SceneryNoise.Range(rng, 0f, 360f), 0f),
                    Vector3.one * SceneryNoise.Range(rng, 0.88f, 1.26f), castShadows: false);
                localPlaced.Add(new PlacedFootprint(wpPos.x, wpPos.z, 1.8f));
                woodPlaced++;
            }
        }

        static void AddMesaCyl(SceneryMeshBuilder b, Vector3 botCenter, Vector3 topCenter,
                               float rBot, float rTop, int segs,
                               Color colBot, Color colTop, bool capTop, bool capBot,
                               bool smooth = true, float wobble = 0f, int seed = 0)
        {
            Vector3 axis = topCenter - botCenter;
            float len = axis.magnitude;
            if (len < 1e-6f || segs < 3) return;
            Vector3 up = axis / len;
            Vector3 refAxis = Mathf.Abs(up.y) < 0.92f ? Vector3.up : Vector3.forward;
            Vector3 right = Vector3.Cross(refAxis, up).normalized;
            Vector3 fwd = Vector3.Cross(right, up).normalized;

            var bot = new Vector3[segs];
            var top = new Vector3[segs];
            var dirs = new Vector3[segs];
            for (int j = 0; j < segs; j++)
            {
                float a = (j / (float)segs) * (Mathf.PI * 2f);
                Vector3 dir = right * Mathf.Cos(a) + fwd * Mathf.Sin(a);
                dirs[j] = dir;
                float wb0 = wobble > 0f ? (1f + (SceneryNoise.Hash(j, seed, 5) - 0.5f) * 2f * wobble) : 1f;
                float wb1 = wobble > 0f ? (1f + (SceneryNoise.Hash(j, seed, 17) - 0.5f) * 2f * wobble) : 1f;
                bot[j] = botCenter + dir * (rBot * wb0);
                top[j] = topCenter + dir * (rTop * wb1);
            }

            float circ = Mathf.PI * 2f * Mathf.Max(0.04f, 0.5f * (rBot + rTop));
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                float u0 = (j / (float)segs) * circ;
                float u1 = ((j + 1) / (float)segs) * circ;
                if (smooth)
                {
                    b.AddSmoothQuadWithUV(bot[j], top[j], top[jNext], bot[jNext],
                        dirs[j], dirs[j], dirs[jNext], dirs[jNext],
                        colBot, colTop, colTop, colBot,
                        new Vector2(u0, 0f), new Vector2(u0, len), new Vector2(u1, len), new Vector2(u1, 0f));
                }
                else
                {
                    b.AddQuadWithUV(bot[j], top[j], top[jNext], bot[jNext],
                        colBot, colTop, colTop, colBot,
                        new Vector2(u0, 0f), new Vector2(u0, len), new Vector2(u1, len), new Vector2(u1, 0f));
                }
            }
            if (capTop)
            {
                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    b.AddFlatTriangle(topCenter, top[jNext], top[j], colTop, colTop, colTop);
                }
            }
            if (capBot)
            {
                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    b.AddFlatTriangle(botCenter, bot[j], bot[jNext], colBot, colBot, colBot);
                }
            }
        }

        static Mesh BuildMesaPetrolShack()
        {
            // Dusty roadside corrugated tin petrol shack (Corrugated, RustMetal, Planks, StoneBlock, Leather)
            // with overhanging porch canopy, 2 vintage rusty pumps, rubber hoses, oil drums & spare tyre. ZERO text!
            var b = new SceneryMeshBuilder();
            Color slabMid   = new Color(0.58f, 0.53f, 0.45f);
            Color slabDark  = new Color(0.32f, 0.28f, 0.23f);
            Color tinMain   = new Color(0.54f, 0.57f, 0.52f); // weathered dusty galvanized/seafoam tin
            Color tinShd    = new Color(0.36f, 0.37f, 0.34f);
            Color rustMain  = new Color(0.49f, 0.27f, 0.17f);
            Color rustDark  = new Color(0.28f, 0.16f, 0.11f);
            Color pumpRed   = new Color(0.62f, 0.22f, 0.17f); // sun-faded dusty vintage pump red
            Color pumpCream = new Color(0.80f, 0.75f, 0.63f);
            Color woodDark  = new Color(0.27f, 0.20f, 0.14f);
            Color woodMid   = new Color(0.52f, 0.42f, 0.30f);
            Color rubberDk  = new Color(0.14f, 0.13f, 0.13f);
            Color recess    = new Color(0.09f, 0.08f, 0.07f);

            const float hw = 3.15f;
            const float hd = 2.15f;
            const float backH = 2.85f;
            const float frontH = 3.35f;
            const float canopyZ = 4.65f;

            // 1. Cracked stone/concrete foundation pad + raised pump island out front (+Z).
            SetMesaSurf(b, RealLook.StoneBlock, tint: 0.55f, turn: false, shade: 0.20f);
            GreenWorldMeshes.AddAxisBox(b, -hw - 0.45f, hw + 0.45f, -0.45f, 0.18f, -hd - 0.35f, canopyZ + 0.65f, slabDark, slabMid, slabMid);
            GreenWorldMeshes.AddAxisBox(b, -2.05f, 2.05f, 0.16f, 0.34f, hd + 1.45f, hd + 2.35f, slabDark, slabMid, Palette.Lighter(slabMid, 0.08f));

            // 2. Corrugated tin shack walls + rusty iron corner angle trims & bolt plates!
            SetMesaSurf(b, RealLook.Corrugated, tint: 0.44f, turn: false, shade: 0.12f);
            // Back (-Z), Front (+Z), Left (-X), Right (+X) sloped shed walls
            b.AddFlatQuad(new Vector3(-hw, 0.16f, -hd), new Vector3(-hw, backH, -hd), new Vector3(hw, backH, -hd), new Vector3(hw, 0.16f, -hd), tinShd, tinMain, tinMain, tinShd);
            b.AddFlatQuad(new Vector3(hw, 0.16f, hd), new Vector3(hw, frontH, hd), new Vector3(-hw, frontH, hd), new Vector3(-hw, 0.16f, hd), tinShd, tinMain, tinMain, tinShd);
            b.AddFlatQuad(new Vector3(hw, 0.16f, -hd), new Vector3(hw, backH, -hd), new Vector3(hw, frontH, hd), new Vector3(hw, 0.16f, hd), tinShd, tinMain, tinMain, tinShd);
            b.AddFlatQuad(new Vector3(-hw, 0.16f, hd), new Vector3(-hw, frontH, hd), new Vector3(-hw, backH, -hd), new Vector3(-hw, 0.16f, -hd), tinShd, tinMain, tinMain, tinShd);

            // Rusted iron corner angle trims & bolted bottom skirting strip
            SetMesaSurf(b, RealLook.RustMetal, tint: 0.62f, turn: false, shade: 0.22f);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    GreenWorldMeshes.AddAxisBox(b, sx * hw - 0.09f, sx * hw + 0.09f, 0.16f, sz > 0 ? frontH : backH,
                        sz * hd - 0.09f, sz * hd + 0.09f, rustDark, rustMain, rustMain);

            // 3. Framed wooden plank door with rusted iron strap hinges & framed shuttered window (ZERO text!).
            SetMesaSurf(b, RealLook.Planks, tint: 0.42f, turn: true, shade: 0.18f);
            GreenWorldMeshes.AddAxisBox(b, -1.65f, -0.55f, 0.18f, 2.22f, hd - 0.04f, hd + 0.12f, woodDark, woodMid, woodMid);
            SetMesaSurf(b, RealLook.RustMetal, tint: 0.60f, turn: false, shade: 0.22f);
            GreenWorldMeshes.AddAxisBox(b, -1.58f, -0.82f, 0.62f, 0.71f, hd + 0.11f, hd + 0.15f, rustDark, rustMain, rustMain);
            GreenWorldMeshes.AddAxisBox(b, -1.58f, -0.82f, 1.72f, 1.81f, hd + 0.11f, hd + 0.15f, rustDark, rustMain, rustMain);
            // Dusty shuttered service window
            SetMesaSurf(b, RealLook.Planks, tint: 0.40f, turn: false, shade: 0.16f);
            GreenWorldMeshes.AddAxisBox(b, 0.45f, 2.25f, 1.10f, 1.24f, hd - 0.02f, hd + 0.22f, woodDark, woodMid, woodMid);
            GreenWorldMeshes.AddAxisBox(b, 0.45f, 2.25f, 2.18f, 2.30f, hd - 0.02f, hd + 0.16f, woodDark, woodMid, woodMid);
            SetMesaSurf(b, 0, 0f, false, 0.60f);
            b.AddFlatQuad(new Vector3(2.14f, 1.24f, hd + 0.04f), new Vector3(2.14f, 2.18f, hd + 0.04f),
                new Vector3(0.56f, 2.18f, hd + 0.04f), new Vector3(0.56f, 1.24f, hd + 0.04f), recess, recess, recess, recess);

            // 4. Overhanging corrugated tin roof + front forecourt canopy on twin rusted steel pipe posts!
            Vector3 rB0 = new Vector3(-hw - 0.55f, backH - 0.10f, -hd - 0.45f);
            Vector3 rB1 = new Vector3( hw + 0.55f, backH - 0.10f, -hd - 0.45f);
            Vector3 rF0 = new Vector3(-hw - 0.55f, frontH + 0.36f, canopyZ + 0.45f);
            Vector3 rF1 = new Vector3( hw + 0.55f, frontH + 0.36f, canopyZ + 0.45f);
            SetMesaSurf(b, RealLook.Corrugated, tint: 0.46f, turn: false, shade: 0.08f);
            b.AddFlatQuad(rB0, rF0, rF1, rB1, rustMain, tinMain, rustMain, tinMain);
            // Shadowed roof soffit underside + rusty fascia edge trim
            SetMesaSurf(b, RealLook.RustMetal, tint: 0.55f, turn: false, shade: 0.44f);
            b.AddFlatQuad(rB1 - Vector3.up * 0.14f, rF1 - Vector3.up * 0.14f, rF0 - Vector3.up * 0.14f, rB0 - Vector3.up * 0.14f, rustDark, rustDark, rustDark, rustDark);
            GreenWorldMeshes.AddOrientedBeam(b, rF0 - Vector3.up * 0.07f, rF1 - Vector3.up * 0.07f, 0.06f, 0.11f, rustDark, rustMain, Vector3.up);
            GreenWorldMeshes.AddOrientedBeam(b, rB0 - Vector3.up * 0.07f, rF0 - Vector3.up * 0.07f, 0.06f, 0.10f, rustDark, rustMain, Vector3.up);
            GreenWorldMeshes.AddOrientedBeam(b, rB1 - Vector3.up * 0.07f, rF1 - Vector3.up * 0.07f, 0.06f, 0.10f, rustDark, rustMain, Vector3.up);

            // Twin rusted iron canopy posts + diagonal knee braces + bumper bollards!
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float px = sx * (hw - 0.25f);
                float pz = canopyZ - 0.15f;
                SetMesaSurf(b, RealLook.RustMetal, tint: 0.62f, turn: false, shade: 0.20f);
                AddMesaCyl(b, new Vector3(px, 0.16f, pz), new Vector3(px, frontH + 0.24f, pz), 0.11f, 0.095f, 6, rustDark, rustMain, false, false, true);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(px, frontH - 0.55f, pz), new Vector3(px, frontH + 0.18f, pz - 0.85f), 0.045f, 0.05f, rustDark, rustMain, Vector3.right);
                SetMesaSurf(b, RealLook.StoneBlock, tint: 0.52f, turn: false, shade: 0.24f);
                AddMesaCyl(b, new Vector3(px, 0.14f, pz), new Vector3(px, 0.68f, pz), 0.20f, 0.18f, 6, slabDark, slabMid, true, false, false);
            }

            // 5. Two vintage rusty petrol pumps on the raised forecourt island (ZERO text/numbers!).
            for (int pIdx = 0; pIdx < 2; pIdx++)
            {
                float px = pIdx == 0 ? -1.05f : 1.05f;
                float pz = hd + 1.90f;
                Color bodyC = pIdx == 0 ? pumpRed : pumpCream;
                Color bodyDk = Palette.Darker(bodyC, 0.34f);

                // Lower rusty sheet-metal pedestal & upper body
                SetMesaSurf(b, RealLook.RustMetal, tint: 0.42f, turn: false, shade: 0.18f);
                GreenWorldMeshes.AddAxisBox(b, px - 0.36f, px + 0.36f, 0.34f, 0.52f, pz - 0.28f, pz + 0.28f, rustDark, rustMain, rustMain);
                GreenWorldMeshes.AddAxisBox(b, px - 0.31f, px + 0.31f, 0.50f, 1.88f, pz - 0.23f, pz + 0.23f, bodyDk, bodyC, bodyC);
                // Rounded vintage glass globe/cap on top of the pump (blank faded cream — no logo!)
                SetMesaSurf(b, RealLook.WornPlaster, tint: 0.24f, turn: false, shade: 0.10f);
                AddMesaCyl(b, new Vector3(px, 1.88f, pz), new Vector3(px, 2.24f, pz), 0.24f, 0.18f, 8, rustMain, pumpCream, true, false, true);
                // Blank dark meter bezel window on front (+Z) & back (-Z)
                SetMesaSurf(b, 0, 0f, false, 0.58f);
                b.AddFlatQuad(new Vector3(px + 0.21f, 1.32f, pz + 0.245f), new Vector3(px + 0.21f, 1.72f, pz + 0.245f),
                    new Vector3(px - 0.21f, 1.72f, pz + 0.245f), new Vector3(px - 0.21f, 1.32f, pz + 0.245f), recess, recess, recess, recess);
                // Sagging black rubber fuel hose hanging down the side of each pump!
                SetMesaSurf(b, RealLook.Leather, tint: 0.22f, turn: false, shade: 0.34f);
                Vector3 hTop = new Vector3(px + 0.32f, 1.48f, pz + 0.04f);
                Vector3 hLow = new Vector3(px + 0.48f, 0.64f, pz + 0.10f);
                Vector3 hNoz = new Vector3(px + 0.32f, 1.24f, pz - 0.06f);
                GreenWorldMeshes.AddOrientedBeam(b, hTop, hLow, 0.028f, 0.028f, rubberDk, rubberDk, Vector3.forward);
                GreenWorldMeshes.AddOrientedBeam(b, hLow, hNoz, 0.028f, 0.028f, rubberDk, rubberDk, Vector3.forward);
            }

            // 6. Rusted 55-gallon oil drums, wooden crate & leaning rubber spare tyre beside the shack!
            SetMesaSurf(b, RealLook.RustMetal, tint: 0.58f, turn: false, shade: 0.22f);
            AddMesaCyl(b, new Vector3(hw + 0.58f, 0.14f, -0.55f), new Vector3(hw + 0.58f, 1.12f, -0.55f), 0.34f, 0.34f, 8, rustDark, rustMain, true, false, true);
            AddMesaCyl(b, new Vector3(hw + 0.68f, 0.14f,  0.22f), new Vector3(hw + 0.68f, 1.12f,  0.22f), 0.34f, 0.34f, 8, rustDark, pumpRed, true, false, true);
            SetMesaSurf(b, RealLook.Planks, tint: 0.42f, turn: false, shade: 0.18f);
            GreenWorldMeshes.AddAxisBox(b, -hw - 0.92f, -hw - 0.12f, 0.14f, 0.78f, 0.35f, 1.15f, woodDark, woodMid, woodMid);
            // Leaning rubber tyre against left shack wall
            SetMesaSurf(b, RealLook.Leather, tint: 0.20f, turn: false, shade: 0.36f);
            AddMesaCyl(b, new Vector3(-hw - 0.28f, 0.52f, -0.82f), new Vector3(-hw - 0.04f, 0.58f, -0.82f), 0.42f, 0.42f, 8, rubberDk, rubberDk, true, true, true);

            SetMesaSurf(b, 0);
            return b.ToMesh("MesaPetrolShack|R");
        }

        static Mesh BuildMesaWaterTower()
        {
            // Authentic Western wooden desert water tower (Bark/Planks trestle, StoneBlock pier footings,
            // stave-built Planks tank with 5 bolted RustMetal tension hoops, Corrugated cap roof, spout & ladder).
            var b = new SceneryMeshBuilder();
            Color stoneDk  = new Color(0.36f, 0.24f, 0.17f);
            Color stoneMid = new Color(0.62f, 0.44f, 0.30f);
            Color woodDark = new Color(0.26f, 0.19f, 0.13f);
            Color woodMid  = new Color(0.50f, 0.39f, 0.27f);
            Color woodSun  = new Color(0.64f, 0.53f, 0.38f);
            Color staveWet = new Color(0.32f, 0.24f, 0.17f);
            Color ironDark = new Color(0.20f, 0.14f, 0.11f);
            Color ironRust = new Color(0.44f, 0.25f, 0.16f);
            Color roofTin  = new Color(0.48f, 0.45f, 0.40f);

            const float deckY = 5.45f;
            const float tankH = 4.15f;
            const float tankR = 2.15f;

            // 1. Stone pier footings + 4 splayed heavy timber trestle legs + 2 tiers of girts & X-bracing!
            Vector2[] botPts = { new Vector2(-2.25f, -2.25f), new Vector2(2.25f, -2.25f), new Vector2(2.25f, 2.25f), new Vector2(-2.25f, 2.25f) };
            Vector2[] topPts = { new Vector2(-1.55f, -1.55f), new Vector2(1.55f, -1.55f), new Vector2(1.55f, 1.55f), new Vector2(-1.55f, 1.55f) };

            for (int c = 0; c < 4; c++)
            {
                SetMesaSurf(b, RealLook.StoneBlock, tint: 0.52f, turn: false, shade: 0.22f);
                GreenWorldMeshes.AddAxisBox(b, botPts[c].x - 0.38f, botPts[c].x + 0.38f, -0.45f, 0.46f,
                    botPts[c].y - 0.38f, botPts[c].y + 0.38f, stoneDk, stoneMid, stoneMid);

                SetMesaSurf(b, RealLook.Bark, tint: 0.46f, turn: false, shade: 0.16f);
                GreenWorldMeshes.AddOrientedBeam(b,
                    new Vector3(botPts[c].x, 0.38f, botPts[c].y),
                    new Vector3(topPts[c].x, deckY, topPts[c].y),
                    0.16f, 0.16f, woodDark, woodMid, Vector3.right);
            }

            // Horizontal trestle girts & X-bracing on all 4 sides (2 tiers) + rusted iron bolt gussets!
            float[] tierU = { 0.38f, 0.74f };
            for (int t = 0; t < tierU.Length; t++)
            {
                float u = tierU[t];
                float ty = Mathf.Lerp(0.40f, deckY, u);
                for (int c = 0; c < 4; c++)
                {
                    int cNext = (c + 1) % 4;
                    Vector3 pA = Vector3.Lerp(new Vector3(botPts[c].x, 0.40f, botPts[c].y), new Vector3(topPts[c].x, deckY, topPts[c].y), u);
                    Vector3 pB = Vector3.Lerp(new Vector3(botPts[cNext].x, 0.40f, botPts[cNext].y), new Vector3(topPts[cNext].x, deckY, topPts[cNext].y), u);
                    SetMesaSurf(b, RealLook.Planks, tint: 0.42f, turn: false, shade: 0.18f);
                    GreenWorldMeshes.AddOrientedBeam(b, pA, pB, 0.085f, 0.11f, woodDark, woodMid, Vector3.up);

                    // Diagonal X-brace below each girt
                    float uPrev = t == 0 ? 0.04f : tierU[t - 1];
                    Vector3 loA = Vector3.Lerp(new Vector3(botPts[c].x, 0.40f, botPts[c].y), new Vector3(topPts[c].x, deckY, topPts[c].y), uPrev);
                    Vector3 loB = Vector3.Lerp(new Vector3(botPts[cNext].x, 0.40f, botPts[cNext].y), new Vector3(topPts[cNext].x, deckY, topPts[cNext].y), uPrev);
                    GreenWorldMeshes.AddOrientedBeam(b, loA, pB, 0.06f, 0.07f, woodDark, woodMid, Vector3.up);
                    GreenWorldMeshes.AddOrientedBeam(b, loB, pA, 0.06f, 0.07f, woodDark, woodMid, Vector3.up);

                    // Iron bolt gusset plate at leg joint
                    SetMesaSurf(b, RealLook.RustMetal, tint: 0.62f, turn: false, shade: 0.22f);
                    GreenWorldMeshes.AddAxisBox(b, pA.x - 0.19f, pA.x + 0.19f, ty - 0.14f, ty + 0.14f, pA.z - 0.19f, pA.z + 0.19f, ironDark, ironRust, ironRust);
                }
            }

            // 2. Heavy cantilevered support joists & octagonal plank platform deck!
            SetMesaSurf(b, RealLook.Planks, tint: 0.44f, turn: false, shade: 0.24f);
            for (int j = -2; j <= 2; j++)
            {
                float jx = j * 0.92f;
                GreenWorldMeshes.AddAxisBox(b, jx - 0.10f, jx + 0.10f, deckY - 0.26f, deckY, -2.55f, 2.55f, woodDark, woodMid, woodSun, true);
            }
            AddMesaCyl(b, new Vector3(0f, deckY - 0.02f, 0f), new Vector3(0f, deckY + 0.18f, 0f),
                tankR + 0.52f, tankR + 0.52f, 10, woodDark, woodSun, true, true, false);

            // 3. Stave-built cylindrical wooden water tank (14 individual vertical Planks staves + damp lower stain!).
            const int staves = 14;
            float tankBot = deckY + 0.16f;
            float tankTop = tankBot + tankH;
            for (int s = 0; s < staves; s++)
            {
                float a0 = (s / (float)staves) * (Mathf.PI * 2f);
                float a1 = ((s + 1) / (float)staves) * (Mathf.PI * 2f);
                Vector3 p00 = new Vector3(Mathf.Cos(a0) * tankR, tankBot, Mathf.Sin(a0) * tankR);
                Vector3 p01 = new Vector3(Mathf.Cos(a0) * tankR, tankTop, Mathf.Sin(a0) * tankR);
                Vector3 p11 = new Vector3(Mathf.Cos(a1) * tankR, tankTop, Mathf.Sin(a1) * tankR);
                Vector3 p10 = new Vector3(Mathf.Cos(a1) * tankR, tankBot, Mathf.Sin(a1) * tankR);

                Color topC = (s % 3 == 0) ? woodSun : woodMid;
                Color botC = (s % 4 == 0) ? staveWet : Color.Lerp(staveWet, woodMid, 0.45f);
                SetMesaSurf(b, RealLook.Planks, tint: 0.44f, turn: true, shade: (s % 4 == 0) ? 0.28f : 0.12f);
                // Outward winding around +Y: Cross(p01-p00, p11-p00) points radially outward when a increases CCW?
                // Check at a0=0 (+X), a1=+da (+X,+Z): p01-p00 = +Y, p11-p00 = +Y+Z -> Cross(+Y, +Y+Z) = +X = OUTWARD!
                b.AddFlatQuad(p00, p01, p11, p10, botC, topC, topC, botC);
            }

            // 5 heavy rusty iron tension hoops (tighter spacing near high-pressure bottom!) + bolted lugs!
            float[] hoopFracs = { 0.08f, 0.22f, 0.40f, 0.64f, 0.88f };
            SetMesaSurf(b, RealLook.RustMetal, tint: 0.64f, turn: false, shade: 0.18f);
            for (int hIdx = 0; hIdx < hoopFracs.Length; hIdx++)
            {
                float hy = Mathf.Lerp(tankBot, tankTop, hoopFracs[hIdx]);
                AddMesaCyl(b, new Vector3(0f, hy - 0.045f, 0f), new Vector3(0f, hy + 0.045f, 0f),
                    tankR + 0.055f, tankR + 0.055f, 14, ironDark, ironRust, false, false, false);
                // Tension bolt lug on +X face
                GreenWorldMeshes.AddAxisBox(b, tankR - 0.02f, tankR + 0.20f, hy - 0.07f, hy + 0.07f, -0.10f, 0.10f, ironDark, ironRust, ironRust);
            }

            // 4. Overhanging conical weathered corrugated roof + dark underside soffit + iron finial!
            SetMesaSurf(b, RealLook.Corrugated, tint: 0.45f, turn: false, shade: 0.10f);
            AddMesaCyl(b, new Vector3(0f, tankTop - 0.12f, 0f), new Vector3(0f, tankTop + 1.85f, 0f),
                tankR + 0.62f, 0.14f, 12, ironRust, roofTin, true, true, false);
            SetMesaSurf(b, RealLook.RustMetal, tint: 0.62f, turn: false, shade: 0.12f);
            AddMesaCyl(b, new Vector3(0f, tankTop + 1.80f, 0f), new Vector3(0f, tankTop + 2.48f, 0f),
                0.08f, 0.025f, 6, ironDark, ironRust, true, false, false);

            // 5. Wooden access ladder climbing up front-left leg & hinged rusted iron water drop-spout!
            SetMesaSurf(b, RealLook.Planks, tint: 0.42f, turn: false, shade: 0.16f);
            Vector3 ladBot = new Vector3(-0.32f, 0.0f, 2.28f);
            Vector3 ladTop = new Vector3(-0.32f, tankTop - 0.2f, 1.82f);
            GreenWorldMeshes.AddOrientedBeam(b, ladBot, ladTop, 0.045f, 0.045f, woodDark, woodSun, Vector3.right);
            GreenWorldMeshes.AddOrientedBeam(b, ladBot + Vector3.right * 0.64f, ladTop + Vector3.right * 0.64f, 0.045f, 0.045f, woodDark, woodSun, Vector3.right);
            for (int r = 0; r < 14; r++)
            {
                float u = (r + 0.5f) / 14f;
                Vector3 rungL = Vector3.Lerp(ladBot, ladTop, u);
                GreenWorldMeshes.AddOrientedBeam(b, rungL, rungL + Vector3.right * 0.64f, 0.028f, 0.028f, woodDark, woodMid, Vector3.up);
            }
            // Central vertical supply riser pipe + angled rusted iron drop-spout (+Z)
            SetMesaSurf(b, RealLook.RustMetal, tint: 0.62f, turn: false, shade: 0.26f);
            AddMesaCyl(b, new Vector3(0f, -0.30f, 0f), new Vector3(0f, deckY + 0.25f, 0f), 0.26f, 0.24f, 6, ironDark, ironRust, false, false, true);
            GreenWorldMeshes.AddOrientedBeam(b, new Vector3(0f, tankBot + 0.55f, tankR - 0.1f),
                new Vector3(0f, tankBot + 1.85f, tankR + 1.85f), 0.14f, 0.14f, ironDark, ironRust, Vector3.up);

            SetMesaSurf(b, 0);
            return b.ToMesh("MesaWaterTower|R");
        }

        static Mesh BuildMesaTelegraphLineMesh(List<Vector3> centers, List<Vector3> rights, TrackField field,
                                               float half, List<PlacedFootprint> placedBig,
                                               List<PlacedFootprint> localPlaced, int seed)
        {
            // Leaning desert wooden telegraph poles (Bark + Planks crossarm + RustMetal braces + WornPlaster insulators)
            // connected by two 5-segment sagging catenary RustMetal wires running outside the track wall!
            var b = new SceneryMeshBuilder();
            var rng = new System.Random(seed);
            int n = centers.Count;
            int stepWp = Mathf.Max(9, n / 24);

            Color poleDark = new Color(0.28f, 0.22f, 0.16f);
            Color poleSun  = new Color(0.56f, 0.48f, 0.37f);
            Color armSun   = new Color(0.62f, 0.53f, 0.40f);
            Color ironDark = new Color(0.16f, 0.14f, 0.13f);
            Color ironRust = new Color(0.36f, 0.22f, 0.15f);
            Color insulCol = new Color(0.76f, 0.80f, 0.78f);

            bool hasPrev = false;
            Vector3 prevWireL = Vector3.zero;
            Vector3 prevWireR = Vector3.zero;
            Vector3 prevBase = Vector3.zero;

            for (int i = 6; i < n - 6; i += stepWp)
            {
                Vector3 fwd = centers[(i + 1) % n] - centers[i];
                fwd.y = 0f;
                if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
                else fwd.Normalize();

                Vector3 pos = centers[i] + rights[i] * (half + 6.9f + SceneryNoise.Range(rng, -0.45f, 0.85f));
                if (!field.IsClearOfRoad(pos, half + 5.6f) || !field.IsClearOfShortcut(pos, 7.5f))
                {
                    hasPrev = false;
                    continue;
                }
                if (!HasSpace(placedBig, pos.x, pos.z, 2.0f) || !HasSpace(localPlaced, pos.x, pos.z, 2.5f))
                {
                    hasPrev = false;
                    continue;
                }

                float gy = field.SampleVisualY(pos.x, pos.z);
                float poleH = SceneryNoise.Range(rng, 7.4f, 8.6f);
                // Authentic crooked desert wind-lean!
                Vector3 lean = new Vector3(SceneryNoise.Range(rng, -0.58f, 0.58f), 0f, SceneryNoise.Range(rng, -0.58f, 0.58f));
                Vector3 bot = new Vector3(pos.x, gy - 0.55f, pos.z);
                Vector3 top = new Vector3(pos.x + lean.x, gy + poleH, pos.z + lean.z);

                SetMesaSurf(b, RealLook.Bark, tint: 0.46f, turn: false, shade: 0.16f);
                AddMesaCyl(b, bot, top, 0.16f, 0.105f, 6, poleDark, poleSun, true, false, true, 0.08f, seed + i * 17);

                // Crossarm aligned roughly perpendicular to road direction + iron braces + ceramic insulators
                Vector3 armDir = rights[i];
                armDir.y = 0f;
                if (armDir.sqrMagnitude < 1e-4f) armDir = Vector3.right;
                else armDir.Normalize();
                // Arms sit at the very top, two of them: one arm below the tip would look like a cross.
                Vector3 armCenter = Vector3.Lerp(bot, top, 0.992f);
                Vector3 armL = armCenter - armDir * 1.05f;
                Vector3 armR = armCenter + armDir * 1.05f;

                SetMesaSurf(b, RealLook.Planks, tint: 0.42f, turn: false, shade: 0.12f);
                GreenWorldMeshes.AddOrientedBeam(b, armL, armR, 0.06f, 0.075f, poleDark, armSun, Vector3.up);
                Vector3 lowArm = Vector3.Lerp(bot, top, 0.900f);
                GreenWorldMeshes.AddOrientedBeam(b, lowArm - armDir * 1.05f, lowArm + armDir * 1.05f, 0.06f, 0.075f, poleDark, armSun, Vector3.up);

                // Twin diagonal rusted iron V-braces under crossarm
                SetMesaSurf(b, RealLook.RustMetal, tint: 0.58f, turn: false, shade: 0.20f);
                Vector3 braceBase = armCenter - Vector3.up * 0.58f;
                GreenWorldMeshes.AddOrientedBeam(b, braceBase, armCenter - armDir * 0.55f, 0.024f, 0.024f, ironDark, ironRust, Vector3.up);
                GreenWorldMeshes.AddOrientedBeam(b, braceBase, armCenter + armDir * 0.55f, 0.024f, 0.024f, ironDark, ironRust, Vector3.up);

                // Ceramic insulator pins at both crossarm tips
                Vector3 pinL = armCenter - armDir * 0.84f + Vector3.up * 0.14f;
                Vector3 pinR = armCenter + armDir * 0.84f + Vector3.up * 0.14f;
                SetMesaSurf(b, RealLook.WornPlaster, tint: 0.20f, turn: false, shade: 0.08f);
                AddMesaCyl(b, pinL - Vector3.up * 0.08f, pinL + Vector3.up * 0.09f, 0.048f, 0.036f, 5, poleDark, insulCol, true, false, false);
                AddMesaCyl(b, pinR - Vector3.up * 0.08f, pinR + Vector3.up * 0.09f, 0.048f, 0.036f, 5, poleDark, insulCol, true, false, false);

                // Two 5-segment sagging catenary telegraph wires linking consecutive poles!
                if (hasPrev)
                {
                    float span = Vector3.Distance(prevBase, pos);
                    Vector3 midPt = (prevBase + pos) * 0.5f;
                    if (span >= 12f && span <= 48f && field.IsClearOfRoad(midPt, half + 2.5f))
                    {
                        float sag = Mathf.Clamp(span * 0.038f, 0.55f, 1.55f);
                        SetMesaSurf(b, RealLook.RustMetal, tint: 0.35f, turn: false, shade: 0.30f);
                        AddMesaWireSpan(b, prevWireL, pinL + Vector3.up * 0.04f, sag, ironDark, ironRust);
                        AddMesaWireSpan(b, prevWireR, pinR + Vector3.up * 0.04f, sag * 1.06f, ironDark, ironRust);
                    }
                }

                prevWireL = pinL + Vector3.up * 0.04f;
                prevWireR = pinR + Vector3.up * 0.04f;
                prevBase = pos;
                hasPrev = true;
            }

            SetMesaSurf(b, 0);
            return b.TriangleCount > 0 ? b.ToMesh("MesaTelegraphLine|R") : null;
        }

        static void AddMesaWireSpan(SceneryMeshBuilder b, Vector3 a, Vector3 end, float sag, Color darkCol, Color midCol)
        {
            const int segs = 5;
            Vector3 prev = a;
            for (int k = 1; k <= segs; k++)
            {
                float u = k / (float)segs;
                Vector3 cur = Vector3.Lerp(a, end, u);
                cur.y -= Mathf.Sin(u * Mathf.PI) * sag;
                GreenWorldMeshes.AddOrientedBeam(b, prev, cur, 0.022f, 0.022f, darkCol, midCol, Vector3.up);
                prev = cur;
            }
        }

        static Mesh BuildMesaCliffRubble(int variant)
        {
            // Fallen fractured RedRock slabs + Rubble talus mound for cliff & Stone Arch feet (NO smooth blobs!).
            var b = new SceneryMeshBuilder();
            int seed = 15200 + variant * 233;
            var rng = new System.Random(seed);

            Color rubbleDark = new Color(0.44f, 0.23f, 0.15f);
            Color rubbleMid  = new Color(0.66f, 0.38f, 0.24f);
            Color rubbleSun  = new Color(0.76f, 0.54f, 0.36f);
            Color redShd     = new Color(0.38f, 0.16f, 0.11f);
            Color redMid     = new Color(0.62f, 0.27f, 0.17f);
            Color redTop     = new Color(0.78f, 0.45f, 0.27f);

            // Low irregular Rubble scree bed grounding the fallen blocks
            SetMesaSurf(b, RealLook.Rubble, tint: 0.58f, turn: false, shade: 0.18f);
            b.AddEdgingStone(new Vector3(0f, -0.14f, 0f), Vector3.forward, 2.65f, 0.52f, 2.35f, rubbleMid, rubbleSun, rubbleDark, seed + 1);

            // 4 angular fallen fractured sandstone blocks wedged into the rubble scree
            int blocks = 4;
            for (int k = 0; k < blocks; k++)
            {
                float a = (k / (float)blocks) * (Mathf.PI * 2f) + SceneryNoise.Range(rng, -0.35f, 0.35f);
                float dist = k == 0 ? 0.25f : SceneryNoise.Range(rng, 0.85f, 1.85f);
                float bw = k == 0 ? SceneryNoise.Range(rng, 0.82f, 1.18f) : SceneryNoise.Range(rng, 0.42f, 0.76f);
                float bh = k == 0 ? SceneryNoise.Range(rng, 0.64f, 0.98f) : SceneryNoise.Range(rng, 0.34f, 0.62f);
                float bl = k == 0 ? SceneryNoise.Range(rng, 0.78f, 1.15f) : SceneryNoise.Range(rng, 0.45f, 0.82f);

                Vector3 bp = new Vector3(Mathf.Cos(a) * dist, 0.05f, Mathf.Sin(a) * dist);
                Vector3 fwd = new Vector3(Mathf.Cos(a + 0.7f), 0f, Mathf.Sin(a + 0.7f));
                SetMesaSurf(b, (k & 1) == 0 ? RealLook.RedRock : RealLook.Cliff, tint: 0.52f, turn: false, shade: 0.22f);
                b.AddStoneBlock(bp, fwd, bw * 0.5f, bh, bl * 0.5f, 0.84f, redMid, redTop, redShd);
            }

            SetMesaSurf(b, 0);
            return b.ToMesh("MesaCliffRubble_" + variant + "|R");
        }

        static Mesh BuildMesaBleachedWood(int variant)
        {
            // Sun-bleached split bone-grey desert deadwood log & broken branch snags (Bark + Planks).
            var b = new SceneryMeshBuilder();
            int seed = 15800 + variant * 191;
            var rng = new System.Random(seed);

            Color woodDark = new Color(0.32f, 0.27f, 0.22f);
            Color woodMid  = new Color(0.62f, 0.57f, 0.49f);
            Color woodSun  = new Color(0.75f, 0.71f, 0.63f);

            float len = SceneryNoise.Range(rng, 2.2f, 3.6f);
            float rad = SceneryNoise.Range(rng, 0.14f, 0.22f);
            Vector3 p0 = new Vector3(-len * 0.5f, 0.08f, 0.06f);
            Vector3 p1 = new Vector3(-len * 0.08f, 0.20f, -0.14f);
            Vector3 p2 = new Vector3( len * 0.32f, 0.15f,  0.10f);
            Vector3 p3 = new Vector3( len * 0.54f, 0.28f, -0.04f);

            SetMesaSurf(b, RealLook.Bark, tint: 0.36f, turn: false, shade: 0.16f);
            AddMesaCyl(b, p0, p1, rad * 1.18f, rad, 6, woodDark, woodMid, false, true, true, 0.15f, seed + 1);
            AddMesaCyl(b, p1, p2, rad, rad * 0.82f, 6, woodMid, woodSun, false, false, true, 0.15f, seed + 11);
            AddMesaCyl(b, p2, p3, rad * 0.82f, rad * 0.42f, 5, woodMid, woodSun, true, false, true, 0.18f, seed + 23);

            // Split sun-bleached prong branching upward from the fallen trunk
            SetMesaSurf(b, RealLook.Planks, tint: 0.32f, turn: false, shade: 0.12f);
            AddMesaCyl(b, p1, p1 + new Vector3(0.45f, 0.52f, -0.78f), rad * 0.58f, rad * 0.18f, 5, woodDark, woodSun, true, false, true, 0.14f, seed + 37);
            if (variant != 1)
                AddMesaCyl(b, p2, p2 + new Vector3(0.55f, 0.34f, 0.62f), rad * 0.48f, rad * 0.16f, 5, woodDark, woodSun, true, false, true, 0.14f, seed + 53);

            SetMesaSurf(b, 0);
            return b.ToMesh("MesaBleachedWood_" + variant + "|R");
        }

        // =============================================================================
        //  TIGRIS RIVERSIDE — old Baghdad riverbank, yellow-brick houses, shanasheel,
        //  6-arch bridge, date palms, gufa & balam boats, bustling old-town markets
        // =============================================================================

        struct OpenSquareSpot
        {
            public Vector3 Center;
            public Vector3 FaceRoad;
            public Vector3 Along;
        }

        struct RealHouseAnchor
        {
            public Vector3 Pos;
            public Vector3 Fwd;
            public Vector3 Right;
            public float Width;
            public float Depth;
            public float FrontH;
            public float ParapetH;
            public int ParapetStyle;
            public int Storeys;
            public int Variant;
            public int Waypoint;
        }

        static readonly List<RealHouseAnchor> _realHouseAnchors = new List<RealHouseAnchor>(128);
        static TrackDefinition _activeRiversideDef;

        static float ScreenHeightForDistance(float worldSize, float targetDistMetres)
        {
            Camera cam = Camera.main;
            float fovDeg = (cam != null && cam.fieldOfView > 10f && cam.fieldOfView < 140f) ? cam.fieldOfView : 62f;
            float lodBias = Mathf.Max(0.25f, QualitySettings.lodBias);
            float denom = 2f * Mathf.Max(1f, targetDistMetres) * Mathf.Tan(fovDeg * 0.5f * Mathf.Deg2Rad);
            return Mathf.Clamp((Mathf.Max(0.5f, worldSize) * lodBias) / denom, 0.01f, 0.96f);
        }

        /// <summary>
        /// Splits real-look non-shadow details (RealTownExtraLife, stall goods, house details) into ~40 m
        /// road chunks, each with a single-level LODGroup that culls beyond ~110 m (Best) or ~70 m (Balanced).
        /// Kept outside detailRoot so StaticBatchingUtility never collapses chunks together.
        /// </summary>
        sealed class RealDetailChunks
        {
            readonly Transform _root;
            readonly int _chunkCount;
            readonly int _wpCount;
            readonly List<Vector3> _centers;
            readonly GameObject[] _chunkGos;
            readonly SceneryMeshBuilder[] _builders;
            readonly List<Renderer>[] _renderers;
            readonly float _cullDist;

            public RealDetailChunks(Transform sceneryRoot, List<Vector3> centers)
            {
                _root = Build.Empty("RealDetailChunks", sceneryRoot).transform;
                _centers = centers;
                _wpCount = centers.Count;

                float totalLen = 0f;
                for (int i = 0; i < _wpCount; i++)
                    totalLen += Vector3.Distance(centers[i], centers[(i + 1) % _wpCount]);

                _chunkCount = Mathf.Clamp(Mathf.RoundToInt(totalLen / 40f), 12, 48);
                _chunkGos = new GameObject[_chunkCount];
                _builders = new SceneryMeshBuilder[_chunkCount];
                _renderers = new List<Renderer>[_chunkCount];
                _cullDist = (LookSettings.Current == LookTier.Best) ? 110f : 70f;
            }

            public int ChunkForWaypoint(int wp)
            {
                int w = ((wp % _wpCount) + _wpCount) % _wpCount;
                return Mathf.Clamp((w * _chunkCount) / _wpCount, 0, _chunkCount - 1);
            }

            public int ChunkForPosition(Vector3 pos, out float sqrDistToRoad)
            {
                int bestWp = 0;
                float bestSqr = float.MaxValue;
                for (int i = 0; i < _wpCount; i += 2)
                {
                    float dx = pos.x - _centers[i].x;
                    float dz = pos.z - _centers[i].z;
                    float s = dx * dx + dz * dz;
                    if (s < bestSqr)
                    {
                        bestSqr = s;
                        bestWp = i;
                    }
                }
                sqrDistToRoad = bestSqr;
                return ChunkForWaypoint(bestWp);
            }

            GameObject EnsureChunk(int chunkIdx)
            {
                GameObject go = _chunkGos[chunkIdx];
                if (go == null)
                {
                    go = new GameObject("RealDetailChunk_" + chunkIdx);
                    go.transform.SetParent(_root, false);
                    go.isStatic = false;
                    _chunkGos[chunkIdx] = go;
                    _renderers[chunkIdx] = new List<Renderer>(16);
                }
                return go;
            }

            public SceneryMeshBuilder BuilderFor(int chunkIdx)
            {
                SceneryMeshBuilder b = _builders[chunkIdx];
                if (b == null)
                {
                    b = new SceneryMeshBuilder();
                    _builders[chunkIdx] = b;
                }
                return b;
            }

            public void AddDetailMesh(string name, int chunkIdx, Mesh mesh, Material mat,
                                      Vector3 pos, Quaternion rot, Vector3 scale)
            {
                if (mesh == null) return;
                GameObject chunkGo = EnsureChunk(chunkIdx);
                var go = PlaceSceneryMesh(name, chunkGo.transform, mesh, mat, pos, rot, scale, castShadows: false);
                go.isStatic = false;
                var mr = go.GetComponent<Renderer>();
                if (mr != null) _renderers[chunkIdx].Add(mr);
            }

            public void FinalizeChunks(Material mat)
            {
                for (int c = 0; c < _chunkCount; c++)
                {
                    if (_builders[c] != null && _builders[c].TriangleCount > 0)
                    {
                        GameObject chunkGo = EnsureChunk(c);
                        Mesh m = _builders[c].ToMesh("RealTownExtra_" + c);
                        var go = PlaceSceneryMesh("RealExtraGeo", chunkGo.transform, m, mat,
                            Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
                        go.isStatic = false;
                        var mr = go.GetComponent<Renderer>();
                        if (mr != null) _renderers[c].Add(mr);
                    }

                    if (_chunkGos[c] == null || _renderers[c] == null || _renderers[c].Count == 0)
                        continue;

                    Renderer[] rends = _renderers[c].ToArray();
                    var lodGroup = _chunkGos[c].AddComponent<LODGroup>();
                    lodGroup.SetLODs(new[] { new LOD(0.10f, rends) });
                    lodGroup.RecalculateBounds();
                    float worldSize = Mathf.Max(4f, lodGroup.size);
                    float cullH = ScreenHeightForDistance(worldSize, _cullDist);
                    lodGroup.SetLODs(new[] { new LOD(cullH, rends) });
                }
            }
        }

        static void RiversideStylized(Transform root, TrackDefinition def, List<Vector3> centers, List<Vector3> rights)
        {
            int n = centers.Count;
            if (n < 8) return;

            bool real = RealLook.ActiveFor(def);
            bool prevBake = SceneryMeshBuilder.BakeSurfaces;
            SceneryMeshBuilder.BakeSurfaces = real;
            _activeRiversideDef = def;
            _realHouseAnchors.Clear();
            try
            {
                float half = def.Width * 0.5f;
                TrackField field = GetOrBuildField(def, centers);
                Material mat = real ? RealLook.Surface() : MatFactory.Scenery(Color.white, 0f);

                var shadowRoot = Build.Empty("RiversideProps_Shadow", root);
                var detailRoot = Build.Empty("RiversideProps_Detail", root);
                Transform shadowTr = shadowRoot.transform;
                Transform detailTr = detailRoot.transform;
                // Keep real-mode palms out of StaticBatchingUtility so the 4 near + 4 far meshes GPU-instance & LOD cleanly.
                GameObject palmRootGo = real ? Build.Empty("RiversidePalms", root) : null;
                Transform palmTr = real ? palmRootGo.transform : shadowTr;
                RiversidePalmLodController palmLod = real ? palmRootGo.AddComponent<RiversidePalmLodController>() : null;
                RealDetailChunks detailChunks = real ? new RealDetailChunks(root, centers) : null;

                var placedBig = new List<PlacedFootprint>(520);
                int worldSeed = (def.Name != null ? def.Name.GetHashCode() : 77) ^ 0x7165;

                // ---- 1. WARM STONE-PAVED ROAD WITH DARKER JOINTS & BRICK KERBS (physics & Road collider intact) ----
                BuildRiversideStoneRoadAndKerbs(root, detailTr, mat, centers, worldSeed);
                if (real)
                    PlaceRiversidePuddles(root, centers, half, worldSeed);

                // ---- 2. COURSED BRICK LANE WALLS WITH PILLARS & STONE CAPS + EMBANKMENT IRON RAILING & STEPS ----
                float[] stepTargetXs;
                BuildRiversideWallsAndEmbankment(root, shadowTr, mat, half, centers, rights, field, worldSeed, out stepTargetXs);

                // ---- 3. WIDE TEAL-BLUE TIGRIS RIVER SURFACE (MatFactory.Solid, high smoothness) ----
                BuildTigrisRiverSurface(root, field);

                // ---- 4. HERO LANDMARK: 6-ARCH YELLOW-BRICK BRIDGE SPANNING THE TIGRIS ----
                Vector3[] pierWorldPositions;
                Vector3 bridgeFlowDir;
                PlaceArchedBridgeLandmark(shadowTr, mat, placedBig, out pierWorldPositions, out bridgeFlowDir);

                // ---- 5. DENSE BAGHDADI TERRACES, COURTYARD WALL GAPS, OPEN SQUARES, COURTYARD BLOCKS & FAR BANK ----
                var courtyardPalmSpots = new List<Vector3>(120);
                var openSquares = new List<OpenSquareSpot>(8);
                PlaceBaghdadiTown(shadowTr, detailChunks, mat, half, centers, rights, field, placedBig, courtyardPalmSpots, openSquares, worldSeed);

                // ---- 6. TIGRIS BOATS (GUFAS & BALAMS) + WATER EDGE SHALLOWS & PIER/BOAT RIPPLE PATCHES ----
                Vector4[] gufaPosRadius;
                Vector4[] balamPosYaw;
                PlaceRiverBoats(shadowTr, mat, out gufaPosRadius, out balamPosYaw);
                BuildRiversideWaterDetails(detailTr, mat, field, stepTargetXs, pierWorldPositions, bridgeFlowDir, gufaPosRadius, balamPosYaw);

                // ---- 7. MARKET & STREET LIFE CLUSTERS RIGHT BEHIND LANE WALLS (stalls, tea, carts, crates, plants, lamps) ----
                // Placed before courtyard palm filler so prime bazaar clusters are never blocked by stray props.
                PlaceMarketAndStreetLife(shadowTr, detailTr, detailChunks, mat, half, centers, rights, field, placedBig, openSquares, worldSeed);

                // ---- 8. DATE PALM GROVES (embankment, behind courtyard walls, inside courtyards, squares & far bank) ----
                PlaceDatePalmGroves(palmTr, palmLod, mat, half, field, placedBig, courtyardPalmSpots, openSquares, worldSeed);
                if (palmLod != null)
                    palmLod.FinalizeEntries();

                // ---- 8B. EXTRA REAL-TOWN LIFE (overhead cloths/cables, parapet laundry/rugs, wall-foot clutter, dust drifts) ----
                if (real)
                {
                    PlaceRealTownExtraLife(root, detailChunks, mat, half, centers, rights, field, placedBig, worldSeed);
                    detailChunks.FinalizeChunks(mat);
                }

                // ---- 9. HAZY FAR SKYLINE (flat-roofed houses & palm silhouettes, no domes/minarets) ----
                SceneryHorizon.Build(root, def, field, mat);

                // ---- 10. STATIC BATCHING: collapse all shared SceneryLit props into minimal draw calls ----
                if (shadowTr.childCount > 0) StaticBatchingUtility.Combine(shadowRoot);
                if (detailTr.childCount > 0) StaticBatchingUtility.Combine(detailRoot);

                // ---- 11. DYNAMIC STREET LIFE (loose market items & pigeon flocks, never static-batched) ----
                if (real)
                {
                    Vector3[] streetRoadLeft, streetRoadRight;
                    if (TryExtractRoadEdges(root, n, out streetRoadLeft, out streetRoadRight))
                        RealStreet.Build(root, streetRoadLeft, streetRoadRight, worldSeed);
                }
            }
            finally
            {
                _activeRiversideDef = null;
                _realHouseAnchors.Clear();
                SceneryMeshBuilder.BakeSurfaces = prevBake;
            }
        }

        // -----------------------------------------------------------------------------
        //  1. WARM STONE-PAVED ROAD (VERTEX-COLOURED JOINTS) & WEATHERED BRICK KERBS
        // -----------------------------------------------------------------------------

        static void BuildRiversideStoneRoadAndKerbs(Transform sceneryRoot, Transform detailTr, Material mat,
                                                    List<Vector3> centers, int worldSeed)
        {
            if (sceneryRoot == null || sceneryRoot.parent == null) return;
            Transform surfacesTr = sceneryRoot.parent.Find("Surfaces");
            if (surfacesTr == null) return;

            Transform roadTr = surfacesTr.Find("Road");
            if (roadTr == null) return;
            var roadMf = roadTr.GetComponent<MeshFilter>();
            if (roadMf == null || roadMf.sharedMesh == null) return;

            int n = centers.Count;
            Vector3[] verts = roadMf.sharedMesh.vertices;
            if (verts == null || verts.Length != n * 2) return;

            var roadLeft = new Vector3[n];
            var roadRight = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                roadLeft[i] = verts[i * 2];
                roadRight[i] = verts[i * 2 + 1];
            }

            // Hide only the monochrome Road / Curb MeshRenderers — keep Road's MeshFilter & MeshCollider
            // 100% untouched so Asphalt physics and PhysicsAudit's fold check work unchanged!
            var roadMr = roadTr.GetComponent<MeshRenderer>();
            if (roadMr != null) roadMr.enabled = false;

            Transform curbA = surfacesTr.Find("Curb_A");
            if (curbA != null)
            {
                var mr = curbA.GetComponent<MeshRenderer>();
                if (mr != null) mr.enabled = false;
            }
            Transform curbB = surfacesTr.Find("Curb_B");
            if (curbB != null)
            {
                var mr = curbB.GetComponent<MeshRenderer>();
                if (mr != null) mr.enabled = false;
            }

            bool real = SceneryMeshBuilder.BakeSurfaces;
            if (real)
            {
                // In the real town hide painted edge & centre line renderers under "Surfaces" (keep colliders).
                string[] paintedNames = { "EdgeLine_L", "EdgeLine_R", "CentreDashes", "LaneDash_L", "LaneDash_R" };
                for (int k = 0; k < paintedNames.Length; k++)
                {
                    Transform lineTr = surfacesTr.Find(paintedNames[k]);
                    if (lineTr != null)
                    {
                        var lmr = lineTr.GetComponent<MeshRenderer>();
                        if (lmr != null) lmr.enabled = false;
                    }
                }

                Mesh realRoadMesh = RiversideMeshes.BuildRealStoneRoadMesh(roadLeft, roadRight, worldSeed);
                var realRoadGo = PlaceSceneryMesh("RiversideStoneRoad", detailTr, realRoadMesh, RealLook.Road(),
                    Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
                var realRoadMr = realRoadGo.GetComponent<MeshRenderer>();
                if (realRoadMr != null) realRoadMr.receiveShadows = true;

                // Split real kerb stones into 8 frustum-cullable chunks so off-camera kerbs never burn vertices.
                const int kerbChunks = 8;
                for (int kc = 0; kc < kerbChunks; kc++)
                {
                    int wp0 = (kc * n) / kerbChunks;
                    int wp1 = ((kc + 1) * n) / kerbChunks;
                    if (wp1 <= wp0) continue;
                    Mesh chunkMesh = RiversideMeshes.BuildRealKerbsChunk(roadLeft, roadRight, wp0, wp1, worldSeed + 131);
                    PlaceSceneryMesh("RiversideBrickKerbs_" + kc, detailTr, chunkMesh, mat,
                        Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
                }
                return;
            }

            Mesh stoneRoadMesh = RiversideMeshes.BuildStoneRoadMesh(roadLeft, roadRight, worldSeed);
            PlaceSceneryMesh("RiversideStoneRoad", detailTr, stoneRoadMesh, mat,
                Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);

            Mesh brickKerbMesh = RiversideMeshes.BuildBrickKerbsMesh(roadLeft, roadRight, worldSeed + 131);
            PlaceSceneryMesh("RiversideBrickKerbs", detailTr, brickKerbMesh, mat,
                Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
        }

        static bool TryExtractRoadEdges(Transform sceneryRoot, int n, out Vector3[] roadLeft, out Vector3[] roadRight)
        {
            roadLeft = null;
            roadRight = null;
            if (sceneryRoot == null || sceneryRoot.parent == null) return false;
            Transform surfacesTr = sceneryRoot.parent.Find("Surfaces");
            if (surfacesTr == null) return false;
            Transform roadTr = surfacesTr.Find("Road");
            if (roadTr == null) return false;
            var roadMf = roadTr.GetComponent<MeshFilter>();
            if (roadMf == null || roadMf.sharedMesh == null) return false;
            Vector3[] verts = roadMf.sharedMesh.vertices;
            if (verts == null || verts.Length != n * 2) return false;

            roadLeft = new Vector3[n];
            roadRight = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                roadLeft[i] = verts[i * 2];
                roadRight[i] = verts[i * 2 + 1];
            }
            return true;
        }

        static void PlaceRiversidePuddles(Transform sceneryRoot, List<Vector3> centers, float half, int worldSeed)
        {
            int n = centers.Count;
            Vector3[] roadLeft, roadRight;
            bool hasEdges = TryExtractRoadEdges(sceneryRoot, n, out roadLeft, out roadRight);

            var cumDist = new float[n + 1];
            cumDist[0] = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector3 c0 = hasEdges ? (roadLeft[i] + roadRight[i]) * 0.5f : centers[i];
                int iNext = (i + 1) % n;
                Vector3 c1 = hasEdges ? (roadLeft[iNext] + roadRight[iNext]) * 0.5f : centers[iNext];
                cumDist[i + 1] = cumDist[i] + Vector3.Distance(c0, c1);
            }

            float totalLen = cumDist[n];
            if (totalLen < 200f) return;

            var rng = new System.Random(worldSeed ^ 0x50DD1E);
            const int targetCount = 14;
            const float minSpacing = 45f;
            const float minStartDist = 60f;
            float maxLapDist = totalLen - 60f;
            if (maxLapDist <= minStartDist + 100f) maxLapDist = totalLen - 20f;

            // 8 of 14 (~57%, nearest integer to 60%) sit 1.2..2.2 m from a kerb; the rest anywhere on the road.
            bool[] nearSidePlan =
            {
                true, false, true, true, false, true, false,
                true, true, false, true, false, true, false
            };

            var puddles = new List<Vector4>(targetCount);
            var puddleDists = new List<float>(targetCount);

            for (int slot = 0; slot < targetCount; slot++)
            {
                bool nearSide = nearSidePlan[slot];
                float binMin, binMax;
                if (slot == 0)
                {
                    // Guaranteed early first-straight puddle visible to the chase camera right after 70 m.
                    binMin = 74f;
                    binMax = 88f;
                }
                else if (slot == 1)
                {
                    // Second early first-straight puddle at least 45 m past the first.
                    binMin = 130f;
                    binMax = 146f;
                }
                else
                {
                    float remainStart = 188f;
                    float remainSpan = Mathf.Max(60f, maxLapDist - remainStart);
                    float binW = remainSpan / (targetCount - 2);
                    binMin = remainStart + (slot - 2) * binW + 4f;
                    binMax = remainStart + (slot - 1) * binW - 4f;
                    if (binMax <= binMin) binMax = binMin + 1f;
                }

                bool placed = false;
                for (int attempt = 0; attempt < 28 && !placed; attempt++)
                {
                    float d = (attempt < 14)
                        ? SceneryNoise.Range(rng, binMin, binMax)
                        : SceneryNoise.Range(rng, slot < 2 ? binMin : 165f, slot < 2 ? binMax : maxLapDist);

                    if (d < minStartDist || d > maxLapDist) continue;

                    // Locate waypoint segment for arc distance d.
                    int seg = 0;
                    while (seg < n - 1 && cumDist[seg + 1] < d) seg++;
                    int segNext = (seg + 1) % n;
                    float segLen = Mathf.Max(0.001f, cumDist[seg + 1] - cumDist[seg]);
                    float frac = Mathf.Clamp01((d - cumDist[seg]) / segLen);

                    Vector3 l, r;
                    if (hasEdges)
                    {
                        l = Vector3.Lerp(roadLeft[seg], roadLeft[segNext], frac);
                        r = Vector3.Lerp(roadRight[seg], roadRight[segNext], frac);
                    }
                    else
                    {
                        Vector3 c = Vector3.Lerp(centers[seg], centers[segNext], frac);
                        Vector3 fwd = centers[segNext] - centers[seg];
                        fwd.y = 0f;
                        fwd = fwd.sqrMagnitude > 1e-6f ? fwd.normalized : Vector3.forward;
                        Vector3 rt = Vector3.Cross(Vector3.up, fwd).normalized;
                        l = c - rt * half + Vector3.up * 0.02f;
                        r = c + rt * half + Vector3.up * 0.02f;
                    }

                    float roadW = Mathf.Max(4f, Vector3.Distance(l, r));
                    float latFrac;
                    if (nearSide)
                    {
                        float fromKerb = SceneryNoise.Range(rng, 1.2f, 2.2f);
                        bool leftSide = (slot == 0) ? true : ((slot + rng.Next(2)) % 2 == 0);
                        float edgeFrac = Mathf.Clamp(fromKerb / roadW, 0.08f, 0.35f);
                        latFrac = leftSide ? edgeFrac : (1f - edgeFrac);
                    }
                    else
                    {
                        float pad = Mathf.Clamp(2.2f / roadW, 0.14f, 0.32f);
                        latFrac = SceneryNoise.Range(rng, pad, 1f - pad);
                    }

                    Vector3 pos = Vector3.Lerp(l, r, latFrac);
                    pos.y += 0.002f;

                    // Enforce >= 45 m separation (both along the lap and in world XZ).
                    bool tooClose = false;
                    for (int k = 0; k < puddles.Count; k++)
                    {
                        float ad = Mathf.Abs(d - puddleDists[k]);
                        ad = Mathf.Min(ad, totalLen - ad);
                        if (ad < minSpacing) { tooClose = true; break; }

                        float dx = pos.x - puddles[k].x;
                        float dz = pos.z - puddles[k].z;
                        if (dx * dx + dz * dz < minSpacing * minSpacing) { tooClose = true; break; }
                    }
                    if (tooClose) continue;

                    float radius = (slot < 2)
                        ? SceneryNoise.Range(rng, 1.35f, 1.95f)
                        : SceneryNoise.Range(rng, 0.9f, 2.1f);
                    puddles.Add(new Vector4(pos.x, pos.y, pos.z, radius));
                    puddleDists.Add(d);
                    placed = true;
                }
            }

            RealLook.SetPuddles(puddles);
        }

        // -----------------------------------------------------------------------------
        //  2. COURSED BRICK LANE WALLS WITH PILLARS & STONE CAPS + EMBANKMENT IRON RAILING
        // -----------------------------------------------------------------------------

        static void BuildRiversideWallsAndEmbankment(Transform sceneryRoot, Transform shadowTr, Material mat,
                                                     float half, List<Vector3> centers, List<Vector3> rights,
                                                     TrackField field, int worldSeed, out float[] stepTargetXs)
        {
            int n = centers.Count;
            Vector3[] leftLine = ExtractWallPolyline(sceneryRoot, "Wall_L", centers, rights, -(half + 2.0f));
            Vector3[] rightLine = ExtractWallPolyline(sceneryRoot, "Wall_R", centers, rights, half + 2.0f);

            bool real = SceneryMeshBuilder.BakeSurfaces;
            const int wallChunkCount = 8;
            SceneryMeshBuilder[] wallChunks = real ? new SceneryMeshBuilder[wallChunkCount] : null;
            if (real)
            {
                for (int c = 0; c < wallChunkCount; c++)
                    wallChunks[c] = new SceneryMeshBuilder();
            }
            var singleWallBuilder = real ? null : new SceneryMeshBuilder();

            Color[] brickTints =
            {
                new Color(0.845f, 0.710f, 0.455f), // warm Baghdadi honey brick
                new Color(0.790f, 0.630f, 0.390f), // warm ochre brick
                new Color(0.750f, 0.575f, 0.365f), // toasted tan brick
                new Color(0.875f, 0.775f, 0.560f), // pale buff brick
                new Color(0.815f, 0.670f, 0.435f)  // weathered straw-ochre brick
            };
            Color capSun     = new Color(0.925f, 0.855f, 0.700f);
            Color capSide    = new Color(0.855f, 0.760f, 0.575f);
            Color capAlt     = new Color(0.895f, 0.815f, 0.640f);
            Color mortarTint = new Color(0.565f, 0.445f, 0.285f);
            Color dampWall   = new Color(0.475f, 0.390f, 0.270f);
            Color dampQuay   = new Color(0.385f, 0.345f, 0.265f);
            Color ironPost   = new Color(0.155f, 0.160f, 0.170f);
            Color ironMid    = new Color(0.220f, 0.225f, 0.240f);
            Color ironTop    = new Color(0.320f, 0.330f, 0.350f);

            stepTargetXs = new[] { -56f, 18f, 84f, 142f };
            var stepPlaced = new bool[stepTargetXs.Length];

            for (int sideIdx = 0; sideIdx < 2; sideIdx++)
            {
                int sideSign = sideIdx == 0 ? -1 : 1;
                Vector3[] line = sideIdx == 0 ? leftLine : rightLine;

                // Step by 2 waypoints (~6 m) with internal 3 m masonry subdivision & pillars every 6 m.
                const int wallStep = 2;
                for (int i = 0; i < n; i += wallStep)
                {
                    SceneryMeshBuilder wallBuilder = real
                        ? wallChunks[Mathf.Clamp((i * wallChunkCount) / n, 0, wallChunkCount - 1)]
                        : singleWallBuilder;
                    int iNext = (i + wallStep < n) ? (i + wallStep) : 0;
                    Vector3 p0 = line[i];
                    Vector3 p1 = line[iNext];
                    Vector3 seg = p1 - p0;
                    float segLen = new Vector2(seg.x, seg.z).magnitude;
                    if (segLen < 0.75f) continue;

                    Vector3 fwd = new Vector3(seg.x, 0f, seg.z) / segLen;
                    Vector3 mid = (p0 + p1) * 0.5f;

                    int iMid = (i + wallStep / 2) % n;
                    Vector3 outDir = mid - centers[iMid];
                    outDir.y = 0f;
                    if (outDir.sqrMagnitude < 0.01f) outDir = rights[iMid] * sideSign;
                    outDir.Normalize();

                    int bSeed = worldSeed + sideIdx * 10007 + i * 79;
                    Color brickA = brickTints[ModHash(bSeed, brickTints.Length)];
                    Color brickB = brickTints[ModHash(bSeed + 37, brickTints.Length)];
                    Color brickAO = Color.Lerp(brickA, dampWall, 0.65f);

                    bool isRiverEdge = (sideSign > 0) && RiversideLayout.IsEmbankmentZone(mid.x, mid.z);

                    if (isRiverEdge)
                    {
                        // A. Coursed brick embankment low curb wall + overhanging stone capstone.
                        Vector3 wallPos = mid + outDir * 0.36f;
                        float baseY = mid.y - 0.35f;
                        float capBotY = mid.y + 0.62f;
                        wallBuilder.Surface = RealLook.PaleBrick;
                        wallBuilder.SurfaceTint = 0.55f;
                        wallBuilder.SurfaceTurn = false;
                        wallBuilder.SurfaceShade = 0f;
                        AddCoursedWallRun(wallBuilder, wallPos, fwd, outDir, 0.34f, baseY, capBotY, segLen * 0.51f,
                            brickA, brickB, mortarTint, dampWall, courses: 2);
                        // Overhanging pale sandstone capstone (2 stone slabs across the 6 m bay).
                        wallBuilder.Surface = RealLook.StoneBlock;
                        wallBuilder.SurfaceTint = 0.55f;
                        wallBuilder.SurfaceShade = 0f;
                        AddCapstonePair(wallBuilder, wallPos, fwd, 0.41f, capBotY - 0.01f, capBotY + 0.17f,
                            segLen * 0.515f, capSide, capSun, capAlt);

                        // B. Deep vertical brick quay wall dropping into the Tigris with wet waterline band.
                        Vector3 quayPos = mid + outDir * 1.48f;
                        wallBuilder.Surface = RealLook.StoneBlock;
                        wallBuilder.SurfaceTint = 0.55f;
                        wallBuilder.SurfaceShade = 0f;
                        wallBuilder.AddStoneBlock(
                            new Vector3(quayPos.x, -2.65f, quayPos.z), fwd,
                            halfWidth: 0.88f, height: 2.59f, halfLength: segLen * 0.52f, topTaper: 0.99f,
                            sideCol: brickA, topCol: capSide, baseAOCol: dampQuay);

                        // C. Masonry embankment piers every 12 m + proper sturdy iron newel posts every 3 m!
                        int bayIndex = i / wallStep;
                        bool hasMasonryPier = (bayIndex % 2 == 0);
                        if (hasMasonryPier)
                        {
                            Vector3 pierPos = p0 + outDir * 0.38f;
                            wallBuilder.Surface = RealLook.PaleBrick;
                            wallBuilder.SurfaceTint = 0.55f;
                            wallBuilder.SurfaceShade = 0f;
                            wallBuilder.AddStoneBlock(
                                new Vector3(pierPos.x, mid.y - 0.28f, pierPos.z), fwd,
                                halfWidth: 0.42f, height: 1.76f, halfLength: 0.42f, topTaper: 0.96f,
                                sideCol: brickA, topCol: capSun, baseAOCol: brickAO);
                            wallBuilder.Surface = RealLook.StoneBlock;
                            wallBuilder.AddStoneBlock(
                                new Vector3(pierPos.x, mid.y + 1.47f, pierPos.z), fwd,
                                halfWidth: 0.49f, height: 0.15f, halfLength: 0.49f, topTaper: 0.88f,
                                sideCol: capSide, topCol: capSun, baseAOCol: brickA);
                        }
                        else
                        {
                            // Sturdy iron main post at the bay boundary between masonry piers (6 m spacing).
                            wallBuilder.Surface = RealLook.RustMetal;
                            wallBuilder.SurfaceTint = 0.1f;
                            wallBuilder.SurfaceShade = 0f;
                            AddIronRailingPost(wallBuilder, p0 + outDir * 0.36f, fwd, mid.y + 0.78f, mid.y + 1.50f,
                                ironPost, ironMid, ironTop);
                        }

                        // Mid-bay iron post (so iron posts stand every 3 m along the entire riverfront!).
                        wallBuilder.Surface = RealLook.RustMetal;
                        wallBuilder.SurfaceTint = 0.1f;
                        wallBuilder.SurfaceShade = 0f;
                        AddIronRailingPost(wallBuilder, wallPos, fwd, mid.y + 0.78f, mid.y + 1.48f,
                            ironPost, ironMid, ironTop);

                        // Bold wrought-iron top handrail + upper frieze rail + bottom rail (clearly readable!).
                        wallBuilder.AddStoneBlock(
                            new Vector3(wallPos.x, mid.y + 1.38f, wallPos.z), fwd,
                            halfWidth: 0.062f, height: 0.095f, halfLength: segLen * 0.505f, topTaper: 0.96f,
                            sideCol: ironMid, topCol: ironTop, baseAOCol: ironPost);
                        wallBuilder.AddStoneBlock(
                            new Vector3(wallPos.x, mid.y + 1.24f, wallPos.z), fwd,
                            halfWidth: 0.040f, height: 0.048f, halfLength: segLen * 0.505f, topTaper: 1.0f,
                            sideCol: ironPost, topCol: ironMid, baseAOCol: ironPost);
                        wallBuilder.AddStoneBlock(
                            new Vector3(wallPos.x, mid.y + 0.89f, wallPos.z), fwd,
                            halfWidth: 0.046f, height: 0.060f, halfLength: segLen * 0.505f, topTaper: 1.0f,
                            sideCol: ironPost, topCol: ironMid, baseAOCol: ironPost);

                        // 4 crisp vertical iron balusters flanking the mid-post (2 per 3 m sub-bay).
                        float[] balFracs = { 0.18f, 0.36f, 0.64f, 0.82f };
                        for (int bIdx = 0; bIdx < balFracs.Length; bIdx++)
                        {
                            Vector3 bp = Vector3.Lerp(p0, p1, balFracs[bIdx]) + outDir * 0.36f;
                            wallBuilder.AddStoneBlock(
                                new Vector3(bp.x, mid.y + 0.80f, bp.z), fwd,
                                halfWidth: 0.032f, height: 0.60f, halfLength: 0.032f, topTaper: 1.0f,
                                sideCol: ironPost, topCol: ironMid, baseAOCol: ironPost);
                        }

                        // D. Brick steps descending from the embankment down into the Tigris water.
                        for (int st = 0; st < stepTargetXs.Length; st++)
                        {
                            if (!stepPlaced[st] && Mathf.Abs(mid.x - stepTargetXs[st]) < 4.5f)
                            {
                                stepPlaced[st] = true;
                                AddEmbankmentSteps(wallBuilder, mid + outDir * 2.25f, fwd, outDir, brickA, capSun, dampQuay);
                            }
                        }
                    }
                    else
                    {
                        // Old-town roadside low brick wall: 3-course brick coursing, overhanging 2-slab stone capstone,
                        // and chunky small brick pillars with stone caps EVERY ~6 m!
                        float hVar = (SceneryNoise.Hash(bSeed, 1, 7) - 0.5f) * 0.04f;
                        Vector3 wallPos = mid + outDir * 0.38f;
                        float groundY = Mathf.Min(mid.y, field.SampleVisualY(wallPos.x, wallPos.z)) - 0.25f;
                        float wallTopY = mid.y + 0.72f + hVar;

                        int wallSurf = (ModHash(bSeed, 3) == 0) ? RealLook.PaleBrick : RealLook.YellowBrick;
                        wallBuilder.Surface = wallSurf;
                        wallBuilder.SurfaceTint = 0.55f;
                        wallBuilder.SurfaceTurn = false;
                        wallBuilder.SurfaceShade = 0f;
                        AddCoursedWallRun(wallBuilder, wallPos, fwd, outDir, 0.34f, groundY, wallTopY, segLen * 0.51f,
                            brickA, brickB, mortarTint, dampWall, courses: 3);

                        // Individual pale sandstone capstone slabs with overhanging shadow lip.
                        wallBuilder.Surface = RealLook.StoneBlock;
                        wallBuilder.SurfaceTint = 0.55f;
                        wallBuilder.SurfaceShade = 0f;
                        AddCapstonePair(wallBuilder, wallPos, fwd, 0.42f, wallTopY - 0.01f, wallTopY + 0.17f,
                            segLen * 0.515f, capSide, capSun, capAlt);

                        // Small brick pillar with stone cap EVERY 6 m breaking up the low wall rhythm!
                        Vector3 pilPos = p0 + outDir * 0.39f;
                        float pilTopY = mid.y + 1.04f + ((i / wallStep) % 2 == 0 ? 0.06f : 0f);
                        wallBuilder.Surface = wallSurf;
                        wallBuilder.SurfaceTint = 0.55f;
                        wallBuilder.SurfaceShade = 0.20f;
                        wallBuilder.AddStoneBlock(
                            new Vector3(pilPos.x, groundY, pilPos.z), fwd,
                            halfWidth: 0.36f, height: Mathf.Max(0.6f, pilTopY - groundY),
                            halfLength: 0.36f, topTaper: 0.96f,
                            sideCol: brickA, topCol: capSide, baseAOCol: brickAO);
                        wallBuilder.Surface = RealLook.StoneBlock;
                        wallBuilder.SurfaceShade = 0f;
                        wallBuilder.AddStoneBlock(
                            new Vector3(pilPos.x, pilTopY - 0.01f, pilPos.z), fwd,
                            halfWidth: 0.44f, height: 0.14f,
                            halfLength: 0.44f, topTaper: 0.88f,
                            sideCol: capSide, topCol: capSun, baseAOCol: brickA);
                    }
                }
            }

            if (real)
            {
                for (int c = 0; c < wallChunkCount; c++)
                {
                    if (wallChunks[c].TriangleCount > 0)
                    {
                        PlaceSceneryMesh("RiversideWalls_" + c, shadowTr, wallChunks[c].ToMesh("RiversideWalls_" + c), mat,
                            Vector3.zero, Quaternion.identity, Vector3.one, castShadows: true);
                    }
                }
            }
            else if (singleWallBuilder.TriangleCount > 0)
            {
                PlaceSceneryMesh("RiversideWalls", shadowTr, singleWallBuilder.ToMesh("RiversideWalls"), mat,
                    Vector3.zero, Quaternion.identity, Vector3.one, castShadows: true);
            }
        }

        /// <summary>
        /// Emits a lean open-ended wall run split into 2 longitudinal masonry halves, with 2-3 crisp
        /// horizontal brick courses on the road-facing side and a single damp-to-brick face on the back.
        /// </summary>
        static void AddCoursedWallRun(SceneryMeshBuilder b, Vector3 center, Vector3 fwd, Vector3 outDir,
                                      float halfW, float botY, float topY, float halfLen,
                                      Color brickA, Color brickB, Color mortarCol, Color dampCol, int courses)
        {
            Vector3 f = new Vector3(fwd.x, 0f, fwd.z);
            f = f.sqrMagnitude > 1e-6f ? f.normalized : Vector3.forward;
            Vector3 r = Vector3.Cross(Vector3.up, f).normalized; // Cross(up, f) = r, Cross(f, r) = up
            bool plusRFacesRoad = Vector3.Dot(outDir, r) < 0f;

            float h = Mathf.Max(0.35f, topY - botY);
            bool bake = SceneryMeshBuilder.BakeSurfaces;
            int effCourses = bake ? Mathf.Min(courses, 2) : courses;
            float cH = h / effCourses;
            float bandScale = bake ? 0.25f : 1f;
            float prevShade = b.SurfaceShade;

            // Split longitudinally into 2 hand-laid brick sections (rear half & front half) for masonry variety.
            for (int halfIdx = 0; halfIdx < 2; halfIdx++)
            {
                float z0 = halfIdx == 0 ? -halfLen : 0f;
                float z1 = halfIdx == 0 ? 0f : halfLen;
                Color baseCol = halfIdx == 0 ? brickA : brickB;

                // Road-facing side gets full horizontal brick-coursing strips with mortar darkening & damp base.
                for (int c = 0; c < effCourses; c++)
                {
                    float y0 = botY + c * cH;
                    float y1 = botY + (c + 1) * cH;

                    Color courseCol = (c == 0)
                        ? Color.Lerp(baseCol, dampCol, 0.52f)
                        : ((c % 2 == 1) ? Color.Lerp(baseCol, mortarCol, 0.22f * bandScale) : baseCol);
                    Color colBot = (c == 0) ? dampCol : Color.Lerp(courseCol, mortarCol, 0.34f * bandScale);
                    Color colTop = courseCol;
                    b.SurfaceShade = (bake && c == 0) ? 0.35f : prevShade;

                    if (plusRFacesRoad)
                    {
                        Vector3 pR00 = center + r * halfW + f * z0 + Vector3.up * y0;
                        Vector3 pR01 = center + r * halfW + f * z0 + Vector3.up * y1;
                        Vector3 pR11 = center + r * halfW + f * z1 + Vector3.up * y1;
                        Vector3 pR10 = center + r * halfW + f * z1 + Vector3.up * y0;
                        b.AddFlatQuad(pR00, pR01, pR11, pR10, colBot, colTop, colTop, colBot);
                    }
                    else
                    {
                        Vector3 pL10 = center - r * halfW + f * z1 + Vector3.up * y0;
                        Vector3 pL11 = center - r * halfW + f * z1 + Vector3.up * y1;
                        Vector3 pL01 = center - r * halfW + f * z0 + Vector3.up * y1;
                        Vector3 pL00 = center - r * halfW + f * z0 + Vector3.up * y0;
                        b.AddFlatQuad(pL10, pL11, pL01, pL00, colBot, colTop, colTop, colBot);
                    }
                }

                // Away-from-road side: unbaked emits 1 quad per half; real mode emits 1 single full-bay quad after the loop.
                if (!bake)
                {
                    b.SurfaceShade = prevShade;
                    if (plusRFacesRoad)
                    {
                        Vector3 pL10 = center - r * halfW + f * z1 + Vector3.up * botY;
                        Vector3 pL11 = center - r * halfW + f * z1 + Vector3.up * topY;
                        Vector3 pL01 = center - r * halfW + f * z0 + Vector3.up * topY;
                        Vector3 pL00 = center - r * halfW + f * z0 + Vector3.up * botY;
                        b.AddFlatQuad(pL10, pL11, pL01, pL00, dampCol, baseCol, baseCol, dampCol);
                    }
                    else
                    {
                        Vector3 pR00 = center + r * halfW + f * z0 + Vector3.up * botY;
                        Vector3 pR01 = center + r * halfW + f * z0 + Vector3.up * topY;
                        Vector3 pR11 = center + r * halfW + f * z1 + Vector3.up * topY;
                        Vector3 pR10 = center + r * halfW + f * z1 + Vector3.up * botY;
                        b.AddFlatQuad(pR00, pR01, pR11, pR10, dampCol, baseCol, baseCol, dampCol);
                    }
                }
            }
            if (bake)
            {
                // Single 2-tri shadow-silhouette quad for the away-from-road back face of the 6 m bay.
                b.SurfaceShade = 0.20f;
                if (plusRFacesRoad)
                {
                    Vector3 pL10 = center - r * halfW + f * halfLen + Vector3.up * botY;
                    Vector3 pL11 = center - r * halfW + f * halfLen + Vector3.up * topY;
                    Vector3 pL01 = center - r * halfW - f * halfLen + Vector3.up * topY;
                    Vector3 pL00 = center - r * halfW - f * halfLen + Vector3.up * botY;
                    b.AddFlatQuad(pL10, pL11, pL01, pL00, dampCol, brickA, brickA, dampCol);
                }
                else
                {
                    Vector3 pR00 = center + r * halfW - f * halfLen + Vector3.up * botY;
                    Vector3 pR01 = center + r * halfW - f * halfLen + Vector3.up * topY;
                    Vector3 pR11 = center + r * halfW + f * halfLen + Vector3.up * topY;
                    Vector3 pR10 = center + r * halfW + f * halfLen + Vector3.up * botY;
                    b.AddFlatQuad(pR00, pR01, pR11, pR10, dampCol, brickA, brickA, dampCol);
                }
            }
            b.SurfaceShade = prevShade;
        }

        /// <summary>Emits 2 overhanging pale sandstone capstone slabs along a 6 m wall bay (open-ended lean trim).</summary>
        static void AddCapstonePair(SceneryMeshBuilder b, Vector3 center, Vector3 fwd,
                                    float halfW, float botY, float topY, float halfLen,
                                    Color sideCol, Color topA, Color topB)
        {
            Vector3 f = new Vector3(fwd.x, 0f, fwd.z);
            f = f.sqrMagnitude > 1e-6f ? f.normalized : Vector3.forward;
            Vector3 r = Vector3.Cross(Vector3.up, f).normalized;
            float topHW = halfW * 0.94f;
            Color lipShd = Palette.Darker(sideCol, 0.24f);

            for (int halfIdx = 0; halfIdx < 2; halfIdx++)
            {
                float z0 = halfIdx == 0 ? -halfLen : 0.02f;
                float z1 = halfIdx == 0 ? -0.02f : halfLen;
                Color tc = halfIdx == 0 ? topA : topB;

                Vector3 bL0 = center - r * halfW + f * z0 + Vector3.up * botY;
                Vector3 bL1 = center - r * halfW + f * z1 + Vector3.up * botY;
                Vector3 bR0 = center + r * halfW + f * z0 + Vector3.up * botY;
                Vector3 bR1 = center + r * halfW + f * z1 + Vector3.up * botY;

                Vector3 tL0 = center - r * topHW + f * z0 + Vector3.up * topY;
                Vector3 tL1 = center - r * topHW + f * z1 + Vector3.up * topY;
                Vector3 tR0 = center + r * topHW + f * z0 + Vector3.up * topY;
                Vector3 tR1 = center + r * topHW + f * z1 + Vector3.up * topY;

                // Top (+Y): tL0 -> tL1 -> tR1 -> tR0 (Cross(+f, +r) = +Y)
                b.AddFlatQuad(tL0, tL1, tR1, tR0, tc, tc, tc, tc);
                // +r side lip
                b.AddFlatQuad(bR0, tR0, tR1, bR1, lipShd, sideCol, sideCol, lipShd);
                // -r side lip
                b.AddFlatQuad(bL1, tL1, tL0, bL0, lipShd, sideCol, sideCol, lipShd);
            }
        }

        /// <summary>Sturdy wrought-iron embankment railing post with tapered shaft and finial cap (20 tris).</summary>
        static void AddIronRailingPost(SceneryMeshBuilder b, Vector3 pos, Vector3 fwd, float botY, float topY,
                                       Color ironDark, Color ironMid, Color ironTop)
        {
            b.AddStoneBlock(new Vector3(pos.x, botY - 0.02f, pos.z), fwd,
                halfWidth: 0.068f, height: Mathf.Max(0.30f, topY - botY - 0.05f), halfLength: 0.068f, topTaper: 0.84f,
                sideCol: ironMid, topCol: ironTop, baseAOCol: ironDark);
            b.AddStoneBlock(new Vector3(pos.x, topY - 0.07f, pos.z), fwd,
                halfWidth: 0.082f, height: 0.11f, halfLength: 0.082f, topTaper: 0.68f,
                sideCol: ironMid, topCol: ironTop, baseAOCol: ironDark);
        }

        static void AddEmbankmentSteps(SceneryMeshBuilder b, Vector3 quayEdge, Vector3 fwd, Vector3 outDir,
                                       Color brickCol, Color capCol, Color dampCol)
        {
            const int steps = 7;
            const float halfLen = 2.85f;
            const float stepDepth = 0.62f;

            b.Surface = RealLook.StoneBlock;
            b.SurfaceTint = 0.55f;
            b.SurfaceTurn = false;
            b.SurfaceShade = 0f;

            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 cheekBase = quayEdge + fwd * (side * (halfLen + 0.34f)) + outDir * (steps * stepDepth * 0.46f);
                b.AddStoneBlock(new Vector3(cheekBase.x, -2.5f, cheekBase.z), outDir,
                    halfWidth: 0.34f, height: 2.35f, halfLength: steps * stepDepth * 0.50f, topTaper: 0.96f,
                    sideCol: brickCol, topCol: capCol, baseAOCol: dampCol);
            }

            for (int s = 0; s < steps; s++)
            {
                float topY = Mathf.Lerp(-0.14f, -1.96f, s / (float)(steps - 1));
                float outOff = (s + 0.5f) * stepDepth;
                Vector3 treadPos = quayEdge + outDir * outOff;
                Color topTint = s >= 5 ? dampCol : capCol;
                Color sideTint = s >= 4 ? dampCol : brickCol;
                b.AddStoneBlock(
                    new Vector3(treadPos.x, -2.55f, treadPos.z), fwd,
                    halfWidth: stepDepth * 0.54f, height: Mathf.Max(0.35f, topY + 2.55f),
                    halfLength: halfLen, topTaper: 0.99f,
                    sideCol: sideTint, topCol: topTint, baseAOCol: dampCol);
            }

            Color postWood = new Color(0.34f, 0.22f, 0.13f);
            Color postDark = new Color(0.20f, 0.13f, 0.08f);
            b.Surface = RealLook.Planks;
            b.SurfaceTint = 0.25f;
            b.SurfaceTurn = true;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 mp = quayEdge + fwd * (side * (halfLen + 1.05f)) + outDir * 0.45f;
                b.AddStoneBlock(new Vector3(mp.x, -0.35f, mp.z), fwd,
                    halfWidth: 0.16f, height: 1.05f, halfLength: 0.16f, topTaper: 0.92f,
                    sideCol: postWood, topCol: capCol, baseAOCol: postDark);
            }
            b.SurfaceTurn = false;
        }

        // -----------------------------------------------------------------------------
        //  3. TIGRIS RIVER WATER SURFACE + DECORATIVE BANK SHALLOWS & RIPPLE PATCHES
        // -----------------------------------------------------------------------------

        static void BuildTigrisRiverSurface(Transform sceneryRoot, TrackField field)
        {
            float xMin = field.TrackMin.x - 360f;
            float xMax = field.TrackMax.x + 360f;
            Mesh waterMesh = RiversideMeshes.BuildRiverSurfaceMesh(xMin, xMax);

            bool real = SceneryMeshBuilder.BakeSurfaces;
            if (real)
                Shader.SetGlobalVector("_CRWave0", Vector4.zero);

            Material waterMat = real
                ? WaterSkyDecorator.GetWaterMaterial(_activeRiversideDef)
                : MatFactory.Solid(new Color(0.155f, 0.435f, 0.485f), smoothness: 0.88f, metallic: 0.12f);
            var riverGo = Build.MeshObject("TigrisRiver", sceneryRoot, waterMesh, waterMat, addCollider: false);
            riverGo.isStatic = true;
            var mr = riverGo.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.shadowCastingMode = ShadowCastingMode.Off;
                if (real) mr.receiveShadows = true;
            }
        }

        static void BuildRiversideWaterDetails(Transform detailTr, Material mat, TrackField field,
                                               float[] stepXs, Vector3[] pierWorldPositions, Vector3 bridgeFlowDir,
                                               Vector4[] gufaPosRadius, Vector4[] balamPosYaw)
        {
            float xMin = field.TrackMin.x - 120f;
            float xMax = field.TrackMax.x + 120f;
            Mesh detailsMesh = RiversideMeshes.BuildWaterDetailsMesh(
                xMin, xMax, stepXs, pierWorldPositions, bridgeFlowDir, gufaPosRadius, balamPosYaw);
            PlaceSceneryMesh("RiversideWaterDetails", detailTr, detailsMesh, mat,
                Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
        }

        // -----------------------------------------------------------------------------
        //  4. LANDMARK: 6-ARCH YELLOW-BRICK BRIDGE SPANNING THE TIGRIS
        // -----------------------------------------------------------------------------

        static void PlaceArchedBridgeLandmark(Transform shadowTr, Material mat, List<PlacedFootprint> placedBig,
                                              out Vector3[] pierWorldPositions, out Vector3 bridgeFlowDir)
        {
            Vector3 nearEnd = new Vector3(150f, 0f, RiversideLayout.NearBankZ(150f) - 2.8f);
            Vector3 farEnd  = new Vector3(194f, 0f, RiversideLayout.FarBankZ(194f) - 2.0f);
            Vector3 mid = (nearEnd + farEnd) * 0.5f;
            Vector3 spanVec = farEnd - nearEnd;
            float spanLen = spanVec.magnitude;
            Quaternion bridgeRot = Quaternion.LookRotation(spanVec.normalized, Vector3.up);
            float zScale = spanLen / RiversideMeshes.BridgeSpan;
            bridgeFlowDir = bridgeRot * Vector3.right;

            var bridgeGo = PlaceSceneryMesh("ArchedBridge", shadowTr, RiversideMeshes.ArchedBridge(), mat,
                mid, bridgeRot, new Vector3(1f, 1f, zScale), castShadows: true);

            float[] pierZs = RiversideMeshes.BridgePierLocalZs;
            pierWorldPositions = new Vector3[pierZs.Length];
            for (int p = 0; p < pierZs.Length; p++)
            {
                bool isEnd = (p == 0 || p == pierZs.Length - 1);
                var pierGo = new GameObject("BridgePier");
                pierGo.transform.SetParent(bridgeGo.transform, false);
                pierGo.transform.localPosition = new Vector3(0f, 2.2f, pierZs[p]);
                pierGo.isStatic = true;
                AddSimpleBoxCollider(pierGo, Vector3.zero,
                    new Vector3(RiversideMeshes.BridgeDeckWidth + 0.8f, 13.6f, isEnd ? 6.4f : 3.2f));

                Vector3 worldPier = bridgeGo.transform.TransformPoint(new Vector3(0f, 0f, pierZs[p]));
                pierWorldPositions[p] = worldPier;
                placedBig.Add(new PlacedFootprint(worldPier.x, worldPier.z, 7.5f));
            }
        }

        // -----------------------------------------------------------------------------
        //  5. BAGHDADI TERRACES, COURTYARD WALL GAPS, OPEN SQUARES, COURTYARD BLOCKS & FAR BANK
        // -----------------------------------------------------------------------------

        static bool HouseClearsTrackAndRiver(TrackField field, Vector3 pos, Vector3 right, Vector3 fwd,
                                             float halfW, float halfD, float roadMargin, bool allowFarBank)
        {
            for (int ix = -1; ix <= 1; ix++)
            {
                for (int iz = -1; iz <= 1; iz++)
                {
                    Vector3 pt = pos + right * (ix * (halfW + 0.45f)) + fwd * (iz * (halfD + 0.45f));
                    if (!field.IsClearOfRoad(pt, roadMargin)) return false;
                    if (!field.IsClearOfShortcut(pt, 5.5f)) return false;
                    if (!allowFarBank && pt.z < RiversideLayout.NearBankZ(pt.x) + 1.6f) return false;
                }
            }
            return true;
        }

        static bool IsOpenSquareZone(int wpIndex, int sideSign, int n)
        {
            // Keep 3 deliberate open market squares near the inland lanes so the dense town breathes!
            int sq1 = 122 % n; // east old-town lane (visible ahead in View 3!)
            int sq2 = 212 % n; // north inland lane
            int sq3 = 314 % n; // west old-town lane
            if (sideSign < 0 && Mathf.Abs(wpIndex - sq1) <= 4) return true;
            if (sideSign > 0 && Mathf.Abs(wpIndex - sq2) <= 4) return true;
            if (sideSign < 0 && Mathf.Abs(wpIndex - sq3) <= 4) return true;
            return false;
        }

        static void PlaceBaghdadiTown(Transform shadowTr, RealDetailChunks detailChunks, Material mat, float half,
                                      List<Vector3> centers, List<Vector3> rights,
                                      TrackField field, List<PlacedFootprint> placedBig,
                                      List<Vector3> courtyardPalmSpots, List<OpenSquareSpot> openSquares,
                                      int worldSeed)
        {
            int n = centers.Count;
            var specs = RiversideMeshes.HouseSpecs;
            var blockSpecs = RiversideMeshes.CourtyardSpecs;
            var houseFootprints = new List<PlacedFootprint>(360);
            var blockFootprints = new List<PlacedFootprint>(180);
            float roadMargin = half + 3.0f;

            // Track which of the 3 open squares have already been registered for market & palm dressing.
            int[] squareWps = { 122 % n, 212 % n, 314 % n };
            int[] squareSides = { -1, 1, -1 };
            var squareRecorded = new bool[squareWps.Length];

            // ---- A. Varied 1-3 storey street-facing terraces with courtyard wall gaps & open squares ----
            for (int sideIdx = 0; sideIdx < 2; sideIdx++)
            {
                int sideSign = sideIdx == 0 ? -1 : 1;
                int housesInRow = 0;
                int gapCadence = 3 + (sideIdx & 1); // courtyard wall gap every 3-4 houses
                int slotIdx = 0;
                int prevVariant = -1;
                int prevStoreys = -1;
                float wpCursor = 2.0f;

                while (wpCursor < n - 3.0f)
                {
                    int i0 = Mathf.FloorToInt(wpCursor) % n;
                    int i1 = (i0 + 1) % n;
                    float frac = wpCursor - Mathf.Floor(wpCursor);
                    Vector3 c = Vector3.Lerp(centers[i0], centers[i1], frac);
                    Vector3 r = Vector3.Lerp(rights[i0], rights[i1], frac).normalized;
                    Vector3 outDir = r * sideSign;
                    Vector3 testWall = c + outDir * (half + 2.5f);

                    // Leave south embankment wide open to the Tigris river & bridge!
                    if (sideSign > 0 && RiversideLayout.IsEmbankmentZone(testWall.x, testWall.z))
                    {
                        wpCursor += 2.0f;
                        continue;
                    }

                    Vector3 houseFwd = -outDir;
                    houseFwd.y = 0f;
                    houseFwd.Normalize();
                    Vector3 houseRight = Vector3.Cross(Vector3.up, houseFwd).normalized;

                    // Leave deliberate open market squares near the lanes (pushing houses back +11 m).
                    bool inSquare = IsOpenSquareZone(i0, sideSign, n);
                    if (inSquare)
                    {
                        for (int sq = 0; sq < squareWps.Length; sq++)
                        {
                            if (!squareRecorded[sq] && squareSides[sq] == sideSign && Mathf.Abs(i0 - squareWps[sq]) <= 2)
                            {
                                squareRecorded[sq] = true;
                                Vector3 sqCenter = c + outDir * (half + 6.4f);
                                if (field.IsClearOfRoad(sqCenter, half + 4.5f) && sqCenter.z > RiversideLayout.NearBankZ(sqCenter.x) + 4f)
                                {
                                    openSquares.Add(new OpenSquareSpot
                                    {
                                        Center = sqCenter,
                                        FaceRoad = houseFwd,
                                        Along = houseRight
                                    });
                                }
                            }
                        }
                    }

                    // Every 3-4 houses, place a weathered courtyard brick wall + arched gate with palms behind it!
                    if (!inSquare && housesInRow >= gapCadence)
                    {
                        float gapW = RiversideMeshes.CourtyardGapWidth;
                        float wallSidewalk = 5.45f;
                        Vector3 wallPos = c + outDir * (half + 2.0f + wallSidewalk + 1.15f);
                        bool gapClear = HouseClearsTrackAndRiver(field, wallPos, houseRight, houseFwd,
                            gapW * 0.48f, 0.9f, roadMargin, allowFarBank: false);

                        if (gapClear && HasSpace(houseFootprints, wallPos.x, wallPos.z, 2.2f))
                        {
                            wallPos.y = field.SampleVisualY(wallPos.x, wallPos.z);
                            Quaternion wRot = Quaternion.LookRotation(houseFwd, Vector3.up);
                            var gapGo = PlaceSceneryMesh("BaghdadiHouse", shadowTr,
                                RiversideMeshes.CourtyardWallGap(slotIdx % 3), mat,
                                wallPos, wRot, Vector3.one, castShadows: true);
                            AddSimpleBoxCollider(gapGo, new Vector3(0f, 1.45f, 0f), new Vector3(gapW, 2.9f, 0.9f));
                            houseFootprints.Add(new PlacedFootprint(wallPos.x, wallPos.z, 2.6f));
                            placedBig.Add(new PlacedFootprint(wallPos.x, wallPos.z, 2.2f));

                            // Plant 1-2 tall date palms right behind the courtyard wall so fronds rise into the street!
                            Vector3 palmBehindA = wallPos + outDir * 3.4f - houseRight * 1.1f;
                            Vector3 palmBehindB = wallPos + outDir * 5.8f + houseRight * 1.5f;
                            courtyardPalmSpots.Add(palmBehindA);
                            if ((slotIdx & 1) == 0) courtyardPalmSpots.Add(palmBehindB);

                            housesInRow = 0;
                            gapCadence = 3 + ModHash(worldSeed + slotIdx * 17 + sideIdx * 13, 3); // 3, 4 or 5 houses
                            slotIdx++;
                            wpCursor += (gapW + 4.8f) / 3.0f;
                            continue;
                        }
                        housesInRow = 0;
                    }

                    // Pick varied 1-3 storey house module, ensuring adjacent neighbours differ in height & hue!
                    int variant = ModHash(worldSeed + sideIdx * 1009 + slotIdx * 43, specs.Length);
                    if (variant == prevVariant || specs[variant].Storeys == prevStoreys)
                        variant = (variant + 1 + (slotIdx % 3)) % specs.Length;
                    if (specs[variant].Storeys == prevStoreys)
                        variant = (variant + 2) % specs.Length;

                    int nextVariant = (variant + 1 + ((slotIdx + 1) % 3)) % specs.Length;
                    var spec = specs[variant];
                    var nextSpec = specs[nextVariant];

                    // Hand-made organic street setback (5.20..5.95 m sidewalk) leaves crisp room for market clusters
                    // right behind the lane wall, while stepping further back around open squares.
                    float jitterSetback = (SceneryNoise.Hash(worldSeed + slotIdx, sideIdx, 29) - 0.5f) * 0.72f;
                    float sidewalk = (inSquare ? 15.8f : 5.45f) + jitterSetback;
                    float centerDist = half + 2.0f + sidewalk + spec.Depth * 0.5f;

                    Vector3 pos = c + outDir * centerDist;
                    bool clear = HouseClearsTrackAndRiver(field, pos, houseRight, houseFwd,
                        spec.Width * 0.5f, spec.Depth * 0.5f, roadMargin, allowFarBank: false);

                    Vector3 cL = pos - houseRight * (spec.Width * 0.26f);
                    Vector3 cR = pos + houseRight * (spec.Width * 0.26f);
                    float lobeR = Mathf.Min(spec.Depth * 0.42f, spec.Width * 0.23f);

                    if (clear && HasSpace(houseFootprints, cL.x, cL.z, lobeR) && HasSpace(houseFootprints, cR.x, cR.z, lobeR))
                    {
                        pos.y = field.SampleVisualY(pos.x, pos.z);
                        Quaternion rot = Quaternion.LookRotation(houseFwd, Vector3.up);
                        var houseGo = PlaceSceneryMesh("BaghdadiHouse", shadowTr, RiversideMeshes.BaghdadiHouse(variant),
                            mat, pos, rot, Vector3.one, castShadows: true);
                        AddSimpleBoxCollider(houseGo, new Vector3(0f, spec.Height * 0.5f, 0f),
                            new Vector3(spec.Width, spec.Height, spec.Depth));

                        if (detailChunks != null)
                        {
                            detailChunks.AddDetailMesh("BaghdadiHouseDetail", detailChunks.ChunkForWaypoint(i0),
                                RiversideMeshes.BaghdadiHouseDetail(variant), mat, pos, rot, Vector3.one);
                        }

                        houseFootprints.Add(new PlacedFootprint(cL.x, cL.z, lobeR));
                        houseFootprints.Add(new PlacedFootprint(cR.x, cR.z, lobeR));
                        placedBig.Add(new PlacedFootprint(cL.x, cL.z, spec.Depth * 0.40f));
                        placedBig.Add(new PlacedFootprint(cR.x, cR.z, spec.Depth * 0.40f));

                        if (SceneryMeshBuilder.BakeSurfaces)
                        {
                            float frontH = (variant == 2) ? 7.6f : (variant == 7 ? 7.7f : spec.Height);
                            _realHouseAnchors.Add(new RealHouseAnchor
                            {
                                Pos = pos,
                                Fwd = houseFwd,
                                Right = houseRight,
                                Width = spec.Width,
                                Depth = spec.Depth,
                                FrontH = frontH,
                                ParapetH = 0.78f + (variant % 3) * 0.09f,
                                ParapetStyle = spec.ParapetStyle,
                                Storeys = spec.Storeys,
                                Variant = variant,
                                Waypoint = i0
                            });
                        }

                        prevVariant = variant;
                        prevStoreys = spec.Storeys;
                        if (!inSquare) housesInRow++;
                        slotIdx++;

                        float advanceM = spec.Width * 0.5f + nextSpec.Width * 0.5f + 0.28f;
                        wpCursor += advanceM / 3.0f;
                    }
                    else
                    {
                        slotIdx++;
                        wpCursor += 1.8f;
                    }
                }
            }

            // ---- B. Dense Continuous Infield Courtyard-House Quarters (solves "scattered boxes" from air!) ----
            // Pack multi-wing CourtyardBlock compounds on a tight ~27 m x 24.5 m urban quarter grid inside the
            // entire infield, leaving 2 lush central palm oasis courtyards and keeping open squares clear.
            Vector3 mid = field.TrackMid;
            Vector3 oasisA = mid + new Vector3( -5f, 0f, -6f);
            Vector3 oasisB = mid + new Vector3(-92f, 0f, 34f);

            for (int gx = -7; gx <= 7; gx++)
            {
                for (int gz = -4; gz <= 4; gz++)
                {
                    int hSeed = worldSeed + gx * 97 + gz * 311;
                    float px = mid.x + gx * 28.0f + (SceneryNoise.Hash(hSeed, 1, 5) - 0.5f) * 3.8f;
                    float pz = mid.z + gz * 25.5f + (SceneryNoise.Hash(hSeed, 2, 11) - 0.5f) * 3.4f;
                    if (pz < RiversideLayout.NearBankZ(px) + 20f) continue;

                    Vector3 p = new Vector3(px, 0f, pz);
                    // Preserve 2 central palm oasis courtyards so the aerial town has lush green hearts.
                    if (Vector2.Distance(new Vector2(px, pz), new Vector2(oasisA.x, oasisA.z)) < 19f) continue;
                    if (Vector2.Distance(new Vector2(px, pz), new Vector2(oasisB.x, oasisB.z)) < 18f) continue;

                    // Keep clear of the 3 open lane squares!
                    bool nearSquare = false;
                    for (int sq = 0; sq < openSquares.Count; sq++)
                        if (Vector2.Distance(new Vector2(px, pz), new Vector2(openSquares[sq].Center.x, openSquares[sq].Center.z)) < 18f)
                            nearSquare = true;
                    if (nearSquare) continue;

                    int bv = ModHash(hSeed + 19, blockSpecs.Length);
                    var bSpec = blockSpecs[bv];
                    float yaw = ModHash(hSeed + 7, 4) * 90f + (SceneryNoise.Hash(hSeed, 5, 29) - 0.5f) * 10f;
                    Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
                    Vector3 bRight = rot * Vector3.right;
                    Vector3 bFwd = rot * Vector3.forward;

                    bool clearRoad = HouseClearsTrackAndRiver(field, p, bRight, bFwd,
                        bSpec.Width * 0.5f, bSpec.Depth * 0.5f, half + 16.5f, allowFarBank: false);
                    float blockRadius = Mathf.Min(bSpec.Width, bSpec.Depth) * 0.45f;

                    if (clearRoad && HasSpace(blockFootprints, p.x, p.z, blockRadius) && HasSpace(houseFootprints, p.x, p.z, blockRadius * 0.72f))
                    {
                        p.y = field.SampleVisualY(p.x, p.z);
                        var go = PlaceSceneryMesh("BaghdadiHouse", shadowTr, RiversideMeshes.CourtyardBlock(bv),
                            mat, p, rot, Vector3.one, castShadows: true);
                        AddSimpleBoxCollider(go, new Vector3(0f, bSpec.MaxHeight * 0.45f, 0f),
                            new Vector3(bSpec.Width, bSpec.MaxHeight * 0.9f, bSpec.Depth));

                        if (detailChunks != null)
                        {
                            float sqrDist;
                            int ci = detailChunks.ChunkForPosition(p, out sqrDist);
                            if (sqrDist < 95f * 95f)
                                detailChunks.AddDetailMesh("CourtyardBlockDetail", ci, RiversideMeshes.CourtyardBlockDetail(bv),
                                    mat, p, rot, Vector3.one);
                        }

                        blockFootprints.Add(new PlacedFootprint(p.x, p.z, blockRadius));
                        placedBig.Add(new PlacedFootprint(p.x, p.z, blockRadius));

                        // Register the compound's inner courtyard center so palm trees rise straight out of it!
                        Vector3 innerCourt = p + rot * new Vector3(bSpec.InnerOffsetX, 0f, bSpec.InnerOffsetZ);
                        courtyardPalmSpots.Add(innerCourt);
                    }
                    else if (field.IsClearOfRoad(p, half + 17.5f) && field.IsClearOfShortcut(p, 7f)
                             && HasSpace(blockFootprints, p.x, p.z, 6.2f) && HasSpace(houseFootprints, p.x, p.z, 5.8f))
                    {
                        // Tuck a varied SimpleTownHouse terrace infill where a full CourtyardBlock meets curved street rows.
                        int sv = ModHash(hSeed + 41, 6);
                        p.y = field.SampleVisualY(p.x, p.z);
                        var go = PlaceSceneryMesh("BaghdadiHouse", shadowTr, RiversideMeshes.SimpleTownHouse(sv),
                            mat, p, rot, Vector3.one, castShadows: true);
                        AddSimpleBoxCollider(go, new Vector3(0f, 4.5f, 0f), new Vector3(11.5f, 9.0f, 9.0f));
                        if (detailChunks != null)
                        {
                            float sqrDist;
                            int ci = detailChunks.ChunkForPosition(p, out sqrDist);
                            if (sqrDist < 95f * 95f)
                                detailChunks.AddDetailMesh("SimpleTownHouseDetail", ci, RiversideMeshes.SimpleTownHouseDetail(sv),
                                    mat, p, rot, Vector3.one);
                        }
                        blockFootprints.Add(new PlacedFootprint(p.x, p.z, 6.2f));
                        placedBig.Add(new PlacedFootprint(p.x, p.z, 6.2f));
                    }
                }
            }

            // ---- C. Dense Outer Old-Town Fabric (courtyard blocks & terrace rows outside north/east/west lanes) ----
            int outerStep = Mathf.Max(10, n / 34);
            for (int i = 4; i < n; i += outerStep)
            {
                Vector3 c = centers[i];
                Vector3 fromMid = c - mid;
                fromMid.y = 0f;
                if (fromMid.sqrMagnitude < 1f) continue;
                Vector3 outDir = fromMid.normalized;
                Vector3 tangent = Vector3.Cross(Vector3.up, outDir).normalized;

                // Two staggered rings outside the street-facing row (28-36 m and 54-66 m out).
                for (int ring = 0; ring < 2; ring++)
                {
                    float dist = ring == 0 ? 31.5f : 58.0f;
                    Vector3 p = c + outDir * (half + dist) + tangent * ((ring == 1 ? 12f : 0f));
                    if (p.z < RiversideLayout.NearBankZ(p.x) + 18f) continue;

                    int bv = ModHash(worldSeed + i * 53 + ring * 19, blockSpecs.Length);
                    var bSpec = blockSpecs[bv];
                    Quaternion rot = Quaternion.LookRotation(-outDir, Vector3.up) * Quaternion.Euler(0f, (ring * 90f) + ((i % 3) - 1) * 6f, 0f);
                    Vector3 bRight = rot * Vector3.right;
                    Vector3 bFwd = rot * Vector3.forward;

                    if (ring == 0)
                    {
                        bool clearRoad = HouseClearsTrackAndRiver(field, p, bRight, bFwd,
                            bSpec.Width * 0.5f, bSpec.Depth * 0.5f, half + 18.0f, allowFarBank: false);
                        float blockRadius = Mathf.Min(bSpec.Width, bSpec.Depth) * 0.45f;

                        if (clearRoad && HasSpace(blockFootprints, p.x, p.z, blockRadius) && HasSpace(houseFootprints, p.x, p.z, blockRadius * 0.7f))
                        {
                            p.y = field.SampleVisualY(p.x, p.z);
                            var go = PlaceSceneryMesh("BaghdadiHouse", shadowTr, RiversideMeshes.CourtyardBlock(bv),
                                mat, p, rot, Vector3.one, castShadows: true);
                            AddSimpleBoxCollider(go, new Vector3(0f, bSpec.MaxHeight * 0.45f, 0f),
                                new Vector3(bSpec.Width, bSpec.MaxHeight * 0.9f, bSpec.Depth));
                            if (detailChunks != null)
                            {
                                detailChunks.AddDetailMesh("CourtyardBlockDetail", detailChunks.ChunkForWaypoint(i),
                                    RiversideMeshes.CourtyardBlockDetail(bv), mat, p, rot, Vector3.one);
                            }
                            blockFootprints.Add(new PlacedFootprint(p.x, p.z, blockRadius));
                            placedBig.Add(new PlacedFootprint(p.x, p.z, blockRadius));
                            courtyardPalmSpots.Add(p + rot * new Vector3(bSpec.InnerOffsetX, 0f, bSpec.InnerOffsetZ));
                        }
                    }
                    else if (field.IsClearOfRoad(p, half + 26f) && HasSpace(blockFootprints, p.x, p.z, 8.5f))
                    {
                        // Outer backdrop ring uses lean rooftop-detailed SimpleTownHouse blocks for skyline depth.
                        int sv = ModHash(worldSeed + i * 71, 6);
                        p.y = field.SampleVisualY(p.x, p.z);
                        var go = PlaceSceneryMesh("BaghdadiHouse", shadowTr, RiversideMeshes.SimpleTownHouse(sv),
                            mat, p, rot, Vector3.one * 1.15f, castShadows: false);
                        AddSimpleBoxCollider(go, new Vector3(0f, 4.5f, 0f), new Vector3(12f, 9f, 9.5f));
                        blockFootprints.Add(new PlacedFootprint(p.x, p.z, 8.5f));
                    }
                }
            }

            // ---- D. Dense Continuous Far Tigris Riverbank Settlement (courtyard blocks + waterfront terraces) ----
            int farIdx = 0;
            for (float fx = -210f; fx <= 310f; fx += 25.5f)
            {
                int fSeed = worldSeed + Mathf.RoundToInt(fx) * 19;
                float farBankZ = RiversideLayout.FarBankZ(fx);

                // Leave only rare narrow palm-grove breaks (~12%) so the far bank reads as continuous old Baghdad!
                if (SceneryNoise.Hash(fSeed, 7, 13) < 0.12f) { farIdx++; continue; }

                // Row 1: Continuous waterfront row of CourtyardBlocks facing north across the Tigris.
                int bv = ModHash(fSeed + farIdx * 7, blockSpecs.Length);
                var bSpec = blockSpecs[bv];
                float depthBack = 16.5f + SceneryNoise.Hash(fSeed, 8, 17) * 5.5f;
                Vector3 p = new Vector3(fx, 0f, farBankZ - depthBack);
                if (HasSpace(blockFootprints, p.x, p.z, 10.2f) && HasSpace(placedBig, p.x, p.z, 9.2f))
                {
                    p.y = field.SampleVisualY(p.x, p.z);
                    Quaternion rot = Quaternion.Euler(0f, (SceneryNoise.Hash(fSeed, 10, 31) - 0.5f) * 10f, 0f);
                    var go = PlaceSceneryMesh("BaghdadiHouse", shadowTr, RiversideMeshes.CourtyardBlock(bv),
                        mat, p, rot, Vector3.one, castShadows: true);
                    AddSimpleBoxCollider(go, new Vector3(0f, bSpec.MaxHeight * 0.45f, 0f),
                        new Vector3(bSpec.Width, bSpec.MaxHeight * 0.9f, bSpec.Depth));
                    blockFootprints.Add(new PlacedFootprint(p.x, p.z, 10.8f));
                    placedBig.Add(new PlacedFootprint(p.x, p.z, 10.5f));

                    // Second continuous staggered row behind the waterfront compounds for rich aerial depth.
                    Vector3 p2 = new Vector3(fx + 10.5f, 0f, farBankZ - depthBack - 25.0f);
                    p2.y = field.SampleVisualY(p2.x, p2.z);
                    int sv = ModHash(fSeed + 23, 6);
                    var go2 = PlaceSceneryMesh("BaghdadiHouse", shadowTr, RiversideMeshes.SimpleTownHouse(sv),
                        mat, p2, Quaternion.Euler(0f, (farIdx % 2 == 0 ? 0f : 180f), 0f),
                        Vector3.one * 1.15f, castShadows: false);
                    AddSimpleBoxCollider(go2, new Vector3(0f, 4.5f, 0f), new Vector3(12f, 9f, 9.5f));
                }

                // Waterfront companion SimpleTownHouse tucked slightly forward between courtyard compounds.
                if ((farIdx % 2) == 0)
                {
                    Vector3 pf = new Vector3(fx + 12.8f, 0f, farBankZ - 9.8f);
                    if (HasSpace(placedBig, pf.x, pf.z, 6.0f))
                    {
                        pf.y = field.SampleVisualY(pf.x, pf.z);
                        var goF = PlaceSceneryMesh("BaghdadiHouse", shadowTr, RiversideMeshes.SimpleTownHouse(ModHash(fSeed + 5, 6)),
                            mat, pf, Quaternion.identity, Vector3.one * 0.94f, castShadows: true);
                        AddSimpleBoxCollider(goF, new Vector3(0f, 4.2f, 0f), new Vector3(10.5f, 8.4f, 8.2f));
                        placedBig.Add(new PlacedFootprint(pf.x, pf.z, 5.8f));
                    }
                }
                farIdx++;
            }
        }

        // -----------------------------------------------------------------------------
        //  6. TIGRIS BOATS: WOVEN-REED GUFAS & SLIM WOODEN BALAM CANOES
        // -----------------------------------------------------------------------------

        static void PlaceRiverBoats(Transform shadowTr, Material mat,
                                    out Vector4[] gufaPosRadius, out Vector4[] balamPosYaw)
        {
            float waterY = RiversideLayout.RiverWaterY - 0.04f;

            Vector3[] gufas =
            {
                new Vector3(-72f, 0.22f, 2f),
                new Vector3(-24f, 0.34f, 0f),
                new Vector3( 28f, 0.16f, 3f),
                new Vector3( 54f, 0.14f, 0f), // prime foreground gufa near embankment (View 1!)
                new Vector3( 82f, 0.24f, 2f), // seated boatman clearly visible in View 1
                new Vector3(106f, 0.15f, 1f),
                new Vector3(124f, 0.44f, 3f), // drifting toward the arched bridge
                new Vector3(144f, 0.62f, 0f),
                new Vector3(168f, 0.22f, 2f),
                new Vector3(212f, 0.38f, 1f),
                new Vector3(252f, 0.28f, 3f)
            };

            gufaPosRadius = new Vector4[gufas.Length];
            for (int i = 0; i < gufas.Length; i++)
            {
                float gx = gufas[i].x;
                float frac = gufas[i].y;
                int variant = Mathf.RoundToInt(gufas[i].z);
                float nearZ = RiversideLayout.NearBankZ(gx) - 5.5f;
                float farZ = RiversideLayout.FarBankZ(gx) + 10.0f;
                float gz = Mathf.Lerp(nearZ, farZ, frac);
                float sc = 0.95f + (i % 3) * 0.08f;

                PlaceSceneryMesh("GufaBoat", shadowTr, RiversideMeshes.GufaBoat(variant), mat,
                    new Vector3(gx, waterY, gz),
                    Quaternion.Euler(0f, (i * 53f + 22f) % 360f, 0f),
                    Vector3.one * sc, castShadows: true);

                float baseR = (variant % 2 == 0) ? 1.55f : 1.32f;
                gufaPosRadius[i] = new Vector4(gx, waterY, gz, baseR * sc);
            }

            Vector3[] balams =
            {
                new Vector3(-42f, 0.42f, 1f),
                new Vector3( 68f, 0.30f, 1f), // hero balam gliding along foreground river (View 1!)
                new Vector3(118f, 0.26f, 0f), // heading smoothly toward the arched bridge
                new Vector3(186f, 0.48f, 0f),
                new Vector3(238f, 0.40f, 1f)
            };

            balamPosYaw = new Vector4[balams.Length];
            for (int i = 0; i < balams.Length; i++)
            {
                float bx = balams[i].x;
                float frac = balams[i].y;
                int variant = Mathf.RoundToInt(balams[i].z);
                float nearZ = RiversideLayout.NearBankZ(bx) - 8.0f;
                float farZ = RiversideLayout.FarBankZ(bx) + 12.0f;
                float bz = Mathf.Lerp(nearZ, farZ, frac);
                float yaw = (i % 2 == 0 ? 82f : -96f) + (i - 2) * 5f;

                PlaceSceneryMesh("BalamCanoe", shadowTr, RiversideMeshes.BalamCanoe(variant), mat,
                    new Vector3(bx, waterY, bz),
                    Quaternion.Euler(0f, yaw, 0f),
                    Vector3.one, castShadows: true);

                balamPosYaw[i] = new Vector4(bx, waterY, bz, yaw);
            }
        }

        // -----------------------------------------------------------------------------
        //  7. MARKET & STREET LIFE CLUSTERS RIGHT BEHIND LANE WALLS (clearly visible!)
        // -----------------------------------------------------------------------------

        static void PlaceMarketAndStreetLife(Transform shadowTr, Transform detailTr, RealDetailChunks detailChunks, Material mat,
                                             float half, List<Vector3> centers, List<Vector3> rights,
                                             TrackField field, List<PlacedFootprint> placedBig,
                                             List<OpenSquareSpot> openSquares, int worldSeed)
        {
            int n = centers.Count;
            float clearMargin = half + 2.55f;

            // ---- A. Hero bazaar clusters along the ENTIRE north embankment (Views 1 & 2!) ----
            int[] embankmentClusterWps = { 17, 30, 44, 62, 76 };
            int clusterCounter = 0;
            for (int e = 0; e < embankmentClusterWps.Length; e++)
            {
                int wp = embankmentClusterWps[e] % n;
                if (TryPlaceMarketClusterAtWaypoint(shadowTr, detailTr, detailChunks, mat, half, clearMargin,
                    centers, rights, field, placedBig, wp, sideSign: -1, clusterCounter))
                {
                    clusterCounter++;
                }
            }

            // ---- B. Guaranteed inland lane market clusters every ~60 m (every 20 waypoints!) ----
            // Alternates left & right sides, and adds paired accents on the opposite side so every
            // 60-75 m of inland driving frames striped awnings, fruit piles, samovar tea stalls,
            // carts, stacked crates, hanging lanterns and potted plants right behind the lane walls!
            int primarySide = -1;
            for (int i = 92; i < n - 8; i += 20)
            {
                if (RiversideLayout.IsEmbankmentZone(centers[i].x, centers[i].z)) continue;

                // Try exact waypoint, then ±2 waypoints if a tight curve or courtyard gate sits there.
                bool placed = false;
                int[] offsets = { 0, 2, -2, 4 };
                for (int o = 0; o < offsets.Length && !placed; o++)
                {
                    int wp = (i + offsets[o] + n) % n;
                    placed = TryPlaceMarketClusterAtWaypoint(shadowTr, detailTr, detailChunks, mat, half, clearMargin,
                        centers, rights, field, placedBig, wp, primarySide, clusterCounter);
                }

                // Also drop a companion stall or cart on the opposite side slightly staggered (+7 wp)
                // so both sides of View 3 and every inland lane feel genuinely alive!
                int oppWp = (i + 7) % n;
                if (!RiversideLayout.IsEmbankmentZone(centers[oppWp].x, centers[oppWp].z))
                {
                    TryPlaceSecondaryRoadsideVignette(shadowTr, detailTr, detailChunks, mat, half, clearMargin,
                        centers, rights, field, placedBig, oppWp, -primarySide, clusterCounter);
                }

                if (placed) clusterCounter++;
                primarySide = -primarySide;
            }

            // ---- C. Open-Square Bazaar Plazas (rich grouped tea stall + fruit stall + cart + plants!) ----
            for (int sq = 0; sq < openSquares.Count; sq++)
            {
                var spot = openSquares[sq];
                Vector3 p = spot.Center;
                Quaternion rot = Quaternion.LookRotation(spot.FaceRoad, Vector3.up);
                if (!field.IsClearOfRoad(p, clearMargin + 1.5f)) continue;

                float sqDist;
                int sqChunk = detailChunks != null ? detailChunks.ChunkForPosition(p, out sqDist) : 0;

                p.y = field.SampleVisualY(p.x, p.z);
                if (HasSpace(placedBig, p.x, p.z, 1.8f))
                {
                    var teaGo = PlaceSceneryMesh("MarketStall", shadowTr, RiversideMeshes.TeaStall(sq & 1),
                        mat, p, rot, Vector3.one, castShadows: true);
                    AddSimpleBoxCollider(teaGo, new Vector3(0f, 1.50f, -0.30f), new Vector3(4.3f, 3.0f, 2.5f));
                    if (detailChunks != null)
                        detailChunks.AddDetailMesh("TeaStallDetail", sqChunk, RiversideMeshes.TeaStallDetail(sq & 1),
                            mat, p, rot, Vector3.one);
                    placedBig.Add(new PlacedFootprint(p.x, p.z, 2.4f));
                }

                Vector3 stallPos = p + spot.Along * 5.2f - spot.FaceRoad * 1.2f;
                if (field.IsClearOfRoad(stallPos, clearMargin + 1.2f) && HasSpace(placedBig, stallPos.x, stallPos.z, 1.8f))
                {
                    stallPos.y = field.SampleVisualY(stallPos.x, stallPos.z);
                    Quaternion stRot = rot * Quaternion.Euler(0f, -14f, 0f);
                    var stGo = PlaceSceneryMesh("MarketStall", shadowTr, RiversideMeshes.MarketStall((sq + 1) % 3),
                        mat, stallPos, stRot, Vector3.one, castShadows: true);
                    AddSimpleBoxCollider(stGo, new Vector3(0f, 1.55f, 0f), new Vector3(4.0f, 3.1f, 2.1f));
                    if (detailChunks != null)
                        detailChunks.AddDetailMesh("MarketStallDetail", sqChunk, RiversideMeshes.MarketStallDetail((sq + 1) % 3),
                            mat, stallPos, stRot, Vector3.one);
                    placedBig.Add(new PlacedFootprint(stallPos.x, stallPos.z, 2.2f));
                }

                Vector3 cartPos = p - spot.Along * 4.8f + spot.FaceRoad * 0.6f;
                if (field.IsClearOfRoad(cartPos, clearMargin + 1.0f) && HasSpace(placedBig, cartPos.x, cartPos.z, 1.5f))
                {
                    cartPos.y = field.SampleVisualY(cartPos.x, cartPos.z);
                    Quaternion cartRot = rot * Quaternion.Euler(0f, 65f, 0f);
                    var cartGo = PlaceSceneryMesh("Cart", shadowTr, RiversideMeshes.WoodenCart(sq & 1),
                        mat, cartPos, cartRot, Vector3.one, castShadows: true);
                    AddSimpleBoxCollider(cartGo, new Vector3(0f, 0.78f, 0f), new Vector3(1.8f, 1.56f, 2.4f));
                    if (detailChunks != null)
                        detailChunks.AddDetailMesh("WoodenCartDetail", sqChunk, RiversideMeshes.WoodenCartDetail(sq & 1),
                            mat, cartPos, cartRot, Vector3.one);
                    placedBig.Add(new PlacedFootprint(cartPos.x, cartPos.z, 1.7f));
                }

                Vector3 potPos = p - spot.Along * 2.6f + spot.FaceRoad * 1.6f;
                if (field.IsClearOfRoad(potPos, clearMargin + 0.6f))
                {
                    potPos.y = field.SampleVisualY(potPos.x, potPos.z);
                    if (detailChunks != null)
                        detailChunks.AddDetailMesh("PottedPlants", sqChunk, RiversideMeshes.PottedPlantCluster(sq & 1),
                            mat, potPos, rot, Vector3.one);
                    else
                        PlaceSceneryMesh("PottedPlants", detailTr, RiversideMeshes.PottedPlantCluster(sq & 1),
                            mat, potPos, rot, Vector3.one, castShadows: false);
                }
            }

            // ---- D. Old wrought-iron street lamps along the embankment & inland lanes ----
            // Placed after market clusters so lamps tuck gracefully between bazaar vignettes without blocking them.
            // In real mode street lamps cast no shadows (thin lamp posts are small non-shadow fixtures).
            bool real = SceneryMeshBuilder.BakeSurfaces;
            for (int i = 6; i < n; i += 14)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    bool embRight = (side > 0) && RiversideLayout.IsEmbankmentZone(centers[i].x, centers[i].z);
                    if (!embRight && ((i / 14 + (side > 0 ? 1 : 0)) % 2 != 0)) continue;

                    Vector3 outDir = rights[i] * side;
                    Vector3 p = centers[i] + outDir * (half + 2.88f);
                    if (!field.IsClearOfRoad(p, half + 2.50f)) continue;
                    if (!HasSpace(placedBig, p.x, p.z, 1.25f)) continue;

                    p.y = embRight ? -0.06f : field.SampleVisualY(p.x, p.z);
                    Quaternion rot = Quaternion.LookRotation(-outDir, Vector3.up);
                    int lampVar = (i / 14) & 1;
                    var lampGo = PlaceSceneryMesh("Bollard", real ? detailTr : shadowTr, RiversideMeshes.StreetLamp(lampVar),
                        mat, p, rot, Vector3.one, castShadows: !real);
                    AddSimpleBoxCollider(lampGo, new Vector3(0f, 2.2f, 0f), new Vector3(0.32f, 4.4f, 0.32f));
                    placedBig.Add(new PlacedFootprint(p.x, p.z, 0.9f));
                }
            }

            // ---- E. High overhead hanging lantern garlands spanning the inland old-town lanes ----
            // In real mode, PlaceRealTownExtraLife builds all overhead crossings (strictly <= 6 on the whole lap).
            if (!SceneryMeshBuilder.BakeSurfaces)
            {
                for (int i = 96; i < n - 24; i += 32)
                {
                    Vector3 c = centers[i];
                    if (RiversideLayout.IsEmbankmentZone(c.x, c.z)) continue;
                    Vector3 fwd = centers[(i + 1) % n] - c;
                    fwd.y = 0f;
                    if (fwd.sqrMagnitude < 0.001f) continue;
                    Quaternion rot = Quaternion.LookRotation(fwd.normalized, Vector3.up);
                    PlaceSceneryMesh("LanternGarland", detailTr, RiversideMeshes.HangingLanterns(1),
                        mat, c, rot, Vector3.one, castShadows: false);
                }
            }
        }

        static bool TryPlaceMarketClusterAtWaypoint(Transform shadowTr, Transform detailTr, RealDetailChunks detailChunks, Material mat,
                                                    float half, float clearMargin,
                                                    List<Vector3> centers, List<Vector3> rights,
                                                    TrackField field, List<PlacedFootprint> placedBig,
                                                    int wp, int sideSign, int clusterIdx)
        {
            Vector3 outDir = rights[wp] * sideSign;
            Vector3 faceRoad = -outDir;
            faceRoad.y = 0f;
            if (faceRoad.sqrMagnitude < 0.001f) faceRoad = Vector3.forward;
            faceRoad.Normalize();
            Vector3 along = Vector3.Cross(Vector3.up, faceRoad).normalized;
            Quaternion rot = Quaternion.LookRotation(faceRoad, Vector3.up);

            // Tuck right behind the low lane wall (half + 3.92 m) so awnings, fruit pyramids & samovar show clearly!
            bool leadWithTea = (clusterIdx % 3 == 1);
            float mainSetback = leadWithTea ? 4.08f : 3.90f;
            Vector3 pMain = centers[wp] + outDir * (half + mainSetback);

            if (!field.IsClearOfRoad(pMain, clearMargin + 1.05f)) return false;
            if (!field.IsClearOfRoad(pMain - along * 2.0f, clearMargin + 0.85f)) return false;
            if (!field.IsClearOfRoad(pMain + along * 2.0f, clearMargin + 0.85f)) return false;
            if (pMain.z < RiversideLayout.NearBankZ(pMain.x) + 2.6f) return false;
            if (!HasSpace(placedBig, pMain.x, pMain.z, 1.55f)) return false;

            int ci = detailChunks != null ? detailChunks.ChunkForWaypoint(wp) : 0;
            pMain.y = field.SampleVisualY(pMain.x, pMain.z);

            // 1. Primary stall (striped fruit market stall OR tea stall with brass samovar & low stools).
            if (leadWithTea)
            {
                var teaGo = PlaceSceneryMesh("MarketStall", shadowTr, RiversideMeshes.TeaStall(clusterIdx & 1),
                    mat, pMain, rot, Vector3.one, castShadows: true);
                AddSimpleBoxCollider(teaGo, new Vector3(0f, 1.50f, -0.30f), new Vector3(4.3f, 3.0f, 2.5f));
                if (detailChunks != null)
                    detailChunks.AddDetailMesh("TeaStallDetail", ci, RiversideMeshes.TeaStallDetail(clusterIdx & 1),
                        mat, pMain, rot, Vector3.one);
                placedBig.Add(new PlacedFootprint(pMain.x, pMain.z, 2.25f));
            }
            else
            {
                var stallGo = PlaceSceneryMesh("MarketStall", shadowTr, RiversideMeshes.MarketStall(clusterIdx % 3),
                    mat, pMain, rot, Vector3.one, castShadows: true);
                AddSimpleBoxCollider(stallGo, new Vector3(0f, 1.55f, 0f), new Vector3(4.0f, 3.1f, 2.1f));
                if (detailChunks != null)
                    detailChunks.AddDetailMesh("MarketStallDetail", ci, RiversideMeshes.MarketStallDetail(clusterIdx % 3),
                        mat, pMain, rot, Vector3.one);
                placedBig.Add(new PlacedFootprint(pMain.x, pMain.z, 2.10f));
            }

            // 2. Companion prop right beside it (+4.6 m along wall): second stall, parked wooden cart, or draped carpet bench!
            Vector3 pComp = pMain + along * 4.65f;
            if (field.IsClearOfRoad(pComp, clearMargin + 0.95f)
                && pComp.z > RiversideLayout.NearBankZ(pComp.x) + 2.6f
                && HasSpace(placedBig, pComp.x, pComp.z, 1.50f))
            {
                pComp.y = field.SampleVisualY(pComp.x, pComp.z);
                int compKind = clusterIdx % 3;
                if (leadWithTea || compKind == 0)
                {
                    // Paired fruit stall beside tea stall, or parked wooden market cart!
                    if (leadWithTea)
                    {
                        var st2 = PlaceSceneryMesh("MarketStall", shadowTr, RiversideMeshes.MarketStall((clusterIdx + 1) % 3),
                            mat, pComp, rot, Vector3.one, castShadows: true);
                        AddSimpleBoxCollider(st2, new Vector3(0f, 1.55f, 0f), new Vector3(4.0f, 3.1f, 2.1f));
                        if (detailChunks != null)
                            detailChunks.AddDetailMesh("MarketStallDetail", ci, RiversideMeshes.MarketStallDetail((clusterIdx + 1) % 3),
                                mat, pComp, rot, Vector3.one);
                        placedBig.Add(new PlacedFootprint(pComp.x, pComp.z, 2.05f));
                    }
                    else
                    {
                        Quaternion cartRot = rot * Quaternion.Euler(0f, (sideSign > 0 ? 78f : -78f), 0f);
                        var cartGo = PlaceSceneryMesh("Cart", shadowTr, RiversideMeshes.WoodenCart(clusterIdx & 1),
                            mat, pComp, cartRot, Vector3.one, castShadows: true);
                        AddSimpleBoxCollider(cartGo, new Vector3(0f, 0.78f, 0f), new Vector3(1.8f, 1.56f, 2.4f));
                        if (detailChunks != null)
                            detailChunks.AddDetailMesh("WoodenCartDetail", ci, RiversideMeshes.WoodenCartDetail(clusterIdx & 1),
                                mat, pComp, cartRot, Vector3.one);
                        placedBig.Add(new PlacedFootprint(pComp.x, pComp.z, 1.75f));
                    }
                }
                else if (compKind == 1)
                {
                    // Tea stall with samovar paired right beside fruit stall!
                    Vector3 teaPos = pComp + outDir * 0.15f;
                    var tea2 = PlaceSceneryMesh("MarketStall", shadowTr, RiversideMeshes.TeaStall(clusterIdx & 1),
                        mat, teaPos, rot, Vector3.one, castShadows: true);
                    AddSimpleBoxCollider(tea2, new Vector3(0f, 1.50f, -0.30f), new Vector3(4.3f, 3.0f, 2.5f));
                    if (detailChunks != null)
                        detailChunks.AddDetailMesh("TeaStallDetail", ci, RiversideMeshes.TeaStallDetail(clusterIdx & 1),
                            mat, teaPos, rot, Vector3.one);
                    placedBig.Add(new PlacedFootprint(pComp.x, pComp.z, 2.20f));
                }
                else
                {
                    // Low draped bazaar carpet bench (carpets draped down with fringe + rolled rugs).
                    Quaternion rugRot = rot * Quaternion.Euler(0f, Random.Range(-8f, 8f), 0f);
                    var rugGo = PlaceSceneryMesh("MarketStall", shadowTr, RiversideMeshes.CarpetRack(clusterIdx & 1),
                        mat, pComp, rugRot, Vector3.one, castShadows: true);
                    AddSimpleBoxCollider(rugGo, new Vector3(0f, 0.75f, 0f), new Vector3(3.2f, 1.5f, 1.3f));
                    if (detailChunks != null)
                        detailChunks.AddDetailMesh("CarpetRackDetail", ci, RiversideMeshes.CarpetRackDetail(clusterIdx & 1),
                            mat, pComp, rugRot, Vector3.one);
                    placedBig.Add(new PlacedFootprint(pComp.x, pComp.z, 1.85f));
                }
            }

            // 3. Tall stacked fruit crates, spice sacks, clay jar & potted plant right on the other flank (-3.4 m)!
            Vector3 pCrate = pMain - along * 3.45f - outDir * 0.18f;
            if (field.IsClearOfRoad(pCrate, clearMargin + 0.65f) && pCrate.z > RiversideLayout.NearBankZ(pCrate.x) + 2.2f)
            {
                pCrate.y = field.SampleVisualY(pCrate.x, pCrate.z);
                Quaternion crateRot = rot * Quaternion.Euler(0f, Random.Range(-10f, 10f), 0f);
                if (detailChunks != null)
                    detailChunks.AddDetailMesh("FruitCrates", ci, RiversideMeshes.FruitCrateCluster(clusterIdx % 3),
                        mat, pCrate, crateRot, Vector3.one);
                else
                    PlaceSceneryMesh("FruitCrates", detailTr, RiversideMeshes.FruitCrateCluster(clusterIdx % 3),
                        mat, pCrate, crateRot, Vector3.one, castShadows: false);
            }

            // 4. Hanging brass lantern post & potted plants accenting the cluster!
            Vector3 pLantern = pMain + along * 2.45f - outDir * 0.35f;
            if (field.IsClearOfRoad(pLantern, clearMargin + 0.55f) && pLantern.z > RiversideLayout.NearBankZ(pLantern.x) + 2.2f)
            {
                pLantern.y = field.SampleVisualY(pLantern.x, pLantern.z);
                if (detailChunks != null)
                    detailChunks.AddDetailMesh("HangingLantern", ci, RiversideMeshes.HangingLanterns(0),
                        mat, pLantern, rot, Vector3.one);
                else
                    PlaceSceneryMesh("HangingLantern", detailTr, RiversideMeshes.HangingLanterns(0),
                        mat, pLantern, rot, Vector3.one, castShadows: false);
            }

            return true;
        }

        static void TryPlaceSecondaryRoadsideVignette(Transform shadowTr, Transform detailTr, RealDetailChunks detailChunks, Material mat,
                                                      float half, float clearMargin,
                                                      List<Vector3> centers, List<Vector3> rights,
                                                      TrackField field, List<PlacedFootprint> placedBig,
                                                      int wp, int sideSign, int idx)
        {
            Vector3 outDir = rights[wp] * sideSign;
            Vector3 faceRoad = -outDir;
            faceRoad.y = 0f;
            if (faceRoad.sqrMagnitude < 0.001f) faceRoad = Vector3.forward;
            faceRoad.Normalize();
            Vector3 along = Vector3.Cross(Vector3.up, faceRoad).normalized;
            Quaternion rot = Quaternion.LookRotation(faceRoad, Vector3.up);

            Vector3 p = centers[wp] + outDir * (half + 3.85f);
            if (!field.IsClearOfRoad(p, clearMargin + 0.95f)) return;
            if (p.z < RiversideLayout.NearBankZ(p.x) + 2.6f) return;
            if (!HasSpace(placedBig, p.x, p.z, 1.45f)) return;

            int ci = detailChunks != null ? detailChunks.ChunkForWaypoint(wp) : 0;
            p.y = field.SampleVisualY(p.x, p.z);
            if ((idx & 1) == 0)
            {
                Quaternion cartRot = rot * Quaternion.Euler(0f, (sideSign > 0 ? -74f : 74f), 0f);
                var cartGo = PlaceSceneryMesh("Cart", shadowTr, RiversideMeshes.WoodenCart(idx & 1),
                    mat, p, cartRot, Vector3.one, castShadows: true);
                AddSimpleBoxCollider(cartGo, new Vector3(0f, 0.78f, 0f), new Vector3(1.8f, 1.56f, 2.4f));
                if (detailChunks != null)
                    detailChunks.AddDetailMesh("WoodenCartDetail", ci, RiversideMeshes.WoodenCartDetail(idx & 1),
                        mat, p, cartRot, Vector3.one);
                placedBig.Add(new PlacedFootprint(p.x, p.z, 1.75f));
            }
            else
            {
                var stGo = PlaceSceneryMesh("MarketStall", shadowTr, RiversideMeshes.MarketStall(idx % 3),
                    mat, p, rot, Vector3.one, castShadows: true);
                AddSimpleBoxCollider(stGo, new Vector3(0f, 1.55f, 0f), new Vector3(4.0f, 3.1f, 2.1f));
                if (detailChunks != null)
                    detailChunks.AddDetailMesh("MarketStallDetail", ci, RiversideMeshes.MarketStallDetail(idx % 3),
                        mat, p, rot, Vector3.one);
                placedBig.Add(new PlacedFootprint(p.x, p.z, 2.05f));
            }

            Vector3 pp = p + along * 2.95f - outDir * 0.25f;
            if (field.IsClearOfRoad(pp, clearMargin + 0.6f) && pp.z > RiversideLayout.NearBankZ(pp.x) + 2.2f)
            {
                pp.y = field.SampleVisualY(pp.x, pp.z);
                if (detailChunks != null)
                    detailChunks.AddDetailMesh("PottedPlants", ci, RiversideMeshes.PottedPlantCluster(idx & 1),
                        mat, pp, rot, Vector3.one);
                else
                    PlaceSceneryMesh("PottedPlants", detailTr, RiversideMeshes.PottedPlantCluster(idx & 1),
                        mat, pp, rot, Vector3.one, castShadows: false);
            }
        }

        // -----------------------------------------------------------------------------
        //  8. DATE PALM GROVES (embankment, courtyard walls, inner courtyards, oasis & far bank)
        // -----------------------------------------------------------------------------

        static void PlaceRiversidePalm(Transform parentTr, RiversidePalmLodController palmLod, Material mat,
                                       Vector3 pos, float yawDeg, float scale,
                                       int variant, bool nearLod, bool castShadows)
        {
            bool real = SceneryMeshBuilder.BakeSurfaces;
            if (!real)
            {
                var palmGo = PlaceSceneryMesh("Trunk", parentTr, RiversideMeshes.DatePalm(variant), mat, pos,
                    Quaternion.Euler(0f, yawDeg, 0f), Vector3.one * scale, castShadows);
                AddSimpleCapsuleCollider(palmGo, new Vector3(0f, 3.2f, 0f), 0.34f, 6.4f);
                return;
            }

            if (!nearLod || palmLod == null)
            {
                // Distant / background palm: always far mesh (<= 700 tris) for both visual and shadow.
                var farGo = PlaceSceneryMesh("Trunk", parentTr, RiversideMeshes.DatePalmFar(variant), mat, pos,
                    Quaternion.Euler(0f, yawDeg, 0f), Vector3.one * scale, castShadows);
                farGo.isStatic = false;
                AddSimpleCapsuleCollider(farGo, new Vector3(0f, 3.2f, 0f), 0.34f, 6.4f);
                return;
            }

            // Real near palm: distance-checked switch at exact 55 m (immune to QualitySettings.lodBias / FOV)
            // between detailed near mesh and finer far mesh (both castShadows: false), plus a dedicated
            // ShadowsOnly far-mesh child so ALL palm shadows come strictly from the far mesh.
            var rootGo = new GameObject("Trunk");
            rootGo.transform.SetParent(parentTr, false);
            rootGo.transform.localPosition = pos;
            rootGo.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
            rootGo.transform.localScale = Vector3.one * scale;
            rootGo.isStatic = false;
            AddSimpleCapsuleCollider(rootGo, new Vector3(0f, 3.2f, 0f), 0.34f, 6.4f);

            Mesh nearMesh = RiversideMeshes.DatePalm(variant);
            Mesh farMesh = RiversideMeshes.DatePalmFar(variant);

            var nearGo = PlaceSceneryMesh("PalmNear", rootGo.transform, nearMesh, mat,
                Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
            nearGo.isStatic = false;
            var farLodGo = PlaceSceneryMesh("PalmFar", rootGo.transform, farMesh, mat,
                Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
            farLodGo.isStatic = false;

            var nearMr = nearGo.GetComponent<MeshRenderer>();
            var farMr = farLodGo.GetComponent<MeshRenderer>();
            palmLod.Register(rootGo.transform.position + Vector3.up * 4.5f, nearMr, farMr);

            if (castShadows && !LightWorldHelper.IsLight)
            {
                var shdGo = PlaceSceneryMesh("PalmShadow", rootGo.transform, farMesh, mat,
                    Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
                shdGo.isStatic = false;
                var shdMr = shdGo.GetComponent<MeshRenderer>();
                if (shdMr != null)
                {
                    shdMr.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                    shdMr.receiveShadows = false;
                }
            }
        }

        static void PlaceDatePalmGroves(Transform shadowTr, RiversidePalmLodController palmLod, Material mat, float half,
                                        TrackField field, List<PlacedFootprint> placedBig,
                                        List<Vector3> courtyardPalmSpots, List<OpenSquareSpot> openSquares,
                                        int worldSeed)
        {
            // ---- A. River embankment date palm groups (2-3 palms each along the quay, framing bridge) ----
            float[] embGroupXs = { -102f, -66f, -20f, 32f, 70f, 110f, 162f, 206f };
            for (int g = 0; g < embGroupXs.Length; g++)
            {
                float gx = embGroupXs[g];
                int count = (g == 3 || g == 4 || g == 5) ? 3 : 2;
                for (int k = 0; k < count; k++)
                {
                    float px = gx + (k - (count - 1) * 0.5f) * 5.8f + Random.Range(-0.8f, 0.8f);
                    float nearZ = RiversideLayout.NearBankZ(px);
                    float pz = nearZ + 1.05f + (k % 2) * 0.45f;
                    float py = Mathf.Clamp(field.SampleVisualY(px, pz), -0.35f, -0.06f);
                    Vector3 p = new Vector3(px, py, pz);

                    if (!field.IsClearOfRoad(p, half + 2.85f)) continue;
                    if (!HasSpace(placedBig, p.x, p.z, 1.5f)) continue;
                    if (!LightWorldHelper.KeepTreeOnLight()) continue;

                    int variant = (g + k) & 3;
                    float sc = 0.88f + Random.Range(0f, 0.24f);
                    float yaw = Random.Range(0f, 360f);
                    PlaceRiversidePalm(shadowTr, palmLod, mat, p, yaw, sc, variant, nearLod: true, castShadows: true);
                    placedBig.Add(new PlacedFootprint(p.x, p.z, 1.4f));
                }
            }

            // ---- B. Courtyard palms: rising behind every courtyard wall gap AND inside CourtyardBlock courtyards! ----
            var palmSpotsUsed = new List<PlacedFootprint>(160);
            int maxCourtPalms = 44;
            int courtPlaced = 0;
            for (int s = 0; s < courtyardPalmSpots.Count && courtPlaced < maxCourtPalms; s++)
            {
                Vector3 anchor = courtyardPalmSpots[s];
                // Place 1-2 palms per courtyard spot (note: courtyard spots lie inside CourtyardBlock's
                // open inner courtyard, so check against road/river & other palms rather than blockFootprint!).
                int count = (s < 24 || (s % 3 == 0)) ? 2 : 1;
                for (int k = 0; k < count && courtPlaced < maxCourtPalms; k++)
                {
                    Vector2 off = k == 0 ? Vector2.zero : new Vector2(Mathf.Cos(s * 2.1f) * 2.5f, Mathf.Sin(s * 2.1f) * 2.5f);
                    Vector3 p = anchor + new Vector3(off.x, 0f, off.y);
                    if (p.z < RiversideLayout.NearBankZ(p.x) + 3.0f) continue;
                    if (!field.IsClearOfRoad(p, half + 5.8f)) continue;
                    if (!field.IsClearOfShortcut(p, 5.5f)) continue;
                    if (!HasSpace(palmSpotsUsed, p.x, p.z, 2.2f)) continue;
                    if (!LightWorldHelper.KeepTreeOnLight()) continue;

                    p.y = field.SampleVisualY(p.x, p.z);
                    float sc = Random.Range(0.88f, 1.22f);
                    float yaw = Random.Range(0f, 360f);
                    // Every roadside courtyard & inner-courtyard palm within 32 m of the road gets the 55 m near/far LOD!
                    bool nearRoad = !field.IsClearOfRoad(p, half + 32f);
                    PlaceRiversidePalm(shadowTr, palmLod, mat, p, yaw, sc, (s + k) & 3, nearLod: nearRoad, castShadows: true);
                    palmSpotsUsed.Add(new PlacedFootprint(p.x, p.z, 2.1f));
                    courtPlaced++;
                }
            }

            // ---- C. Central infield oasis palm groves & open-square shade palms ----
            Vector3 mid = field.TrackMid;
            Vector3[] oasisCenters =
            {
                mid + new Vector3( -5f, 0f, -6f),
                mid + new Vector3(-92f, 0f, 34f)
            };
            for (int cIdx = 0; cIdx < oasisCenters.Length; cIdx++)
            {
                Vector3 anchor = oasisCenters[cIdx];
                for (int k = 0; k < 5; k++)
                {
                    float ang = (k / 5f) * (Mathf.PI * 2f) + cIdx * 0.8f;
                    float rad = k == 0 ? 1.5f : Random.Range(4.8f, 10.5f);
                    Vector3 p = anchor + new Vector3(Mathf.Cos(ang) * rad, 0f, Mathf.Sin(ang) * rad);
                    if (!field.IsClearOfRoad(p, half + 6f) || !HasSpace(palmSpotsUsed, p.x, p.z, 2.2f)) continue;

                    p.y = field.SampleVisualY(p.x, p.z);
                    float sc = Random.Range(0.95f, 1.26f);
                    float yaw = Random.Range(0f, 360f);
                    PlaceRiversidePalm(shadowTr, palmLod, mat, p, yaw, sc, (cIdx + k) & 3, nearLod: false, castShadows: true);
                    palmSpotsUsed.Add(new PlacedFootprint(p.x, p.z, 2.2f));
                }
            }

            for (int sq = 0; sq < openSquares.Count; sq++)
            {
                var spot = openSquares[sq];
                for (int k = -1; k <= 1; k += 2)
                {
                    Vector3 p = spot.Center + spot.Along * (k * 6.8f) - spot.FaceRoad * 4.2f;
                    if (!field.IsClearOfRoad(p, half + 5.5f) || !HasSpace(placedBig, p.x, p.z, 2.0f)) continue;
                    p.y = field.SampleVisualY(p.x, p.z);
                    float yaw = Random.Range(0f, 360f);
                    PlaceRiversidePalm(shadowTr, palmLod, mat, p, yaw, 1.08f, (sq + k + 4) & 3, nearLod: true, castShadows: true);
                    placedBig.Add(new PlacedFootprint(p.x, p.z, 1.8f));
                }
            }

            // ---- D. Lush far-bank date palm ribbon along the Tigris water's edge ----
            for (float fx = -190f; fx <= 295f; fx += 38f)
            {
                int count = (ModHash(worldSeed + Mathf.RoundToInt(fx), 2) == 0) ? 3 : 2;
                for (int k = 0; k < count; k++)
                {
                    float px = fx + (k - 1) * 4.8f;
                    float farZ = RiversideLayout.FarBankZ(px);
                    Vector3 p = new Vector3(px, 0f, farZ - 4.0f - (k % 2) * 3.0f);
                    if (!HasSpace(placedBig, p.x, p.z, 2.0f)) continue;
                    if (!LightWorldHelper.KeepTreeOnLight()) continue;

                    p.y = field.SampleVisualY(p.x, p.z);
                    float sc = Random.Range(0.92f, 1.24f);
                    float yaw = Random.Range(0f, 360f);
                    PlaceRiversidePalm(shadowTr, palmLod, mat, p, yaw, sc, (k + Mathf.Abs(Mathf.RoundToInt(fx))) & 3, nearLod: false, castShadows: false);
                    placedBig.Add(new PlacedFootprint(p.x, p.z, 1.8f));
                }
            }
        }

        // -----------------------------------------------------------------------------
        //  8B. REAL-TOWN EXTRA LIFE (<= 6 thick sagging overhead cables with cloths/lamps,
        //      woven parapet rugs & faded laundry, wall-foot clutter, organic dust heaps,
        //      scattered stones & dry weeds at kerb/wall joins — static, no colliders)
        // -----------------------------------------------------------------------------

        static void PlaceRealTownExtraLife(Transform sceneryRoot, RealDetailChunks detailChunks, Material mat,
                                           float half, List<Vector3> centers, List<Vector3> rights,
                                           TrackField field, List<PlacedFootprint> placedBig, int worldSeed)
        {
            int n = centers.Count;
            var rng = new System.Random(worldSeed ^ 0x4E1A7);
            int groundSeed = TrackTerrain.CurrentRiversideSeed;
            Vector3[] roadLeft, roadRight;
            bool hasEdges = TryExtractRoadEdges(sceneryRoot, n, out roadLeft, out roadRight);

            // ---- A. At most 6 sturdy 3 cm sagging overhead cables on the whole lap, each with 3..6 cloths or lamps ----
            Color cableCol = new Color(0.20f, 0.18f, 0.16f);
            Color[] clothPalette =
            {
                new Color(0.72f, 0.67f, 0.57f), // sun-bleached dusty cream linen
                new Color(0.64f, 0.51f, 0.35f), // faded ochre sacking
                new Color(0.54f, 0.31f, 0.25f), // dusty madder-terracotta cloth
                new Color(0.32f, 0.40f, 0.42f)  // sun-washed indigo-slate linen
            };

            float spanHalf = half + 7.4f;
            var validCableWps = new List<int>(64);
            for (int i = 36; i < n - 36; i += 6)
            {
                Vector3 c = centers[i];
                if (RiversideLayout.IsEmbankmentZone(c.x, c.z)) continue;
                Vector3 r = rights[i];
                Vector3 leftWall = c - r * spanHalf;
                Vector3 rightWall = c + r * spanHalf;
                if (leftWall.z < RiversideLayout.NearBankZ(leftWall.x) + 3.5f
                    || rightWall.z < RiversideLayout.NearBankZ(rightWall.x) + 3.5f)
                    continue;
                validCableWps.Add(i);
            }

            const int maxOverheadCables = 6;
            int cableCount = Mathf.Min(maxOverheadCables, validCableWps.Count);
            for (int cb = 0; cb < cableCount; cb++)
            {
                int pickIdx = cableCount > 1
                    ? Mathf.RoundToInt((cb + 0.5f) * validCableWps.Count / (float)cableCount)
                    : 0;
                pickIdx = Mathf.Clamp(pickIdx, 0, validCableWps.Count - 1);
                int wp = validCableWps[pickIdx];

                Vector3 c = centers[wp];
                Vector3 r = rights[wp];
                Vector3 fwd = centers[(wp + 1) % n] - c;
                fwd.y = 0f;
                if (fwd.sqrMagnitude < 1e-5f) continue;
                fwd.Normalize();

                SceneryMeshBuilder eb = detailChunks.BuilderFor(detailChunks.ChunkForWaypoint(wp));

                float hL = SceneryNoise.Range(rng, 6.45f, 7.15f);
                float hR = SceneryNoise.Range(rng, 6.45f, 7.15f);
                float sag = SceneryNoise.Range(rng, 0.85f, 1.18f);
                Vector3 pA = c - r * spanHalf + Vector3.up * hL;
                Vector3 pB = c + r * spanHalf + fwd * SceneryNoise.Range(rng, -0.7f, 0.7f) + Vector3.up * hR;

                // 3 cm thick 3D prism cable (never aliases into dashed lines) with clear catenary sag.
                eb.Surface = RealLook.RustMetal;
                eb.SurfaceTint = 0.12f;
                eb.SurfaceTurn = false;
                eb.SurfaceShade = 0f;
                AddRealOverheadCable(eb, pA, pB, sag, cableCol);

                // Every cable carries 3..6 hanging cloths or brass lamps so it has a real visual purpose.
                bool useLamps = (cb & 1) == 1;
                if (useLamps)
                {
                    int lampCount = 4 + (cb % 2); // 4..5 hanging brass street lanterns
                    AddOverheadCableLamps(eb, pA, pB, sag, lampCount);
                }
                else
                {
                    int clothCount = 4 + (cb % 3); // 4..6 hanging dusty woven cloths
                    AddOverheadCableCloths(eb, pA, pB, sag, fwd, clothCount, clothPalette, worldSeed + cb * 37);
                }
            }

            // ---- B. Extra woven parapet rugs (no flag stripes!) & muted hanging laundry lines on street-facing houses ----
            Color[] laundryPalette =
            {
                new Color(0.74f, 0.70f, 0.61f), // sun-bleached cream linen
                new Color(0.64f, 0.52f, 0.37f), // faded ochre cloth
                new Color(0.54f, 0.32f, 0.27f), // dusty madder garment
                new Color(0.36f, 0.43f, 0.48f), // washed indigo-grey tunic
                new Color(0.66f, 0.59f, 0.47f)  // warm sand linen
            };

            int wallFootPropsPlaced = 0;
            const int maxWallFootPropInstances = 56;
            for (int hIdx = 0; hIdx < _realHouseAnchors.Count; hIdx++)
            {
                RealHouseAnchor h = _realHouseAnchors[hIdx];
                int hChunk = detailChunks.ChunkForWaypoint(h.Waypoint);
                SceneryMeshBuilder eb = detailChunks.BuilderFor(hChunk);

                float hw = h.Width * 0.5f;
                float hd = h.Depth * 0.5f;

                // 1. Extra dusty woven parapet rug offset to a free flank on ~50% of houses (border + diamonds).
                if (SceneryNoise.Hash(worldSeed + hIdx, 3, 19) < 0.50f)
                {
                    float sideSign = (hIdx % 2 == 0) ? -1f : 1f;
                    float xOff = (h.ParapetStyle == 1) ? (sideSign * hw * 0.64f) : (sideSign * hw * 0.48f);
                    float capY = h.Pos.y + h.FrontH + h.ParapetH + 0.11f;
                    float rugW = Mathf.Min(1.55f, h.Width * 0.22f);
                    float dropH = SceneryNoise.Range(rng, 1.25f, 1.75f);
                    AddWorldParapetRug(eb, h.Pos, h.Right, h.Fwd, xOff, capY, hd, rugW, dropH, hIdx % 3);
                }

                // 2. Short laundry line with downward-hanging faded cloths on ~40% of 2-3 storey houses.
                if (h.Storeys >= 2 && SceneryNoise.Hash(worldSeed + hIdx, 7, 31) < 0.40f)
                {
                    float lineY = h.Pos.y + h.FrontH + h.ParapetH + 0.22f;
                    float sideSign = (hIdx % 2 == 0) ? 1f : -1f;
                    float xA = sideSign * hw * 0.15f;
                    float xB = sideSign * hw * 0.82f;
                    Vector3 pA = h.Pos + h.Right * xA + h.Fwd * (hd + 0.16f);
                    Vector3 pB = h.Pos + h.Right * xB + h.Fwd * (hd + 0.16f);
                    pA.y = lineY;
                    pB.y = lineY;
                    AddWorldLaundryLine(eb, pA, pB, h.Fwd, laundryPalette, worldSeed + hIdx * 43);
                }

                // 3. Wall-foot small pots, crates & sacks right against house fronts (static, no colliders).
                if (SceneryNoise.Hash(worldSeed + hIdx, 11, 53) < 0.62f)
                {
                    float xFlank = ((hIdx & 1) == 0 ? -1f : 1f) * (hw * 0.62f);
                    Vector3 footPos = h.Pos + h.Right * xFlank + h.Fwd * (hd + 0.58f);
                    if (field.IsClearOfRoad(footPos, half + 2.65f)
                        && footPos.z > RiversideLayout.NearBankZ(footPos.x) + 2.5f)
                    {
                        footPos.y = field.SampleVisualY(footPos.x, footPos.z);
                        if (wallFootPropsPlaced < maxWallFootPropInstances && (hIdx % 3) != 0)
                        {
                            Quaternion rot = Quaternion.LookRotation(h.Fwd, Vector3.up)
                                           * Quaternion.Euler(0f, SceneryNoise.Range(rng, -18f, 18f), 0f);
                            Mesh propMesh = (hIdx % 2 == 0)
                                ? RiversideMeshes.PottedPlantCluster(hIdx & 1)
                                : RiversideMeshes.FruitCrateCluster(hIdx % 3);
                            float sc = SceneryNoise.Range(rng, 0.72f, 0.90f);
                            detailChunks.AddDetailMesh("RealWallFootProp", hChunk, propMesh, mat,
                                footPos, rot, Vector3.one * sc);
                            wallFootPropsPlaced++;
                        }
                        else
                        {
                            AddSmallWallFootCluster(eb, footPos, h.Right, h.Fwd, worldSeed + hIdx * 29);
                        }
                    }
                }

                // 4. Feathered pale dusty-tan drifts tucked flush into house front wall-ground joins + stones/weeds.
                if (SceneryNoise.Hash(worldSeed + hIdx, 13, 67) < 0.92f)
                {
                    for (int dk = 0; dk < 2; dk++)
                    {
                        float xOff = (dk == 0 ? -hw * 0.42f : hw * 0.40f) + SceneryNoise.Range(rng, -0.55f, 0.55f);
                        // Tuck 4 cm inside the house front wall (hd - 0.04f) so no clean base seam remains.
                        Vector3 driftPos = h.Pos + h.Right * xOff + h.Fwd * (hd - 0.04f);
                        Vector3 toePos = driftPos + h.Fwd * 0.45f;
                        if (!field.IsClearOfRoad(toePos, half + 2.35f) || toePos.z < RiversideLayout.NearBankZ(toePos.x) + 2.2f)
                            continue;

                        driftPos.y = field.SampleVisualY(toePos.x, toePos.z);
                        AddDustDriftMound(eb, field, groundSeed, driftPos, h.Right, h.Fwd,
                            halfLen: SceneryNoise.Range(rng, 1.75f, Mathf.Min(3.25f, hw * 0.65f)),
                            width: SceneryNoise.Range(rng, 0.75f, 1.35f),
                            height: SceneryNoise.Range(rng, 0.042f, 0.095f));
                        if (dk == 0 && SceneryNoise.Hash(worldSeed + hIdx, 17, 79) < 0.55f)
                            AddJoinStones(eb, driftPos + h.Fwd * 0.24f, h.Right, h.Fwd, worldSeed + hIdx * 59);
                        if (dk == 1 && SceneryNoise.Hash(worldSeed + hIdx, 19, 89) < 0.52f)
                            AddDryWeedTuft(eb, driftPos + h.Right * SceneryNoise.Range(rng, -0.6f, 0.6f) + h.Fwd * 0.16f,
                                SceneryNoise.Range(rng, 0.85f, 1.20f), worldSeed + hIdx * 67);
                    }
                }
            }

            // ---- C. Verge & roadside wall joins: feathered dusty-tan heaps seated on TrackTerrain + stones & dry weeds ----
            // Road surface itself carries ZERO mesh heaps (kerb sand is rendered smoothly via road uv.w).
            for (int i = 2; i < n; i += 2)
            {
                int iNext = (i + 1) % n;
                Vector3 c = centers[i];
                Vector3 r = rights[i];
                Vector3 fwd = centers[iNext] - c;
                fwd.y = 0f;
                if (fwd.sqrMagnitude < 1e-5f) continue;
                fwd.Normalize();

                SceneryMeshBuilder eb = detailChunks.BuilderFor(detailChunks.ChunkForWaypoint(i));

                for (int side = -1; side <= 1; side += 2)
                {
                    bool embRight = (side > 0) && RiversideLayout.IsEmbankmentZone(c.x, c.z);
                    Vector3 outDir = r * side;

                    Vector3 kerbEdge = hasEdges
                        ? (side < 0 ? roadLeft[i] : roadRight[i])
                        : (c + outDir * half);

                    // 1. Small stones & dry weed tufts grounded cleanly on the verge outside the kerb (never on road).
                    if ((i % 6 == 0) && SceneryNoise.Hash(worldSeed + i * 29, side + 3, 101) < 0.60f)
                    {
                        Vector3 kerbBack = kerbEdge + outDir * SceneryNoise.Range(rng, 0.56f, 0.90f);
                        kerbBack.y = field.SampleVisualY(kerbBack.x, kerbBack.z);
                        AddJoinStones(eb, kerbBack, fwd, outDir, worldSeed + i * 41 + side * 7);
                    }
                    if ((i % 6 == 4) && SceneryNoise.Hash(worldSeed + i * 37, side + 4, 109) < 0.56f)
                    {
                        Vector3 weedPos = kerbEdge + outDir * SceneryNoise.Range(rng, 0.56f, 0.98f);
                        weedPos.y = field.SampleVisualY(weedPos.x, weedPos.z);
                        AddDryWeedTuft(eb, weedPos, SceneryNoise.Range(rng, 0.75f, 1.15f), worldSeed + i * 53 + side * 11);
                    }

                    // 2. Feathered dusty-tan heaps tucked flush into the road-facing wall foot, grounded on TrackTerrain.
                    float wallFaceOff = embRight ? (half + 2.06f) : (half + 2.08f);
                    Vector3 wallFoot = c + outDir * wallFaceOff;
                    Vector3 footSample = c + outDir * (half + 1.55f);
                    wallFoot.y = field.SampleVisualY(footSample.x, footSample.z);

                    float wallDustChance = embRight ? 0.82f : 0.92f;
                    if (SceneryNoise.Hash(worldSeed + i * 23, side + 5, 83) < wallDustChance)
                    {
                        AddDustDriftMound(eb, field, groundSeed, wallFoot, fwd, -outDir,
                            halfLen: SceneryNoise.Range(rng, 2.15f, 3.75f),
                            width: SceneryNoise.Range(rng, embRight ? 0.55f : 0.70f, embRight ? 1.10f : 1.38f),
                            height: SceneryNoise.Range(rng, embRight ? 0.028f : 0.036f, embRight ? 0.062f : 0.088f));
                    }

                    if (!embRight)
                    {
                        if ((i % 6 == 0) && SceneryNoise.Hash(worldSeed + i * 43, side + 7, 127) < 0.58f)
                            AddJoinStones(eb, wallFoot - outDir * 0.22f, fwd, -outDir, worldSeed + i * 61 + side);
                        if ((i % 6 == 2) && SceneryNoise.Hash(worldSeed + i * 47, side + 8, 139) < 0.54f)
                            AddDryWeedTuft(eb, wallFoot - outDir * 0.16f + fwd * SceneryNoise.Range(rng, -0.7f, 0.7f),
                                SceneryNoise.Range(rng, 0.80f, 1.25f), worldSeed + i * 71 + side);
                    }

                    // 3. Small terracotta pots, burlap sacks & wooden crates tucked right behind lane walls.
                    if (!embRight && (i % 12 == 0) && SceneryNoise.Hash(worldSeed + i * 31, side + 9, 97) < 0.45f)
                    {
                        Vector3 p = c + outDir * (half + 2.88f);
                        if (field.IsClearOfRoad(p, half + 2.60f)
                            && p.z > RiversideLayout.NearBankZ(p.x) + 2.5f
                            && HasSpace(placedBig, p.x, p.z, 1.25f))
                        {
                            p.y = field.SampleVisualY(p.x, p.z);
                            AddSmallWallFootCluster(eb, p, fwd, -outDir, worldSeed + i * 13 + side);
                        }
                    }
                }
            }
        }

        /// <summary>Sturdy 3 cm thick (r = 0.015 m) 3D triangular-prism sagging cable (48 tris; never aliases into dashes).</summary>
        static void AddRealOverheadCable(SceneryMeshBuilder b, Vector3 pA, Vector3 pB, float sag, Color col)
        {
            const int segs = 8;
            const float radius = 0.015f; // 3.0 cm diameter
            Vector3 span = pB - pA;
            Vector3 horiz = new Vector3(span.x, 0f, span.z);
            Vector3 side = horiz.sqrMagnitude > 1e-6f
                ? Vector3.Cross(Vector3.up, horiz.normalized).normalized
                : Vector3.forward;

            // 3 radial offsets around cable cross-section (120 deg apart) for solid 3 cm tube from all angles.
            Vector3[] offs =
            {
                Vector3.up * radius,
                (-Vector3.up * 0.5f + side * 0.866f) * radius,
                (-Vector3.up * 0.5f - side * 0.866f) * radius
            };
            Color colDark = Palette.Darker(col, 0.25f);

            for (int s = 0; s < segs; s++)
            {
                float u0 = s / (float)segs;
                float u1 = (s + 1) / (float)segs;
                Vector3 a = Vector3.Lerp(pA, pB, u0) - Vector3.up * (Mathf.Sin(u0 * Mathf.PI) * sag);
                Vector3 c = Vector3.Lerp(pA, pB, u1) - Vector3.up * (Mathf.Sin(u1 * Mathf.PI) * sag);

                for (int k = 0; k < 3; k++)
                {
                    int kNext = (k + 1) % 3;
                    Color ck = (k == 0) ? col : colDark;
                    b.AddFlatQuad(a + offs[k], c + offs[k], c + offs[kNext], a + offs[kNext], ck, ck, ck, ck);
                }
            }
        }

        /// <summary>Hangs 4..6 sun-faded dusty market cloths downward along a sagging overhead cable.</summary>
        static void AddOverheadCableCloths(SceneryMeshBuilder b, Vector3 pA, Vector3 pB, float sag,
                                           Vector3 roadFwd, int count, Color[] palette, int seed)
        {
            Vector3 dir = pB - pA;
            dir.y = 0f;
            float len = dir.magnitude;
            if (len < 2f) return;
            Vector3 along = dir / len;
            // Ensure Cross(up, -along) points roughly toward +roadFwd.
            if (Vector3.Dot(Vector3.Cross(Vector3.up, along), roadFwd) > 0f)
            {
                Vector3 tmp = pA; pA = pB; pB = tmp;
                along = -along;
            }

            b.Surface = RealLook.Linen;
            b.SurfaceTint = 0.0f;
            b.SurfaceTurn = false;

            for (int k = 0; k < count; k++)
            {
                float u = Mathf.Lerp(0.18f, 0.82f, count > 1 ? k / (float)(count - 1) : 0.5f);
                Vector3 topMid = Vector3.Lerp(pA, pB, u) - Vector3.up * (Mathf.Sin(u * Mathf.PI) * sag);
                float halfW = 0.34f + 0.18f * SceneryNoise.Hash(seed, k, 11);
                float dropH = 0.62f + 0.34f * SceneryNoise.Hash(seed, k, 23);
                float sway = (SceneryNoise.Hash(seed, k, 37) - 0.5f) * 0.14f;

                Color col = palette[ModHash(seed + k * 7, palette.Length)];
                Color colBot = Palette.Darker(col, 0.20f);

                Vector3 tL = topMid - along * halfW;
                Vector3 tR = topMid + along * halfW;
                Vector3 bL = tL - Vector3.up * dropH + roadFwd * sway;
                Vector3 bR = tR - Vector3.up * (dropH * (0.90f + 0.18f * SceneryNoise.Hash(seed, k, 41))) + roadFwd * sway;

                b.SurfaceShade = 0f;
                b.AddFlatQuad(bR, tR, tL, bL, colBot, col, col, colBot);
                b.SurfaceShade = 0.28f;
                b.AddFlatQuad(bL, tL, tR, bR, colBot, col, col, colBot);
            }
            b.SurfaceShade = 0f;
        }

        /// <summary>Suspends 3..6 muted brass &amp; warm-glass street lanterns on short cords along a sagging cable.</summary>
        static void AddOverheadCableLamps(SceneryMeshBuilder b, Vector3 pA, Vector3 pB, float sag, int count)
        {
            Color brassDk = new Color(0.42f, 0.31f, 0.14f);
            Color glassWarm = new Color(0.88f, 0.78f, 0.50f);
            Color cordCol = new Color(0.20f, 0.18f, 0.16f);

            for (int k = 0; k < count; k++)
            {
                float u = Mathf.Lerp(0.18f, 0.82f, count > 1 ? k / (float)(count - 1) : 0.5f);
                Vector3 top = Vector3.Lerp(pA, pB, u) - Vector3.up * (Mathf.Sin(u * Mathf.PI) * sag);
                float cordLen = 0.32f;
                Vector3 lampTop = top - Vector3.up * cordLen;

                // Short vertical hanger stem (RustMetal).
                b.Surface = RealLook.RustMetal;
                b.SurfaceTint = 0.15f;
                b.SurfaceTurn = false;
                b.SurfaceShade = 0f;
                b.AddStoneBlock(lampTop, Vector3.forward, halfWidth: 0.014f, height: cordLen, halfLength: 0.014f,
                    topTaper: 1f, sideCol: cordCol, topCol: cordCol, baseAOCol: cordCol);

                // Compact brass cap + warm lantern glass body (no photo on glass/brass).
                b.Surface = 0;
                b.AddStoneBlock(lampTop - Vector3.up * 0.34f, Vector3.forward, halfWidth: 0.13f, height: 0.30f, halfLength: 0.13f,
                    topTaper: 1.25f, sideCol: glassWarm, topCol: glassWarm, baseAOCol: Palette.Darker(glassWarm, 0.18f));
                b.AddStoneBlock(lampTop - Vector3.up * 0.05f, Vector3.forward, halfWidth: 0.21f, height: 0.12f, halfLength: 0.21f,
                    topTaper: 0.25f, sideCol: brassDk, topCol: brassDk, baseAOCol: Palette.Darker(brassDk, 0.20f));
            }
        }

        static void AddWorldParapetRug(SceneryMeshBuilder b, Vector3 housePos, Vector3 hRight, Vector3 hFwd,
                                       float xOff, float capTopY, float hd, float width, float dropH, int style)
        {
            b.Surface = RealLook.Linen;
            b.SurfaceTint = 0.0f;
            b.SurfaceTurn = false;
            b.SurfaceShade = 0f;

            // Dusty natural-dye Baghdadi rug palettes (deep madder, indigo, cream, walnut brown — ZERO flag stripes!).
            int s = ModHash(style, 3);
            Color outerBorder = s == 0 ? new Color(0.28f, 0.20f, 0.15f) : (s == 1 ? new Color(0.18f, 0.23f, 0.30f) : new Color(0.42f, 0.19f, 0.16f));
            Color innerGuard  = s == 0 ? new Color(0.67f, 0.60f, 0.48f) : (s == 1 ? new Color(0.55f, 0.44f, 0.31f) : new Color(0.68f, 0.62f, 0.50f));
            Color fieldCol    = s == 0 ? new Color(0.45f, 0.20f, 0.17f) : (s == 1 ? new Color(0.46f, 0.22f, 0.18f) : new Color(0.36f, 0.27f, 0.19f));
            Color diamondOut  = s == 0 ? new Color(0.18f, 0.23f, 0.31f) : (s == 1 ? new Color(0.69f, 0.62f, 0.50f) : new Color(0.19f, 0.24f, 0.31f));
            Color diamondIn   = s == 0 ? new Color(0.70f, 0.63f, 0.50f) : (s == 1 ? new Color(0.21f, 0.25f, 0.32f) : new Color(0.69f, 0.62f, 0.50f));
            Color fringe      = new Color(0.67f, 0.61f, 0.49f);

            float hw = width * 0.5f;
            Vector3 c = housePos + hRight * xOff;
            Vector3 zIn = hFwd * (hd - 0.30f);
            Vector3 zEdge = hFwd * (hd + 0.08f);
            Vector3 zDrape = hFwd * (hd + 0.21f);
            Vector3 rL = -hRight * hw;
            Vector3 rR =  hRight * hw;

            // 1. Flat top fold resting on parapet coping.
            b.AddFlatQuad(
                new Vector3(c.x + rL.x + zIn.x, capTopY + 0.02f, c.z + rL.z + zIn.z),
                new Vector3(c.x + rL.x + zEdge.x, capTopY + 0.02f, c.z + rL.z + zEdge.z),
                new Vector3(c.x + rR.x + zEdge.x, capTopY + 0.02f, c.z + rR.z + zEdge.z),
                new Vector3(c.x + rR.x + zIn.x, capTopY + 0.02f, c.z + rR.z + zIn.z),
                Palette.Darker(outerBorder, 0.14f), outerBorder, outerBorder, Palette.Darker(outerBorder, 0.14f));

            // 2. Curved top shoulder stepping over coping lip to zDrape.
            float yCurve = capTopY - Mathf.Min(0.24f, dropH * 0.18f);
            float yBot = capTopY - dropH;
            b.AddFlatQuad(
                new Vector3(c.x + rR.x + zDrape.x, yCurve, c.z + rR.z + zDrape.z),
                new Vector3(c.x + rR.x + zEdge.x, capTopY + 0.02f, c.z + rR.z + zEdge.z),
                new Vector3(c.x + rL.x + zEdge.x, capTopY + 0.02f, c.z + rL.z + zEdge.z),
                new Vector3(c.x + rL.x + zDrape.x, yCurve, c.z + rL.z + zDrape.z),
                Palette.Darker(outerBorder, 0.15f), outerBorder, outerBorder, Palette.Darker(outerBorder, 0.15f));

            // 3. Full woven backing rectangle (outer 4-sided border).
            AddWorldFaceRect(b, c + zDrape, hRight, -hw, hw, yBot, yCurve, Palette.Darker(outerBorder, 0.18f), outerBorder);

            // 4. Inset 4-sided inner guard frame & central field.
            float bwX = width * 0.14f;
            float bwY = (yCurve - yBot) * 0.11f;
            AddWorldFaceRect(b, c + zDrape + hFwd * 0.008f, hRight, -hw + bwX, hw - bwX, yBot + bwY, yCurve - bwY,
                Palette.Darker(innerGuard, 0.12f), innerGuard);

            float gwX = width * 0.21f;
            float gwY = (yCurve - yBot) * 0.17f;
            float fY0 = yBot + gwY;
            float fY1 = yCurve - gwY;
            AddWorldFaceRect(b, c + zDrape + hFwd * 0.014f, hRight, -hw + gwX, hw - gwX, fY0, fY1,
                Palette.Darker(fieldCol, 0.14f), fieldCol);

            // 5. 3 stacked geometric woven diamonds down the rug center.
            float fieldH = Mathf.Max(0.15f, fY1 - fY0);
            float fieldW = Mathf.Max(0.15f, width - 2f * gwX);
            const int diamonds = 3;
            float dRX = fieldW * 0.34f;
            float dRY = fieldH / (diamonds * 2.25f);
            Vector3 dPlane = c + zDrape + hFwd * 0.020f;
            Vector3 dCorePlane = c + zDrape + hFwd * 0.025f;
            for (int d = 0; d < diamonds; d++)
            {
                float dy = Mathf.Lerp(fY0 + dRY * 1.15f, fY1 - dRY * 1.15f, d / (float)(diamonds - 1));
                AddWorldFaceDiamond(b, dPlane, hRight, dy, dRX, dRY, diamondOut);
                AddWorldFaceDiamond(b, dCorePlane, hRight, dy, dRX * 0.46f, dRY * 0.46f, diamondIn);
            }

            // 6. Dusty woven fringe tassels along bottom hem.
            const int tassels = 6;
            float tw = width / tassels;
            for (int t = 0; t < tassels; t++)
            {
                float x0 = -hw + t * tw + tw * 0.20f;
                float x1 = x0 + tw * 0.58f;
                AddWorldFaceRect(b, c + zDrape, hRight, x0, x1, yBot - 0.13f, yBot, Palette.Darker(fringe, 0.16f), fringe);
            }
        }

        static void AddWorldFaceRect(SceneryMeshBuilder b, Vector3 planeCenter, Vector3 hRight,
                                     float x0, float x1, float y0, float y1, Color colBot, Color colTop)
        {
            Vector3 r0 = hRight * x0;
            Vector3 r1 = hRight * x1;
            // Winding facing +hFwd (Cross(+up, -hRight) = +hFwd).
            b.AddFlatQuad(
                new Vector3(planeCenter.x + r1.x, y0, planeCenter.z + r1.z),
                new Vector3(planeCenter.x + r1.x, y1, planeCenter.z + r1.z),
                new Vector3(planeCenter.x + r0.x, y1, planeCenter.z + r0.z),
                new Vector3(planeCenter.x + r0.x, y0, planeCenter.z + r0.z),
                colBot, colTop, colTop, colBot);
        }

        static void AddWorldFaceDiamond(SceneryMeshBuilder b, Vector3 planeCenter, Vector3 hRight,
                                        float cy, float rx, float ry, Color col)
        {
            Color colBot = Palette.Darker(col, 0.14f);
            Vector3 top = new Vector3(planeCenter.x, cy + ry, planeCenter.z);
            Vector3 bot = new Vector3(planeCenter.x, cy - ry, planeCenter.z);
            Vector3 left = new Vector3(planeCenter.x - hRight.x * rx, cy, planeCenter.z - hRight.z * rx);
            Vector3 right = new Vector3(planeCenter.x + hRight.x * rx, cy, planeCenter.z + hRight.z * rx);
            b.AddFlatTriangle(right, top, left, col, col, col);
            b.AddFlatTriangle(left, bot, right, col, colBot, col);
        }

        static void AddWorldLaundryLine(SceneryMeshBuilder b, Vector3 pA, Vector3 pB, Vector3 faceFwd,
                                        Color[] palette, int seed)
        {
            Vector3 dir = pB - pA;
            float len = dir.magnitude;
            if (len < 1.2f) return;
            Vector3 along = dir / len;
            // Ensure Cross(up, -along) aligns with +faceFwd so the street-facing side always gets shade 0.
            if (Vector3.Dot(Vector3.Cross(Vector3.up, along), faceFwd) > 0f)
            {
                Vector3 tmp = pA; pA = pB; pB = tmp;
                along = -along;
            }

            b.Surface = RealLook.Linen;
            b.SurfaceTint = 0.0f;
            b.SurfaceTurn = false;
            b.SurfaceShade = 0f;

            // Thin double-sided rope along parapet edge.
            Vector3 ropeUp = Vector3.up * 0.018f;
            Color ropeCol = new Color(0.42f, 0.35f, 0.25f);
            b.AddFlatQuad(pB - ropeUp, pB + ropeUp, pA + ropeUp, pA - ropeUp, ropeCol, ropeCol, ropeCol, ropeCol);
            b.AddFlatQuad(pA - ropeUp, pA + ropeUp, pB + ropeUp, pB - ropeUp, ropeCol, ropeCol, ropeCol, ropeCol);

            // 3-4 cloths hanging downward from the line (never upright!).
            int pieces = 3 + (ModHash(seed, 2));
            for (int k = 0; k < pieces; k++)
            {
                float u = (k + 0.5f) / pieces;
                Vector3 topMid = Vector3.Lerp(pA, pB, u) - Vector3.up * (Mathf.Sin(u * Mathf.PI) * 0.14f);
                float halfW = 0.20f + 0.14f * SceneryNoise.Hash(seed, k, 13);
                float dropH = 0.55f + 0.38f * SceneryNoise.Hash(seed, k, 29);
                Color col = palette[ModHash(seed + k * 7, palette.Length)];
                Color colBot = Palette.Darker(col, 0.18f);

                Vector3 tL = topMid - along * halfW;
                Vector3 tR = topMid + along * halfW;
                Vector3 bL = tL - Vector3.up * dropH + faceFwd * 0.04f;
                Vector3 bR = tR - Vector3.up * dropH + faceFwd * 0.04f;

                // Double-sided hanging cloth sheet.
                b.SurfaceShade = 0f;
                b.AddFlatQuad(bR, tR, tL, bL, colBot, col, col, colBot);
                b.SurfaceShade = 0.25f;
                b.AddFlatQuad(bL, tL, tR, bR, colBot, col, col, colBot);
            }
            b.SurfaceShade = 0f;
        }

        static void AddSmallWallFootCluster(SceneryMeshBuilder b, Vector3 pos, Vector3 along, Vector3 outFwd, int seed)
        {
            // Lean ~30-tri mix of dusty weathered wooden crate, muted terracotta clay pot & burlap sack.
            Color crateCol = new Color(0.50f, 0.39f, 0.26f);
            Color crateDark = Palette.Darker(crateCol, 0.32f);
            Color clayCol = new Color(0.58f, 0.42f, 0.30f);
            Color clayDark = Palette.Darker(clayCol, 0.32f);
            Color sackCol = new Color(0.64f, 0.57f, 0.43f);
            Color sackDark = Palette.Darker(sackCol, 0.32f);

            int kind = ModHash(seed, 3);
            if (kind == 0 || kind == 2)
            {
                // Small wooden storage crate (10 tris).
                b.Surface = RealLook.Planks;
                b.SurfaceTint = 0.35f;
                b.SurfaceTurn = false;
                b.SurfaceShade = 0.35f;
                Vector3 cp = pos - along * 0.38f;
                b.AddStoneBlock(cp, outFwd, halfWidth: 0.36f, height: 0.44f, halfLength: 0.28f, topTaper: 0.98f,
                    sideCol: crateCol, topCol: Palette.Lighter(crateCol, 0.08f), baseAOCol: crateDark);
            }

            // Clay water/storage pot (10 tris, Plaster with terracotta tint 0.1).
            b.Surface = RealLook.Plaster;
            b.SurfaceTint = 0.1f;
            b.SurfaceTurn = false;
            b.SurfaceShade = 0.35f;
            Vector3 pp = pos + along * 0.28f;
            b.AddStoneBlock(pp, outFwd, halfWidth: 0.22f, height: 0.50f, halfLength: 0.22f, topTaper: 0.72f,
                sideCol: clayCol, topCol: Palette.Lighter(clayCol, 0.10f), baseAOCol: clayDark);

            if (kind == 1 || kind == 2)
            {
                // Slumped burlap grain sack (10 tris, Linen tint 0.0).
                b.Surface = RealLook.Linen;
                b.SurfaceTint = 0.0f;
                b.SurfaceTurn = false;
                b.SurfaceShade = 0.35f;
                Vector3 sp = pos + along * (kind == 1 ? -0.32f : 0.76f) + outFwd * 0.12f;
                b.AddStoneBlock(sp, outFwd, halfWidth: 0.28f, height: 0.56f, halfLength: 0.24f, topTaper: 0.62f,
                    sideCol: sackCol, topCol: Palette.Lighter(sackCol, 0.08f), baseAOCol: sackDark);
            }
            b.SurfaceShade = 0f;
        }

        /// <summary>Scattered cluster of 2..3 small dusty limestone/sandstone pebbles &amp; rubble chunks at a kerb or wall foot.</summary>
        static void AddJoinStones(SceneryMeshBuilder b, Vector3 center, Vector3 along, Vector3 outward, int seed)
        {
            b.Surface = RealLook.StoneBlock;
            b.SurfaceTint = 0.55f;
            b.SurfaceTurn = false;
            b.SurfaceShade = 0.22f;

            int count = 2 + ModHash(seed, 2); // 2..3 small stones = 20..30 tris
            for (int k = 0; k < count; k++)
            {
                float aOff = (SceneryNoise.Hash(seed, k, 13) - 0.5f) * 0.75f;
                float oOff = SceneryNoise.Hash(seed, k, 29) * 0.28f;
                Vector3 p = center + along * aOff + outward * oOff - Vector3.up * 0.015f;
                float hw = 0.065f + 0.055f * SceneryNoise.Hash(seed, k, 41);
                float hl = 0.055f + 0.050f * SceneryNoise.Hash(seed, k, 53);
                float h  = 0.050f + 0.045f * SceneryNoise.Hash(seed, k, 67);
                float yaw = SceneryNoise.Hash(seed, k, 79) * Mathf.PI;
                Vector3 sFwd = along * Mathf.Cos(yaw) + outward * Mathf.Sin(yaw);

                float shade = 0.85f + 0.22f * SceneryNoise.Hash(seed, k, 97);
                Color stoneC = new Color(0.62f * shade, 0.58f * shade, 0.51f * shade, 1f);
                b.AddStoneBlock(p, sFwd, halfWidth: hw, height: h, halfLength: hl, topTaper: 0.68f,
                    sideCol: stoneC, topCol: Palette.Lighter(stoneC, 0.08f), baseAOCol: Palette.Darker(stoneC, 0.28f));
            }
            b.SurfaceShade = 0f;
        }

        /// <summary>Small tuft of 6 dry dusty Baghdad roadside weeds/grass blades poking from a wall or kerb crack (12 tris).</summary>
        static void AddDryWeedTuft(SceneryMeshBuilder b, Vector3 rootPos, float scale, int seed)
        {
            b.Surface = 0;
            b.SurfaceTint = 0f;
            b.SurfaceTurn = false;
            b.SurfaceShade = 0.12f;

            Color dryRoot = new Color(0.42f, 0.39f, 0.25f, 0.86f); // dusty olive-straw base (wind alpha < 0.95)
            Color dryTip  = new Color(0.62f, 0.55f, 0.36f, 0.42f); // sun-bleached dry weed tip
            Color dryBack = new Color(0.35f, 0.32f, 0.20f, 0.80f);

            const int blades = 6;
            for (int k = 0; k < blades; k++)
            {
                float az = (k / (float)blades) * (Mathf.PI * 2f) + SceneryNoise.Hash(seed, k, 17) * 0.75f;
                Vector3 radial = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));
                Vector3 side = new Vector3(-radial.z, 0f, radial.x);

                float h = (0.15f + 0.14f * SceneryNoise.Hash(seed, k, 31)) * scale;
                float lean = (0.07f + 0.11f * SceneryNoise.Hash(seed, k, 47)) * scale;
                float bw = (0.022f + 0.012f * SceneryNoise.Hash(seed, k, 61)) * scale;

                Vector3 baseC = rootPos + radial * (0.03f * scale) - Vector3.up * 0.01f;
                Vector3 pL = baseC - side * bw;
                Vector3 pR = baseC + side * bw;
                Vector3 pTip = baseC + Vector3.up * h + radial * lean;

                // Two-sided dry weed blade (2 tris per blade = 12 tris per tuft).
                b.AddFlatTriangle(pL, pR, pTip, dryRoot, dryRoot, dryTip, normalUpBias: 0.35f);
                b.AddFlatTriangle(pR, pL, pTip, dryBack, dryBack, dryTip, normalUpBias: 0.35f);
            }
            b.SurfaceShade = 0f;
        }

        static void AddDustDriftMound(SceneryMeshBuilder b, TrackField field, int groundSeed,
                                      Vector3 baseCenter, Vector3 along, Vector3 outward,
                                      float halfLen, float width, float height)
        {
            // Smooth feathered pale dusty-tan wind-blown drift against a wall (12 tris, SandyGround, SurfaceTint 0).
            // Every outer rim & tip vertex sits flush on TrackTerrain with exact ground colour, Vector3.up normal,
            // SandyGround surface id and matching world-XZ UVs so the heap outline dissolves cleanly into the verge.
            Vector3 f = new Vector3(along.x, 0f, along.z);
            if (f.sqrMagnitude < 1e-6f) f = Vector3.forward;
            f.Normalize();
            Vector3 o = new Vector3(outward.x, 0f, outward.z);
            if (o.sqrMagnitude < 1e-6f) o = Vector3.right;
            o.Normalize();
            // Ensure Cross(f, o).y > 0 for consistent upward (+Y) front-face winding.
            if (Vector3.Cross(f, o).y < 0f) f = -f;

            // 3 rows outward (0 = wall bank, 1 = soft belly, 2 = feathered ground rim) x 4 lengthwise stations.
            float[] sFracs = { -1.0f, -0.44f, 0.44f, 1.0f };
            float[] rOut   = { 0.0f, width * 0.48f, width };
            float[,] hScale =
            {
                { 0.0f, 1.00f, 0.92f, 0.0f },
                { 0.0f, 0.48f, 0.44f, 0.0f },
                { 0.0f, 0.00f, 0.00f, 0.0f }
            };

            var pts  = new Vector3[3, 4];
            var nrms = new Vector3[3, 4];
            var cols = new Color[3, 4];
            var uvs  = new Vector2[3, 4];

            Color paleDust = new Color(0.775f, 0.728f, 0.642f); // pale neutral dusty tan (never orange)
            Vector3 slopeN = Vector3.Lerp(Vector3.up, o, 0.22f).normalized;
            Vector3 wallN  = Vector3.Lerp(Vector3.up, o, 0.28f).normalized;

            for (int r = 0; r < 3; r++)
            {
                for (int s = 0; s < 4; s++)
                {
                    float sScale = (r == 1 && (s == 0 || s == 3)) ? 0.92f : (r == 2 && (s == 0 || s == 3) ? 0.78f : 1.0f);
                    float alongOff = sFracs[s] * halfLen * sScale;
                    float outOff = rOut[r];
                    Vector3 xz = baseCenter + f * alongOff + o * outOff;
                    float gY = field.SampleVisualY(xz.x, xz.z);
                    float hs = hScale[r, s];
                    float y = gY + 0.004f + height * hs;

                    pts[r, s] = new Vector3(xz.x, y, xz.z);
                    uvs[r, s] = new Vector2(xz.x, xz.z);

                    Color gCol = TrackTerrain.SampleRealRiversideGroundColor(xz.x, xz.z, groundSeed);
                    if (hs <= 0.001f)
                    {
                        // Outer feathered rim & tips: exact ground colour and flat upward normal.
                        cols[r, s] = gCol;
                        nrms[r, s] = Vector3.up;
                    }
                    else if (r == 0)
                    {
                        // Inner crest banked into the brick wall: pale dusty tan slightly shaded by the wall.
                        Color crest = Color.Lerp(gCol, paleDust, 0.25f);
                        cols[r, s] = new Color(crest.r * 0.92f, crest.g * 0.92f, crest.b * 0.92f, 1f);
                        nrms[r, s] = wallN;
                    }
                    else
                    {
                        // Sunlit heap belly: pale dusty tan matching the dry ground tone.
                        cols[r, s] = Color.Lerp(gCol, paleDust, 0.30f);
                        nrms[r, s] = slopeN;
                    }
                }
            }

            b.Surface = RealLook.SandyGround;
            b.SurfaceTint = 0.0f; // keep neutral pale dusty tan (never pull toward orange SandyGround photo mean)
            b.SurfaceTurn = false;
            b.SurfaceShade = 0.0f;

            for (int r = 0; r < 2; r++)
            {
                for (int s = 0; s < 3; s++)
                {
                    b.AddSmoothQuadWithUV(
                        pts[r, s], pts[r, s + 1], pts[r + 1, s + 1], pts[r + 1, s],
                        nrms[r, s], nrms[r, s + 1], nrms[r + 1, s + 1], nrms[r + 1, s],
                        cols[r, s], cols[r, s + 1], cols[r + 1, s + 1], cols[r + 1, s],
                        uvs[r, s], uvs[r, s + 1], uvs[r + 1, s + 1], uvs[r + 1, s]);
                }
            }
        }
    }

    /// <summary>
    /// Zero-allocation exact-distance LOD switcher for real-look Baghdad date palms.
    /// Switches between detailed near crowns and finer far crowns at exactly 55 m from the active
    /// rendering camera via <see cref="RenderPipelineManager.beginCameraRendering"/>, independent of
    /// <see cref="QualitySettings.lodBias"/> or camera FOV. Shadows always stay on the far mesh.
    /// </summary>
    internal sealed class RiversidePalmLodController : MonoBehaviour
    {
        const float SwitchDistSq = 55f * 55f;

        struct Entry
        {
            public Vector3 Pos;
            public MeshRenderer NearMr;
            public MeshRenderer FarMr;
        }

        readonly List<Entry> _pending = new List<Entry>(64);
        Entry[] _entries;

        public void Register(Vector3 crownCenter, MeshRenderer nearMr, MeshRenderer farMr)
        {
            if (nearMr == null || farMr == null) return;
            _pending.Add(new Entry { Pos = crownCenter, NearMr = nearMr, FarMr = farMr });
        }

        public void FinalizeEntries()
        {
            _entries = _pending.ToArray();
            _pending.Clear();
            Camera cam = Camera.main;
            if (cam != null)
                ApplyForPosition(cam.transform.position);
            else
                ApplyInitial();
        }

        void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
        }

        void OnBeginCameraRendering(ScriptableRenderContext ctx, Camera cam)
        {
            if (_entries == null || cam == null) return;
            if (cam.cameraType != CameraType.Game && cam.cameraType != CameraType.SceneView) return;
            ApplyForPosition(cam.transform.position);
        }

        void ApplyInitial()
        {
            if (_entries == null) return;
            for (int i = 0; i < _entries.Length; i++)
            {
                if (_entries[i].NearMr != null) _entries[i].NearMr.enabled = false;
                if (_entries[i].FarMr != null) _entries[i].FarMr.enabled = true;
            }
        }

        void ApplyForPosition(Vector3 camPos)
        {
            for (int i = 0; i < _entries.Length; i++)
            {
                Entry e = _entries[i];
                if (e.NearMr == null || e.FarMr == null) continue;
                float dx = e.Pos.x - camPos.x;
                float dy = e.Pos.y - camPos.y;
                float dz = e.Pos.z - camPos.z;
                bool useNear = (dx * dx + dy * dy + dz * dz) <= SwitchDistSq;
                if (e.NearMr.enabled != useNear) e.NearMr.enabled = useNear;
                if (e.FarMr.enabled == useNear) e.FarMr.enabled = !useNear;
            }
        }
    }
}
