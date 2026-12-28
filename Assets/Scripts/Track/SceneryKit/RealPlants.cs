using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Photorealistic procedural vegetation meshes and roadside verge scatter for all worlds when
    /// <see cref="SceneryMeshBuilder.BakeSurfaces"/> is active. Uses <see cref="SceneryMeshBuilder.AddLeafCard"/>
    /// (submesh 1, <see cref="RealLook.Leaves"/>) paired with photo-surfaced bark/snow trunks and branches
    /// (submesh 0, <see cref="RealLook.Surface"/>).
    /// Never touches <see cref="UnityEngine.Random"/>.
    /// </summary>
    public static class RealPlants
    {
        // Leaf atlas card indices (REAL.md section 11).
        public const int CardFirBough = 0;
        public const int CardFirTip = 1;
        public const int CardPineTuft = 2;
        public const int CardLargeLeaves = 3;
        public const int CardSmallLeaves = 4;
        public const int CardFeatherLeaves = 5;
        public const int CardDenseLeaves = 6;
        public const int CardGrass = 7;
        public const int CardLongGrass = 8;
        public const int CardDryGrass = 9;
        public const int CardFern = 10;
        public const int CardBroadWeed = 11;
        public const int CardFlowers = 12;
        public const int CardReeds = 13;
        public const int CardGrain = 14;
        public const int CardBareTwigs = 15;

        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        static readonly Vector3 SunDir = new Vector3(0.45f, 0.72f, 0.52f).normalized;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Cache.Clear();
        }

        public static void ClearCache()
        {
            Cache.Clear();
        }

        static int Mod(int v, int m) => ((v % m) + m) % m;

        static Mesh GetOrCreate(string key, Func<Mesh> builder)
        {
            string cacheKey = key + "|R";
            Mesh mesh;
            if (Cache.TryGetValue(cacheKey, out mesh) && mesh != null)
                return mesh;

            mesh = builder();
            if (mesh != null)
            {
                mesh.name = "RealPlant_" + cacheKey;
                Cache[cacheKey] = mesh;
            }
            return mesh;
        }

        static void SetSurf(SceneryMeshBuilder b, int surface, float tint = 0.55f, bool turn = false, float shade = 0f)
        {
            b.Surface = surface;
            b.SurfaceTint = tint;
            b.SurfaceTurn = turn;
            b.SurfaceShade = shade;
        }

        // =====================================================================================
        //  PUBLIC CACHED REAL PLANT ACCESSORS (reusable across all world decorators/mesh kits)
        // =====================================================================================

        public static Mesh BroadleafTree(BroadleafSpecies species, int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("Broadleaf_" + species + "_" + v, () => BuildBroadleafTree(species, v));
        }

        public static Mesh ConiferTree(bool tall, int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate((tall ? "ConiferTall_" : "ConiferShort_") + v, () => BuildConiferTree(tall, v));
        }

        public static Mesh ForestTallConifer(int variant)
        {
            int v = Mod(variant, 4);
            return GetOrCreate("ForestTallConifer_" + v, () => BuildForestTallConifer(v));
        }

        public static Mesh ForestYoungConifer(int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("ForestYoungConifer_" + v, () => BuildForestYoungConifer(v));
        }

        public static Mesh ForestCanopyConifer(int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("ForestCanopyConifer_" + v, () => BuildForestCanopyConifer(v));
        }

        public static Mesh ForestCanopyBroadleaf(int variant)
        {
            int v = Mod(variant, 4);
            return GetOrCreate("ForestCanopyBroadleaf_" + v, () => BuildForestCanopyBroadleaf(v));
        }

        public static Mesh ForestFarTree(bool conifer, int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate((conifer ? "ForestFarConifer_" : "ForestFarBroadleaf_") + v,
                () => BuildForestFarTree(conifer, v));
        }

        public static Mesh MeadowFarBroadleaf(int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("MeadowFarBroadleaf_" + v, () => BuildMeadowFarBroadleaf(v));
        }

        public static Mesh SnowConifer(bool tall, int variant, bool far = false)
        {
            int v = Mod(variant, 3);
            string tag = far ? "SnowConiferFar_" : (tall ? "SnowConiferTall_" : "SnowConiferShort_");
            return GetOrCreate(tag + v, () => BuildSnowConifer(tall, v, far));
        }

        public static Mesh Pine(int variant, bool far = false)
        {
            int v = Mod(variant, 3);
            return GetOrCreate((far ? "PineFar_" : "Pine_") + v, () => BuildUmbrellaPine(v, far));
        }

        public static Mesh DatePalm(int variant, bool far = false)
        {
            int v = Mod(variant, 3);
            return GetOrCreate((far ? "DatePalmFar_" : "DatePalm_") + v, () => BuildPalm(v, tropicalCoconut: false, far: far));
        }

        public static Mesh CoconutPalm(int variant, bool far = false)
        {
            int v = Mod(variant, 4);
            return GetOrCreate((far ? "CoconutPalmFar_" : "CoconutPalm_") + v, () => BuildPalm(v, tropicalCoconut: true, far: far));
        }

        public static Mesh MangroveTree(int variant, bool far = false)
        {
            int v = Mod(variant, far ? 3 : 4);
            return GetOrCreate((far ? "MangroveFar_" : "Mangrove_") + v, () => BuildMangroveTree(v, far));
        }

        public static Mesh DeadTree(int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("DeadTree_" + v, () => BuildDeadTree(v));
        }

        public static Mesh BurntTree(int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("BurntTree_" + v, () => BuildBurntTree(v));
        }

        public static Mesh TrimmedHedgeSegment(int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("TrimmedHedge_" + v, () => BuildTrimmedHedgeSegment(v));
        }

        public static Mesh TrimmedHedgeEndCap()
        {
            return GetOrCreate("TrimmedHedgeEndCap", BuildTrimmedHedgeEndCap);
        }

        public static Mesh MeadowHedgerowBay(int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("MeadowHedgerow_" + v, () => BuildMeadowHedgerowBay(v));
        }

        public static Mesh GreenBush(int variant)
        {
            int v = Mod(variant, 4);
            return GetOrCreate("GreenBush_" + v, () => BuildBush(v, flowering: false));
        }

        public static Mesh FloweringBush(int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("FloweringBush_" + v, () => BuildBush(v, flowering: true));
        }

        public static Mesh DesertShrub(int variant)
        {
            int v = Mod(variant, 4);
            return GetOrCreate("DesertShrub_" + v, () => BuildDesertShrub(v));
        }

        public static Mesh Saguaro(int variant)
        {
            int v = Mod(variant, 4);
            return GetOrCreate("Saguaro_" + v, () => BuildSaguaro(v));
        }

        public static Mesh BarrelCactus(int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("BarrelCactus_" + v, () => BuildBarrelCactus(v));
        }

        public static Mesh PricklyPear(int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("PricklyPear_" + v, () => BuildPricklyPear(v));
        }

        /// <summary>Wind-beaten grass of the storm coast. Its tint is muted: untinted grass glows white under the dark sky.</summary>
        public static Mesh GrassTuft(int kind, int seed)
        {
            int k = Mathf.Clamp(kind, CardGrass, CardGrain);
            int v = Mod(seed, 6);
            Color tint = k == CardDryGrass ? new Color(0.46f, 0.44f, 0.33f) : new Color(0.50f, 0.56f, 0.42f);
            return GetOrCreate("GrassTuft_" + k + "_" + v, () => BuildGrassTuftCard(k, 74000 + k * 977 + v * 131, tint));
        }

        public static Mesh GreenGrassTuft(int variant, int paletteId)
        {
            int v = Mod(variant, 3);
            int p = Mod(paletteId, 3);
            return GetOrCreate("GreenGrass_" + p + "_" + v, () => BuildGreenGrassTuft(v, p));
        }

        public static Mesh DryGrassTuft(int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("DryGrass_" + v, () => BuildDryGrassTuft(v));
        }

        public static Mesh WildflowerClump(int variant)
        {
            int v = Mod(variant, 4);
            return GetOrCreate("Wildflower_" + v, () => BuildWildflowerClump(v));
        }

        public static Mesh Fern(int variant, bool giant = false)
        {
            int v = Mod(variant, 3);
            return GetOrCreate((giant ? "GiantFern_" : "Fern_") + v, () => BuildFern(v, giant));
        }

        public static Mesh ReedsAndCattails(int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("Reeds_" + v, () => BuildReedsAndCattails(v));
        }

        public static Mesh MushroomCluster(int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("Mushroom_" + v, () => BuildMushroomCluster(v));
        }

        public static Mesh HangingMoss(int variant)
        {
            int v = Mod(variant, 2);
            return GetOrCreate("HangingMoss_" + v, () => BuildHangingMoss(v));
        }

        public static Mesh Vine(int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("Vine_" + v, () => BuildVine(v));
        }

        public static Mesh CropClump(int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("CropClump_" + v, () => BuildCropClump(v));
        }

        public static Mesh Tumbleweed(int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("Tumbleweed_" + v, () => BuildTumbleweed(v));
        }

        // =====================================================================================
        //  ROADSIDE VERGE CHUNKS & SCATTER (Task 2 — <= 12 vertices per tuft, 20 m chunks, LODGroup)
        // =====================================================================================

        /// <summary>
        /// Bakes grass/flower tufts at <paramref name="spots"/> into a single mesh (at most 12 vertices
        /// per tuft) using leaf cards from <c>RealLeaves.png</c>. Returns null when <see cref="SceneryMeshBuilder.BakeSurfaces"/>
        /// is off or <paramref name="spots"/> is empty.
        /// </summary>
        public static Mesh VergeChunk(Vector3[] spots, int kind, int seed, Color tint)
        {
            if (!SceneryMeshBuilder.BakeSurfaces || spots == null || spots.Length == 0)
                return null;

            var b = new SceneryMeshBuilder();
            var rng = new System.Random(seed);
            int clampedKind = Mathf.Clamp(kind, 0, 15);
            Color baseTint = tint.a > 0.001f ? tint : Color.white;
            bool compactBalanced = LookSettings.Current == LookTier.Balanced;

            for (int i = 0; i < spots.Length; i++)
            {
                AddVergeTuftCards(b, spots[i], clampedKind, baseTint, rng, compactBalanced);
            }

            return b.ToMesh("VergeChunk_" + clampedKind + "_" + seed);
        }

        /// <summary>
        /// Scatters roadside grass, weeds, reeds, crops or wildflowers beside both sides of the track
        /// into ~20 m chunks with per-chunk <see cref="LODGroup"/> culling (70 m on Best, 40 m on Balanced),
        /// zero colliders and zero cast shadows. Uses its own <see cref="System.Random"/> and never touches
        /// <see cref="UnityEngine.Random"/>.
        /// <paramref name="from"/> and <paramref name="to"/> are lateral metres outside the road edge
        /// (<c>def.Width * 0.5f</c>).
        /// </summary>
        public static void Scatter(Transform parent, TrackDefinition def,
                                   List<Vector3> centers, List<Vector3> rights,
                                   float from, float to, int[] kinds, float perMetre, Color tint,
                                   Func<Vector3, float> groundY)
        {
            if (!SceneryMeshBuilder.BakeSurfaces || LookSettings.Current == LookTier.Classic)
                return;
            if (parent == null || def == null || centers == null || rights == null)
                return;
            int n = centers.Count;
            if (n < 4 || rights.Count < n || kinds == null || kinds.Length == 0 || perMetre <= 0f)
                return;

            float half = def.Width * 0.5f;
            float minOff = Mathf.Min(from, to);
            float maxOff = Mathf.Max(from, to);
            float density = Mathf.Min(perMetre, 10f);
            Color baseTint = tint.a > 0.001f ? tint : Color.white;
            bool isBest = LookSettings.Current == LookTier.Best;
            float cullDist = isBest ? 70f : 40f;
            bool compactBalanced = !isBest;

            int baseSeed = (def.Name != null ? def.Name.GetHashCode() : 37)
                         ^ ((int)def.Theme * 7919)
                         ^ (Mathf.RoundToInt(minOff * 100f) * 31)
                         ^ (Mathf.RoundToInt(maxOff * 100f) * 131)
                         ^ (kinds[0] * 977 + kinds.Length * 53);
            var rng = new System.Random(baseSeed);

            TrackField field = TrackTerrain.CurrentField;
            if (field != null && (field.CenterCount != n || field.TrackName != def.Name))
                field = null;
            float roadClear = half + Mathf.Max(0.35f, minOff * 0.92f);

            var rootGo = new GameObject("RealVerge_" + kinds[0]);
            rootGo.transform.SetParent(parent, false);
            Transform rootTr = rootGo.transform;

            const float chunkSpanMetres = 20f;
            var chunkSpots = new List<Vector3>(64);
            var chunkKinds = new List<int>(64);
            Material leafMat = RealLook.Leaves();

            for (int side = -1; side <= 1; side += 2)
            {
                float accumDist = 0f;
                float carryTufts = 0f;
                int chunkIndex = 0;
                chunkSpots.Clear();
                chunkKinds.Clear();

                for (int i = 0; i < n; i++)
                {
                    int iNext = (i + 1) % n;
                    Vector3 c0 = centers[i];
                    Vector3 c1 = centers[iNext];
                    Vector3 r0 = rights[i];
                    Vector3 r1 = rights[iNext];

                    Vector3 seg = c1 - c0;
                    float segLen = new Vector2(seg.x, seg.z).magnitude;
                    if (segLen < 0.05f) continue;

                    carryTufts += segLen * density;
                    int count = Mathf.FloorToInt(carryTufts);
                    carryTufts -= count;

                    for (int k = 0; k < count; k++)
                    {
                        float t = (k + (float)rng.NextDouble()) / Mathf.Max(1, count);
                        Vector3 center = Vector3.Lerp(c0, c1, t);
                        Vector3 right = Vector3.Lerp(r0, r1, t);
                        right.y = 0f;
                        if (right.sqrMagnitude < 1e-4f) right = Vector3.right;
                        else right.Normalize();

                        // Bias slightly denser closer to the road verge while filling naturally out to maxOff.
                        float uLat = (float)rng.NextDouble();
                        float lat = Mathf.Lerp(minOff, maxOff, uLat * (0.65f + 0.35f * uLat));
                        Vector3 pos = center + right * (side * (half + lat));

                        if (field != null)
                        {
                            if (!field.IsClearOfRoad(pos, roadClear)) continue;
                            if (!field.IsClearOfShortcut(pos, 2.4f)) continue;
                        }

                        float gy;
                        if (groundY != null)
                        {
                            gy = groundY(pos);
                            if (float.IsNaN(gy) || float.IsInfinity(gy)) continue;
                        }
                        else
                        {
                            gy = field != null ? field.SampleVisualY(pos.x, pos.z) : (center.y - 0.10f);
                        }

                        pos.y = gy;
                        chunkSpots.Add(pos);
                        chunkKinds.Add(kinds[rng.Next(kinds.Length)]);
                    }

                    accumDist += segLen;
                    bool lastSeg = (i == n - 1);
                    if ((accumDist >= chunkSpanMetres || lastSeg) && chunkSpots.Count > 0)
                    {
                        EmitVergeChunkObject(rootTr, chunkSpots, chunkKinds, kinds.Length == 1,
                            baseSeed + (side > 0 ? 50000 : 10000) + chunkIndex * 313,
                            baseTint, leafMat, cullDist, compactBalanced, side, chunkIndex);
                        chunkSpots.Clear();
                        chunkKinds.Clear();
                        accumDist = 0f;
                        chunkIndex++;
                    }
                }
            }
        }

        static void EmitVergeChunkObject(Transform parent, List<Vector3> worldSpots, List<int> spotKinds,
                                         bool singleKind, int seed, Color tint, Material leafMat,
                                         float cullDist, bool compactBalanced, int side, int chunkIdx)
        {
            int count = worldSpots.Count;
            if (count == 0) return;

            Vector3 sum = Vector3.zero;
            for (int i = 0; i < count; i++) sum += worldSpots[i];
            Vector3 pivot = sum / count;

            var localSpots = new Vector3[count];
            for (int i = 0; i < count; i++)
                localSpots[i] = worldSpots[i] - pivot;

            Mesh mesh;
            if (singleKind)
            {
                mesh = VergeChunk(localSpots, spotKinds[0], seed, tint);
            }
            else
            {
                var b = new SceneryMeshBuilder();
                var rng = new System.Random(seed);
                for (int i = 0; i < count; i++)
                    AddVergeTuftCards(b, localSpots[i], Mathf.Clamp(spotKinds[i], 0, 15), tint, rng, compactBalanced);
                mesh = b.ToMesh("VergeChunkMix_" + seed);
            }

            if (mesh == null || mesh.vertexCount == 0) return;

            var go = new GameObject((side < 0 ? "VergeL_" : "VergeR_") + chunkIdx);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pivot;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            RealMesh.SetMaterials(mr, mesh, leafMat);
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;

            var lodGroup = go.AddComponent<LODGroup>();
            lodGroup.SetLODs(new[] { new LOD(0.01f, new Renderer[] { mr }) });
            lodGroup.RecalculateBounds();
            float size = Mathf.Max(1.0f, lodGroup.size);
            float bias = Mathf.Max(0.25f, QualitySettings.lodBias);
            float relHeight = Mathf.Clamp((size * bias) / (cullDist * 1.1547f), 0.01f, 0.95f);
            lodGroup.SetLODs(new[] { new LOD(relHeight, new Renderer[] { mr }) });
        }

        /// <summary>
        /// Emits 1 grass/flower/weed/reed/grain tuft at <paramref name="spot"/> using at most 12 vertices
        /// (2 crossed bent cards = 12 verts, or 3 crossed flat cards = 12 verts, or 2 crossed flat cards = 8 verts on Balanced).
        /// Normals point cleanly upward so roadside grass catches soft even light.
        /// </summary>
        static void AddVergeTuftCards(SceneryMeshBuilder b, Vector3 spot, int card, Color baseTint,
                                      System.Random rng, bool compactBalanced)
        {
            float wMin, wMax, hMin, hMax, swayTop;
            bool preferBent;
            switch (card)
            {
                case CardLongGrass:
                    wMin = 0.72f; wMax = 1.06f; hMin = 0.62f; hMax = 0.98f; swayTop = 0.66f; preferBent = true; break;
                case CardDryGrass:
                    wMin = 0.64f; wMax = 0.96f; hMin = 0.44f; hMax = 0.76f; swayTop = 0.56f; preferBent = true; break;
                case CardFern:
                    wMin = 0.86f; wMax = 1.24f; hMin = 0.54f; hMax = 0.84f; swayTop = 0.50f; preferBent = true; break;
                case CardBroadWeed:
                    wMin = 0.66f; wMax = 0.98f; hMin = 0.38f; hMax = 0.64f; swayTop = 0.42f; preferBent = false; break;
                case CardFlowers:
                    wMin = 0.64f; wMax = 0.96f; hMin = 0.44f; hMax = 0.74f; swayTop = 0.52f; preferBent = false; break;
                case CardReeds:
                    wMin = 0.68f; wMax = 0.98f; hMin = 1.10f; hMax = 1.65f; swayTop = 0.72f; preferBent = true; break;
                case CardGrain:
                    wMin = 0.78f; wMax = 1.12f; hMin = 0.88f; hMax = 1.26f; swayTop = 0.65f; preferBent = true; break;
                default: // CardGrass (7) or fallback
                    wMin = 0.62f; wMax = 0.92f; hMin = 0.36f; hMax = 0.58f; swayTop = 0.48f; preferBent = false; break;
            }

            float w = SceneryNoise.Range(rng, wMin, wMax);
            float h = SceneryNoise.Range(rng, hMin, hMax);
            float baseAz = SceneryNoise.Range(rng, 0f, Mathf.PI * 2f);
            float shade = SceneryNoise.Range(rng, 0.04f, 0.16f);
            Color c = VaryLeafTint(baseTint, 0.07f, rng);

            Vector3 foot = spot - Vector3.up * 0.04f;
            Vector3 normalCentre = foot - Vector3.up * 8.0f;

            if (compactBalanced)
            {
                // 2 crossed flat cards = 8 vertices (strictly <= 12).
                for (int k = 0; k < 2; k++)
                {
                    float a = baseAz + k * (Mathf.PI * 0.5f) + SceneryNoise.Range(rng, -0.22f, 0.22f);
                    Vector3 side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (w * SceneryNoise.Range(rng, 0.92f, 1.08f));
                    Vector3 lean = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * (h * SceneryNoise.Range(rng, -0.14f, 0.14f));
                    Vector3 up = Vector3.up * (h * SceneryNoise.Range(rng, 0.92f, 1.08f)) + lean;
                    b.AddLeafCard(foot, up, side, card, c, normalCentre, 0f, swayTop, shade, bend: 0);
                }
            }
            else if (preferBent)
            {
                // 2 crossed curved cards (bend = 1 -> 6 verts each = 12 verts total).
                for (int k = 0; k < 2; k++)
                {
                    float a = baseAz + k * (Mathf.PI * 0.5f) + SceneryNoise.Range(rng, -0.24f, 0.24f);
                    Vector3 side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (w * SceneryNoise.Range(rng, 0.92f, 1.08f));
                    Vector3 lean = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * (h * SceneryNoise.Range(rng, -0.18f, 0.18f));
                    Vector3 up = Vector3.up * (h * SceneryNoise.Range(rng, 0.92f, 1.08f)) + lean;
                    b.AddLeafCard(foot, up, side, card, c, normalCentre, 0f, swayTop, shade, bend: 1);
                }
            }
            else
            {
                // 3 crossed cards at 60 deg intervals (bend = 0 -> 4 verts each = 12 verts total).
                for (int k = 0; k < 3; k++)
                {
                    float a = baseAz + k * (Mathf.PI / 3f) + SceneryNoise.Range(rng, -0.16f, 0.16f);
                    Vector3 side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (w * SceneryNoise.Range(rng, 0.90f, 1.08f));
                    Vector3 lean = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * (h * SceneryNoise.Range(rng, -0.16f, 0.16f));
                    Vector3 up = Vector3.up * (h * SceneryNoise.Range(rng, 0.90f, 1.08f)) + lean;
                    b.AddLeafCard(foot, up, side, card, c, normalCentre, 0f, swayTop, shade, bend: 0);
                }
            }
        }

        internal static Mesh BuildGrassTuftCard(int card, int seed, Color tint)
        {
            var b = new SceneryMeshBuilder();
            var rng = new System.Random(seed);
            AddVergeTuftCards(b, Vector3.zero, card, tint, rng, compactBalanced: false);
            return b.ToMesh("GrassTuft_" + card + "_" + seed);
        }

        // =====================================================================================
        //  1. REAL BROADLEAF TREES — root-flared curved bark trunk, 4-7 real carrying branches,
        //     40-90 leaf cards (cards 3, 4, 5) in separated clumps with sky gaps, crossed pairs
        // =====================================================================================

        internal static Mesh BuildBroadleafTree(BroadleafSpecies species, int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 51000 + (int)species * 1301 + variant * 317;
            var rng = new System.Random(seed);

            Color barkDark, barkLight;
            Color[] clumpTints;
            float trunkH, trunkBaseR, trunkTopR;
            int mainBranches;

            switch (species)
            {
                case BroadleafSpecies.Poplar:
                    barkDark  = new Color(0.32f, 0.29f, 0.24f);
                    barkLight = new Color(0.56f, 0.52f, 0.44f);
                    clumpTints = new[]
                    {
                        new Color(0.95f, 1.00f, 0.80f),
                        new Color(0.88f, 0.98f, 0.78f),
                        new Color(0.98f, 1.00f, 0.86f),
                        new Color(0.84f, 0.94f, 0.74f)
                    };
                    trunkH = 11.4f + variant * 0.55f;
                    trunkBaseR = 0.36f;
                    trunkTopR = 0.09f;
                    mainBranches = 6;
                    break;

                case BroadleafSpecies.Plane:
                    barkDark  = new Color(0.34f, 0.31f, 0.25f);
                    barkLight = new Color(0.60f, 0.56f, 0.46f);
                    clumpTints = new[]
                    {
                        new Color(0.90f, 0.98f, 0.82f),
                        new Color(0.84f, 0.94f, 0.78f),
                        new Color(0.96f, 1.00f, 0.84f),
                        new Color(0.82f, 0.92f, 0.74f)
                    };
                    trunkH = 3.7f + variant * 0.30f;
                    trunkBaseR = 0.50f;
                    trunkTopR = 0.25f;
                    mainBranches = 6 + (variant == 1 ? 1 : 0);
                    break;

                case BroadleafSpecies.Blossom:
                    barkDark  = new Color(0.24f, 0.16f, 0.13f);
                    barkLight = new Color(0.42f, 0.30f, 0.24f);
                    clumpTints = variant == 2
                        ? new[]
                        {
                            new Color(1.00f, 0.97f, 0.95f),
                            new Color(0.98f, 0.93f, 0.94f),
                            new Color(1.00f, 0.95f, 0.91f),
                            new Color(0.96f, 0.92f, 0.94f)
                        }
                        : new[]
                        {
                            new Color(1.00f, 0.84f, 0.90f),
                            new Color(1.00f, 0.90f, 0.93f),
                            new Color(0.99f, 0.78f, 0.86f),
                            new Color(1.00f, 0.87f, 0.91f)
                        };
                    trunkH = 2.95f + variant * 0.25f;
                    trunkBaseR = 0.39f;
                    trunkTopR = 0.19f;
                    mainBranches = 5 + (variant % 2);
                    break;

                default: // Oak
                    barkDark  = new Color(0.26f, 0.20f, 0.14f);
                    barkLight = new Color(0.46f, 0.36f, 0.26f);
                    clumpTints = new[]
                    {
                        new Color(0.88f, 0.97f, 0.80f),
                        new Color(0.82f, 0.93f, 0.76f),
                        new Color(0.94f, 1.00f, 0.82f),
                        new Color(0.86f, 0.95f, 0.74f)
                    };
                    trunkH = 3.25f + variant * 0.30f;
                    trunkBaseR = 0.52f;
                    trunkTopR = 0.26f;
                    mainBranches = 5 + (variant == 1 ? 1 : 0);
                    break;
            }

            // 1. Curved root-flared bark trunk (5 rings x 7 verts = 35 verts; smooth wrap-around Bark UV).
            float leanX = SceneryNoise.Range(rng, -0.36f, 0.36f);
            float leanZ = SceneryNoise.Range(rng, -0.36f, 0.36f);
            int trunkRings = species == BroadleafSpecies.Poplar ? 6 : 5;
            var trunkPts = new Vector3[trunkRings];
            var trunkRads = new float[trunkRings];
            for (int i = 0; i < trunkRings; i++)
            {
                float u = i / (float)(trunkRings - 1);
                float y = Mathf.Lerp(-0.55f, trunkH, u);
                float bend = Mathf.Sin(u * Mathf.PI * 0.82f);
                trunkPts[i] = new Vector3(leanX * bend, y, leanZ * bend);
                float flare = i == 0 ? 1.62f : (i == 1 ? 1.18f : 1.0f);
                trunkRads[i] = Mathf.Lerp(trunkBaseR, trunkTopR, Mathf.Pow(u, 0.74f)) * flare;
            }

            AddBarkLimb(b, trunkPts, trunkRads, segs: 6, RealLook.Bark, barkLight, barkDark, seed,
                rootFlareAmp: 0.18f, baseShade: 0.26f, topShade: 0.24f);

            // 2. One full crown: a dark heart, leaves all round it in uneven lumps, and a few boughs that lead into it.
            bool poplar = species == BroadleafSpecies.Poplar, blossom = species == BroadleafSpecies.Blossom, lime = species == BroadleafSpecies.Plane;
            float rx = poplar ? 1.75f : lime ? 3.45f : blossom ? 2.95f : 4.05f + variant * 0.15f;
            float ry = poplar ? 5.6f : lime ? 4.15f : blossom ? 2.45f : 3.35f + variant * 0.15f;
            float cy = poplar ? trunkH * 0.68f : trunkH + ry * (lime ? 0.72f : 0.66f);
            Vector3 crown = new Vector3(trunkPts[trunkRings - 1].x, cy, trunkPts[trunkRings - 1].z);
            float baseAz = SceneryNoise.Range(rng, 0f, Mathf.PI * 2f);
            Vector3 fork = poplar ? trunkPts[2] : trunkPts[trunkRings - 1] - Vector3.up * 0.30f;
            int boughs = poplar ? 0 : 4;
            for (int br = 0; br < boughs; br++)
            {
                float az = baseAz + br * Mathf.PI * 0.5f + SceneryNoise.Range(rng, -0.3f, 0.3f);
                Vector3 dir = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));
                Vector3 p1 = fork + dir * (rx * 0.26f) + Vector3.up * (ry * 0.24f);
                Vector3 p2 = fork + dir * (rx * 0.66f) + Vector3.up * (ry * SceneryNoise.Range(rng, 0.42f, 0.70f));
                float r0 = trunkTopR * 0.72f;
                AddBarkLimb(b, new[] { fork, p1, p2 }, new[] { r0, r0 * 0.60f, r0 * 0.22f },
                    segs: 4, RealLook.Bark, barkLight, barkDark, seed + 100 + br * 41,
                    rootFlareAmp: 0f, baseShade: 0.26f, topShade: 0.18f);
            }
            AddFullCrown(b, crown, rx, ry, poplar ? 30 : lime ? 34 : blossom ? 26 : 34, poplar ? 1.75f : blossom ? 1.95f : 2.35f,
                poplar ? CardSmallLeaves : blossom ? CardSmallLeaves : CardLargeLeaves, lime ? CardFeatherLeaves : blossom ? CardSmallLeaves : CardDenseLeaves,
                clumpTints, blossom ? new Color(0.86f, 0.96f, 0.76f) : Color.clear, lime ? 0.30f : poplar ? 0.12f : 0f, seed + 900, rng, bloom: blossom);

            SetSurf(b, 0);
            return b.ToMesh("Broadleaf_" + species + "_" + variant);
        }

        /// <summary>
        /// Leaves of a whole crown: cards spread evenly over an egg (<paramref name="egg"/> &gt; 0 = wider low down),
        /// pushed in and out in lumps, one lying along the surface and one standing out of it, around a dark heart.
        /// <paramref name="bloom"/>: a tree in flower, the accent being its first green leaves. <paramref name="far"/>: few big
        /// cards, so the ones standing out are short (long ones look like spikes) and the heart is only shade, never a black ball.
        /// </summary>
        static void AddFullCrown(SceneryMeshBuilder b, Vector3 c, float rx, float ry, int sites, float cardSize,
                                 int cardA, int cardB, Color[] tints, Color accent, float egg, int seed, System.Random rng,
                                 bool bloom = false, bool far = false)
        {
            // Dark heart, well inside the leaves.
            const int hs = 7;
            float[] hy = { -0.62f, -0.18f, 0.30f, 0.62f }, hr = { 0.30f, 0.60f, 0.56f, 0.22f };
            Color heartLow = bloom ? new Color(0.27f, 0.20f, 0.19f) : far ? new Color(0.080f, 0.115f, 0.050f) : new Color(0.045f, 0.065f, 0.030f);
            Color heartTop = bloom ? new Color(0.50f, 0.40f, 0.40f) : far ? new Color(0.150f, 0.210f, 0.085f) : new Color(0.085f, 0.125f, 0.050f);
            var hv = new Vector3[hy.Length * hs];
            var hc = new Color[hv.Length];
            var ht = new List<int>(hs * 24);
            for (int r = 0; r < hy.Length; r++)
                for (int j = 0; j < hs; j++)
                {
                    float a = j / (float)hs * Mathf.PI * 2f + r * 0.4f;
                    float w = hr[r] * rx * 0.94f * (0.88f + 0.24f * SceneryNoise.Hash(r, j, seed));
                    hv[r * hs + j] = c + new Vector3(Mathf.Cos(a) * w, hy[r] * ry, Mathf.Sin(a) * w);
                    hc[r * hs + j] = Color.Lerp(heartLow, heartTop, (hy[r] + 0.6f) / 1.2f);
                    if (r == hy.Length - 1) continue;
                    int jn = (j + 1) % hs, q = r * hs;
                    ht.Add(q + j); ht.Add(q + hs + j); ht.Add(q + hs + jn);
                    ht.Add(q + j); ht.Add(q + hs + jn); ht.Add(q + jn);
                }
            for (int j = 1; j < hs - 1; j++)
            {
                int top = (hy.Length - 1) * hs;
                ht.Add(top); ht.Add(top + j + 1); ht.Add(top + j);
                ht.Add(0); ht.Add(j); ht.Add(j + 1);
            }
            SetSurf(b, 0);
            b.AddSmoothIndexed(hv, hc, ht.ToArray());

            float turn = SceneryNoise.Range(rng, 0f, Mathf.PI * 2f);
            float outB = far ? 0.50f : 1f, sizeB = far ? 0.72f : 0.92f;
            for (int i = 0; i < sites; i++)
            {
                float yv = Mathf.Lerp(0.96f, -0.80f, (i + 0.5f) / sites);
                float a = turn + i * 2.39996f;
                float ring = Mathf.Sqrt(Mathf.Max(0f, 1f - yv * yv));
                Vector3 n = new Vector3(Mathf.Cos(a) * ring, yv, Mathf.Sin(a) * ring);
                float lump = 0.80f + 0.34f * SceneryNoise.Fbm3D(n.x * 1.9f + 7f, n.y * 1.9f + 3f, n.z * 1.9f + 5f, 2, seed);
                float wide = 1f + egg * (0.12f - yv) * 0.8f;
                Vector3 p = c + new Vector3(n.x * rx * wide, n.y * ry, n.z * rx * wide) * (lump * SceneryNoise.Range(rng, 0.76f, 0.92f));

                float h01 = Mathf.Clamp01((n.y + 0.8f) / 1.76f);
                float shade = Mathf.Clamp01(0.36f * (1f - h01) + (1.02f - lump) * 0.9f);
                float s = cardSize * SceneryNoise.Range(rng, 0.86f, 1.18f);
                float sway = Mathf.Lerp(0.20f, 0.62f, h01);
                Color tint = VaryLeafTint(ScaleRgb(tints[i % tints.Length], Mathf.Lerp(0.76f, 0.96f, h01)), 0.06f, rng);
                bool young = accent.a > 0f && i % 5 == 0;
                Color tintB = young ? VaryLeafTint(accent, 0.05f, rng) : tint;

                // A direction in the surface, turned at random so no two cards line up.
                Vector3 t = Vector3.Cross(Vector3.up, n);
                t = t.sqrMagnitude > 0.02f ? t.normalized : Vector3.right;
                Quaternion spin = Quaternion.AngleAxis(SceneryNoise.Range(rng, -40f, 40f), n);
                Vector3 side = spin * t, up = spin * Vector3.Cross(n, t).normalized;
                Vector3 upA = (up + n * SceneryNoise.Range(rng, -0.45f, 0.20f)).normalized * s;
                b.AddLeafCard(p - upA * 0.5f, upA, side * s, cardA, tint, c, sway * 0.7f, sway, shade, bend: 0, bloom: bloom ? 1f : 0f);

                Vector3 upB = (up * 0.75f + n * (SceneryNoise.Range(rng, 0.35f, 0.8f) * outB)).normalized * (s * sizeB);
                Vector3 sideB = (side * 0.45f + n * (0.75f * outB) + up * SceneryNoise.Range(rng, -0.4f, 0.4f)).normalized * (s * sizeB);
                b.AddLeafCard(p - upB * 0.42f, upB, sideB, cardB, tintB, c, sway * 0.7f, sway, Mathf.Clamp01(shade + 0.06f), bend: 0, bloom: bloom && !young ? 1f : 0f);
            }
            SetSurf(b, 0);
        }

        internal static Mesh BuildForestCanopyBroadleaf(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 56100 + variant * 421;
            var rng = new System.Random(seed);

            // Midground woodland Oak/Plane (~14 m tall, budget <= 218 verts -> ~48 wood + 38 cards = ~200 verts!).
            Color barkDark  = new Color(0.24f, 0.18f, 0.13f);
            Color barkLight = variant >= 2 ? new Color(0.50f, 0.46f, 0.37f) : new Color(0.42f, 0.33f, 0.23f);
            Color[] tints = variant == 3
                ? new[] { new Color(0.94f, 0.96f, 0.74f), new Color(0.86f, 0.92f, 0.70f) }
                : new[] { new Color(0.84f, 0.94f, 0.78f), new Color(0.78f, 0.90f, 0.74f) };

            float trunkH = 5.4f + variant * 0.55f;
            var trunkPts = new[]
            {
                new Vector3(0f, -0.80f, 0f),
                new Vector3(0.15f, trunkH * 0.5f, -0.10f),
                new Vector3(0.08f, trunkH + 2.3f, 0.12f)
            };
            AddBarkLimb(b, trunkPts, new[] { 0.62f, 0.40f, 0.18f }, segs: 4, RealLook.Bark, barkLight, barkDark, seed,
                rootFlareAmp: 0.14f, baseShade: 0.25f, topShade: 0.28f);

            Vector3 fork = new Vector3(0.10f, trunkH + 0.5f, 0.06f);
            AddFullCrown(b, fork + Vector3.up * 2.4f, 4.5f + (variant & 1) * 0.5f, 4.3f + (variant >> 1) * 0.4f, 19, 3.35f,
                CardLargeLeaves, CardDenseLeaves, tints, Color.clear, 0.18f, seed + 900, rng);

            SetSurf(b, 0);
            return b.ToMesh("ForestCanopyBroadleaf_" + variant);
        }

        // =====================================================================================
        //  2. REAL FIRS / CONIFERS — dense spruce cone from 6-10% height right up to the tip,
        //     dark inner cone (35% radius), 14-22 overlapping rings (7,6,5,4,3 cards), drooping
        //     10-25 deg boughs turning up at their ends, dark blue-green needles, small green tip
        // =====================================================================================

        static readonly Color FirBlueGreenA = new Color(0.56f, 0.69f, 0.85f); // cool dark Norway spruce blue-green
        static readonly Color FirBlueGreenB = new Color(0.51f, 0.64f, 0.80f); // deeper shaded spruce blue-green
        static readonly Color FirBlueGreenC = new Color(0.60f, 0.72f, 0.84f); // soft muted boreal blue-green

        internal static Mesh BuildConiferTree(bool tall, int variant)
        {
            int seed = (tall ? 54000 : 55000) + variant * 409;
            float totalH = tall
                ? (variant == 0 ? 13.5f : (variant == 1 ? 15.2f : 11.8f))
                : (variant == 0 ? 6.8f : (variant == 1 ? 8.0f : 5.8f));
            float baseCanopyY = totalH * (tall ? 0.08f : 0.07f);
            float maxRadius = tall
                ? (variant == 1 ? 3.25f : 2.95f)
                : (variant == 1 ? 2.45f : 2.15f);
            float trunkR = tall ? 0.36f : 0.25f;
            int rings = tall ? (variant == 1 ? 20 : 18) : (variant == 2 ? 14 : 16);
            int maxRingCards = tall ? (variant == 1 ? 7 : 6) : (variant == 2 ? 5 : 6);
            // Strictly <= 1.4x previous real vertex count (v2 short <= 285, tall <= 453/520).
            int maxTotalVerts = tall ? (variant == 1 ? 505 : 445) : (variant == 2 ? 280 : 345);

            // Use RealLook.Bark on general ConiferTree because SunnyMeadow/Farm load Bark (Forest loads both).
            return BuildFirCore((tall ? "ConiferTall_" : "ConiferShort_") + variant,
                totalH, baseCanopyY, maxRadius, trunkR, rings, maxRingCards, maxTotalVerts,
                barkLayer: RealLook.Bark, variant: variant, seed: seed,
                snowy: false, leanX: 0f, leanZ: 0f);
        }

        internal static Mesh BuildForestTallConifer(int variant)
        {
            int seed = 55600 + variant * 433;
            float totalH = variant == 0 ? 16.5f : (variant == 1 ? 20.5f : (variant == 2 ? 18.2f : 23.2f));
            float baseCanopyY = totalH * (variant == 3 ? 0.095f : 0.085f);
            float maxRadius = variant == 3 ? 4.35f : (variant == 1 ? 4.05f : 3.65f);
            float trunkR = totalH * 0.025f;
            float leanX = (SceneryNoise.Hash(variant, 3, seed) - 0.5f) * 0.45f;
            float leanZ = (SceneryNoise.Hash(variant, 7, seed) - 0.5f) * 0.45f;
            int rings = variant == 3 ? 22 : (variant == 1 ? 21 : 20);
            int maxTotalVerts = variant == 3 ? 560 : 500;

            return BuildFirCore("ForestTallConifer_" + variant,
                totalH, baseCanopyY, maxRadius, trunkR, rings, maxRingCards: 7, maxTotalVerts: maxTotalVerts,
                barkLayer: RealLook.PineBark, variant: variant, seed: seed,
                snowy: false, leanX: leanX, leanZ: leanZ);
        }

        internal static Mesh BuildForestYoungConifer(int variant)
        {
            int seed = 55800 + variant * 311;
            float totalH = variant == 0 ? 4.8f : (variant == 1 ? 6.4f : 7.8f);
            float baseCanopyY = totalH * 0.07f;
            float maxRadius = 1.65f + variant * 0.28f;
            int rings = 13 + variant;
            int maxRingCards = variant == 0 ? 5 : 6;
            int maxTotalVerts = variant == 0 ? 258 : 312;

            return BuildFirCore("ForestYoungConifer_" + variant,
                totalH, baseCanopyY, maxRadius, trunkR: 0.19f, rings: rings, maxRingCards: maxRingCards,
                maxTotalVerts: maxTotalVerts, barkLayer: RealLook.PineBark, variant: variant, seed: seed,
                snowy: false, leanX: 0f, leanZ: 0f);
        }

        internal static Mesh BuildForestCanopyConifer(int variant)
        {
            int seed = 55950 + variant * 379;
            float totalH = variant == 0 ? 16.5f : (variant == 1 ? 20.5f : 14.5f);
            float baseCanopyY = totalH * 0.09f;
            float maxRadius = variant == 1 ? 4.80f : 4.40f;

            return BuildFirCore("ForestCanopyConifer_" + variant,
                totalH, baseCanopyY, maxRadius, trunkR: 0.46f, rings: 14, maxRingCards: 5,
                maxTotalVerts: 268, barkLayer: RealLook.PineBark, variant: variant, seed: seed,
                snowy: false, leanX: 0f, leanZ: 0f);
        }

        internal static Mesh BuildSnowConifer(bool tall, int variant, bool far)
        {
            int seed = 71100 + variant * 317 + (tall ? 0 : 91) + (far ? 401 : 0);
            float totalH = tall ? (9.8f + variant * 1.15f) : (6.6f + variant * 0.75f);
            float baseR = tall ? (2.65f + (variant % 2) * 0.28f) : (2.45f + (variant % 2) * 0.22f);

            if (far)
                return BuildFarConifer("SnowConiferFar_" + variant, totalH, totalH * 0.07f, baseR, variant, seed, snowy: true);

            // 9-12 m tall spruce: 19-21 rings (right in 16-22); 6.6-8.1 m short spruce: 15-17 rings.
            int rings = tall ? (15 + variant) : (12 + variant);
            int maxTotalVerts = tall ? 470 : 360;
            return BuildFirCore((tall ? "SnowConiferTall_" : "SnowConiferShort_") + variant,
                totalH, totalH * 0.075f, baseR, trunkR: 0.34f, rings: rings, maxRingCards: 6,
                maxTotalVerts: maxTotalVerts, barkLayer: RealLook.PineBark, variant: variant, seed: seed,
                snowy: true, leanX: 0f, leanZ: 0f);
        }

        static int SpruceRingCardCount(float u, int maxRingCards)
        {
            if (maxRingCards >= 7)
            {
                if (u < 0.20f) return 7;
                if (u < 0.42f) return 6;
                if (u < 0.64f) return 5;
                if (u < 0.84f) return 4;
                return 3;
            }
            if (maxRingCards == 6)
            {
                if (u < 0.26f) return 6;
                if (u < 0.54f) return 5;
                if (u < 0.80f) return 4;
                return 3;
            }
            if (u < 0.34f) return 5;
            if (u < 0.72f) return 4;
            return 3;
        }

        static Mesh BuildFirCore(string meshName, float totalH, float baseCanopyY, float maxRadius, float trunkR,
                                 int rings, int maxRingCards, int maxTotalVerts, int barkLayer, int variant, int seed,
                                 bool snowy, float leanX, float leanZ)
        {
            var b = new SceneryMeshBuilder();
            var rng = new System.Random(seed);

            Color barkDark  = new Color(0.20f, 0.14f, 0.10f);
            Color barkLight = new Color(0.38f, 0.27f, 0.20f);
            Color firTintA  = variant == 1 ? FirBlueGreenB : FirBlueGreenA;
            Color firTintB  = variant == 2 ? FirBlueGreenC : FirBlueGreenB;
            Color snowTint  = new Color(0.90f, 0.94f, 0.99f);

            float tipH = Mathf.Clamp(totalH * 0.085f, 0.45f, 1.05f);
            float topRingY = totalH - tipH * 0.42f;
            float canopySpan = Mathf.Max(1.0f, topRingY - baseCanopyY);

            // 1. Short lower bark trunk entering cleanly into the base of the dark inner cone (~10 verts).
            float trunkTopY = baseCanopyY + Mathf.Min(1.25f, canopySpan * 0.16f);
            float trunkTopU = Mathf.Clamp01(trunkTopY / Mathf.Max(1f, totalH));
            var trunkPts = new[]
            {
                new Vector3(0f, -0.60f, 0f),
                new Vector3(leanX * trunkTopU, trunkTopY, leanZ * trunkTopU)
            };
            var trunkRads = new[] { trunkR * 1.45f, trunkR * 0.84f };
            AddBarkLimb(b, trunkPts, trunkRads, segs: 4, barkLayer, barkLight, barkDark, seed,
                rootFlareAmp: 0.14f, baseShade: 0.26f, topShade: 0.45f);

            // 2. Dark deep-green inner cone (35% of outer radius) right up to the tip so no sky shows through the middle (~17 verts).
            AddInnerSpruceCone(b, baseCanopyY - 0.10f, topRingY + 0.14f, maxRadius * 0.35f, leanX, leanZ, segs: 5);

            // 3. Precompute graduated ring heights (~0.45 m spacing low down -> ~0.20 m spacing near top)
            //    and ring card counts (7, 6, 5, 4, 3).
            int ringCount = Mathf.Max(6, rings);
            var ringYs = new float[ringCount];
            var ringUs = new float[ringCount];
            var ringCounts = new int[ringCount];

            float totalWeight = 0f;
            var segWeights = new float[ringCount - 1];
            for (int r = 0; r < ringCount - 1; r++)
            {
                float t = r / (float)Mathf.Max(1, ringCount - 2);
                segWeights[r] = Mathf.Lerp(0.45f, 0.20f, t);
                totalWeight += segWeights[r];
            }

            float accum = 0f;
            int totalBoughCards = 0;
            for (int r = 0; r < ringCount; r++)
            {
                float u = r == 0 ? 0f : (accum / Mathf.Max(1e-4f, totalWeight));
                ringUs[r] = u;
                ringYs[r] = baseCanopyY + u * canopySpan;
                ringCounts[r] = SpruceRingCardCount(u, maxRingCards);
                totalBoughCards += ringCounts[r];
                if (r < ringCount - 1) accum += segWeights[r];
            }

            // Spend vertex budget to bend (droop + upturned end) as many lower/mid rings as fit <= maxTotalVerts.
            int estPadVerts = snowy ? 55 : 0;
            int baseVerts = 27 + totalBoughCards * 4 + 8 + estPadVerts;
            int bendBudgetCards = Mathf.Max(0, (maxTotalVerts - baseVerts) / 2);
            int bentCardsSoFar = 0;
            int snowPadCount = 0;
            int maxSnowPads = snowy ? (totalH > 8.5f ? 11 : 7) : 0;

            for (int r = 0; r < ringCount; r++)
            {
                float u = ringUs[r];
                float yRing = ringYs[r];
                int count = ringCounts[r];
                bool useBend = (bentCardsSoFar + count <= bendBudgetCards);
                if (useBend) bentCardsSoFar += count;

                float leanU = Mathf.Clamp01(yRing / Mathf.Max(1f, totalH));
                float cx = leanX * leanU;
                float cz = leanZ * leanU;

                // Smooth linear-conical taper: outer radius falls evenly right down to 0.15 m at the tip.
                float outerR = Mathf.Lerp(maxRadius, 0.15f, Mathf.Pow(u, 0.94f));
                float innerConeR = Mathf.Lerp(maxRadius * 0.35f, 0.04f, u);
                float footR = innerConeR * 0.48f;
                float ringRot = r * 2.39996f + variant * 0.73f;
                float snowProb = Mathf.Lerp(0.34f, 0.66f, u);

                for (int k = 0; k < count; k++)
                {
                    float az = ringRot + (k / (float)count) * (Mathf.PI * 2f) + SceneryNoise.Range(rng, -0.18f, 0.18f);
                    Vector3 outDir = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));
                    Vector3 rightDir = new Vector3(-outDir.z, 0f, outDir.x);

                    float boughLen = Mathf.Max(0.15f, (outerR - footR * 0.42f) * SceneryNoise.Range(rng, 0.94f, 1.06f));

                    // Boughs droop 10-25 deg; bent boughs start slightly steeper so AddLeafCard's upward bend turns their outer ends up.
                    float droopDeg = Mathf.Lerp(23f, 11f, u) + SceneryNoise.Range(rng, -2.0f, 2.0f);
                    float chordDeg = useBend ? (droopDeg + 6.0f) : droopDeg;
                    float chordRad = chordDeg * Mathf.Deg2Rad;
                    Vector3 boughDir = (outDir * Mathf.Cos(chordRad) - Vector3.up * Mathf.Sin(chordRad)).normalized;
                    Vector3 boughUp = Vector3.Cross(rightDir, boughDir).normalized;

                    // Wide enough to touch & slightly overlap neighbouring boughs around every ring.
                    float rMid = footR + boughLen * 0.65f;
                    float neighborArc = (2f * Mathf.PI * rMid) / count;
                    float cardW = Mathf.Clamp(Mathf.Max(boughLen * 0.98f, neighborArc * 1.42f), boughLen * 0.90f, boughLen * 1.80f);

                    // Alternating 3D roll (23-32 deg) interlocks neighbouring sprays and eliminates thin edge-on flat plates.
                    float rollRad = (((k + r) & 1) == 0 ? 1f : -1f) * SceneryNoise.Range(rng, 0.40f, 0.56f);
                    Vector3 cardSide = (rightDir * Mathf.Cos(rollRad) + boughUp * Mathf.Sin(rollRad)) * cardW;

                    Vector3 foot = new Vector3(cx, yRing + SceneryNoise.Range(rng, -0.04f, 0.04f), cz) + outDir * footR;
                    Vector3 upVec = boughDir * boughLen;

                    float swayBase = Mathf.Lerp(0.05f, 0.26f, u);
                    float swayTip = Mathf.Lerp(0.28f, 0.68f, u);
                    float sunAlign = Mathf.Clamp01(Vector3.Dot(outDir, SunDir) * 0.5f + 0.5f);

                    if (snowy)
                    {
                        bool snowBough = SceneryNoise.Hash(r * 23 + k, seed, 19) < snowProb;
                        if (snowBough)
                        {
                            // Frosted pale snow tint focused on outer upper side (lower normalCentre boosts normal.y for LeafReal snow cover).
                            Color st = Color.Lerp(firTintA, snowTint, Mathf.Lerp(0.45f, 0.74f, u));
                            st = VaryLeafTint(st, 0.03f, rng);
                            float shade = Mathf.Clamp01(Mathf.Lerp(0.20f, 0.03f, u) + (1f - sunAlign) * 0.12f);
                            Vector3 nc = new Vector3(cx, yRing - Mathf.Max(0.42f, boughLen * 0.95f), cz);
                            b.AddLeafCard(foot + Vector3.up * 0.04f, upVec, cardSide, CardFirBough, st,
                                nc, swayBase, swayTip, shade, bend: useBend ? 1 : 0);

                            // Thin sculpted Snow pad on only some thick lower/mid snowy boughs (green remains visible below).
                            if (snowPadCount < maxSnowPads && boughLen > 0.85f && u < 0.76f
                                && SceneryNoise.Hash(r * 31 + k, seed, 43) < 0.22f)
                            {
                                Vector3 padCenter = foot + upVec * 0.54f + Vector3.up * (useBend ? 0.11f : 0.06f);
                                AddBoughSnowPad(b, padCenter, outDir, rightDir,
                                    len: boughLen * 0.48f, halfW: boughLen * 0.20f, thick: 0.11f * (1f - u * 0.28f));
                                snowPadCount++;
                            }
                        }
                        else
                        {
                            // Deep dark blue-green spruce boughs staying clearly visible underneath & between snowy boughs.
                            Color gt = VaryLeafTint(((r + k) & 1) == 0 ? firTintA : firTintB, 0.04f, rng);
                            float shade = Mathf.Clamp01(Mathf.Lerp(0.36f, 0.14f, u) + (1f - sunAlign) * 0.14f);
                            Vector3 nc = new Vector3(cx, yRing - Mathf.Max(0.24f, boughLen * 0.36f), cz);
                            b.AddLeafCard(foot - Vector3.up * 0.03f, upVec, cardSide, CardFirBough, gt,
                                nc, swayBase, swayTip, shade, bend: useBend ? 1 : 0);
                        }
                    }
                    else
                    {
                        Color col = VaryLeafTint(((r + k) & 1) == 0 ? firTintA : firTintB, 0.045f, rng);
                        float shade = Mathf.Clamp01(Mathf.Lerp(0.34f, 0.08f, u) + (1f - sunAlign) * 0.14f);
                        Vector3 nc = new Vector3(cx, yRing - Mathf.Max(0.32f, boughLen * 0.68f), cz);
                        b.AddLeafCard(foot, upVec, cardSide, CardFirBough, col,
                            nc, swayBase, swayTip, shade, bend: useBend ? 1 : 0);
                    }
                }
            }

            // 4. Small upright green shoot rooted inside the top rings (never a giant floating white tuft!).
            float tipW = tipH * 0.56f;
            float tipFootY = topRingY - tipH * 0.32f;
            Vector3 tipFoot = new Vector3(leanX, tipFootY, leanZ);
            // Keep tip clearly blue-green even on SnowConifer (only light snow dusting on the upper tip via LeafReal shader).
            Color tipCol = snowy ? new Color(0.62f, 0.75f, 0.88f) : VaryLeafTint(firTintA, 0.03f, rng);
            Vector3 tipNormCentre = new Vector3(leanX, tipFootY + tipH * 0.35f, leanZ);
            float tipShade = snowy ? 0.06f : 0.08f;

            for (int c = 0; c < 2; c++)
            {
                float a = variant * 0.7f + c * (Mathf.PI * 0.5f);
                Vector3 side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * tipW;
                b.AddLeafCard(tipFoot, Vector3.up * tipH, side, CardFirTip, tipCol,
                    tipNormCentre, swayFoot: 0.32f, swayTop: 0.70f, shade: tipShade, bend: 0);
            }

            SetSurf(b, 0);
            return b.ToMesh(meshName);
        }

        static void AddInnerSpruceCone(SceneryMeshBuilder b, float yBot, float yTop, float baseRadius,
                                       float leanX, float leanZ, int segs)
        {
            const int rings = 3;
            int totalVerts = rings * segs + 2; // rings + apex + base center
            var verts = new Vector3[totalVerts];
            var cols = new Color[totalVerts];

            Color darkBot = new Color(0.030f, 0.062f, 0.058f);
            Color darkMid = new Color(0.044f, 0.086f, 0.078f);
            Color darkTop = new Color(0.058f, 0.110f, 0.095f);

            float[] uFrac = { 0.0f, 0.36f, 0.72f };
            float[] rMul  = { 1.0f, 0.70f, 0.34f };
            Color[] rCols = { darkBot, darkMid, darkTop };

            for (int r = 0; r < rings; r++)
            {
                float u = uFrac[r];
                float y = Mathf.Lerp(yBot, yTop, u);
                float cx = leanX * Mathf.Lerp(0.08f, 0.82f, u);
                float cz = leanZ * Mathf.Lerp(0.08f, 0.82f, u);
                float rad = baseRadius * rMul[r];
                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f) + r * 0.35f;
                    verts[r * segs + j] = new Vector3(cx + Mathf.Cos(a) * rad, y, cz + Mathf.Sin(a) * rad);
                    cols[r * segs + j] = rCols[r];
                }
            }

            int apexIdx = rings * segs;
            int baseIdx = apexIdx + 1;
            verts[apexIdx] = new Vector3(leanX, yTop, leanZ);
            cols[apexIdx] = darkTop;
            verts[baseIdx] = new Vector3(leanX * 0.08f, yBot, leanZ * 0.08f);
            cols[baseIdx] = darkBot;

            var tris = new int[(rings - 1) * segs * 6 + segs * 6];
            int ti = 0;
            for (int r = 0; r < rings - 1; r++)
            {
                int r0 = r * segs;
                int r1 = (r + 1) * segs;
                for (int j = 0; j < segs; j++)
                {
                    int jn = (j + 1) % segs;
                    tris[ti++] = r0 + j; tris[ti++] = r1 + j; tris[ti++] = r1 + jn;
                    tris[ti++] = r0 + j; tris[ti++] = r1 + jn; tris[ti++] = r0 + jn;
                }
            }
            int lastRow = (rings - 1) * segs;
            for (int j = 0; j < segs; j++)
            {
                int jn = (j + 1) % segs;
                tris[ti++] = apexIdx; tris[ti++] = lastRow + jn; tris[ti++] = lastRow + j;
                tris[ti++] = baseIdx; tris[ti++] = j; tris[ti++] = jn;
            }

            SetSurf(b, 0, shade: 0.48f);
            b.AddSmoothIndexed(verts, cols, tris);
            SetSurf(b, 0);
        }

        static void AddBoughSnowPad(SceneryMeshBuilder b, Vector3 center, Vector3 outDir, Vector3 rightDir,
                                    float len, float halfW, float thick)
        {
            // Thin 5-vert, 4-tri smooth snow pad (welds cleanly to 5 verts with RealLook.Snow).
            Color snowTop = new Color(0.94f, 0.97f, 0.99f);
            Color snowRim = new Color(0.82f, 0.89f, 0.96f);

            SetSurf(b, RealLook.Snow, tint: 0.58f, turn: false, shade: 0.04f);
            Vector3 crest = center + Vector3.up * thick;
            Vector3 back  = center - outDir * (len * 0.48f) + Vector3.up * (thick * 0.20f);
            Vector3 left  = center - rightDir * halfW;
            Vector3 front = center + outDir * (len * 0.52f) - Vector3.up * (thick * 0.25f);
            Vector3 right = center + rightDir * halfW;

            var verts = new[] { crest, back, left, front, right };
            var cols  = new[] { snowTop, snowRim, snowRim, snowRim, snowRim };
            // Verified +Y upward winding for rightDir = (-outDir.z, 0, outDir.x).
            var tris = new[]
            {
                0, 1, 4,
                0, 4, 3,
                0, 3, 2,
                0, 2, 1
            };
            b.AddSmoothIndexed(verts, cols, tris, normalUpBias: 0.35f);
            SetSurf(b, 0);
        }

        // =====================================================================================
        //  3. REAL UMBRELLA PINE — bare lower trunk, high spreading limbs, umbrella of card 2 tufts
        // =====================================================================================

        internal static Mesh BuildUmbrellaPine(int variant, bool far)
        {
            var b = new SceneryMeshBuilder();
            int seed = 73100 + variant * 419 + (far ? 500 : 0);
            var rng = new System.Random(seed);

            Color barkDark  = new Color(0.28f, 0.17f, 0.12f);
            Color barkLight = new Color(0.52f, 0.33f, 0.22f);
            Color[] pineTints =
            {
                new Color(0.74f, 0.84f, 0.72f),
                new Color(0.68f, 0.79f, 0.68f),
                new Color(0.79f, 0.87f, 0.74f)
            };

            float totalH = variant == 0 ? 11.2f : (variant == 1 ? 12.8f : 9.8f);
            float forkH = totalH * 0.62f; // bare lower 62% of trunk!
            float leanX = SceneryNoise.Range(rng, -0.75f, 0.75f);
            float leanZ = SceneryNoise.Range(rng, -0.55f, 0.55f);

            // 1. Bare curved reddish-brown PineBark trunk with root flare.
            int trunkRings = far ? 3 : 5;
            var trunkPts = new Vector3[trunkRings];
            var trunkRads = new float[trunkRings];
            for (int i = 0; i < trunkRings; i++)
            {
                float u = i / (float)(trunkRings - 1);
                float y = Mathf.Lerp(-0.65f, forkH, u);
                float bend = Mathf.Pow(u, 1.25f);
                trunkPts[i] = new Vector3(leanX * bend, y, leanZ * bend);
                float flare = i == 0 ? 1.50f : 1.0f;
                trunkRads[i] = Mathf.Lerp(0.42f, 0.22f, u) * flare;
            }
            AddBarkLimb(b, trunkPts, trunkRads, far ? 4 : 5, RealLook.PineBark, barkLight, barkDark, seed,
                rootFlareAmp: 0.14f, baseShade: 0.24f, topShade: 0.28f);

            Vector3 fork = trunkPts[trunkRings - 1];
            Vector3 crownCenter = fork + Vector3.up * (totalH * 0.22f);
            float crownMinY = fork.y + 0.5f;
            float crownMaxY = totalH + 0.9f;

            if (far)
            {
                // Far umbrella pine: 12 overlapping varied-angle card 2 tufts seated directly on the fork top.
                AddBarkLimb(b, new[] { fork, crownCenter }, new[] { 0.18f, 0.08f }, segs: 3,
                    RealLook.PineBark, barkLight, barkDark, seed + 61,
                    rootFlareAmp: 0f, baseShade: 0.28f, topShade: 0.20f);
                const int farCards = 12;
                for (int i = 0; i < farCards; i++)
                {
                    bool centerCard = i < 3;
                    float a = i * 2.39996f + variant * 0.6f;
                    float dist = centerCard ? SceneryNoise.Range(rng, 0.15f, 0.75f) : SceneryNoise.Range(rng, 1.15f, 2.45f);
                    float yOff = centerCard ? SceneryNoise.Range(rng, 0.25f, 0.85f) : SceneryNoise.Range(rng, -0.15f, 0.65f);
                    Vector3 center = crownCenter + new Vector3(Mathf.Cos(a) * dist, yOff, Mathf.Sin(a) * dist);
                    float yaw = a + SceneryNoise.Range(rng, -0.85f, 0.85f);
                    Vector3 tiltDir = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw));
                    Vector3 upVec = (Vector3.up * SceneryNoise.Range(rng, 0.58f, 0.92f) + tiltDir * SceneryNoise.Range(rng, 0.35f, 0.78f)).normalized
                                  * SceneryNoise.Range(rng, 2.3f, 3.0f);
                    Vector3 sideVec = new Vector3(-Mathf.Sin(yaw), SceneryNoise.Range(rng, -0.22f, 0.22f), Mathf.Cos(yaw)).normalized
                                    * SceneryNoise.Range(rng, 2.7f, 3.5f);
                    b.AddLeafCard(center - upVec * 0.42f, upVec, sideVec, CardPineTuft,
                        VaryLeafTint(pineTints[i % pineTints.Length], 0.05f, rng),
                        crownCenter, 0.20f, 0.62f, shade: centerCard ? 0.08f : 0.22f, bend: 0);
                }
                SetSurf(b, 0);
                return b.ToMesh("PineFar_" + variant);
            }

            // 2. 5 spreading high umbrella boughs + 1 central leader carrying the flat-topped needle canopy.
            const int limbs = 5;
            float baseAz = SceneryNoise.Range(rng, 0f, Mathf.PI * 2f);
            var padCenters = new List<Vector3>(limbs + 2);
            for (int br = 0; br < limbs; br++)
            {
                float a = baseAz + (br / (float)limbs) * (Mathf.PI * 2f) + SceneryNoise.Range(rng, -0.25f, 0.25f);
                Vector3 outDir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float spread = SceneryNoise.Range(rng, 2.05f, 3.05f);
                float rise = SceneryNoise.Range(rng, 1.75f, 2.55f);

                Vector3 p1 = fork + outDir * (spread * 0.52f) + Vector3.up * (rise * 0.62f);
                Vector3 p2 = fork + outDir * spread + Vector3.up * rise;
                AddBarkLimb(b, new[] { fork, p1, p2 }, new[] { 0.18f, 0.11f, 0.05f }, segs: 4,
                    RealLook.PineBark, barkLight, barkDark, seed + 80 + br * 31,
                    rootFlareAmp: 0f, baseShade: 0.28f, topShade: 0.16f);

                padCenters.Add(p2 + outDir * 0.28f + Vector3.up * 0.22f);
            }
            // Central upward leader carrying the two interior crown pads (no floating tufts over the fork).
            Vector3 leaderTip = crownCenter + Vector3.up * 0.35f;
            AddBarkLimb(b, new[] { fork, Vector3.Lerp(fork, leaderTip, 0.55f), leaderTip },
                new[] { 0.17f, 0.11f, 0.06f }, segs: 3, RealLook.PineBark, barkLight, barkDark, seed + 290,
                rootFlareAmp: 0f, baseShade: 0.28f, topShade: 0.18f);
            padCenters.Add(leaderTip + new Vector3(0.45f, 0.30f, -0.35f));
            padCenters.Add(leaderTip + new Vector3(-0.55f, 0.15f, 0.45f));

            // 3. Umbrella of 56 crossed card 2 (PineTuft) needle pads with lush overlap & varied angles.
            for (int c = 0; c < padCenters.Count; c++)
            {
                Color ct = pineTints[c % pineTints.Length];
                AddPineUmbrellaClump(b, padCenters[c], 1.82f, pairs: 4, ct, crownCenter, 4.4f, crownMinY, crownMaxY, rng);
            }

            SetSurf(b, 0);
            return b.ToMesh("Pine_" + variant);
        }

        // =====================================================================================
        //  4. REAL FAR TREES — 11 to 24 big crossed cards over a simple bark trunk
        // =====================================================================================

        internal static Mesh BuildForestFarTree(bool conifer, int variant)
        {
            int seed = (conifer ? 56300 : 56450) + variant * 353;
            if (conifer)
            {
                float totalH = variant == 0 ? 17.5f : (variant == 1 ? 21.5f : 15.5f);
                float maxR = variant == 1 ? 5.4f : 4.8f;
                return BuildFarConifer("ForestFarConifer_" + variant, totalH, totalH * 0.08f, maxR, variant, seed, snowy: false);
            }
            else
            {
                Color[] tints = variant == 2
                    ? new[] { new Color(0.92f, 0.96f, 0.74f), new Color(0.84f, 0.92f, 0.72f) }
                    : new[] { new Color(0.82f, 0.94f, 0.78f), new Color(0.76f, 0.88f, 0.74f) };
                return BuildFarBroadleaf("ForestFarBroadleaf_" + variant, trunkH: 7.2f, crownY: 10.6f,
                    crownRX: 5.8f, crownRY: 4.3f, tints, blossomPink: false, variant, seed);
            }
        }

        internal static Mesh BuildMeadowFarBroadleaf(int variant)
        {
            int seed = 56600 + variant * 367;
            bool blossom = (variant == 2);
            Color[] tints = blossom
                ? new[] { new Color(1.00f, 0.86f, 0.91f), new Color(0.99f, 0.80f, 0.87f), new Color(1.00f, 0.90f, 0.93f) }
                : (variant == 1
                    ? new[] { new Color(0.90f, 0.98f, 0.80f), new Color(0.84f, 0.94f, 0.76f) }
                    : new[] { new Color(0.84f, 0.95f, 0.78f), new Color(0.78f, 0.90f, 0.74f) });
            return BuildFarBroadleaf("MeadowFarBroadleaf_" + variant, trunkH: 5.2f, crownY: 7.6f,
                crownRX: 4.6f, crownRY: 3.4f, tints, blossomPink: blossom, variant, seed);
        }

        static Mesh BuildFarConifer(string meshName, float totalH, float baseY, float maxR,
                                    int variant, int seed, bool snowy)
        {
            var b = new SceneryMeshBuilder();
            var rng = new System.Random(seed);

            Color barkDark = new Color(0.18f, 0.13f, 0.09f);
            Color barkLight = new Color(0.34f, 0.24f, 0.17f);
            Color firTintA = variant == 1 ? FirBlueGreenB : FirBlueGreenA;
            Color firTintB = variant == 2 ? FirBlueGreenC : FirBlueGreenB;
            Color snowTint = new Color(0.86f, 0.91f, 0.97f);

            // Short stub trunk only below canopy + dark inner cone so a bare trunk NEVER shows!
            AddBarkLimb(b, new[] { new Vector3(0f, -1.2f, 0f), new Vector3(0f, baseY + 0.8f, 0f) },
                new[] { 0.56f, 0.34f }, segs: 4, RealLook.PineBark, barkLight, barkDark, seed,
                rootFlareAmp: 0f, baseShade: 0.24f, topShade: 0.42f);
            AddInnerSpruceCone(b, baseY - 0.10f, totalH * 0.92f, maxR * 0.32f, 0f, 0f, segs: 5);

            float span = Mathf.Max(1.0f, totalH - baseY);
            Vector3 crownCenter = new Vector3(0f, baseY + span * 0.32f, 0f);

            // 1. 3 crossed tall full-height spruce cone cards (CardFirTip) at 0, 60, 120 deg — full solid cone silhouette!
            for (int c = 0; c < 3; c++)
            {
                float a = variant * 0.65f + c * (Mathf.PI / 3f);
                Vector3 side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (maxR * 1.92f);
                bool frostedCard = snowy && (c == 1);
                Color col = frostedCard ? Color.Lerp(firTintA, snowTint, 0.34f) : VaryLeafTint(c == 0 ? firTintA : firTintB, 0.04f, rng);
                Vector3 nc = frostedCard
                    ? new Vector3(0f, baseY - span * 0.20f, 0f)
                    : new Vector3(0f, baseY + span * 0.42f, 0f);
                b.AddLeafCard(new Vector3(0f, baseY - 0.15f, 0f), Vector3.up * (span + 0.30f), side,
                    CardFirTip, col, nc, swayFoot: 0.08f, swayTop: 0.48f, shade: frostedCard ? 0.08f : 0.18f, bend: 0);
            }

            // 2. 8 big overlapping drooping boughs (2 staggered tiers of 4) for lush 3D volume from elevated views too.
            float[] tierUs = { 0.08f, 0.40f };
            float[] tierRMul = { 1.04f, 0.66f };
            for (int t = 0; t < 2; t++)
            {
                float u = tierUs[t];
                float y = baseY + u * span;
                float r = maxR * tierRMul[t];
                float rot = t * 0.785f + variant * 0.9f;

                for (int k = 0; k < 4; k++)
                {
                    float a = rot + (k / 4f) * (Mathf.PI * 2f);
                    Vector3 outDir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Vector3 rightDir = new Vector3(-outDir.z, 0f, outDir.x);
                    Vector3 boughDir = (outDir * 0.94f - Vector3.up * 0.34f).normalized;
                    Vector3 boughUp = Vector3.Cross(rightDir, boughDir).normalized;
                    float roll = ((k + t) & 1) == 0 ? 0.38f : -0.38f;
                    Vector3 cardSide = (rightDir * Mathf.Cos(roll) + boughUp * Mathf.Sin(roll)) * (r * 1.48f);
                    Vector3 foot = new Vector3(0f, y, 0f) + outDir * (maxR * 0.12f);

                    bool frosted = snowy && (t == 1 || (k & 1) == 0);
                    Color col = frosted ? Color.Lerp(firTintA, snowTint, 0.62f) : VaryLeafTint(firTintB, 0.04f, rng);
                    Vector3 nc = frosted
                        ? new Vector3(0f, y - r * 0.90f, 0f)
                        : new Vector3(0f, y - r * 0.36f, 0f);
                    b.AddLeafCard(foot, boughDir * r, cardSide, CardFirBough, col, nc,
                        swayFoot: 0.10f, swayTop: 0.44f, shade: frosted ? 0.08f : Mathf.Lerp(0.32f, 0.16f, u), bend: 0);
                }
            }

            SetSurf(b, 0);
            return b.ToMesh(meshName);
        }

        static Mesh BuildFarBroadleaf(string meshName, float trunkH, float crownY, float crownRX, float crownRY,
                                      Color[] tints, bool blossomPink, int variant, int seed)
        {
            var b = new SceneryMeshBuilder();
            var rng = new System.Random(seed);

            Color barkDark = new Color(0.24f, 0.18f, 0.13f);
            Color barkLight = new Color(0.42f, 0.32f, 0.22f);

            AddBarkLimb(b, new[] { new Vector3(0f, -1.0f, 0f), new Vector3(0f, trunkH + 1.2f, 0f) },
                new[] { 0.52f, 0.24f }, segs: 4, RealLook.Bark, barkLight, barkDark, seed,
                rootFlareAmp: 0f, baseShade: 0.22f, topShade: 0.28f);

            // The same full crown with twelve pairs of bigger cards. With fewer pairs the dark heart shows through the holes.
            AddFullCrown(b, new Vector3(0.2f, trunkH + crownRY * 0.42f, 0.1f), crownRX * 0.86f, crownRY * 1.12f, 12, crownRX * 0.94f,
                blossomPink ? CardSmallLeaves : CardDenseLeaves, CardDenseLeaves, tints, blossomPink ? new Color(0.86f, 0.96f, 0.76f) : Color.clear,
                0.15f, seed + 900, rng, bloom: blossomPink, far: true);

            SetSurf(b, 0);
            return b.ToMesh(meshName);
        }

        // =====================================================================================
        //  5. REAL DATE & COCONUT PALMS — ringed PalmBark trunk, 14-20 curved fronds from card 5/10,
        //     dead fronds hanging below, coconuts/dates
        // =====================================================================================

        internal static Mesh BuildPalm(int variant, bool tropicalCoconut, bool far)
        {
            var b = new SceneryMeshBuilder();
            int seed = (tropicalCoconut ? 67200 : 66800) + variant * 521 + (far ? 900 : 0);
            var rng = new System.Random(seed);

            // Lean strictly along local +Z so radial beach/oasis groves never cross trunks!
            Color barkDark = tropicalCoconut ? new Color(0.38f, 0.30f, 0.22f) : new Color(0.35f, 0.26f, 0.17f);
            Color barkSun  = tropicalCoconut ? new Color(0.64f, 0.54f, 0.39f) : new Color(0.60f, 0.47f, 0.31f);
            Color nutCol   = tropicalCoconut ? new Color(0.36f, 0.23f, 0.12f) : new Color(0.76f, 0.45f, 0.14f);

            float height = tropicalCoconut
                ? (variant == 0 ? 11.2f : (variant == 1 ? 12.6f : (variant == 2 ? 9.6f : 8.6f)))
                : (variant == 0 ? 10.6f : (variant == 1 ? 12.4f : 9.4f));
            float leanAmt = tropicalCoconut
                ? (variant == 0 ? 2.15f : (variant == 1 ? 1.55f : (variant == 2 ? 2.40f : 1.75f)))
                : (variant == 0 ? 1.35f : (variant == 1 ? 0.95f : 1.75f));

            // 1. Ringed trunk with PalmBark photo surface (stepped leaf-scar collar rings).
            int rings = far ? 5 : 9;
            int segs = far ? 5 : 6;
            Vector3 crownPos = Vector3.zero;
            float trunkV = 0f;

            for (int r = 0; r < rings; r++)
            {
                float u0 = r / (float)rings;
                float u1 = (r + 1) / (float)rings;
                float y0 = Mathf.Lerp(-0.55f, height, u0);
                float y1 = Mathf.Lerp(-0.55f, height, u1);
                float b0 = Mathf.Pow(u0, 0.85f) * Mathf.Sin(u0 * Mathf.PI * 0.68f) * leanAmt;
                float b1 = Mathf.Pow(u1, 0.85f) * Mathf.Sin(u1 * Mathf.PI * 0.68f) * leanAmt;

                Vector3 p0 = new Vector3(0f, y0, b0);
                Vector3 p1 = new Vector3(0f, y1, b1);
                float flare0 = r == 0 ? 1.34f : 1.0f;
                float shaftR0 = Mathf.Lerp(0.41f, 0.21f, Mathf.Pow(u0, 0.65f)) * flare0;
                float shaftR1 = Mathf.Lerp(0.41f, 0.21f, Mathf.Pow(u1, 0.65f));
                // Stepped palm leaf-scar collar lip on each segment.
                float rBot = shaftR0 * (far ? 0.96f : 0.91f);
                float rTop = shaftR1 * (far ? 1.04f : 1.09f);

                Vector3 axis = p1 - p0;
                float segLen = Mathf.Max(0.05f, axis.magnitude);
                Vector3 tan = axis / segLen;
                Vector3 nrm = Vector3.Cross(Vector3.right, tan).normalized;
                Vector3 bn  = Vector3.Cross(tan, nrm).normalized;

                float rMid = 0.5f * (rBot + rTop);
                float v0 = trunkV;
                float v1 = trunkV + segLen;
                trunkV = v1;

                float ringShade = r == 0 ? 0.22f : (r == rings - 1 ? 0.24f : 0.04f);
                SetSurf(b, RealLook.PalmBark, tint: 0.58f, turn: false, shade: ringShade);

                Color cBot = Color.Lerp(barkDark, barkSun, u0 * 0.45f);
                Color cTop = Color.Lerp(barkSun, new Color(0.78f, 0.68f, 0.50f), 0.16f);

                var botPts = new Vector3[segs];
                var topPts = new Vector3[segs];
                var dirs = new Vector3[segs];
                for (int j = 0; j < segs; j++)
                {
                    float ang = (j / (float)segs) * (Mathf.PI * 2f) + (far ? 0f : (r & 1) * (Mathf.PI / segs));
                    Vector3 d = nrm * Mathf.Cos(ang) + bn * Mathf.Sin(ang);
                    dirs[j] = d;
                    botPts[j] = p0 + d * rBot;
                    topPts[j] = p1 + d * rTop;
                }

                float circ = Mathf.PI * 2f * rMid;
                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    float uA = (j / (float)segs) * circ;
                    float uB = ((j + 1) / (float)segs) * circ;
                    // Verified outward quad order: (bot[j], bot[jNext], top[jNext], top[j]) when bn = Cross(tan, nrm).
                    b.AddSmoothQuadWithUV(botPts[j], botPts[jNext], topPts[jNext], topPts[j],
                        dirs[j], dirs[jNext], dirs[jNext], dirs[j],
                        cBot, cBot, cTop, cTop,
                        new Vector2(uA, v0), new Vector2(uB, v0), new Vector2(uB, v1), new Vector2(uA, v1));
                }

                crownPos = p1;
            }

            // 2. Crown heart + coconuts / hanging date clusters on near palms.
            if (!far)
            {
                SetSurf(b, 0);
                for (int cIdx = 0; cIdx < 3; cIdx++)
                {
                    float a = cIdx * 2.1f + variant * 0.65f;
                    Vector3 cp = crownPos + new Vector3(Mathf.Cos(a) * 0.40f, -0.34f, Mathf.Sin(a) * 0.40f);
                    Vector3 cr = tropicalCoconut ? new Vector3(0.21f, 0.25f, 0.21f) : new Vector3(0.22f, 0.36f, 0.22f);
                    FoliageMeshes.AddSmoothBerryOrNut(b, cp, cr,
                        Palette.Darker(nutCol, 0.36f), nutCol, Palette.Lighter(nutCol, 0.16f), sway01: 0.12f);
                }
            }

            // 3. Curved palm fronds cut from card 5 (FeatherLeaves) or card 10 (Fern) + dead fronds hanging below!
            SetSurf(b, 0);
            // Place normalCentre slightly below crownPos so frond normals face warmly upward & bend direction stays consistent.
            Vector3 crownCenter = crownPos - Vector3.up * 0.55f;
            int mainCard = tropicalCoconut ? CardFern : CardFeatherLeaves;
            int altCard  = tropicalCoconut ? CardFeatherLeaves : CardFern;

            Color greenSun  = tropicalCoconut ? new Color(0.95f, 1.00f, 0.84f) : new Color(0.92f, 0.95f, 0.80f);
            Color greenMid  = tropicalCoconut ? new Color(0.84f, 0.96f, 0.78f) : new Color(0.84f, 0.88f, 0.74f);
            Color greenDeep = tropicalCoconut ? new Color(0.74f, 0.88f, 0.72f) : new Color(0.76f, 0.82f, 0.68f);
            Color deadCol   = new Color(0.86f, 0.68f, 0.44f); // dry golden-brown hanging dead fronds

            if (far)
            {
                // Far palm: 10 arched green fronds with alternating 3D roll + 2 dry hanging fronds = 12 big cards.
                for (int f = 0; f < 10; f++)
                {
                    float az = (f / 10f) * (Mathf.PI * 2f) + variant * 0.5f;
                    bool upper = (f & 1) == 0;
                    float len = upper ? SceneryNoise.Range(rng, 3.0f, 3.6f) : SceneryNoise.Range(rng, 3.5f, 4.3f);
                    float pitch = upper ? SceneryNoise.Range(rng, 0.30f, 0.58f) : SceneryNoise.Range(rng, -0.32f, 0.04f);
                    float roll = ((f & 1) == 0 ? 1f : -1f) * 0.28f;
                    AddRealPalmFrond(b, crownPos + Vector3.up * (upper ? 0.14f : 0.02f), az, len, pitch,
                        width: len * 0.44f, rollRad: roll, card: mainCard, tint: upper ? greenSun : greenMid,
                        crownCenter: crownCenter, shade: upper ? 0.08f : 0.24f, swayTop: 0.68f);
                }
                for (int d = 0; d < 2; d++)
                {
                    float az = d * Mathf.PI + variant * 0.9f + 0.4f;
                    Vector3 outDir = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));
                    Vector3 sideDir = new Vector3(-outDir.z, 0f, outDir.x);
                    Vector3 upVec = (outDir * 0.42f - Vector3.up * 0.90f).normalized * 2.1f;
                    b.AddLeafCard(crownPos - Vector3.up * 0.14f, upVec, sideDir * 0.85f,
                        CardFeatherLeaves, deadCol, crownCenter, 0.08f, 0.40f, shade: 0.42f, bend: 0);
                }
                return b.ToMesh((tropicalCoconut ? "CoconutPalmFar_" : "DatePalmFar_") + variant);
            }

            // Near palm: 18..19 clean single curved fronds (strictly within 14..20, zero split-tip artifacts) + 5 dead hanging fronds!
            int tierACount = 5;
            int tierBCount = tropicalCoconut ? 8 : 7;
            int tierCCount = tropicalCoconut ? 6 : 6;
            int deadCount  = 5;

            // Dead hanging fronds tucked underneath the crown heart.
            for (int f = 0; f < deadCount; f++)
            {
                float az = (f / (float)deadCount) * (Mathf.PI * 2f) + variant * 0.7f + SceneryNoise.Range(rng, -0.22f, 0.22f);
                Vector3 outDir = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));
                Vector3 sideDir = new Vector3(-outDir.z, 0f, outDir.x);
                float len = SceneryNoise.Range(rng, 1.85f, 2.55f);
                Vector3 dir = (outDir * SceneryNoise.Range(rng, 0.32f, 0.52f) - Vector3.up * 0.88f).normalized;
                b.AddLeafCard(crownPos - Vector3.up * 0.16f + outDir * 0.14f, dir * len,
                    sideDir * SceneryNoise.Range(rng, 0.68f, 0.92f),
                    CardFeatherLeaves, VaryLeafTint(deadCol, 0.06f, rng), crownCenter,
                    0.06f, 0.44f, shade: 0.44f, bend: 1);
            }

            // Tier A: young upright inner fronds.
            for (int f = 0; f < tierACount; f++)
            {
                float az = (f / (float)tierACount) * (Mathf.PI * 2f) + variant * 0.35f + SceneryNoise.Range(rng, -0.20f, 0.20f);
                float len = SceneryNoise.Range(rng, 2.65f, 3.35f);
                float pitch = SceneryNoise.Range(rng, 0.65f, 1.05f);
                float roll = ((f & 1) == 0 ? 1f : -1f) * SceneryNoise.Range(rng, 0.22f, 0.38f);
                AddRealPalmFrond(b, crownPos + Vector3.up * 0.20f, az, len, pitch,
                    width: len * 0.38f, rollRad: roll, card: mainCard, tint: VaryLeafTint(greenSun, 0.05f, rng),
                    crownCenter: crownCenter, shade: 0.06f, swayTop: 0.82f);
            }

            // Tier B: main sweeping arching fronds with alternating 3D roll so fronds read richly from every camera angle.
            for (int f = 0; f < tierBCount; f++)
            {
                float az = (f / (float)tierBCount) * (Mathf.PI * 2f) + 0.28f + variant * 0.55f + SceneryNoise.Range(rng, -0.16f, 0.16f);
                float len = SceneryNoise.Range(rng, 3.55f, 4.45f);
                float pitch = SceneryNoise.Range(rng, -0.04f, 0.26f);
                float roll = ((f & 1) == 0 ? 1f : -1f) * SceneryNoise.Range(rng, 0.28f, 0.44f);
                int card = (f % 3 == 0) ? altCard : mainCard;
                AddRealPalmFrond(b, crownPos + Vector3.up * 0.08f, az, len, pitch,
                    width: len * 0.42f, rollRad: roll, card: card, tint: VaryLeafTint(greenMid, 0.06f, rng),
                    crownCenter: crownCenter, shade: 0.16f, swayTop: 0.90f);
            }

            // Tier C: older lower drooping fronds framing the underside of the crown.
            for (int f = 0; f < tierCCount; f++)
            {
                float az = (f / (float)tierCCount) * (Mathf.PI * 2f) + 0.52f + variant * 0.21f + SceneryNoise.Range(rng, -0.18f, 0.18f);
                float len = SceneryNoise.Range(rng, 3.30f, 4.15f);
                float pitch = SceneryNoise.Range(rng, -0.52f, -0.24f);
                float roll = ((f & 1) == 0 ? -1f : 1f) * SceneryNoise.Range(rng, 0.24f, 0.40f);
                AddRealPalmFrond(b, crownPos - Vector3.up * 0.02f, az, len, pitch,
                    width: len * 0.42f, rollRad: roll, card: mainCard, tint: VaryLeafTint(greenDeep, 0.06f, rng),
                    crownCenter: crownCenter, shade: 0.30f, swayTop: 0.92f);
            }

            return b.ToMesh((tropicalCoconut ? "CoconutPalm_" : "DatePalm_") + variant);
        }

        static void AddRealPalmFrond(SceneryMeshBuilder b, Vector3 crownOrigin, float az,
                                     float len, float pitch, float width, float rollRad,
                                     int card, Color tint, Vector3 crownCenter, float shade, float swayTop)
        {
            Vector3 outDir = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));
            Vector3 sideDir = new Vector3(-outDir.z, 0f, outDir.x);
            Vector3 frondDir = (outDir + Vector3.up * pitch).normalized;
            Vector3 frondUp = Vector3.Cross(sideDir, frondDir).normalized;
            Vector3 rolledSide = (sideDir * Mathf.Cos(rollRad) + frondUp * Mathf.Sin(rollRad)) * width;
            Vector3 foot = crownOrigin + outDir * 0.08f;

            b.AddLeafCard(foot, frondDir * len, rolledSide, card, tint,
                crownCenter, swayFoot: 0.12f, swayTop: swayTop, shade: shade, bend: 1);
        }

        // =====================================================================================
        //  6. REAL SWAMP MANGROVE / CYPRESS, DEAD TREES & BURNT TREES
        // =====================================================================================

        internal static Mesh BuildMangroveTree(int variant, bool far)
        {
            var b = new SceneryMeshBuilder();
            int seed = (far ? 78600 : 78100) + variant * 383;
            var rng = new System.Random(seed);

            Color barkWet = new Color(0.18f, 0.16f, 0.12f);
            Color barkMid = new Color(.31f,.27f,.21f);
            Color leafTintA = new Color(0.82f, 0.90f, 0.72f);
            Color leafTintB = new Color(0.76f, 0.86f, 0.68f);
            Color mossTint  = new Color(0.84f, 0.90f, 0.74f);

            float trunkH = 4.65f + variant * .61f;
            float leanX = SceneryNoise.Range(rng, -1.15f, 1.15f);
            float leanZ = SceneryNoise.Range(rng, -1.05f, 1.05f);
            float twistAz = SceneryNoise.Range(rng, 0f, Mathf.PI * 2f);

            // 1. Twisted bark trunk with a flared, buried foot.
            int tRings = far ? 4 : 7;
            var trunkPts = new Vector3[tRings];
            var trunkRads = new float[tRings];
            for (int i = 0; i < tRings; i++)
            {
                float u = i / (float)(tRings - 1);
                float y = Mathf.Lerp(-.84f, trunkH, u);
                float bend = Mathf.Sin(u * Mathf.PI * 0.78f);
                trunkPts[i] = new Vector3(
                    leanX * bend + Mathf.Cos(twistAz + u * 2.0f) * 0.38f * Mathf.Sin(u * Mathf.PI),
                    y,
                    leanZ * bend + Mathf.Sin(twistAz + u * 2.0f) * 0.38f * Mathf.Sin(u * Mathf.PI));
                trunkRads[i] = Mathf.Lerp(.6f,.21f,u) + .38f*Mathf.Pow(1-u,5);
            }
            AddBarkLimb(b, trunkPts, trunkRads, far ? 4 : 5, RealLook.Bark, barkMid, barkWet, seed,
                rootFlareAmp: 0.12f, baseShade: 0.36f, topShade: 0.28f);

            // 2. Arched mangrove stilt roots plunging into mud/water (-1.20 m).
            int rootCount = far ? 3 : 6;
            float rootBaseAz = SceneryNoise.Range(rng, 0f, Mathf.PI * 2f);
            for (int r = 0; r < rootCount; r++)
            {
                float a = rootBaseAz + (r / (float)rootCount) * (Mathf.PI * 2f) + SceneryNoise.Range(rng, -0.25f, 0.25f);
                Vector3 outDir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float reach = SceneryNoise.Range(rng, 1.36f, 2.54f);
                Vector3 r0 = Vector3.Lerp(trunkPts[0],trunkPts[tRings/2],SceneryNoise.Range(rng,.38f,.76f));
                Vector3 r1 = r0 + outDir * (reach * .3f) - Vector3.up * .12f;
                Vector3 r2 = outDir * (reach * .77f) + Vector3.up * .11f;
                Vector3 r3 = outDir * reach - Vector3.up * .92f;
                AddBarkLimb(b, new[] { r0, r1, r2, r3 }, new[] { .33f, .23f, .15f, .07f },
                    segs: 4, RealLook.Bark, barkMid, barkWet, seed + 100 + r * 41,
                    rootFlareAmp: 0f, baseShade: 0.20f, topShade: 0.48f);
            }

            Vector3 fork = trunkPts[tRings - 1] - Vector3.up * 0.35f;
            Vector3 crownCenter = fork + Vector3.up * 1.44f;
            float minY = fork.y - 1.0f;
            float maxY = fork.y + 5.6f;

            if (far)
            {
                // Far mangrove: 9 varied-angle tilted dome cards + 3 hanging moss strips = 12 cards (never a vertical fence!).
                for (int k = 0; k < 9; k++)
                {
                    bool topCard = k < 3;
                    float a = k * 2.39996f + variant;
                    float d = topCard ? SceneryNoise.Range(rng, 0.25f, 1.05f) : SceneryNoise.Range(rng, 1.45f, 2.85f);
                    float yOff = topCard ? SceneryNoise.Range(rng, 0.75f, 1.45f) : SceneryNoise.Range(rng, -0.35f, 0.95f);
                    Vector3 pos = crownCenter + new Vector3(Mathf.Cos(a) * d, yOff, Mathf.Sin(a) * d);
                    float yaw = a + SceneryNoise.Range(rng, -0.80f, 0.80f);
                    Vector3 dir = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw));
                    Vector3 side = new Vector3(-Mathf.Sin(yaw), SceneryNoise.Range(rng, -0.22f, 0.22f), Mathf.Cos(yaw)).normalized * 3.5f;
                    Vector3 up = (Vector3.up * SceneryNoise.Range(rng, 0.58f, 0.92f) + dir * SceneryNoise.Range(rng, 0.28f, 0.72f)).normalized * 2.95f;
                    b.AddLeafCard(pos - up * 0.48f, up, side, CardDenseLeaves,
                        (k & 1) == 0 ? leafTintA : leafTintB, crownCenter, 0.16f, 0.45f,
                        shade: topCard ? 0.10f : 0.28f, bend: 0);
                }
                for (int m = 0; m < 3; m++)
                {
                    float a = m * 2.094f + variant * 0.7f;
                    Vector3 top = crownCenter + new Vector3(Mathf.Cos(a) * 2.2f, 0.35f, Mathf.Sin(a) * 2.2f);
                    Vector3 side = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * 0.95f;
                    b.AddLeafCard(top, -Vector3.up * 3.0f, side, CardBareTwigs, mossTint,
                        crownCenter, 0.08f, 0.58f, shade: 0.22f, bend: 0);
                }
                SetSurf(b, 0);
                return b.ToMesh("MangroveTreeFar_" + variant);
            }

            // 3. 4 crooked spreading limbs + 1 central leader + weeping leaf clumps + hanging Spanish moss curtains!
            var clumpCenters = new List<Vector3>(6);
            for (int br = 0; br < 4; br++)
            {
                float a = rootBaseAz + 0.45f + br * (Mathf.PI * 0.5f) + SceneryNoise.Range(rng, -0.32f, 0.32f);
                Vector3 outDir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 sideDir = new Vector3(-outDir.z, 0f, outDir.x);
                float reach = SceneryNoise.Range(rng, 2.35f, 3.25f);
                float rise = SceneryNoise.Range(rng, 0.75f, 2.15f);
                Vector3 p1 = fork + outDir * (reach * 0.52f) + sideDir * SceneryNoise.Range(rng, -0.45f, 0.45f) + Vector3.up * (rise * 0.72f + 0.30f);
                Vector3 p2 = fork + outDir * reach + Vector3.up * rise;
                AddBarkLimb(b, new[] { fork, p1, p2 }, new[] { 0.22f, 0.14f, 0.07f }, segs: 4,
                    RealLook.Bark, barkMid, barkWet, seed + 300 + br * 37,
                    rootFlareAmp: 0f, baseShade: 0.28f, topShade: 0.16f);

                clumpCenters.Add(p2 + Vector3.up * 0.45f);

                // 2 hanging Spanish moss drapes per bough (downward cards).
                for (int m = 0; m < 2; m++)
                {
                    Vector3 anchor = m == 0 ? (p1 - Vector3.up * 0.08f) : (p2 + outDir * 0.55f - Vector3.up * 0.14f);
                    float mLen = SceneryNoise.Range(rng, 1.15f, 2.4f);
                    float mW = SceneryNoise.Range(rng, 0.42f, 0.67f);
                    float ma = a + m * 1.1f;
                    Vector3 mSide = new Vector3(Mathf.Cos(ma), 0f, Mathf.Sin(ma)) * mW;
                    b.AddLeafCard(anchor, -Vector3.up * mLen, mSide,
                        m == 0 ? CardBareTwigs : CardFeatherLeaves,
                        VaryLeafTint(mossTint, 0.05f, rng), crownCenter, 0.08f, 0.74f, shade: 0.24f, bend: 1);
                }
            }
            // Central upward leader carrying the upper crown clump (zero floating top clump!).
            Vector3 topLeaderEnd = crownCenter + Vector3.up * 0.85f;
            AddBarkLimb(b, new[] { fork, Vector3.Lerp(fork, topLeaderEnd, 0.5f), topLeaderEnd },
                new[] { 0.20f, 0.13f, 0.07f }, segs: 3, RealLook.Bark, barkMid, barkWet, seed + 520,
                rootFlareAmp: 0f, baseShade: 0.28f, topShade: 0.18f);
            clumpCenters.Add(topLeaderEnd + Vector3.up * 0.18f);

            for (int c = 0; c < clumpCenters.Count; c++)
            {
                AddLeafClump(b, clumpCenters[c], 2.32f, pairCount: 6, CardSmallLeaves, CardFeatherLeaves,
                    (c & 1) == 0 ? leafTintA : leafTintB, crownCenter, 5.2f, minY, maxY, rng);
            }

            SetSurf(b, 0);
            return b.ToMesh("MangroveTree_" + variant);
        }

        internal static Mesh BuildDeadTree(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 10400 + variant * 353;
            var rng = new System.Random(seed);

            Color barkSun  = new Color(0.66f, 0.60f, 0.51f); // sun-bleached weathered driftwood grey-tan
            Color barkDark = new Color(0.36f, 0.29f, 0.23f);
            Color twigTint = new Color(0.86f, 0.80f, 0.70f);

            float height = SceneryNoise.Range(rng, 3.6f, 4.8f);
            float trunkR = SceneryNoise.Range(rng, 0.23f, 0.29f);
            float twistAngle = SceneryNoise.Range(rng, 0f, Mathf.PI * 2f);

            const int trunkCount = 6;
            var trunkPts = new Vector3[trunkCount];
            var trunkRads = new float[trunkCount];
            for (int i = 0; i < trunkCount; i++)
            {
                float u = i / (float)(trunkCount - 1);
                float bendX = Mathf.Sin(u * 2.5f + variant * 1.1f) * 0.45f * u;
                float bendZ = Mathf.Cos(u * 2.1f + twistAngle) * 0.38f * u;
                trunkPts[i] = new Vector3(bendX, Mathf.Lerp(-0.40f, height, u), bendZ);
                float flare = i == 0 ? 1.62f : (i == 1 ? 1.16f : 1.0f);
                trunkRads[i] = Mathf.Lerp(trunkR, 0.045f, Mathf.Pow(u, 0.82f)) * flare;
            }
            AddBarkLimb(b, trunkPts, trunkRads, segs: 5, RealLook.Bark, barkSun, barkDark, seed,
                rootFlareAmp: 0.16f, baseShade: 0.22f, topShade: 0.08f, tintStrength: 0.45f);

            Vector3 crownCenter = new Vector3(0f, height * 0.72f, 0f);
            const int mainBranches = 4;
            for (int br = 0; br < mainBranches; br++)
            {
                int attachIdx = Mathf.Clamp(2 + (br % 3), 2, trunkCount - 2);
                Vector3 start = trunkPts[attachIdx];
                float az = twistAngle + br * 1.62f + SceneryNoise.Range(rng, -0.35f, 0.35f);
                Vector3 dir = new Vector3(Mathf.Cos(az), SceneryNoise.Range(rng, 0.38f, 0.82f), Mathf.Sin(az)).normalized;
                float len = SceneryNoise.Range(rng, 1.35f, 2.25f);
                float r0 = trunkRads[attachIdx] * 0.74f;

                var brPts = new Vector3[4];
                var brRads = new float[4];
                Vector3 cur = start;
                Vector3 stepDir = dir;
                for (int k = 0; k < 4; k++)
                {
                    float u = k / 3f;
                    brPts[k] = cur;
                    brRads[k] = Mathf.Lerp(r0, 0.025f, u);
                    stepDir = (stepDir + new Vector3(
                        SceneryNoise.Range(rng, -0.36f, 0.36f),
                        SceneryNoise.Range(rng, -0.10f, 0.32f),
                        SceneryNoise.Range(rng, -0.36f, 0.36f))).normalized;
                    cur += stepDir * (len * 0.33f);
                }
                AddBarkLimb(b, brPts, brRads, segs: 4, RealLook.Bark, barkSun, barkDark, seed + br * 79,
                    rootFlareAmp: 0f, baseShade: 0.14f, topShade: 0.04f, tintStrength: 0.45f);

                // Crossed BareTwigs (card 15) at each dead branch end for fine realistic skeletal twigs!
                Vector3 tipDir = (brPts[3] - brPts[2]).normalized;
                Vector3 perpA = Vector3.Cross(Vector3.up, tipDir);
                if (perpA.sqrMagnitude < 1e-4f) perpA = Vector3.right;
                else perpA.Normalize();
                Vector3 perpB = Vector3.Cross(tipDir, perpA).normalized;

                float twigLen = SceneryNoise.Range(rng, 0.95f, 1.45f);
                float twigW = twigLen * 0.78f;
                Vector3 foot = brPts[2] + (brPts[3] - brPts[2]) * 0.55f;
                b.AddLeafCard(foot, tipDir * twigLen, perpA * twigW, CardBareTwigs, twigTint,
                    crownCenter, swayFoot: 0.02f, swayTop: 0.14f, shade: 0.10f, bend: 0);
                b.AddLeafCard(foot, tipDir * (twigLen * 0.92f), perpB * (twigW * 0.90f), CardBareTwigs, twigTint,
                    crownCenter, swayFoot: 0.02f, swayTop: 0.14f, shade: 0.14f, bend: 0);
            }

            // Apex dead twigs.
            Vector3 apexFoot = trunkPts[trunkCount - 2];
            Vector3 apexDir = (trunkPts[trunkCount - 1] - trunkPts[trunkCount - 2]).normalized;
            b.AddLeafCard(apexFoot, apexDir * 1.25f, Vector3.right * 0.95f, CardBareTwigs, twigTint,
                crownCenter, 0.02f, 0.16f, shade: 0.08f, bend: 0);
            b.AddLeafCard(apexFoot, apexDir * 1.18f, Vector3.forward * 0.92f, CardBareTwigs, twigTint,
                crownCenter, 0.02f, 0.16f, shade: 0.10f, bend: 0);

            SetSurf(b, 0);
            return b.ToMesh("DeadTree_" + variant);
        }

        internal static Mesh BuildBurntTree(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 86400 + variant * 367;
            var rng = new System.Random(seed);

            // Charred black-ash volcano tree snag (BurntGround/Bark surface + dark charred BareTwigs).
            Color charDark = new Color(0.10f, 0.09f, 0.09f);
            Color charAsh  = new Color(0.26f, 0.24f, 0.22f);
            Color twigChar = new Color(0.24f, 0.22f, 0.20f);

            float height = SceneryNoise.Range(rng, 4.2f, 6.2f);
            float trunkR = SceneryNoise.Range(rng, 0.28f, 0.38f);
            float leanX = SceneryNoise.Range(rng, -0.55f, 0.55f);
            float leanZ = SceneryNoise.Range(rng, -0.45f, 0.45f);

            const int trunkCount = 5;
            var trunkPts = new Vector3[trunkCount];
            var trunkRads = new float[trunkCount];
            for (int i = 0; i < trunkCount; i++)
            {
                float u = i / (float)(trunkCount - 1);
                trunkPts[i] = new Vector3(leanX * u * u, Mathf.Lerp(-0.45f, height, u), leanZ * u * u);
                float flare = i == 0 ? 1.55f : 1.0f;
                trunkRads[i] = Mathf.Lerp(trunkR, 0.07f, Mathf.Pow(u, 0.78f)) * flare;
            }
            AddBarkLimb(b, trunkPts, trunkRads, segs: 5, RealLook.Bark, charAsh, charDark, seed,
                rootFlareAmp: 0.18f, baseShade: 0.35f, topShade: 0.15f, tintStrength: 0.35f);

            Vector3 crownCenter = new Vector3(leanX * 0.6f, height * 0.75f, leanZ * 0.6f);
            int stubs = 3 + (variant % 2);
            for (int br = 0; br < stubs; br++)
            {
                int idx = Mathf.Clamp(2 + (br % 2), 2, trunkCount - 2);
                Vector3 start = trunkPts[idx];
                float az = variant * 1.1f + br * (Mathf.PI * 2f / stubs) + SceneryNoise.Range(rng, -0.35f, 0.35f);
                Vector3 dir = new Vector3(Mathf.Cos(az), SceneryNoise.Range(rng, 0.35f, 0.78f), Mathf.Sin(az)).normalized;
                float len = SceneryNoise.Range(rng, 1.1f, 2.0f);
                Vector3 mid = start + dir * (len * 0.55f) + Vector3.up * 0.15f;
                Vector3 tip = start + dir * len;

                AddBarkLimb(b, new[] { start, mid, tip },
                    new[] { trunkRads[idx] * 0.68f, trunkRads[idx] * 0.38f, 0.03f },
                    segs: 4, RealLook.Bark, charAsh, charDark, seed + 100 + br * 47,
                    rootFlareAmp: 0f, baseShade: 0.25f, topShade: 0.15f, tintStrength: 0.35f);

                Vector3 perpA = Vector3.Cross(Vector3.up, dir);
                if (perpA.sqrMagnitude < 1e-4f) perpA = Vector3.right; else perpA.Normalize();
                Vector3 perpB = Vector3.Cross(dir, perpA).normalized;
                b.AddLeafCard(mid, dir * 1.10f, perpA * 0.85f, CardBareTwigs, twigChar,
                    crownCenter, 0.02f, 0.10f, shade: 0.30f, bend: 0);
                b.AddLeafCard(mid, dir * 1.02f, perpB * 0.78f, CardBareTwigs, twigChar,
                    crownCenter, 0.02f, 0.10f, shade: 0.34f, bend: 0);
            }

            // Crossed charred twigs at trunk apex so snag reads in full 3D from 360 deg.
            Vector3 apexStart = trunkPts[trunkCount - 2];
            Vector3 apexDir = (trunkPts[trunkCount - 1] - trunkPts[trunkCount - 2]).normalized;
            b.AddLeafCard(apexStart, apexDir * 1.20f, Vector3.right * 0.90f, CardBareTwigs, twigChar,
                crownCenter, 0.02f, 0.12f, shade: 0.26f, bend: 0);
            b.AddLeafCard(apexStart, apexDir * 1.15f, Vector3.forward * 0.86f, CardBareTwigs, twigChar,
                crownCenter, 0.02f, 0.12f, shade: 0.30f, bend: 0);

            SetSurf(b, 0);
            return b.ToMesh("BurntTree_" + variant);
        }

        // =====================================================================================
        //  7. REAL HEDGES & BUSHES — rounded dark-green inset core (never a black box!) + dense
        //     overlapping leaf cards (cards 6 & 4) wrapping sides, top, ends and caps
        // =====================================================================================

        internal static Mesh BuildTrimmedHedgeSegment(int variant)
        {
            return BuildHedgeBox("TrimmedHedge_" + variant,
                length: FoliageMeshes.HedgeBayLength, halfW: 0.62f, height: 1.18f, sink: -0.22f,
                sideCardsPerFace: 6, topCards: 6, unevenAmp: 0.14f, seed: 58100 + variant * 197,
                variant: variant, meadowWild: false);
        }

        internal static Mesh BuildMeadowHedgerowBay(int variant)
        {
            return BuildHedgeBox("MeadowHedgerow_" + variant,
                length: FoliageMeshes.MeadowHedgeBayLength, halfW: 0.92f, height: 1.50f, sink: -0.32f,
                sideCardsPerFace: 8, topCards: 9, unevenAmp: 0.28f, seed: 58400 + variant * 223,
                variant: variant, meadowWild: true);
        }

        static Mesh BuildHedgeBox(string meshName, float length, float halfW, float height, float sink,
                                  int sideCardsPerFace, int topCards, float unevenAmp, int seed,
                                  int variant, bool meadowWild)
        {
            var b = new SceneryMeshBuilder();
            var rng = new System.Random(seed);

            // 1. Rounded dark-leaf-green inner core inset >= 0.28 m from leaves on ALL sides, top, and both ends.
            //    No flat walls, no sharp corners, SurfaceShade = 0 so it never reads as a black box or doorway!
            float coreHalfW = Mathf.Max(0.15f, halfW - 0.28f);
            float coreTopY  = Mathf.Max(0.32f, height - 0.32f);
            float coreZ0    = Mathf.Min(length * 0.25f, 0.30f);
            float coreZ1    = Mathf.Max(length * 0.75f, length - 0.30f);
            AddRoundedHedgeCore(b, coreHalfW, sink * 0.5f, coreTopY, coreZ0, coreZ1);

            // Natural warm desaturated English hawthorn / boxwood mid-greens.
            Color leafMain = variant == 1 ? new Color(0.74f, 0.80f, 0.65f) : new Color(0.79f, 0.84f, 0.68f);
            Color leafAlt  = meadowWild ? new Color(0.83f, 0.85f, 0.68f) : new Color(0.71f, 0.78f, 0.63f);
            float cardStep = length / sideCardsPerFace;
            float cardW = cardStep * 1.75f;

            // 2. Dense overlapping side cards along both faces (+X and -X), staggered and tilted organically.
            for (int sideSign = -1; sideSign <= 1; sideSign += 2)
            {
                for (int i = 0; i < sideCardsPerFace; i++)
                {
                    float z = (i + 0.5f) * cardStep + SceneryNoise.Range(rng, -0.14f, 0.14f);
                    float topVar = Mathf.Sin((z / length) * Mathf.PI * 3f + variant) * unevenAmp * 0.65f
                                 + SceneryNoise.Range(rng, -unevenAmp * 0.45f, unevenAmp * 0.50f);
                    float h = height + 0.14f + topVar;
                    float xOut = sideSign * (halfW * SceneryNoise.Range(rng, 0.88f, 1.06f));
                    float tiltYaw = SceneryNoise.Range(rng, -0.32f, 0.32f);

                    Vector3 foot = new Vector3(xOut, sink * 0.35f, z);
                    Vector3 up = new Vector3(-sideSign * (halfW * 0.20f), h, SceneryNoise.Range(rng, -0.08f, 0.08f));
                    Vector3 side = new Vector3(Mathf.Sin(tiltYaw), SceneryNoise.Range(rng, -0.10f, 0.10f), Mathf.Cos(tiltYaw)).normalized * cardW;
                    Vector3 normCentre = new Vector3(0f, height * 0.36f, z);

                    int card = ((i + (sideSign > 0 ? 1 : 0)) % 3 == 0) ? CardSmallLeaves : CardDenseLeaves;
                    Color col = VaryLeafTint((i & 1) == 0 ? leafMain : leafAlt, 0.05f, rng);
                    float shade = sideSign < 0 ? 0.20f : 0.14f;

                    b.AddLeafCard(foot, up, side, card, col, normCentre, swayFoot: 0f, swayTop: 0.32f, shade: shade, bend: 0);
                }
            }

            // 3. Uneven billowing top cards arching fully across the top ridge (never a razor-flat box top!).
            float topStep = length / topCards;
            for (int i = 0; i < topCards; i++)
            {
                float z = (i + 0.5f) * topStep + SceneryNoise.Range(rng, -0.16f, 0.16f);
                float billow = Mathf.Sin((z / length) * Mathf.PI * (meadowWild ? 4f : 3f) + variant * 1.1f) * unevenAmp
                             + SceneryNoise.Range(rng, -unevenAmp * 0.40f, unevenAmp * 0.55f);
                float yTop = height * 0.90f + billow;
                float xOff = SceneryNoise.Range(rng, -halfW * 0.26f, halfW * 0.26f);
                float a = i * 2.39996f + SceneryNoise.Range(rng, -0.45f, 0.45f);

                Vector3 center = new Vector3(xOff, yTop, z);
                Vector3 upDir = new Vector3(Mathf.Cos(a) * 0.48f, 0.80f, Mathf.Sin(a) * 0.42f).normalized;
                Vector3 sideDir = new Vector3(-Mathf.Sin(a), 0.14f, Mathf.Cos(a)).normalized;
                float sW = halfW * SceneryNoise.Range(rng, 1.75f, 2.25f);
                float sH = halfW * SceneryNoise.Range(rng, 1.35f, 1.75f);
                Vector3 normCentre = new Vector3(0f, height * 0.28f, z);

                int card = (i % 2 == 0) ? CardSmallLeaves : CardDenseLeaves;
                Color col = VaryLeafTint(meadowWild && (i % 4 == 1) ? new Color(0.84f, 0.87f, 0.70f) : leafMain, 0.05f, rng);

                b.AddLeafCard(center - upDir * (sH * 0.42f), upDir * sH, sideDir * sW, card, col,
                    normCentre, swayFoot: 0.16f, swayTop: 0.38f, shade: 0.06f, bend: 0);
            }

            // 4. Full 3-card rounded wrap at BOTH ends (z = 0 and z = length) so open hedge ends & gate gaps
            //    are completely clothed in lush leaves with zero core edge ever visible.
            for (int e = 0; e < 2; e++)
            {
                float ez = e == 0 ? 0.0f : length;
                float zSign = e == 0 ? -1f : 1f;
                Vector3 normCentre = new Vector3(0f, height * 0.36f, e == 0 ? 0.55f : (length - 0.55f));

                // Center end face card
                b.AddLeafCard(new Vector3(0f, sink * 0.32f, ez + zSign * 0.04f),
                    new Vector3(0f, height * 1.08f, -zSign * 0.18f),
                    Vector3.right * (halfW * 2.25f),
                    CardDenseLeaves, VaryLeafTint(leafMain, 0.04f, rng),
                    normCentre, swayFoot: 0f, swayTop: 0.30f, shade: 0.16f, bend: 0);

                // Left & right angled corner-wrap cards sealing both end shoulders seamlessly
                for (int corner = -1; corner <= 1; corner += 2)
                {
                    Vector3 outDir = new Vector3(corner * 0.72f, 0f, zSign * 0.70f).normalized;
                    Vector3 sideDir = new Vector3(-outDir.z, 0f, outDir.x);
                    Vector3 foot = new Vector3(corner * halfW * 0.66f, sink * 0.30f, ez + zSign * 0.02f);
                    Vector3 up = (-outDir * 0.18f + Vector3.up * (height * 1.04f));
                    b.AddLeafCard(foot, up, sideDir * (halfW * 1.75f),
                        CardSmallLeaves, VaryLeafTint(leafAlt, 0.05f, rng),
                        normCentre, swayFoot: 0f, swayTop: 0.30f, shade: 0.18f, bend: 0);
                }
            }

            return b.ToMesh(meshName);
        }

        internal static Mesh BuildTrimmedHedgeEndCap()
        {
            var b = new SceneryMeshBuilder();
            var rng = new System.Random(58991);

            // Rounded 8-sided dark-leaf-green core inset >= 0.28 m from leaves on all sides & top (zero box corners!).
            AddRoundedBushCore(b, radius: 0.30f, yBot: -0.08f, yTop: 0.84f, segs: 8);

            Color leafMain = new Color(0.78f, 0.83f, 0.67f);
            Color leafAlt  = new Color(0.72f, 0.78f, 0.63f);
            Vector3 normCentre = new Vector3(0f, 0.44f, 0f);

            // 8 dense overlapping perimeter wrap cards around r = 0.56..0.62 m.
            for (int i = 0; i < 8; i++)
            {
                float a = (i / 8f) * (Mathf.PI * 2f) + SceneryNoise.Range(rng, -0.18f, 0.18f);
                Vector3 outDir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 side = new Vector3(-outDir.z, SceneryNoise.Range(rng, -0.10f, 0.10f), outDir.x).normalized * SceneryNoise.Range(rng, 1.05f, 1.32f);
                Vector3 foot = outDir * 0.56f - Vector3.up * 0.10f;
                Vector3 up = (-outDir * 0.18f + Vector3.up * SceneryNoise.Range(rng, 1.18f, 1.38f));
                b.AddLeafCard(foot, up, side, (i & 1) == 0 ? CardDenseLeaves : CardSmallLeaves,
                    VaryLeafTint((i & 1) == 0 ? leafMain : leafAlt, 0.05f, rng), normCentre, 0f, 0.32f, shade: 0.16f, bend: 0);
            }
            // 5 varied-angle dome top cards sealing the crown completely.
            for (int t = 0; t < 5; t++)
            {
                float a = t * 2.39996f + 0.4f;
                float rOff = t == 0 ? 0.05f : 0.24f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 side = new Vector3(-dir.z, 0.12f, dir.x).normalized * 1.18f;
                Vector3 up = (dir * 0.46f + Vector3.up * 0.88f).normalized * 1.02f;
                b.AddLeafCard(dir * rOff + Vector3.up * 0.68f, up, side, (t & 1) == 0 ? CardSmallLeaves : CardDenseLeaves,
                    VaryLeafTint(leafMain, 0.05f, rng), normCentre, 0.14f, 0.36f, shade: 0.06f, bend: 0);
            }

            return b.ToMesh("TrimmedHedgeEndCap");
        }

        /// <summary>
        /// Smooth 6-sided rounded arch-pill core along Z in dark leaf green (0.10, 0.15, 0.07) with
        /// <c>SurfaceShade = 0</c> and tapered rounded ends so no sharp box edge or black shape ever appears.
        /// </summary>
        static void AddRoundedHedgeCore(SceneryMeshBuilder b, float halfW, float yBot, float yTop, float zStart, float zEnd)
        {
            const int archPts = 6;
            const int stations = 4;
            int totalVerts = stations * archPts + 2;
            var verts = new Vector3[totalVerts];
            var cols = new Color[totalVerts];

            Color coreBot = new Color(0.085f, 0.130f, 0.060f);
            Color coreMid = new Color(0.10f, 0.15f, 0.07f);
            Color coreTop = new Color(0.12f, 0.175f, 0.082f);

            float[] xMul = { -1.00f, -0.92f, -0.52f, 0.52f, 0.92f, 1.00f };
            float[] yT   = {  0.00f,  0.56f,  0.94f, 0.94f, 0.56f, 0.00f };
            Color[] aCol = { coreBot, coreMid, coreTop, coreTop, coreMid, coreBot };

            float shoulder = Mathf.Min(0.18f, (zEnd - zStart) * 0.22f);
            float[] zPos =
            {
                zStart + shoulder,
                Mathf.Lerp(zStart, zEnd, 0.32f),
                Mathf.Lerp(zStart, zEnd, 0.68f),
                zEnd - shoulder
            };
            float[] sScale = { 0.76f, 1.0f, 1.0f, 0.76f };

            for (int s = 0; s < stations; s++)
            {
                float sc = sScale[s];
                for (int j = 0; j < archPts; j++)
                {
                    int idx = s * archPts + j;
                    float y = Mathf.Lerp(yBot, yTop, yT[j] * (s == 0 || s == stations - 1 ? 0.88f : 1.0f));
                    verts[idx] = new Vector3(xMul[j] * halfW * sc, y, zPos[s]);
                    cols[idx] = aCol[j];
                }
            }

            int startPole = stations * archPts;
            int endPole = startPole + 1;
            float poleY = Mathf.Lerp(yBot, yTop, 0.46f);
            verts[startPole] = new Vector3(0f, poleY, zStart);
            cols[startPole] = coreMid;
            verts[endPole] = new Vector3(0f, poleY, zEnd);
            cols[endPole] = coreMid;

            var tris = new List<int>((stations - 1) * (archPts - 1) * 6 + (archPts - 1) * 6);
            for (int s = 0; s < stations - 1; s++)
            {
                int r0 = s * archPts;
                int r1 = (s + 1) * archPts;
                for (int j = 0; j < archPts - 1; j++)
                {
                    tris.Add(r0 + j); tris.Add(r1 + j);     tris.Add(r1 + j + 1);
                    tris.Add(r0 + j); tris.Add(r1 + j + 1); tris.Add(r0 + j + 1);
                }
            }
            // Start (-Z) and End (+Z) rounded dome caps.
            int lastS = (stations - 1) * archPts;
            for (int j = 0; j < archPts - 1; j++)
            {
                tris.Add(startPole); tris.Add(j);               tris.Add(j + 1);
                tris.Add(endPole);   tris.Add(lastS + j + 1);   tris.Add(lastS + j);
            }

            SetSurf(b, 0, shade: 0f);
            b.AddSmoothIndexed(verts, cols, tris.ToArray());
        }

        /// <summary>
        /// Smooth 6-to-8-sided rounded dome core in dark leaf green (0.10, 0.15, 0.07) with
        /// <c>SurfaceShade = 0</c> for bushes and hedge end caps (never a box!).
        /// </summary>
        static void AddRoundedBushCore(SceneryMeshBuilder b, float radius, float yBot, float yTop, int segs)
        {
            const int rings = 2;
            int totalVerts = rings * segs + 1;
            var verts = new Vector3[totalVerts];
            var cols = new Color[totalVerts];

            Color coreBot = new Color(0.085f, 0.130f, 0.060f);
            Color coreMid = new Color(0.10f, 0.15f, 0.07f);
            Color coreTop = new Color(0.12f, 0.175f, 0.082f);

            float[] ringY = { yBot, Mathf.Lerp(yBot, yTop, 0.56f) };
            float[] ringR = { radius * 0.90f, radius * 0.96f };
            Color[] ringC = { coreBot, coreMid };

            for (int r = 0; r < rings; r++)
            {
                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f) + r * 0.25f;
                    verts[r * segs + j] = new Vector3(Mathf.Cos(a) * ringR[r], ringY[r], Mathf.Sin(a) * ringR[r]);
                    cols[r * segs + j] = ringC[r];
                }
            }
            int apexIdx = rings * segs;
            verts[apexIdx] = new Vector3(0f, yTop, 0f);
            cols[apexIdx] = coreTop;

            var tris = new int[segs * 6 + segs * 3];
            int ti = 0;
            for (int j = 0; j < segs; j++)
            {
                int jn = (j + 1) % segs;
                tris[ti++] = j;        tris[ti++] = segs + j;  tris[ti++] = segs + jn;
                tris[ti++] = j;        tris[ti++] = segs + jn; tris[ti++] = jn;
                tris[ti++] = apexIdx;  tris[ti++] = segs + jn; tris[ti++] = segs + j;
            }

            SetSurf(b, 0, shade: 0f);
            b.AddSmoothIndexed(verts, cols, tris);
        }

        internal static Mesh BuildBush(int variant, bool flowering)
        {
            var b = new SceneryMeshBuilder();
            int seed = (flowering ? 57000 : 56000) + variant * 283;
            var rng = new System.Random(seed);

            // Warmer, less saturated natural meadow/woodland bush greens.
            Color[] bushTints =
            {
                new Color(0.79f, 0.84f, 0.68f),
                new Color(0.70f, 0.77f, 0.63f),
                new Color(0.83f, 0.85f, 0.66f),
                new Color(0.74f, 0.81f, 0.68f)
            };
            Color baseTint = bushTints[variant % bushTints.Length];
            Vector3 bushCenter = new Vector3(0f, 0.45f, 0f);

            // Small rounded 6-sided dark leaf-green core inset >= 0.35 m inside leaves on all sides & top.
            AddRoundedBushCore(b, radius: 0.28f, yBot: -0.06f, yTop: 0.46f, segs: 6);

            // 5 inner shaded cards wrapping the core + 14 varied-angle outer cards (~89 verts total).
            const int innerCount = 5;
            for (int i = 0; i < innerCount; i++)
            {
                float a = (i / (float)innerCount) * (Mathf.PI * 2f) + SceneryNoise.Range(rng, -0.25f, 0.25f);
                Vector3 outDir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 side = new Vector3(-outDir.z, SceneryNoise.Range(rng, -0.14f, 0.14f), outDir.x).normalized * SceneryNoise.Range(rng, 0.90f, 1.15f);
                Vector3 up = (Vector3.up * 0.88f + outDir * 0.44f).normalized * SceneryNoise.Range(rng, 0.88f, 1.12f);
                b.AddLeafCard(outDir * 0.26f - Vector3.up * 0.05f, up, side, CardDenseLeaves,
                    VaryLeafTint(baseTint, 0.05f, rng), bushCenter, 0f, 0.34f, shade: 0.32f, bend: 0);
            }

            int outerCount = flowering ? 12 : 14;
            for (int i = 0; i < outerCount; i++)
            {
                float a = i * 2.39996f + variant * 0.8f + SceneryNoise.Range(rng, -0.22f, 0.22f);
                float uRing = i / (float)outerCount;
                float dist = Mathf.Lerp(0.18f, 0.68f, Mathf.Sqrt(uRing));
                float yOff = Mathf.Lerp(0.62f, 0.06f, uRing) + SceneryNoise.Range(rng, -0.08f, 0.12f);
                Vector3 outDir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 pos = outDir * dist + Vector3.up * yOff;
                float yaw = a + SceneryNoise.Range(rng, -0.85f, 0.85f);
                Vector3 face = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw));
                Vector3 upDir = (Vector3.up * SceneryNoise.Range(rng, 0.62f, 0.94f) + face * SceneryNoise.Range(rng, 0.28f, 0.72f)).normalized;
                Vector3 sideDir = new Vector3(-face.z, SceneryNoise.Range(rng, -0.20f, 0.20f), face.x).normalized;

                float h = SceneryNoise.Range(rng, 0.78f, 1.08f);
                float w = h * SceneryNoise.Range(rng, 1.00f, 1.28f);
                int card = (i % 3 == 0) ? CardFeatherLeaves : CardSmallLeaves;
                float shade = Mathf.Lerp(0.06f, 0.28f, uRing);
                b.AddLeafCard(pos - upDir * (h * 0.34f), upDir * h, sideDir * w, card,
                    VaryLeafTint(baseTint, 0.06f, rng), bushCenter, 0.06f, 0.44f, shade, bend: 0);
            }

            if (flowering)
            {
                // 5 small, loose, natural blossoms (cream-white hawthorn, meadow yellow, or soft pale pink — never big pink balls!).
                Color bloomTint = variant == 0
                    ? new Color(0.76f, 0.90f, 0.76f) // soft cream-white blossoms
                    : (variant == 1 ? new Color(0.92f, 0.88f, 0.38f) : new Color(0.84f, 0.78f, 0.77f));
                for (int f = 0; f < 5; f++)
                {
                    float a = f * 2.39996f + variant * 0.9f;
                    float dist = SceneryNoise.Range(rng, 0.26f, 0.68f);
                    Vector3 outDir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Vector3 foot = outDir * dist + Vector3.up * SceneryNoise.Range(rng, 0.42f, 0.68f);
                    Vector3 up = (Vector3.up * 0.84f + outDir * 0.44f).normalized * SceneryNoise.Range(rng, 0.36f, 0.50f);
                    Vector3 side = new Vector3(-outDir.z, 0f, outDir.x) * SceneryNoise.Range(rng, 0.38f, 0.52f);
                    b.AddLeafCard(foot, up, side, CardFlowers, VaryLeafTint(bloomTint, 0.04f, rng),
                        bushCenter, 0.14f, 0.46f, shade: 0.08f, bend: 0);
                }
            }

            return b.ToMesh((flowering ? "FloweringBush_" : "GreenBush_") + variant);
        }

        internal static Mesh BuildDesertShrub(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 9100 + variant * 251;
            var rng = new System.Random(seed);

            Color[] sageTints =
            {
                new Color(0.84f, 0.88f, 0.78f), // dusty grey-green sage
                new Color(0.88f, 0.88f, 0.70f), // warm desert olive
                new Color(0.78f, 0.84f, 0.70f), // deeper juniper olive
                new Color(0.90f, 0.90f, 0.76f)  // pale sagebrush
            };
            Color baseTint = sageTints[variant % sageTints.Length];
            Color barkDark = new Color(0.28f, 0.23f, 0.18f);
            Color barkLight = new Color(0.48f, 0.41f, 0.32f);
            Vector3 bushCenter = new Vector3(0f, 0.40f, 0f);

            // 3 gnarly woody stems radiating from ground.
            for (int s = 0; s < 3; s++)
            {
                float a = s * (Mathf.PI * 2f / 3f) + variant * 0.7f;
                Vector3 outDir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                AddBarkLimb(b, new[] { Vector3.down * 0.08f, outDir * 0.42f + Vector3.up * 0.48f },
                    new[] { 0.07f, 0.03f }, segs: 3, RealLook.Bark, barkLight, barkDark, seed + s * 29,
                    rootFlareAmp: 0f, baseShade: 0.28f, topShade: 0.14f);
            }

            // 14 cards: feathery sage leaves with dry straw between them (broad green leaves look like a hedge
            // in the desert) + 4 dry twig cards poking through.
            for (int i = 0; i < 14; i++)
            {
                float a = i * 2.39996f + variant;
                float u = i / 14f;
                float dist = Mathf.Lerp(0.10f, 0.62f, Mathf.Sqrt(u));
                Vector3 outDir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 side = new Vector3(-outDir.z, 0f, outDir.x) * SceneryNoise.Range(rng, 0.62f, 0.90f);
                Vector3 up = (Vector3.up * SceneryNoise.Range(rng, 0.62f, 0.92f) + outDir * SceneryNoise.Range(rng, 0.30f, 0.65f)).normalized
                           * SceneryNoise.Range(rng, 0.58f, 0.88f);
                Vector3 foot = outDir * dist + Vector3.up * Mathf.Lerp(0.18f, -0.02f, u);
                bool straw = i % 5 == 2;
                Color leafTint = VaryLeafTint(baseTint, 0.07f, rng);
                if (!straw) leafTint = new Color(Mathf.Min(1f, leafTint.r * 1.12f), Mathf.Min(1f, leafTint.g * 1.02f), Mathf.Min(1f, leafTint.b * 1.32f));
                b.AddLeafCard(foot, up, side, straw ? CardDryGrass : CardFeatherLeaves, leafTint,
                    bushCenter, 0.02f, 0.40f, shade: Mathf.Lerp(0.32f, 0.10f, u), bend: 0);
            }
            for (int t = 0; t < 4; t++)
            {
                float a = t * (Mathf.PI * 0.5f) + 0.35f + variant;
                Vector3 outDir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 side = new Vector3(-outDir.z, 0f, outDir.x) * 0.62f;
                Vector3 up = (Vector3.up * 0.72f + outDir * 0.68f).normalized * 0.82f;
                b.AddLeafCard(outDir * 0.24f + Vector3.up * 0.16f, up, side, CardBareTwigs,
                    new Color(0.84f, 0.78f, 0.66f), bushCenter, 0.02f, 0.26f, shade: 0.18f, bend: 0);
            }

            SetSurf(b, 0);
            return b.ToMesh("Shrub_" + variant);
        }

        // =====================================================================================
        //  8. REAL CACTI — deeply ribbed bodies with spines as thin dark lines, NO leaf cards
        // =====================================================================================

        static readonly Color[] RealCactusCols =
        {
            new Color(0.31f, 0.45f, 0.23f),
            new Color(0.27f, 0.42f, 0.21f),
            new Color(0.35f, 0.48f, 0.26f),
            new Color(0.29f, 0.44f, 0.27f)
        };

        internal static Mesh BuildSaguaro(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 8200 + variant * 293;
            var rng = new System.Random(seed);

            Color bodyCol = RealCactusCols[variant % RealCactusCols.Length];
            Color woodyBase = new Color(0.34f, 0.31f, 0.22f);
            Color tipCol = new Color(
                Mathf.Clamp01(bodyCol.r * 1.15f + 0.03f),
                Mathf.Clamp01(bodyCol.g * 1.14f + 0.04f),
                Mathf.Clamp01(bodyCol.b * 1.05f + 0.02f));

            float height = variant == 1 ? 6.2f : (variant == 0 ? 5.4f : (variant == 2 ? 4.8f : 4.0f));
            float baseRadius = variant == 1 ? 0.37f : (variant == 3 ? 0.31f : 0.34f);
            float leanX = SceneryNoise.Range(rng, -0.26f, 0.26f);
            float leanZ = SceneryNoise.Range(rng, -0.22f, 0.22f);

            const int trunkSegs = 7;
            var trunkPts = new Vector3[trunkSegs];
            var trunkRads = new float[trunkSegs];
            for (int i = 0; i < trunkSegs; i++)
            {
                float u = i / (float)(trunkSegs - 1);
                float y = Mathf.Lerp(-0.35f, height, u);
                float bend = u * u;
                trunkPts[i] = new Vector3(leanX * bend, y, leanZ * bend);
                float girth = 0.86f + 0.24f * Mathf.Sin(u * Mathf.PI * 0.85f) - 0.14f * u * u;
                trunkRads[i] = baseRadius * girth;
            }

            SetSurf(b, 0);
            AddRealRibbedCactusLimb(b, trunkPts, trunkRads, ribs: 8, ribDepth: 0.19f,
                bodyCol, woodyBase, tipCol, rootDarken: true, domeRings: 2,
                spineLen: 0.085f, spineStepRings: 2, rng: rng);

            int armCount = variant == 0 ? 2 : (variant == 1 ? 3 : (variant == 2 ? 1 : 0));
            float baseAz = SceneryNoise.Range(rng, 0f, Mathf.PI * 2f);

            for (int a = 0; a < armCount; a++)
            {
                float attachU = armCount == 1
                    ? 0.46f
                    : (armCount == 2 ? (a == 0 ? 0.42f : 0.56f) : (0.36f + a * 0.13f));
                float az = baseAz + a * (armCount == 2 ? 2.85f : 2.15f) + SceneryNoise.Range(rng, -0.35f, 0.35f);
                Vector3 outDir = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));

                float bend = attachU * attachU;
                Vector3 rootPos = new Vector3(leanX * bend, Mathf.Lerp(-0.35f, height, attachU), leanZ * bend);
                float armReach = SceneryNoise.Range(rng, 0.94f, 1.34f);
                float armRise = SceneryNoise.Range(rng, 1.48f, 2.38f);
                float armR = baseRadius * SceneryNoise.Range(rng, 0.65f, 0.77f);

                const int armStations = 6;
                var armPts = new Vector3[armStations];
                var armRads = new float[armStations];
                for (int k = 0; k < armStations; k++)
                {
                    float t = k / (float)(armStations - 1);
                    float horiz;
                    float vert;
                    if (t < 0.46f)
                    {
                        float p = t / 0.46f;
                        float ang = p * (Mathf.PI * 0.5f);
                        horiz = Mathf.Sin(ang) * armReach;
                        vert = (1f - Mathf.Cos(ang)) * armReach * 0.55f - 0.05f * (1f - p);
                    }
                    else
                    {
                        float p = (t - 0.46f) / 0.54f;
                        horiz = armReach + Mathf.Sin(p * 1.2f) * 0.08f;
                        vert = armReach * 0.55f + p * armRise;
                    }
                    armPts[k] = rootPos + outDir * (horiz - baseRadius * 0.25f) + Vector3.up * vert;
                    float armGirth = t < 0.25f ? Mathf.Lerp(0.72f, 1.0f, t / 0.25f) : Mathf.Lerp(1.0f, 0.84f, (t - 0.25f) / 0.75f);
                    armRads[k] = armR * armGirth;
                }

                AddRealRibbedCactusLimb(b, armPts, armRads, ribs: 6, ribDepth: 0.17f,
                    bodyCol, Palette.Darker(bodyCol, 0.34f), tipCol, rootDarken: true, domeRings: 1,
                    spineLen: 0.070f, spineStepRings: 2, rng: rng);
            }

            return b.ToMesh("Saguaro_" + variant);
        }

        internal static Mesh BuildBarrelCactus(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 8700 + variant * 179;
            var rng = new System.Random(seed);

            Color bodyCol = RealCactusCols[(variant + 1) % RealCactusCols.Length];
            Color baseCol = new Color(0.28f, 0.32f, 0.19f);
            Color tipCol  = new Color(0.39f, 0.54f, 0.27f);

            float h = SceneryNoise.Range(rng, 0.68f, 0.96f);
            float maxR = SceneryNoise.Range(rng, 0.36f, 0.48f);

            const int rings = 6;
            var pts = new Vector3[rings];
            var rads = new float[rings];
            for (int i = 0; i < rings; i++)
            {
                float u = i / (float)(rings - 1);
                pts[i] = new Vector3(0f, Mathf.Lerp(-0.12f, h * 0.86f, u), 0f);
                rads[i] = maxR * Mathf.Sin(Mathf.Lerp(0.42f, 2.45f, u));
            }

            SetSurf(b, 0);
            AddRealRibbedCactusLimb(b, pts, rads, ribs: 10, ribDepth: 0.17f,
                bodyCol, baseCol, tipCol, rootDarken: true, domeRings: 2,
                spineLen: 0.085f, spineStepRings: 1, rng: rng);

            // Subtle waxy yellow/orange crown flowers on variants 0 & 1 (solid geometry, no leaves).
            if (variant < 2)
            {
                Color bloomCol = variant == 0 ? new Color(0.92f, 0.76f, 0.18f) : new Color(0.90f, 0.42f, 0.16f);
                Color bloomDark = Palette.Darker(bloomCol, 0.35f);
                Vector3 topCenter = new Vector3(0f, h * 0.95f, 0f);
                for (int k = 0; k < 5; k++)
                {
                    float ang = (k / 5f) * (Mathf.PI * 2f) + variant * 0.5f;
                    Vector3 bp = topCenter + new Vector3(Mathf.Cos(ang) * (maxR * 0.26f), 0f, Mathf.Sin(ang) * (maxR * 0.26f));
                    FoliageMeshes.AddSmoothBerryOrNut(b, bp, new Vector3(0.065f, 0.055f, 0.065f),
                        bloomDark, bloomCol, Palette.Lighter(bloomCol, 0.18f), sway01: -1f);
                }
            }

            return b.ToMesh("BarrelCactus_" + variant);
        }

        internal static Mesh BuildPricklyPear(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 8950 + variant * 211;
            var rng = new System.Random(seed);

            Color padCol   = RealCactusCols[variant % RealCactusCols.Length];
            Color padLight = Palette.Lighter(padCol, 0.14f);
            Color padDark  = Palette.Darker(padCol, 0.42f);

            // 5 chunky organic flattened cactus pads with thin dark spine needles at areole spots (no leaves).
            Vector3[] padPos =
            {
                new Vector3( 0.00f, 0.24f,  0.00f),
                new Vector3(-0.34f, 0.44f,  0.10f),
                new Vector3( 0.34f, 0.48f, -0.08f),
                new Vector3( 0.06f, 0.66f,  0.22f),
                new Vector3(-0.22f, 0.78f, -0.14f)
            };
            Vector3[] padEuler =
            {
                new Vector3(  4f,  15f + variant * 40f,  -6f),
                new Vector3(-12f,  52f + variant * 35f,  26f),
                new Vector3( 14f, -35f + variant * 30f, -24f),
                new Vector3( 18f,  80f + variant * 25f,  12f),
                new Vector3(-10f, 110f + variant * 30f, -18f)
            };

            SetSurf(b, 0);
            for (int p = 0; p < padPos.Length; p++)
            {
                float s = p == 0 ? 1.0f : SceneryNoise.Range(rng, 0.74f, 0.96f);
                Vector3 rad = new Vector3(0.28f * s, 0.34f * s, 0.085f * s);
                Quaternion rot = Quaternion.Euler(padEuler[p]);
                Color pBase = SceneryNoise.JitterColor(padCol, 0.03f, rng);

                AddCactusPad(b, padPos[p], rad, rot, padDark, pBase, padLight, seed + p * 43);

                // Thin dark spines along pad rim and faces (6 areole needles per pad).
                for (int sp = 0; sp < 6; sp++)
                {
                    float a = (sp / 6f) * (Mathf.PI * 2f) + p * 0.5f;
                    Vector3 localDir = new Vector3(Mathf.Cos(a) * 0.85f, Mathf.Sin(a) * 0.85f, ((sp & 1) == 0 ? 0.52f : -0.52f)).normalized;
                    Vector3 surfPt = padPos[p] + rot * Vector3.Scale(localDir, rad * 0.96f);
                    Vector3 outDir = (rot * localDir).normalized;
                    AddCactusSpineNeedle(b, surfPt, outDir, len: 0.062f, halfW: 0.008f);
                }
            }

            // Small desert prickly-pear fruits (tunas) perched on upper pad rims.
            Color budCol = variant == 1 ? new Color(0.84f, 0.28f, 0.20f) : new Color(0.92f, 0.76f, 0.20f);
            FoliageMeshes.AddSmoothBerryOrNut(b, padPos[3] + new Vector3(0.02f, 0.29f, 0.01f),
                new Vector3(0.048f, 0.068f, 0.048f), Palette.Darker(budCol, 0.28f), budCol, Palette.Lighter(budCol, 0.14f), -1f);
            FoliageMeshes.AddSmoothBerryOrNut(b, padPos[4] + new Vector3(-0.04f, 0.27f, -0.01f),
                new Vector3(0.044f, 0.062f, 0.044f), Palette.Darker(budCol, 0.28f), budCol, Palette.Lighter(budCol, 0.14f), -1f);

            return b.ToMesh("PricklyPear_" + variant);
        }

        static void AddRealRibbedCactusLimb(SceneryMeshBuilder b, Vector3[] spine, float[] radii,
                                            int ribs, float ribDepth,
                                            Color bodyCol, Color rootCol, Color tipCol,
                                            bool rootDarken, int domeRings,
                                            float spineLen, int spineStepRings, System.Random rng)
        {
            int pCount = spine.Length;
            int ringVerts = ribs * 2;
            Vector3[] tangents, normals, binormals;
            ComputeLimbFrames(spine, Vector3.right, out tangents, out normals, out binormals);

            int totalRings = pCount + domeRings;
            var verts = new Vector3[totalRings * ringVerts + 1];
            var cols  = new Color[totalRings * ringVerts + 1];

            Vector3 lastC = spine[pCount - 1];
            Vector3 lastT = tangents[pCount - 1];
            Vector3 lastN = normals[pCount - 1];
            Vector3 lastB = binormals[pCount - 1];
            float lastR = radii[pCount - 1];

            for (int r = 0; r < totalRings; r++)
            {
                Vector3 c, n, bn;
                float baseR, u, ribScale;
                if (r < pCount)
                {
                    c = spine[r]; n = normals[r]; bn = binormals[r];
                    baseR = radii[r];
                    u = r / (float)Mathf.Max(1, pCount - 1);
                    ribScale = 1f;
                }
                else
                {
                    float capFrac = (r - pCount + 1) / (float)(domeRings + 1);
                    float ang = capFrac * (Mathf.PI * 0.5f);
                    c = lastC + lastT * (Mathf.Sin(ang) * lastR * 0.90f);
                    n = lastN; bn = lastB;
                    baseR = lastR * Mathf.Cos(ang);
                    u = 1f;
                    ribScale = Mathf.Cos(ang);
                }

                bool emitSpines = (r >= 1 && r < pCount && ((r - 1) % spineStepRings) == 0);
                for (int j = 0; j < ringVerts; j++)
                {
                    float theta = (j / (float)ringVerts) * (Mathf.PI * 2f);
                    bool isCrest = (j & 1) == 0;
                    float rad = baseR * (1f + (isCrest ? ribDepth : -ribDepth) * ribScale);
                    Vector3 outDir = n * Mathf.Cos(theta) + bn * Mathf.Sin(theta);
                    Vector3 pos = c + outDir * rad;

                    int idx = r * ringVerts + j;
                    verts[idx] = pos;

                    Color col = Color.Lerp(bodyCol, tipCol, SceneryNoise.SmoothStep(0.65f, 1.0f, u));
                    if (rootDarken)
                        col = Color.Lerp(rootCol, col, SceneryNoise.SmoothStep(0.0f, 0.24f, u));
                    // Deeper dark shadow tucked in the pleated valleys between ribs.
                    float ribShade = isCrest ? (1f + 0.12f * ribScale) : (1f - 0.34f * ribScale);
                    cols[idx] = ScaleRgb(col, ribShade);

                    // Thin dark spine lines radiating in V-pairs from rib crests.
                    if (emitSpines && isCrest)
                    {
                        Vector3 tanUp = r < pCount ? tangents[r] : lastT;
                        Vector3 spDirA = (outDir + tanUp * SceneryNoise.Range(rng, 0.18f, 0.38f)).normalized;
                        Vector3 spDirB = (outDir - tanUp * SceneryNoise.Range(rng, 0.10f, 0.28f)).normalized;
                        AddCactusSpineNeedle(b, pos - outDir * 0.006f, spDirA, spineLen, halfW: 0.009f);
                        if (((r + (j >> 1)) & 1) == 0)
                            AddCactusSpineNeedle(b, pos - outDir * 0.006f, spDirB, spineLen * 0.85f, halfW: 0.008f);
                    }
                }
            }

            int poleIdx = totalRings * ringVerts;
            verts[poleIdx] = lastC + lastT * (lastR * 0.96f);
            cols[poleIdx] = tipCol;

            var tris = new int[(totalRings - 1) * ringVerts * 6 + ringVerts * 3];
            int t = 0;
            for (int r = 0; r < totalRings - 1; r++)
            {
                int row0 = r * ringVerts;
                int row1 = (r + 1) * ringVerts;
                for (int j = 0; j < ringVerts; j++)
                {
                    int jNext = (j + 1) % ringVerts;
                    int p00 = row0 + j;
                    int p01 = row0 + jNext;
                    int p10 = row1 + j;
                    int p11 = row1 + jNext;
                    tris[t++] = p00; tris[t++] = p01; tris[t++] = p11;
                    tris[t++] = p00; tris[t++] = p11; tris[t++] = p10;
                }
            }
            int lastRow = (totalRings - 1) * ringVerts;
            for (int j = 0; j < ringVerts; j++)
            {
                int jNext = (j + 1) % ringVerts;
                tris[t++] = poleIdx;
                tris[t++] = lastRow + j;
                tris[t++] = lastRow + jNext;
            }

            b.AddSmoothIndexed(verts, cols, tris);
        }

        static void AddCactusSpineNeedle(SceneryMeshBuilder b, Vector3 root, Vector3 dir, float len, float halfW)
        {
            Color spineDark = new Color(0.15f, 0.13f, 0.10f);
            Color spineTip  = new Color(0.32f, 0.29f, 0.24f);
            Vector3 refAx = Mathf.Abs(dir.y) < 0.9f ? Vector3.up : Vector3.right;
            Vector3 perp = Vector3.Cross(refAx, dir).normalized * halfW;
            Vector3 tip = root + dir * len;
            // Double-sided ultra-slim dark needle sliver (2 tris).
            b.AddFlatTriangle(root - perp, tip, root + perp, spineDark, spineTip, spineDark);
            b.AddFlatTriangle(root + perp, tip, root - perp, spineDark, spineTip, spineDark);
        }

        static void AddCactusPad(SceneryMeshBuilder b, Vector3 center, Vector3 radii, Quaternion rot,
                                 Color darkCol, Color midCol, Color lightCol, int seed)
        {
            const int segs = 8;
            const int rings = 3;
            int total = rings * segs + 2;
            var verts = new Vector3[total];
            var cols  = new Color[total];
            verts[0] = center + rot * new Vector3(0f, -radii.y, 0f);
            cols[0] = darkCol;

            for (int r = 0; r < rings; r++)
            {
                float elev = Mathf.Lerp(-Mathf.PI * 0.34f, Mathf.PI * 0.34f, r / (float)(rings - 1));
                float ce = Mathf.Cos(elev);
                float se = Mathf.Sin(elev);
                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f);
                    float n = 0.92f + 0.16f * SceneryNoise.Hash(r * 13 + j, seed, 7);
                    Vector3 local = new Vector3(Mathf.Cos(a) * ce * radii.x * n, se * radii.y * n, Mathf.Sin(a) * ce * radii.z);
                    Vector3 v = center + rot * local;
                    int idx = 1 + r * segs + j;
                    verts[idx] = v;
                    float hT = SceneryNoise.SmoothStep(0.05f, 0.90f, v.y);
                    cols[idx] = Color.Lerp(darkCol, Color.Lerp(midCol, lightCol, hT * 0.55f), 0.35f + 0.65f * hT);
                }
            }
            int topIdx = total - 1;
            verts[topIdx] = center + rot * new Vector3(0f, radii.y, 0f);
            cols[topIdx] = lightCol;

            var tris = new List<int>(segs * 6 + (rings - 1) * segs * 6);
            for (int j = 0; j < segs; j++)
            {
                int jn = (j + 1) % segs;
                tris.Add(0); tris.Add(1 + j); tris.Add(1 + jn);
            }
            for (int r = 0; r < rings - 1; r++)
            {
                int r0 = 1 + r * segs;
                int r1 = 1 + (r + 1) * segs;
                for (int j = 0; j < segs; j++)
                {
                    int jn = (j + 1) % segs;
                    tris.Add(r0 + j); tris.Add(r1 + j); tris.Add(r1 + jn);
                    tris.Add(r0 + j); tris.Add(r1 + jn); tris.Add(r0 + jn);
                }
            }
            int lastRow = 1 + (rings - 1) * segs;
            for (int j = 0; j < segs; j++)
            {
                int jn = (j + 1) % segs;
                tris.Add(topIdx); tris.Add(lastRow + jn); tris.Add(lastRow + j);
            }
            b.AddSmoothIndexed(verts, cols, tris.ToArray(), normalUpBias: 0.20f);
        }

        // =====================================================================================
        //  9. GROUND COVER — grass tufts, wildflowers, ferns, reeds, mushrooms, hanging moss,
        //     vines, ripe grain crops, tumbleweeds
        // =====================================================================================

        internal static Mesh BuildGreenGrassTuft(int variant, int paletteId)
        {
            int seed = 59000 + paletteId * 503 + variant * 197;
            Color tint = paletteId == 1
                ? new Color(0.80f, 0.90f, 0.74f) // forest mossy shade
                : (paletteId == 2
                    ? new Color(0.86f, 0.88f, 0.68f) // swamp olive sedge
                    : new Color(0.94f, 1.00f, 0.86f)); // meadow / farm lush green
            int card = paletteId == 2 ? CardLongGrass : (variant == 1 ? CardLongGrass : CardGrass);
            return BuildGrassTuftCard(card, seed, tint);
        }

        internal static Mesh BuildDryGrassTuft(int variant)
        {
            int seed = 9600 + variant * 197;
            Color tint = variant == 2
                ? new Color(0.86f, 0.90f, 0.70f) // olive-sage dry grass
                : new Color(0.98f, 0.92f, 0.76f); // sun-bleached desert straw
            return BuildGrassTuftCard(CardDryGrass, seed, tint);
        }

        internal static Mesh BuildWildflowerClump(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 60500 + variant * 239;
            var rng = new System.Random(seed);

            Color flowerTint = variant == 0
                ? new Color(1.00f, 0.96f, 0.68f) // warm buttercup yellow bias
                : (variant == 1
                    ? new Color(1.00f, 1.00f, 0.98f) // crisp white daisies
                    : (variant == 2
                        ? new Color(0.90f, 0.82f, 1.00f) // purple wildflower / clover
                        : Color.white)); // natural mixed photo flowers

            Vector3 foot = Vector3.down * 0.04f;
            Vector3 normalCentre = foot - Vector3.up * 8.0f;

            // 2 crossed base grass cards + 3 crossed flower cards (20 verts total).
            for (int g = 0; g < 2; g++)
            {
                float a = g * (Mathf.PI * 0.5f) + 0.35f + SceneryNoise.Range(rng, -0.2f, 0.2f);
                Vector3 side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * SceneryNoise.Range(rng, 0.65f, 0.82f);
                Vector3 up = Vector3.up * SceneryNoise.Range(rng, 0.34f, 0.46f);
                b.AddLeafCard(foot, up, side, CardGrass, new Color(0.90f, 0.98f, 0.82f),
                    normalCentre, 0f, 0.36f, shade: 0.14f, bend: 0);
            }
            for (int f = 0; f < 3; f++)
            {
                float a = f * (Mathf.PI / 3f) + variant * 0.6f + SceneryNoise.Range(rng, -0.18f, 0.18f);
                Vector3 side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * SceneryNoise.Range(rng, 0.72f, 0.96f);
                Vector3 lean = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * SceneryNoise.Range(rng, -0.10f, 0.10f);
                Vector3 up = Vector3.up * SceneryNoise.Range(rng, 0.50f, 0.72f) + lean;
                b.AddLeafCard(foot, up, side, CardFlowers, VaryLeafTint(flowerTint, 0.05f, rng),
                    normalCentre, 0f, 0.54f, shade: 0.06f, bend: 0);
            }

            return b.ToMesh("Wildflower_" + variant);
        }

        internal static Mesh BuildFern(int variant, bool giant)
        {
            var b = new SceneryMeshBuilder();
            int seed = (giant ? 86100 : 61200) + variant * 271;
            var rng = new System.Random(seed);

            Color fernTint = variant == 1 ? new Color(0.84f, 0.96f, 0.78f) : new Color(0.90f, 1.00f, 0.82f);
            float scale = giant ? 1.85f : 1.0f;
            int fronds = giant ? 8 : 7;
            Vector3 foot = Vector3.down * 0.04f;
            Vector3 normalCentre = new Vector3(0f, -5.0f, 0f);

            for (int f = 0; f < fronds; f++)
            {
                bool inner = f < 2;
                float az = (f / (float)fronds) * (Mathf.PI * 2f) + variant * 0.6f + SceneryNoise.Range(rng, -0.22f, 0.22f);
                Vector3 outDir = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));
                Vector3 sideDir = new Vector3(-outDir.z, 0f, outDir.x);

                float len = (inner ? SceneryNoise.Range(rng, 0.72f, 0.92f) : SceneryNoise.Range(rng, 0.98f, 1.32f)) * scale;
                float pitch = inner ? SceneryNoise.Range(rng, 0.62f, 0.88f) : SceneryNoise.Range(rng, 0.26f, 0.48f);
                Vector3 upVec = (outDir + Vector3.up * pitch).normalized * len;
                Vector3 sideVec = sideDir * (len * (inner ? 0.52f : 0.56f));

                b.AddLeafCard(foot + outDir * 0.04f, upVec, sideVec, CardFern,
                    VaryLeafTint(fernTint, 0.06f, rng), normalCentre,
                    swayFoot: 0.02f, swayTop: 0.54f, shade: inner ? 0.08f : 0.22f, bend: giant ? 2 : 1);
            }

            return b.ToMesh((giant ? "GiantFern_" : "Fern_") + variant);
        }

        internal static Mesh BuildReedsAndCattails(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 63100 + variant * 257;
            var rng = new System.Random(seed);

            Color reedTint = Color.Lerp(new Color(.38f,.52f,.29f),new Color(.63f,.71f,.43f),variant*.37f);
            Color stalkDark = new Color(0.18f, 0.26f, 0.12f);
            Color stalkMid  = new Color(0.32f, 0.42f, 0.19f);
            Color headDark  = new Color(0.24f, 0.13f, 0.07f);
            Color headSun   = new Color(0.40f, 0.23f, 0.12f);

            Vector3 normalCentre = new Vector3(0f, -8.0f, 0f);

            // 6 crossed arching CardReeds (card 13) bunches.
            for (int i = 0; i < 6; i++)
            {
                float az = (i / 6f) * (Mathf.PI * 2f) + variant * 0.5f + SceneryNoise.Range(rng, -0.25f, 0.25f);
                Vector3 outDir = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));
                Vector3 sideDir = new Vector3(-outDir.z, 0f, outDir.x);
                float h = SceneryNoise.Range(rng, .62f, 1.32f);
                float w = SceneryNoise.Range(rng, 0.31f, .68f);
                Vector3 foot = outDir * SceneryNoise.Range(rng, 0.06f, 0.51f) - Vector3.up * 0.18f;
                Vector3 up = Vector3.up * h + outDir * SceneryNoise.Range(rng, 0.18f, 0.69f);

                b.AddLeafCard(foot, up, sideDir * w, (i%3 == 0 ? CardReeds : CardLongGrass), VaryLeafTint(reedTint, 0.06f, rng),
                    normalCentre, swayFoot: 0f, swayTop: 0.68f, shade: 0.30f, bend: 1);
            }

            // 2-3 iconic velvet-brown cattail stalks (solid submesh 0, swaying vertex alpha).
            SetSurf(b, 0);
            int cattails = 2 + (variant % 2);
            for (int c = 0; c < cattails; c++)
            {
                float az = c * 2.35f + variant * 0.8f;
                float dist = SceneryNoise.Range(rng, 0.08f, 0.42f);
                float stalkH = SceneryNoise.Range(rng, 1.04f, 1.55f);
                float lean = SceneryNoise.Range(rng, 0.08f, 0.24f);

                Vector3 outDir = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));
                Vector3 bot = outDir * dist - Vector3.up * 0.18f;
                Vector3 headBot = bot + outDir * (lean * 0.72f) + Vector3.up * (stalkH * 0.70f);
                Vector3 headTop = bot + outDir * (lean * 0.92f) + Vector3.up * (stalkH * 0.92f);
                Vector3 spikeTip = bot + outDir * lean + Vector3.up * (stalkH * 1.04f);

                FoliageMeshes.AddSmoothCylinder(b, bot, headBot, 0.024f, 0.020f, segs: 4,
                    FoliageMeshes.WithFoliageAlpha(stalkDark, 0f), FoliageMeshes.WithFoliageAlpha(stalkMid, 0.36f), false, false);
                FoliageMeshes.AddSmoothCylinder(b, headBot, headTop, 0.058f, 0.056f, segs: 5,
                    FoliageMeshes.WithFoliageAlpha(headDark, 0.42f), FoliageMeshes.WithFoliageAlpha(headSun, 0.56f), true, true);
                FoliageMeshes.AddSmoothCylinder(b, headTop, spikeTip, 0.016f, 0.005f, segs: 3,
                    FoliageMeshes.WithFoliageAlpha(stalkMid, 0.56f), FoliageMeshes.WithFoliageAlpha(stalkMid, 0.64f), false, false);
            }

            return b.ToMesh("Reeds_" + variant);
        }

        internal static Mesh BuildMushroomCluster(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 62100 + variant * 313;
            var rng = new System.Random(seed);

            Color stemBot = new Color(0.56f, 0.50f, 0.40f);
            Color stemTop = new Color(0.84f, 0.79f, 0.69f);
            Color gillCol = new Color(0.54f, 0.46f, 0.35f);

            Color capMain, capTop, capRim;
            if (variant == 0)
            {
                capMain = new Color(0.68f, 0.17f, 0.13f);
                capRim  = new Color(0.48f, 0.11f, 0.08f);
                capTop  = new Color(0.82f, 0.28f, 0.19f);
            }
            else if (variant == 1)
            {
                capMain = new Color(0.66f, 0.43f, 0.19f);
                capRim  = new Color(0.45f, 0.27f, 0.11f);
                capTop  = new Color(0.80f, 0.57f, 0.28f);
            }
            else
            {
                capMain = new Color(0.68f, 0.60f, 0.46f);
                capRim  = new Color(0.48f, 0.40f, 0.30f);
                capTop  = new Color(0.82f, 0.75f, 0.62f);
            }

            // Smooth organic curved mushroom domes + subtle worn organic surface + 2 tiny forest moss/grass cards.
            int count = 3 + (variant == 0 ? 1 : 0);
            for (int m = 0; m < count; m++)
            {
                bool big = m == 0;
                float a = m * 2.15f + variant;
                float dist = big ? 0f : SceneryNoise.Range(rng, 0.20f, 0.40f);
                float h = big ? SceneryNoise.Range(rng, 0.42f, 0.54f) : SceneryNoise.Range(rng, 0.22f, 0.36f);
                float capR = big ? SceneryNoise.Range(rng, 0.27f, 0.35f) : SceneryNoise.Range(rng, 0.16f, 0.23f);
                float capH = capR * SceneryNoise.Range(rng, 0.56f, 0.74f);
                float lean = big ? 0.04f : SceneryNoise.Range(rng, 0.06f, 0.12f);

                Vector3 basePos = new Vector3(Mathf.Cos(a) * dist, -0.06f, Mathf.Sin(a) * dist);
                Vector3 midPos  = basePos + new Vector3(Mathf.Cos(a) * (lean * 0.4f), h * 0.52f, Mathf.Sin(a) * (lean * 0.4f));
                Vector3 topPos  = basePos + new Vector3(Mathf.Cos(a) * lean, h, Mathf.Sin(a) * lean);

                SetSurf(b, RealLook.WornPlaster, tint: 0.25f, shade: 0.12f);
                FoliageMeshes.AddSmoothTaperedLimb(b, new[] { basePos, midPos, topPos },
                    new[] { capR * 0.30f, capR * 0.22f, capR * 0.18f }, segs: 6, stemTop, stemBot, seed + m * 23, false, false);

                // Smooth curved 2-ring dome cap (eliminates harsh pointed cones!).
                const int segs = 8;
                var verts = new Vector3[segs * 2 + 2];
                var cols  = new Color[segs * 2 + 2];
                for (int j = 0; j < segs; j++)
                {
                    float ca = (j / (float)segs) * (Mathf.PI * 2f);
                    float wob = 0.94f + 0.12f * SceneryNoise.Hash(m * 17 + j, seed, 5);
                    verts[j] = topPos + new Vector3(Mathf.Cos(ca) * capR * wob, -0.02f, Mathf.Sin(ca) * capR * wob);
                    cols[j] = capRim;

                    float midR = capR * 0.70f * wob;
                    verts[segs + j] = topPos + new Vector3(Mathf.Cos(ca) * midR, capH * 0.68f, Mathf.Sin(ca) * midR);
                    cols[segs + j] = (variant == 0 && (j & 1) == 0) ? new Color(0.92f, 0.89f, 0.81f) : capMain;
                }
                int apexIdx = segs * 2;
                int gillIdx = segs * 2 + 1;
                verts[apexIdx] = topPos + Vector3.up * capH;
                cols[apexIdx] = capTop;
                verts[gillIdx] = topPos - Vector3.up * 0.04f;
                cols[gillIdx] = gillCol;

                var tris = new List<int>(segs * 12);
                for (int j = 0; j < segs; j++)
                {
                    int jn = (j + 1) % segs;
                    tris.Add(j); tris.Add(segs + j); tris.Add(segs + jn);
                    tris.Add(j); tris.Add(segs + jn); tris.Add(jn);
                    tris.Add(apexIdx); tris.Add(segs + jn); tris.Add(segs + j);
                    tris.Add(gillIdx); tris.Add(j); tris.Add(jn);
                }
                b.AddSmoothIndexed(verts, cols, tris.ToArray(), normalUpBias: 0.25f);
            }

            // Tiny mossy grass cards at the base of the mushroom cluster.
            SetSurf(b, 0);
            Vector3 nc = new Vector3(0f, -6f, 0f);
            b.AddLeafCard(new Vector3(0.08f, -0.04f, -0.05f), Vector3.up * 0.26f, Vector3.right * 0.42f,
                CardGrass, new Color(0.80f, 0.90f, 0.74f), nc, 0f, 0.28f, shade: 0.20f, bend: 0);
            b.AddLeafCard(new Vector3(-0.06f, -0.04f, 0.06f), Vector3.up * 0.24f, Vector3.forward * 0.38f,
                CardGrass, new Color(0.76f, 0.88f, 0.72f), nc, 0f, 0.28f, shade: 0.24f, bend: 0);

            return b.ToMesh("Mushroom_" + variant);
        }

        internal static Mesh BuildHangingMoss(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 78900 + variant * 61;
            var rng = new System.Random(seed);

            Color mossTint = new Color(0.84f, 0.90f, 0.74f); // silvery-sage Spanish moss
            Vector3 nc = new Vector3(0f, 1.2f, 0f);

            int strips = variant == 0 ? 5 : 6;
            for (int i = 0; i < strips; i++)
            {
                float a = (i / (float)strips) * Mathf.PI + SceneryNoise.Range(rng, -0.25f, 0.25f);
                float ox = i == 0 ? 0f : SceneryNoise.Range(rng, -0.32f, 0.32f);
                float oz = i == 0 ? 0f : SceneryNoise.Range(rng, -0.22f, 0.22f);
                float len = (variant == 0 ? 2.15f : 2.65f) * SceneryNoise.Range(rng, 0.72f, 1.08f);
                float w = SceneryNoise.Range(rng, 0.48f, 0.76f);

                Vector3 foot = new Vector3(ox, -0.04f * i, oz);
                Vector3 up = -Vector3.up * len + new Vector3(SceneryNoise.Range(rng, -0.10f, 0.10f), 0f, SceneryNoise.Range(rng, -0.10f, 0.10f));
                Vector3 side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * w;
                int card = (i & 1) == 0 ? CardBareTwigs : CardFeatherLeaves;

                b.AddLeafCard(foot, up, side, card, VaryLeafTint(mossTint, 0.06f, rng), nc,
                    swayFoot: 0.06f, swayTop: 0.76f, shade: 0.20f, bend: 1);
            }

            return b.ToMesh("HangingMoss_" + variant);
        }

        internal static Mesh BuildVine(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 79150 + variant * 73;
            var rng = new System.Random(seed);

            Color vineTint = new Color(0.84f, 0.95f, 0.76f);
            Vector3 nc = new Vector3(0f, 1.0f, 0f);
            float totalLen = 2.0f + variant * 0.55f;

            int segs = 4;
            for (int i = 0; i < segs; i++)
            {
                float u = i / (float)segs;
                float y = -u * totalLen;
                float swX = Mathf.Sin(u * Mathf.PI * 1.5f + variant) * 0.22f;
                float swZ = Mathf.Cos(u * Mathf.PI * 1.2f) * 0.16f;
                float a = i * 1.15f + variant;
                Vector3 foot = new Vector3(swX, y, swZ);
                Vector3 up = new Vector3(SceneryNoise.Range(rng, -0.14f, 0.14f), -(totalLen / segs) * 1.45f, SceneryNoise.Range(rng, -0.14f, 0.14f));
                Vector3 side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * SceneryNoise.Range(rng, 0.45f, 0.68f);

                b.AddLeafCard(foot, up, side, (i & 1) == 0 ? CardSmallLeaves : CardFeatherLeaves,
                    VaryLeafTint(vineTint, 0.06f, rng), nc,
                    swayFoot: Mathf.Lerp(0.05f, 0.45f, u), swayTop: Mathf.Lerp(0.25f, 0.78f, u),
                    shade: 0.14f + u * 0.12f, bend: 0);
            }

            return b.ToMesh("Vine_" + variant);
        }

        internal static Mesh BuildCropClump(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 79600 + variant * 89;
            var rng = new System.Random(seed);

            Color grainTint = variant == 1
                ? new Color(1.00f, 0.90f, 0.66f) // deep golden wheat
                : new Color(1.00f, 0.95f, 0.76f); // sunlit ripe grain
            Vector3 nc = new Vector3(0f, -8.0f, 0f);

            // 4 lush overlapping CardGrain (card 14) rows/crossed clusters for farm crop patches.
            for (int i = 0; i < 4; i++)
            {
                float a = (i / 4f) * Mathf.PI + variant * 0.4f + SceneryNoise.Range(rng, -0.18f, 0.18f);
                float ox = (i == 0 ? 0f : Mathf.Cos(a * 2f) * 0.24f);
                float oz = (i == 0 ? 0f : Mathf.Sin(a * 2f) * 0.24f);
                float h = SceneryNoise.Range(rng, 0.95f, 1.32f);
                float w = SceneryNoise.Range(rng, 0.85f, 1.18f);
                Vector3 foot = new Vector3(ox, -0.05f, oz);
                Vector3 up = Vector3.up * h + new Vector3(SceneryNoise.Range(rng, -0.14f, 0.14f), 0f, SceneryNoise.Range(rng, -0.14f, 0.14f));
                Vector3 side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * w;

                b.AddLeafCard(foot, up, side, CardGrain, VaryLeafTint(grainTint, 0.05f, rng),
                    nc, swayFoot: 0f, swayTop: 0.62f, shade: 0.10f, bend: 1);
            }

            return b.ToMesh("CropClump_" + variant);
        }

        internal static Mesh BuildTumbleweed(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 12400 + variant * 311;
            var rng = new System.Random(seed);

            Color twigTint = new Color(0.84f, 0.74f, 0.56f);
            float radius = SceneryNoise.Range(rng, 0.52f, 0.68f);
            Vector3 center = Vector3.up * (radius * 0.84f);

            // 8 crossed 3D-oriented BareTwigs (card 15) forming a light airy dry-twig ball (~32 verts).
            for (int i = 0; i < 8; i++)
            {
                Quaternion q = Quaternion.Euler(
                    SceneryNoise.Range(rng, -55f, 55f),
                    (i / 8f) * 180f + SceneryNoise.Range(rng, -20f, 20f),
                    SceneryNoise.Range(rng, -45f, 45f));
                float sz = radius * SceneryNoise.Range(rng, 1.55f, 1.95f);
                Vector3 up = q * Vector3.up * sz;
                Vector3 side = q * Vector3.right * sz;
                b.AddLeafCard(center - up * 0.5f, up, side, CardBareTwigs,
                    VaryLeafTint(twigTint, 0.07f, rng), center,
                    swayFoot: 0.05f, swayTop: 0.25f, shade: (i < 3) ? 0.34f : 0.14f, bend: 0);
            }

            return b.ToMesh("Tumbleweed_" + variant);
        }

        // =====================================================================================
        //  SHARED REAL TREE & LEAF CLUMP HELPERS
        // =====================================================================================

        static void AddLeafClump(SceneryMeshBuilder b, Vector3 clumpCenter, float clumpR, int pairCount,
                                 int primaryCard, int accentCard, Color clumpTint,
                                 Vector3 crownCenter, float crownRadius, float minY, float maxY,
                                 System.Random rng)
        {
            float ySpan = Mathf.Max(1.0f, maxY - minY);
            float baseAz = SceneryNoise.Range(rng, 0f, Mathf.PI * 2f);

            for (int p = 0; p < pairCount; p++)
            {
                float frac = p / (float)Mathf.Max(1, pairCount);
                float a = baseAz + p * 2.39996f + SceneryNoise.Range(rng, -0.22f, 0.22f);
                float rDist = p == 0 ? clumpR * 0.12f : clumpR * SceneryNoise.Range(rng, 0.28f, 0.68f);
                float yOff = (p == 0 ? 0.22f : SceneryNoise.Range(rng, -0.42f, 0.48f)) * clumpR;
                Vector3 pos = clumpCenter + new Vector3(Mathf.Cos(a) * rDist, yOff, Mathf.Sin(a) * rDist);

                Vector3 fromCrown = pos - crownCenter;
                float dist01 = Mathf.Clamp01(fromCrown.magnitude / Mathf.Max(1f, crownRadius));
                Vector3 outDir = fromCrown.sqrMagnitude > 1e-4f ? fromCrown.normalized : Vector3.up;
                float hNorm = Mathf.Clamp01((pos.y - minY) / ySpan);
                float sunFactor = Mathf.Clamp01(Vector3.Dot(outDir, SunDir) * 0.5f + 0.5f);

                // Inner & lower cards darker via shade; upper sunlit exterior bright and airy.
                float shade = Mathf.Clamp01((1f - dist01) * 0.38f + (1f - hNorm) * 0.26f + (1f - sunFactor) * 0.12f);
                float cardW = clumpR * SceneryNoise.Range(rng, 1.05f, 1.38f);
                float cardH = cardW * SceneryNoise.Range(rng, 0.88f, 1.10f);
                float swayFoot = Mathf.Lerp(0.16f, 0.34f, hNorm) * (0.45f + 0.55f * dist01);
                float swayTop = Mathf.Lerp(0.42f, 0.82f, hNorm) * (0.45f + 0.55f * dist01);

                Color cA = VaryLeafTint(clumpTint, 0.05f, rng);
                Color cB = VaryLeafTint(clumpTint, 0.05f, rng);
                int cardA = (p == pairCount - 1 && frac > 0.5f) ? accentCard : primaryCard;
                int cardB = (p % 2 == 0) ? primaryCard : accentCard;

                EmitCrossedTiltedPair(b, pos, outDir, cardW, cardH, cardA, cardB, cA, cB,
                    crownCenter, swayFoot, swayTop, shade, a, rng);
            }
        }

        static void AddBlossomClump(SceneryMeshBuilder b, Vector3 clumpCenter, float clumpR, int pairCount,
                                    Color pinkTint, Color greenTint,
                                    Vector3 crownCenter, float crownRadius, float minY, float maxY,
                                    System.Random rng)
        {
            float ySpan = Mathf.Max(1.0f, maxY - minY);
            float baseAz = SceneryNoise.Range(rng, 0f, Mathf.PI * 2f);

            for (int p = 0; p < pairCount; p++)
            {
                float a = baseAz + p * 2.39996f + SceneryNoise.Range(rng, -0.22f, 0.22f);
                float rDist = p == 0 ? clumpR * 0.14f : clumpR * SceneryNoise.Range(rng, 0.26f, 0.66f);
                float yOff = (p == 0 ? 0.20f : SceneryNoise.Range(rng, -0.40f, 0.46f)) * clumpR;
                Vector3 pos = clumpCenter + new Vector3(Mathf.Cos(a) * rDist, yOff, Mathf.Sin(a) * rDist);

                Vector3 fromCrown = pos - crownCenter;
                float dist01 = Mathf.Clamp01(fromCrown.magnitude / Mathf.Max(1f, crownRadius));
                Vector3 outDir = fromCrown.sqrMagnitude > 1e-4f ? fromCrown.normalized : Vector3.up;
                float hNorm = Mathf.Clamp01((pos.y - minY) / ySpan);

                float shade = Mathf.Clamp01((1f - dist01) * 0.34f + (1f - hNorm) * 0.24f);
                float cardW = clumpR * SceneryNoise.Range(rng, 1.04f, 1.36f);
                float cardH = cardW * SceneryNoise.Range(rng, 0.88f, 1.08f);
                float swayFoot = Mathf.Lerp(0.18f, 0.36f, hNorm);
                float swayTop = Mathf.Lerp(0.45f, 0.84f, hNorm);

                // Innermost / lowest card shows fresh spring green leaves; outer sunlit cards are pale pink blossom on card 4!
                bool greenAccent = (p == pairCount - 1);
                Color cA = VaryLeafTint(pinkTint, 0.04f, rng);
                Color cB = VaryLeafTint(greenAccent ? greenTint : pinkTint, 0.04f, rng);
                int cardB = greenAccent ? CardFeatherLeaves : CardSmallLeaves;

                EmitCrossedTiltedPair(b, pos, outDir, cardW, cardH, CardSmallLeaves, cardB, cA, cB,
                    crownCenter, swayFoot, swayTop, shade, a, rng);
            }
        }

        static void AddPineUmbrellaClump(SceneryMeshBuilder b, Vector3 clumpCenter, float clumpR, int pairs,
                                         Color clumpTint, Vector3 crownCenter, float crownRadius,
                                         float minY, float maxY, System.Random rng)
        {
            float ySpan = Mathf.Max(1.0f, maxY - minY);
            float baseAz = SceneryNoise.Range(rng, 0f, Mathf.PI * 2f);

            for (int p = 0; p < pairs; p++)
            {
                float a = baseAz + p * 2.39996f + SceneryNoise.Range(rng, -0.22f, 0.22f);
                float rDist = p == 0 ? clumpR * 0.14f : clumpR * SceneryNoise.Range(rng, 0.30f, 0.74f);
                // Flatter umbrella pad vertical spread.
                float yOff = (p == 0 ? 0.16f : SceneryNoise.Range(rng, -0.22f, 0.26f)) * clumpR;
                Vector3 pos = clumpCenter + new Vector3(Mathf.Cos(a) * rDist, yOff, Mathf.Sin(a) * rDist);

                Vector3 fromCrown = pos - crownCenter;
                float dist01 = Mathf.Clamp01(fromCrown.magnitude / Mathf.Max(1f, crownRadius));
                Vector3 outDir = fromCrown.sqrMagnitude > 1e-4f ? fromCrown.normalized : Vector3.up;
                float hNorm = Mathf.Clamp01((pos.y - minY) / ySpan);
                float shade = Mathf.Clamp01((1f - dist01) * 0.34f + (1f - hNorm) * 0.32f);

                float cardW = clumpR * SceneryNoise.Range(rng, 1.15f, 1.48f);
                float cardH = cardW * SceneryNoise.Range(rng, 0.72f, 0.90f);
                Color cA = VaryLeafTint(clumpTint, 0.05f, rng);
                Color cB = VaryLeafTint(clumpTint, 0.05f, rng);

                EmitCrossedTiltedPair(b, pos, outDir, cardW, cardH, CardPineTuft, CardPineTuft, cA, cB,
                    crownCenter, 0.18f, 0.68f, shade, a, rng);
            }
        }

        static void EmitCrossedTiltedPair(SceneryMeshBuilder b, Vector3 pos, Vector3 outDir,
                                          float cardW, float cardH, int cardA, int cardB,
                                          Color cA, Color cB, Vector3 normalCentre,
                                          float swayFoot, float swayTop, float shade,
                                          float yawSeed, System.Random rng)
        {
            // Derive a distinct 3D horizontal azimuth from golden-angle yawSeed so cards inside a clump
            // NEVER align parallel to one another or all face the same radial direction.
            float azA = yawSeed + SceneryNoise.Range(rng, -0.65f, 0.65f);
            Vector3 faceA = new Vector3(Mathf.Cos(azA), 0f, Mathf.Sin(azA));
            Vector3 sideFlatA = new Vector3(-faceA.z, 0f, faceA.x);

            float tiltA = SceneryNoise.Range(rng, 0.28f, 0.68f);
            Vector3 upA = (Vector3.up + faceA * tiltA).normalized * cardH;
            float rollA = SceneryNoise.Range(rng, -0.32f, 0.32f);
            Vector3 sideA = (sideFlatA * Mathf.Cos(rollA) + Vector3.up * Mathf.Sin(rollA)).normalized * cardW;

            b.AddLeafCard(pos - upA * 0.5f, upA, sideA, cardA, cA, normalCentre, swayFoot, swayTop, shade, bend: 0);

            // Card B: crossed ~78..102 deg in azimuth from Card A and tilted ~36..56 deg with opposite subtle roll
            // so aerial, horizontal, and chase-cam views all read a lush 3D volume with zero edge-on gaps.
            float azB = azA + Mathf.PI * 0.5f + SceneryNoise.Range(rng, -0.22f, 0.22f);
            Vector3 faceB = new Vector3(Mathf.Cos(azB), 0f, Mathf.Sin(azB));
            Vector3 sideFlatB = new Vector3(-faceB.z, 0f, faceB.x);
            float tiltB = SceneryNoise.Range(rng, 0.58f, 1.02f) * (rng.Next(2) == 0 ? 1f : -1f);
            Vector3 upB = (Vector3.up * 0.78f + faceB * tiltB).normalized * (cardH * 0.96f);
            float rollB = SceneryNoise.Range(rng, -0.28f, 0.28f);
            Vector3 sideB = (sideFlatB * Mathf.Cos(rollB) + Vector3.up * Mathf.Sin(rollB)).normalized * (cardW * 0.96f);

            b.AddLeafCard(pos - upB * 0.5f, upB, sideB, cardB, cB, normalCentre,
                swayFoot, swayTop, Mathf.Clamp01(shade + 0.05f), bend: 0);
        }

        /// <summary>
        /// Smooth tapered bark trunk or branch with continuous cylindrical wrap UV0 (<see cref="SceneryMeshBuilder.AddSmoothQuadWithUV"/>)
        /// so photo bark wraps seamlessly and vertices weld cleanly along every ring (3x fewer vertices than planar-split smooth tubes).
        /// </summary>
        internal static void AddBarkLimb(SceneryMeshBuilder b, Vector3[] spine, float[] radii,
                                         int segs, int barkLayer, Color lightCol, Color darkCol, int seed,
                                         float rootFlareAmp = 0.15f, float baseShade = 0.22f, float topShade = 0.22f,
                                         float tintStrength = 0.55f)
        {
            int pCount = spine.Length;
            if (pCount < 2 || segs < 3) return;

            Vector3[] tangents, normals, binormals;
            ComputeLimbFrames(spine, Vector3.right, out tangents, out normals, out binormals);

            var ringVerts = new Vector3[pCount * segs];
            var ringNorms = new Vector3[pCount * segs];
            var ringCols  = new Color[pCount * segs];
            var ringV     = new float[pCount];
            var ringCirc  = new float[pCount];

            float vAccum = 0f;
            float buttressPhase = SceneryNoise.Hash(seed, 5, 13) * Mathf.PI * 2f;

            for (int i = 0; i < pCount; i++)
            {
                if (i > 0)
                    vAccum += Vector3.Distance(spine[i - 1], spine[i]);
                ringV[i] = vAccum;
                ringCirc[i] = Mathf.Max(0.18f, Mathf.PI * 2f * radii[i]);

                float u = i / (float)(pCount - 1);
                Vector3 c = spine[i];
                Vector3 n = normals[i];
                Vector3 bn = binormals[i];
                float rad = radii[i];
                float flareWeight = rootFlareAmp > 0.001f ? (1f - SceneryNoise.SmoothStep(0.0f, 0.30f, u)) : 0f;

                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f);
                    float gnarl = 0.94f + 0.12f * SceneryNoise.Hash(i * 13 + j, seed, 7);
                    float buttress = 1f + flareWeight * rootFlareAmp * Mathf.Cos(a * 3f + buttressPhase);
                    Vector3 dir = n * Mathf.Cos(a) + bn * Mathf.Sin(a);
                    int idx = i * segs + j;
                    ringVerts[idx] = c + dir * (rad * gnarl * buttress);
                    ringNorms[idx] = dir;

                    float rootAO = SceneryNoise.SmoothStep(0.0f, 0.28f, u);
                    float sideSun = Mathf.Clamp01(Vector3.Dot(dir, SunDir) * 0.45f + 0.55f);
                    ringCols[idx] = Color.Lerp(darkCol, lightCol, Mathf.Clamp01(rootAO * 0.50f + sideSun * 0.50f));
                }
            }

            for (int i = 0; i < pCount - 1; i++)
            {
                float uMid = (i + 0.5f) / (pCount - 1);
                float segShade = uMid < 0.25f ? baseShade : (uMid > 0.72f ? topShade : 0.04f);
                SetSurf(b, barkLayer, tint: tintStrength, turn: false, shade: segShade);

                int r0 = i * segs;
                int r1 = (i + 1) * segs;
                float circMid = 0.5f * (ringCirc[i] + ringCirc[i + 1]);
                float v0 = ringV[i];
                float v1 = ringV[i + 1];

                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    float uA = (j / (float)segs) * circMid;
                    float uB = ((j + 1) / (float)segs) * circMid;

                    int p00 = r0 + j;
                    int p01 = r0 + jNext;
                    int p10 = r1 + j;
                    int p11 = r1 + jNext;

                    // Outward winding verified for binormal = Cross(tangent, normal): (p00, p01, p11, p10).
                    b.AddSmoothQuadWithUV(
                        ringVerts[p00], ringVerts[p01], ringVerts[p11], ringVerts[p10],
                        ringNorms[p00], ringNorms[p01], ringNorms[p11], ringNorms[p10],
                        ringCols[p00], ringCols[p01], ringCols[p11], ringCols[p10],
                        new Vector2(uA, v0), new Vector2(uB, v0), new Vector2(uB, v1), new Vector2(uA, v1));
                }
            }
            SetSurf(b, 0);
        }

        static void ComputeLimbFrames(Vector3[] points, Vector3 fallbackRef,
                                      out Vector3[] tangents, out Vector3[] normals, out Vector3[] binormals)
        {
            int n = points.Length;
            tangents = new Vector3[n];
            normals = new Vector3[n];
            binormals = new Vector3[n];

            for (int i = 0; i < n; i++)
            {
                Vector3 d = i == 0 ? points[1] - points[0]
                    : (i == n - 1 ? points[n - 1] - points[n - 2] : points[i + 1] - points[i - 1]);
                tangents[i] = d.sqrMagnitude > 1e-8f ? d.normalized : Vector3.up;
            }

            Vector3 refAxis = Mathf.Abs(Vector3.Dot(tangents[0], fallbackRef)) > 0.92f
                ? (fallbackRef == Vector3.right ? Vector3.forward : Vector3.right)
                : fallbackRef;
            normals[0] = Vector3.Cross(refAxis, tangents[0]).normalized;
            binormals[0] = Vector3.Cross(tangents[0], normals[0]).normalized;

            for (int i = 1; i < n; i++)
            {
                Quaternion rot = Quaternion.FromToRotation(tangents[i - 1], tangents[i]);
                Vector3 nrm = rot * normals[i - 1];
                nrm -= tangents[i] * Vector3.Dot(nrm, tangents[i]);
                normals[i] = nrm.sqrMagnitude > 1e-8f ? nrm.normalized : normals[i - 1];
                binormals[i] = Vector3.Cross(tangents[i], normals[i]).normalized;
            }
        }

        static Vector3 SampleSpine(Vector3[] pts, float u)
        {
            float scaled = Mathf.Clamp01(u) * (pts.Length - 1);
            int idx = Mathf.Clamp(Mathf.FloorToInt(scaled), 0, pts.Length - 2);
            return Vector3.Lerp(pts[idx], pts[idx + 1], scaled - idx);
        }

        static Color VaryLeafTint(Color c, float amount, System.Random rng)
        {
            float dr = ((float)rng.NextDouble() * 2f - 1f) * amount;
            float dg = ((float)rng.NextDouble() * 2f - 1f) * amount * 0.75f;
            float db = ((float)rng.NextDouble() * 2f - 1f) * amount * 0.85f;
            return new Color(
                Mathf.Clamp01(c.r + dr),
                Mathf.Clamp01(c.g + dg),
                Mathf.Clamp01(c.b + db),
                1f);
        }

        static Color ScaleRgb(Color c, float mul)
        {
            return new Color(
                Mathf.Clamp01(c.r * mul),
                Mathf.Clamp01(c.g * mul),
                Mathf.Clamp01(c.b * mul),
                1f);
        }

        static void AddUpwardTri(SceneryMeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Color c0, Color c1, Color c2)
        {
            if (Vector3.Cross(p1 - p0, p2 - p0).y >= 0f)
                b.AddFlatTriangle(p0, p1, p2, c0, c1, c2, normalUpBias: 0.20f);
            else
                b.AddFlatTriangle(p0, p2, p1, c0, c2, c1, normalUpBias: 0.20f);
        }
    }
}
