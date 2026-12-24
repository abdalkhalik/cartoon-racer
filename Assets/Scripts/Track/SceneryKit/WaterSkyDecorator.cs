using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Stylized Balanced &amp; Best world decorators for the four water levels (Candy Bay, Choco Rapids,
    /// Sugar Sprint, Thunder Bay) and two sky levels (Sky Meadow, Sky Factory).
    /// Keeps all physics colliders untouched (Wall_L/Wall_R/Road/Shoulder/Ground stay intact), uses
    /// only the shared SceneryLit material + CartoonRacer/Water + Glow, batches statically, and
    /// leaves Classic tier 100% unchanged. Never touches <see cref="UnityEngine.Random"/>.
    /// </summary>
    public static class WaterSkyDecorator
    {
        const string WaterMatTemplatePath = "CRMats/CR_Water";
        const string WaterShaderName = "CartoonRacer/Water";

        static readonly Dictionary<string, Material> WaterMaterials = new Dictionary<string, Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            WaterMaterials.Clear();
        }

        internal static void ReleaseCachedMaterials()
        {
            foreach (var kv in WaterMaterials)
            {
                if (kv.Value != null)
                    Object.DestroyImmediate(kv.Value);
            }
            WaterMaterials.Clear();
        }

        internal static Material GetWaterMaterial(TrackDefinition def)
        {
            bool isRealTigris = RealLook.ActiveFor(def);
            string key = (def != null ? def.Name : "WaterDefault") + (isRealTigris ? "_RealTigris" : string.Empty);
            Material existing;
            if (WaterMaterials.TryGetValue(key, out existing) && existing != null)
                return existing;

            Material template = Resources.Load<Material>(WaterMatTemplatePath);
            Material mat;
            if (template != null)
            {
                mat = new Material(template) { name = "CR_Water_" + key.Replace(" ", "") };
            }
            else
            {
                Shader sh = Shader.Find(WaterShaderName);
                if (sh == null)
                    return MatFactory.Solid(def != null ? def.Road : new Color(0.14f, 0.52f, 0.88f), 0.75f);
                mat = new Material(sh) { name = "CR_Water_" + key.Replace(" ", "") };
            }

            mat.enableInstancing = true;
            if (mat.HasProperty("_RippleNormalMap"))
                mat.SetTexture("_RippleNormalMap", FXTextures.WaterRippleNormal);

            if (isRealTigris)
            {
                // Afternoon Tigris river: earthy green-brown (#5b6046 deep via _AccentColor + #7c7a58 shallow,
                // darkened slightly for afternoon sun/exposure), visible long thin ripples, restrained Fresnel
                // (power 4, strength 0.62) with muted blue-grey sky tint so mid-river reads ~55% water / ~45% mirror.
                mat.SetColor("_ShallowColor", new Color(0.390f, 0.390f, 0.260f));
                mat.SetColor("_DeepColor", new Color(0.360f, 0.240f, 0.010f));
                mat.SetColor("_AccentColor", new Color(0.220f, 0.250f, 0.140f));
                mat.SetColor("_SkyTintColor", new Color(0.600f, 0.660f, 0.680f));
                mat.SetColor("_FoamColor", new Color(0.700f, 0.680f, 0.580f));
                mat.SetColor("_SunGlintColor", new Color(1.000f, 0.860f, 0.580f));
                mat.SetFloat("_WaveAmp", 0.0f);
                mat.SetFloat("_WaveFreq", 0.10f);
                mat.SetFloat("_WaveSpeed", 0.45f);
                mat.SetFloat("_RippleScale", 0.044f);
                mat.SetFloat("_RippleStrength", 0.48f);
                mat.SetVector("_RippleSpeedA", new Vector4(0.022f, 0.004f, 0f, 0f));
                mat.SetVector("_RippleSpeedB", new Vector4(0.014f, -0.005f, 0f, 0f));
                mat.SetFloat("_FresnelPower", 4.0f);
                mat.SetFloat("_FresnelStrength", 0.62f);
                mat.SetFloat("_GlintPower", 54f);
                mat.SetFloat("_GlintIntensity", 0.78f);
                mat.SetFloat("_FoamScale", 0.14f);
                mat.SetFloat("_FoamSpeed", 0.16f);
                mat.SetFloat("_FoamStrength", 0.08f);

                WaterMaterials[key] = mat;
                return mat;
            }

            bool isThunderBay = def != null && (def.Name == "Thunder Bay" || def.Theme == TrackTheme.SunnyMeadow);
            bool isChocoRapids = def != null && def.Name == "Choco Rapids";
            bool isSugarSprint = def != null && def.Name == "Sugar Sprint";

            if (isThunderBay)
            {
                mat.SetColor("_ShallowColor", new Color(0.11f, 0.56f, 0.62f));
                mat.SetColor("_DeepColor", new Color(0.04f, 0.18f, 0.40f));
                mat.SetColor("_SkyTintColor", new Color(0.52f, 0.62f, 0.72f));
                mat.SetColor("_FoamColor", new Color(0.90f, 0.94f, 0.97f));
                mat.SetColor("_SunGlintColor", new Color(0.90f, 0.94f, 1.00f));
                mat.SetFloat("_WaveAmp", 0.074f);
                mat.SetFloat("_WaveFreq", 0.24f);
                mat.SetFloat("_WaveSpeed", 2.05f);
                mat.SetFloat("_RippleScale", 0.082f);
                mat.SetFloat("_RippleStrength", 0.42f);
                mat.SetFloat("_FresnelPower", 3.2f);
                mat.SetFloat("_FresnelStrength", 0.58f);
                mat.SetFloat("_GlintPower", 76f);
                mat.SetFloat("_GlintIntensity", 0.95f);
                mat.SetFloat("_FoamStrength", 1.08f);
            }
            else if (isChocoRapids)
            {
                mat.SetColor("_ShallowColor", new Color(0.16f, 0.80f, 0.84f));
                mat.SetColor("_DeepColor", new Color(0.06f, 0.36f, 0.78f));
                mat.SetColor("_SkyTintColor", new Color(0.76f, 0.90f, 0.98f));
                mat.SetColor("_FoamColor", new Color(0.97f, 0.96f, 0.92f));
                mat.SetColor("_AccentColor", new Color(0.32f, 0.15f, 0.065f));
                mat.SetColor("_SunGlintColor", new Color(1.00f, 0.97f, 0.86f));
                mat.SetFloat("_WaveAmp", 0.068f);
                mat.SetFloat("_WaveFreq", 0.25f);
                mat.SetFloat("_WaveSpeed", 2.20f);
                mat.SetFloat("_RippleScale", 0.085f);
                mat.SetFloat("_RippleStrength", 0.38f);
                mat.SetVector("_RippleSpeedA", new Vector4(0.062f, 0.038f, 0f, 0f));
                mat.SetVector("_RippleSpeedB", new Vector4(-0.044f, 0.056f, 0f, 0f));
                mat.SetFloat("_FresnelPower", 3.6f);
                mat.SetFloat("_FresnelStrength", 0.48f);
                mat.SetFloat("_GlintPower", 96f);
                mat.SetFloat("_GlintIntensity", 1.25f);
                mat.SetFloat("_FoamStrength", 1.12f);
            }
            else if (isSugarSprint)
            {
                mat.SetColor("_ShallowColor", new Color(0.20f, 0.88f, 0.86f));
                mat.SetColor("_DeepColor", new Color(0.05f, 0.36f, 0.84f));
                mat.SetColor("_SkyTintColor", new Color(0.80f, 0.91f, 0.99f));
                mat.SetColor("_FoamColor", new Color(0.97f, 0.99f, 1.00f));
                mat.SetColor("_SunGlintColor", new Color(1.00f, 0.97f, 0.88f));
                mat.SetFloat("_WaveAmp", 0.058f);
                mat.SetFloat("_WaveFreq", 0.21f);
                mat.SetFloat("_WaveSpeed", 1.85f);
                mat.SetFloat("_RippleScale", 0.072f);
                mat.SetFloat("_RippleStrength", 0.33f);
                mat.SetFloat("_FresnelPower", 3.8f);
                mat.SetFloat("_FresnelStrength", 0.50f);
                mat.SetFloat("_GlintPower", 108f);
                mat.SetFloat("_GlintIntensity", 1.32f);
                mat.SetFloat("_FoamStrength", 1.02f);
            }
            else // Candy Bay
            {
                mat.SetColor("_ShallowColor", new Color(0.22f, 0.87f, 0.84f));
                mat.SetColor("_DeepColor", new Color(0.07f, 0.42f, 0.84f));
                mat.SetColor("_SkyTintColor", new Color(0.76f, 0.91f, 1.00f));
                mat.SetColor("_FoamColor", new Color(0.97f, 0.99f, 1.00f));
                mat.SetColor("_SunGlintColor", new Color(1.00f, 0.98f, 0.88f));
                mat.SetFloat("_WaveAmp", 0.050f);
                mat.SetFloat("_WaveFreq", 0.20f);
                mat.SetFloat("_WaveSpeed", 1.60f);
                mat.SetFloat("_RippleScale", 0.070f);
                mat.SetFloat("_RippleStrength", 0.30f);
                mat.SetFloat("_FresnelPower", 3.8f);
                mat.SetFloat("_FresnelStrength", 0.48f);
                mat.SetFloat("_GlintPower", 104f);
                mat.SetFloat("_GlintIntensity", 1.22f);
                mat.SetFloat("_FoamStrength", 1.00f);
            }

            WaterMaterials[key] = mat;
            return mat;
        }

        static void ComputeTrackBounds(List<Vector3> centers, out Vector3 minPt, out Vector3 maxPt, out Vector3 midPt)
        {
            minPt = centers[0];
            maxPt = centers[0];
            for (int i = 1; i < centers.Count; i++)
            {
                minPt = Vector3.Min(minPt, centers[i]);
                maxPt = Vector3.Max(maxPt, centers[i]);
            }
            midPt = (minPt + maxPt) * 0.5f;
        }

        static bool IsInStartZone(int index, int n)
        {
            int idx = ((index % n) + n) % n;
            return idx >= n - 24 || idx <= 24;
        }

        static Vector3 WaypointForward(List<Vector3> centers, int index)
        {
            int n = centers.Count;
            Vector3 d = centers[(index + 1) % n] - centers[(index - 1 + n) % n];
            d.y = 0f;
            return d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.forward;
        }

        // =====================================================================================
        //  1. WATER LEVELS (Candy Bay, Choco Rapids, Sugar Sprint, Thunder Bay)
        // =====================================================================================

        public static void DecorateWaterLevel(Transform root, TrackDefinition def,
                                              List<Vector3> centers, List<Vector3> rights)
        {
            if (root == null || def == null || centers == null || centers.Count < 16) return;

            int n = centers.Count;
            float half = def.Width * 0.5f;
            int seed = (def.Name != null ? def.Name.GetHashCode() : 17) ^ ((int)def.Vehicle * 4099);

            bool isThunderBay  = def.Name == "Thunder Bay" || def.Theme == TrackTheme.SunnyMeadow;
            bool isChocoRapids = def.Name == "Choco Rapids";
            bool isSugarSprint = def.Name == "Sugar Sprint";
            bool isCandyWorld  = !isThunderBay;

            Vector3 trackMin, trackMax, trackMid;
            ComputeTrackBounds(centers, out trackMin, out trackMax, out trackMid);

            Vector3[] lineL = BiomePlaceUtil.ExtractWallPolyline(root, "Wall_L", centers, rights, -(half + 2.0f));
            Vector3[] lineR = BiomePlaceUtil.ExtractWallPolyline(root, "Wall_R", centers, rights,   half + 2.0f);

            Material sceneryMat = MatFactory.Scenery(Color.white, 0f);
            Material waterMat   = GetWaterMaterial(def);
            Material glowMat    = MatFactory.Glow(
                isThunderBay ? new Color(1.00f, 0.80f, 0.34f) : new Color(1.00f, 0.90f, 0.42f),
                isThunderBay ? 2.1f : 1.7f);

            var surfaceRoot = new GameObject("Water_Surface").transform;
            surfaceRoot.SetParent(root, false);
            var shadowRoot = new GameObject("Water_Shadow").transform;
            shadowRoot.SetParent(root, false);
            var detailRoot = new GameObject("Water_Detail").transform;
            detailRoot.SetParent(root, false);
            var glowRoot = new GameObject("Water_Glow").transform;
            glowRoot.SetParent(root, false);

            var foamSpots = new List<WaterFoamSpot>(256);
            var placed = new List<BiomeFootprint>(1024);

            // Classify each wall waypoint on left/right into:
            //   0 = Sculpted Shore (pastel beach / rocky green headland)
            //   1 = Boardwalk / Harbour Quay
            //   2 = Open Bay Cove (floating channel booms + buoys opening up wide sea vistas!)
            var zoneL = ClassifyShoreZones(centers, -1, seed + 17, isThunderBay, isChocoRapids);
            var zoneR = ClassifyShoreZones(centers,  1, seed + 53, isThunderBay, isChocoRapids);

            // Pick a dramatic outer-bank chocolate river mouth site on Choco Rapids!
            Vector3 chocoMouthPos = Vector3.zero;
            float chocoMouthRadius = 0f;
            int chocoMouthWp = -1;
            int chocoMouthSide = 1;
            if (isChocoRapids)
            {
                chocoMouthWp = FindChocoRiverMouthWaypoint(centers, rights, trackMid, half, out chocoMouthSide);
                if (chocoMouthWp >= 0)
                {
                    Vector3[] mouthLine = chocoMouthSide < 0 ? lineL : lineR;
                    Vector3 mOut = BiomePlaceUtil.OutwardDir(mouthLine[chocoMouthWp], centers[chocoMouthWp], rights[chocoMouthWp], chocoMouthSide);
                    chocoMouthPos = mouthLine[chocoMouthWp] + mOut * 2.5f;
                    chocoMouthRadius = 26f;

                    // Open the shore bank cleanly right at the chocolate river mouth so the river pours into the bay!
                    int[] mouthZones = chocoMouthSide < 0 ? zoneL : zoneR;
                    for (int off = -5; off <= 5; off++)
                        mouthZones[((chocoMouthWp + off) % n + n) % n] = 2;

                    BuildChocoRiverMouth(surfaceRoot, shadowRoot, centers, rights, mouthLine,
                        chocoMouthWp, chocoMouthSide, sceneryMat, waterMat, placed, foamSpots);
                }
            }

            // 1. Restyled visual shores (beaches / rocky cliffs / wafer boardwalks / cove booms) replacing brown slabs!
            BuildWaterShores(shadowRoot, centers, rights, lineL, lineR, zoneL, zoneR,
                half, def.WallHeight, isCandyWorld, sceneryMat, foamSpots, seed + 101);

            // 2. Crafted banded channel buoys with glowing lantern tops.
            BuildChannelBuoys(shadowRoot, glowRoot, centers, rights, lineL, lineR, zoneL, zoneR,
                half, isCandyWorld, sceneryMat, glowMat, foamSpots, seed + 157);

            // 3. Theme-specific shore landmarks, trees/palms, huts, piers, cliffs, lighthouse, moored boats & weather!
            if (isCandyWorld)
            {
                BuildCandyShoresAndLandmarks(shadowRoot, detailRoot, centers, rights, lineL, lineR,
                    zoneL, zoneR, trackMin, trackMax, trackMid, half, isChocoRapids, isSugarSprint,
                    chocoMouthPos, chocoMouthRadius, sceneryMat, placed, foamSpots, seed + 223);
            }
            else
            {
                BuildThunderBayCoastAndWeather(shadowRoot, detailRoot, glowRoot, centers, rights, lineL, lineR,
                    zoneL, zoneR, trackMin, trackMax, trackMid, half,
                    sceneryMat, glowMat, placed, foamSpots, seed + 223);
            }

            // 4. Crafted offshore islets with palms/candy or coastal pines/rocks (replacing sphere islands).
            BuildOffshoreIslets(shadowRoot, detailRoot, centers, rights, trackMin, trackMax, half,
                isCandyWorld, sceneryMat, placed, foamSpots, seed + 409);

            // 5. Outer horizon ring of sculpted islands & headlands so the sea horizon is never empty.
            BuildHorizonIslands(detailRoot, trackMid, trackMin, trackMax, isCandyWorld, sceneryMat, seed + 577);

            // 6. TrackBuilder.BuildWaterSurfaceAndField builds the unified real-wave water surface
            //    directly using GetWaterMaterial(def), so skip building legacy WaterChannelSurface / OpenSeaSurface meshes.

            StaticBatchingUtility.Combine(shadowRoot.gameObject);
            StaticBatchingUtility.Combine(detailRoot.gameObject);
            StaticBatchingUtility.Combine(glowRoot.gameObject);
        }

        static int[] ClassifyShoreZones(List<Vector3> centers, int sideSign, int seed, bool isThunderBay, bool isChocoRapids)
        {
            int n = centers.Count;
            var zones = new int[n];
            for (int i = 0; i < n; i++)
            {
                if (IsInStartZone(i, n))
                {
                    // Start/Finish straight gets a crisp boardwalk / harbour quay on both sides!
                    zones[i] = 1;
                    continue;
                }

                float phase = (i / (float)n) * (Mathf.PI * 2f);
                float wave = Mathf.Sin(phase * 4f + sideSign * 1.4f + (seed & 15) * 0.25f)
                           + 0.45f * Mathf.Cos(phase * 7f - sideSign * 0.9f);

                // Keep more open bay coves on wide speedboat bays and Candy Bay; tighter canyon shores on Choco Rapids.
                float coveThresh = isChocoRapids ? 0.62f : (isThunderBay ? 0.28f : 0.32f);
                if (wave > coveThresh)
                    zones[i] = 2; // open bay cove with buoys + floating channel boom
                else if (wave < -0.78f)
                    zones[i] = 1; // boardwalk / harbour seawall stretch
                else
                    zones[i] = 0; // sculpted sandy beach / rocky headland shore
            }
            return zones;
        }

        static int FindChocoRiverMouthWaypoint(List<Vector3> centers, List<Vector3> rights, Vector3 trackMid,
                                               float half, out int outSideSign)
        {
            int n = centers.Count;
            int bestWp = -1;
            int bestSide = 1;
            float bestScore = -999f;

            for (int i = 36; i < n - 36; i += 4)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 outDir = rights[i] * side;
                    Vector3 fromMid = centers[i] - trackMid;
                    fromMid.y = 0f;
                    // Prefer an outward-facing bank with clear room for the chocolate canyon mouth!
                    float outwardDot = Vector3.Dot(outDir, fromMid.normalized);
                    if (outwardDot < 0.35f) continue;

                    Vector3 probe1 = centers[i] + outDir * (half + 24f);
                    Vector3 probe2 = centers[i] + outDir * (half + 56f);
                    if (!TrackDecorator.ClearOfRoad(centers, probe1, half + 16f)) continue;
                    if (!TrackDecorator.ClearOfRoad(centers, probe2, half + 26f)) continue;

                    // Favor visible first-half-of-lap straight/sweeper around medium elevation so screenshots catch it!
                    float lapBias = (i > 45 && i < n * 0.45f) ? 2.5f : 0.5f;
                    float score = outwardDot * 2f + lapBias - Mathf.Abs(centers[i].y - 3.0f) * 0.15f;
                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestWp = i;
                        bestSide = side;
                    }
                }
            }

            outSideSign = bestSide;
            return bestWp;
        }

        static void BuildChocoRiverMouth(Transform surfaceRoot, Transform shadowRoot,
                                         List<Vector3> centers, List<Vector3> rights, Vector3[] wallLine,
                                         int wpIdx, int sideSign, Material sceneryMat, Material waterMat,
                                         List<BiomeFootprint> placed, List<WaterFoamSpot> foamSpots)
        {
            Vector3 anchor = wallLine[wpIdx];
            Vector3 outDir = BiomePlaceUtil.OutwardDir(anchor, centers[wpIdx], rights[wpIdx], sideSign);
            Vector3 sideDir = new Vector3(-outDir.z, 0f, outDir.x);
            float waterY = centers[wpIdx].y + 0.03f;

            // Glossy flowing chocolate river ribbon (CRWater with color.a = 1.0 -> rich chocolate + animated ripples & foam!).
            const int lenSegs = 12;
            const int crossSegs = 6;
            int vCount = (lenSegs + 1) * (crossSegs + 1);
            var verts = new Vector3[vCount];
            var norms = new Vector3[vCount];
            var cols  = new Color[vCount];
            var uvs   = new Vector2[vCount];
            var tris  = new int[lenSegs * crossSegs * 6];

            for (int iz = 0; iz <= lenSegs; iz++)
            {
                float u = iz / (float)lenSegs; // 0 = bay mouth, 1 = 88 m upstream in the cake gorge
                float riverHalfW = Mathf.Lerp(14.5f, 7.2f, u);
                float bend = Mathf.Sin(u * 2.4f) * 8.5f;
                float yLift = u * u * 3.8f; // gentle descending rapids slope pouring down into the bay!
                Vector3 spinePt = anchor + outDir * (-2.0f + u * 88f) + sideDir * bend;

                for (int ix = 0; ix <= crossSegs; ix++)
                {
                    float vx = ix / (float)crossSegs;
                    float sx = (vx * 2f - 1f) * riverHalfW;
                    Vector3 pt = spinePt + sideDir * sx;
                    pt.y = waterY + yLift;

                    float edgeDist = Mathf.Abs(vx * 2f - 1f);
                    float foam = SceneryNoise.SmoothStep(0.55f, 0.98f, edgeDist);
                    float mouthFade = Mathf.Lerp(0.85f, 1.00f, SceneryNoise.SmoothStep(0.0f, 0.20f, u));
                    int idx = iz * (crossSegs + 1) + ix;
                    verts[idx] = pt;
                    norms[idx] = Vector3.up;
                    uvs[idx] = new Vector2(vx, u * 10f);
                    cols[idx] = new Color(0.75f, foam, 0.65f, mouthFade);
                }
            }

            int ti = 0;
            for (int iz = 0; iz < lenSegs; iz++)
            {
                int r0 = iz * (crossSegs + 1);
                int r1 = r0 + (crossSegs + 1);
                for (int ix = 0; ix < crossSegs; ix++)
                {
                    int a = r0 + ix;
                    int bPt = a + 1;
                    int cPt = r1 + ix;
                    int dPt = cPt + 1;
                    if (Vector3.Cross(verts[cPt] - verts[a], verts[bPt] - verts[a]).y >= 0f)
                    {
                        tris[ti++] = a; tris[ti++] = cPt; tris[ti++] = bPt;
                        tris[ti++] = bPt; tris[ti++] = cPt; tris[ti++] = dPt;
                    }
                    else
                    {
                        tris[ti++] = a; tris[ti++] = bPt; tris[ti++] = cPt;
                        tris[ti++] = bPt; tris[ti++] = dPt; tris[ti++] = cPt;
                    }
                }
            }

            var riverMesh = new Mesh { name = "ChocoRiverMouth" };
            riverMesh.vertices = verts;
            riverMesh.normals = norms;
            riverMesh.uv = uvs;
            riverMesh.colors = cols;
            riverMesh.triangles = tris;
            riverMesh.RecalculateBounds();
            BiomePlaceUtil.PlaceSceneryMesh("ChocoRiverMouthWater", surfaceRoot, riverMesh, waterMat,
                Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);

            // Arched crispy Wafer Bridge spanning proudly across the chocolate river mouth!
            Vector3 bridgePos = anchor + outDir * 24f + sideDir * (Mathf.Sin(0.65f) * 8.5f);
            bridgePos.y = waterY - 0.55f;
            Quaternion bridgeRot = Quaternion.LookRotation(sideDir, Vector3.up);
            BiomePlaceUtil.PlaceSceneryMesh("ChocoMouthWaferBridge", shadowRoot, CandyFactoryMeshes.WaferBridge(),
                sceneryMat, bridgePos, bridgeRot, Vector3.one * 1.45f, castShadows: true);
            placed.Add(new BiomeFootprint(bridgePos.x, bridgePos.z, 18f));

            // Twin dramatic layered cake cliffs framing the gorge mouth on both sides!
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 cliffPos = anchor + outDir * 26f + sideDir * (s * 22.5f);
                cliffPos.y = waterY - 0.8f;
                Quaternion cliffRot = Quaternion.LookRotation(-outDir + sideDir * (-s * 0.4f), Vector3.up);
                BiomePlaceUtil.PlaceSceneryMesh("ChocoMouthCliff", shadowRoot,
                    CandyFactoryMeshes.LayeredCakeCliff(s < 0 ? 0 : 1), sceneryMat,
                    cliffPos, cliffRot, new Vector3(1.25f, 1.35f, 1.25f), castShadows: true);
                placed.Add(new BiomeFootprint(cliffPos.x, cliffPos.z, 16f));
                foamSpots.Add(new WaterFoamSpot(cliffPos.x, cliffPos.z, 14f, 24f));

                Vector3 backCliff = anchor + outDir * 58f + sideDir * (s * 18.5f);
                backCliff.y = waterY + 0.8f;
                BiomePlaceUtil.PlaceSceneryMesh("ChocoGorgeCliff", shadowRoot,
                    CandyFactoryMeshes.LayeredCakeCliff(s < 0 ? 2 : 3), sceneryMat,
                    backCliff, cliffRot, new Vector3(1.35f, 1.55f, 1.35f), castShadows: true);
                placed.Add(new BiomeFootprint(backCliff.x, backCliff.z, 16f));
            }
        }

        static void BuildWaterShores(Transform shadowRoot, List<Vector3> centers, List<Vector3> rights,
                                     Vector3[] lineL, Vector3[] lineR, int[] zoneL, int[] zoneR,
                                     float half, float wallHeight, bool isCandy, Material sceneryMat,
                                     List<WaterFoamSpot> foamSpots, int seed)
        {
            int n = centers.Count;
            var shoreBuilder = new SceneryMeshBuilder();
            var wallBuilder  = new SceneryMeshBuilder();

            // Palette for Candy shores vs Temperate Thunder Bay coast.
            Color wetShore   = isCandy ? new Color(0.76f, 0.56f, 0.36f) : new Color(0.18f, 0.22f, 0.24f);
            Color beachMid   = isCandy ? new Color(0.96f, 0.86f, 0.68f) : new Color(0.42f, 0.44f, 0.45f);
            Color bankCrest  = isCandy ? new Color(0.98f, 0.78f, 0.85f) : new Color(0.32f, 0.52f, 0.26f);
            Color bankAlt    = isCandy ? new Color(0.76f, 0.94f, 0.85f) : new Color(0.42f, 0.60f, 0.30f);
            Color bankOuter  = isCandy ? new Color(0.90f, 0.76f, 0.56f) : new Color(0.28f, 0.32f, 0.34f);

            Color deckDark   = isCandy ? new Color(0.34f, 0.17f, 0.08f) : new Color(0.22f, 0.20f, 0.18f);
            Color deckMid    = isCandy ? new Color(0.88f, 0.66f, 0.35f) : new Color(0.48f, 0.40f, 0.30f);
            Color deckTop    = isCandy ? new Color(0.96f, 0.82f, 0.52f) : new Color(0.62f, 0.54f, 0.42f);
            Color postA      = isCandy ? new Color(0.95f, 0.24f, 0.42f) : new Color(0.78f, 0.22f, 0.18f);
            Color postB      = new Color(0.96f, 0.96f, 0.94f);
            Color boomA      = isCandy ? new Color(0.96f, 0.34f, 0.52f) : new Color(0.94f, 0.48f, 0.14f);

            for (int side = 0; side < 2; side++)
            {
                Vector3[] line = side == 0 ? lineL : lineR;
                int[] zones = side == 0 ? zoneL : zoneR;
                int sideSign = side == 0 ? -1 : 1;

                for (int i = 0; i < n; i++)
                {
                    int iNext = (i + 1) % n;
                    Vector3 p0 = line[i];
                    Vector3 p1 = line[iNext];
                    Vector3 seg = p1 - p0;
                    float segLen = new Vector2(seg.x, seg.z).magnitude;
                    if (segLen < 0.25f) continue;

                    Vector3 fwd = new Vector3(seg.x, 0f, seg.z) / segLen;
                    Vector3 out0 = BiomePlaceUtil.OutwardDir(p0, centers[i], rights[i], sideSign);
                    Vector3 out1 = BiomePlaceUtil.OutwardDir(p1, centers[iNext], rights[iNext], sideSign);
                    Vector3 midOut = (out0 + out1).normalized;
                    Vector3 midPt = (p0 + p1) * 0.5f;

                    int z0 = zones[i];
                    int z1 = zones[iNext];

                    if (z0 == 1)
                    {
                        // ---- Wafer Boardwalk (Candy) or Timber & Stone Harbour Seawall (Thunder Bay) ----
                        float deckH = Mathf.Min(wallHeight * 0.65f, 1.85f);
                        float deckW = 4.6f;

                        // Submerged piling wall + crisp plank deck extending outward from collider line.
                        Vector3 bCenter = midPt + midOut * (deckW * 0.5f + 0.20f);
                        wallBuilder.AddStoneBlock(new Vector3(bCenter.x, midPt.y - 1.4f, bCenter.z), fwd,
                            deckW * 0.5f, deckH + 1.4f, segLen * 0.52f, 0.98f, deckMid, deckTop, deckDark);

                        // Railing posts & top handrail hugging the channel wall edge (+0.28 m outward).
                        Vector3 rail0 = p0 + out0 * 0.32f + Vector3.up * (deckH + 0.85f);
                        Vector3 rail1 = p1 + out1 * 0.32f + Vector3.up * (deckH + 0.85f);
                        Color rCol = (i & 1) == 0 ? postA : postB;
                        GreenWorldMeshes.AddOrientedBeam(wallBuilder, rail0, rail1, 0.11f, 0.11f, Palette.Darker(rCol, 0.22f), rCol, Vector3.up);

                        if ((i % 2) == 0)
                        {
                            Vector3 postBase = p0 + out0 * 0.32f;
                            FoliageMeshes.AddCylinder(wallBuilder, postBase - Vector3.up * 0.8f, postBase + Vector3.up * (deckH + 1.05f),
                                0.16f, 0.14f, 6, deckDark, rCol, true, false);
                        }

                        // Gently sloping coastal embankment behind the boardwalk so it meets land cleanly!
                        AddShoreSlopeSlice(shoreBuilder, p0 + out0 * (deckW + 0.1f), p1 + out1 * (deckW + 0.1f),
                            out0, out1, midPt.y + deckH * 0.72f, isCandy ? 16f : 18f, isCandy ? 2.4f : 4.2f,
                            wetShore, beachMid, ((i / 18) & 1) == 0 ? bankCrest : bankAlt, bankOuter,
                            i, seed + side * 71);

                        if ((i % 5) == 0)
                        {
                            Vector3 fs = midPt + midOut * 10f;
                            foamSpots.Add(new WaterFoamSpot(fs.x, fs.z, 11f, 22f));
                        }
                    }
                    else if (z0 == 0)
                    {
                        // ---- Sculpted Pastel Sand Beach (Candy) or Rocky Green Headland Bank (Thunder Bay) ----
                        float shoreReach = isCandy
                            ? (20f + 9f * Mathf.Sin(i * 0.16f + side * 2.1f))
                            : (22f + 11f * Mathf.Sin(i * 0.14f + side * 1.7f));
                        if (!TrackDecorator.ClearOfRoad(centers, midPt + midOut * shoreReach, half + 4.5f))
                        {
                            shoreReach = 10.5f;
                            if (!TrackDecorator.ClearOfRoad(centers, midPt + midOut * shoreReach, half + 3.5f))
                                shoreReach = 5.5f;
                        }
                        float crestH = isCandy
                            ? (2.2f + 1.3f * Mathf.Sin(i * 0.21f + side))
                            : (3.6f + 2.4f * Mathf.Sin(i * 0.19f + side));

                        // Taper height cleanly at transitions into open coves (z1 == 2 or prev == 2).
                        int zPrev = zones[(i - 1 + n) % n];
                        float endTaper0 = zPrev == 2 ? 0.35f : 1.0f;
                        float endTaper1 = z1 == 2 ? 0.35f : 1.0f;

                        // Low sculpted shoreline berm along wall collider line (visual cue + natural beach toe).
                        Vector3 toe0 = p0 + out0 * 0.22f;
                        Vector3 toe1 = p1 + out1 * 0.22f;
                        Color crestCol = ((i / 20 + side) & 1) == 0 ? bankCrest : bankAlt;
                        AddShoreBankSlice(shoreBuilder, toe0, toe1, out0, out1,
                            p0.y, p1.y, shoreReach, crestH * endTaper0, crestH * endTaper1,
                            wetShore, beachMid, crestCol, bankOuter);

                        if ((i % 5) == 0)
                        {
                            Vector3 fs = midPt + midOut * (shoreReach * 0.45f);
                            foamSpots.Add(new WaterFoamSpot(fs.x, fs.z, shoreReach * 0.52f, shoreReach * 0.85f));
                        }
                    }
                    else
                    {
                        // ---- Open Bay Cove: low floating marker boom along the Wall collider line! ----
                        // Keeps the open sea panorama completely unobstructed while clearly marking the channel edge.
                        Vector3 bm0 = p0 + out0 * 0.35f + Vector3.up * 0.26f;
                        Vector3 bm1 = p1 + out1 * 0.35f + Vector3.up * 0.26f;
                        Color bmCol = (i & 1) == 0 ? boomA : postB;
                        GreenWorldMeshes.AddOrientedBeam(wallBuilder, bm0, bm1, 0.24f, 0.22f,
                            Palette.Darker(bmCol, 0.26f), bmCol, Vector3.up);
                    }
                }
            }

            BiomePlaceUtil.PlaceSceneryMesh("WaterShoreTerrain", shadowRoot, shoreBuilder.ToMesh("WaterShoreTerrain"),
                sceneryMat, Vector3.zero, Quaternion.identity, Vector3.one, castShadows: true);
            BiomePlaceUtil.PlaceSceneryMesh("WaterBoardwalkAndBooms", shadowRoot, wallBuilder.ToMesh("WaterBoardwalkAndBooms"),
                sceneryMat, Vector3.zero, Quaternion.identity, Vector3.one, castShadows: true);
        }

        static void AddShoreBankSlice(SceneryMeshBuilder b, Vector3 p0, Vector3 p1, Vector3 out0, Vector3 out1,
                                      float y0, float y1, float reach, float h0, float h1,
                                      Color wetCol, Color midCol, Color crestCol, Color outerCol)
        {
            // 5 cross-section points: submerged channel toe -> wet shoreline -> raised beach/cliff berm ->
            // broad shore plateau -> sloping outer sea dive (-2.4 m underwater!).
            Vector3 a0 = new Vector3(p0.x, y0 - 0.55f, p0.z);
            Vector3 a1 = new Vector3(p1.x, y1 - 0.55f, p1.z);

            Vector3 b0 = p0 + out0 * 2.4f; b0.y = y0 + h0 * 0.58f;
            Vector3 b1 = p1 + out1 * 2.4f; b1.y = y1 + h1 * 0.58f;

            Vector3 c0 = p0 + out0 * (reach * 0.34f); c0.y = y0 + h0;
            Vector3 c1 = p1 + out1 * (reach * 0.34f); c1.y = y1 + h1;

            Vector3 d0 = p0 + out0 * (reach * 0.72f); d0.y = y0 + h0 * 0.72f;
            Vector3 d1 = p1 + out1 * (reach * 0.72f); d1.y = y1 + h1 * 0.72f;

            Vector3 e0 = p0 + out0 * reach; e0.y = y0 - 2.60f;
            Vector3 e1 = p1 + out1 * reach; e1.y = y1 - 2.60f;

            AddUpwardQuadSafe(b, a0, a1, b1, b0, wetCol, wetCol, midCol, midCol, 0.24f);
            AddUpwardQuadSafe(b, b0, b1, c1, c0, midCol, midCol, crestCol, crestCol, 0.34f);
            AddUpwardQuadSafe(b, c0, c1, d1, d0, crestCol, crestCol, crestCol, crestCol, 0.42f);
            AddUpwardQuadSafe(b, d0, d1, e1, e0, crestCol, crestCol, outerCol, outerCol, 0.16f);
        }

        static void AddShoreSlopeSlice(SceneryMeshBuilder b, Vector3 p0, Vector3 p1, Vector3 out0, Vector3 out1,
                                       float topY, float reach, float extraH,
                                       Color wetCol, Color midCol, Color crestCol, Color outerCol, int idx, int seed)
        {
            float jit = 0.85f + 0.30f * SceneryNoise.Hash(idx, seed, 5);
            Vector3 a0 = new Vector3(p0.x, topY, p0.z);
            Vector3 a1 = new Vector3(p1.x, topY, p1.z);
            Vector3 c0 = p0 + out0 * (reach * 0.45f); c0.y = topY + extraH * jit;
            Vector3 c1 = p1 + out1 * (reach * 0.45f); c1.y = topY + extraH * jit;
            Vector3 e0 = p0 + out0 * reach; e0.y = topY - 4.4f;
            Vector3 e1 = p1 + out1 * reach; e1.y = topY - 4.4f;

            AddUpwardQuadSafe(b, a0, a1, c1, c0, midCol, midCol, crestCol, crestCol, 0.36f);
            AddUpwardQuadSafe(b, c0, c1, e1, e0, crestCol, crestCol, outerCol, outerCol, 0.18f);
        }

        static void AddUpwardQuadSafe(SceneryMeshBuilder b, Vector3 a0, Vector3 a1, Vector3 b1, Vector3 b0,
                                      Color ca0, Color ca1, Color cb1, Color cb0, float upBias)
        {
            if (Vector3.Cross(a1 - a0, b1 - a0).y >= 0f)
                b.AddFlatQuad(a0, a1, b1, b0, ca0, ca1, cb1, cb0, normalUpBias: upBias);
            else
                b.AddFlatQuad(a0, b0, b1, a1, ca0, cb0, cb1, ca1, normalUpBias: upBias);
        }

        static void BuildChannelBuoys(Transform shadowRoot, Transform glowRoot,
                                      List<Vector3> centers, List<Vector3> rights,
                                      Vector3[] lineL, Vector3[] lineR, int[] zoneL, int[] zoneR,
                                      float half, bool isCandy, Material sceneryMat, Material glowMat,
                                      List<WaterFoamSpot> foamSpots, int seed)
        {
            int n = centers.Count;
            Mesh buoyA = WaterSkyMeshes.ChannelBuoyBody(0, isCandy);
            Mesh buoyB = WaterSkyMeshes.ChannelBuoyBody(1, isCandy);
            Mesh lamp  = WaterSkyMeshes.ChannelBuoyLight();

            for (int side = 0; side < 2; side++)
            {
                Vector3[] line = side == 0 ? lineL : lineR;
                int[] zones = side == 0 ? zoneL : zoneR;
                int sideSign = side == 0 ? -1 : 1;

                for (int i = 0; i < n; i += 6)
                {
                    int zone = zones[i];
                    // Dense buoys along open bay coves (every 6 wp), rhythmic beacons along beaches (every 18 wp).
                    if (zone != 2 && (i % 18) != 0) continue;

                    Vector3 outDir = BiomePlaceUtil.OutwardDir(line[i], centers[i], rights[i], sideSign);
                    float push = zone == 2 ? 0.55f : 0.15f;
                    Vector3 pos = line[i] + outDir * push;
                    pos.y = centers[i].y + 0.02f;

                    if (!TrackDecorator.ClearOfRoad(centers, pos, half + 1.4f)) continue;

                    Quaternion rot = Quaternion.Euler(0f, SceneryNoise.Hash(i, seed + side * 43, 7) * 360f, 0f);
                    Mesh body = ((i / 6 + side) & 1) == 0 ? buoyA : buoyB;
                    var go = BiomePlaceUtil.PlaceSceneryMesh("Buoy", shadowRoot, body, sceneryMat, pos, rot, Vector3.one, castShadows: true);
                    BiomePlaceUtil.AddSimpleCapsuleCollider(go, new Vector3(0f, 1.2f, 0f), 0.72f, 2.6f);

                    BiomePlaceUtil.PlaceSceneryMesh("BuoyLight", glowRoot, lamp, glowMat, pos, rot, Vector3.one, castShadows: false);
                    foamSpots.Add(new WaterFoamSpot(pos.x, pos.z, 2.6f, 5.2f));
                }
            }
        }

        static void BuildCandyShoresAndLandmarks(Transform shadowRoot, Transform detailRoot,
                                                 List<Vector3> centers, List<Vector3> rights,
                                                 Vector3[] lineL, Vector3[] lineR, int[] zoneL, int[] zoneR,
                                                 Vector3 trackMin, Vector3 trackMax, Vector3 trackMid,
                                                 float half, bool isChocoRapids, bool isSugarSprint,
                                                 Vector3 chocoMouthPos, float chocoMouthRadius,
                                                 Material sceneryMat, List<BiomeFootprint> placed,
                                                 List<WaterFoamSpot> foamSpots, int seed)
        {
            int n = centers.Count;
            var detailBaker = new BiomeSpatialChunkBaker(trackMin.x - 240f, trackMax.x + 240f, trackMin.z - 240f, trackMax.z + 240f, 4);

            // 1. Sugar Sprint: 3 dramatic overhead Candy-Cane Arches spanning fast straights!
            if (isSugarSprint)
            {
                int archCount = 0;
                for (int i = 40; i < n - 35 && archCount < 3; i += n / 4)
                {
                    if (IsInStartZone(i, n)) continue;
                    Vector3 fwd = WaypointForward(centers, i);
                    Quaternion rot = Quaternion.LookRotation(fwd, Vector3.up);
                    Mesh archMesh = CandyFactoryMeshes.BuildCandyCaneArchMesh(half, archCount);
                    BiomePlaceUtil.PlaceSceneryMesh("SugarSprintArch", shadowRoot, archMesh, sceneryMat,
                        centers[i], rot, Vector3.one, castShadows: true);
                    archCount++;
                }
            }

            // 2. Wafer Piers jutting out into open bay coves (3-5 piers)!
            int pierCount = 0;
            int pierMax = isChocoRapids ? 3 : 5;
            for (int i = 28; i < n - 28 && pierCount < pierMax; i += Mathf.Max(14, n / 12))
            {
                for (int side = 0; side < 2 && pierCount < pierMax; side++)
                {
                    int[] zones = side == 0 ? zoneL : zoneR;
                    if (zones[i] != 2) continue; // jut piers cleanly into open coves!
                    Vector3[] line = side == 0 ? lineL : lineR;
                    int sideSign = side == 0 ? -1 : 1;
                    Vector3 outDir = BiomePlaceUtil.OutwardDir(line[i], centers[i], rights[i], sideSign);
                    Vector3 shorePos = line[i] + outDir * 1.4f;
                    if (isChocoRapids && Vector3.Distance(shorePos, chocoMouthPos) < chocoMouthRadius + 16f) continue;

                    float pierLen = 18f + (pierCount % 3) * 4f;
                    Vector3 tipPos = shorePos + outDir * pierLen;
                    if (!TrackDecorator.ClearOfRoad(centers, tipPos, half + 12f)) continue;
                    if (!BiomePlaceUtil.HasSpace(placed, shorePos.x + outDir.x * 8f, shorePos.z + outDir.z * 8f, 12f)) continue;

                    shorePos.y = centers[i].y + 1.35f;
                    Quaternion pierRot = Quaternion.LookRotation(outDir, Vector3.up);
                    BiomePlaceUtil.PlaceSceneryMesh("WaferPier", shadowRoot, WaterSkyMeshes.WaferPier(pierLen),
                        sceneryMat, shorePos, pierRot, Vector3.one, castShadows: true);

                    // Cute candy beach hut perched beside the pier entrance!
                    Vector3 sideTang = new Vector3(-outDir.z, 0f, outDir.x);
                    Vector3 hutPos = shorePos + sideTang * 6.2f + outDir * 4.5f;
                    hutPos.y = centers[i].y + 0.10f;
                    if (TrackDecorator.ClearOfRoad(centers, hutPos, half + 5.5f))
                    {
                        BiomePlaceUtil.PlaceSceneryMesh("CandyBeachHut", shadowRoot,
                            WaterSkyMeshes.CandyBeachHut(pierCount % 3), sceneryMat,
                            hutPos, Quaternion.LookRotation(-outDir, Vector3.up), Vector3.one, castShadows: true);
                        placed.Add(new BiomeFootprint(hutPos.x, hutPos.z, 5.5f));
                        foamSpots.Add(new WaterFoamSpot(hutPos.x, hutPos.z, 5.0f, 10f));
                    }

                    placed.Add(new BiomeFootprint(shorePos.x + outDir.x * 9f, shorePos.z + outDir.z * 9f, 12f));
                    foamSpots.Add(new WaterFoamSpot(tipPos.x, tipPos.z, 6.5f, 14f));
                    pierCount++;
                }
            }

            // 3. Shore-hugging Candy Beach Huts, Lollipop Palms, Gumdrop Rocks, Cookie Rocks & Umbrellas!
            int hutCount = 0;
            int palmCount = 0;
            for (int side = 0; side < 2; side++)
            {
                Vector3[] line = side == 0 ? lineL : lineR;
                int[] zones = side == 0 ? zoneL : zoneR;
                int sideSign = side == 0 ? -1 : 1;

                for (int i = 0; i < n; i += 4)
                {
                    if (zones[i] == 2) continue; // open cove stays water

                    Vector3 outDir = BiomePlaceUtil.OutwardDir(line[i], centers[i], rights[i], sideSign);
                    float roll = SceneryNoise.Hash(i * 11 + side * 37, seed, 5);

                    // Little candy beach huts along sandy beaches (8-12 huts)!
                    if (zones[i] == 0 && hutCount < 11 && (i % 16) == 0 && roll < 0.72f)
                    {
                        Vector3 hPos = line[i] + outDir * (7.5f + roll * 5.0f);
                        hPos.y = centers[i].y + 1.25f;
                        if (TrackDecorator.ClearOfRoad(centers, hPos, half + 6.5f)
                            && BiomePlaceUtil.HasSpace(placed, hPos.x, hPos.z, 7.5f))
                        {
                            Quaternion hRot = Quaternion.LookRotation(-outDir, Vector3.up) * Quaternion.Euler(0f, (roll - 0.35f) * 30f, 0f);
                            BiomePlaceUtil.PlaceSceneryMesh("CandyBeachHut", shadowRoot,
                                WaterSkyMeshes.CandyBeachHut(hutCount % 3), sceneryMat, hPos, hRot, Vector3.one, castShadows: true);
                            placed.Add(new BiomeFootprint(hPos.x, hPos.z, 6.5f));
                            hutCount++;
                            continue;
                        }
                    }

                    // Leaning Lollipop Palms framing every pastel beach!
                    if (roll < 0.44f && palmCount < 44)
                    {
                        float push = (zones[i] == 1 ? 6.8f : 4.6f) + SceneryNoise.Hash(i, seed + side * 19, 13) * 10.5f;
                        Vector3 pPos = line[i] + outDir * push;
                        pPos.y = centers[i].y + (zones[i] == 1 ? 1.8f : 1.45f);
                        if (TrackDecorator.ClearOfRoad(centers, pPos, half + 5.2f)
                            && BiomePlaceUtil.HasSpace(placed, pPos.x, pPos.z, 4.2f)
                            && LightWorldHelper.KeepTreeOnLight())
                        {
                            float yaw = Mathf.Atan2(-outDir.x, -outDir.z) * Mathf.Rad2Deg + (roll - 0.22f) * 90f;
                            float sc = 0.88f + SceneryNoise.Hash(i, seed, 29) * 0.42f;
                            BiomePlaceUtil.PlaceSceneryMesh("LollipopPalm", shadowRoot,
                                WaterSkyMeshes.LollipopPalm((i + side) % 4), sceneryMat, pPos,
                                Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: true);
                            placed.Add(new BiomeFootprint(pPos.x, pPos.z, 3.8f));
                            palmCount++;
                        }
                    }
                    else if (roll < 0.72f)
                    {
                        // Gumdrop rocks & chocolate-chip cookie rocks along the pastel shores!
                        float push = (zones[i] == 1 ? 7.5f : 5.2f) + SceneryNoise.Hash(i, seed + side * 23, 17) * 12f;
                        Vector3 gPos = line[i] + outDir * push;
                        gPos.y = centers[i].y + 1.35f;
                        if (TrackDecorator.ClearOfRoad(centers, gPos, half + 5.5f)
                            && BiomePlaceUtil.HasSpace(placed, gPos.x, gPos.z, 4.8f))
                        {
                            bool useCookie = isChocoRapids ? (roll > 0.50f) : (roll > 0.62f);
                            Mesh rockMesh = useCookie
                                ? CandyFactoryMeshes.CookieRock((i + side) % 3)
                                : CandyFactoryMeshes.GumdropHill((i + side) % 4);
                            float sc = 0.85f + SceneryNoise.Hash(i, seed, 41) * 0.55f;
                            Quaternion rRot = Quaternion.Euler(0f, SceneryNoise.Hash(i, seed, 47) * 360f, 0f);
                            BiomePlaceUtil.PlaceSceneryMesh(useCookie ? "CookieRock" : "GumdropRock", shadowRoot,
                                rockMesh, sceneryMat, gPos, rRot, Vector3.one * sc, castShadows: true);
                            placed.Add(new BiomeFootprint(gPos.x, gPos.z, 4.5f));
                        }
                    }
                    else if (zones[i] == 0 && roll < 0.90f)
                    {
                        // Resort umbrellas, candy-cane posts & bonbon verge details batched into chunks!
                        float push = 4.2f + SceneryNoise.Hash(i, seed + side * 31, 53) * 8.5f;
                        Vector3 vPos = line[i] + outDir * push;
                        vPos.y = centers[i].y + 1.20f;
                        if (TrackDecorator.ClearOfRoad(centers, vPos, half + 4.8f)
                            && BiomePlaceUtil.HasSpace(placed, vPos.x, vPos.z, 2.8f))
                        {
                            Quaternion vRot = Quaternion.Euler(0f, SceneryNoise.Hash(i, seed, 59) * 360f, 0f);
                            Mesh vMesh;
                            if (roll < 0.78f && !isChocoRapids)
                                vMesh = DunesBeachMeshes.BeachUmbrellaSet((i + side) % 3);
                            else if (roll < 0.84f)
                                vMesh = CandyFactoryMeshes.CandyCanePost((i + side) % 3);
                            else
                                vMesh = CandyFactoryMeshes.CandyVergeProp((i + side) % 4);

                            detailBaker.Add(vMesh, vPos, vRot, Vector3.one * 1.05f);
                            placed.Add(new BiomeFootprint(vPos.x, vPos.z, 2.6f));
                        }
                    }
                }
            }

            // 4. Layered Cake Cliffs & Giant Lollipop Trees towering further back behind the beaches!
            int cliffCount = 0;
            int cliffMax = isChocoRapids ? 30 : 24;
            for (int side = 0; side < 2; side++)
            {
                Vector3[] line = side == 0 ? lineL : lineR;
                int[] zones = side == 0 ? zoneL : zoneR;
                int sideSign = side == 0 ? -1 : 1;

                for (int i = 6; i < n && cliffCount < cliffMax; i += 14)
                {
                    if (zones[i] == 2) continue; // keep coves open to the sea!
                    Vector3 outDir = BiomePlaceUtil.OutwardDir(line[i], centers[i], rights[i], sideSign);
                    float dist = (isChocoRapids ? 22f : 27f) + SceneryNoise.Hash(i, seed + side * 67, 11) * 18f;
                    Vector3 cPos = line[i] + outDir * dist;
                    if (!TrackDecorator.ClearOfRoad(centers, cPos, half + 18f)) continue;
                    if (!BiomePlaceUtil.HasSpace(placed, cPos.x, cPos.z, 14f)) continue;

                    float waterH;
                    float tmpDist;
                    waterH = WaterSkyMeshes.SampleWaterHeight(centers, half, trackMin.y, cPos.x, cPos.z, out tmpDist);
                    cPos.y = waterH - 0.6f;

                    float sc = 1.05f + SceneryNoise.Hash(i, seed, 73) * 0.55f;
                    Quaternion cRot = Quaternion.LookRotation(-outDir, Vector3.up) * Quaternion.Euler(0f, (SceneryNoise.Hash(i, seed, 79) - 0.5f) * 50f, 0f);
                    BiomePlaceUtil.PlaceSceneryMesh("CakeCliff", shadowRoot,
                        CandyFactoryMeshes.LayeredCakeCliff((i + side) % 4), sceneryMat,
                        cPos, cRot, new Vector3(sc, sc * 1.15f, sc), castShadows: true);
                    placed.Add(new BiomeFootprint(cPos.x, cPos.z, 13.5f * sc));
                    foamSpots.Add(new WaterFoamSpot(cPos.x, cPos.z, 13f * sc, 24f * sc));
                    cliffCount++;

                    // Giant swirl Lollipop Tree silhouetted near the cake cliff!
                    Vector3 sideTang = new Vector3(-outDir.z, 0f, outDir.x);
                    Vector3 popPos = cPos + sideTang * (12f * sc) - outDir * 6f;
                    popPos.y = waterH + 1.0f;
                    if (TrackDecorator.ClearOfRoad(centers, popPos, half + 11f) && BiomePlaceUtil.HasSpace(placed, popPos.x, popPos.z, 5f))
                    {
                        detailBaker.Add(CandyFactoryMeshes.LollipopTree((i + side) % 4), popPos,
                            Quaternion.Euler(0f, SceneryNoise.Hash(i, seed, 83) * 360f, 0f), Vector3.one * 1.15f);
                        placed.Add(new BiomeFootprint(popPos.x, popPos.z, 4.5f));
                    }
                }
            }

            // 5. Infield grand candy archipelago centerpiece so the center of the loop is richly framed!
            Vector3 infCenter = trackMid;
            if (TrackDecorator.ClearOfRoad(centers, infCenter, half + 32f))
            {
                float infDist;
                float infWaterY = WaterSkyMeshes.SampleWaterHeight(centers, half, trackMin.y, infCenter.x, infCenter.z, out infDist);
                Vector3 peakPos = new Vector3(infCenter.x, infWaterY - 0.8f, infCenter.z);
                BiomePlaceUtil.PlaceSceneryMesh("InfieldCakePeak", shadowRoot,
                    CandyFactoryMeshes.LayeredCakeCliff(1), sceneryMat, peakPos, Quaternion.Euler(0f, 25f, 0f),
                    new Vector3(1.8f, 1.9f, 1.8f), castShadows: true);
                foamSpots.Add(new WaterFoamSpot(peakPos.x, peakPos.z, 24f, 44f));
                placed.Add(new BiomeFootprint(peakPos.x, peakPos.z, 24f));
            }

            detailBaker.Emit("CandyShoreDetail", detailRoot, sceneryMat, castShadows: false);
        }

        static void BuildThunderBayCoastAndWeather(Transform shadowRoot, Transform detailRoot, Transform glowRoot,
                                                   List<Vector3> centers, List<Vector3> rights,
                                                   Vector3[] lineL, Vector3[] lineR, int[] zoneL, int[] zoneR,
                                                   Vector3 trackMin, Vector3 trackMax, Vector3 trackMid, float half,
                                                   Material sceneryMat, Material glowMat,
                                                   List<BiomeFootprint> placed, List<WaterFoamSpot> foamSpots, int seed)
        {
            int n = centers.Count;
            var detailBaker = new BiomeSpatialChunkBaker(trackMin.x - 360f, trackMax.x + 360f, trackMin.z - 360f, trackMax.z + 360f, 4);

            // 1. Hero Striped Lighthouse perched on a prominent rocky headland overlooking Thunder Bay!
            bool lighthousePlaced = false;
            for (int i = 30; i < n - 30 && !lighthousePlaced; i += 10)
            {
                Vector3 outDir = BiomePlaceUtil.OutwardDir(lineL[i], centers[i], rights[i], -1);
                Vector3 lhPos = lineL[i] + outDir * 24f;
                if (!TrackDecorator.ClearOfRoad(centers, lhPos, half + 19f)) continue;
                float lhDist;
                float lhWaterY = WaterSkyMeshes.SampleWaterHeight(centers, half, trackMin.y, lhPos.x, lhPos.z, out lhDist);

                // Rocky headland pedestal rising out of the bay under the lighthouse.
                Vector3 rockBase = new Vector3(lhPos.x, lhWaterY - 0.6f, lhPos.z);
                BiomePlaceUtil.PlaceSceneryMesh("LighthouseHeadland", shadowRoot,
                    WaterSkyMeshes.TemperateHeadlandCliff(2, far: false), sceneryMat,
                    rockBase, Quaternion.LookRotation(-outDir, Vector3.up), new Vector3(1.1f, 0.72f, 1.1f), castShadows: true);

                Vector3 towerPos = new Vector3(lhPos.x, lhWaterY + 6.4f, lhPos.z);
                Quaternion towerRot = Quaternion.LookRotation(-outDir, Vector3.up);
                BiomePlaceUtil.PlaceSceneryMesh("StripedLighthouse", shadowRoot,
                    DunesBeachMeshes.StripedLighthouse(), sceneryMat, towerPos, towerRot, Vector3.one * 1.22f, castShadows: true);

                // Glowing warm maritime beacon cylinder wrapping the lighthouse lantern room cleanly!
                var lanternMesh = new SceneryMeshBuilder();
                FoliageMeshes.AddCylinder(lanternMesh, new Vector3(0f, 16.55f, 0f), new Vector3(0f, 18.72f, 0f), 1.56f, 1.56f, 10, Color.white, Color.white, true, true);
                BiomePlaceUtil.PlaceSceneryMesh("LighthouseLanternGlow", glowRoot, lanternMesh.ToMesh("LighthouseLanternGlow"),
                    glowMat, towerPos, towerRot, Vector3.one * 1.22f, castShadows: false);

                placed.Add(new BiomeFootprint(lhPos.x, lhPos.z, 20f));
                foamSpots.Add(new WaterFoamSpot(lhPos.x, lhPos.z, 18f, 34f));
                lighthousePlaced = true;
            }

            // 2. Harbour Piers with Moored Boats & Coastal Harbour Cottages!
            int harbourCount = 0;
            for (int i = 18; i < n - 18 && harbourCount < 2; i += n / 3)
            {
                for (int side = 0; side < 2 && harbourCount < 2; side++)
                {
                    int[] zones = side == 0 ? zoneL : zoneR;
                    if (zones[i] != 2 && harbourCount > 0) continue;

                    Vector3[] line = side == 0 ? lineL : lineR;
                    int sideSign = side == 0 ? -1 : 1;
                    Vector3 outDir = BiomePlaceUtil.OutwardDir(line[i], centers[i], rights[i], sideSign);
                    Vector3 sideTang = new Vector3(-outDir.z, 0f, outDir.x);

                    Vector3 pierStart = line[i] + outDir * 1.8f;
                    float pierLen = harbourCount == 0 ? 30f : 24f;
                    Vector3 pierTip = pierStart + outDir * pierLen;
                    if (!TrackDecorator.ClearOfRoad(centers, pierTip, half + 14f)) continue;
                    if (!BiomePlaceUtil.HasSpace(placed, pierStart.x + outDir.x * 14f, pierStart.z + outDir.z * 14f, 16f)) continue;

                    float pDist;
                    float pWaterY = WaterSkyMeshes.SampleWaterHeight(centers, half, trackMin.y, pierStart.x, pierStart.z, out pDist);
                    pierStart.y = pWaterY + 1.55f;
                    Quaternion pierRot = Quaternion.LookRotation(outDir, Vector3.up);
                    BiomePlaceUtil.PlaceSceneryMesh("HarbourPier", shadowRoot,
                        DunesBeachMeshes.BuildWoodenPierMesh(pierLen), sceneryMat, pierStart, pierRot, Vector3.one, castShadows: true);

                    // 3 moored harbour boats bobbing cleanly alongside the pier!
                    for (int mb = 0; mb < 3; mb++)
                    {
                        float along = 8f + mb * 7.8f;
                        float latSide = (mb & 1) == 0 ? 5.6f : -5.6f;
                        Vector3 boatPos = pierStart + outDir * along + sideTang * latSide;
                        float bDist;
                        boatPos.y = WaterSkyMeshes.SampleWaterHeight(centers, half, trackMin.y, boatPos.x, boatPos.z, out bDist) + 0.04f;
                        if (!TrackDecorator.ClearOfRoad(centers, boatPos, half + 5.5f)) continue;

                        Quaternion boatRot = Quaternion.LookRotation(outDir + sideTang * (mb == 1 ? 0.18f : -0.14f), Vector3.up);
                        BiomePlaceUtil.PlaceSceneryMesh("MooredBoat", shadowRoot,
                            WaterSkyMeshes.MooredBoat((harbourCount + mb) % 3), sceneryMat, boatPos, boatRot, Vector3.one, castShadows: true);
                        foamSpots.Add(new WaterFoamSpot(boatPos.x, boatPos.z, 3.8f, 7.5f));
                        placed.Add(new BiomeFootprint(boatPos.x, boatPos.z, 5.0f));
                    }

                    // Pair of slate-roofed coastal harbour cottages overlooking the pier!
                    for (int hc = -1; hc <= 1; hc += 2)
                    {
                        Vector3 cotPos = pierStart + sideTang * (hc * 11f) + outDir * 3.5f;
                        if (!TrackDecorator.ClearOfRoad(centers, cotPos, half + 8f)) continue;
                        cotPos.y = pWaterY + 1.8f;
                        BiomePlaceUtil.PlaceSceneryMesh("HarbourCottage", shadowRoot,
                            WaterSkyMeshes.HarbourCottage(hc < 0 ? 0 : 1), sceneryMat, cotPos,
                            Quaternion.LookRotation(-outDir, Vector3.up), Vector3.one * 1.08f, castShadows: true);
                        placed.Add(new BiomeFootprint(cotPos.x, cotPos.z, 7.5f));
                    }

                    placed.Add(new BiomeFootprint(pierStart.x + outDir.x * 14f, pierStart.z + outDir.z * 14f, 15f));
                    foamSpots.Add(new WaterFoamSpot(pierTip.x, pierTip.z, 7.5f, 16f));
                    harbourCount++;
                }
            }

            // 3. Extra moored fishing boats resting inside scenic coves!
            int coveBoats = 0;
            for (int i = 10; i < n && coveBoats < 4; i += n / 7)
            {
                int side = coveBoats & 1;
                int[] zones = side == 0 ? zoneL : zoneR;
                if (zones[i] != 2) continue;
                Vector3[] line = side == 0 ? lineL : lineR;
                int sideSign = side == 0 ? -1 : 1;
                Vector3 outDir = BiomePlaceUtil.OutwardDir(line[i], centers[i], rights[i], sideSign);
                Vector3 bPos = line[i] + outDir * (14f + coveBoats * 3f);
                if (!TrackDecorator.ClearOfRoad(centers, bPos, half + 10f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, bPos.x, bPos.z, 7f)) continue;

                float bd;
                bPos.y = WaterSkyMeshes.SampleWaterHeight(centers, half, trackMin.y, bPos.x, bPos.z, out bd) + 0.04f;
                Quaternion bRot = Quaternion.Euler(0f, SceneryNoise.Hash(i, seed, 97) * 360f, 0f);
                BiomePlaceUtil.PlaceSceneryMesh("MooredBoat", shadowRoot,
                    WaterSkyMeshes.MooredBoat(coveBoats % 3), sceneryMat, bPos, bRot, Vector3.one, castShadows: true);
                foamSpots.Add(new WaterFoamSpot(bPos.x, bPos.z, 3.8f, 7.5f));
                placed.Add(new BiomeFootprint(bPos.x, bPos.z, 6f));
                coveBoats++;
            }

            // 4. Rocky Headland Cliffs, Coastal Pines, Broadleaf Trees, Rock Groynes & Harbour Cottages!
            int cliffCount = 0;
            int treeCount = 0;
            int cottageCount = 0;
            for (int side = 0; side < 2; side++)
            {
                Vector3[] line = side == 0 ? lineL : lineR;
                int[] zones = side == 0 ? zoneL : zoneR;
                int sideSign = side == 0 ? -1 : 1;

                for (int i = 0; i < n; i += 4)
                {
                    if (zones[i] == 2) continue;
                    Vector3 outDir = BiomePlaceUtil.OutwardDir(line[i], centers[i], rights[i], sideSign);
                    float roll = SceneryNoise.Hash(i * 13 + side * 41, seed, 11);

                    // Towering rocky granite cliffs with green headland caps further back!
                    if ((i % 12) == 0 && cliffCount < 36)
                    {
                        float dist = 22f + SceneryNoise.Hash(i, seed + side * 59, 17) * 20f;
                        Vector3 cPos = line[i] + outDir * dist;
                        if (TrackDecorator.ClearOfRoad(centers, cPos, half + 17f)
                            && BiomePlaceUtil.HasSpace(placed, cPos.x, cPos.z, 13.5f))
                        {
                            float cd;
                            float cwy = WaterSkyMeshes.SampleWaterHeight(centers, half, trackMin.y, cPos.x, cPos.z, out cd);
                            cPos.y = cwy - 0.8f;
                            float sc = 1.0f + SceneryNoise.Hash(i, seed, 23) * 0.65f;
                            Quaternion cRot = Quaternion.LookRotation(-outDir, Vector3.up) * Quaternion.Euler(0f, (roll - 0.5f) * 55f, 0f);
                            BiomePlaceUtil.PlaceSceneryMesh("HeadlandCliff", shadowRoot,
                                WaterSkyMeshes.TemperateHeadlandCliff((i + side) % 4, far: false), sceneryMat,
                                cPos, cRot, new Vector3(sc, sc * 1.08f, sc), castShadows: true);
                            placed.Add(new BiomeFootprint(cPos.x, cPos.z, 13f * sc));
                            foamSpots.Add(new WaterFoamSpot(cPos.x, cPos.z, 14f * sc, 26f * sc));
                            cliffCount++;

                            // Wind-swept pines perched atop the green cliff headland!
                            float topY = cwy + (11.5f * sc);
                            detailBaker.Add(WaterSkyMeshes.CoastalPine((i + side) % 3),
                                new Vector3(cPos.x, topY, cPos.z),
                                Quaternion.Euler(0f, roll * 360f, 0f), Vector3.one * (0.95f + roll * 0.35f));
                        }
                    }

                    // Coastal pines & wind-swept trees along the raised green shore banks!
                    if (roll < 0.48f && treeCount < 62)
                    {
                        float push = (zones[i] == 1 ? 8.5f : 6.2f) + SceneryNoise.Hash(i, seed + side * 29, 31) * 11.5f;
                        Vector3 tPos = line[i] + outDir * push;
                        tPos.y = centers[i].y + 2.4f;
                        if (TrackDecorator.ClearOfRoad(centers, tPos, half + 6.5f)
                            && BiomePlaceUtil.HasSpace(placed, tPos.x, tPos.z, 4.4f)
                            && LightWorldHelper.KeepTreeOnLight())
                        {
                            Mesh treeMesh = (roll < 0.34f)
                                ? WaterSkyMeshes.CoastalPine((i + side) % 3)
                                : FoliageMeshes.BroadleafTree(BroadleafSpecies.Oak, (i + side) % 3);
                            float sc = 0.85f + SceneryNoise.Hash(i, seed, 37) * 0.45f;
                            BiomePlaceUtil.PlaceSceneryMesh("CoastalTree", shadowRoot, treeMesh, sceneryMat,
                                tPos, Quaternion.Euler(0f, roll * 360f, 0f), Vector3.one * sc, castShadows: true);
                            placed.Add(new BiomeFootprint(tPos.x, tPos.z, 4.0f));
                            treeCount++;
                        }
                    }
                    else if (roll < 0.68f)
                    {
                        // Craggy coastal rock points, groynes & sea-washed boulders!
                        float push = 4.2f + SceneryNoise.Hash(i, seed + side * 17, 43) * 9.0f;
                        Vector3 rPos = line[i] + outDir * push;
                        rPos.y = centers[i].y + 0.2f;
                        if (TrackDecorator.ClearOfRoad(centers, rPos, half + 5.0f)
                            && BiomePlaceUtil.HasSpace(placed, rPos.x, rPos.z, 5.2f))
                        {
                            Mesh rm = (i % 16 == 0)
                                ? DunesBeachMeshes.RockGroyne((i + side) % 2)
                                : DunesBeachMeshes.BeachRockyPoint((i + side) % 3);
                            float sc = (i % 16 == 0) ? 0.72f : (0.65f + roll * 0.35f);
                            detailBaker.Add(rm, rPos, Quaternion.LookRotation(outDir, Vector3.up), Vector3.one * sc);
                            placed.Add(new BiomeFootprint(rPos.x, rPos.z, 4.8f));
                        }
                    }
                    else if (zones[i] == 0 && cottageCount < 4 && (i % 24) == 0)
                    {
                        Vector3 hPos = line[i] + outDir * 12f;
                        hPos.y = centers[i].y + 2.4f;
                        if (TrackDecorator.ClearOfRoad(centers, hPos, half + 10f)
                            && BiomePlaceUtil.HasSpace(placed, hPos.x, hPos.z, 8.5f))
                        {
                            BiomePlaceUtil.PlaceSceneryMesh("HarbourCottage", shadowRoot,
                                WaterSkyMeshes.HarbourCottage(cottageCount % 2), sceneryMat, hPos,
                                Quaternion.LookRotation(-outDir, Vector3.up), Vector3.one, castShadows: true);
                            placed.Add(new BiomeFootprint(hPos.x, hPos.z, 8.0f));
                            cottageCount++;
                        }
                    }
                    else if (zones[i] == 0)
                    {
                        // Dune grass tufts along the grassy headland rim.
                        Vector3 gPos = line[i] + outDir * (4.0f + roll * 6.5f);
                        gPos.y = centers[i].y + 2.2f;
                        if (TrackDecorator.ClearOfRoad(centers, gPos, half + 4.5f))
                            detailBaker.Add(DunesBeachMeshes.DuneGrassTuft((i + side) % 3), gPos,
                                Quaternion.Euler(0f, roll * 360f, 0f), Vector3.one * 1.45f);
                    }
                }
            }

            // 5. Moody Thunder Bay Sky: Smooth Dark-Bottomed Storm Clouds + Distant Rain Shafts (NO lightning flashes!)
            int stormClouds = LightWorldHelper.IsLight ? 10 : 18;
            for (int c = 0; c < stormClouds; c++)
            {
                float ang = (c / (float)stormClouds) * (Mathf.PI * 2f) + 0.18f;
                float dist = 215f + SceneryNoise.Hash(c, seed, 101) * 185f;
                float alt = 60f + SceneryNoise.Hash(c, seed, 109) * 38f;
                Vector3 cPos = new Vector3(trackMid.x + Mathf.Cos(ang) * dist, trackMin.y + alt, trackMid.z + Mathf.Sin(ang) * dist);
                float cScale = 2.9f + SceneryNoise.Hash(c, seed, 113) * 2.2f;
                bool isTower = (c % 2) == 0;
                // Align cloud local +Z toward Thunder Bay's sun azimuth (SunYaw 42 -> toSun azimuth 222 deg).
                float cYaw = 222f + (SceneryNoise.Hash(c, seed, 117) - 0.5f) * 44f;
                Quaternion cRot = Quaternion.Euler(0f, cYaw, 0f);

                detailBaker.Add(WaterSkyMeshes.CumulusCloud(c % 4, towering: isTower, moody: true),
                    cPos, cRot, new Vector3(cScale * 1.30f, cScale * 0.82f, cScale * 1.05f));

                // 6 distant misty rain shafts falling from heavy storm-cloud undersides into the distant bay!
                if ((c % 3) == 0 && dist > 235f)
                {
                    Vector3 rainTop = new Vector3(cPos.x, cPos.y - 4f, cPos.z);
                    detailBaker.Add(WaterSkyMeshes.RainShaft(c % 3), rainTop,
                        Quaternion.Euler(0f, ang * Mathf.Rad2Deg, 0f), new Vector3(1.65f, alt / 52f, 1.65f));
                }
            }

            detailBaker.Emit("ThunderBayDetail", detailRoot, sceneryMat, castShadows: false);
        }

        static void BuildOffshoreIslets(Transform shadowRoot, Transform detailRoot,
                                        List<Vector3> centers, List<Vector3> rights,
                                        Vector3 trackMin, Vector3 trackMax, float half,
                                        bool isCandy, Material sceneryMat, List<BiomeFootprint> placed,
                                        List<WaterFoamSpot> foamSpots, int seed)
        {
            int n = centers.Count;
            var isletPropBaker = new BiomeSpatialChunkBaker(trackMin.x - 260f, trackMax.x + 260f, trackMin.z - 260f, trackMax.z + 260f, 4);
            int isletCount = 0;

            for (int i = 5; i < n && isletCount < 18; i += Mathf.Max(8, n / 24))
            {
                float side = ((i / 7) & 1) == 0 ? 1f : -1f;
                float dist = half + 32f + SceneryNoise.Hash(i, seed, 13) * 78f;
                Vector3 pos = centers[i] + rights[i] * (side * dist);

                if (!TrackDecorator.ClearOfRoad(centers, pos, half + 26f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 18f)) continue;

                float dTrack;
                float waterY = WaterSkyMeshes.SampleWaterHeight(centers, half, trackMin.y, pos.x, pos.z, out dTrack);
                float sc = 1.05f + SceneryNoise.Hash(i, seed, 29) * 1.15f;
                pos.y = waterY;

                Quaternion rot = Quaternion.Euler(0f, SceneryNoise.Hash(i, seed, 37) * 360f, 0f);
                Mesh baseMesh = isCandy ? WaterSkyMeshes.CandyIslet(isletCount % 3) : WaterSkyMeshes.TemperateIslet(isletCount % 3);
                var isletGo = BiomePlaceUtil.PlaceSceneryMesh("Island", shadowRoot, baseMesh, sceneryMat,
                    pos, rot, Vector3.one * sc, castShadows: true);
                BiomePlaceUtil.AddSimpleCapsuleCollider(isletGo, new Vector3(0f, 1.0f, 0f), 4.6f, 4.0f);

                // Crown each crafted islet with palms/candy or coastal pines & rocks!
                float crownY = waterY + 2.15f * sc;
                if (isCandy)
                {
                    isletPropBaker.Add(WaterSkyMeshes.LollipopPalm(isletCount % 4),
                        new Vector3(pos.x + 1.2f * sc, crownY, pos.z - 0.8f * sc),
                        Quaternion.Euler(0f, isletCount * 73f, 0f), Vector3.one * (0.85f + sc * 0.25f));
                    isletPropBaker.Add(CandyFactoryMeshes.GumdropHill(isletCount % 4),
                        new Vector3(pos.x - 1.5f * sc, crownY - 0.2f, pos.z + 1.1f * sc),
                        rot, Vector3.one * (0.72f * sc));
                }
                else
                {
                    isletPropBaker.Add(WaterSkyMeshes.CoastalPine(isletCount % 3),
                        new Vector3(pos.x + 0.9f * sc, crownY, pos.z - 0.6f * sc),
                        Quaternion.Euler(0f, isletCount * 61f, 0f), Vector3.one * (0.85f + sc * 0.22f));
                    isletPropBaker.Add(DunesBeachMeshes.BeachRockyPoint(isletCount % 3),
                        new Vector3(pos.x - 1.8f * sc, waterY + 0.3f, pos.z + 1.4f * sc),
                        rot, Vector3.one * (0.52f * sc));
                }

                placed.Add(new BiomeFootprint(pos.x, pos.z, 13f * sc));
                foamSpots.Add(new WaterFoamSpot(pos.x, pos.z, 7.6f * sc, 16.5f * sc));
                isletCount++;
            }

            isletPropBaker.Emit("OffshoreIsletProps", detailRoot, sceneryMat, castShadows: false);
        }

        static void BuildHorizonIslands(Transform detailRoot, Vector3 trackMid, Vector3 trackMin, Vector3 trackMax,
                                        bool isCandy, Material sceneryMat, int seed)
        {
            float baseRadius = Mathf.Max(trackMax.x - trackMin.x, trackMax.z - trackMin.z) * 0.5f + 180f;
            float farExtent = baseRadius + 360f;
            var horizonBaker = new BiomeSpatialChunkBaker(
                trackMid.x - farExtent, trackMid.x + farExtent,
                trackMid.z - farExtent, trackMid.z + farExtent, 4);

            float farSeaY = trackMin.y - 0.45f;
            const int ringCount = 20;

            for (int k = 0; k < ringCount; k++)
            {
                float ang = (k / (float)ringCount) * (Mathf.PI * 2f) + (SceneryNoise.Hash(k, seed, 5) - 0.5f) * 0.14f;
                float dist = baseRadius + 45f + SceneryNoise.Hash(k, seed, 11) * 195f;
                Vector3 pos = new Vector3(trackMid.x + Mathf.Cos(ang) * dist, farSeaY, trackMid.z + Mathf.Sin(ang) * dist);
                Quaternion rot = Quaternion.Euler(0f, ang * Mathf.Rad2Deg + 90f, 0f);

                float scXZ = 2.6f + SceneryNoise.Hash(k, seed, 19) * 2.4f;
                float scY  = 2.1f + SceneryNoise.Hash(k, seed, 23) * 2.2f;

                if (isCandy)
                {
                    Mesh cliffFar = CandyFactoryMeshes.LayeredCakeCliffFar(k % 3);
                    horizonBaker.Add(cliffFar, pos, rot, new Vector3(scXZ, scY, scXZ * 0.85f));
                    if ((k % 2) == 0)
                    {
                        Vector3 sideOff = new Vector3(-Mathf.Sin(ang), 0f, Mathf.Cos(ang)) * (scXZ * 9.5f);
                        horizonBaker.Add(CandyFactoryMeshes.GumdropHill(k % 4), pos + sideOff, rot, Vector3.one * (scXZ * 1.45f));
                    }
                }
                else
                {
                    Mesh headlandFar = WaterSkyMeshes.TemperateHeadlandCliff(k % 4, far: true);
                    horizonBaker.Add(headlandFar, pos, rot, new Vector3(scXZ * 1.15f, scY * 1.15f, scXZ * 0.90f));
                    if ((k % 3) == 0)
                    {
                        Vector3 sideOff = new Vector3(-Mathf.Sin(ang), 0f, Mathf.Cos(ang)) * (scXZ * 11f);
                        horizonBaker.Add(WaterSkyMeshes.TemperateHeadlandCliff((k + 1) % 4, far: true),
                            pos + sideOff, rot, new Vector3(scXZ * 0.85f, scY * 0.72f, scXZ * 0.85f));
                    }
                }
            }

            horizonBaker.Emit("HorizonHeadlands", detailRoot, sceneryMat, castShadows: false);
        }

        // =====================================================================================
        //  2. SKY LEVELS (Sky Meadow, Sky Factory)
        // =====================================================================================

        public static void DecorateSkyLevel(Transform root, TrackDefinition def,
                                            List<Vector3> centers, List<Vector3> rights)
        {
            if (root == null || def == null || centers == null || centers.Count < 16) return;

            float half = def.Width * 0.5f;
            int seed = (def.Name != null ? def.Name.GetHashCode() : 37) ^ ((int)def.Theme * 6151);
            bool isFactory = def.Name == "Sky Factory" || def.Theme == TrackTheme.RobotFactory;

            Vector3 trackMin, trackMax, trackMid;
            ComputeTrackBounds(centers, out trackMin, out trackMax, out trackMid);

            Vector3[] lineL = BiomePlaceUtil.ExtractWallPolyline(root, "Wall_L", centers, rights, -(half + 2.0f));
            Vector3[] lineR = BiomePlaceUtil.ExtractWallPolyline(root, "Wall_R", centers, rights,   half + 2.0f);

            Material sceneryMat = MatFactory.Scenery(Color.white, 0f);
            Material gateGlowMat = MatFactory.Glow(
                isFactory ? new Color(0.24f, 0.92f, 1.00f) : new Color(1.00f, 0.86f, 0.34f),
                isFactory ? 2.4f : 2.0f);
            Material accentGlowMat = MatFactory.Glow(
                isFactory ? new Color(1.00f, 0.56f, 0.16f) : new Color(0.32f, 0.86f, 1.00f),
                isFactory ? 2.2f : 1.7f);

            var deckRoot = new GameObject("Sky_Deck").transform;
            deckRoot.SetParent(root, false);
            var shadowRoot = new GameObject("Sky_Shadow").transform;
            shadowRoot.SetParent(root, false);
            var detailRoot = new GameObject("Sky_Detail").transform;
            detailRoot.SetParent(root, false);
            var glowRoot = new GameObject("Sky_Glow").transform;
            glowRoot.SetParent(root, false);

            var placed = new List<BiomeFootprint>(1024);

            // 1. Soft Lumpy Cumulus Cloud-Deck Flight Lane + delicate edge cloud billows/wisps (glass walls hidden!).
            Mesh deckMesh = WaterSkyMeshes.BuildCloudDeckLaneMesh(lineL, lineR, centers, rights, isFactory, seed + 19);
            BiomePlaceUtil.PlaceSceneryMesh("CloudDeckLane", deckRoot, deckMesh, sceneryMat,
                Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);

            BuildLaneEdgeCloudWisps(deckRoot, centers, rights, lineL, lineR, trackMin, trackMax,
                half, isFactory, sceneryMat, seed + 61);

            // 2. Glowing Ring Gates along the flight lane (shapes only, zero colliders, clear of StartFinish).
            BuildSkyRingGates(shadowRoot, glowRoot, centers, half, isFactory, sceneryMat, gateGlowMat);

            // 3. Depth Far Below (y = minY - 64 m) seen through wide gaps in the cloud banks!
            float groundY = trackMin.y - 64f;
            if (isFactory)
            {
                Mesh cityBelow = WaterSkyMeshes.BuildSkyFactoryGroundBelow(trackMid, 620f, groundY, seed + 131, glowPass: false);
                BiomePlaceUtil.PlaceSceneryMesh("SkyFactoryGroundBelow", detailRoot, cityBelow, sceneryMat,
                    Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);

                Mesh cityGlow = WaterSkyMeshes.BuildSkyFactoryGroundBelow(trackMid, 620f, groundY, seed + 131, glowPass: true);
                BiomePlaceUtil.PlaceSceneryMesh("SkyFactoryGroundGlow", glowRoot, cityGlow, accentGlowMat,
                    Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
            }
            else
            {
                Mesh valleyBelow = WaterSkyMeshes.BuildSkyMeadowGroundBelow(trackMid, 620f, groundY, seed + 131);
                BiomePlaceUtil.PlaceSceneryMesh("SkyMeadowGroundBelow", detailRoot, valleyBelow, sceneryMat,
                    Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
            }

            // 4. Mid-air themed landmarks (Floating Islands + Waterfalls + Balloons + Windmills OR Airships + Gantries + Cargo Platforms)!
            if (isFactory)
            {
                BuildSkyFactoryLandmarks(shadowRoot, glowRoot, centers, rights, trackMid, half,
                    sceneryMat, gateGlowMat, accentGlowMat, placed, seed + 251);
            }
            else
            {
                BuildSkyMeadowLandmarks(shadowRoot, centers, rights, trackMid, half,
                    sceneryMat, placed, seed + 251);
            }

            // 5. Layered Cumulus Clouds in several sizes + Towering Horizon Clouds (replacing sphere puffs!).
            BuildLayeredSkyClouds(detailRoot, centers, rights, trackMin, trackMax, trackMid, half,
                isFactory, sceneryMat, seed + 419);

            StaticBatchingUtility.Combine(deckRoot.gameObject);
            StaticBatchingUtility.Combine(shadowRoot.gameObject);
            StaticBatchingUtility.Combine(detailRoot.gameObject);
            StaticBatchingUtility.Combine(glowRoot.gameObject);
        }

        static void BuildLaneEdgeCloudWisps(Transform deckRoot, List<Vector3> centers, List<Vector3> rights,
                                            Vector3[] lineL, Vector3[] lineR, Vector3 trackMin, Vector3 trackMax,
                                            float half, bool isFactory, Material sceneryMat, int seed)
        {
            int n = centers.Count;
            var edgeBaker = new BiomeSpatialChunkBaker(trackMin.x - 120f, trackMax.x + 120f, trackMin.z - 120f, trackMax.z + 120f, 4);
            // Align cloud local +Z sun-side rim to world toSun azimuth (Sky Meadow: 222 deg, Sky Factory: 138 deg).
            float sunAz = isFactory ? 138f : 222f;

            for (int side = 0; side < 2; side++)
            {
                Vector3[] line = side == 0 ? lineL : lineR;
                int sideSign = side == 0 ? -1 : 1;

                for (int i = 0; i < n; i += 8)
                {
                    Vector3 outDir = BiomePlaceUtil.OutwardDir(line[i], centers[i], rights[i], sideSign);
                    float r1 = SceneryNoise.Hash(i * 11 + side * 29, seed, 7);
                    float r2 = SceneryNoise.Hash(i * 17 + side * 43, seed, 19);
                    float r3 = SceneryNoise.Hash(i * 23 + side * 59, seed, 31);

                    // Overlapping smooth puffy cloud banks dissolving the lane edges organically (strictly outside driving width!).
                    float scXZ = 1.05f + r1 * 0.65f;
                    float scY  = 0.56f + r2 * 0.42f;
                    float outPush = 0.85f + 3.45f * scXZ + r3 * 2.15f;
                    float yOff = -0.50f + r2 * 1.10f;
                    Vector3 pPos = line[i] + outDir * outPush + Vector3.up * yOff;

                    if (TrackDecorator.ClearOfRoad(centers, pPos, half + 0.45f + 2.85f * scXZ))
                    {
                        float yaw = sunAz + (r3 - 0.5f) * 44f;
                        Mesh puffMesh = WaterSkyMeshes.CloudBankPuff((i + side) % 3, moody: false, industrial: isFactory && r1 > 0.58f);
                        edgeBaker.Add(puffMesh, pPos, Quaternion.Euler(0f, yaw, 0f), new Vector3(scXZ * 1.15f, scY, scXZ * 0.95f));
                    }

                    // Occasional outer feathering wisp spilling away from the cloud bank into the open sky.
                    if ((i % 24) == 0)
                    {
                        Vector3 featherPos = line[i] + outDir * (outPush + 4.4f + r2 * 2.8f) + Vector3.up * (-1.35f + r1 * 0.95f);
                        if (TrackDecorator.ClearOfRoad(centers, featherPos, half + 5.5f))
                        {
                            float fYaw = sunAz + (r1 - 0.5f) * 48f;
                            Mesh fMesh = WaterSkyMeshes.CloudWisp((i + side) % 2, industrial: isFactory && r2 > 0.50f);
                            edgeBaker.Add(fMesh, featherPos, Quaternion.Euler(0f, fYaw, 0f), new Vector3(1.25f + r1 * 0.55f, 0.72f, 1.10f + r2 * 0.45f));
                        }
                    }

                    // Occasional faint elevated smooth wisp gently framing the aerial corridor without cluttering the sky.
                    if ((i % 24) == 8)
                    {
                        Vector3 wispPos = line[i] + outDir * (6.2f + r1 * 3.0f) + Vector3.up * (3.4f + r2 * 2.8f);
                        if (TrackDecorator.ClearOfRoad(centers, wispPos, half + 5.0f))
                        {
                            float wYaw = sunAz + (r2 - 0.5f) * 44f;
                            Mesh wispMesh = WaterSkyMeshes.CloudWisp((i + 1) % 2, industrial: isFactory && r3 > 0.65f);
                            edgeBaker.Add(wispMesh, wispPos, Quaternion.Euler(0f, wYaw, 0f), new Vector3(0.95f + r3 * 0.35f, 0.55f, 0.85f + r1 * 0.30f));
                        }
                    }
                }
            }

            edgeBaker.Emit("CloudDeckEdgePillows", deckRoot, sceneryMat, castShadows: false);
        }

        static void BuildSkyRingGates(Transform shadowRoot, Transform glowRoot,
                                      List<Vector3> centers, float half, bool isFactory,
                                      Material sceneryMat, Material glowMat)
        {
            int n = centers.Count;
            int stride = Mathf.Max(16, n / 20);
            int gateIdx = 0;

            for (int i = 26; i < n - 24; i += stride)
            {
                if (IsInStartZone(i, n)) continue;

                Vector3 fwd = WaypointForward(centers, i);
                Quaternion rot = Quaternion.LookRotation(fwd, Vector3.up);
                int variant = gateIdx & 1;

                // Purely visual aerodynamic ring gates — zero colliders so planes fly straight through!
                BiomePlaceUtil.PlaceSceneryMesh("SkyGateRing", shadowRoot,
                    WaterSkyMeshes.SkyRingGateBody(half, variant, isFactory), sceneryMat,
                    centers[i], rot, Vector3.one, castShadows: true);
                BiomePlaceUtil.PlaceSceneryMesh("SkyGateRingGlow", glowRoot,
                    WaterSkyMeshes.SkyRingGateGlow(half, variant, isFactory), glowMat,
                    centers[i], rot, Vector3.one, castShadows: false);
                gateIdx++;
            }
        }

        static void BuildSkyMeadowLandmarks(Transform shadowRoot, List<Vector3> centers, List<Vector3> rights,
                                            Vector3 trackMid, float half, Material sceneryMat,
                                            List<BiomeFootprint> placed, int seed)
        {
            int n = centers.Count;

            // 1. Floating Islands with Waterfalls, Windmills, Trees & Cottages!
            int islandCount = 0;
            for (int i = 8; i < n && islandCount < 14; i += Mathf.Max(10, n / 18))
            {
                float side = (islandCount & 1) == 0 ? 1f : -1f;
                float dist = half + 36f + SceneryNoise.Hash(i, seed, 13) * 68f;
                float altOff = -8f + SceneryNoise.Hash(i, seed, 19) * 26f;
                Vector3 pos = centers[i] + rights[i] * (side * dist) + Vector3.up * altOff;

                if (!TrackDecorator.ClearOfRoad(centers, pos, half + 26f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 26f)) continue;

                bool hasWaterfall = (islandCount % 3) != 2;
                float sc = 0.92f + SceneryNoise.Hash(i, seed, 29) * 0.58f;
                // Orient waterfall to face generally toward the track so players see it cascading!
                Vector3 toTrack = centers[i] - pos;
                toTrack.y = 0f;
                Quaternion rot = Quaternion.LookRotation(toTrack.sqrMagnitude > 0.1f ? toTrack.normalized : Vector3.forward, Vector3.up);

                BiomePlaceUtil.PlaceSceneryMesh("FloatingIsland", shadowRoot,
                    WaterSkyMeshes.FloatingIsland(islandCount % 3, hasWaterfall, factoryStyle: false),
                    sceneryMat, pos, rot, Vector3.one * sc, castShadows: true);

                // Top floating islands with windmills, cozy stone cottages & broadleaf trees!
                float deckY = pos.y + 1.45f * sc;
                if ((islandCount % 2) == 0)
                {
                    // Iconic rotating-style wooden Farm Windmill standing tall on the floating sky island!
                    Vector3 wmPos = new Vector3(pos.x, deckY, pos.z);
                    BiomePlaceUtil.PlaceSceneryMesh("SkyWindmill", shadowRoot,
                        GreenWorldMeshes.FarmWindmill(), sceneryMat, wmPos,
                        rot * Quaternion.Euler(0f, 25f, 0f), Vector3.one * (1.05f * sc), castShadows: true);
                }
                else
                {
                    Vector3 cotPos = new Vector3(pos.x - 1.2f * sc, deckY, pos.z - 1.0f * sc);
                    BiomePlaceUtil.PlaceSceneryMesh("SkyIslandCottage", shadowRoot,
                        GreenWorldMeshes.StoneCottage(islandCount % 2), sceneryMat, cotPos,
                        rot, Vector3.one * (0.95f * sc), castShadows: true);
                }

                // Pair of leafy meadow trees framing the floating island edge!
                for (int t = 0; t < 2; t++)
                {
                    if (!LightWorldHelper.KeepTreeOnLight()) continue;
                    float ta = (t == 0 ? 1.8f : -1.9f);
                    Vector3 treeOff = rot * new Vector3(Mathf.Sin(ta) * 5.2f * sc, 0f, Mathf.Cos(ta) * 4.2f * sc);
                    Vector3 tPos = new Vector3(pos.x + treeOff.x, deckY - 0.15f, pos.z + treeOff.z);
                    BiomePlaceUtil.PlaceSceneryMesh("SkyIslandTree", shadowRoot,
                        FoliageMeshes.BroadleafTree((BroadleafSpecies)((islandCount + t) % 4), (islandCount + t) % 3),
                        sceneryMat, tPos, Quaternion.Euler(0f, (islandCount * 67 + t * 110) % 360, 0f),
                        Vector3.one * (0.85f * sc), castShadows: true);
                }

                placed.Add(new BiomeFootprint(pos.x, pos.z, 22f * sc));
                islandCount++;
            }

            // Hero grand waterfall floating island in the infield!
            if (TrackDecorator.ClearOfRoad(centers, trackMid, half + 32f) && BiomePlaceUtil.HasSpace(placed, trackMid.x, trackMid.z, 24f))
            {
                Vector3 heroPos = new Vector3(trackMid.x, trackMid.y + 10f, trackMid.z);
                BiomePlaceUtil.PlaceSceneryMesh("HeroFloatingIsland", shadowRoot,
                    WaterSkyMeshes.FloatingIsland(1, withWaterfall: true, factoryStyle: false),
                    sceneryMat, heroPos, Quaternion.Euler(0f, 160f, 0f), Vector3.one * 1.65f, castShadows: true);
                BiomePlaceUtil.PlaceSceneryMesh("HeroSkyWindmill", shadowRoot,
                    GreenWorldMeshes.FarmWindmill(), sceneryMat, heroPos + Vector3.up * 2.4f,
                    Quaternion.Euler(0f, 15f, 0f), Vector3.one * 1.45f, castShadows: true);
                placed.Add(new BiomeFootprint(heroPos.x, heroPos.z, 28f));
            }

            // 2. Cheerful Striped Hot-Air Balloons drifting across Sky Meadow!
            int balloonCount = 0;
            for (int i = 4; i < n && balloonCount < 16; i += Mathf.Max(8, n / 20))
            {
                float side = (balloonCount & 1) == 0 ? -1f : 1f;
                float dist = half + 22f + SceneryNoise.Hash(i, seed, 53) * 65f;
                float alt  = 9f + SceneryNoise.Hash(i, seed, 61) * 32f;
                Vector3 bPos = centers[i] + rights[i] * (side * dist) + Vector3.up * alt;

                if (!TrackDecorator.ClearOfRoad(centers, bPos, half + 16f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, bPos.x, bPos.z, 12f)) continue;

                float bScale = 0.92f + SceneryNoise.Hash(i, seed, 71) * 0.62f;
                BiomePlaceUtil.PlaceSceneryMesh("HotAirBalloon", shadowRoot,
                    WaterSkyMeshes.HotAirBalloon(balloonCount % 4), sceneryMat, bPos,
                    Quaternion.Euler(0f, SceneryNoise.Hash(i, seed, 79) * 360f, 0f), Vector3.one * bScale, castShadows: true);
                placed.Add(new BiomeFootprint(bPos.x, bPos.z, 10f));
                balloonCount++;
            }
        }

        static void BuildSkyFactoryLandmarks(Transform shadowRoot, Transform glowRoot,
                                             List<Vector3> centers, List<Vector3> rights,
                                             Vector3 trackMid, float half, Material sceneryMat,
                                             Material cyanGlowMat, Material amberGlowMat,
                                             List<BiomeFootprint> placed, int seed)
        {
            int n = centers.Count;

            // 1. Floating Overhead Industrial Gantries hovering over clean straights (clearance >= 13.5 m, ZERO colliders)!
            int gantryCount = 0;
            for (int i = 36; i < n - 36 && gantryCount < 4; i += n / 5)
            {
                if (IsInStartZone(i, n)) continue;
                Vector3 fwd = WaypointForward(centers, i);
                Quaternion rot = Quaternion.LookRotation(fwd, Vector3.up);
                BiomePlaceUtil.PlaceSceneryMesh("FloatingGantry", shadowRoot,
                    WaterSkyMeshes.FloatingGantryBody(half, gantryCount), sceneryMat,
                    centers[i], rot, Vector3.one, castShadows: true);
                BiomePlaceUtil.PlaceSceneryMesh("FloatingGantryGlow", glowRoot,
                    WaterSkyMeshes.FloatingGantryGlow(half, gantryCount), amberGlowMat,
                    centers[i], rot, Vector3.one, castShadows: false);
                gantryCount++;
            }

            // 2. Industrial Airships cruising at varied heights around the skyway!
            int airshipCount = 0;
            for (int i = 10; i < n && airshipCount < 9; i += Mathf.Max(14, n / 12))
            {
                float side = (airshipCount & 1) == 0 ? 1f : -1f;
                float dist = half + 32f + SceneryNoise.Hash(i, seed, 17) * 72f;
                float alt  = 14f + SceneryNoise.Hash(i, seed, 23) * 30f;
                Vector3 aPos = centers[i] + rights[i] * (side * dist) + Vector3.up * alt;

                if (!TrackDecorator.ClearOfRoad(centers, aPos, half + 22f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, aPos.x, aPos.z, 22f)) continue;

                Vector3 fwd = WaypointForward(centers, i);
                Quaternion aRot = Quaternion.LookRotation(fwd, Vector3.up) * Quaternion.Euler(0f, (airshipCount % 3 - 1) * 28f, 0f);
                float aScale = 0.95f + SceneryNoise.Hash(i, seed, 31) * 0.65f;

                BiomePlaceUtil.PlaceSceneryMesh("IndustrialAirship", shadowRoot,
                    WaterSkyMeshes.AirshipBody(airshipCount % 3), sceneryMat, aPos, aRot, Vector3.one * aScale, castShadows: true);
                BiomePlaceUtil.PlaceSceneryMesh("IndustrialAirshipGlow", glowRoot,
                    WaterSkyMeshes.AirshipGlow(airshipCount % 3), amberGlowMat, aPos, aRot, Vector3.one * aScale, castShadows: false);
                placed.Add(new BiomeFootprint(aPos.x, aPos.z, 18f * aScale));
                airshipCount++;
            }

            // 3. Hovering Cargo Platforms loaded with shipping containers, cranes & glowing cyan anti-grav thrusters!
            int platCount = 0;
            for (int i = 6; i < n && platCount < 15; i += Mathf.Max(10, n / 18))
            {
                float side = (platCount & 1) == 0 ? -1f : 1f;
                float dist = half + 26f + SceneryNoise.Hash(i, seed, 43) * 60f;
                float alt  = -9f + SceneryNoise.Hash(i, seed, 47) * 24f;
                Vector3 pPos = centers[i] + rights[i] * (side * dist) + Vector3.up * alt;

                if (!TrackDecorator.ClearOfRoad(centers, pPos, half + 20f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pPos.x, pPos.z, 18f)) continue;

                Quaternion pRot = Quaternion.Euler(0f, SceneryNoise.Hash(i, seed, 53) * 360f, 0f);
                float sc = 0.95f + SceneryNoise.Hash(i, seed, 59) * 0.45f;

                BiomePlaceUtil.PlaceSceneryMesh("FloatingCargoPlatform", shadowRoot,
                    WaterSkyMeshes.FloatingCargoPlatformBody(platCount % 3), sceneryMat, pPos, pRot, Vector3.one * sc, castShadows: true);
                BiomePlaceUtil.PlaceSceneryMesh("FloatingCargoPlatformGlow", glowRoot,
                    WaterSkyMeshes.FloatingCargoPlatformGlow(platCount % 3), cyanGlowMat, pPos, pRot, Vector3.one * sc, castShadows: false);

                // Every 3rd cargo platform sports an articulated robot arm or steaming factory chimney!
                if ((platCount % 3) == 0)
                {
                    Vector3 armPos = pPos + Vector3.up * (0.3f * sc);
                    BiomePlaceUtil.PlaceSceneryMesh("SkyRobotArm", shadowRoot,
                        CandyFactoryMeshes.RobotArmSculpture(platCount % 2), sceneryMat, armPos, pRot, Vector3.one * (0.85f * sc), castShadows: true);
                    BiomePlaceUtil.PlaceSceneryMesh("SkyRobotArmGlow", glowRoot,
                        CandyFactoryMeshes.RobotArmGlow(platCount % 2), cyanGlowMat, armPos, pRot, Vector3.one * (0.85f * sc), castShadows: false);
                }

                placed.Add(new BiomeFootprint(pPos.x, pPos.z, 15f * sc));
                platCount++;
            }

            // Hero floating industrial sky-dock in the infield!
            if (TrackDecorator.ClearOfRoad(centers, trackMid, half + 30f) && BiomePlaceUtil.HasSpace(placed, trackMid.x, trackMid.z, 24f))
            {
                Vector3 dockPos = new Vector3(trackMid.x, trackMid.y + 4f, trackMid.z);
                BiomePlaceUtil.PlaceSceneryMesh("HeroSkyFactoryIsland", shadowRoot,
                    WaterSkyMeshes.FloatingIsland(1, withWaterfall: false, factoryStyle: true),
                    sceneryMat, dockPos, Quaternion.identity, Vector3.one * 1.45f, castShadows: true);
                BiomePlaceUtil.PlaceSceneryMesh("HeroSkyFactoryHall", shadowRoot,
                    CandyFactoryMeshes.FactoryHall(0), sceneryMat, dockPos + Vector3.up * 1.8f,
                    Quaternion.Euler(0f, 35f, 0f), Vector3.one * 0.92f, castShadows: true);
                BiomePlaceUtil.PlaceSceneryMesh("HeroSkyFactoryChimney", shadowRoot,
                    CandyFactoryMeshes.FactoryChimney(0), sceneryMat, dockPos + new Vector3(8.5f, 1.8f, 4.5f),
                    Quaternion.identity, Vector3.one * 1.15f, castShadows: true);
                placed.Add(new BiomeFootprint(dockPos.x, dockPos.z, 26f));
            }
        }

        static void BuildLayeredSkyClouds(Transform detailRoot, List<Vector3> centers, List<Vector3> rights,
                                          Vector3 trackMin, Vector3 trackMax, Vector3 trackMid, float half,
                                          bool isFactory, Material sceneryMat, int seed)
        {
            int n = centers.Count;
            float farExtent = Mathf.Max(trackMax.x - trackMin.x, trackMax.z - trackMin.z) * 0.5f + 560f;
            var cloudBaker = new BiomeSpatialChunkBaker(
                trackMid.x - farExtent, trackMid.x + farExtent,
                trackMid.z - farExtent, trackMid.z + farExtent, 4);
            // Align cloud local +Z warm sun-side rim toward the world sun azimuth.
            float sunAz = isFactory ? 138f : 222f;

            // 1. Larger, softer layered cumulus clouds scattered at varied heights — leaving
            //    deliberate clear windows down to the patchwork countryside / industrial city far below!
            int midCloudCount = 0;
            for (int i = 0; i < n && midCloudCount < 48; i += 6)
            {
                for (int side = -1; side <= 1 && midCloudCount < 48; side += 2)
                {
                    float roll = SceneryNoise.Hash(i * 17 + side * 43, seed, 5);
                    if (roll > 0.52f) continue; // preserve generous sight windows to the ground far below!

                    float dist = half + 18f + SceneryNoise.Hash(i, seed + side * 31, 11) * 95f;
                    float alt  = -24f + SceneryNoise.Hash(i, seed + side * 37, 17) * 52f;
                    Vector3 pos = centers[i] + rights[i] * (side * dist) + Vector3.up * alt;

                    // Never obstruct the flight lane corridor!
                    if (alt > -8f && alt < 15f && !TrackDecorator.ClearOfRoad(centers, pos, half + 12f)) continue;

                    float sc = dist < half + 34f
                        ? (1.15f + roll * 1.25f)
                        : (1.95f + roll * 2.50f);
                    bool indTint = isFactory && roll < 0.22f;
                    float yaw = sunAz + (SceneryNoise.Hash(i, seed, 29) - 0.5f) * 48f;
                    Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
                    int variant = (i + (side > 0 ? 1 : 0)) % 4;
                    Mesh cloudMesh = indTint
                        ? WaterSkyMeshes.IndustrialCumulusCloud(variant, towering: false)
                        : WaterSkyMeshes.CumulusCloud(variant, towering: false, moody: false);

                    cloudBaker.Add(cloudMesh, pos, rot, new Vector3(sc * 1.22f, sc * 0.85f, sc));
                    midCloudCount++;
                }
            }

            // 2. Grand Towering Smooth Cumulus Horizon Clouds ringing 360 degrees around the entire sky!
            float horizonRadius = Mathf.Max(trackMax.x - trackMin.x, trackMax.z - trackMin.z) * 0.5f + 225f;
            const int horizonCount = 20;
            for (int k = 0; k < horizonCount; k++)
            {
                float hAng = (k / (float)horizonCount) * (Mathf.PI * 2f) + (SceneryNoise.Hash(k, seed, 41) - 0.5f) * 0.12f;
                float hDist = horizonRadius + SceneryNoise.Hash(k, seed, 47) * 165f;
                float baseAlt = trackMin.y - 26f + SceneryNoise.Hash(k, seed, 53) * 32f;
                Vector3 hPos = new Vector3(trackMid.x + Mathf.Cos(hAng) * hDist, baseAlt, trackMid.z + Mathf.Sin(hAng) * hDist);

                float scXZ = 3.2f + SceneryNoise.Hash(k, seed, 59) * 2.3f;
                float scY  = 2.8f + SceneryNoise.Hash(k, seed, 67) * 2.3f;
                float hYaw = sunAz + (SceneryNoise.Hash(k, seed, 73) - 0.5f) * 52f;
                Quaternion hRot = Quaternion.Euler(0f, hYaw, 0f);

                bool hIndTint = isFactory && (k % 3) == 0;
                Mesh hMesh = hIndTint
                    ? WaterSkyMeshes.IndustrialCumulusCloud(k % 4, towering: true)
                    : WaterSkyMeshes.CumulusCloud(k % 4, towering: true, moody: false);
                cloudBaker.Add(hMesh, hPos, hRot, new Vector3(scXZ, scY, scXZ * 0.92f));
            }

            cloudBaker.Emit("LayeredSkyClouds", detailRoot, sceneryMat, castShadows: false);
        }
    }
}
