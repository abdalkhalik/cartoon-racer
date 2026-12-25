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

        /// <summary>Value of _RealWater for rivers, ponds and lagoons in the real look: broken wind ripples.</summary>
        internal const float RealRipples = 0.25f;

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

        static Material PickGlowMat(Color col, float strength)
        {
            return SceneryMeshBuilder.BakeSurfaces ? RealLook.Glow(col, strength) : MatFactory.Glow(col, strength);
        }

        internal static Material GetWaterMaterial(TrackDefinition def)
        {
            bool isReal = RealLook.ActiveFor(def);
            bool isRiverside = def != null && def.Theme == TrackTheme.Riverside;
            bool isRealTigris = isReal && isRiverside;
            bool isRealWater = isReal && !isRiverside;

            string key = (def != null ? def.Name : "WaterDefault")
                + (isRealTigris ? "_RealTigris" : (isRealWater ? "_RealWater" : string.Empty));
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
            // After every solid thing: the lid inside an open boat (CarVisual.KeepAfloat) must be drawn before the sea.
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry + 20;
            if (mat.HasProperty("_RippleNormalMap"))
                mat.SetTexture("_RippleNormalMap", FXTextures.WaterRippleNormal);

            if (isRealTigris)
            {
                // Afternoon Tigris river: earthy green-brown (#5b6046 deep via _AccentColor + #7c7a58 shallow,
                // darkened slightly for afternoon sun/exposure), visible long thin ripples, restrained Fresnel
                // (power 4, strength 0.62) with muted blue-grey sky tint so mid-river reads ~55% water / ~45% mirror.
                if (mat.HasProperty("_RealWater")) mat.SetFloat("_RealWater", RealRipples);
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
                if (mat.HasProperty("_BankMirror")) mat.SetColor("_BankMirror", new Color(0.52f, 0.43f, 0.31f, 0.045f));

                WaterMaterials[key] = mat;
                return mat;
            }

            bool isThunderBay = def != null && (def.Name == "Thunder Bay" || def.Theme == TrackTheme.SunnyMeadow);
            bool isChocoRapids = def != null && def.Name == "Choco Rapids";
            bool isSugarSprint = def != null && def.Name == "Sugar Sprint";

            if (isRealWater)
            {
                if (mat.HasProperty("_RealWater")) mat.SetFloat("_RealWater", 1.0f);

                if (isThunderBay)
                {
                    // Stormy northern grey-green sea (mean brightness ~85/255, lighter crests, foam only on crests, rain rings).
                    mat.SetColor("_ShallowColor", new Color(0.29f, 0.39f, 0.36f));
                    mat.SetColor("_DeepColor", new Color(0.22f, 0.30f, 0.29f));
                    mat.SetColor("_SkyTintColor", new Color(0.42f, 0.47f, 0.49f));
                    mat.SetColor("_FoamColor", new Color(0.76f, 0.81f, 0.81f));
                    mat.SetColor("_SunGlintColor", new Color(0.86f, 0.90f, 0.92f));
                    if (mat.HasProperty("_SeabedColor")) mat.SetColor("_SeabedColor", new Color(0.24f, 0.27f, 0.23f));
                    if (mat.HasProperty("_StormFactor")) mat.SetFloat("_StormFactor", 0.68f);
                    if (mat.HasProperty("_ChocoAmount")) mat.SetFloat("_ChocoAmount", 0.0f);
                    mat.SetFloat("_WaveAmp", 0.074f);
                    mat.SetFloat("_WaveFreq", 0.24f);
                    mat.SetFloat("_WaveSpeed", 2.05f);
                    mat.SetFloat("_RippleScale", 0.082f);
                    mat.SetFloat("_RippleStrength", 0.42f);
                    mat.SetFloat("_FresnelPower", 3.8f);
                    mat.SetFloat("_FresnelStrength", 0.56f);
                    mat.SetFloat("_GlintPower", 96f);
                    mat.SetFloat("_GlintIntensity", 0.62f);
                    mat.SetFloat("_FoamStrength", 0.90f);
                }
                else if (isChocoRapids)
                {
                    // Thick glossy couverture chocolate rapids: slow viscous folds, marbled cream swirls, soft broad sheen, zero sea foam.
                    mat.SetColor("_ShallowColor", new Color(0.22f, 0.12f, 0.06f));
                    mat.SetColor("_DeepColor", new Color(0.10f, 0.045f, 0.020f));
                    mat.SetColor("_AccentColor", new Color(0.16f, 0.072f, 0.030f));
                    mat.SetColor("_SkyTintColor", new Color(0.80f, 0.74f, 0.66f));
                    mat.SetColor("_FoamColor", new Color(0.86f, 0.76f, 0.60f));
                    mat.SetColor("_SunGlintColor", new Color(1.00f, 0.92f, 0.78f));
                    if (mat.HasProperty("_SeabedColor")) mat.SetColor("_SeabedColor", new Color(0.36f, 0.22f, 0.12f));
                    if (mat.HasProperty("_CreamColor")) mat.SetColor("_CreamColor", new Color(0.84f, 0.72f, 0.54f));
                    if (mat.HasProperty("_StormFactor")) mat.SetFloat("_StormFactor", 0.0f);
                    if (mat.HasProperty("_ChocoAmount")) mat.SetFloat("_ChocoAmount", 0.94f);
                    mat.SetFloat("_WaveAmp", 0.068f);
                    mat.SetFloat("_WaveFreq", 0.25f);
                    mat.SetFloat("_WaveSpeed", 2.20f);
                    mat.SetFloat("_RippleScale", 0.070f);
                    mat.SetFloat("_RippleStrength", 0.34f);
                    mat.SetVector("_RippleSpeedA", new Vector4(0.036f, 0.022f, 0f, 0f));
                    mat.SetVector("_RippleSpeedB", new Vector4(-0.026f, 0.032f, 0f, 0f));
                    mat.SetFloat("_FresnelPower", 4.2f);
                    mat.SetFloat("_FresnelStrength", 0.52f);
                    mat.SetFloat("_GlintPower", 42f);
                    mat.SetFloat("_GlintIntensity", 0.95f);
                    mat.SetFloat("_FoamStrength", 0.85f);
                }
                else if (isSugarSprint)
                {
                    // Sparkling sunlit coastal bay: clear aqua-emerald over bright sugar sand -> rich marine blue deep water, vivid sun sparks.
                    mat.SetColor("_ShallowColor", new Color(0.10f, 0.54f, 0.54f));
                    mat.SetColor("_DeepColor", new Color(0.025f, 0.15f, 0.36f));
                    mat.SetColor("_SkyTintColor", new Color(0.74f, 0.88f, 0.98f));
                    mat.SetColor("_FoamColor", new Color(0.97f, 0.99f, 1.00f));
                    mat.SetColor("_SunGlintColor", new Color(1.00f, 0.96f, 0.85f));
                    if (mat.HasProperty("_SeabedColor")) mat.SetColor("_SeabedColor", new Color(0.82f, 0.76f, 0.64f));
                    if (mat.HasProperty("_StormFactor")) mat.SetFloat("_StormFactor", 0.0f);
                    if (mat.HasProperty("_ChocoAmount")) mat.SetFloat("_ChocoAmount", 0.0f);
                    mat.SetFloat("_WaveAmp", 0.058f);
                    mat.SetFloat("_WaveFreq", 0.21f);
                    mat.SetFloat("_WaveSpeed", 1.85f);
                    mat.SetFloat("_RippleScale", 0.072f);
                    mat.SetFloat("_RippleStrength", 0.34f);
                    mat.SetFloat("_FresnelPower", 4.0f);
                    mat.SetFloat("_FresnelStrength", 0.76f);
                    mat.SetFloat("_GlintPower", 108f);
                    mat.SetFloat("_GlintIntensity", 1.55f);
                    mat.SetFloat("_FoamStrength", 1.08f);
                }
                else // Candy Bay
                {
                    // Clear tropical patisserie lagoon: sunlit green-turquoise over warm golden sand -> deep coastal sapphire.
                    mat.SetColor("_ShallowColor", new Color(0.12f, 0.56f, 0.52f));
                    mat.SetColor("_DeepColor", new Color(0.03f, 0.16f, 0.34f));
                    mat.SetColor("_SkyTintColor", new Color(0.72f, 0.86f, 0.98f));
                    mat.SetColor("_FoamColor", new Color(0.96f, 0.98f, 0.99f));
                    mat.SetColor("_SunGlintColor", new Color(1.00f, 0.96f, 0.84f));
                    if (mat.HasProperty("_SeabedColor")) mat.SetColor("_SeabedColor", new Color(0.76f, 0.66f, 0.48f));
                    if (mat.HasProperty("_StormFactor")) mat.SetFloat("_StormFactor", 0.0f);
                    if (mat.HasProperty("_ChocoAmount")) mat.SetFloat("_ChocoAmount", 0.0f);
                    mat.SetFloat("_WaveAmp", 0.050f);
                    mat.SetFloat("_WaveFreq", 0.20f);
                    mat.SetFloat("_WaveSpeed", 1.60f);
                    mat.SetFloat("_RippleScale", 0.070f);
                    mat.SetFloat("_RippleStrength", 0.32f);
                    mat.SetFloat("_FresnelPower", 4.0f);
                    mat.SetFloat("_FresnelStrength", 0.74f);
                    mat.SetFloat("_GlintPower", 104f);
                    mat.SetFloat("_GlintIntensity", 1.45f);
                    mat.SetFloat("_FoamStrength", 1.05f);
                }

                WaterMaterials[key] = mat;
                return mat;
            }

            if (mat.HasProperty("_RealWater")) mat.SetFloat("_RealWater", 0.0f);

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
            Material glowMat    = PickGlowMat(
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
            _shore = null;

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
                half, def.WallHeight, isCandyWorld, sceneryMat, foamSpots, seed + 101, isChocoRapids);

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

            if (_shore != null) RealGround.Combine(shadowRoot.gameObject, _shore.Height);
            else StaticBatchingUtility.Combine(shadowRoot.gameObject);
            StaticBatchingUtility.Combine(detailRoot.gameObject);
            StaticBatchingUtility.Combine(glowRoot.gameObject);
            _shore = null;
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
                                     List<WaterFoamSpot> foamSpots, int seed, bool isChocoRapids = false)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
            {
                BuildWaterShoresReal(shadowRoot, centers, rights, lineL, lineR, zoneL, zoneR,
                    half, wallHeight, isCandy, sceneryMat, foamSpots, seed, isChocoRapids);
                return;
            }

            int n = centers.Count;
            bool realBake = SceneryMeshBuilder.BakeSurfaces;
            var shoreBuilder = new SceneryMeshBuilder();
            var wallBuilder  = new SceneryMeshBuilder();

            // Palette for Candy shores vs Temperate Thunder Bay coast.
            Color wetShore   = isCandy
                ? (isChocoRapids && realBake ? new Color(0.28f, 0.16f, 0.09f) : new Color(0.76f, 0.56f, 0.36f))
                : new Color(0.18f, 0.22f, 0.24f);
            Color beachMid   = isCandy
                ? (isChocoRapids && realBake ? new Color(0.68f, 0.46f, 0.26f) : new Color(0.96f, 0.86f, 0.68f))
                : new Color(0.42f, 0.44f, 0.45f);
            Color bankCrest  = isCandy ? new Color(0.98f, 0.78f, 0.85f) : new Color(0.32f, 0.52f, 0.26f);
            Color bankAlt    = isCandy ? new Color(0.76f, 0.94f, 0.85f) : new Color(0.42f, 0.60f, 0.30f);
            Color bankOuter  = isCandy ? new Color(0.90f, 0.76f, 0.56f) : new Color(0.28f, 0.32f, 0.34f);

            Color deckDark   = isCandy ? new Color(0.34f, 0.17f, 0.08f) : new Color(0.22f, 0.20f, 0.18f);
            Color deckMid    = isCandy ? new Color(0.88f, 0.66f, 0.35f) : new Color(0.48f, 0.40f, 0.30f);
            Color deckTop    = isCandy ? new Color(0.96f, 0.82f, 0.52f) : new Color(0.62f, 0.54f, 0.42f);
            Color postA      = isCandy ? new Color(0.95f, 0.24f, 0.42f) : new Color(0.78f, 0.22f, 0.18f);
            Color postB      = new Color(0.96f, 0.96f, 0.94f);
            Color boomA      = isCandy ? new Color(0.96f, 0.34f, 0.52f) : new Color(0.94f, 0.48f, 0.14f);
            Color stoneQuay  = new Color(0.46f, 0.48f, 0.48f);
            Color stoneWet   = new Color(0.20f, 0.23f, 0.24f);
            Color quayDeck   = new Color(0.44f, 0.45f, 0.46f);
            Color ironRing   = new Color(0.26f, 0.24f, 0.22f);
            Color rustCol    = new Color(0.46f, 0.30f, 0.20f);
            Color ropeHemp   = new Color(0.76f, 0.68f, 0.52f);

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
                        // ---- Wafer Boardwalk (Candy) or Coursed Stone Harbour Seawall (Thunder Bay) ----
                        float deckH = Mathf.Min(wallHeight * 0.65f, 1.85f);
                        float deckW = 4.6f;

                        Vector3 bCenter = midPt + midOut * (deckW * 0.5f + 0.20f);
                        if (realBake)
                        {
                            if (isCandy)
                            {
                                // Wet chocolate base plinth + Biscuit seawall face + Wafer plank boardwalk deck!
                                WaterSkyMeshes.SetSurf(wallBuilder, RealLook.Chocolate, 0.64f, false, 0.44f);
                                wallBuilder.AddStoneBlock(new Vector3(bCenter.x, midPt.y - 1.40f, bCenter.z), fwd,
                                    deckW * 0.5f, 1.65f, segLen * 0.52f, 0.99f, deckDark, deckDark, deckDark);
                                WaterSkyMeshes.SetSurf(wallBuilder, RealLook.Biscuit, 0.60f, false, 0.16f);
                                wallBuilder.AddStoneBlock(new Vector3(bCenter.x, midPt.y + 0.20f, bCenter.z), fwd,
                                    deckW * 0.5f, deckH - 0.35f, segLen * 0.52f, 0.98f, deckMid, deckMid, deckDark);
                                WaterSkyMeshes.SetSurf(wallBuilder, RealLook.Wafer, 0.60f, false, 0.06f);
                                wallBuilder.AddStoneBlock(new Vector3(bCenter.x, midPt.y + deckH - 0.18f, bCenter.z), fwd,
                                    deckW * 0.52f, 0.20f, segLen * 0.50f, 0.99f, deckMid, deckTop, deckDark);

                                // Braided sagging Linen rope between HardCandy/Icing railing posts.
                                Vector3 r0 = p0 + out0 * 0.34f + Vector3.up * (deckH + 0.84f);
                                Vector3 r1 = p1 + out1 * 0.34f + Vector3.up * (deckH + 0.84f);
                                WaterSkyMeshes.SetSurf(wallBuilder, RealLook.Linen, 0.50f, false, 0.12f);
                                WaterSkyMeshes.AddCatenaryRope(wallBuilder, r0, r1, 0.14f, 0.055f, 3, Palette.Darker(ropeHemp, 0.24f), ropeHemp);

                                if ((i % 2) == 0)
                                {
                                    Vector3 postBase = p0 + out0 * 0.34f;
                                    bool redPost = ((i / 2) & 1) == 0;
                                    WaterSkyMeshes.SetSurf(wallBuilder, RealLook.Chocolate, 0.64f, false, 0.42f);
                                    WaterSkyMeshes.AddWrappedCylinder(wallBuilder, postBase - Vector3.up * 0.8f, postBase + Vector3.up * (deckH * 0.6f), 0.17f, 0.15f, 6, deckDark, deckMid, false, false);
                                    WaterSkyMeshes.SetSurf(wallBuilder, redPost ? RealLook.HardCandy : RealLook.Icing, redPost ? 0.34f : 0.54f, false, 0.08f);
                                    Color rCol = redPost ? postA : postB;
                                    WaterSkyMeshes.AddWrappedCylinder(wallBuilder, postBase + Vector3.up * (deckH * 0.58f), postBase + Vector3.up * (deckH + 1.05f), 0.15f, 0.135f, 6, Palette.Darker(rCol, 0.20f), rCol, true, false);
                                }
                            }
                            else
                            {
                                // Thunder Bay Harbour Seawall: wet StoneBlock base -> dry coursed StoneBlock face -> overhanging coping -> Asphalt quay deck + iron mooring rings + timber fenders + cast-iron bollards & sagging hemp ropes!
                                WaterSkyMeshes.SetSurf(wallBuilder, RealLook.StoneBlock, 0.66f, false, 0.48f);
                                wallBuilder.AddStoneBlock(new Vector3(bCenter.x, midPt.y - 1.40f, bCenter.z), fwd,
                                    deckW * 0.5f, 1.75f, segLen * 0.52f, 0.99f, stoneWet, stoneWet, stoneWet);
                                WaterSkyMeshes.SetSurf(wallBuilder, RealLook.StoneBlock, 0.62f, false, 0.16f);
                                wallBuilder.AddStoneBlock(new Vector3(bCenter.x, midPt.y + 0.32f, bCenter.z), fwd,
                                    deckW * 0.5f, deckH - 0.52f, segLen * 0.52f, 0.98f, stoneQuay, stoneQuay, stoneWet);
                                // Projecting stone coping kerb along the water edge & weathered Asphalt quay surface.
                                WaterSkyMeshes.SetSurf(wallBuilder, RealLook.StoneBlock, 0.58f, false, 0.08f);
                                Vector3 copeC = midPt + midOut * 0.56f;
                                wallBuilder.AddStoneBlock(new Vector3(copeC.x, midPt.y + deckH - 0.22f, copeC.z), fwd,
                                    0.40f, 0.26f, segLen * 0.49f, 0.97f, stoneQuay, Palette.Lighter(stoneQuay, 0.10f), stoneWet);
                                WaterSkyMeshes.SetSurf(wallBuilder, RealLook.Asphalt, 0.62f, false, 0.10f);
                                Vector3 deckC = midPt + midOut * (deckW * 0.5f + 0.62f);
                                wallBuilder.AddStoneBlock(new Vector3(deckC.x, midPt.y + deckH - 0.18f, deckC.z), fwd,
                                    deckW * 0.42f, 0.20f, segLen * 0.52f, 0.99f, quayDeck, quayDeck, stoneWet);

                                // Vertical weathered timber fender piling & recessed iron mooring ring mounted onto seawall face!
                                if ((i % 3) == 0)
                                {
                                    Vector3 fBase = midPt + midOut * 0.14f;
                                    WaterSkyMeshes.SetSurf(wallBuilder, RealLook.Planks, 0.64f, false, 0.36f);
                                    WaterSkyMeshes.AddWrappedCylinder(wallBuilder, fBase - Vector3.up * 0.95f, fBase + Vector3.up * (deckH - 0.05f), 0.15f, 0.14f, 6, deckDark, deckMid, true, false);
                                }
                                if ((i % 4) == 1)
                                {
                                    // Recessed RustMetal iron mooring ring + plate on channel-facing side of the seawall!
                                    Vector3 ringPos = midPt + midOut * 0.16f + Vector3.up * (deckH * 0.62f);
                                    WaterSkyMeshes.SetSurf(wallBuilder, RealLook.RustMetal, 0.60f, false, 0.24f);
                                    GreenWorldMeshes.AddAxisBox(wallBuilder, ringPos.x - 0.14f, ringPos.x + 0.14f, ringPos.y - 0.14f, ringPos.y + 0.14f,
                                        ringPos.z - 0.14f, ringPos.z + 0.14f, ironRing, rustCol, ironRing);
                                    GreenWorldMeshes.AddOrientedBeam(wallBuilder, ringPos - fwd * 0.16f - Vector3.up * 0.14f, ringPos + fwd * 0.16f - Vector3.up * 0.14f,
                                        0.045f, 0.045f, ironRing, rustCol, Vector3.up);
                                }

                                // Cast-iron harbour bollards along coping + sagging hemp safety rope!
                                Vector3 r0 = p0 + out0 * 0.44f + Vector3.up * (deckH + 0.72f);
                                Vector3 r1 = p1 + out1 * 0.44f + Vector3.up * (deckH + 0.72f);
                                WaterSkyMeshes.SetSurf(wallBuilder, RealLook.Linen, 0.64f, false, 0.14f);
                                WaterSkyMeshes.AddCatenaryRope(wallBuilder, r0, r1, 0.18f, 0.048f, 3, Palette.Darker(ropeHemp, 0.25f), ropeHemp);

                                if ((i % 2) == 0)
                                {
                                    Vector3 bollBase = p0 + out0 * 0.44f + Vector3.up * (deckH - 0.02f);
                                    WaterSkyMeshes.SetSurf(wallBuilder, RealLook.RustMetal, 0.56f, false, 0.18f);
                                    WaterSkyMeshes.AddWrappedCylinder(wallBuilder, bollBase, bollBase + Vector3.up * 0.84f, 0.16f, 0.13f, 7, ironRing, rustCol, false, false);
                                    WaterSkyMeshes.AddWrappedCylinder(wallBuilder, bollBase + Vector3.up * 0.82f, bollBase + Vector3.up * 0.94f, 0.19f, 0.17f, 7, ironRing, rustCol, true, true);
                                }
                            }
                        }
                        else
                        {
                            // Classic/non-real boardwalk & harbour wall (100% unchanged).
                            wallBuilder.AddStoneBlock(new Vector3(bCenter.x, midPt.y - 1.4f, bCenter.z), fwd,
                                deckW * 0.5f, deckH + 1.4f, segLen * 0.52f, 0.98f, deckMid, deckTop, deckDark);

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
                        }

                        // Gently sloping coastal embankment behind the boardwalk so it meets land cleanly!
                        AddShoreSlopeSlice(shoreBuilder, p0 + out0 * (deckW + 0.1f), p1 + out1 * (deckW + 0.1f),
                            out0, out1, midPt.y + deckH * 0.72f, isCandy ? 16f : 18f, isCandy ? 2.4f : 4.2f,
                            wetShore, beachMid, ((i / 18) & 1) == 0 ? bankCrest : bankAlt, bankOuter,
                            i, seed + side * 71, isCandy, isChocoRapids);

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
                            wetShore, beachMid, crestCol, bankOuter, isCandy, isChocoRapids);

                        if ((i % 5) == 0)
                        {
                            Vector3 fs = midPt + midOut * (shoreReach * 0.45f);
                            foamSpots.Add(new WaterFoamSpot(fs.x, fs.z, shoreReach * 0.52f, shoreReach * 0.85f));
                        }
                    }
                    else
                    {
                        // ---- Open Bay Cove: floating marker boom along the Wall collider line! ----
                        Vector3 bm0 = p0 + out0 * 0.35f + Vector3.up * 0.26f;
                        Vector3 bm1 = p1 + out1 * 0.35f + Vector3.up * 0.26f;
                        Color bmCol = (i & 1) == 0 ? boomA : postB;
                        if (realBake)
                        {
                            // Segmented float barrel + linking braided cable so booms read as real maritime/candy floats!
                            Vector3 fStart = Vector3.Lerp(bm0, bm1, 0.14f);
                            Vector3 fEnd   = Vector3.Lerp(bm0, bm1, 0.86f);
                            WaterSkyMeshes.SetSurf(wallBuilder, isCandy ? ((i & 1) == 0 ? RealLook.HardCandy : RealLook.Icing) : RealLook.RustMetal,
                                isCandy ? ((i & 1) == 0 ? 0.34f : 0.54f) : 0.24f, false, 0.18f);
                            WaterSkyMeshes.AddWrappedCylinder(wallBuilder, fStart, fEnd, 0.24f, 0.24f, 7, Palette.Darker(bmCol, 0.24f), bmCol, true, true, 0.03f, seed + i * 7);
                            WaterSkyMeshes.SetSurf(wallBuilder, RealLook.Linen, 0.60f, false, 0.22f);
                            GreenWorldMeshes.AddOrientedBeam(wallBuilder, bm0, bm1, 0.055f, 0.055f, ironRing, ropeHemp, Vector3.up);
                        }
                        else
                        {
                            GreenWorldMeshes.AddOrientedBeam(wallBuilder, bm0, bm1, 0.24f, 0.22f,
                                Palette.Darker(bmCol, 0.26f), bmCol, Vector3.up);
                        }
                    }
                }
            }

            BiomePlaceUtil.PlaceSceneryMesh("WaterShoreTerrain", shadowRoot, shoreBuilder.ToMesh("WaterShoreTerrain"),
                sceneryMat, Vector3.zero, Quaternion.identity, Vector3.one, castShadows: true);
            BiomePlaceUtil.PlaceSceneryMesh("WaterBoardwalkAndBooms", shadowRoot, wallBuilder.ToMesh("WaterBoardwalkAndBooms"),
                sceneryMat, Vector3.zero, Quaternion.identity, Vector3.one, castShadows: true);
        }

        /// <summary>
        /// The shore of the real look as it is drawn. The simple look has one flat beach, so everything there has a fixed
        /// height; the real beach rises and falls, and whatever stands on it asks here for its height.
        /// </summary>
        sealed class ShoreGround
        {
            const float Cell = 3f;
            const float BedDepth = 1.4f; // where nothing is drawn, feet end this far under the water

            readonly List<Vector3> _pts = new List<Vector3>(48000);
            readonly Dictionary<long, List<int>> _cells = new Dictionary<long, List<int>>(8192);
            readonly List<Vector2> _stood = new List<Vector2>(128);
            readonly List<Vector3> _centers;
            readonly float _half;
            readonly float _minY = float.MaxValue;

            public ShoreGround(List<Vector3> centers, float half)
            {
                _centers = centers;
                _half = half;
                for (int i = 0; i < centers.Count; i++) _minY = Mathf.Min(_minY, centers[i].y);
            }

            static long Key(int cx, int cz) { return ((long)cx << 32) ^ (uint)cz; }

            public void AddTriangle(Vector3 a, Vector3 b, Vector3 c)
            {
                int first = _pts.Count;
                _pts.Add(a);
                _pts.Add(b);
                _pts.Add(c);
                int x0 = Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)) / Cell);
                int x1 = Mathf.FloorToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x)) / Cell);
                int z0 = Mathf.FloorToInt(Mathf.Min(a.z, Mathf.Min(b.z, c.z)) / Cell);
                int z1 = Mathf.FloorToInt(Mathf.Max(a.z, Mathf.Max(b.z, c.z)) / Cell);
                for (int cx = x0; cx <= x1; cx++)
                {
                    for (int cz = z0; cz <= z1; cz++)
                    {
                        List<int> list;
                        long key = Key(cx, cz);
                        if (!_cells.TryGetValue(key, out list)) _cells[key] = list = new List<int>(8);
                        list.Add(first);
                    }
                }
            }

            /// <summary>Lets things stand on an islet or a headland too.</summary>
            public void AddMesh(Mesh mesh, Vector3 pos, Quaternion rot, Vector3 scale)
            {
                Vector3[] v = mesh.vertices;
                int[] t = mesh.GetTriangles(0);
                for (int i = 0; i < v.Length; i++) v[i] = pos + rot * Vector3.Scale(v[i], scale);
                for (int i = 0; i + 2 < t.Length; i += 3) AddTriangle(v[t[i]], v[t[i + 1]], v[t[i + 2]]);
            }

            public float Water(float x, float z)
            {
                float d;
                return WaterSkyMeshes.SampleWaterHeight(_centers, _half, _minY, x, z, out d);
            }

            /// <summary>Height of the drawn ground, or of the hidden sea bed where there is none.</summary>
            public float Height(float x, float z)
            {
                float best = float.MinValue;
                List<int> list;
                if (_cells.TryGetValue(Key(Mathf.FloorToInt(x / Cell), Mathf.FloorToInt(z / Cell)), out list))
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        Vector3 a = _pts[list[i]], b = _pts[list[i] + 1], c = _pts[list[i] + 2];
                        float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
                        if (Mathf.Abs(d) < 1e-6f) continue;
                        float u = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d;
                        float v = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d;
                        if (u < -0.001f || v < -0.001f || u + v > 1.001f) continue;
                        best = Mathf.Max(best, a.y * u + b.y * v + c.y * (1f - u - v));
                    }
                }
                return best > _minY - 0.5f ? best : Mathf.Max(best, Water(x, z) - BedDepth);
            }

            /// <summary>
            /// Puts something on dry ground. Where the beach is narrower than in the simple look the spot can be in the sea;
            /// then it moves in towards the channel. False when there is no dry place on that way. Wide things also ask
            /// for firm ground as far as they reach.
            /// </summary>
            public bool Stand(ref Vector3 p, Vector3 outDir, float room, float dry, float space, float sink, float reach = 0f)
            {
                for (float back = 0f; back <= Mathf.Max(0f, room); back += 0.8f)
                {
                    float x = p.x - outDir.x * back, z = p.z - outDir.z * back;
                    float y = Height(x, z), sea = Water(x, z);
                    if (y < sea + dry) continue;
                    if (back > 0f && Taken(x, z, space)) continue;
                    if (reach > 0f && !Firm(x, z, y, sea, reach)) continue;
                    _stood.Add(new Vector2(x, z));
                    p = new Vector3(x, y - sink, z);
                    return true;
                }
                return false;
            }

            /// <summary>Is there dry and fairly level ground all around? A sun lounger may not hang over the water's edge.</summary>
            bool Firm(float x, float z, float y, float sea, float reach)
            {
                for (int d = 0; d < 8; d++)
                {
                    float a = d * Mathf.PI * 0.25f;
                    float around = Height(x + Mathf.Cos(a) * reach, z + Mathf.Sin(a) * reach);
                    if (around < sea + 0.05f || Mathf.Abs(around - y) > 0.55f * reach) return false;
                }
                return true;
            }

            bool Taken(float x, float z, float space)
            {
                for (int i = 0; i < _stood.Count; i++)
                    if ((_stood[i] - new Vector2(x, z)).sqrMagnitude < space * space) return true;
                return false;
            }

            /// <summary>Big rocks may stand in the shallow water, but never above the ground.</summary>
            public float RockFoot(Vector3 p, float sink)
            {
                return Mathf.Max(Height(p.x, p.z), Water(p.x, p.z) - 0.35f) - sink;
            }

            /// <summary>Floor height of a house: its front steps meet the ground, its middle is not buried.</summary>
            public float ForHouse(Vector3 p, Quaternion rot, float stepAt, float stepDrop, float bury)
            {
                Vector3 s = p + rot * new Vector3(0f, 0f, stepAt);
                float front = Mathf.Max(Height(s.x, s.z), Water(s.x, s.z));
                return Mathf.Max(front - stepDrop, Height(p.x, p.z) - bury);
            }
        }

        static ShoreGround _shore; // only while a water level of the real look is being built

        static void BuildWaterShoresReal(Transform shadowRoot, List<Vector3> centers, List<Vector3> rights,
                                         Vector3[] lineL, Vector3[] lineR, int[] zoneL, int[] zoneR,
                                         float half, float wallHeight, bool isCandy, Material sceneryMat,
                                         List<WaterFoamSpot> foamSpots, int seed, bool isChocoRapids)
        {
            int n = centers.Count;
            const int cols = 9; // 9 shared cross-section points (8 textured smooth-normal bands) across each shore
            _shore = new ShoreGround(centers, half);
            var shoreBuilder = new SceneryMeshBuilder();
            var wallBuilder  = new SceneryMeshBuilder();

            // Rich, grounded real-world palettes per level family.
            Color wetDark     = isCandy
                ? (isChocoRapids ? new Color(0.24f, 0.13f, 0.07f) : new Color(0.54f, 0.41f, 0.27f))
                : new Color(0.14f, 0.17f, 0.18f);
            Color wetTop      = isCandy
                ? (isChocoRapids ? new Color(0.42f, 0.25f, 0.14f) : new Color(0.76f, 0.63f, 0.44f))
                : new Color(0.26f, 0.29f, 0.29f);
            Color midBand     = isCandy
                ? (isChocoRapids ? new Color(0.70f, 0.50f, 0.30f) : new Color(0.95f, 0.87f, 0.70f))
                : new Color(0.35f, 0.41f, 0.34f);
            Color upperSlope  = isCandy
                ? (isChocoRapids ? new Color(0.84f, 0.68f, 0.48f) : new Color(0.97f, 0.91f, 0.80f))
                : new Color(0.32f, 0.48f, 0.27f);
            Color bankCrest   = isCandy ? new Color(0.98f, 0.84f, 0.89f) : new Color(0.31f, 0.50f, 0.25f);
            Color bankAlt     = isCandy ? new Color(0.84f, 0.95f, 0.90f) : new Color(0.41f, 0.57f, 0.29f);
            Color bankOuter   = isCandy
                ? (isChocoRapids ? new Color(0.62f, 0.42f, 0.24f) : new Color(0.86f, 0.74f, 0.55f))
                : new Color(0.26f, 0.30f, 0.30f);

            Color deckDark    = isCandy ? new Color(0.34f, 0.17f, 0.08f) : new Color(0.22f, 0.20f, 0.18f);
            Color deckMid     = isCandy ? new Color(0.88f, 0.66f, 0.35f) : new Color(0.48f, 0.40f, 0.30f);
            Color deckTop     = isCandy ? new Color(0.96f, 0.82f, 0.52f) : new Color(0.62f, 0.54f, 0.42f);
            Color postA       = isCandy ? new Color(0.95f, 0.24f, 0.42f) : new Color(0.78f, 0.22f, 0.18f);
            Color postB       = new Color(0.96f, 0.96f, 0.94f);
            Color boomA       = isCandy ? new Color(0.96f, 0.34f, 0.52f) : new Color(0.94f, 0.48f, 0.14f);
            Color stoneQuay   = new Color(0.46f, 0.48f, 0.48f);
            Color stoneWet    = new Color(0.20f, 0.23f, 0.24f);
            Color quayDeck    = new Color(0.44f, 0.45f, 0.46f);
            Color ironRing    = new Color(0.26f, 0.24f, 0.22f);
            Color rustCol     = new Color(0.46f, 0.30f, 0.20f);
            Color ropeHemp    = new Color(0.76f, 0.68f, 0.52f);

            float deckH = Mathf.Min(wallHeight * 0.65f, 1.85f);
            float deckW = 4.6f;

            var outDirs      = new Vector3[n];
            var clampedReach = new float[n];
            var reach        = new float[n];
            var jitter       = new float[n];
            var rawCrest     = new float[n];
            var crest        = new float[n];
            var crestCol     = new Color[n];
            var dCove        = new int[n];
            var bankTaper    = new float[n];
            var quayWeight   = new float[n];
            var gridP        = new Vector3[n * cols];
            var gridN        = new Vector3[n * cols];

            for (int side = 0; side < 2; side++)
            {
                Vector3[] line = side == 0 ? lineL : lineR;
                int[] zones    = side == 0 ? zoneL : zoneR;
                int sideSign   = side == 0 ? -1 : 1;

                // 1. Precompute per-waypoint outward directions, road-clamped reach, zone transitions, jitter & colour.
                for (int i = 0; i < n; i++)
                {
                    int iPrev = (i - 1 + n) % n;
                    outDirs[i] = BiomePlaceUtil.OutwardDir(line[i], centers[i], rights[i], sideSign);

                    bool touchesQuay = zones[i] == 1 || zones[iPrev] == 1;
                    quayWeight[i] = touchesQuay ? 1f : 0f;

                    bool touchesCove = zones[i] == 2 || zones[iPrev] == 2;
                    dCove[i] = touchesCove ? 0 : 4;

                    float desiredReach = touchesQuay
                        ? (deckW + (isCandy ? 16.5f : 18.5f) + 3.5f * Mathf.Sin(i * 0.14f + side * 1.9f))
                        : (isCandy
                            ? (20.0f + 9.0f * Mathf.Sin(i * 0.16f + side * 2.1f))
                            : (22.0f + 11.0f * Mathf.Sin(i * 0.14f + side * 1.7f)));

                    // Clamp smoothly per waypoint against other road bends without abrupt stair-steps.
                    float safeR = 5.5f;
                    const int probeSteps = 10;
                    for (int s = 0; s <= probeSteps; s++)
                    {
                        float testR = Mathf.Lerp(desiredReach, 5.5f, s / (float)probeSteps);
                        Vector3 tipPt = line[i] + outDirs[i] * testR;
                        Vector3 midCheck = line[i] + outDirs[i] * (testR * 0.55f);
                        if (TrackDecorator.ClearOfRoad(centers, tipPt, half + 4.5f)
                            && TrackDecorator.ClearOfRoad(centers, midCheck, half + 3.8f))
                        {
                            safeR = testR;
                            break;
                        }
                    }
                    clampedReach[i] = safeR;

                    jitter[i] = 0.84f + 0.32f * SceneryNoise.Fbm2D(
                        line[i].x * 0.045f + side * 17.3f, line[i].z * 0.045f, 3, seed + 13);

                    float baseCrest = isCandy
                        ? (2.2f + 1.25f * Mathf.Sin(i * 0.21f + side))
                        : (3.6f + 2.20f * Mathf.Sin(i * 0.19f + side));
                    rawCrest[i] = baseCrest * jitter[i];

                    float colWave = 0.5f + 0.5f * Mathf.Sin(i * 0.09f + side * 2.1f
                        + SceneryNoise.Fbm2D(line[i].x * 0.025f, line[i].z * 0.025f, 2, seed + 29) * 1.8f);
                    crestCol[i] = Color.Lerp(bankCrest, bankAlt, colWave);
                }

                // Propagate shortest waypoint distance to any open cove (0..4) around the closed loop.
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int i = 0; i < n; i++)
                        dCove[i] = Mathf.Min(dCove[i], dCove[(i - 1 + n) % n] + 1);
                    for (int i = n - 1; i >= 0; i--)
                        dCove[i] = Mathf.Min(dCove[i], dCove[(i + 1) % n] + 1);
                }

                // Smooth reach over +-4 waypoints, never exceeding clampedReach of waypoint or its two neighbours.
                // Smooth crest over +-2 waypoints and compute 3-waypoint underwater end taper into coves.
                for (int i = 0; i < n; i++)
                {
                    float sumR = 0f;
                    float sumW = 0f;
                    for (int k = -4; k <= 4; k++)
                    {
                        float w = 5f - Mathf.Abs(k);
                        sumR += clampedReach[(i + k + n) % n] * w;
                        sumW += w;
                    }
                    float maxNeighborSafe = Mathf.Min(clampedReach[i],
                        Mathf.Min(clampedReach[(i - 1 + n) % n], clampedReach[(i + 1) % n]));
                    reach[i] = Mathf.Max(5.5f, Mathf.Min(sumR / sumW, maxNeighborSafe));

                    float sumC = 0f;
                    float sumCW = 0f;
                    for (int k = -2; k <= 2; k++)
                    {
                        float w = 3f - Mathf.Abs(k);
                        sumC += rawCrest[(i + k + n) % n] * w;
                        sumCW += w;
                    }
                    crest[i] = sumC / sumCW;

                    int dc = dCove[i];
                    if (dc <= 0) bankTaper[i] = 0.00f;
                    else if (dc == 1) bankTaper[i] = 0.26f;
                    else if (dc == 2) bankTaper[i] = 0.62f;
                    else if (dc == 3) bankTaper[i] = 0.88f;
                    else bankTaper[i] = 1.00f;
                }

                // 2. Build shared 9-point cross-section vertex grid P(i, c) displaced by world-position noise.
                for (int i = 0; i < n; i++)
                {
                    Vector3 pBase = line[i];
                    Vector3 outD  = outDirs[i];
                    float wy      = pBase.y;
                    float r       = reach[i];
                    float hC      = crest[i];
                    float taper   = bankTaper[i];
                    float qw      = quayWeight[i];

                    float qBack = Mathf.Min(deckW - 0.30f, r * 0.52f);
                    float qSpan = Mathf.Max(2.2f, r - qBack);

                    for (int c = 0; c < cols; c++)
                    {
                        float dBeach, dyBeach;
                        float dQuay, dyQuay;
                        switch (c)
                        {
                            case 0:
                                dBeach = 0.08f;                      dyBeach = -1.65f;
                                dQuay  = qBack * 0.55f;              dyQuay  = -1.55f;
                                break;
                            case 1:
                                dBeach = Mathf.Min(1.05f, r * 0.12f); dyBeach = -0.10f;
                                dQuay  = qBack * 0.82f;               dyQuay  = deckH * 0.45f;
                                break;
                            case 2:
                                dBeach = Mathf.Min(2.35f, r * 0.22f); dyBeach = Mathf.Max(0.32f, hC * 0.22f);
                                dQuay  = qBack;                       dyQuay  = deckH * 0.88f;
                                break;
                            case 3:
                                dBeach = Mathf.Min(4.10f, r * 0.34f); dyBeach = hC * 0.54f;
                                dQuay  = qBack + qSpan * 0.14f;       dyQuay  = deckH * 0.94f + hC * 0.30f;
                                break;
                            case 4:
                                dBeach = r * 0.48f;                   dyBeach = hC * 0.86f;
                                dQuay  = qBack + qSpan * 0.32f;       dyQuay  = deckH * 0.84f + hC * 0.70f;
                                break;
                            case 5:
                                dBeach = r * 0.62f;                   dyBeach = hC * 1.00f;
                                dQuay  = qBack + qSpan * 0.52f;       dyQuay  = deckH * 0.72f + hC * 1.00f;
                                break;
                            case 6:
                                dBeach = r * 0.76f;                   dyBeach = hC * 0.82f;
                                dQuay  = qBack + qSpan * 0.70f;       dyQuay  = deckH * 0.52f + hC * 0.78f;
                                break;
                            case 7:
                                dBeach = r * 0.89f;                   dyBeach = hC * 0.32f;
                                dQuay  = qBack + qSpan * 0.86f;       dyQuay  = hC * 0.28f;
                                break;
                            default:
                                dBeach = r;                           dyBeach = -3.10f;
                                dQuay  = r;                           dyQuay  = -3.10f;
                                break;
                        }

                        float dVal  = Mathf.Lerp(dBeach, dQuay, qw);
                        float dyVal = Mathf.Lerp(dyBeach, dyQuay, qw);

                        // Smoothly submerge approaching open coves over 3 waypoints (zero open end walls).
                        if (c == 0 || c == cols - 1)
                            dyVal = Mathf.Min(dyVal, -1.65f);
                        else
                            dyVal = Mathf.Lerp(-1.75f, dyVal, taper);

                        // Organic world-position noise displacement (0.1 to 0.5 m) breaks any straight waterline!
                        Vector3 nomPt = pBase + outD * dVal;
                        float nLat = (SceneryNoise.Fbm2D(nomPt.x * 0.13f, nomPt.z * 0.13f, 3, seed + 311) - 0.5f) * 2f;
                        float nY   = (SceneryNoise.Fbm2D(nomPt.x * 0.17f + 37.1f, nomPt.z * 0.17f - 23.4f, 3, seed + 523) - 0.5f) * 2f;

                        bool lockBehindQuay = qw > 0.5f && c <= 2;
                        float dOff = 0f;
                        float yOff = 0f;
                        if (!lockBehindQuay && c > 0)
                        {
                            if (c == 1)
                            {
                                // Waterline meanders strictly outside the channel wall collider line!
                                dOff = (0.28f + nLat * 0.44f) * taper;
                                yOff = nY * (isCandy ? 0.16f : 0.24f) * taper;
                            }
                            else if (c < cols - 1)
                            {
                                dOff = nLat * (isCandy ? 0.36f : 0.46f) * taper;
                                yOff = nY * (isCandy ? 0.22f : 0.38f) * taper;
                                // Subtle wind-sculpted dry sand ripples on Candy/Sugar beaches!
                                if (isCandy && !isChocoRapids && qw < 0.5f && (c == 2 || c == 3))
                                    yOff += 0.052f * Mathf.Sin(dVal * 4.8f + nLat * 2.6f) * taper;
                            }
                            else
                            {
                                dOff = Mathf.Min(0f, nLat * 0.30f);
                            }
                        }

                        float dFinal = Mathf.Clamp(dVal + dOff, 0.06f, r);
                        Vector3 finalPt = pBase + outD * dFinal;
                        finalPt.y = wy + dyVal + yOff;
                        gridP[i * cols + c] = finalPt;
                        gridN[i * cols + c] = Vector3.zero;
                    }
                }

                // 3. Accumulate area-weighted smooth normals across all active continuous shore slices.
                for (int i = 0; i < n; i++)
                {
                    if (zones[i] == 2) continue;
                    int iNext = (i + 1) % n;
                    Vector3 seg = line[iNext] - line[i];
                    if (seg.x * seg.x + seg.z * seg.z < 0.0625f) continue;

                    for (int c = 0; c < cols - 1; c++)
                    {
                        int idx00 = i * cols + c;
                        int idx10 = iNext * cols + c;
                        int idx11 = iNext * cols + c + 1;
                        int idx01 = i * cols + c + 1;

                        int q0, q1, q2, q3;
                        if (side == 1)
                        {
                            q0 = idx00; q1 = idx10; q2 = idx11; q3 = idx01;
                        }
                        else
                        {
                            q0 = idx00; q1 = idx01; q2 = idx11; q3 = idx10;
                        }

                        _shore.AddTriangle(gridP[q0], gridP[q1], gridP[q2]);
                        _shore.AddTriangle(gridP[q0], gridP[q2], gridP[q3]);

                        Vector3 nA = Vector3.Cross(gridP[q1] - gridP[q0], gridP[q2] - gridP[q0]);
                        Vector3 nB = Vector3.Cross(gridP[q2] - gridP[q0], gridP[q3] - gridP[q0]);
                        gridN[q0] += nA + nB;
                        gridN[q1] += nA;
                        gridN[q2] += nA + nB;
                        gridN[q3] += nB;
                    }
                }

                for (int i = 0; i < n; i++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        int idx = i * cols + c;
                        Vector3 nn = gridN[idx];
                        nn = nn.sqrMagnitude > 1e-8f ? nn.normalized : Vector3.up;
                        if (isCandy && c >= 1 && c <= 6)
                            nn = Vector3.Lerp(nn, Vector3.up, 0.12f).normalized;
                        gridN[idx] = nn;
                    }
                }

                // 4. Emit seamless smooth-normal photo-textured shore bands!
                for (int i = 0; i < n; i++)
                {
                    int iNext = (i + 1) % n;
                    Vector3 p0 = line[i];
                    Vector3 p1 = line[iNext];
                    Vector3 seg = p1 - p0;
                    float segLen = new Vector2(seg.x, seg.z).magnitude;
                    if (segLen < 0.25f) continue;

                    Vector3 fwd = new Vector3(seg.x, 0f, seg.z) / segLen;
                    Vector3 out0 = outDirs[i];
                    Vector3 out1 = outDirs[iNext];
                    Vector3 midOut = (out0 + out1).normalized;
                    Vector3 midPt = (p0 + p1) * 0.5f;
                    int z0 = zones[i];

                    if (z0 != 2)
                    {
                        Color cr0 = crestCol[i];
                        Color cr1 = crestCol[iNext];

                        for (int c = 0; c < cols - 1; c++)
                        {
                            Color inner0, inner1, outer0, outer1;
                            if (isCandy)
                            {
                                switch (c)
                                {
                                    case 0: // Submerged wet dark sand / chocolate toe
                                        WaterSkyMeshes.SetSurf(shoreBuilder, isChocoRapids ? RealLook.Chocolate : RealLook.BeachSand, 0.66f, false, 0.56f);
                                        inner0 = wetDark; inner1 = wetDark; outer0 = wetDark; outer1 = wetDark;
                                        break;
                                    case 1: // Wet dark shoreline sand / glossy chocolate foot
                                        WaterSkyMeshes.SetSurf(shoreBuilder, isChocoRapids ? RealLook.Chocolate : RealLook.BeachSand, 0.64f, false, 0.44f);
                                        inner0 = wetDark; inner1 = wetDark; outer0 = wetTop; outer1 = wetTop;
                                        break;
                                    case 2: // Dry rippled sand / crisp biscuit crumb beach
                                        WaterSkyMeshes.SetSurf(shoreBuilder, isChocoRapids ? RealLook.Biscuit : RealLook.BeachSand, 0.62f, false, 0.14f);
                                        inner0 = wetTop; inner1 = wetTop; outer0 = midBand; outer1 = midBand;
                                        break;
                                    case 3: // Upper dry rippled sand / warm sponge transition
                                        WaterSkyMeshes.SetSurf(shoreBuilder, isChocoRapids ? RealLook.Sponge : RealLook.BeachSand, 0.58f, false, 0.08f);
                                        inner0 = midBand; inner1 = midBand; outer0 = upperSlope; outer1 = upperSlope;
                                        break;
                                    case 4: // Sugar-dusted crest slope
                                        WaterSkyMeshes.SetSurf(shoreBuilder, RealLook.Sugar, 0.46f, false, 0.03f);
                                        inner0 = upperSlope; inner1 = upperSlope; outer0 = cr0; outer1 = cr1;
                                        break;
                                    case 5: // Sugar / frosting plateau on top
                                        WaterSkyMeshes.SetSurf(shoreBuilder, RealLook.Sugar, 0.44f, false, 0.02f);
                                        inner0 = cr0; inner1 = cr1; outer0 = cr0; outer1 = cr1;
                                        break;
                                    case 6: // Outer biscuit/sponge shoulder
                                        WaterSkyMeshes.SetSurf(shoreBuilder, isChocoRapids ? RealLook.Biscuit : RealLook.Sponge, 0.58f, false, 0.16f);
                                        inner0 = cr0; inner1 = cr1; outer0 = bankOuter; outer1 = bankOuter;
                                        break;
                                    default: // Outer submerged sea plunge
                                        WaterSkyMeshes.SetSurf(shoreBuilder, isChocoRapids ? RealLook.Chocolate : RealLook.BeachSand, 0.64f, false, 0.44f);
                                        inner0 = bankOuter; inner1 = bankOuter; outer0 = wetDark; outer1 = wetDark;
                                        break;
                                }
                            }
                            else
                            {
                                // Thunder Bay: wet dark coastal rock -> mossy cliff rock -> moss & windswept grass above!
                                switch (c)
                                {
                                    case 0: // Submerged granite shelf
                                        WaterSkyMeshes.SetSurf(shoreBuilder, RealLook.MossyRock, 0.68f, false, 0.58f);
                                        inner0 = wetDark; inner1 = wetDark; outer0 = wetDark; outer1 = wetDark;
                                        break;
                                    case 1: // Wet dark coastal rock at waterline
                                        WaterSkyMeshes.SetSurf(shoreBuilder, RealLook.MossyRock, 0.68f, false, 0.48f);
                                        inner0 = wetDark; inner1 = wetDark; outer0 = wetTop; outer1 = wetTop;
                                        break;
                                    case 2: // Lower splash-zone mossy cliff rock
                                        WaterSkyMeshes.SetSurf(shoreBuilder, RealLook.MossCliff, 0.66f, false, 0.30f);
                                        inner0 = wetTop; inner1 = wetTop; outer0 = midBand; outer1 = midBand;
                                        break;
                                    case 3: // Mossy rock transitioning into coastal moss
                                        WaterSkyMeshes.SetSurf(shoreBuilder, RealLook.MossCliff, 0.64f, false, 0.18f);
                                        inner0 = midBand; inner1 = midBand; outer0 = upperSlope; outer1 = upperSlope;
                                        break;
                                    case 4: // Lush coastal moss & grass slope
                                        WaterSkyMeshes.SetSurf(shoreBuilder, RealLook.Grass, 0.62f, false, 0.08f);
                                        inner0 = upperSlope; inner1 = upperSlope; outer0 = cr0; outer1 = cr1;
                                        break;
                                    case 5: // Windswept headland grass top
                                        WaterSkyMeshes.SetSurf(shoreBuilder, RealLook.DryGrass, 0.60f, false, 0.05f);
                                        inner0 = cr0; inner1 = cr1; outer0 = cr0; outer1 = cr1;
                                        break;
                                    case 6: // Outer mossy granite cliff shoulder
                                        WaterSkyMeshes.SetSurf(shoreBuilder, RealLook.MossCliff, 0.64f, false, 0.22f);
                                        inner0 = cr0; inner1 = cr1; outer0 = bankOuter; outer1 = bankOuter;
                                        break;
                                    default: // Outer sea plunge
                                        WaterSkyMeshes.SetSurf(shoreBuilder, RealLook.MossyRock, 0.68f, false, 0.48f);
                                        inner0 = bankOuter; inner1 = bankOuter; outer0 = wetDark; outer1 = wetDark;
                                        break;
                                }
                            }

                            int idx00 = i * cols + c;
                            int idx10 = iNext * cols + c;
                            int idx11 = iNext * cols + c + 1;
                            int idx01 = i * cols + c + 1;

                            if (side == 1)
                            {
                                Vector3 v0 = gridP[idx00], v1 = gridP[idx10], v2 = gridP[idx11], v3 = gridP[idx01];
                                shoreBuilder.AddSmoothQuadWithUV(v0, v1, v2, v3,
                                    gridN[idx00], gridN[idx10], gridN[idx11], gridN[idx01],
                                    inner0, inner1, outer1, outer0,
                                    new Vector2(v0.x, v0.z), new Vector2(v1.x, v1.z),
                                    new Vector2(v2.x, v2.z), new Vector2(v3.x, v3.z));
                            }
                            else
                            {
                                Vector3 v0 = gridP[idx00], v1 = gridP[idx01], v2 = gridP[idx11], v3 = gridP[idx10];
                                shoreBuilder.AddSmoothQuadWithUV(v0, v1, v2, v3,
                                    gridN[idx00], gridN[idx01], gridN[idx11], gridN[idx10],
                                    inner0, outer0, outer1, inner1,
                                    new Vector2(v0.x, v0.z), new Vector2(v1.x, v1.z),
                                    new Vector2(v2.x, v2.z), new Vector2(v3.x, v3.z));
                            }
                        }

                        if ((i % 5) == 0)
                        {
                            Vector3 fs = midPt + midOut * (z0 == 1 ? 10f : reach[i] * 0.45f);
                            foamSpots.Add(new WaterFoamSpot(fs.x, fs.z, 6f, 12f));
                        }
                    }

                    // 5. Continuous joined boardwalk / harbour seawall (zone == 1) or floating channel booms (zone == 2).
                    if (z0 == 1)
                    {
                        Vector3 in0  = p0 + out0 * 0.20f;
                        Vector3 in1  = p1 + out1 * 0.20f;
                        Vector3 outP0 = p0 + out0 * (0.20f + deckW);
                        Vector3 outP1 = p1 + out1 * (0.20f + deckW);
                        Vector3 copeIn0 = p0 + out0 * 0.14f;
                        Vector3 copeIn1 = p1 + out1 * 0.14f;
                        Vector3 copeOut0 = p0 + out0 * 0.94f;
                        Vector3 copeOut1 = p1 + out1 * 0.94f;

                        float yBot0 = p0.y - 1.45f, yBot1 = p1.y - 1.45f;
                        float yWet0 = p0.y + 0.30f, yWet1 = p1.y + 0.30f;
                        float yCopB0 = p0.y + deckH - 0.22f, yCopB1 = p1.y + deckH - 0.22f;
                        float yTop0 = p0.y + deckH, yTop1 = p1.y + deckH;
                        Vector3 inward = -midOut;

                        bool startCap = zones[(i - 1 + n) % n] != 1;
                        bool endCap   = zones[iNext] != 1;

                        if (isCandy)
                        {
                            // Joined wet Chocolate plinth -> Biscuit wall -> overhanging Wafer coping & deck!
                            WaterSkyMeshes.SetSurf(wallBuilder, RealLook.Chocolate, 0.64f, false, 0.44f);
                            AddOrientedSeawallQuad(wallBuilder,
                                new Vector3(in0.x, yBot0, in0.z), new Vector3(in1.x, yBot1, in1.z),
                                new Vector3(in1.x, yWet1, in1.z), new Vector3(in0.x, yWet0, in0.z),
                                inward, deckDark, deckDark, deckDark, deckDark);

                            WaterSkyMeshes.SetSurf(wallBuilder, RealLook.Biscuit, 0.60f, false, 0.16f);
                            AddOrientedSeawallQuad(wallBuilder,
                                new Vector3(in0.x, yWet0, in0.z), new Vector3(in1.x, yWet1, in1.z),
                                new Vector3(in1.x, yCopB1, in1.z), new Vector3(in0.x, yCopB0, in0.z),
                                inward, deckMid, deckMid, deckMid, deckMid);

                            WaterSkyMeshes.SetSurf(wallBuilder, RealLook.Wafer, 0.60f, false, 0.06f);
                            // Underside of the overhang: without it the sky shows through the slot above the wall face.
                            AddOrientedSeawallQuad(wallBuilder,
                                new Vector3(copeIn0.x, yCopB0, copeIn0.z), new Vector3(copeIn1.x, yCopB1, copeIn1.z),
                                new Vector3(in1.x, yCopB1, in1.z), new Vector3(in0.x, yCopB0, in0.z),
                                Vector3.down, deckMid, deckMid, deckDark, deckDark);
                            AddOrientedSeawallQuad(wallBuilder,
                                new Vector3(copeIn0.x, yCopB0, copeIn0.z), new Vector3(copeIn1.x, yCopB1, copeIn1.z),
                                new Vector3(copeIn1.x, yTop1, copeIn1.z), new Vector3(copeIn0.x, yTop0, copeIn0.z),
                                inward, deckMid, deckMid, deckTop, deckTop);
                            AddOrientedSeawallQuad(wallBuilder,
                                new Vector3(copeIn0.x, yTop0, copeIn0.z), new Vector3(copeIn1.x, yTop1, copeIn1.z),
                                new Vector3(outP1.x, yTop1, outP1.z), new Vector3(outP0.x, yTop0, outP0.z),
                                Vector3.up, deckTop, deckTop, deckMid, deckMid);
                            AddOrientedSeawallQuad(wallBuilder,
                                new Vector3(outP0.x, yBot0, outP0.z), new Vector3(outP1.x, yBot1, outP1.z),
                                new Vector3(outP1.x, yTop1, outP1.z), new Vector3(outP0.x, yTop0, outP0.z),
                                midOut, deckDark, deckDark, deckMid, deckMid);

                            if (startCap)
                            {
                                WaterSkyMeshes.SetSurf(wallBuilder, RealLook.Biscuit, 0.60f, false, 0.22f);
                                AddOrientedSeawallQuad(wallBuilder,
                                    new Vector3(in0.x, yBot0, in0.z), new Vector3(outP0.x, yBot0, outP0.z),
                                    new Vector3(outP0.x, yTop0, outP0.z), new Vector3(in0.x, yTop0, in0.z),
                                    -fwd, deckDark, deckDark, deckTop, deckTop);
                            }
                            if (endCap)
                            {
                                WaterSkyMeshes.SetSurf(wallBuilder, RealLook.Biscuit, 0.60f, false, 0.22f);
                                AddOrientedSeawallQuad(wallBuilder,
                                    new Vector3(in1.x, yBot1, in1.z), new Vector3(outP1.x, yBot1, outP1.z),
                                    new Vector3(outP1.x, yTop1, outP1.z), new Vector3(in1.x, yTop1, in1.z),
                                    fwd, deckDark, deckDark, deckTop, deckTop);
                            }

                            Vector3 r0 = p0 + out0 * 0.34f + Vector3.up * (deckH + 0.84f);
                            Vector3 r1 = p1 + out1 * 0.34f + Vector3.up * (deckH + 0.84f);
                            WaterSkyMeshes.SetSurf(wallBuilder, RealLook.Linen, 0.50f, false, 0.12f);
                            WaterSkyMeshes.AddCatenaryRope(wallBuilder, r0, r1, 0.14f, 0.055f, 3, Palette.Darker(ropeHemp, 0.24f), ropeHemp);

                            if ((i % 2) == 0)
                            {
                                Vector3 postBase = p0 + out0 * 0.34f;
                                bool redPost = ((i / 2) & 1) == 0;
                                WaterSkyMeshes.SetSurf(wallBuilder, redPost ? RealLook.HardCandy : RealLook.Icing, redPost ? 0.34f : 0.54f, false, 0.08f);
                                Color rCol = redPost ? postA : postB;
                                WaterSkyMeshes.AddWrappedCylinder(wallBuilder, postBase + Vector3.up * (deckH - 0.05f), postBase + Vector3.up * (deckH + 1.05f), 0.15f, 0.135f, 6, Palette.Darker(rCol, 0.20f), rCol, true, false);
                            }
                        }
                        else
                        {
                            // Thunder Bay Harbour Seawall: continuous StoneBlock wall + projecting stone coping + Asphalt quay deck!
                            WaterSkyMeshes.SetSurf(wallBuilder, RealLook.StoneBlock, 0.66f, false, 0.48f);
                            AddOrientedSeawallQuad(wallBuilder,
                                new Vector3(in0.x, yBot0, in0.z), new Vector3(in1.x, yBot1, in1.z),
                                new Vector3(in1.x, yWet1, in1.z), new Vector3(in0.x, yWet0, in0.z),
                                inward, stoneWet, stoneWet, stoneWet, stoneWet);

                            WaterSkyMeshes.SetSurf(wallBuilder, RealLook.StoneBlock, 0.62f, false, 0.16f);
                            AddOrientedSeawallQuad(wallBuilder,
                                new Vector3(in0.x, yWet0, in0.z), new Vector3(in1.x, yWet1, in1.z),
                                new Vector3(in1.x, yCopB1, in1.z), new Vector3(in0.x, yCopB0, in0.z),
                                inward, stoneQuay, stoneQuay, stoneQuay, stoneQuay);

                            // Projecting stone coping kerb along the water edge.
                            WaterSkyMeshes.SetSurf(wallBuilder, RealLook.StoneBlock, 0.58f, false, 0.08f);
                            Color copeLight = Palette.Lighter(stoneQuay, 0.10f);
                            AddOrientedSeawallQuad(wallBuilder,
                                new Vector3(copeIn0.x, yCopB0, copeIn0.z), new Vector3(copeIn1.x, yCopB1, copeIn1.z),
                                new Vector3(in1.x, yCopB1, in1.z), new Vector3(in0.x, yCopB0, in0.z),
                                Vector3.down, stoneQuay, stoneQuay, stoneWet, stoneWet);
                            AddOrientedSeawallQuad(wallBuilder,
                                new Vector3(copeIn0.x, yCopB0, copeIn0.z), new Vector3(copeIn1.x, yCopB1, copeIn1.z),
                                new Vector3(copeIn1.x, yTop1 + 0.04f, copeIn1.z), new Vector3(copeIn0.x, yTop0 + 0.04f, copeIn0.z),
                                inward, stoneQuay, stoneQuay, copeLight, copeLight);
                            AddOrientedSeawallQuad(wallBuilder,
                                new Vector3(copeIn0.x, yTop0 + 0.04f, copeIn0.z), new Vector3(copeIn1.x, yTop1 + 0.04f, copeIn1.z),
                                new Vector3(copeOut1.x, yTop1 + 0.04f, copeOut1.z), new Vector3(copeOut0.x, yTop0 + 0.04f, copeOut0.z),
                                Vector3.up, copeLight, copeLight, stoneQuay, stoneQuay);

                            // Continuous Asphalt quay surface behind the coping kerb + closed back wall.
                            WaterSkyMeshes.SetSurf(wallBuilder, RealLook.Asphalt, 0.62f, false, 0.10f);
                            AddOrientedSeawallQuad(wallBuilder,
                                new Vector3(copeOut0.x, yTop0, copeOut0.z), new Vector3(copeOut1.x, yTop1, copeOut1.z),
                                new Vector3(outP1.x, yTop1, outP1.z), new Vector3(outP0.x, yTop0, outP0.z),
                                Vector3.up, quayDeck, quayDeck, quayDeck, quayDeck);
                            WaterSkyMeshes.SetSurf(wallBuilder, RealLook.StoneBlock, 0.62f, false, 0.24f);
                            AddOrientedSeawallQuad(wallBuilder,
                                new Vector3(outP0.x, yBot0, outP0.z), new Vector3(outP1.x, yBot1, outP1.z),
                                new Vector3(outP1.x, yTop1, outP1.z), new Vector3(outP0.x, yTop0, outP0.z),
                                midOut, stoneWet, stoneWet, stoneQuay, stoneQuay);

                            if (startCap)
                            {
                                WaterSkyMeshes.SetSurf(wallBuilder, RealLook.StoneBlock, 0.62f, false, 0.24f);
                                AddOrientedSeawallQuad(wallBuilder,
                                    new Vector3(in0.x, yBot0, in0.z), new Vector3(outP0.x, yBot0, outP0.z),
                                    new Vector3(outP0.x, yTop0, outP0.z), new Vector3(in0.x, yTop0, in0.z),
                                    -fwd, stoneWet, stoneWet, stoneQuay, stoneQuay);
                            }
                            if (endCap)
                            {
                                WaterSkyMeshes.SetSurf(wallBuilder, RealLook.StoneBlock, 0.62f, false, 0.24f);
                                AddOrientedSeawallQuad(wallBuilder,
                                    new Vector3(in1.x, yBot1, in1.z), new Vector3(outP1.x, yBot1, outP1.z),
                                    new Vector3(outP1.x, yTop1, outP1.z), new Vector3(in1.x, yTop1, in1.z),
                                    fwd, stoneWet, stoneWet, stoneQuay, stoneQuay);
                            }

                            if ((i % 3) == 0)
                            {
                                Vector3 fBase = midPt + midOut * 0.14f;
                                WaterSkyMeshes.SetSurf(wallBuilder, RealLook.Planks, 0.64f, false, 0.36f);
                                WaterSkyMeshes.AddWrappedCylinder(wallBuilder, fBase - Vector3.up * 0.95f, fBase + Vector3.up * (deckH - 0.05f), 0.15f, 0.14f, 6, deckDark, deckMid, true, false);
                            }
                            if ((i % 4) == 1)
                            {
                                Vector3 ringPos = midPt + midOut * 0.16f + Vector3.up * (deckH * 0.62f);
                                WaterSkyMeshes.SetSurf(wallBuilder, RealLook.RustMetal, 0.60f, false, 0.24f);
                                GreenWorldMeshes.AddAxisBox(wallBuilder, ringPos.x - 0.14f, ringPos.x + 0.14f, ringPos.y - 0.14f, ringPos.y + 0.14f,
                                    ringPos.z - 0.14f, ringPos.z + 0.14f, ironRing, rustCol, ironRing);
                                GreenWorldMeshes.AddOrientedBeam(wallBuilder, ringPos - fwd * 0.16f - Vector3.up * 0.14f, ringPos + fwd * 0.16f - Vector3.up * 0.14f,
                                    0.045f, 0.045f, ironRing, rustCol, Vector3.up);
                            }

                            Vector3 r0 = p0 + out0 * 0.44f + Vector3.up * (deckH + 0.72f);
                            Vector3 r1 = p1 + out1 * 0.44f + Vector3.up * (deckH + 0.72f);
                            WaterSkyMeshes.SetSurf(wallBuilder, RealLook.Linen, 0.64f, false, 0.14f);
                            WaterSkyMeshes.AddCatenaryRope(wallBuilder, r0, r1, 0.18f, 0.048f, 3, Palette.Darker(ropeHemp, 0.25f), ropeHemp);

                            if ((i % 2) == 0)
                            {
                                Vector3 bollBase = p0 + out0 * 0.44f + Vector3.up * (deckH - 0.02f);
                                WaterSkyMeshes.SetSurf(wallBuilder, RealLook.RustMetal, 0.56f, false, 0.18f);
                                WaterSkyMeshes.AddWrappedCylinder(wallBuilder, bollBase, bollBase + Vector3.up * 0.84f, 0.16f, 0.13f, 7, ironRing, rustCol, false, false);
                                WaterSkyMeshes.AddWrappedCylinder(wallBuilder, bollBase + Vector3.up * 0.82f, bollBase + Vector3.up * 0.94f, 0.19f, 0.17f, 7, ironRing, rustCol, true, true);
                            }
                        }
                    }
                    else if (z0 == 2)
                    {
                        // Open Bay Cove: floating segmented channel marker boom along the Wall collider line.
                        Vector3 bm0 = p0 + out0 * 0.35f + Vector3.up * 0.26f;
                        Vector3 bm1 = p1 + out1 * 0.35f + Vector3.up * 0.26f;
                        Color bmCol = (i & 1) == 0 ? boomA : postB;
                        Vector3 fStart = Vector3.Lerp(bm0, bm1, 0.14f);
                        Vector3 fEnd   = Vector3.Lerp(bm0, bm1, 0.86f);
                        WaterSkyMeshes.SetSurf(wallBuilder, isCandy ? ((i & 1) == 0 ? RealLook.HardCandy : RealLook.Icing) : RealLook.RustMetal,
                            isCandy ? ((i & 1) == 0 ? 0.34f : 0.54f) : 0.24f, false, 0.18f);
                        WaterSkyMeshes.AddWrappedCylinder(wallBuilder, fStart, fEnd, 0.24f, 0.24f, 7, Palette.Darker(bmCol, 0.24f), bmCol, true, true, 0.03f, seed + i * 7);
                        WaterSkyMeshes.SetSurf(wallBuilder, RealLook.Linen, 0.60f, false, 0.22f);
                        GreenWorldMeshes.AddOrientedBeam(wallBuilder, bm0, bm1, 0.055f, 0.055f, ironRing, ropeHemp, Vector3.up);
                    }
                }

                // 6. Thunder Bay: irregular wet coastal boulders hugging the rocky waterline (own RNG, no colliders).
                if (!isCandy)
                {
                    var bRng = new System.Random(seed ^ (side == 0 ? 0x3A19 : 0x7C43));
                    for (int i = 0; i < n; i += 2)
                    {
                        if (zones[i] != 0 || bankTaper[i] < 0.35f || quayWeight[i] > 0.5f) continue;
                        int clusterCount = bRng.NextDouble() < 0.45 ? 2 : 1;
                        Vector3 tang = WaypointForward(centers, i);
                        for (int bIdx = 0; bIdx < clusterCount; bIdx++)
                        {
                            float rx = SceneryNoise.Range(bRng, 0.65f, 1.55f);
                            float ry = SceneryNoise.Range(bRng, 0.42f, 1.12f);
                            float rz = SceneryNoise.Range(bRng, 0.65f, 1.45f);
                            float minOut = Mathf.Max(rx, rz) + 0.55f;
                            float outPush = minOut + SceneryNoise.Range(bRng, 0.15f, 1.35f);
                            float alongPush = SceneryNoise.Range(bRng, -1.6f, 1.6f);
                            Vector3 bPos = line[i] + outDirs[i] * outPush + tang * alongPush;
                            bPos.y = line[i].y + SceneryNoise.Range(bRng, -0.18f, 0.18f);
                            float yaw = SceneryNoise.Range(bRng, 0f, 360f);
                            AddWaterlineBoulder(shoreBuilder, bPos, rx, ry, rz, yaw, seed + i * 31 + bIdx * 17 + side * 701,
                                wetDark, wetTop, midBand);
                        }
                    }
                }
            }

            BiomePlaceUtil.PlaceSceneryMesh("WaterShoreTerrain", shadowRoot, shoreBuilder.ToMesh("WaterShoreTerrain"),
                sceneryMat, Vector3.zero, Quaternion.identity, Vector3.one, castShadows: true);
            BiomePlaceUtil.PlaceSceneryMesh("WaterBoardwalkAndBooms", shadowRoot, wallBuilder.ToMesh("WaterBoardwalkAndBooms"),
                sceneryMat, Vector3.zero, Quaternion.identity, Vector3.one, castShadows: true);
        }

        static void AddOrientedSeawallQuad(SceneryMeshBuilder b, Vector3 a, Vector3 bPt, Vector3 c, Vector3 d,
                                           Vector3 desiredNormal, Color ca, Color cb, Color cc, Color cd)
        {
            if (Vector3.Dot(Vector3.Cross(bPt - a, c - a), desiredNormal) >= 0f)
                b.AddFlatQuad(a, bPt, c, d, ca, cb, cc, cd);
            else
                b.AddFlatQuad(a, d, c, bPt, ca, cd, cc, cb);
        }

        static void AddWaterlineBoulder(SceneryMeshBuilder b, Vector3 center, float rx, float ry, float rz,
                                        float yawDeg, int bSeed, Color wetCol, Color dryCol, Color mossCol)
        {
            const int segs = 7;
            Quaternion qRot = Quaternion.Euler(0f, yawDeg, 0f);
            var ringBot = new Vector3[segs];
            var ringMid = new Vector3[segs];
            var ringTop = new Vector3[segs];

            for (int k = 0; k < segs; k++)
            {
                float ang = (k / (float)segs) * Mathf.PI * 2f;
                float ca = Mathf.Cos(ang);
                float sa = Mathf.Sin(ang);

                float n0 = 0.78f + 0.44f * SceneryNoise.Fbm3D(ca * 1.4f, -0.4f, sa * 1.4f, 2, bSeed);
                float n1 = 0.74f + 0.50f * SceneryNoise.Fbm3D(ca * 1.6f, 0.25f, sa * 1.6f, 2, bSeed + 19);
                float n2 = 0.70f + 0.48f * SceneryNoise.Fbm3D(ca * 1.5f, 0.85f, sa * 1.5f, 2, bSeed + 41);

                ringBot[k] = center + qRot * new Vector3(ca * rx * 1.04f * n0, -ry * 0.55f, sa * rz * 1.04f * n0);
                ringMid[k] = center + qRot * new Vector3(ca * rx * 0.96f * n1,  ry * 0.28f * n1, sa * rz * 0.96f * n1);
                ringTop[k] = center + qRot * new Vector3(ca * rx * 0.52f * n2,  ry * 0.86f * n2, sa * rz * 0.52f * n2);
            }

            Vector3 apex = center + qRot * new Vector3(
                (SceneryNoise.Hash(bSeed, 3, 1) - 0.5f) * rx * 0.28f,
                ry * (0.94f + 0.16f * SceneryNoise.Hash(bSeed, 7, 2)),
                (SceneryNoise.Hash(bSeed, 11, 3) - 0.5f) * rz * 0.28f);

            // Wet submerged / splash lower rock face (CW from outside -> outward normals).
            WaterSkyMeshes.SetSurf(b, RealLook.MossyRock, 0.68f, false, 0.48f);
            for (int k = 0; k < segs; k++)
            {
                int kn = (k + 1) % segs;
                b.AddFlatQuad(ringBot[k], ringMid[k], ringMid[kn], ringBot[kn], wetCol, dryCol, dryCol, wetCol);
            }

            // Craggy upper mossy rock crown.
            WaterSkyMeshes.SetSurf(b, RealLook.MossCliff, 0.64f, false, 0.20f);
            for (int k = 0; k < segs; k++)
            {
                int kn = (k + 1) % segs;
                b.AddFlatQuad(ringMid[k], ringTop[k], ringTop[kn], ringMid[kn], dryCol, mossCol, mossCol, dryCol, 0.15f);
                b.AddFlatTriangle(ringTop[k], apex, ringTop[kn], mossCol, mossCol, mossCol, 0.35f);
            }
        }

        static void AddShoreBankSlice(SceneryMeshBuilder b, Vector3 p0, Vector3 p1, Vector3 out0, Vector3 out1,
                                      float y0, float y1, float reach, float h0, float h1,
                                      Color wetCol, Color midCol, Color crestCol, Color outerCol,
                                      bool isCandy = true, bool isChocoRapids = false)
        {
            bool realBake = SceneryMeshBuilder.BakeSurfaces;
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

            // Band 0: dark wet shore toe rising out of water!
            if (realBake) WaterSkyMeshes.SetSurf(b, isCandy ? (isChocoRapids ? RealLook.Chocolate : RealLook.BeachSand) : RealLook.SandyGround, 0.66f, false, 0.46f);
            AddUpwardQuadSafe(b, a0, a1, b1, b0, wetCol, wetCol, midCol, midCol, 0.24f);
            // Band 1: lower beach / rocky coastal bank.
            if (realBake) WaterSkyMeshes.SetSurf(b, isCandy ? (isChocoRapids ? RealLook.Biscuit : RealLook.Sponge) : RealLook.MossyRock, 0.64f, false, 0.18f);
            AddUpwardQuadSafe(b, b0, b1, c1, c0, midCol, midCol, crestCol, crestCol, 0.34f);
            // Band 2: upper plateau (poured Icing/Sugar or windswept Grass).
            if (realBake) WaterSkyMeshes.SetSurf(b, isCandy ? RealLook.Icing : RealLook.Grass, isCandy ? 0.44f : 0.62f, false, 0.04f);
            AddUpwardQuadSafe(b, c0, c1, d1, d0, crestCol, crestCol, crestCol, crestCol, 0.42f);
            // Band 3: outer sea dive slope.
            if (realBake) WaterSkyMeshes.SetSurf(b, isCandy ? RealLook.Biscuit : RealLook.MossCliff, 0.64f, false, 0.24f);
            AddUpwardQuadSafe(b, d0, d1, e1, e0, crestCol, crestCol, outerCol, outerCol, 0.16f);
        }

        static void AddShoreSlopeSlice(SceneryMeshBuilder b, Vector3 p0, Vector3 p1, Vector3 out0, Vector3 out1,
                                       float topY, float reach, float extraH,
                                       Color wetCol, Color midCol, Color crestCol, Color outerCol, int idx, int seed,
                                       bool isCandy = true, bool isChocoRapids = false)
        {
            bool realBake = SceneryMeshBuilder.BakeSurfaces;
            float jit = 0.85f + 0.30f * SceneryNoise.Hash(idx, seed, 5);
            Vector3 a0 = new Vector3(p0.x, topY, p0.z);
            Vector3 a1 = new Vector3(p1.x, topY, p1.z);
            Vector3 c0 = p0 + out0 * (reach * 0.45f); c0.y = topY + extraH * jit;
            Vector3 c1 = p1 + out1 * (reach * 0.45f); c1.y = topY + extraH * jit;
            Vector3 e0 = p0 + out0 * reach; e0.y = topY - 4.4f;
            Vector3 e1 = p1 + out1 * reach; e1.y = topY - 4.4f;

            if (realBake) WaterSkyMeshes.SetSurf(b, isCandy ? (isChocoRapids ? RealLook.Sponge : RealLook.Icing) : RealLook.Grass, isCandy ? 0.48f : 0.62f, false, 0.08f);
            AddUpwardQuadSafe(b, a0, a1, c1, c0, midCol, midCol, crestCol, crestCol, 0.36f);
            if (realBake) WaterSkyMeshes.SetSurf(b, isCandy ? RealLook.Biscuit : RealLook.MossCliff, 0.64f, false, 0.24f);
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
            ShoreGround shore = _shore; // null in the simple look
            RealGround.HeightAt ground = shore != null ? shore.Height : (RealGround.HeightAt)null;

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
                            if (shore != null) hPos.y = shore.ForHouse(hPos, hRot, 5.0f, 0.12f, 1.50f);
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
                            Vector3 stand = pPos;
                            if (shore == null || shore.Stand(ref stand, outDir, push - (zones[i] == 1 ? 5.6f : 2.8f), 0.30f, 2.8f, 0.10f))
                                BiomePlaceUtil.PlaceSceneryMesh("LollipopPalm", shadowRoot,
                                    WaterSkyMeshes.LollipopPalm((i + side) % 4), sceneryMat, stand,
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
                            if (shore != null) gPos.y = shore.RockFoot(gPos, 0.20f);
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
                                vMesh = SceneryMeshBuilder.BakeSurfaces
                                    ? WaterSkyMeshes.CandyParasolSet((i + side) % 3)
                                    : DunesBeachMeshes.BeachUmbrellaSet((i + side) % 3);
                            else if (roll < 0.84f)
                                vMesh = CandyFactoryMeshes.CandyCanePost((i + side) % 3);
                            else
                                vMesh = CandyFactoryMeshes.CandyVergeProp((i + side) % 4);

                            Vector3 stand = vPos;
                            bool isPost = roll < 0.84f && (roll >= 0.78f || isChocoRapids);
                            float reach = isPost ? 0f : vMesh.bounds.size.x > 2.4f ? 1.9f : 0.7f;
                            if (shore == null || shore.Stand(ref stand, outDir, push - 2.6f, 0.25f, 2.6f, 0.04f, reach))
                                detailBaker.Add(vMesh, stand, vRot, Vector3.one * 1.05f,
                                    fit: isPost ? GroundFit.Root : GroundFit.Skew, ground: ground);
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
                        Vector3 stand = popPos;
                        if (shore == null || shore.Stand(ref stand, outDir, dist - 9.5f, 0.50f, 5.0f, 0.15f))
                            detailBaker.Add(CandyFactoryMeshes.LollipopTree((i + side) % 4), stand,
                                Quaternion.Euler(0f, SceneryNoise.Hash(i, seed, 83) * 360f, 0f), Vector3.one * 1.15f,
                                fit: GroundFit.Root, ground: ground);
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
            ShoreGround shore = _shore; // null in the simple look
            RealGround.HeightAt ground = shore != null ? shore.Height : (RealGround.HeightAt)null;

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
                Mesh headMesh = WaterSkyMeshes.TemperateHeadlandCliff(2, far: false);
                BiomePlaceUtil.PlaceSceneryMesh("LighthouseHeadland", shadowRoot,
                    headMesh, sceneryMat,
                    rockBase, Quaternion.LookRotation(-outDir, Vector3.up), new Vector3(1.1f, 0.72f, 1.1f), castShadows: true);

                Vector3 towerPos = new Vector3(lhPos.x, lhWaterY + 6.4f, lhPos.z);
                if (shore != null)
                {
                    shore.AddMesh(headMesh, rockBase, Quaternion.LookRotation(-outDir, Vector3.up), new Vector3(1.1f, 0.72f, 1.1f));
                    towerPos.y = shore.Height(lhPos.x, lhPos.z) - 0.15f;
                }
                Quaternion towerRot = Quaternion.LookRotation(-outDir, Vector3.up);
                Mesh lhMesh = SceneryMeshBuilder.BakeSurfaces
                    ? WaterSkyMeshes.RealLighthouse()
                    : DunesBeachMeshes.StripedLighthouse();
                BiomePlaceUtil.PlaceSceneryMesh("StripedLighthouse", shadowRoot,
                    lhMesh, sceneryMat, towerPos, towerRot, Vector3.one * 1.22f, castShadows: true);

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
                    Mesh pierMesh = SceneryMeshBuilder.BakeSurfaces
                        ? WaterSkyMeshes.HarbourPier(pierLen)
                        : DunesBeachMeshes.BuildWoodenPierMesh(pierLen);
                    BiomePlaceUtil.PlaceSceneryMesh("HarbourPier", shadowRoot,
                        pierMesh, sceneryMat, pierStart, pierRot, Vector3.one, castShadows: true);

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
                        if (shore != null) cotPos.y = Mathf.Max(cotPos.y, shore.Height(cotPos.x, cotPos.z) - 0.5f);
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
                            if (SceneryMeshBuilder.BakeSurfaces)
                            {
                                // Real headland: every pine stands on the ground under it, two or three together.
                                int hv = (i + side) % 4;
                                for (int p = 0; p < 2 + (i / 12) % 2; p++)
                                {
                                    float pa = roll * 6.28f + p * 2.3f, pr = p * 2.1f;
                                    float px = Mathf.Cos(pa) * pr * 1.4f, pz = Mathf.Sin(pa) * pr;
                                    float py = WaterSkyMeshes.RealHeadlandHeight(hv, px, pz);
                                    detailBaker.Add(WaterSkyMeshes.CoastalPine((i + side + p) % 3),
                                        cPos + cRot * Vector3.Scale(new Vector3(px, py - 0.25f, pz), new Vector3(sc, sc * 1.08f, sc)),
                                        Quaternion.Euler(0f, roll * 360f + p * 130f, 0f), Vector3.one * (0.62f + 0.42f * SceneryNoise.Hash(i, p, seed)));
                                }
                            }
                            else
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
                            Vector3 stand = tPos;
                            if (shore == null || shore.Stand(ref stand, outDir, push - (zones[i] == 1 ? 5.6f : 2.8f), 0.60f, 3.2f, 0.12f))
                                BiomePlaceUtil.PlaceSceneryMesh("CoastalTree", shadowRoot, treeMesh, sceneryMat,
                                    stand, Quaternion.Euler(0f, roll * 360f, 0f), Vector3.one * sc, castShadows: true);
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
                            Mesh rm = SceneryMeshBuilder.BakeSurfaces
                                ? ((i % 16 == 0) ? WaterSkyMeshes.CoastalRockGroyne((i + side) % 3) : WaterSkyMeshes.CoastalRockyPoint((i + side) % 3))
                                : ((i % 16 == 0) ? DunesBeachMeshes.RockGroyne((i + side) % 2) : DunesBeachMeshes.BeachRockyPoint((i + side) % 3));
                            float sc = (i % 16 == 0) ? 0.72f : (0.65f + roll * 0.35f);
                            if (shore != null) rPos.y = shore.RockFoot(rPos, 0.15f);
                            detailBaker.Add(rm, rPos, Quaternion.LookRotation(outDir, Vector3.up), Vector3.one * sc,
                                fit: GroundFit.Rock, ground: ground);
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
                            Quaternion hRot = Quaternion.LookRotation(-outDir, Vector3.up);
                            if (shore != null) hPos.y = shore.ForHouse(hPos, hRot, 4.2f, 0.15f, 0.70f);
                            BiomePlaceUtil.PlaceSceneryMesh("HarbourCottage", shadowRoot,
                                WaterSkyMeshes.HarbourCottage(cottageCount % 2), sceneryMat, hPos,
                                hRot, Vector3.one, castShadows: true);
                            placed.Add(new BiomeFootprint(hPos.x, hPos.z, 8.0f));
                            cottageCount++;
                        }
                    }
                    else if (zones[i] == 0)
                    {
                        // Coastal grass tufts along the grassy headland rim (real leaf cards when BakeSurfaces is on!).
                        Vector3 gPos = line[i] + outDir * (4.0f + roll * 6.5f);
                        gPos.y = centers[i].y + 2.2f;
                        if (TrackDecorator.ClearOfRoad(centers, gPos, half + 4.5f))
                        {
                            Mesh gMesh = SceneryMeshBuilder.BakeSurfaces
                                ? RealPlants.GrassTuft(((i + side) % 3) == 0 ? RealPlants.CardDryGrass : RealPlants.CardLongGrass, i + side)
                                : DunesBeachMeshes.DuneGrassTuft((i + side) % 3);
                            if (shore == null || shore.Stand(ref gPos, outDir, 1.6f + roll * 6.5f, 0.35f, 0.6f, 0.05f))
                                detailBaker.Add(gMesh, gPos, Quaternion.Euler(0f, roll * 360f, 0f), Vector3.one * 1.45f);
                        }
                    }
                }
            }

            // 4B. Real-only collider-free coastal quay clutter (crates, coiled ropes, fishing nets, drums) & shoreline reeds!
            if (SceneryMeshBuilder.BakeSurfaces)
            {
                var detailRng = new System.Random(seed + 8111);
                for (int side = 0; side < 2; side++)
                {
                    Vector3[] line = side == 0 ? lineL : lineR;
                    int[] zones = side == 0 ? zoneL : zoneR;
                    int sideSign = side == 0 ? -1 : 1;
                    for (int i = 2; i < n; i += 7)
                    {
                        Vector3 outDir = BiomePlaceUtil.OutwardDir(line[i], centers[i], rights[i], sideSign);
                        if (zones[i] == 1 && detailRng.NextDouble() < 0.42)
                        {
                            // Quay deck clutter placed safely on the stone harbour promenade (+2.4 m outside collider wall).
                            Vector3 qPos = line[i] + outDir * (2.35f + (float)detailRng.NextDouble() * 1.25f);
                            qPos.y = centers[i].y + 1.84f;
                            if (TrackDecorator.ClearOfRoad(centers, qPos, half + 3.8f))
                            {
                                detailBaker.Add(WaterSkyMeshes.HarbourDockClutter(detailRng.Next(3)), qPos,
                                    Quaternion.Euler(0f, (float)detailRng.NextDouble() * 360f, 0f), Vector3.one);
                            }
                        }
                        else if (zones[i] == 0 && detailRng.NextDouble() < 0.55)
                        {
                            float push = 3.2f + (float)detailRng.NextDouble() * 5.2f;
                            Vector3 rPos = line[i] + outDir * push;
                            rPos.y = centers[i].y + 1.65f;
                            if (TrackDecorator.ClearOfRoad(centers, rPos, half + 4.4f))
                            {
                                int cardKind = detailRng.Next(3) == 0 ? RealPlants.CardReeds : RealPlants.CardLongGrass;
                                Mesh tuft = RealPlants.GrassTuft(cardKind, detailRng.Next(6));
                                Quaternion turn = Quaternion.Euler(0f, (float)detailRng.NextDouble() * 360f, 0f);
                                Vector3 size = Vector3.one * (1.25f + (float)detailRng.NextDouble() * 0.45f);
                                if (shore == null || shore.Stand(ref rPos, outDir, push - 1.6f, 0.15f, 0.6f, 0.05f))
                                    detailBaker.Add(tuft, rPos, turn, size);
                            }
                        }
                    }
                }
            }

            // 5. Moody Thunder Bay Sky: Smooth Dark-Bottomed Storm Clouds + Distant Rain Shafts (NO lightning flashes!)
            // Real look: the storm sky picture has all the clouds this bay needs.
            int stormClouds = SceneryMeshBuilder.BakeSurfaces ? 0 : LightWorldHelper.IsLight ? 10 : 18;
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

                // 6 distant misty rain shafts falling from heavy storm-cloud undersides into the distant bay (classic only; real mode uses WeatherFX rain + water rings)!
                if (!SceneryMeshBuilder.BakeSurfaces && (c % 3) == 0 && dist > 235f)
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
                ShoreGround shore = _shore; // null in the simple look
                RealGround.HeightAt ground = shore != null ? shore.Height : (RealGround.HeightAt)null;
                if (shore != null) shore.AddMesh(baseMesh, pos, rot, Vector3.one * sc);
                if (isCandy)
                {
                    Vector3 palmAt = new Vector3(pos.x + 1.2f * sc, crownY, pos.z - 0.8f * sc);
                    Vector3 gumAt = new Vector3(pos.x - 1.5f * sc, crownY - 0.2f, pos.z + 1.1f * sc);
                    if (shore != null)
                    {
                        palmAt.y = shore.Height(palmAt.x, palmAt.z) - 0.10f;
                        gumAt.y = shore.Height(gumAt.x, gumAt.z) - 0.10f;
                    }
                    isletPropBaker.Add(WaterSkyMeshes.LollipopPalm(isletCount % 4), palmAt,
                        Quaternion.Euler(0f, isletCount * 73f, 0f), Vector3.one * (0.85f + sc * 0.25f),
                        fit: GroundFit.Root, ground: ground);
                    isletPropBaker.Add(CandyFactoryMeshes.GumdropHill(isletCount % 4), gumAt,
                        rot, Vector3.one * (0.72f * sc), fit: GroundFit.Rock, ground: ground);
                }
                else
                {
                    Vector3 pineAt = new Vector3(pos.x + 0.9f * sc, crownY, pos.z - 0.6f * sc);
                    if (shore != null) pineAt.y = shore.Height(pineAt.x, pineAt.z) - 0.10f;
                    isletPropBaker.Add(WaterSkyMeshes.CoastalPine(isletCount % 3), pineAt,
                        Quaternion.Euler(0f, isletCount * 61f, 0f), Vector3.one * (0.85f + sc * 0.22f),
                        fit: GroundFit.Root, ground: ground);
                    Mesh isletRock = SceneryMeshBuilder.BakeSurfaces
                        ? WaterSkyMeshes.CoastalRockyPoint(isletCount % 3)
                        : DunesBeachMeshes.BeachRockyPoint(isletCount % 3);
                    isletPropBaker.Add(isletRock,
                        new Vector3(pos.x - 1.8f * sc, waterY + 0.3f, pos.z + 1.4f * sc),
                        rot, Vector3.one * (0.52f * sc), fit: GroundFit.Rock, ground: ground);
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
            Material gateGlowMat = PickGlowMat(
                isFactory ? new Color(0.24f, 0.92f, 1.00f) : new Color(1.00f, 0.86f, 0.34f),
                isFactory ? 2.4f : 2.0f);
            Material accentGlowMat = PickGlowMat(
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
            Material deckMat = sceneryMat;
            if (isFactory && SceneryMeshBuilder.BakeSurfaces && sceneryMat != null)
            {
                // The low orange sun alone makes the lane look like sand: a cloud also carries the blue of the sky inside it.
                deckMat = new Material(sceneryMat) { name = "CR_CloudDeckReal" };
                deckMat.SetColor("_EmissionColor", new Color(0.06f, 0.17f, 0.30f, 1f));
            }
            BiomePlaceUtil.PlaceSceneryMesh("CloudDeckLane", deckRoot, deckMesh, deckMat,
                Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);

            bool realSky = SceneryMeshBuilder.BakeSurfaces;
            RealClouds clouds = realSky ? new RealClouds(trackMid, isFactory ? 138f : 222f, centers, half) : null;
            if (realSky)
                BuildRealLaneEdgeClouds(clouds, centers, rights, lineL, lineR, seed + 61);
            else
                BuildLaneEdgeCloudWisps(deckRoot, centers, rights, lineL, lineR, trackMin, trackMax,
                    half, isFactory, sceneryMat, seed + 61);

            // 2. Glowing Ring Gates along the flight lane (shapes only, zero colliders, clear of StartFinish).
            BuildSkyRingGates(shadowRoot, glowRoot, centers, half, isFactory, sceneryMat, gateGlowMat);

            // 3. Depth Far Below (y = minY - 64 m) seen through wide gaps in the cloud banks!
            float groundY = trackMin.y - 64f;
            if (realSky && RealClouds.BuildLandBelow(isFactory ? "RealBelow_Works" : "RealBelow_Valley", detailRoot, trackMid, groundY, seed + 131))
            {
                // The land far below is one drawn picture on a wavy sheet.
            }
            else if (isFactory)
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
            if (realSky)
            {
                BuildRealSkyClouds(clouds, centers, rights, trackMin, trackMax, trackMid, half, seed + 419);
                clouds.Emit("RealClouds", root,
                    isFactory ? new Color(1.00f, 0.95f, 0.88f) : new Color(1.00f, 0.98f, 0.95f),
                    isFactory ? new Color(0.94f, 0.92f, 0.96f) : new Color(0.92f, 0.96f, 1.00f));
            }
            else
                BuildLayeredSkyClouds(detailRoot, centers, rights, trackMin, trackMax, trackMid, half,
                    isFactory, sceneryMat, seed + 419);

            StaticBatchingUtility.Combine(deckRoot.gameObject);
            StaticBatchingUtility.Combine(shadowRoot.gameObject);
            StaticBatchingUtility.Combine(detailRoot.gameObject);
            StaticBatchingUtility.Combine(glowRoot.gameObject);
        }

        /// <summary>Low soft clouds along the rims of the cloud floor (real look).</summary>
        static void BuildRealLaneEdgeClouds(RealClouds clouds, List<Vector3> centers, List<Vector3> rights,
                                            Vector3[] lineL, Vector3[] lineR, int seed)
        {
            int n = centers.Count;
            for (int side = 0; side < 2; side++)
            {
                Vector3[] line = side == 0 ? lineL : lineR;
                int sideSign = side == 0 ? -1 : 1;
                for (int i = 0; i < n; i += 6)
                {
                    Vector3 outDir = BiomePlaceUtil.OutwardDir(line[i], centers[i], rights[i], sideSign);
                    float r1 = SceneryNoise.Hash(i * 11 + side * 29, seed, 7);
                    float r2 = SceneryNoise.Hash(i * 17 + side * 43, seed, 19);
                    float width = 11f + r1 * 9f;
                    Vector3 p = line[i] + outDir * (width * 0.52f + 1.5f + r2 * 3f) + Vector3.up * (-1.6f + r2 * 0.9f);
                    clouds.Low(p, width, width * (0.30f + r1 * 0.12f), seed + i * 7 + side);
                    if (i % 18 == 0)
                    {
                        float w2 = 22f + r2 * 16f;
                        clouds.Low(p + outDir * (w2 * 0.7f) + Vector3.up * (-4f + r1 * 3f), w2, w2 * 0.34f, seed + i * 13 + side);
                    }
                }
            }
        }

        /// <summary>Free clouds around the flying lane and the towers on the horizon (real look).</summary>
        static void BuildRealSkyClouds(RealClouds clouds, List<Vector3> centers, List<Vector3> rights,
                                       Vector3 trackMin, Vector3 trackMax, Vector3 trackMid, float half, int seed)
        {
            int n = centers.Count;
            bool best = LookSettings.Current == LookTier.Best;
            int step = Mathf.Max(5, n / (best ? 26 : 15));
            for (int i = 0; i < n; i += step)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float roll = SceneryNoise.Hash(i, seed + side * 13, 5);
                    if (roll < 0.30f) continue;
                    float dist = half + 34f + SceneryNoise.Hash(i, seed + side * 31, 11) * 130f;
                    float alt = -26f + SceneryNoise.Hash(i, seed + side * 37, 17) * 56f;
                    float width = Mathf.Lerp(26f, 74f, roll) * Mathf.Lerp(0.8f, 1.25f, (dist - half) / 160f);
                    clouds.Wide(centers[i] + rights[i] * (side * dist) + Vector3.up * alt, width, seed + i * 3 + side);
                }
            }

            float ring = Mathf.Max(trackMax.x - trackMin.x, trackMax.z - trackMin.z) * 0.5f + 240f;
            int towers = best ? 15 : 10;
            for (int k = 0; k < towers; k++)
            {
                float a = (k + SceneryNoise.Hash(k, seed, 41) * 0.7f) / towers * (Mathf.PI * 2f);
                float d = ring + SceneryNoise.Hash(k, seed, 47) * 170f;
                Vector3 p = new Vector3(trackMid.x + Mathf.Cos(a) * d, trackMin.y - 40f + SceneryNoise.Hash(k, seed, 53) * 26f, trackMid.z + Mathf.Sin(a) * d);
                float w = 95f + SceneryNoise.Hash(k, seed, 59) * 70f;
                if (SceneryNoise.Hash(k, seed, 61) > 0.45f) clouds.Tower(p, w, w * (0.95f + SceneryNoise.Hash(k, seed, 67) * 0.35f), seed + k * 5);
                else clouds.Wide(p, w * 1.7f, seed + k * 5);
            }
            // A last bank of low clouds in the haze closes the horizon.
            int far = best ? 18 : 12;
            for (int k = 0; k < far; k++)
            {
                float a = (k + 0.5f * SceneryNoise.Hash(k, seed, 71)) / far * (Mathf.PI * 2f);
                float d = ring + 300f + SceneryNoise.Hash(k, seed, 73) * 90f;
                float w = 210f + SceneryNoise.Hash(k, seed, 79) * 90f;
                clouds.Low(new Vector3(trackMid.x + Mathf.Cos(a) * d, trackMin.y - 62f + SceneryNoise.Hash(k, seed, 83) * 18f, trackMid.z + Mathf.Sin(a) * d), w, w * 0.40f, seed + k * 11);
            }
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
                        bool indEdge = SceneryMeshBuilder.BakeSurfaces ? isFactory : (isFactory && r1 > 0.58f);
                        Mesh puffMesh = WaterSkyMeshes.CloudBankPuff((i + side) % 3, moody: false, industrial: indEdge);
                        edgeBaker.Add(puffMesh, pPos, Quaternion.Euler(0f, yaw, 0f), new Vector3(scXZ * 1.15f, scY, scXZ * 0.95f));
                    }

                    // Occasional outer feathering wisp spilling away from the cloud bank into the open sky.
                    if ((i % 24) == 0)
                    {
                        Vector3 featherPos = line[i] + outDir * (outPush + 4.4f + r2 * 2.8f) + Vector3.up * (-1.35f + r1 * 0.95f);
                        if (TrackDecorator.ClearOfRoad(centers, featherPos, half + 5.5f))
                        {
                            float fYaw = sunAz + (r1 - 0.5f) * 48f;
                            bool indF = SceneryMeshBuilder.BakeSurfaces ? isFactory : (isFactory && r2 > 0.50f);
                            Mesh fMesh = WaterSkyMeshes.CloudWisp((i + side) % 2, industrial: indF);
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
                            bool indW = SceneryMeshBuilder.BakeSurfaces ? isFactory : (isFactory && r3 > 0.65f);
                            Mesh wispMesh = WaterSkyMeshes.CloudWisp((i + 1) % 2, industrial: indW);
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
            Transform fallRoot = null;
            Material fallMat = null;
            if (SceneryMeshBuilder.BakeSurfaces)
            {
                fallRoot = new GameObject("Sky_Falls").transform;
                fallRoot.SetParent(shadowRoot.parent, false);
                fallMat = RealFalls.FallMaterial(cave: false);
            }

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
                if (hasWaterfall && fallRoot != null)
                    BiomePlaceUtil.PlaceSceneryMesh("IslandFall", fallRoot, WaterSkyMeshes.IslandFall(islandCount % 3),
                        fallMat, pos, rot, Vector3.one * sc, castShadows: false);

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
                if (fallRoot != null)
                    BiomePlaceUtil.PlaceSceneryMesh("IslandFall", fallRoot, WaterSkyMeshes.IslandFall(1),
                        fallMat, heroPos, Quaternion.Euler(0f, 160f, 0f), Vector3.one * 1.65f, castShadows: false);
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
                if (SceneryMeshBuilder.BakeSurfaces)
                {
                    // Red-amber aviation warning beacons perched atop the infield sky-factory chimney & dock corners!
                    Material warnGlow = RealLook.Glow(new Color(1.00f, 0.30f, 0.12f), 2.6f);
                    var warnB = new SceneryMeshBuilder();
                    GreenWorldMeshes.AddAxisBox(warnB, -0.45f, 0.45f, -0.45f, 0.45f, -0.45f, 0.45f, Color.white, Color.white, Color.white, includeBottom: true);
                    Mesh warnMesh = warnB.ToMesh("SkyFactoryWarnLamp");
                    BiomePlaceUtil.PlaceSceneryMesh("HeroSkyChimneyBeacon", glowRoot, warnMesh, warnGlow,
                        dockPos + new Vector3(8.5f, 22.8f, 4.5f), Quaternion.identity, Vector3.one, castShadows: false);
                    BiomePlaceUtil.PlaceSceneryMesh("HeroSkyDockBeaconL", glowRoot, warnMesh, warnGlow,
                        dockPos + new Vector3(-12.5f, 3.6f, 10.5f), Quaternion.identity, Vector3.one * 0.72f, castShadows: false);
                    BiomePlaceUtil.PlaceSceneryMesh("HeroSkyDockBeaconR", glowRoot, warnMesh, warnGlow,
                        dockPos + new Vector3(12.5f, 3.6f, -10.5f), Quaternion.identity, Vector3.one * 0.72f, castShadows: false);
                }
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
                    bool indTint = SceneryMeshBuilder.BakeSurfaces ? isFactory : (isFactory && roll < 0.22f);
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

                bool hIndTint = SceneryMeshBuilder.BakeSurfaces ? isFactory : (isFactory && (k % 3) == 0);
                Mesh hMesh = hIndTint
                    ? WaterSkyMeshes.IndustrialCumulusCloud(k % 4, towering: true)
                    : WaterSkyMeshes.CumulusCloud(k % 4, towering: true, moody: false);
                cloudBaker.Add(hMesh, hPos, hRot, new Vector3(scXZ, scY, scXZ * 0.92f));
            }

            // 3. Real-only far atmospheric cloud-bank layer in haze + delicate translucent torn cloud wisps (own RNG, zero colliders)!
            if (SceneryMeshBuilder.BakeSurfaces)
            {
                var skyRng = new System.Random(seed + 9101);
                // Far atmospheric haze deck ring behind the main horizon clouds for multi-layer sky depth!
                const int farLayerCount = 16;
                for (int f = 0; f < farLayerCount; f++)
                {
                    float fAng = (f / (float)farLayerCount) * (Mathf.PI * 2f) + ((float)skyRng.NextDouble() - 0.5f) * 0.16f;
                    float fDist = horizonRadius + 235f + (float)skyRng.NextDouble() * 115f;
                    float fAlt = trackMin.y - 38f + (float)skyRng.NextDouble() * 42f;
                    Vector3 fPos = new Vector3(trackMid.x + Mathf.Cos(fAng) * fDist, fAlt, trackMid.z + Mathf.Sin(fAng) * fDist);
                    float fScXZ = 4.6f + (float)skyRng.NextDouble() * 3.0f;
                    float fScY  = 1.85f + (float)skyRng.NextDouble() * 1.45f;
                    float fYaw  = sunAz + ((float)skyRng.NextDouble() - 0.5f) * 40f;
                    Mesh farCloud = isFactory
                        ? WaterSkyMeshes.IndustrialCumulusCloud(f % 4, towering: false)
                        : WaterSkyMeshes.CumulusCloud(f % 4, towering: false, moody: false);
                    cloudBaker.Add(farCloud, fPos, Quaternion.Euler(0f, fYaw, 0f), new Vector3(fScXZ, fScY, fScXZ * 0.85f));
                }

                // Soft translucent torn cloud wisp ribbons drifting beside the flight lane & mid-air skyways (1 draw call, safe camera fade 8..22 m).
                var wCenters = new List<Vector3>(40);
                var wDirs    = new List<Vector3>(40);
                var wLens    = new List<float>(40);
                var wWidths  = new List<float>(40);
                int wStride  = Mathf.Max(8, n / 22);
                for (int i = 4; i < n; i += wStride)
                {
                    int side = ((i / wStride) & 1) == 0 ? 1 : -1;
                    float dist = half + 11f + (float)skyRng.NextDouble() * 28f;
                    float alt = -3.5f + (float)skyRng.NextDouble() * 16f;
                    Vector3 wp = centers[i] + rights[i] * (side * dist) + Vector3.up * alt;
                    if (!TrackDecorator.ClearOfRoad(centers, wp, half + 8.5f)) continue;
                    wCenters.Add(wp);
                    wDirs.Add(WaypointForward(centers, i));
                    wLens.Add(14f + (float)skyRng.NextDouble() * 14f);
                    wWidths.Add(5.0f + (float)skyRng.NextDouble() * 4.5f);
                }
                if (wCenters.Count > 0)
                {
                    Color wTop = isFactory ? new Color(1.00f, 0.84f, 0.68f, 0.28f) : new Color(0.99f, 0.98f, 0.96f, 0.30f);
                    Color wBot = isFactory ? new Color(0.62f, 0.62f, 0.72f, 0.18f) : new Color(0.72f, 0.80f, 0.90f, 0.20f);
                    Mesh tornMesh = WaterSkyMeshes.BuildTornCloudWispRibbonMesh(
                        wCenters.ToArray(), wDirs.ToArray(), wLens.ToArray(), wWidths.ToArray(), wTop, wBot, seed + 9337);
                    Material wispMat = MatFactory.TransparentSurface(FXTextures.SoftPuff, Color.white,
                        additive: false, doubleSided: true, queueOffset: -5, camNear: 8f, camFar: 22f);
                    BiomePlaceUtil.PlaceSceneryMesh("TornCloudWisps", detailRoot, tornMesh, wispMat,
                        Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
                }
            }

            cloudBaker.Emit("LayeredSkyClouds", detailRoot, sceneryMat, castShadows: false);
        }
    }
}
