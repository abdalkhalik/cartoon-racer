using System;
using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Cached procedural vertex-coloured meshes for GLACIER and VOLCANO worlds:
    ///   - Glacier: white-tipped snow-covered conifers (tall, short, far), layered translucent-looking
    ///     blue ice cliffs &amp; seracs, snowy alpine granite ridges &amp; boulders, wind-sculpted snowdrifts,
    ///     cozy log alpine huts with thick snow roofs, faceted glacial ice crystals, wooden ski-fence
    ///     wall bays, and frozen lake snow-rim + surface frost cracks. Snow is near-white with clean
    ///     sky-blue shadows (never grey or lavender).
    ///   - Volcano: stepped hexagonal black basalt column clusters &amp; jagged obsidian crags, cooled
    ///     basalt lava crust plates, smoking fumarole vent cones + cheap static smoke plumes, giant
    ///     tropical volcanic-island ferns, decorative catenary rope bridge over a lava channel,
    ///     basalt block wall bays paired with blooming glowing-crack meshes, and dynamic glowing lava
    ///     river + floating crust builders.
    /// Never touches <see cref="UnityEngine.Random"/>. All props share SceneryLit (+ Glow for lava).
    /// </summary>
    public static class GlacierVolcanoMeshes
    {
        public const float SkiFenceBayLength = 4.5f;
        public const float VolcanoWallBayLength = 4.5f;
        public const float RopeBridgeSpan = 15.0f;

        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        public static void ClearCache()
        {
            Cache.Clear();
        }

        static Mesh GetOrCreate(string key, Func<Mesh> builder)
        {
            string cacheKey = SceneryMeshBuilder.BakeSurfaces ? (key + "|R") : key;
            Mesh mesh;
            if (Cache.TryGetValue(cacheKey, out mesh) && mesh != null)
                return mesh;

            mesh = builder();
            if (mesh != null)
            {
                mesh.name = "GlacierVolcano_" + cacheKey;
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

        static int Mod(int v, int m) => ((v % m) + m) % m;

        // =====================================================================================
        //  PUBLIC ACCESSORS — GLACIER
        // =====================================================================================

        public static Mesh SnowConiferTall(int variant)  => LightWorldHelper.IsLight ? SnowConiferFar(variant) : GetOrCreate("SnowConiferTall_" + Mod(variant, 3), () => BuildSnowConifer(Mod(variant, 3), tall: true, far: false));
        public static Mesh SnowConiferShort(int variant) => LightWorldHelper.IsLight ? SnowConiferFar(variant) : GetOrCreate("SnowConiferShort_" + Mod(variant, 3), () => BuildSnowConifer(Mod(variant, 3), tall: false, far: false));
        public static Mesh SnowConiferFar(int variant)   => GetOrCreate("SnowConiferFar_" + Mod(variant, 3), () => BuildSnowConifer(Mod(variant, 3), tall: true, far: true));
        public static Mesh BlueIceCliff(int variant)     => GetOrCreate("BlueIceCliff_" + Mod(variant, 4), () => BuildBlueIceCliff(Mod(variant, 4)));
        public static Mesh IceSerac(int variant)         => GetOrCreate("IceSerac_" + Mod(variant, 3), () => BuildIceSerac(Mod(variant, 3)));
        public static Mesh AlpineRockRidge(int variant)  => GetOrCreate("AlpineRockRidge_" + Mod(variant, 3), () => BuildAlpineRockRidge(Mod(variant, 3)));
        public static Mesh SnowyBoulder(int variant)     => GetOrCreate("SnowyBoulder_" + Mod(variant, 3), () => BuildSnowyBoulder(Mod(variant, 3)));
        public static Mesh SnowdriftMound(int variant)   => GetOrCreate("Snowdrift_" + Mod(variant, 3), () => BuildSnowdriftMound(Mod(variant, 3)));
        public static Mesh AlpineLogHut(int variant)     => GetOrCreate("AlpineLogHut_" + Mod(variant, 2), () => BuildAlpineLogHut(Mod(variant, 2)));
        public static Mesh AlpineHutWindowGlow(int variant) => GetOrCreate("AlpineHutWinGlow_" + Mod(variant, 2), () => BuildRealAlpineHutWindowGlow(Mod(variant, 2)));
        public static Mesh AlpineChimneySmoke(int variant) => GetOrCreate("AlpineChimneySmoke_" + Mod(variant, 3), () => BuildAlpineChimneySmoke(Mod(variant, 3)));
        public static Mesh IceCrystalCluster(int variant)=> GetOrCreate("IceCrystal_" + Mod(variant, 3), () => BuildIceCrystalCluster(Mod(variant, 3)));
        public static Mesh SkiFenceBay(int variant)      => GetOrCreate("SkiFenceBay_" + Mod(variant, 3), () => BuildSkiFenceBay(Mod(variant, 3)));
        public static Mesh SnowDriftBank(int variant)    => GetOrCreate("SnowDriftBank_" + Mod(variant, 3), () => BuildRealSnowDriftBank(Mod(variant, 3)));
        public static Mesh AlpineLanternPost()           => GetOrCreate("AlpineLanternPost", BuildRealAlpineLanternPost);
        public static Mesh AlpineLanternGlow()           => GetOrCreate("AlpineLanternGlow", BuildRealAlpineLanternGlow);

        public static Vector3 AlpineHutChimneyLocalTop(int variant)
        {
            int v = Mod(variant, 2);
            float hw = (v == 0 ? 5.8f : 6.4f) * 0.5f;
            float hd = (v == 0 ? 4.8f : 5.2f) * 0.5f;
            float chimX = v == 0 ? (hw * 0.52f) : (-hw * 0.52f);
            float chimZ = -hd * 0.35f;
            return new Vector3(chimX, 7.52f, chimZ);
        }

        // =====================================================================================
        //  PUBLIC ACCESSORS — VOLCANO
        // =====================================================================================

        public static Mesh BasaltColumnCluster(int variant) => LightWorldHelper.IsLight ? BasaltColumnFar(variant) : GetOrCreate("BasaltCluster_" + Mod(variant, 4), () => BuildBasaltColumnCluster(Mod(variant, 4), far: false));
        public static Mesh BasaltColumnClusterLavaLit(int variant) => GetOrCreate("BasaltClusterLava_" + Mod(variant, 4), () => BuildRealBasaltColumnCluster(Mod(variant, 4), far: false, lavaLit: true));
        public static Mesh BasaltColumnFar(int variant)     => GetOrCreate("BasaltFar_" + Mod(variant, 3), () => BuildBasaltColumnCluster(Mod(variant, 3), far: true));
        public static Mesh BasaltSpireRock(int variant)     => GetOrCreate("BasaltRock_" + Mod(variant, 4), () => BuildBasaltSpireRock(Mod(variant, 4)));
        public static Mesh BasaltSpireRockLavaLit(int variant) => GetOrCreate("BasaltRockLava_" + Mod(variant, 4), () => BuildRealBasaltSpireRock(Mod(variant, 4), lavaLit: true));
        public static Mesh CharredVolcanoTree(int variant, bool far) => GetOrCreate((far ? "CharredTreeFar_" : "CharredTree_") + Mod(variant, 4), () => BuildRealCharredVolcanoTree(Mod(variant, 4), far));
        public static Mesh FallenCharredLog(int variant)    => GetOrCreate("FallenCharredLog_" + Mod(variant, 3), () => BuildRealFallenCharredLog(Mod(variant, 3)));
        public static Mesh VolcanoAshDrift(int variant)     => GetOrCreate("VolcanoAshDrift_" + Mod(variant, 3), () => BuildRealVolcanoAshDrift(Mod(variant, 3)));
        public static Mesh VolcanoAshHeap(int variant)      => GetOrCreate("VolcanoAshHeap_" + Mod(variant, 3), () => BuildRealVolcanoAshHeap(Mod(variant, 3)));
        public static Mesh AshEmberCluster(int variant)     => GetOrCreate("AshEmberCluster_" + Mod(variant, 3), () => BuildRealAshEmberCluster(Mod(variant, 3)));
        public static Mesh CooledLavaCrustPlate(int variant)=> GetOrCreate("LavaCrust_" + Mod(variant, 3), () => BuildCooledLavaCrustPlate(Mod(variant, 3)));
        public static Mesh SmokingVentCone(int variant)     => GetOrCreate("SmokingVent_" + Mod(variant, 2), () => BuildSmokingVentCone(Mod(variant, 2)));
        public static Mesh VentThroatGlow()                 => GetOrCreate("VentThroatGlow", BuildVentThroatGlow);
        public static Mesh StaticSmokePlume(int variant)    => GetOrCreate("SmokePlume_" + Mod(variant, 3), () => BuildStaticSmokePlume(Mod(variant, 3)));
        public static Mesh SteamVentPlume(int variant)      => GetOrCreate("SteamPlume_" + Mod(variant, 3), () => BuildSteamVentPlume(Mod(variant, 3)));
        public static Mesh NearFieldLavaPoolRim(int variant)=> GetOrCreate("NearLavaPoolRim_" + Mod(variant, 3), () => BuildNearFieldLavaPoolRim(Mod(variant, 3)));
        public static Mesh NearFieldLavaPoolGlow(int variant)=> GetOrCreate("NearLavaPoolGlow_" + Mod(variant, 3), () => BuildNearFieldLavaPoolGlow(Mod(variant, 3)));
        public static Mesh VolcanoGiantFern(int variant)    => GetOrCreate("GiantFern_" + Mod(variant, 3), () => BuildVolcanoGiantFern(Mod(variant, 3)));
        public static Mesh VolcanoRopeBridge()              => GetOrCreate("RopeBridge", BuildVolcanoRopeBridge);
        public static Mesh VolcanoBasaltWallBay(int variant)=> GetOrCreate("BasaltWallBay_" + Mod(variant, 3), () => BuildVolcanoWallBay(Mod(variant, 3), glowPass: false));
        public static Mesh VolcanoWallCracksBay(int variant)=> GetOrCreate("WallCracksBay_" + Mod(variant, 3), () => BuildVolcanoWallBay(Mod(variant, 3), glowPass: true));

        // =====================================================================================
        //  1. GLACIER MESHES (shaded near-white snow #F2F6FA + soft blue shadows #BFD3E6, blue ice)
        // =====================================================================================

        static readonly Color SnowPeakWhite  = new Color(0.949f, 0.965f, 0.980f); // #F2F6FA sunlit snow crest
        static readonly Color SnowSunMid     = new Color(0.855f, 0.905f, 0.955f); // #DAE7F4 midlit crisp snow
        static readonly Color SnowBlueShadow = new Color(0.749f, 0.827f, 0.902f); // #BFD3E6 soft powder-blue shadow
        static readonly Color SnowBlueDeep   = new Color(0.565f, 0.705f, 0.855f); // #90B4DA deeper shadow hollow

        static readonly Color IceSapphire    = new Color(0.11f, 0.38f, 0.69f); // #1C61B0 deep glacial ice base
        static readonly Color IceCerulean    = new Color(0.20f, 0.60f, 0.86f); // #3399DB vibrant ice wall
        static readonly Color IceAquaGlow    = new Color(0.44f, 0.84f, 0.96f); // #70D6F5 translucent-looking aqua band
        static readonly Color IceFrostRim    = new Color(0.78f, 0.95f, 1.00f); // #C7F2FF bright crystal edge

        static readonly Color SlateDark      = new Color(0.19f, 0.26f, 0.36f); // #30425C cool alpine granite
        static readonly Color SlateMid       = new Color(0.30f, 0.38f, 0.49f); // #4D617D
        static readonly Color SlateLight     = new Color(0.44f, 0.53f, 0.65f); // #7087A6

        static Mesh BuildSnowConifer(int variant, bool tall, bool far)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return RealPlants.BuildSnowConifer(tall, variant, far);

            var b = new SceneryMeshBuilder();
            int seed = 71100 + variant * 317 + (tall ? 0 : 91) + (far ? 401 : 0);

            Color barkDark  = new Color(0.24f, 0.17f, 0.14f);
            Color barkLight = new Color(0.36f, 0.26f, 0.21f);
            Color pineDeep  = new Color(0.08f, 0.25f, 0.22f); // deep alpine blue-spruce underside
            Color pineMid   = new Color(0.14f, 0.39f, 0.30f); // rich evergreen lower needles
            Color pineEdge  = new Color(0.21f, 0.49f, 0.37f);

            float totalH = tall ? (9.8f + variant * 1.15f) : (6.6f + variant * 0.75f);
            float baseR  = tall ? (2.65f + (variant % 2) * 0.28f) : (2.45f + (variant % 2) * 0.22f);
            int tiers    = far ? 3 : (tall ? 5 : 4);
            int sides    = far ? 9 : (tall ? 16 : 14);

            // Smooth sturdy trunk rooted -0.55 m into snowbank (alpha = 1 -> zero sway).
            float trunkTop = totalH * 0.68f;
            FoliageMeshes.AddSmoothCylinder(b, new Vector3(0f, -0.55f, 0f), new Vector3(0f, trunkTop, 0f),
                0.34f, 0.13f, far ? 4 : 6, barkDark, barkLight, capTop: false, capBot: false);

            float tierStartY = totalH * 0.14f;
            float tierSpanY  = totalH - tierStartY;
            Vector3 crownCenter = new Vector3(0f, tierStartY + tierSpanY * 0.42f, 0f);
            Vector3 crownRadii = new Vector3(baseR, tierSpanY * 0.58f, baseR);
            float swayMinY = tierStartY * 0.85f;
            float swaySpan = Mathf.Max(0.5f, totalH - swayMinY);
            float maxSway = far ? 0.42f : (tall ? 0.78f : 0.66f);

            // Tall: 508 tris (<= 900); Short: 348 tris (<= 900); Far: 143 tris (<= 160)!
            for (int t = 0; t < tiers; t++)
            {
                float frac = t / (float)tiers;
                float nextFrac = (t + 1) / (float)tiers;
                float yBot = tierStartY + frac * tierSpanY * 0.84f;
                float yTop = tierStartY + Mathf.Min(1.04f, nextFrac * 1.06f) * tierSpanY;
                float tierR = baseR * Mathf.Lerp(1.00f, 0.28f, frac);
                float rotOff = t * 0.52f + variant * 0.41f;
                bool isTop = (t == tiers - 1);
                bool curvedSnow = !far || !isTop;
                bool closeUnder = !far && (tall ? (t <= 1) : (t == 0));

                AddSmoothSnowConiferTier(b, crownCenter, crownRadii, yBot, yTop, tierR, sides,
                    isTop, curvedSnow, closeUnder, rotOff, frac, seed, t,
                    tierStartY, totalH, swayMinY, swaySpan, maxSway,
                    pineDeep, pineMid, pineEdge);
            }

            return b.ToMesh((far ? "SnowConiferFar_" : (tall ? "SnowConiferTall_" : "SnowConiferShort_")) + variant);
        }

        static void AddSmoothSnowConiferTier(SceneryMeshBuilder b,
                                             Vector3 crownCenter, Vector3 crownRadii,
                                             float yBot, float yTop, float tierR, int sides,
                                             bool isTop, bool curvedSnow, bool closeUnder,
                                             float rotOff, float tierFrac, int seed, int tierIdx,
                                             float canopyMinY, float canopyMaxY,
                                             float swayMinY, float swaySpan, float maxSway,
                                             Color pineDeep, Color pineMid, Color pineEdge)
        {
            float lobeFreq = sides >= 14 ? 7f : 4f;
            float topR = isTop ? 0.04f : tierR * 0.28f;
            float snowThick = (sides <= 9 ? 0.36f : 0.46f) * (1f - tierFrac * 0.30f);
            float ySpan = Mathf.Max(0.5f, canopyMaxY - canopyMinY);

            var greenOuter = new Vector3[sides];
            var greenCols  = new Color[sides];
            var snowRim    = new Vector3[sides];
            var snowRimCol = new Color[sides];
            var snowMid    = curvedSnow ? new Vector3[sides] : null;
            var snowMidCol = curvedSnow ? new Color[sides] : null;
            var snowTop    = isTop ? null : new Vector3[sides];
            var snowTopCol = isTop ? null : new Color[sides];

            Vector3 sunDir = new Vector3(0.45f, 0.72f, 0.52f).normalized;
            Vector3 snowPeak = new Vector3(
                (SceneryNoise.Hash(tierIdx, seed, 3) - 0.5f) * 0.14f,
                yTop + (isTop ? 0.44f : 0.18f),
                (SceneryNoise.Hash(tierIdx, seed, 7) - 0.5f) * 0.14f);

            for (int sIdx = 0; sIdx < sides; sIdx++)
            {
                float u = sIdx / (float)sides;
                float ang = rotOff + u * (Mathf.PI * 2f);
                float cx = Mathf.Cos(ang);
                float sz = Mathf.Sin(ang);

                float scallop = 0.5f + 0.5f * Mathf.Cos(u * lobeFreq * (Mathf.PI * 2f));
                float jitter = 0.93f + 0.14f * SceneryNoise.Hash(tierIdx * 17 + sIdx, seed, 11);
                float r = tierR * Mathf.Lerp(0.84f, 1.09f, scallop) * jitter;
                float droop = -Mathf.Lerp(0.10f, 0.34f, scallop) * (1f - tierFrac * 0.45f);

                Vector3 gPos = new Vector3(cx * r, yBot + droop, sz * r);
                Vector3 srPos = new Vector3(cx * (r * 0.97f), gPos.y + snowThick, sz * (r * 0.97f));
                greenOuter[sIdx] = gPos;
                snowRim[sIdx] = srPos;

                float sunSide = Mathf.Clamp01((cx * sunDir.x + sz * sunDir.z) * 0.5f + 0.52f);
                float hFrac = Mathf.Clamp01((gPos.y - canopyMinY) / ySpan);
                float gSway = Mathf.Clamp01((gPos.y - swayMinY) / swaySpan) * maxSway;
                Color gC = Color.Lerp(pineDeep, Color.Lerp(pineMid, pineEdge, scallop), 0.50f + sunSide * 0.32f + hFrac * 0.18f);
                greenCols[sIdx] = FoliageMeshes.WithFoliageAlpha(gC, gSway);

                float srSway = Mathf.Clamp01((srPos.y - swayMinY) / swaySpan) * maxSway;
                Color srC = Color.Lerp(SnowBlueShadow, SnowSunMid, 0.30f + sunSide * 0.48f + hFrac * 0.22f);
                snowRimCol[sIdx] = FoliageMeshes.WithFoliageAlpha(srC, srSway);

                if (curvedSnow)
                {
                    float mR = Mathf.Lerp(r * 0.97f, topR, 0.42f) * 1.10f;
                    float mY = Mathf.Lerp(srPos.y, yTop, 0.52f) + 0.12f;
                    snowMid[sIdx] = new Vector3(cx * mR, mY, sz * mR);
                    float mSway = Mathf.Clamp01((mY - swayMinY) / swaySpan) * maxSway;
                    Color mC = Color.Lerp(SnowSunMid, SnowPeakWhite, 0.45f + sunSide * 0.45f);
                    snowMidCol[sIdx] = FoliageMeshes.WithFoliageAlpha(mC, mSway);
                }

                if (!isTop)
                {
                    snowTop[sIdx] = new Vector3(cx * topR, yTop, sz * topR);
                    float tSway = Mathf.Clamp01((yTop - swayMinY) / swaySpan) * maxSway;
                    Color tC = Color.Lerp(SnowBlueShadow, SnowSunMid, 0.50f);
                    snowTopCol[sIdx] = FoliageMeshes.WithFoliageAlpha(tC, tSway);
                }
            }

            float invCRx = 1f / Mathf.Max(0.4f, crownRadii.x);
            float invCRy = 1f / Mathf.Max(0.4f, crownRadii.y);
            float invCRz = 1f / Mathf.Max(0.4f, crownRadii.z);

            // 1. Smooth evergreen drooping bough skirt peeking cleanly underneath each snow blanket (2 * sides tris).
            {
                var gVerts = new Vector3[sides * 2];
                var gNorms = new Vector3[sides * 2];
                var gCols  = new Color[sides * 2];
                var gTris  = new int[sides * 6];
                int gi = 0;
                for (int s = 0; s < sides; s++)
                {
                    gVerts[s] = greenOuter[s];
                    gCols[s] = greenCols[s];
                    gVerts[sides + s] = snowRim[s];
                    gCols[sides + s] = FoliageMeshes.WithFoliageAlpha(Color.Lerp(pineDeep, pineMid, 0.35f),
                        Mathf.Clamp01((snowRim[s].y - swayMinY) / swaySpan) * maxSway);
                }
                for (int s = 0; s < sides; s++)
                {
                    int n = (s + 1) % sides;
                    gTris[gi++] = s; gTris[gi++] = sides + s; gTris[gi++] = sides + n;
                    gTris[gi++] = s; gTris[gi++] = sides + n; gTris[gi++] = n;
                }
                for (int t = 0; t < gTris.Length; t += 3)
                {
                    Vector3 cn = Vector3.Cross(gVerts[gTris[t + 1]] - gVerts[gTris[t]], gVerts[gTris[t + 2]] - gVerts[gTris[t]]);
                    gNorms[gTris[t]] += cn; gNorms[gTris[t + 1]] += cn; gNorms[gTris[t + 2]] += cn;
                }
                for (int i = 0; i < gVerts.Length; i++)
                {
                    Vector3 gn = gNorms[i].sqrMagnitude > 1e-10f ? gNorms[i].normalized : Vector3.up;
                    Vector3 relC = gVerts[i] - crownCenter;
                    Vector3 cOut = new Vector3(relC.x * invCRx, relC.y * invCRy, relC.z * invCRz);
                    cOut = cOut.sqrMagnitude > 1e-8f ? cOut.normalized : Vector3.up;
                    gNorms[i] = Vector3.Lerp(gn, cOut, 0.42f).normalized;
                }
                b.AddSmoothWithNormals(gVerts, gNorms, gCols, gTris);
            }

            // 2. Pillowy smooth near-white snow blanket draped softly over the boughs (curved dome with crown-blended normals).
            {
                int ringCount = 1 + (curvedSnow ? 1 : 0) + (isTop ? 0 : 1);
                int vCount = ringCount * sides + (isTop ? 1 : 0);
                var sVerts = new Vector3[vCount];
                var sNorms = new Vector3[vCount];
                var sCols  = new Color[vCount];
                int rc = 0;
                for (int s = 0; s < sides; s++) { sVerts[rc * sides + s] = snowRim[s]; sCols[rc * sides + s] = snowRimCol[s]; }
                rc++;
                if (curvedSnow)
                {
                    for (int s = 0; s < sides; s++) { sVerts[rc * sides + s] = snowMid[s]; sCols[rc * sides + s] = snowMidCol[s]; }
                    rc++;
                }
                if (!isTop)
                {
                    for (int s = 0; s < sides; s++) { sVerts[rc * sides + s] = snowTop[s]; sCols[rc * sides + s] = snowTopCol[s]; }
                    rc++;
                }
                int peakIdx = isTop ? (ringCount * sides) : -1;
                if (isTop)
                {
                    sVerts[peakIdx] = snowPeak;
                    sCols[peakIdx] = FoliageMeshes.WithFoliageAlpha(SnowPeakWhite, maxSway);
                }

                int strips = ringCount - 1;
                var sTris = new int[strips * sides * 6 + (isTop ? sides * 3 : 0)];
                int si = 0;
                for (int st = 0; st < strips; st++)
                {
                    int r0 = st * sides, r1 = (st + 1) * sides;
                    for (int s = 0; s < sides; s++)
                    {
                        int n = (s + 1) % sides;
                        sTris[si++] = r0 + s; sTris[si++] = r1 + s; sTris[si++] = r1 + n;
                        sTris[si++] = r0 + s; sTris[si++] = r1 + n; sTris[si++] = r0 + n;
                    }
                }
                if (isTop)
                {
                    int lastR = (ringCount - 1) * sides;
                    for (int s = 0; s < sides; s++)
                    {
                        int n = (s + 1) % sides;
                        sTris[si++] = lastR + s; sTris[si++] = peakIdx; sTris[si++] = lastR + n;
                    }
                }

                for (int t = 0; t < sTris.Length; t += 3)
                {
                    Vector3 cn = Vector3.Cross(sVerts[sTris[t + 1]] - sVerts[sTris[t]], sVerts[sTris[t + 2]] - sVerts[sTris[t]]);
                    sNorms[sTris[t]] += cn; sNorms[sTris[t + 1]] += cn; sNorms[sTris[t + 2]] += cn;
                }
                for (int i = 0; i < vCount; i++)
                {
                    Vector3 gn = sNorms[i].sqrMagnitude > 1e-10f ? sNorms[i].normalized : Vector3.up;
                    Vector3 relC = sVerts[i] - crownCenter;
                    Vector3 cOut = new Vector3(relC.x * invCRx, relC.y * invCRy, relC.z * invCRz);
                    cOut = cOut.sqrMagnitude > 1e-8f ? cOut.normalized : Vector3.up;
                    sNorms[i] = (Vector3.Lerp(gn, cOut, 0.44f) + Vector3.up * 0.24f).normalized;
                }
                b.AddSmoothWithNormals(sVerts, sNorms, sCols, sTris);
            }

            // 3. Dark evergreen underside closure on lowest near tiers.
            if (closeUnder)
            {
                Vector3 underCenter = new Vector3(0f, yBot + 0.10f, 0f);
                float uSway = Mathf.Clamp01((yBot - swayMinY) / swaySpan) * 0.60f * maxSway;
                var uVerts = new Vector3[sides + 1];
                var uNorms = new Vector3[sides + 1];
                var uCols  = new Color[sides + 1];
                uVerts[0] = underCenter;
                uNorms[0] = Vector3.down;
                uCols[0] = FoliageMeshes.WithFoliageAlpha(pineDeep, uSway);
                for (int s = 0; s < sides; s++)
                {
                    uVerts[s + 1] = greenOuter[s];
                    uNorms[s + 1] = Vector3.down;
                    uCols[s + 1] = new Color(pineMid.r, pineMid.g, pineMid.b, greenCols[s].a);
                }
                var uTris = new int[sides * 3];
                int ui = 0;
                for (int s = 0; s < sides; s++)
                {
                    int n = (s + 1) % sides;
                    uTris[ui++] = 0; uTris[ui++] = s + 1; uTris[ui++] = n + 1;
                }
                b.AddSmoothWithNormals(uVerts, uNorms, uCols, uTris);
            }
        }

        static Mesh BuildBlueIceCliff(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealBlueIceCliff(variant);

            var b = new SceneryMeshBuilder();
            int seed = 72100 + variant * 509;

            // Angular faceted jagged ice-wall footprint (6-7 uneven edges, elongated glacial cliff).
            int sides = 6 + (variant & 1);
            float baseRx = 4.6f + variant * 0.55f;
            float baseRz = 2.8f + (variant % 3) * 0.45f;
            float height = 7.4f + variant * 1.15f;

            var poly = new Vector2[sides];
            for (int sIdx = 0; sIdx < sides; sIdx++)
            {
                float ang = (sIdx / (float)sides) * (Mathf.PI * 2f) + variant * 0.35f;
                float rMul = 0.72f + 0.46f * SceneryNoise.Hash(sIdx, seed, 5);
                poly[sIdx] = new Vector2(Mathf.Cos(ang) * baseRx * rMul, Mathf.Sin(ang) * baseRz * rMul);
            }

            // 5 stratified layers with layered translucent-looking sapphire -> cerulean -> aqua -> frost -> snow cap!
            float[] yFrac  = { -0.14f, 0.18f, 0.48f, 0.76f, 0.94f, 1.02f };
            float[] rScale = {  1.16f, 1.02f, 0.92f, 0.78f, 0.66f, 0.48f };
            Color[] layerC =
            {
                IceSapphire,
                IceCerulean,
                IceAquaGlow,
                IceFrostRim,
                SnowSunMid,
                SnowPeakWhite
            };

            float shearX = (variant % 2 == 0 ? 1f : -1f) * 0.85f;
            float shearZ = (variant < 2 ? 0.55f : -0.45f);

            var rings = new Vector3[yFrac.Length][];
            for (int r = 0; r < yFrac.Length; r++)
            {
                rings[r] = new Vector3[sides];
                float ry = yFrac[r] * height;
                for (int sIdx = 0; sIdx < sides; sIdx++)
                {
                    float jag = 0.90f + 0.22f * SceneryNoise.Hash(r * 23 + sIdx, seed, 19);
                    float yJag = r >= 4 ? (SceneryNoise.Hash(sIdx, seed, 31) - 0.35f) * 1.15f : (SceneryNoise.Hash(r * 13 + sIdx, seed, 17) - 0.5f) * 0.38f;
                    rings[r][sIdx] = new Vector3(
                        poly[sIdx].x * rScale[r] * jag + shearX * yFrac[r],
                        ry + yJag,
                        poly[sIdx].y * rScale[r] * jag + shearZ * yFrac[r]);
                }
            }

            for (int r = 0; r < yFrac.Length - 1; r++)
            {
                for (int sIdx = 0; sIdx < sides; sIdx++)
                {
                    int nIdx = (sIdx + 1) % sides;
                    // Outward winding: (bot[s], top[s], top[n], bot[n]) -> Cross(+Y, +Z) = +X OUTWARD!
                    Vector3 v0 = rings[r][sIdx];
                    Vector3 v1 = rings[r + 1][sIdx];
                    Vector3 v2 = rings[r + 1][nIdx];
                    Vector3 v3 = rings[r][nIdx];

                    // Coherent directional glacial shading across stratified ice layers (no random per-quad scatter).
                    Vector3 faceOut = Vector3.Cross(v1 - v0, v2 - v0);
                    faceOut = faceOut.sqrMagnitude > 1e-6f ? faceOut.normalized : Vector3.right;
                    float sunSide = Mathf.Clamp01(0.55f + 0.45f * (faceOut.x * 0.74f + faceOut.z * 0.67f));
                    Color cBot, cTop;
                    if (r >= 4)
                    {
                        // Crisp snow cap strip with doubled vertices cleanly separated from ice below.
                        Color snowFace = Color.Lerp(SnowBlueShadow, SnowPeakWhite, sunSide);
                        cBot = snowFace;
                        cTop = Color.Lerp(snowFace, SnowPeakWhite, 0.55f);
                    }
                    else
                    {
                        cBot = r == 0 ? layerC[r] : Color.Lerp(IceSapphire, layerC[r], 0.72f + 0.28f * sunSide);
                        Color upperLayer = r == 3 ? IceFrostRim : layerC[r + 1];
                        cTop = Color.Lerp(IceCerulean, upperLayer, 0.70f + 0.30f * sunSide);
                    }

                    b.AddFlatQuad(v0, v1, v2, v3, cBot, cTop, cTop, cBot);
                }
            }

            // Crisp angled snow-dusted summit cap.
            Vector3 capCenter = new Vector3(shearX * 0.95f, height * 1.07f, shearZ * 0.95f);
            var topRing = rings[yFrac.Length - 1];
            for (int sIdx = 0; sIdx < sides; sIdx++)
            {
                int nIdx = (sIdx + 1) % sides;
                // Outward UP: (capCenter, topRing[n], topRing[s]).
                Color edgeSnow = (topRing[sIdx].x + topRing[nIdx].x) >= 0f ? SnowPeakWhite : SnowBlueShadow;
                b.AddFlatTriangle(capCenter, topRing[nIdx], topRing[sIdx],
                    SnowPeakWhite, edgeSnow, edgeSnow, normalUpBias: 0.35f);
            }

            return b.ToMesh("BlueIceCliff_" + variant);
        }

        static Mesh BuildIceSerac(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealIceSerac(variant);

            var b = new SceneryMeshBuilder();
            int seed = 72600 + variant * 383;

            // Cluster of 2-3 leaning jagged razor-edged translucent blue-ice serac spires!
            int spireCount = variant == 2 ? 3 : 2;
            for (int sp = 0; sp < spireCount; sp++)
            {
                float spH = (sp == 0 ? 7.8f : (sp == 1 ? 5.4f : 4.2f)) + variant * 0.45f;
                float spRx = sp == 0 ? 1.75f : 1.25f;
                float spRz = sp == 0 ? 1.10f : 0.85f;
                float offX = sp == 0 ? 0f : (sp == 1 ? 1.45f : -1.30f);
                float offZ = sp == 0 ? 0f : (sp == 1 ? 0.65f : -0.75f);
                float leanX = (sp == 0 ? 0.95f : (sp == 1 ? 1.35f : -0.95f)) * (variant == 1 ? -1f : 1f);
                float leanZ = (sp == 0 ? 0.40f : -0.55f);

                const int sides = 5;
                float[] yF = { -0.15f, 0.26f, 0.62f, 0.88f };
                float[] rF = {  1.15f, 0.96f, 0.68f, 0.32f };
                Color[] cF = { IceSapphire, IceCerulean, IceAquaGlow, IceFrostRim };

                var rings = new Vector3[yF.Length][];
                for (int r = 0; r < yF.Length; r++)
                {
                    rings[r] = new Vector3[sides];
                    for (int sIdx = 0; sIdx < sides; sIdx++)
                    {
                        float ang = (sIdx / (float)sides) * (Mathf.PI * 2f) + sp * 0.85f + variant * 0.4f;
                        float jag = 0.82f + 0.34f * SceneryNoise.Hash(sp * 31 + r * 7 + sIdx, seed, 13);
                        rings[r][sIdx] = new Vector3(
                            offX + Mathf.Cos(ang) * spRx * rF[r] * jag + leanX * yF[r],
                            yF[r] * spH,
                            offZ + Mathf.Sin(ang) * spRz * rF[r] * jag + leanZ * yF[r]);
                    }
                }

                for (int r = 0; r < yF.Length - 1; r++)
                {
                    for (int sIdx = 0; sIdx < sides; sIdx++)
                    {
                        int nIdx = (sIdx + 1) % sides;
                        b.AddFlatQuad(rings[r][sIdx], rings[r + 1][sIdx], rings[r + 1][nIdx], rings[r][nIdx],
                            cF[r], cF[r + 1], cF[r + 1], cF[r]);
                    }
                }

                // Sharp jagged crystal summit point with white snow frost tip.
                Vector3 apex = new Vector3(offX + leanX * 1.08f, spH * 1.06f, offZ + leanZ * 1.08f);
                var lastRing = rings[yF.Length - 1];
                for (int sIdx = 0; sIdx < sides; sIdx++)
                {
                    int nIdx = (sIdx + 1) % sides;
                    b.AddFlatTriangle(lastRing[sIdx], apex, lastRing[nIdx],
                        IceFrostRim, SnowPeakWhite, IceFrostRim);
                }
            }

            return b.ToMesh("IceSerac_" + variant);
        }

        static Mesh BuildAlpineRockRidge(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealAlpineRockRidge(variant);

            var b = new SceneryMeshBuilder();
            int seed = 73100 + variant * 449;

            // Jagged cool blue-slate granite ridge poking up through snow with bright snow caps on ledges!
            const int lenSegs = 6;
            const int profPts = 5; // left snow toe, left slate flank, sharp spine, right slate flank, right snow toe
            int cols = lenSegs + 1;

            float ridgeLen = 7.6f + variant * 1.4f;
            float ridgeH   = 4.6f + variant * 0.9f;
            float ridgeW   = 3.4f + (variant % 2) * 0.7f;

            var grid = new Vector3[cols, profPts];
            var gCol = new Color[cols, profPts];

            for (int ix = 0; ix < cols; ix++)
            {
                float u = ix / (float)lenSegs;
                float s = u * 2f - 1f;
                float env = Mathf.Sin(u * Mathf.PI);
                float jagH = 0.78f + 0.34f * SceneryNoise.Hash(ix, seed, 5);
                float peakY = ridgeH * Mathf.Pow(Mathf.Max(0.05f, env), 0.65f) * jagH;
                float spineZ = Mathf.Sin(s * Mathf.PI) * (variant == 1 ? -0.95f : 0.85f);
                float xPos = s * ridgeLen * 0.5f;

                float wLocal = ridgeW * (0.35f + 0.65f * env);
                grid[ix, 0] = new Vector3(xPos, -0.45f, spineZ - wLocal);
                grid[ix, 1] = new Vector3(xPos, peakY * 0.48f, spineZ - wLocal * 0.48f);
                grid[ix, 2] = new Vector3(xPos, peakY, spineZ);
                grid[ix, 3] = new Vector3(xPos, peakY * 0.54f, spineZ + wLocal * 0.44f);
                grid[ix, 4] = new Vector3(xPos, -0.45f, spineZ + wLocal);

                gCol[ix, 0] = SnowBlueShadow;
                gCol[ix, 1] = SlateDark;
                gCol[ix, 2] = SlateLight;
                gCol[ix, 3] = SlateMid;
                gCol[ix, 4] = SnowSunMid;
            }

            for (int ix = 0; ix < lenSegs; ix++)
            {
                for (int iz = 0; iz < profPts - 1; iz++)
                {
                    Vector3 a = grid[ix, iz];
                    Vector3 bp = grid[ix, iz + 1];
                    Vector3 cp = grid[ix + 1, iz + 1];
                    Vector3 dp = grid[ix + 1, iz];
                    // bp-a = +Z, cp-a = +X+Z -> Cross(+Z, +X+Z) = +Y OUTWARD UP!
                    b.AddFlatQuad(a, bp, cp, dp,
                        gCol[ix, iz], gCol[ix, iz + 1], gCol[ix + 1, iz + 1], gCol[ix + 1, iz]);
                }
            }

            // Add 3 connected sculpted snow pillows resting cleanly on upper shoulders & main crest.
            for (int pIdx = 0; pIdx < 2; pIdx++)
            {
                float px = (pIdx == 0 ? -1.4f : 1.6f) * (ridgeLen / 8f);
                float py = ridgeH * (pIdx == 0 ? 0.52f : 0.44f);
                float pz = (pIdx == 0 ? 0.55f : -0.65f);
                AddSnowPillow(b, new Vector3(px, py, pz), new Vector3(1.55f, 0.52f, 1.15f), seed + pIdx * 29);
            }
            AddSnowPillow(b, new Vector3(0.15f, ridgeH * 0.86f, 0.05f), new Vector3(1.65f, 0.44f, 0.95f), seed + 97);

            return b.ToMesh("AlpineRockRidge_" + variant);
        }

        static Mesh BuildSnowyBoulder(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealSnowyBoulder(variant);

            var b = new SceneryMeshBuilder();
            int seed = 73600 + variant * 293;

            float rx = 1.35f + variant * 0.28f;
            float ry = 0.95f + (variant % 2) * 0.25f;
            float rz = 1.15f + ((variant + 1) % 3) * 0.22f;

            // Faceted dark alpine slate boulder core + crisp connected snow cap with doubled vertices.
            const int sides = 7;
            float[] yf = { -0.25f, 0.34f, 0.78f };
            float[] rf = {  1.05f, 1.00f, 0.68f };
            var rings = new Vector3[3][];
            var snowRim = new Vector3[sides];
            for (int r = 0; r < 3; r++)
            {
                rings[r] = new Vector3[sides];
                for (int sIdx = 0; sIdx < sides; sIdx++)
                {
                    float ang = (sIdx / (float)sides) * (Mathf.PI * 2f) + variant * 0.5f;
                    float j = 0.84f + 0.28f * SceneryNoise.Hash(r * 17 + sIdx, seed, 7);
                    float yWave = r == 2 ? Mathf.Sin(ang * 2f + variant) * 0.06f * ry : 0f;
                    rings[r][sIdx] = new Vector3(
                        Mathf.Cos(ang) * rx * rf[r] * j,
                        yf[r] * ry + yWave,
                        Mathf.Sin(ang) * rz * rf[r] * j);
                    if (r == 2)
                    {
                        snowRim[sIdx] = new Vector3(
                            rings[r][sIdx].x * 1.03f,
                            rings[r][sIdx].y + 0.045f,
                            rings[r][sIdx].z * 1.03f);
                    }
                }
            }

            // Pure alpine slate lower & upper side walls (zero snow smear down the rock faces).
            for (int r = 0; r < 2; r++)
            {
                for (int sIdx = 0; sIdx < sides; sIdx++)
                {
                    int nIdx = (sIdx + 1) % sides;
                    Color cBot = r == 0 ? SlateDark : SlateMid;
                    Color cTop = r == 0 ? SlateMid : SlateLight;
                    b.AddFlatQuad(rings[r][sIdx], rings[r + 1][sIdx], rings[r + 1][nIdx], rings[r][nIdx],
                        cBot, cTop, cTop, cBot);
                }
            }

            // Crisp connected near-white snow cap with doubled vertices & soft overhanging snow lip.
            Vector3 topCenter = new Vector3(0.08f, ry * 1.14f, 0.05f);
            for (int sIdx = 0; sIdx < sides; sIdx++)
            {
                int nIdx = (sIdx + 1) % sides;
                float sunSide = Mathf.Clamp01(0.55f + 0.45f * ((rings[2][sIdx].x + rings[2][nIdx].x) / (2f * rx)));
                Color rimS = Color.Lerp(SnowBlueShadow, SnowPeakWhite, sunSide);
                // Watertight snow lip connecting slate shoulder up to raised snow cap rim.
                b.AddFlatQuad(rings[2][sIdx], snowRim[sIdx], snowRim[nIdx], rings[2][nIdx],
                    SnowBlueShadow, rimS, rimS, SnowBlueShadow);
                b.AddFlatTriangle(topCenter, snowRim[nIdx], snowRim[sIdx],
                    SnowPeakWhite, rimS, rimS, normalUpBias: 0.35f);
            }

            return b.ToMesh("SnowyBoulder_" + variant);
        }

        static Mesh BuildSnowdriftMound(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealSnowdriftMound(variant);

            var b = new SceneryMeshBuilder();
            int seed = 74100 + variant * 353;

            const int lenSegs = 6;
            const int profSegs = 4;
            int cols = lenSegs + 1;
            int rows = profSegs + 1;

            float[] profZ = { -1.10f, -0.58f, 0.00f, 0.32f, 0.68f };
            float[] profH = { -0.15f,  0.52f, 1.00f, 0.42f, -0.15f };
            float curve = variant == 0 ? 0.32f : (variant == 1 ? -0.26f : 0.18f);

            var verts = new Vector3[cols * rows];
            var vCols = new Color[cols * rows];

            for (int ix = 0; ix < cols; ix++)
            {
                float u = ix / (float)lenSegs;
                float s = u * 2f - 1f;
                float env = Mathf.Sin(u * Mathf.PI);
                float spineZ = curve * (1f - s * s);
                for (int iz = 0; iz < rows; iz++)
                {
                    float wEnv = 0.35f + 0.65f * env;
                    float yPos = profH[iz] < 0f ? profH[iz] : profH[iz] * Mathf.Pow(Mathf.Max(0f, env), 0.72f)
                        * (0.94f + 0.12f * SceneryNoise.Hash(ix, iz, seed));
                    int idx = ix * rows + iz;
                    verts[idx] = new Vector3(s * 1.05f, yPos, spineZ + profZ[iz] * wEnv);

                    if (iz == 0)      vCols[idx] = SnowBlueShadow;
                    else if (iz == 1) vCols[idx] = SnowSunMid;
                    else if (iz == 2) vCols[idx] = SnowPeakWhite;
                    else if (iz == 3) vCols[idx] = SnowBlueShadow;
                    else              vCols[idx] = SnowBlueDeep;
                }
            }

            for (int ix = 0; ix < lenSegs; ix++)
            {
                for (int iz = 0; iz < profSegs; iz++)
                {
                    int a = ix * rows + iz;
                    int bp = ix * rows + (iz + 1);
                    int cp = (ix + 1) * rows + (iz + 1);
                    int dp = (ix + 1) * rows + iz;
                    b.AddFlatQuad(verts[a], verts[bp], verts[cp], verts[dp],
                        vCols[a], vCols[bp], vCols[cp], vCols[dp], normalUpBias: iz < 2 ? 0.25f : 0.05f);
                }
            }

            return b.ToMesh("Snowdrift_" + variant);
        }

        static Mesh BuildAlpineLogHut(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealAlpineLogHut(variant);

            var b = new SceneryMeshBuilder();
            int seed = 75100 + variant * 613;

            Color logSun      = new Color(0.60f, 0.37f, 0.20f); // warm honey alpine cedar
            Color logDark     = new Color(0.38f, 0.22f, 0.12f);
            Color logEnd      = new Color(0.76f, 0.56f, 0.34f); // bright cut log ends!
            Color shutterCol  = new Color(0.16f, 0.34f, 0.30f); // alpine spruce-green shutters
            Color doorCol     = new Color(0.30f, 0.17f, 0.10f);
            Color winWarm     = new Color(1.00f, 0.80f, 0.36f); // cozy lit amber cabin window
            Color winGlow     = new Color(1.00f, 0.90f, 0.58f);
            Color eaveDark    = new Color(0.28f, 0.17f, 0.11f);

            float w = variant == 0 ? 5.8f : 6.4f;
            float d = variant == 0 ? 4.8f : 5.2f;
            float hw = w * 0.5f;
            float hd = d * 0.5f;

            // 1. Alpine granite stone foundation plinth (extends -0.7 m below zero for snowy slopes).
            AddBox(b, new Vector3(0f, 0.10f, 0f), new Vector3(w + 0.55f, 1.60f, d + 0.55f),
                SlateMid, SlateDark, SlateLight);
            // Porch snow-step base at +Z front.
            AddBox(b, new Vector3(0f, 0.22f, hd + 0.85f), new Vector3(w + 0.35f, 1.35f, 1.50f),
                SlateMid, SlateDark, SnowSunMid);

            // 2. Stacked notched log walls with iconic protruding crossed corner log ends!
            const int logCourses = 6;
            float wallBaseY = 0.88f;
            float courseH = 0.42f;
            float wallTopY = wallBaseY + logCourses * courseH;

            for (int cIdx = 0; cIdx < logCourses; cIdx++)
            {
                float cy = wallBaseY + (cIdx + 0.5f) * courseH;
                Color lCol = (cIdx & 1) == 0 ? logSun : Color.Lerp(logDark, logSun, 0.55f);
                // Front & back horizontal logs (protruding past corners along X).
                AddBox(b, new Vector3(0f, cy,  hd - 0.18f), new Vector3(w + 0.82f, courseH * 0.92f, 0.36f), lCol, logDark, logEnd);
                AddBox(b, new Vector3(0f, cy, -hd + 0.18f), new Vector3(w + 0.82f, courseH * 0.92f, 0.36f), lCol, logDark, logEnd);
                // Left & right horizontal logs (protruding past corners along Z).
                AddBox(b, new Vector3(-hw + 0.18f, cy, 0f), new Vector3(0.36f, courseH * 0.92f, d + 0.82f), lCol, logDark, logEnd);
                AddBox(b, new Vector3( hw - 0.18f, cy, 0f), new Vector3(0.36f, courseH * 0.92f, d + 0.82f), lCol, logDark, logEnd);
            }
            // Inner core box so zero slivers show between log courses.
            AddBox(b, new Vector3(0f, (wallBaseY + wallTopY) * 0.5f, 0f),
                new Vector3(w - 0.25f, wallTopY - wallBaseY, d - 0.25f), logDark, logDark, logDark);

            // 3. Gable timber triangles at +Z and -Z ends.
            float ridgeY = wallTopY + 2.35f;
            Vector3 gFL = new Vector3(-hw, wallTopY,  hd - 0.08f);
            Vector3 gFR = new Vector3( hw, wallTopY,  hd - 0.08f);
            Vector3 gFT = new Vector3(0f,  ridgeY,    hd - 0.08f);
            // Front (+Z) outward: Cross(gFR - gFL, gFT - gFL) = Cross((+2hw,0,0), (+hw,+h,0)) = (0, 0, +2hw*h) = +Z!
            b.AddFlatTriangle(gFL, gFR, gFT, logDark, logDark, logSun);

            Vector3 gBL = new Vector3(-hw, wallTopY, -hd + 0.08f);
            Vector3 gBR = new Vector3( hw, wallTopY, -hd + 0.08f);
            Vector3 gBT = new Vector3(0f,  ridgeY,   -hd + 0.08f);
            // Back (-Z) outward: (gBL, gBT, gBR).
            b.AddFlatTriangle(gBL, gBT, gBR, logDark, logSun, logDark);

            // 4. Front wooden door, porch posts & cozy warm-lit windows with spruce shutters.
            AddBox(b, new Vector3(0f, wallBaseY + 0.98f, hd + 0.04f), new Vector3(1.15f, 1.96f, 0.16f), doorCol, eaveDark, logSun);
            AddBox(b, new Vector3(-hw + 0.35f, wallBaseY + 1.25f, hd + 1.32f), new Vector3(0.26f, 2.50f, 0.26f), logSun, logDark, logEnd);
            AddBox(b, new Vector3( hw - 0.35f, wallBaseY + 1.25f, hd + 1.32f), new Vector3(0.26f, 2.50f, 0.26f), logSun, logDark, logEnd);

            // Front windows flanking door + side glowing windows.
            float winY = wallBaseY + 1.42f;
            float[] frontWinX = { -hw * 0.56f, hw * 0.56f };
            for (int wIdx = 0; wIdx < frontWinX.Length; wIdx++)
            {
                float wx = frontWinX[wIdx];
                AddBox(b, new Vector3(wx, winY, hd + 0.04f), new Vector3(0.92f, 0.86f, 0.14f), winWarm, winWarm, winGlow);
                AddBox(b, new Vector3(wx - 0.62f, winY, hd + 0.06f), new Vector3(0.28f, 0.92f, 0.10f), shutterCol, shutterCol, shutterCol);
                AddBox(b, new Vector3(wx + 0.62f, winY, hd + 0.06f), new Vector3(0.28f, 0.92f, 0.10f), shutterCol, shutterCol, shutterCol);
            }
            AddBox(b, new Vector3(-hw - 0.04f, winY, 0.2f), new Vector3(0.14f, 0.86f, 1.05f), winWarm, winWarm, winGlow);
            AddBox(b, new Vector3( hw + 0.04f, winY, 0.2f), new Vector3(0.14f, 0.86f, 1.05f), winWarm, winWarm, winGlow);

            // 5. Overhanging timber roof eaves + thick sculpted NEAR-WHITE snowy gable roof (with blue-shadow eaves!).
            float roofOverX = hw + 1.15f;
            float roofFrontZ = hd + 1.75f;
            float roofBackZ  = -hd - 0.95f;
            float eaveY = wallTopY - 0.32f;
            float snowThick = 0.52f;

            // Timber dark under-roof deck.
            AddRoofSlab(b, -roofOverX, 0f, eaveY, ridgeY, roofBackZ, roofFrontZ, 0.18f, eaveDark, logDark, eaveDark);
            AddRoofSlab(b,  roofOverX, 0f, eaveY, ridgeY, roofBackZ, roofFrontZ, 0.18f, eaveDark, logDark, eaveDark);

            // Thick near-white snow mantle on top of both roof slopes (sunlit right +X near-white, shadowed left -X cool white-blue).
            AddRoofSlab(b, -roofOverX - 0.12f, 0f, eaveY + 0.18f, ridgeY + 0.18f, roofBackZ - 0.10f, roofFrontZ + 0.10f,
                snowThick, SnowSunMid, SnowBlueShadow, SnowPeakWhite);
            AddRoofSlab(b,  roofOverX + 0.12f, 0f, eaveY + 0.18f, ridgeY + 0.18f, roofBackZ - 0.10f, roofFrontZ + 0.10f,
                snowThick, SnowPeakWhite, SnowBlueShadow, SnowPeakWhite);

            // Crisp translucent-aqua icicle teeth hanging from left & right roof eaves!
            for (int ic = 0; ic < 5; ic++)
            {
                float iz = Mathf.Lerp(roofBackZ + 0.4f, roofFrontZ - 0.4f, ic / 4f);
                float iLen = 0.42f + 0.26f * SceneryNoise.Hash(ic, seed, 21);
                AddIcicle(b, new Vector3(-roofOverX + 0.05f, eaveY, iz), 0.11f, iLen);
                AddIcicle(b, new Vector3( roofOverX - 0.05f, eaveY, iz), 0.11f, iLen * 0.92f);
            }

            // 6. Alpine stone chimney with a bright snow cap collar.
            float chimX = variant == 0 ? (hw * 0.52f) : (-hw * 0.52f);
            float chimZ = -hd * 0.35f;
            AddBox(b, new Vector3(chimX, ridgeY + 0.35f, chimZ), new Vector3(0.92f, 2.55f, 0.92f),
                SlateMid, SlateDark, SlateLight);
            AddBox(b, new Vector3(chimX, ridgeY + 1.66f, chimZ), new Vector3(1.12f, 0.24f, 1.12f),
                SnowPeakWhite, SnowBlueShadow, SnowPeakWhite);

            // 7. Stacked cut firewood logs neatly racked beside the cabin wall.
            float stackX = variant == 0 ? (-hw - 0.42f) : (hw + 0.42f);
            for (int row = 0; row < 3; row++)
            {
                for (int col = 0; col < 3; col++)
                {
                    float fy = 0.98f + row * 0.26f;
                    float fz = -0.85f + col * 0.30f;
                    AddBox(b, new Vector3(stackX, fy, fz), new Vector3(0.62f, 0.24f, 0.24f),
                        logDark, eaveDark, logEnd);
                }
            }

            return b.ToMesh("AlpineLogHut_" + variant);
        }

        static Mesh BuildAlpineChimneySmoke(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealAlpineChimneySmoke(variant);

            var b = new SceneryMeshBuilder();
            int seed = 75800 + variant * 313;

            // Cozy pale curling woodsmoke wisps drifting lazily upward from the alpine chalet chimney.
            Color smokeDark = new Color(0.73f, 0.80f, 0.87f);
            Color smokeMid  = new Color(0.86f, 0.90f, 0.94f);
            Color smokeTop  = new Color(0.95f, 0.97f, 0.99f);

            float driftX = variant == 0 ? 2.4f : (variant == 1 ? -2.1f : 1.8f);
            float driftZ = variant == 2 ? -1.9f : 1.5f;

            const int puffs = 5;
            for (int p = 0; p < puffs; p++)
            {
                float u = p / (float)(puffs - 1);
                float curl = Mathf.Sin(u * Mathf.PI * 1.4f + variant) * 0.45f;
                Vector3 center = new Vector3(
                    driftX * u * u + curl,
                    0.35f + u * 6.2f,
                    driftZ * u * u - curl * 0.6f);
                float rx = Mathf.Lerp(0.36f, 1.48f, u);
                float ry = Mathf.Lerp(0.38f, 1.05f, u);
                float rz = Mathf.Lerp(0.34f, 1.38f, u);
                FoliageMeshes.AddOrganicCanopyLobe(b, center, new Vector3(rx, ry, rz),
                    segs: 6, rings: 2, noiseAmp: 0.14f, seed: seed + p * 37,
                    minY: center.y - ry, maxY: center.y + ry,
                    smokeDark, smokeMid, smokeTop);
            }

            return b.ToMesh("AlpineChimneySmoke_" + variant);
        }

        static void AddRoofSlab(SceneryMeshBuilder b, float eaveX, float ridgeX, float eaveY, float ridgeY,
                                float zMin, float zMax, float thick, Color sideCol, Color underCol, Color topCol)
        {
            // Build an oriented thick sloped slab from eave (eaveX, eaveY) to ridge (ridgeX, ridgeY).
            Vector3 pEave = new Vector3(eaveX, eaveY, 0f);
            Vector3 pRidge = new Vector3(ridgeX, ridgeY, 0f);
            Vector3 along = pRidge - pEave;
            float len = along.magnitude;
            if (len < 0.01f) return;
            Vector3 dir = along / len;
            // Perpendicular pointing UPWARD in XY plane:
            Vector3 nUp = new Vector3(-dir.y, dir.x, 0f);
            if (nUp.y < 0f) nUp = -nUp;

            Vector3 bE0 = new Vector3(eaveX, eaveY, zMin);
            Vector3 bE1 = new Vector3(eaveX, eaveY, zMax);
            Vector3 bR0 = new Vector3(ridgeX, ridgeY, zMin);
            Vector3 bR1 = new Vector3(ridgeX, ridgeY, zMax);

            Vector3 tE0 = bE0 + nUp * thick;
            Vector3 tE1 = bE1 + nUp * thick;
            Vector3 tR0 = bR0 + nUp * thick;
            Vector3 tR1 = bR1 + nUp * thick;

            // Emit all 6 faces with automatic outward-normal winding relative to slab centroid!
            Vector3 center = (bE0 + bE1 + bR0 + bR1 + tE0 + tE1 + tR0 + tR1) * 0.125f;
            AddOutwardQuad(b, tE0, tE1, tR1, tR0, center, topCol, topCol, topCol, topCol, 0.25f);
            AddOutwardQuad(b, bE0, bR0, bR1, bE1, center, underCol, underCol, underCol, underCol, 0f);
            AddOutwardQuad(b, bE0, bE1, tE1, tE0, center, underCol, underCol, sideCol, sideCol, 0f);
            AddOutwardQuad(b, bR0, tR0, tR1, bR1, center, sideCol, topCol, topCol, sideCol, 0f);
            AddOutwardQuad(b, bE1, bR1, tR1, tE1, center, sideCol, sideCol, topCol, topCol, 0f);
            AddOutwardQuad(b, bE0, tE0, tR0, bR0, center, sideCol, topCol, topCol, sideCol, 0f);
        }

        static void AddIcicle(SceneryMeshBuilder b, Vector3 topPos, float r, float len)
        {
            Vector3 tip = topPos - new Vector3(0f, len, 0f);
            Vector3 p0 = topPos + new Vector3( r, 0f,  0f);
            Vector3 p1 = topPos + new Vector3(-r * 0.5f, 0f,  r * 0.866f);
            Vector3 p2 = topPos + new Vector3(-r * 0.5f, 0f, -r * 0.866f);
            Vector3 c = (topPos + tip) * 0.5f;
            AddOutwardTri(b, p0, p1, tip, c, IceAquaGlow, IceFrostRim, SnowPeakWhite);
            AddOutwardTri(b, p1, p2, tip, c, IceFrostRim, IceAquaGlow, SnowPeakWhite);
            AddOutwardTri(b, p2, p0, tip, c, IceAquaGlow, IceFrostRim, SnowPeakWhite);
        }

        static void AddSnowPillow(SceneryMeshBuilder b, Vector3 center, Vector3 radii, int seed)
        {
            const int segs = 6;
            var rim = new Vector3[segs];
            for (int sIdx = 0; sIdx < segs; sIdx++)
            {
                float ang = (sIdx / (float)segs) * (Mathf.PI * 2f);
                float j = 0.86f + 0.24f * SceneryNoise.Hash(sIdx, seed, 11);
                rim[sIdx] = center + new Vector3(Mathf.Cos(ang) * radii.x * j, -radii.y * 0.25f, Mathf.Sin(ang) * radii.z * j);
            }
            Vector3 top = center + new Vector3(0f, radii.y, 0f);
            for (int sIdx = 0; sIdx < segs; sIdx++)
            {
                int nIdx = (sIdx + 1) % segs;
                Color rCol = rim[sIdx].x >= center.x ? SnowSunMid : SnowBlueShadow;
                b.AddFlatTriangle(top, rim[nIdx], rim[sIdx], SnowPeakWhite, rCol, rCol, normalUpBias: 0.35f);
            }
        }

        static Mesh BuildIceCrystalCluster(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealIceCrystalCluster(variant);

            var b = new SceneryMeshBuilder();
            int seed = 76100 + variant * 419;

            // Frosty snow + sapphire crystal foot.
            AddSnowPillow(b, new Vector3(0f, 0.14f, 0f), new Vector3(1.15f, 0.34f, 1.05f), seed);

            int shards = 4 + (variant % 3);
            for (int k = 0; k < shards; k++)
            {
                float h = (k == 0 ? 3.2f : (1.55f + 1.25f * SceneryNoise.Hash(k, seed, 5))) + variant * 0.25f;
                float r = k == 0 ? 0.44f : (0.24f + 0.15f * SceneryNoise.Hash(k, seed, 13));
                float ang = (k / (float)shards) * (Mathf.PI * 2f) + variant * 0.7f;
                float tilt = k == 0 ? 0.14f : (0.34f + 0.26f * SceneryNoise.Hash(k, seed, 19));

                Vector3 baseP = k == 0
                    ? new Vector3(0f, -0.22f, 0f)
                    : new Vector3(Mathf.Cos(ang) * 0.48f, -0.18f, Mathf.Sin(ang) * 0.48f);
                Vector3 axis = new Vector3(Mathf.Cos(ang) * Mathf.Sin(tilt), Mathf.Cos(tilt), Mathf.Sin(ang) * Mathf.Sin(tilt)).normalized;
                AddCrystalPrism(b, baseP, axis, r, h, seed + k * 23);
            }

            return b.ToMesh("IceCrystal_" + variant);
        }

        static void AddCrystalPrism(SceneryMeshBuilder b, Vector3 baseP, Vector3 axis, float rad, float height, int seed)
        {
            Vector3 refV = Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right;
            Vector3 u = Vector3.Cross(refV, axis).normalized;
            Vector3 v = Vector3.Cross(axis, u).normalized;

            const int sides = 6;
            float shoulderH = height * 0.74f;
            var botRing = new Vector3[sides];
            var midRing = new Vector3[sides];
            for (int sIdx = 0; sIdx < sides; sIdx++)
            {
                float ang = (sIdx / (float)sides) * (Mathf.PI * 2f) + seed * 0.17f;
                Vector3 dir = u * Mathf.Cos(ang) + v * Mathf.Sin(ang);
                botRing[sIdx] = baseP + dir * (rad * 1.12f);
                midRing[sIdx] = baseP + axis * shoulderH + dir * (rad * 0.86f);
            }
            Vector3 apex = baseP + axis * height;
            Vector3 centroid = baseP + axis * (height * 0.45f);

            for (int sIdx = 0; sIdx < sides; sIdx++)
            {
                int nIdx = (sIdx + 1) % sides;
                Color cBot = (sIdx & 1) == 0 ? IceSapphire : IceCerulean;
                Color cMid = (sIdx & 1) == 0 ? IceAquaGlow : IceFrostRim;
                AddOutwardQuad(b, botRing[sIdx], midRing[sIdx], midRing[nIdx], botRing[nIdx], centroid,
                    cBot, cMid, cMid, cBot, 0f);
                AddOutwardTri(b, midRing[sIdx], apex, midRing[nIdx], centroid,
                    cMid, SnowPeakWhite, cMid);
            }
        }

        static Mesh BuildSkiFenceBay(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealSkiFenceBay(variant);

            var b = new SceneryMeshBuilder();
            int seed = 77100 + variant * 311;

            // Alpine wooden ski-pass snow fence along local Z = 0..4.5 m (facing +X outward / -X track).
            Color cedarSun   = new Color(0.64f, 0.41f, 0.22f);
            Color cedarMid   = new Color(0.49f, 0.30f, 0.16f);
            Color cedarDark  = new Color(0.32f, 0.19f, 0.10f);
            Color slatWarm   = new Color(0.72f, 0.49f, 0.28f);

            float len = SkiFenceBayLength;
            float postH = 1.62f;

            // 1. Two stout square mountain-cedar fence posts (start + mid; next bay provides closing post).
            float[] postZs = { 0.0f, len * 0.5f };
            for (int pIdx = 0; pIdx < postZs.Length; pIdx++)
            {
                float pz = postZs[pIdx];
                float pTop = postH + (SceneryNoise.Hash(pIdx, seed, 5) - 0.5f) * 0.08f;
                AddBox(b, new Vector3(0.06f, pTop * 0.5f - 0.15f, pz),
                    new Vector3(0.24f, pTop + 0.30f, 0.24f), cedarMid, cedarDark, cedarSun);
                // Crisp little near-white snow cap sitting on top of each cedar post!
                AddBox(b, new Vector3(0.06f, pTop + 0.06f, pz),
                    new Vector3(0.28f, 0.13f, 0.28f), SnowPeakWhite, SnowBlueShadow, SnowPeakWhite);
            }

            // 2. Twin sturdy horizontal alpine timber rails spanning the bay.
            AddBox(b, new Vector3(0.02f, 0.44f, len * 0.5f), new Vector3(0.11f, 0.14f, len), cedarMid, cedarDark, cedarSun);
            AddBox(b, new Vector3(0.02f, 1.24f, len * 0.5f), new Vector3(0.11f, 0.14f, len), cedarSun, cedarDark, SnowPeakWhite);

            // 3. Traditional angled alpine wooden ski-fence slats (criss-cross / tilted pickets).
            const int slatCount = 11;
            float baseTilt = variant == 1 ? -0.18f : 0.18f;
            for (int k = 0; k < slatCount; k++)
            {
                float sz = (k + 0.5f) * (len / slatCount);
                float slatH = 1.48f + (SceneryNoise.Hash(k, seed, 13) - 0.5f) * 0.16f;
                float tilt = baseTilt + (SceneryNoise.Hash(k, seed, 21) - 0.5f) * 0.08f;
                Vector3 bot = new Vector3(-0.07f, 0.02f, sz - tilt * 0.65f);
                Vector3 top = new Vector3(-0.07f, slatH, sz + tilt * 0.65f);
                Color sCol = (k & 1) == 0 ? slatWarm : cedarSun;
                GreenWorldMeshes.AddOrientedBeam(b, bot, top, 0.11f, 0.032f, cedarDark, sCol, Vector3.right);
            }

            // 4. Sculpted snow pillow banked neatly along the outer base (+X) of the ski fence!
            AddSnowPillow(b, new Vector3(0.42f, 0.24f, len * 0.5f), new Vector3(0.55f, 0.36f, len * 0.54f), seed + 41);

            return b.ToMesh("SkiFenceBay_" + variant);
        }

        public static Mesh BuildFrozenLakeDetailsMesh(BiomeWorldLayout.BasinSite lake, int seed)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealFrozenLakeDetailsMesh(lake, seed);

            var b = new SceneryMeshBuilder();
            const int segs = 28;
            float yCrack = lake.SurfaceY + 0.032f;
            float yRim   = lake.SurfaceY + 0.062f;

            // 1. Snow-drifted frosted shoreline collar framing the mirror-blue alpine ice.
            for (int j = 0; j < segs; j++)
            {
                float a0 = (j / (float)segs) * (Mathf.PI * 2f);
                float a1 = ((j + 1) / (float)segs) * (Mathf.PI * 2f);
                float w0 = 1f + 0.11f * Mathf.Sin(a0 * 3f + seed * 0.37f) + 0.065f * Mathf.Cos(a0 * 5f - seed * 0.23f);
                float w1 = 1f + 0.11f * Mathf.Sin(a1 * 3f + seed * 0.37f) + 0.065f * Mathf.Cos(a1 * 5f - seed * 0.23f);

                Vector3 in0  = BiomeWorldLayout.BasinWorldPoint(lake, Mathf.Cos(a0) * lake.RadiusX * 0.82f * w0, Mathf.Sin(a0) * lake.RadiusZ * 0.82f * w0, yCrack);
                Vector3 out0 = BiomeWorldLayout.BasinWorldPoint(lake, Mathf.Cos(a0) * lake.RadiusX * 1.14f * w0, Mathf.Sin(a0) * lake.RadiusZ * 1.14f * w0, yRim);
                Vector3 in1  = BiomeWorldLayout.BasinWorldPoint(lake, Mathf.Cos(a1) * lake.RadiusX * 0.82f * w1, Mathf.Sin(a1) * lake.RadiusZ * 0.82f * w1, yCrack);
                Vector3 out1 = BiomeWorldLayout.BasinWorldPoint(lake, Mathf.Cos(a1) * lake.RadiusX * 1.14f * w1, Mathf.Sin(a1) * lake.RadiusZ * 1.14f * w1, yRim);

                Color snowEdge = (j % 3) == 0 ? SnowBlueShadow : SnowPeakWhite;
                b.AddFlatQuad(in0, in1, out1, out0, IceFrostRim, IceFrostRim, snowEdge, snowEdge);
            }

            // 2. Sweeping curved skate-like scratch arcs & crisp frost glide lines across the frozen lake!
            //    Purely organic curving skate marks (varying curvature, sweep & position; never glyph-like).
            Color skateBright = new Color(0.94f, 0.98f, 1.00f);
            Color skateSoft   = new Color(0.76f, 0.91f, 0.98f);
            int scratchCount = lake.RadiusX >= 22f ? 22 : 14;
            for (int cIdx = 0; cIdx < scratchCount; cIdx++)
            {
                float cx = (SceneryNoise.Hash(cIdx, seed, 7) - 0.5f) * lake.RadiusX * 0.92f;
                float cz = (SceneryNoise.Hash(cIdx, seed, 13) - 0.5f) * lake.RadiusZ * 0.92f;
                float arcRad = Mathf.Min(lake.RadiusX, lake.RadiusZ) * (0.20f + 0.34f * SceneryNoise.Hash(cIdx, seed, 19));
                float startA = SceneryNoise.Hash(cIdx, seed, 29) * (Mathf.PI * 2f);
                float sweepA = (0.75f + 1.35f * SceneryNoise.Hash(cIdx, seed, 37)) * ((cIdx & 1) == 0 ? 1f : -1f);
                float halfW  = 0.055f + 0.045f * SceneryNoise.Hash(cIdx, seed, 43);

                const int arcSteps = 6;
                Vector3 prevPt = Vector3.zero;
                bool hasPrev = false;

                for (int sIdx = 0; sIdx <= arcSteps; sIdx++)
                {
                    float u = sIdx / (float)arcSteps;
                    float a = startA + sweepA * u;
                    // Subtle spiral drift so each skate blade mark sweeps smoothly rather than rigid compass circles.
                    float rLocal = arcRad * (0.86f + 0.28f * u);
                    float lx = cx + Mathf.Cos(a) * rLocal;
                    float lz = cz + Mathf.Sin(a) * rLocal;

                    // Keep scratch strictly inside the mirror-blue ice surface (elliptical radius < 0.78).
                    float ex = lx / Mathf.Max(2f, lake.RadiusX);
                    float ez = lz / Mathf.Max(2f, lake.RadiusZ);
                    if (ex * ex + ez * ez > 0.61f)
                    {
                        hasPrev = false;
                        continue;
                    }

                    Vector3 curPt = BiomeWorldLayout.BasinWorldPoint(lake, lx, lz, yCrack + 0.004f * (cIdx % 3));
                    if (hasPrev)
                    {
                        Vector3 seg = curPt - prevPt;
                        seg.y = 0f;
                        if (seg.sqrMagnitude > 0.04f)
                        {
                            float wPrev = halfW * Mathf.Sin(Mathf.Clamp01((sIdx - 0.5f) / arcSteps) * Mathf.PI * 0.85f + 0.15f);
                            float wCur  = halfW * Mathf.Sin(Mathf.Clamp01((sIdx + 0.2f) / arcSteps) * Mathf.PI * 0.85f + 0.15f);
                            Vector3 perp = Vector3.Cross(Vector3.up, seg.normalized);
                            Color colA = (cIdx % 3 == 0) ? skateBright : skateSoft;
                            AddUpwardQuadAuto(b,
                                prevPt - perp * wPrev, curPt - perp * wCur,
                                curPt + perp * wCur, prevPt + perp * wPrev,
                                colA, skateBright, skateBright, colA);
                        }
                    }
                    prevPt = curPt;
                    hasPrev = true;
                }
            }

            return b.ToMesh("FrozenLakeDetails");
        }

        // =====================================================================================
        //  2. VOLCANO MESHES (black basalt columns, glowing lava, crust plates, vents, jungle ferns, rope bridge)
        // =====================================================================================

        static readonly Color BasaltDeep    = new Color(0.08f, 0.08f, 0.11f); // #14141C deep dark obsidian shadow
        static readonly Color BasaltMid     = new Color(0.15f, 0.15f, 0.19f); // #262630 rich dark basalt
        static readonly Color BasaltLight   = new Color(0.28f, 0.28f, 0.34f); // #474757 sharp basalt top highlight
        static readonly Color BasaltEmber   = new Color(0.46f, 0.17f, 0.08f); // #752B14 warm ember bounce at base
        static readonly Color CrustRimGlow  = new Color(0.92f, 0.34f, 0.08f); // #EB5714 hot baked edge on crust plates

        static Mesh BuildBasaltColumnCluster(int variant, bool far)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealBasaltColumnCluster(variant, far, lavaLit: false);

            var b = new SceneryMeshBuilder();
            int seed = 81100 + variant * 521 + (far ? 317 : 0);

            // Stepped hexagonal black basalt organ-pipe column cluster!
            int colCount = far ? 4 : (6 + (variant % 3));
            for (int cIdx = 0; cIdx < colCount; cIdx++)
            {
                float ringRad = cIdx == 0 ? 0f : (1.15f + (cIdx % 2) * 0.85f);
                float ang = cIdx == 0 ? 0f : ((cIdx - 1) / (float)Mathf.Max(1, colCount - 1)) * (Mathf.PI * 2f) + variant * 0.55f;
                float cx = Mathf.Cos(ang) * ringRad;
                float cz = Mathf.Sin(ang) * ringRad;

                float hexR = (cIdx == 0 ? 1.15f : (0.68f + 0.36f * SceneryNoise.Hash(cIdx, seed, 7))) * (far ? 1.25f : 1.0f);
                float colH = cIdx == 0
                    ? (6.8f + variant * 1.1f)
                    : (2.2f + 4.4f * SceneryNoise.Hash(cIdx, seed, 13));

                // Slight geological outward lean on outer columns for dramatic jagged volcanic silhouette.
                float leanX = cIdx == 0 ? ((variant - 1.5f) * 0.22f) : Mathf.Cos(ang) * 0.38f;
                float leanZ = cIdx == 0 ? 0.18f : Mathf.Sin(ang) * 0.38f;
                float topTilt = (SceneryNoise.Hash(cIdx, seed, 23) - 0.5f) * 0.55f;

                AddHexBasaltColumn(b, new Vector3(cx, -0.80f, cz), hexR, colH + 0.80f, leanX, leanZ, topTilt,
                    seed + cIdx * 37, addEmberFoot: !far);
            }

            return b.ToMesh((far ? "BasaltFar_" : "BasaltCluster_") + variant);
        }

        static void AddHexBasaltColumn(SceneryMeshBuilder b, Vector3 baseCenter, float radius, float height,
                                       float leanX, float leanZ, float topTilt, int seed, bool addEmberFoot)
        {
            const int sides = 6;
            float yaw = SceneryNoise.Hash(seed, 3, 17) * (Mathf.PI / 3f);
            var bot = new Vector3[sides];
            var top = new Vector3[sides];
            Vector3 topCenter = baseCenter + new Vector3(leanX, height, leanZ);

            for (int sIdx = 0; sIdx < sides; sIdx++)
            {
                float ang = yaw + (sIdx / (float)sides) * (Mathf.PI * 2f);
                float rMul = 0.92f + 0.14f * SceneryNoise.Hash(sIdx, seed, 11);
                float dx = Mathf.Cos(ang) * radius * rMul;
                float dz = Mathf.Sin(ang) * radius * rMul;
                bot[sIdx] = new Vector3(baseCenter.x + dx, baseCenter.y, baseCenter.z + dz);
                // Slightly fractured slanted hexagonal basalt fracture cap!
                float dyTilt = Mathf.Cos(ang) * topTilt * radius;
                top[sIdx] = new Vector3(topCenter.x + dx * 0.92f, topCenter.y + dyTilt, topCenter.z + dz * 0.92f);
            }

            for (int sIdx = 0; sIdx < sides; sIdx++)
            {
                int nIdx = (sIdx + 1) % sides;
                // Coherent directional lighting across hexagonal basalt facets (no alternating face flicker).
                Vector3 fMid = (bot[sIdx] + bot[nIdx]) * 0.5f - baseCenter;
                float sunT = Mathf.Clamp01(0.50f + 0.50f * (fMid.x * 0.74f + fMid.z * 0.67f) / Mathf.Max(0.1f, radius));
                Color cTop = Color.Lerp(BasaltDeep, BasaltLight, 0.45f + 0.45f * sunT);
                Color cBot = addEmberFoot
                    ? Color.Lerp(BasaltDeep, BasaltEmber, 0.28f)
                    : BasaltDeep;
                // Outward winding: (bot[s], top[s], top[n], bot[n]).
                b.AddFlatQuad(bot[sIdx], top[sIdx], top[nIdx], bot[nIdx], cBot, cTop, cTop, cBot);
                // Top hexagonal fracture cap (outward UP: topCenter, top[n], top[s]).
                b.AddFlatTriangle(topCenter, top[nIdx], top[sIdx], BasaltLight, cTop, cTop, normalUpBias: 0.25f);
            }
        }

        static Mesh BuildBasaltSpireRock(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealBasaltSpireRock(variant, lavaLit: false);

            var b = new SceneryMeshBuilder();
            int seed = 82100 + variant * 337;

            const int sides = 6;
            float rx = 1.45f + variant * 0.25f;
            float ry = 1.35f + (variant % 3) * 0.45f;
            float rz = 1.25f + ((variant + 1) % 2) * 0.35f;

            var bot = new Vector3[sides];
            var mid = new Vector3[sides];
            for (int sIdx = 0; sIdx < sides; sIdx++)
            {
                float ang = (sIdx / (float)sides) * (Mathf.PI * 2f) + variant * 0.4f;
                float jb = 0.80f + 0.38f * SceneryNoise.Hash(sIdx, seed, 5);
                float jm = 0.74f + 0.34f * SceneryNoise.Hash(sIdx, seed, 17);
                bot[sIdx] = new Vector3(Mathf.Cos(ang) * rx * jb, -0.35f, Mathf.Sin(ang) * rz * jb);
                mid[sIdx] = new Vector3(Mathf.Cos(ang) * rx * 0.68f * jm, ry * 0.62f, Mathf.Sin(ang) * rz * 0.68f * jm);
            }
            Vector3 apex = new Vector3((variant - 1.5f) * 0.25f, ry * 1.15f, 0.12f);

            for (int sIdx = 0; sIdx < sides; sIdx++)
            {
                int nIdx = (sIdx + 1) % sides;
                Vector3 fMid = (mid[sIdx] + mid[nIdx]) * 0.5f;
                float sunT = Mathf.Clamp01(0.50f + 0.50f * (fMid.x * 0.74f + fMid.z * 0.67f) / Mathf.Max(0.2f, rx));
                Color cBot = Color.Lerp(BasaltDeep, BasaltEmber, 0.18f);
                Color cMid = Color.Lerp(BasaltMid, BasaltLight, sunT);
                b.AddFlatQuad(bot[sIdx], mid[sIdx], mid[nIdx], bot[nIdx], cBot, cMid, cMid, cBot);
                b.AddFlatTriangle(mid[sIdx], apex, mid[nIdx], cMid, BasaltLight, cMid);
            }

            return b.ToMesh("BasaltRock_" + variant);
        }

        static Mesh BuildCooledLavaCrustPlate(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealCooledLavaCrustPlate(variant);

            var b = new SceneryMeshBuilder();
            int seed = 83100 + variant * 281;

            // Irregular jagged dark charred basalt slab floating on glowing molten lava,
            // with bright orange-red baked rim glow along its bevelled waterline edge!
            int sides = 6 + (variant % 2);
            float rx = 1.65f + variant * 0.35f;
            float rz = 1.25f + ((variant + 1) % 2) * 0.30f;

            var rimBot = new Vector3[sides];
            var rimTop = new Vector3[sides];
            for (int sIdx = 0; sIdx < sides; sIdx++)
            {
                float ang = (sIdx / (float)sides) * (Mathf.PI * 2f) + variant * 0.6f;
                float j = 0.72f + 0.44f * SceneryNoise.Hash(sIdx, seed, 9);
                float bx = Mathf.Cos(ang) * rx * j;
                float bz = Mathf.Sin(ang) * rz * j;
                rimBot[sIdx] = new Vector3(bx, -0.04f, bz);
                rimTop[sIdx] = new Vector3(bx * 0.84f, 0.14f + 0.06f * SceneryNoise.Hash(sIdx, seed, 19), bz * 0.84f);
            }

            Vector3 topCenter = new Vector3(0f, 0.22f, 0f);
            for (int sIdx = 0; sIdx < sides; sIdx++)
            {
                int nIdx = (sIdx + 1) % sides;
                // Glowing molten edge bevel (rimBot -> rimTop).
                b.AddFlatQuad(rimBot[sIdx], rimTop[sIdx], rimTop[nIdx], rimBot[nIdx],
                    CrustRimGlow, BasaltMid, BasaltMid, CrustRimGlow);
                // Charred dark basalt top crust plate with smooth directional shading.
                Vector3 fMid = (rimTop[sIdx] + rimTop[nIdx]) * 0.5f;
                float sunT = Mathf.Clamp01(0.50f + 0.50f * (fMid.x * 0.74f + fMid.z * 0.67f) / Mathf.Max(0.2f, rx));
                Color topFace = Color.Lerp(BasaltDeep, BasaltMid, sunT);
                b.AddFlatTriangle(topCenter, rimTop[nIdx], rimTop[sIdx], BasaltDeep, topFace, topFace, normalUpBias: 0.35f);
            }

            return b.ToMesh("LavaCrust_" + variant);
        }

        static Mesh BuildSmokingVentCone(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealSmokingVentCone(variant);

            var b = new SceneryMeshBuilder();
            int seed = 84100 + variant * 401;

            const int sides = 8;
            float baseR = 2.45f + variant * 0.45f;
            float topR  = 0.92f + variant * 0.14f;
            float h     = 2.65f + variant * 0.55f;

            var bot = new Vector3[sides];
            var mid = new Vector3[sides];
            var rim = new Vector3[sides];
            var inner = new Vector3[sides];

            for (int sIdx = 0; sIdx < sides; sIdx++)
            {
                float ang = (sIdx / (float)sides) * (Mathf.PI * 2f) + variant * 0.4f;
                float j = 0.84f + 0.30f * SceneryNoise.Hash(sIdx, seed, 7);
                float jagH = (SceneryNoise.Hash(sIdx, seed, 17) - 0.5f) * 0.36f;
                float cx = Mathf.Cos(ang);
                float sz = Mathf.Sin(ang);

                bot[sIdx]   = new Vector3(cx * baseR * j, -0.45f, sz * baseR * j);
                mid[sIdx]   = new Vector3(cx * (baseR * 0.68f) * j, h * 0.46f, sz * (baseR * 0.68f) * j);
                rim[sIdx]   = new Vector3(cx * topR * j, h + jagH, sz * topR * j);
                inner[sIdx] = new Vector3(cx * topR * 0.56f, h - 0.35f, sz * topR * 0.56f);
            }

            for (int sIdx = 0; sIdx < sides; sIdx++)
            {
                int nIdx = (sIdx + 1) % sides;
                Vector3 fMid = (mid[sIdx] + mid[nIdx]) * 0.5f;
                float sunT = Mathf.Clamp01(0.50f + 0.50f * (fMid.x * 0.74f + fMid.z * 0.67f) / Mathf.Max(0.2f, baseR));
                Color cMid = Color.Lerp(BasaltMid, BasaltLight, sunT);
                b.AddFlatQuad(bot[sIdx], mid[sIdx], mid[nIdx], bot[nIdx], BasaltDeep, cMid, cMid, BasaltDeep);
                b.AddFlatQuad(mid[sIdx], rim[sIdx], rim[nIdx], mid[nIdx], cMid, BasaltEmber, BasaltEmber, cMid);
                // Inner crater throat funnel sloping inward toward glowing core!
                b.AddFlatQuad(rim[sIdx], inner[sIdx], inner[nIdx], rim[nIdx], BasaltEmber, CrustRimGlow, CrustRimGlow, BasaltEmber);
            }

            return b.ToMesh("SmokingVent_" + variant);
        }

        static Mesh BuildVentThroatGlow()
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealVentThroatGlow();

            // Small glowing ember disc seated inside the smoking vent crater throat (rendered with MatFactory.Glow).
            var b = new SceneryMeshBuilder();
            const int sides = 7;
            Vector3 center = new Vector3(0f, 0f, 0f);
            var ring = new Vector3[sides];
            for (int sIdx = 0; sIdx < sides; sIdx++)
            {
                float ang = (sIdx / (float)sides) * (Mathf.PI * 2f);
                ring[sIdx] = new Vector3(Mathf.Cos(ang) * 0.62f, -0.05f, Mathf.Sin(ang) * 0.62f);
            }
            for (int sIdx = 0; sIdx < sides; sIdx++)
            {
                int nIdx = (sIdx + 1) % sides;
                b.AddFlatTriangle(center, ring[nIdx], ring[sIdx], Color.white, Color.white, Color.white);
            }
            return b.ToMesh("VentThroatGlow");
        }

        static Mesh BuildStaticSmokePlume(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealStaticSmokePlume(variant);

            var b = new SceneryMeshBuilder();
            int seed = 85100 + variant * 277;

            // Soft billowing volcanic ash-smoke plume built from rounded organic lobes (zero pointy diamonds!).
            Color ashWarm  = new Color(0.56f, 0.26f, 0.16f); // warm ember-lit base ash
            Color ashMid   = new Color(0.36f, 0.33f, 0.37f); // charcoal volcanic smoke
            Color ashLight = new Color(0.58f, 0.56f, 0.60f); // sunlit pale ash top

            float driftX = variant == 0 ? 1.85f : (variant == 1 ? -1.65f : 1.35f);
            float driftZ = variant == 2 ? -1.45f : 1.25f;

            const int puffs = 5;
            for (int p = 0; p < puffs; p++)
            {
                float u = p / (float)(puffs - 1);
                Vector3 center = new Vector3(
                    driftX * u * u + (SceneryNoise.Hash(p, seed, 5) - 0.5f) * 0.45f,
                    0.50f + u * 5.8f,
                    driftZ * u * u + (SceneryNoise.Hash(p, seed, 11) - 0.5f) * 0.45f);
                float rx = Mathf.Lerp(0.62f, 2.05f, u);
                float ry = Mathf.Lerp(0.65f, 1.48f, u);
                float rz = Mathf.Lerp(0.58f, 1.90f, u);
                Color cBot = p == 0 ? ashWarm : Color.Lerp(ashMid, ashLight, u * 0.38f);
                Color cTop = Color.Lerp(ashMid, ashLight, Mathf.Clamp01(u * 0.85f + 0.15f));
                Color cMid = Color.Lerp(cBot, cTop, 0.52f);
                FoliageMeshes.AddOrganicCanopyLobe(b, center, new Vector3(rx, ry, rz),
                    segs: 6, rings: 2, noiseAmp: 0.16f, seed: seed + p * 43,
                    minY: center.y - ry, maxY: center.y + ry,
                    cBot, cMid, cTop);
            }

            return b.ToMesh("SmokePlume_" + variant);
        }

        static Mesh BuildSteamVentPlume(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealSteamVentPlume(variant);

            var b = new SceneryMeshBuilder();
            int seed = 85600 + variant * 317;

            // High-contrast bright pale geothermal steam plume popping cleanly against dark obsidian basalt!
            Color steamBot = new Color(0.70f, 0.74f, 0.78f);
            Color steamMid = new Color(0.84f, 0.87f, 0.90f);
            Color steamTop = new Color(0.93f, 0.95f, 0.97f);

            float driftX = variant == 0 ? 1.55f : (variant == 1 ? -1.40f : 1.05f);
            float driftZ = variant == 1 ? -1.30f : 1.15f;

            const int puffs = 5;
            for (int p = 0; p < puffs; p++)
            {
                float u = p / (float)(puffs - 1);
                Vector3 center = new Vector3(
                    driftX * u * u + (SceneryNoise.Hash(p, seed, 7) - 0.5f) * 0.35f,
                    0.40f + u * 5.2f,
                    driftZ * u * u + (SceneryNoise.Hash(p, seed, 13) - 0.5f) * 0.35f);
                float rx = Mathf.Lerp(0.45f, 1.65f, u);
                float ry = Mathf.Lerp(0.55f, 1.25f, u);
                float rz = Mathf.Lerp(0.45f, 1.55f, u);
                FoliageMeshes.AddOrganicCanopyLobe(b, center, new Vector3(rx, ry, rz),
                    segs: 6, rings: 2, noiseAmp: 0.15f, seed: seed + p * 29,
                    minY: center.y - ry, maxY: center.y + ry,
                    steamBot, steamMid, steamTop);
            }

            return b.ToMesh("SteamPlume_" + variant);
        }

        static Mesh BuildNearFieldLavaPoolRim(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealNearFieldLavaPoolRim(variant);

            var b = new SceneryMeshBuilder();
            int seed = 85900 + variant * 409;

            // Chunky irregular dark obsidian rim rocks cradling a glowing roadside lava pocket!
            int stones = 9;
            float rx = 2.05f + variant * 0.25f;
            float rz = 1.65f + (variant % 2) * 0.28f;

            for (int k = 0; k < stones; k++)
            {
                float ang = (k / (float)stones) * (Mathf.PI * 2f) + variant * 0.4f
                    + (SceneryNoise.Hash(k, seed, 5) - 0.5f) * 0.22f;
                float rMul = 0.90f + 0.22f * SceneryNoise.Hash(k, seed, 11);
                float sx = Mathf.Cos(ang) * rx * rMul;
                float sz = Mathf.Sin(ang) * rz * rMul;
                float stoneR = 0.58f + 0.34f * SceneryNoise.Hash(k, seed, 17);
                float stoneH = 0.42f + 0.48f * SceneryNoise.Hash(k, seed, 23);

                const int sides = 5;
                var botR = new Vector3[sides];
                var topR = new Vector3[sides];
                for (int sIdx = 0; sIdx < sides; sIdx++)
                {
                    float sa = (sIdx / (float)sides) * (Mathf.PI * 2f) + k * 0.7f;
                    float j = 0.78f + 0.36f * SceneryNoise.Hash(k * 7 + sIdx, seed, 31);
                    float dx = Mathf.Cos(sa) * stoneR * j;
                    float dz = Mathf.Sin(sa) * stoneR * j;
                    botR[sIdx] = new Vector3(sx + dx, -0.25f, sz + dz);
                    topR[sIdx] = new Vector3(sx + dx * 0.65f, stoneH, sz + dz * 0.65f);
                }
                Vector3 capC = new Vector3(sx, stoneH + 0.14f, sz);
                for (int sIdx = 0; sIdx < sides; sIdx++)
                {
                    int nIdx = (sIdx + 1) % sides;
                    // Inner rim faces catch warm molten ember bounce; top facets shade smoothly by sun direction.
                    float inwardDot = -(topR[sIdx].x - sx) * sx - (topR[sIdx].z - sz) * sz;
                    Color cBot = inwardDot > 0f ? BasaltEmber : BasaltDeep;
                    float fDx = ((topR[sIdx].x + topR[nIdx].x) * 0.5f) - sx;
                    float fDz = ((topR[sIdx].z + topR[nIdx].z) * 0.5f) - sz;
                    float sunT = Mathf.Clamp01(0.50f + 0.50f * (fDx * 0.74f + fDz * 0.67f) / Mathf.Max(0.15f, stoneR));
                    Color cTop = Color.Lerp(BasaltMid, BasaltLight, sunT);
                    b.AddFlatQuad(botR[sIdx], topR[sIdx], topR[nIdx], botR[nIdx], cBot, cTop, cTop, cBot);
                    b.AddFlatTriangle(capC, topR[nIdx], topR[sIdx], BasaltLight, cTop, cTop, normalUpBias: 0.3f);
                }
            }

            // One tiny floating cooled dark basalt crust shard inside the pool for scale & contrast.
            AddInlineCrustPlate(b, new Vector3(0.28f * (variant - 1), 0.18f, -0.15f), 0.55f, 0.42f, variant * 1.1f, seed + 83);
            return b.ToMesh("NearLavaPoolRim_" + variant);
        }

        static Mesh BuildNearFieldLavaPoolGlow(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealNearFieldLavaPoolGlow(variant);

            var b = new SceneryMeshBuilder();
            int seed = 85900 + variant * 409;

            const int sides = 10;
            float rx = (2.05f + variant * 0.25f) * 0.94f;
            float rz = (1.65f + (variant % 2) * 0.28f) * 0.94f;
            Vector3 center = new Vector3(0f, 0.14f, 0f);
            var ring = new Vector3[sides];
            for (int sIdx = 0; sIdx < sides; sIdx++)
            {
                float ang = (sIdx / (float)sides) * (Mathf.PI * 2f) + variant * 0.4f;
                float j = 0.88f + 0.20f * SceneryNoise.Hash(sIdx, seed, 41);
                ring[sIdx] = new Vector3(Mathf.Cos(ang) * rx * j, 0.12f, Mathf.Sin(ang) * rz * j);
            }
            for (int sIdx = 0; sIdx < sides; sIdx++)
            {
                int nIdx = (sIdx + 1) % sides;
                b.AddFlatTriangle(center, ring[nIdx], ring[sIdx], Color.white, Color.white, Color.white);
            }
            return b.ToMesh("NearLavaPoolGlow_" + variant);
        }

        static Mesh BuildVolcanoGiantFern(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealVolcanoGiantFern(variant);

            var b = new SceneryMeshBuilder();
            int seed = 86100 + variant * 313;

            // Lush vivid tropical volcanic-island giant fern with smooth arched fronds & breeze sway!
            Color fernBase = new Color(0.09f, 0.34f, 0.16f);
            Color fernMid  = new Color(0.18f, 0.58f, 0.22f);
            Color fernTip  = new Color(0.42f, 0.78f, 0.24f);
            Color fernUnder = Color.Lerp(fernBase, Color.black, 0.22f);
            Color coreBark = new Color(0.24f, 0.18f, 0.12f);

            // Smooth mossy fern root crown (alpha = 1).
            FoliageMeshes.AddSmoothCylinder(b, new Vector3(0f, -0.25f, 0f), new Vector3(0f, 0.32f, 0f),
                0.32f, 0.22f, 6, coreBark, fernBase, capTop: true, capBot: false);

            int frondCount = 7 + (variant % 3);
            Vector3 crownCenter = new Vector3(0f, 0.65f, 0f);
            for (int f = 0; f < frondCount; f++)
            {
                bool innerRing = f >= (frondCount - 3);
                float ang = (f / (float)frondCount) * (Mathf.PI * 2f) + variant * 0.55f
                    + (SceneryNoise.Hash(f, seed, 5) - 0.5f) * 0.28f;
                float reach = (innerRing ? 1.55f : 2.35f) + 0.45f * SceneryNoise.Hash(f, seed, 11);
                float archH = (innerRing ? 1.65f : 1.18f) + 0.28f * SceneryNoise.Hash(f, seed, 17);
                float maxW  = innerRing ? 0.44f : 0.62f;
                float tipDrop = innerRing ? 0.42f : -0.15f;

                FoliageMeshes.AddSmoothPalmFrond(b, new Vector3(0f, 0.24f, 0f), ang,
                    reach, archH, tipDrop, maxW, segs: 4, baseSway: 0.06f, tipSway: 0.58f,
                    fernBase, Color.Lerp(fernMid, fernTip, 0.72f), fernUnder, crownCenter);
            }

            return b.ToMesh("GiantFern_" + variant);
        }

        static Mesh BuildVolcanoRopeBridge()
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealVolcanoRopeBridge();

            var b = new SceneryMeshBuilder();
            const int seed = 87100;

            // Decorative sagging suspension rope bridge along local Z = -7.5 .. +7.5 m!
            // Deck starts at Y = +1.85 m on solid basalt bank abutments and sags cleanly to Y = +1.15 m over lava.
            Color plankSun  = new Color(0.56f, 0.37f, 0.22f);
            Color plankDark = new Color(0.32f, 0.20f, 0.12f);
            Color postCol   = new Color(0.42f, 0.26f, 0.15f);
            Color ropeSun   = new Color(0.82f, 0.69f, 0.44f); // golden hemp rope gleams dramatically against dark basalt!
            Color ropeDark  = new Color(0.54f, 0.43f, 0.26f);

            float halfSpan = RopeBridgeSpan * 0.5f; // 7.5 m
            float halfW    = 1.45f;                 // 2.9 m wide bridge
            float deckEndY = 1.85f;
            float sagAmt   = 0.72f;

            // 1. Solid stepped basalt bank anchor footings + stout timber anchor posts at both bridge ends!
            float[] endZs = { -halfSpan, halfSpan };
            for (int eIdx = 0; eIdx < endZs.Length; eIdx++)
            {
                float ez = endZs[eIdx];
                // Chunky black basalt abutment masonry sinking deep (-2.4 m) into sloped river banks.
                AddBox(b, new Vector3(0f, -0.35f, ez + (eIdx == 0 ? -0.95f : 0.95f)),
                    new Vector3(4.1f, 4.25f, 2.3f), BasaltMid, BasaltDeep, BasaltLight);
                // Timber entry ramp sill.
                AddBox(b, new Vector3(0f, deckEndY - 0.12f, ez + (eIdx == 0 ? -0.35f : 0.35f)),
                    new Vector3(3.2f, 0.28f, 0.95f), plankSun, plankDark, plankSun);

                // Twin vertical timber anchor posts + overhead timber cross-tie beam.
                float[] sideXs = { -halfW - 0.18f, halfW + 0.18f };
                for (int sIdx = 0; sIdx < sideXs.Length; sIdx++)
                {
                    float sx = sideXs[sIdx];
                    AddBox(b, new Vector3(sx, deckEndY + 1.15f, ez),
                        new Vector3(0.34f, 2.95f, 0.34f), postCol, plankDark, plankSun);
                    // Guy-rope angled back into the basalt bank abutment.
                    Vector3 postTop = new Vector3(sx, deckEndY + 2.35f, ez);
                    Vector3 anchorP = new Vector3(sx * 1.08f, deckEndY - 0.15f, ez + (eIdx == 0 ? -1.85f : 1.85f));
                    GreenWorldMeshes.AddOrientedBeam(b, postTop, anchorP, 0.065f, 0.065f, ropeDark, ropeSun, Vector3.up);
                }
            }

            // 2. Sagging twin catenary handrail cables, twin deck cables, and vertical rope droppers!
            const int cableSegs = 12;
            float[] railXs = { -halfW - 0.16f, halfW + 0.16f };
            for (int side = 0; side < 2; side++)
            {
                float rx = railXs[side];
                Vector3 prevHand = Vector3.zero;
                Vector3 prevDeck = Vector3.zero;

                for (int cIdx = 0; cIdx <= cableSegs; cIdx++)
                {
                    float u = cIdx / (float)cableSegs;
                    float zPos = Mathf.Lerp(-halfSpan, halfSpan, u);
                    float sag = Mathf.Sin(u * Mathf.PI) * sagAmt;
                    Vector3 curDeck = new Vector3(rx * 0.90f, deckEndY - sag, zPos);
                    Vector3 curHand = new Vector3(rx, deckEndY + 2.15f - sag * 1.48f, zPos);

                    if (cIdx > 0)
                    {
                        GreenWorldMeshes.AddOrientedBeam(b, prevHand, curHand, 0.075f, 0.075f, ropeDark, ropeSun, Vector3.up);
                        GreenWorldMeshes.AddOrientedBeam(b, prevDeck, curDeck, 0.085f, 0.085f, ropeDark, ropeSun, Vector3.up);
                    }
                    // Vertical rope hanger tying handrail down to deck cable!
                    if (cIdx > 0 && cIdx < cableSegs)
                    {
                        GreenWorldMeshes.AddOrientedBeam(b, curDeck, curHand, 0.042f, 0.042f, ropeDark, ropeSun, Vector3.forward);
                    }
                    prevHand = curHand;
                    prevDeck = curDeck;
                }
            }

            // 3. Weathered wooden suspension planks following the catenary curve!
            const int plankCount = 19;
            for (int pIdx = 0; pIdx < plankCount; pIdx++)
            {
                float u = (pIdx + 0.5f) / plankCount;
                float zPos = Mathf.Lerp(-halfSpan + 0.25f, halfSpan - 0.25f, u);
                float sag = Mathf.Sin(u * Mathf.PI) * sagAmt;
                float py = deckEndY - sag + 0.06f;
                float wobbleX = (SceneryNoise.Hash(pIdx, seed, 7) - 0.5f) * 0.16f;
                float tiltY   = (SceneryNoise.Hash(pIdx, seed, 13) - 0.5f) * 0.08f;
                Color pTop = (pIdx % 3 == 0) ? Color.Lerp(plankDark, plankSun, 0.65f) : plankSun;

                Vector3 pL = new Vector3(-halfW + wobbleX, py - tiltY, zPos);
                Vector3 pR = new Vector3( halfW + wobbleX, py + tiltY, zPos);
                GreenWorldMeshes.AddOrientedBeam(b, pL, pR, 0.28f, 0.06f, plankDark, pTop, Vector3.up);
            }

            return b.ToMesh("VolcanoRopeBridge");
        }

        static Mesh BuildVolcanoWallBay(int variant, bool glowPass)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealVolcanoWallBay(variant, glowPass);

            var b = new SceneryMeshBuilder();
            int seed = 88100 + variant * 419;

            // Paired 4.5 m track barrier bay along local Z = 0..4.5 m:
            //   - glowPass == false: irregular chunky black basalt blocks.
            //   - glowPass == true:  sparse irregular jagged random-walk lava cracks (NEVER H-shapes or ladders!).
            float len = VolcanoWallBayLength;
            const int blockCols = 4;
            float colW = len / blockCols;

            if (!glowPass)
            {
                for (int cIdx = 0; cIdx < blockCols; cIdx++)
                {
                    float zMid = (cIdx + 0.5f) * colW;
                    float topH = 1.48f + (SceneryNoise.Hash(cIdx, seed, 11) - 0.5f) * 0.30f;
                    float xShift = (SceneryNoise.Hash(cIdx, seed, 17) - 0.5f) * 0.10f;
                    float thick = 0.72f + (SceneryNoise.Hash(cIdx, seed, 23) - 0.5f) * 0.14f;
                    Color sideCol = (cIdx & 1) == 0 ? BasaltMid : BasaltDeep;
                    AddBox(b,
                        new Vector3(0.06f + xShift, (topH - 0.25f) * 0.5f, zMid),
                        new Vector3(thick, topH + 0.25f, colW - 0.04f),
                        sideCol, BasaltDeep, BasaltLight);
                }

                return b.ToMesh("BasaltWallBay_" + variant);
            }
            else
            {
                // Only 1-2 blocks per bay get a unique jagged random-walk fracture (never grids or H-shapes!).
                int crackBlock = Mod(variant * 2 + 1, blockCols);
                float z0 = crackBlock * colW + 0.18f;
                float z1 = (crackBlock + 1) * colW - 0.18f;
                AddFaceJaggedCrackWalk(b,
                    faceOrigin: new Vector3(-0.34f, 0.15f, z0),
                    uAxis: Vector3.forward,
                    vAxis: Vector3.up,
                    faceNormal: Vector3.left,
                    uSpan: z1 - z0,
                    vSpan: 1.25f,
                    seed: seed + crackBlock * 97);

                return b.ToMesh("WallCracksBay_" + variant);
            }
        }

        /// <summary>
        /// Emits a unique, irregular jagged random-walk lava fracture (with optional single asymmetric
        /// tapering branch) seated slightly proud of a basalt wall face. Never creates vertical/horizontal
        /// grid bars, H-shapes, or ladder-like glyphs.
        /// </summary>
        internal static void AddFaceJaggedCrackWalk(SceneryMeshBuilder b, Vector3 faceOrigin,
                                                    Vector3 uAxis, Vector3 vAxis, Vector3 faceNormal,
                                                    float uSpan, float vSpan, int seed)
        {
            if (uSpan < 0.35f || vSpan < 0.35f) return;

            // Start somewhere along the lower or diagonal side edge and walk diagonally across the rock face!
            float startU = uSpan * (0.14f + 0.72f * SceneryNoise.Hash(seed, 3, 11));
            float startV = vSpan * (0.04f + 0.22f * SceneryNoise.Hash(seed, 7, 19));

            // Always pick a distinctly diagonal initial heading (25..62 deg left or right of up, NEVER 0 or 90 deg!).
            float dirSign = (SceneryNoise.Hash(seed, 11, 23) >= 0.5f) ? 1f : -1f;
            float heading = Mathf.PI * 0.5f + dirSign * Mathf.Lerp(0.42f, 1.05f, SceneryNoise.Hash(seed, 13, 29));

            int steps = 5 + ((seed & 3) % 3); // 5..7 jagged kinks
            float stepLen = Mathf.Min(uSpan, vSpan) * (0.20f + 0.06f * SceneryNoise.Hash(seed, 17, 31));
            float baseHalfW = 0.036f + 0.016f * SceneryNoise.Hash(seed, 19, 37);

            float curU = startU;
            float curV = startV;
            Vector3 prevPt = faceOrigin + uAxis * curU + vAxis * curV + faceNormal * 0.022f;

            bool hasBranch = SceneryNoise.Hash(seed, 23, 41) > 0.35f;
            int branchAtStep = 2 + (Mathf.Abs(seed) % 2);
            float branchU = curU;
            float branchV = curV;
            float branchHead = heading;
            bool capturedBranch = false;

            bool real = SceneryMeshBuilder.BakeSurfaces;
            if (real) SetSurf(b, RealLook.CrackedEarth, 0f, false, 0f);
            Color hotCore = new Color(1.00f, 0.92f, 0.56f);
            Color hotMid  = new Color(0.92f, 0.46f, 0.14f);
            Color hotTip  = new Color(0.46f, 0.14f, 0.04f);

            for (int s = 0; s < steps; s++)
            {
                // Sharp irregular angular kink each step so the fissure looks like shattered volcanic rock.
                float kink = (SceneryNoise.Hash(seed, 43 + s * 7, 53) - 0.5f) * 1.15f;
                // Alternate kink polarity slightly so cracks zig-zag organically instead of circling back.
                float zig = ((s & 1) == 0 ? 1f : -1f) * (0.22f + 0.26f * SceneryNoise.Hash(seed, 61 + s, 71));
                heading = Mathf.Clamp(heading + kink * 0.55f + zig, 0.25f, Mathf.PI - 0.25f);

                float lenS = stepLen * (0.72f + 0.58f * SceneryNoise.Hash(seed, 79 + s * 5, 83));
                float nextU = Mathf.Clamp(curU + Mathf.Cos(heading) * lenS, 0.06f, uSpan - 0.06f);
                float nextV = Mathf.Clamp(curV + Mathf.Sin(heading) * lenS, 0.05f, vSpan - 0.06f);

                Vector3 nextPt = faceOrigin + uAxis * nextU + vAxis * nextV + faceNormal * 0.022f;
                float t0 = s / (float)steps;
                float t1 = (s + 1) / (float)steps;
                float w0 = baseHalfW * Mathf.Lerp(1.05f, 0.22f, t0);
                float w1 = baseHalfW * Mathf.Lerp(1.05f, 0.14f, t1);

                Color c0 = real ? Color.Lerp(hotCore, hotTip, t0 * t0) : Color.white;
                Color c1 = real ? Color.Lerp(hotCore, hotTip, t1 * t1) : Color.white;
                EmitCrackSegment(b, prevPt, nextPt, faceNormal, w0, w1, c0, c1);

                if (hasBranch && !capturedBranch && s == branchAtStep)
                {
                    branchU = nextU;
                    branchV = nextV;
                    // Fork decisively away from the main trunk at 35..65 deg and NEVER rejoin!
                    float forkSign = (SceneryNoise.Hash(seed, 97, 101) >= 0.5f) ? 1f : -1f;
                    branchHead = heading + forkSign * Mathf.Lerp(0.62f, 1.12f, SceneryNoise.Hash(seed, 103, 107));
                    capturedBranch = true;
                }

                curU = nextU;
                curV = nextV;
                prevPt = nextPt;
                if (nextV >= vSpan - 0.08f || nextU <= 0.08f || nextU >= uSpan - 0.08f)
                    break;
            }

            if (capturedBranch)
            {
                int bSteps = 2 + (Mathf.Abs(seed >> 2) % 2); // 2..3 short tapering fork segments
                float bCurU = branchU;
                float bCurV = branchV;
                Vector3 bPrev = faceOrigin + uAxis * bCurU + vAxis * bCurV + faceNormal * 0.022f;
                float bHead = branchHead;

                for (int bs = 0; bs < bSteps; bs++)
                {
                    bHead += (SceneryNoise.Hash(seed, 131 + bs * 11, 137) - 0.5f) * 0.72f;
                    float bLen = stepLen * (0.56f + 0.34f * SceneryNoise.Hash(seed, 149 + bs, 151));
                    float bNextU = Mathf.Clamp(bCurU + Mathf.Cos(bHead) * bLen, 0.06f, uSpan - 0.06f);
                    float bNextV = Mathf.Clamp(bCurV + Mathf.Sin(bHead) * bLen, 0.05f, vSpan - 0.06f);
                    Vector3 bNext = faceOrigin + uAxis * bNextU + vAxis * bNextV + faceNormal * 0.022f;

                    float w0 = baseHalfW * Mathf.Lerp(0.58f, 0.14f, bs / (float)bSteps);
                    float w1 = baseHalfW * Mathf.Lerp(0.58f, 0.08f, (bs + 1) / (float)bSteps);
                    Color bc0 = real ? Color.Lerp(hotMid, hotTip, bs / (float)bSteps) : Color.white;
                    Color bc1 = real ? Color.Lerp(hotMid, hotTip, (bs + 1) / (float)bSteps) : Color.white;
                    EmitCrackSegment(b, bPrev, bNext, faceNormal, w0, w1, bc0, bc1);

                    bCurU = bNextU;
                    bCurV = bNextV;
                    bPrev = bNext;
                }
            }
            if (real) SetSurf(b, 0);
        }

        static void EmitCrackSegment(SceneryMeshBuilder b, Vector3 a, Vector3 c, Vector3 faceNormal,
                                     float wA, float wC, Color colA, Color colC)
        {
            Vector3 seg = c - a;
            if (seg.sqrMagnitude < 0.0004f) return;
            Vector3 perp = Vector3.Cross(faceNormal, seg.normalized);
            if (perp.sqrMagnitude < 1e-4f) return;
            perp.Normalize();

            Vector3 v0 = a - perp * wA;
            Vector3 v1 = c - perp * wC;
            Vector3 v2 = c + perp * wC;
            Vector3 v3 = a + perp * wA;

            Vector3 triN = Vector3.Cross(v1 - v0, v2 - v0);
            if (Vector3.Dot(triN, faceNormal) >= 0f)
                b.AddFlatQuad(v0, v1, v2, v3, colA, colC, colC, colA);
            else
                b.AddFlatQuad(v0, v3, v2, v1, colA, colA, colC, colC);
        }

        // =====================================================================================
        //  3. DYNAMIC GLOWING LAVA RIVER & FLOATING COOLED CRUST BUILDERS
        // =====================================================================================

        /// <summary>
        /// Builds the continuous sunken molten lava ribbon along a <see cref="BiomeWorldLayout.LavaRiverPath"/>
        /// (rendered with <see cref="MatFactory.Glow"/> so it blooms richly).
        /// </summary>
        public static Mesh BuildLavaRiverMesh(BiomeWorldLayout.LavaRiverPath river)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealLavaRiverMesh(river);

            var b = new SceneryMeshBuilder();
            if (river.Points == null || river.Points.Length < 2) return b.ToMesh("LavaRiverGlow");

            var pts = river.Points;
            int n = pts.Length;
            float halfW = river.HalfWidth * 1.24f; // tucked slightly beneath carved basalt riverbanks

            var leftV  = new Vector3[n];
            var rightV = new Vector3[n];

            for (int i = 0; i < n; i++)
            {
                Vector3 tang = i == 0
                    ? (pts[1] - pts[0])
                    : (i == n - 1 ? (pts[n - 1] - pts[n - 2]) : (pts[i + 1] - pts[i - 1]));
                tang.y = 0f;
                if (tang.sqrMagnitude < 0.001f) tang = Vector3.forward;
                tang.Normalize();
                Vector3 right = Vector3.Cross(Vector3.up, tang).normalized;

                // Slight organic width ripple along the lava stream.
                float wMul = 0.88f + 0.24f * Mathf.Sin(i * 0.85f);
                float surfY = pts[i].y - 0.50f;
                leftV[i]  = new Vector3(pts[i].x - right.x * halfW * wMul, surfY, pts[i].z - right.z * halfW * wMul);
                rightV[i] = new Vector3(pts[i].x + right.x * halfW * wMul, surfY, pts[i].z + right.z * halfW * wMul);
            }

            for (int i = 0; i < n - 1; i++)
            {
                AddUpwardQuadAuto(b, leftV[i], leftV[i + 1], rightV[i + 1], rightV[i],
                    Color.white, Color.white, Color.white, Color.white);
            }

            return b.ToMesh("LavaRiverGlow");
        }

        /// <summary>
        /// Builds cooled dark basalt crust plates floating atop the glowing lava river plus scorched
        /// bank stones along its edges (single SceneryLit mesh).
        /// </summary>
        public static Mesh BuildLavaRiverCrustMesh(BiomeWorldLayout.LavaRiverPath river, int seed)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealLavaRiverCrustMesh(river, seed);

            var b = new SceneryMeshBuilder();
            if (river.Points == null || river.Points.Length < 2) return b.ToMesh("LavaRiverCrust");

            var pts = river.Points;
            int n = pts.Length;
            for (int i = 0; i < n - 1; i++)
            {
                Vector3 a = pts[i];
                Vector3 c = pts[i + 1];
                Vector3 seg = c - a;
                float segLen = seg.magnitude;
                if (segLen < 0.5f) continue;
                Vector3 tang = new Vector3(seg.x, 0f, seg.z).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, tang).normalized;

                int steps = Mathf.Max(1, Mathf.RoundToInt(segLen / 5.5f));
                for (int sIdx = 0; sIdx < steps; sIdx++)
                {
                    float u = (sIdx + 0.5f) / steps;
                    Vector3 p = Vector3.Lerp(a, c, u);
                    float lat = (SceneryNoise.Hash(i * 19 + sIdx, seed, 7) - 0.5f) * river.HalfWidth * 0.95f;
                    Vector3 platePos = new Vector3(p.x + right.x * lat, p.y - 0.44f, p.z + right.z * lat);
                    float rx = 1.10f + SceneryNoise.Hash(i * 19 + sIdx, seed, 13) * 1.15f;
                    float rz = 0.85f + SceneryNoise.Hash(i * 19 + sIdx, seed, 23) * 0.95f;
                    float yaw = SceneryNoise.Hash(i * 19 + sIdx, seed, 31) * Mathf.PI * 2f;
                    AddInlineCrustPlate(b, platePos, rx, rz, yaw, seed + i * 29 + sIdx);
                }
            }

            return b.ToMesh("LavaRiverCrust");
        }

        /// <summary>
        /// Builds floating cooled dark basalt crust islands atop a glowing lava pool (SceneryLit).
        /// </summary>
        public static Mesh BuildLavaPoolCrustMesh(BiomeWorldLayout.BasinSite pool, int seed)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealLavaPoolCrustMesh(pool, seed);

            var b = new SceneryMeshBuilder();
            int plateCount = 5;
            for (int k = 0; k < plateCount; k++)
            {
                float ang = (k / (float)plateCount) * (Mathf.PI * 2f) + SceneryNoise.Hash(k, seed, 7) * 0.7f;
                float distFrac = k == 0 ? 0.14f : (0.34f + 0.34f * SceneryNoise.Hash(k, seed, 13));
                Vector3 pos = BiomeWorldLayout.BasinWorldPoint(pool,
                    Mathf.Cos(ang) * pool.RadiusX * distFrac,
                    Mathf.Sin(ang) * pool.RadiusZ * distFrac,
                    pool.SurfaceY + 0.055f);
                float rx = 1.65f + SceneryNoise.Hash(k, seed, 19) * 1.65f;
                float rz = 1.30f + SceneryNoise.Hash(k, seed, 29) * 1.30f;
                float yaw = SceneryNoise.Hash(k, seed, 37) * Mathf.PI * 2f;
                AddInlineCrustPlate(b, pos, rx, rz, yaw, seed + k * 41);
            }
            return b.ToMesh("LavaPoolCrust");
        }

        static void AddInlineCrustPlate(SceneryMeshBuilder b, Vector3 center, float rx, float rz, float yaw, int seed)
        {
            const int sides = 6;
            float cosY = Mathf.Cos(yaw);
            float sinY = Mathf.Sin(yaw);
            var rimBot = new Vector3[sides];
            var rimTop = new Vector3[sides];

            for (int sIdx = 0; sIdx < sides; sIdx++)
            {
                float ang = (sIdx / (float)sides) * (Mathf.PI * 2f);
                float j = 0.74f + 0.40f * SceneryNoise.Hash(sIdx, seed, 11);
                float lx = Mathf.Cos(ang) * rx * j;
                float lz = Mathf.Sin(ang) * rz * j;
                float wx = lx * cosY - lz * sinY;
                float wz = lx * sinY + lz * cosY;
                rimBot[sIdx] = new Vector3(center.x + wx, center.y - 0.03f, center.z + wz);
                rimTop[sIdx] = new Vector3(center.x + wx * 0.84f, center.y + 0.14f, center.z + wz * 0.84f);
            }

            Vector3 topC = center + new Vector3(0f, 0.21f, 0f);
            for (int sIdx = 0; sIdx < sides; sIdx++)
            {
                int nIdx = (sIdx + 1) % sides;
                b.AddFlatQuad(rimBot[sIdx], rimTop[sIdx], rimTop[nIdx], rimBot[nIdx],
                    CrustRimGlow, BasaltMid, BasaltMid, CrustRimGlow);
                Vector3 fMid = (rimTop[sIdx] + rimTop[nIdx]) * 0.5f - center;
                float sunT = Mathf.Clamp01(0.50f + 0.50f * (fMid.x * 0.74f + fMid.z * 0.67f) / Mathf.Max(0.2f, rx));
                Color topFace = Color.Lerp(BasaltDeep, BasaltMid, sunT);
                b.AddFlatTriangle(topC, rimTop[nIdx], rimTop[sIdx], BasaltDeep, topFace, topFace, normalUpBias: 0.35f);
            }
        }

        // =====================================================================================
        //  BOX & WINDING HELPERS (always outward-facing for SceneryLit Cull Back)
        // =====================================================================================

        static void AddBox(SceneryMeshBuilder b, Vector3 center, Vector3 size,
                           Color sideTop, Color sideBot, Color topCol)
        {
            Vector3 h = size * 0.5f;
            GreenWorldMeshes.AddAxisBox(b,
                center.x - h.x, center.x + h.x,
                center.y - h.y, center.y + h.y,
                center.z - h.z, center.z + h.z,
                sideBot, sideTop, topCol);
        }

        static void AddUpwardQuadAuto(SceneryMeshBuilder b, Vector3 a0, Vector3 a1, Vector3 b1, Vector3 b0,
                                      Color ca0, Color ca1, Color cb1, Color cb0)
        {
            if (Vector3.Cross(a1 - a0, b1 - a0).y >= 0f)
                b.AddFlatQuad(a0, a1, b1, b0, ca0, ca1, cb1, cb0);
            else
                b.AddFlatQuad(a0, b0, b1, a1, ca0, cb0, cb1, ca1);
        }

        static void AddOutwardQuad(SceneryMeshBuilder b, Vector3 v0, Vector3 v1, Vector3 v2, Vector3 v3,
                                   Vector3 refCenter, Color c0, Color c1, Color c2, Color c3, float upBias)
        {
            Vector3 faceCenter = (v0 + v1 + v2 + v3) * 0.25f;
            Vector3 n = Vector3.Cross(v1 - v0, v2 - v0);
            if (Vector3.Dot(n, faceCenter - refCenter) >= 0f)
                b.AddFlatQuad(v0, v1, v2, v3, c0, c1, c2, c3, upBias);
            else
                b.AddFlatQuad(v0, v3, v2, v1, c0, c3, c2, c1, upBias);
        }

        static void AddOutwardTri(SceneryMeshBuilder b, Vector3 v0, Vector3 v1, Vector3 v2,
                                  Vector3 refCenter, Color c0, Color c1, Color c2)
        {
            Vector3 faceCenter = (v0 + v1 + v2) / 3f;
            Vector3 n = Vector3.Cross(v1 - v0, v2 - v0);
            if (Vector3.Dot(n, faceCenter - refCenter) >= 0f)
                b.AddFlatTriangle(v0, v1, v2, c0, c1, c2);
            else
                b.AddFlatTriangle(v0, v2, v1, c0, c2, c1);
        }

        // =====================================================================================
        //  4. REAL-LOOK SHARED HELPERS & PALETTES (used ONLY when BakeSurfaces is true)
        // =====================================================================================

        static readonly Vector3 AlpineSunDir = new Vector3(0.56f, 0.58f, 0.59f).normalized;

        // Frost Peak real palette: crisp sunlit snow + cool alpine blue shadow, grey granite, deep layered ice.
        static readonly Color RealSnowSun       = new Color(0.95f, 0.97f, 0.99f);
        static readonly Color RealSnowMid       = new Color(0.84f, 0.89f, 0.95f);
        static readonly Color RealSnowShd       = new Color(0.67f, 0.77f, 0.88f);
        static readonly Color RealSnowDeep      = new Color(0.50f, 0.64f, 0.80f);

        static readonly Color RealGreyRockDark  = new Color(0.24f, 0.26f, 0.30f);
        static readonly Color RealGreyRockMid   = new Color(0.41f, 0.44f, 0.48f);
        static readonly Color RealGreyRockLight = new Color(0.58f, 0.61f, 0.65f);

        static readonly Color RealIceCrack      = new Color(0.11f, 0.34f, 0.62f); // deep sapphire strictly inside recessed cracks
        static readonly Color RealIceDeep       = new Color(0.32f, 0.67f, 0.78f); // shadowed glacier turquoise base
        static readonly Color RealIceMid        = new Color(0.56f, 0.87f, 0.91f); // bright light turquoise fractured ice body
        static readonly Color RealIceFrost      = new Color(0.76f, 0.94f, 0.97f); // frosted upper ice
        static readonly Color RealIceThinEdge   = new Color(0.86f, 0.98f, 0.99f); // bright pale aqua at thin bevelled edges

        // Ember Ridge & Ash real palette: dark grey-brown basalt, ash grey, blackbody lava & bounce light.
        static readonly Color RealBasaltBlack   = new Color(0.075f, 0.072f, 0.074f);
        static readonly Color RealBasaltDark    = new Color(0.115f, 0.108f, 0.110f);
        static readonly Color RealBasaltMid     = new Color(0.165f, 0.155f, 0.155f);
        static readonly Color RealBasaltEdge    = new Color(0.215f, 0.202f, 0.200f);
        static readonly Color RealAshDark       = new Color(0.16f, 0.15f, 0.17f);
        static readonly Color RealAshMid        = new Color(0.27f, 0.26f, 0.28f);
        static readonly Color RealAshLight      = new Color(0.39f, 0.38f, 0.40f);
        static readonly Color RealLavaBounceHot = new Color(0.92f, 0.36f, 0.08f);
        static readonly Color RealLavaBounceDim = new Color(0.50f, 0.17f, 0.05f);
        static readonly Color RealLavaCore      = new Color(1.00f, 0.94f, 0.62f);
        static readonly Color RealLavaFlowMid   = new Color(0.86f, 0.44f, 0.13f);
        static readonly Color RealLavaEdgeCool  = new Color(0.30f, 0.08f, 0.03f);

        static void AddSmoothWrappedCylinder(SceneryMeshBuilder b, Vector3 botCenter, Vector3 topCenter,
                                             float rBot, float rTop, int segs,
                                             Color colBot, Color colTop, bool capTop, bool capBot,
                                             float vOffset = 0f, int capSurface = -1, Color? capColor = null)
        {
            Vector3 axis = topCenter - botCenter;
            float len = axis.magnitude;
            if (len < 1e-5f) return;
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
                bot[j] = botCenter + dir * rBot;
                top[j] = topCenter + dir * rTop;
            }

            float circ = Mathf.Max(0.22f, Mathf.PI * (rBot + rTop));
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                float u0 = (j / (float)segs) * circ;
                float u1 = ((j + 1) / (float)segs) * circ;
                b.AddSmoothQuadWithUV(
                    bot[j], top[j], top[jNext], bot[jNext],
                    dirs[j], dirs[j], dirs[jNext], dirs[jNext],
                    colBot, colTop, colTop, colBot,
                    new Vector2(u0, vOffset), new Vector2(u0, vOffset + len),
                    new Vector2(u1, vOffset + len), new Vector2(u1, vOffset));
            }

            if (capTop || capBot)
            {
                int prevSurf = b.Surface;
                float prevTint = b.SurfaceTint;
                bool prevTurn = b.SurfaceTurn;
                float prevShade = b.SurfaceShade;
                if (capSurface >= 0)
                    SetSurf(b, capSurface, 0.45f, false, 0.08f);
                Color cTopCap = capColor ?? colTop;
                Color cBotCap = capColor ?? colBot;

                if (capTop)
                {
                    for (int j = 0; j < segs; j++)
                    {
                        int jNext = (j + 1) % segs;
                        b.AddFlatTriangle(topCenter, top[jNext], top[j], cTopCap, cTopCap, cTopCap);
                    }
                }
                if (capBot)
                {
                    for (int j = 0; j < segs; j++)
                    {
                        int jNext = (j + 1) % segs;
                        b.AddFlatTriangle(botCenter, bot[j], bot[jNext], cBotCap, cBotCap, cBotCap);
                    }
                }
                SetSurf(b, prevSurf, prevTint, prevTurn, prevShade);
            }
        }

        static void AddNormalSnowRockQuad(SceneryMeshBuilder b, Vector3 v0, Vector3 v1, Vector3 v2, Vector3 v3,
                                          int rockSurface, float rockTint, float rockShade, bool forceOutward, Vector3 refCenter)
        {
            Vector3 n = Vector3.Cross(v1 - v0, v2 - v0);
            if (forceOutward)
            {
                Vector3 fc = (v0 + v1 + v2 + v3) * 0.25f;
                if (Vector3.Dot(n, fc - refCenter) < 0f)
                {
                    Vector3 tmp = v1; v1 = v3; v3 = tmp;
                    n = -n;
                }
            }
            float mag = n.magnitude;
            n = mag > 1e-6f ? n / mag : Vector3.up;
            float sun = Mathf.Clamp01(Vector3.Dot(n, AlpineSunDir) * 0.56f + 0.46f);

            if (n.y >= 0.60f)
            {
                SetSurf(b, RealLook.Snow, 0.30f, false, Mathf.Lerp(0.16f, 0f, sun));
                Color sc = Color.Lerp(RealSnowShd, RealSnowSun, sun);
                b.AddFlatQuad(v0, v1, v2, v3, sc, sc, sc, sc, normalUpBias: 0.18f);
            }
            else if (n.y >= 0.44f)
            {
                float t = (n.y - 0.44f) / 0.16f;
                SetSurf(b, RealLook.PatchySnow, 0.34f, false, Mathf.Lerp(0.24f, 0.04f, sun));
                Color cBot = Color.Lerp(RealGreyRockMid, RealSnowMid, t * 0.55f + 0.15f);
                Color cTop = Color.Lerp(RealGreyRockLight, RealSnowSun, t * 0.72f + 0.20f);
                b.AddFlatQuad(v0, v1, v2, v3, cBot, cTop, cTop, cBot);
            }
            else
            {
                float sh = Mathf.Clamp01(rockShade + (n.y < -0.05f ? 0.32f : (1f - sun) * 0.24f));
                SetSurf(b, rockSurface, rockTint, false, sh);
                Color cBot = Color.Lerp(RealGreyRockDark, RealGreyRockMid, sun * 0.65f);
                Color cTop = Color.Lerp(RealGreyRockMid, RealGreyRockLight, sun);
                b.AddFlatQuad(v0, v1, v2, v3, cBot, cTop, cTop, cBot);
            }
        }

        static void AddNormalSnowRockTri(SceneryMeshBuilder b, Vector3 v0, Vector3 v1, Vector3 v2,
                                         int rockSurface, float rockTint, float rockShade, bool forceOutward, Vector3 refCenter)
        {
            Vector3 n = Vector3.Cross(v1 - v0, v2 - v0);
            if (forceOutward)
            {
                Vector3 fc = (v0 + v1 + v2) / 3f;
                if (Vector3.Dot(n, fc - refCenter) < 0f)
                {
                    Vector3 tmp = v1; v1 = v2; v2 = tmp;
                    n = -n;
                }
            }
            float mag = n.magnitude;
            n = mag > 1e-6f ? n / mag : Vector3.up;
            float sun = Mathf.Clamp01(Vector3.Dot(n, AlpineSunDir) * 0.56f + 0.46f);

            if (n.y >= 0.58f)
            {
                SetSurf(b, RealLook.Snow, 0.30f, false, Mathf.Lerp(0.16f, 0f, sun));
                Color sc = Color.Lerp(RealSnowShd, RealSnowSun, sun);
                b.AddFlatTriangle(v0, v1, v2, sc, sc, sc, normalUpBias: 0.20f);
            }
            else if (n.y >= 0.42f)
            {
                SetSurf(b, RealLook.PatchySnow, 0.34f, false, Mathf.Lerp(0.22f, 0.04f, sun));
                Color pc = Color.Lerp(RealGreyRockMid, RealSnowMid, 0.48f + sun * 0.25f);
                b.AddFlatTriangle(v0, v1, v2, pc, pc, pc);
            }
            else
            {
                float sh = Mathf.Clamp01(rockShade + (n.y < -0.05f ? 0.30f : (1f - sun) * 0.22f));
                SetSurf(b, rockSurface, rockTint, false, sh);
                Color rc = Color.Lerp(RealGreyRockDark, RealGreyRockLight, sun);
                b.AddFlatTriangle(v0, v1, v2, rc, rc, rc);
            }
        }

        static void AddNormalSnowIceTri(SceneryMeshBuilder b, Vector3 v0, Vector3 v1, Vector3 v2, Vector3 refCenter)
        {
            Vector3 n = Vector3.Cross(v1 - v0, v2 - v0);
            Vector3 fc = (v0 + v1 + v2) / 3f;
            if (Vector3.Dot(n, fc - refCenter) < 0f)
            {
                Vector3 tmp = v1; v1 = v2; v2 = tmp;
                n = -n;
            }
            float mag = n.magnitude;
            n = mag > 1e-6f ? n / mag : Vector3.up;
            float sun = Mathf.Clamp01(Vector3.Dot(n, AlpineSunDir) * 0.56f + 0.46f);

            if (n.y >= 0.56f)
            {
                SetSurf(b, RealLook.Snow, 0.30f, false, Mathf.Lerp(0.14f, 0f, sun));
                Color sc = Color.Lerp(RealSnowShd, RealSnowSun, sun);
                b.AddFlatTriangle(v0, v1, v2, sc, sc, sc, normalUpBias: 0.18f);
            }
            else
            {
                SetSurf(b, RealLook.Ice, 0.42f, false, Mathf.Lerp(0.20f, 0.04f, sun));
                Color ic = Color.Lerp(RealIceMid, RealIceFrost, sun);
                b.AddFlatTriangle(v0, v1, v2, ic, ic, ic);
            }
        }

        static void AddChippedStoneBlock(SceneryMeshBuilder b, Vector3 center, Vector3 size, int seed,
                                         Color sideBot, Color sideTop, Color topCol, float chipAmt = 0.08f)
        {
            Vector3 h = size * 0.5f;
            var corners = new Vector3[8];
            int idx = 0;
            for (int iy = -1; iy <= 1; iy += 2)
            {
                for (int iz = -1; iz <= 1; iz += 2)
                {
                    for (int ix = -1; ix <= 1; ix += 2)
                    {
                        float jx = (SceneryNoise.Hash(idx, seed, 3) - 0.5f) * 2f * chipAmt * size.x;
                        float jy = iy > 0 ? (SceneryNoise.Hash(idx, seed, 7) - 0.5f) * chipAmt * size.y : 0f;
                        float jz = (SceneryNoise.Hash(idx, seed, 11) - 0.5f) * 2f * chipAmt * size.z;
                        float topTaper = iy > 0 ? 0.94f : 1.0f;
                        corners[idx++] = center + new Vector3(ix * h.x * topTaper + jx, iy * h.y + jy, iz * h.z * topTaper + jz);
                    }
                }
            }
            // indices: 0=(-,-,-), 1=(+,-,-), 2=(-,-,+), 3=(+,-,+), 4=(-,+,-), 5=(+,+,-), 6=(-,+,+), 7=(+,+,+)
            AddOutwardQuad(b, corners[4], corners[6], corners[7], corners[5], center, topCol, topCol, topCol, topCol, 0.12f);
            AddOutwardQuad(b, corners[1], corners[5], corners[7], corners[3], center, sideBot, sideTop, sideTop, sideBot, 0f);
            AddOutwardQuad(b, corners[2], corners[6], corners[4], corners[0], center, sideBot, sideTop, sideTop, sideBot, 0f);
            AddOutwardQuad(b, corners[3], corners[7], corners[6], corners[2], center, sideBot, sideTop, sideTop, sideBot, 0f);
            AddOutwardQuad(b, corners[0], corners[4], corners[5], corners[1], center, sideBot, sideTop, sideTop, sideBot, 0f);
        }

        static void AddRealIcicle(SceneryMeshBuilder b, Vector3 topPos, float r, float len, int seed)
        {
            SetSurf(b, RealLook.Ice, 0.35f, false, 0.06f);
            float bendX = (SceneryNoise.Hash(seed, 3, 7) - 0.5f) * 0.05f;
            float bendZ = (SceneryNoise.Hash(seed, 5, 11) - 0.5f) * 0.05f;
            Vector3 mid = topPos + new Vector3(bendX * 0.5f, -len * 0.45f, bendZ * 0.5f);
            Vector3 tip = topPos + new Vector3(bendX, -len, bendZ);
            const int sides = 4;
            var ring0 = new Vector3[sides];
            var ring1 = new Vector3[sides];
            float ang0 = SceneryNoise.Hash(seed, 13, 17) * 1.57f;
            for (int s = 0; s < sides; s++)
            {
                float a = ang0 + s * (Mathf.PI * 0.5f);
                float jr = 0.85f + 0.30f * SceneryNoise.Hash(s, seed, 23);
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                ring0[s] = topPos + d * (r * jr);
                ring1[s] = mid + d * (r * 0.48f * jr);
            }
            Vector3 c = (topPos + tip) * 0.5f;
            for (int s = 0; s < sides; s++)
            {
                int n = (s + 1) % sides;
                Color cTop = (s & 1) == 0 ? RealIceMid : RealIceFrost;
                Color cMid = (s & 1) == 0 ? RealIceFrost : RealSnowSun;
                AddOutwardQuad(b, ring0[s], ring1[s], ring1[n], ring0[n], c, cTop, cMid, cMid, cTop, 0f);
                AddOutwardTri(b, ring1[s], tip, ring1[n], c, cMid, RealSnowSun, cMid);
            }
        }

        static void AddRealSnowCapPad(SceneryMeshBuilder b, Vector3 center, Vector3 radii, int seed, float sway01 = 0f, float foot = 0f)
        {
            // foot > 0: a drift on the ground, its edge runs that far below the mesh origin so it never floats.
            SetSurf(b, RealLook.Snow, 0.30f, false, 0.08f);
            const int segs = 6;
            var rim = new Vector3[segs];
            for (int s = 0; s < segs; s++)
            {
                float a = (s / (float)segs) * (Mathf.PI * 2f) + seed * 0.13f;
                float j = 0.80f + 0.34f * SceneryNoise.Hash(s, seed, 11);
                float dy = -radii.y * (0.20f + 0.18f * SceneryNoise.Hash(s, seed, 19));
                rim[s] = center + new Vector3(Mathf.Cos(a) * radii.x * j, dy, Mathf.Sin(a) * radii.z * j);
                if (foot > 0f) rim[s].y = -foot;
            }
            // One soft pillow: the light runs round it without edges.
            var pv = new Vector3[segs * 2 + 1];
            var pc = new Color[pv.Length];
            var pt = new int[segs * 9];
            Vector3 top = center + new Vector3((SceneryNoise.Hash(seed, 5, 7) - 0.5f) * radii.x * 0.25f, radii.y * 0.92f, 0f);
            int ti = 0;
            for (int s = 0; s < segs; s++)
            {
                int n = (s + 1) % segs;
                float sun = Mathf.Clamp01(0.50f + 0.50f * (rim[s].x - center.x) / Mathf.Max(0.2f, radii.x));
                pv[s] = rim[s];
                pv[segs + s] = Vector3.Lerp(rim[s], top, 0.42f) + Vector3.up * (radii.y * 0.26f);
                pc[s] = Color.Lerp(RealSnowShd, RealSnowMid, sun);
                pc[segs + s] = Color.Lerp(RealSnowMid, RealSnowSun, 0.55f);
                if (sway01 > 0.01f) { pc[s] = FoliageMeshes.WithFoliageAlpha(pc[s], sway01); pc[segs + s] = FoliageMeshes.WithFoliageAlpha(pc[segs + s], sway01); }
                pt[ti++] = segs + s; pt[ti++] = segs + n; pt[ti++] = n;
                pt[ti++] = segs + s; pt[ti++] = n; pt[ti++] = s;
                pt[ti++] = segs * 2; pt[ti++] = segs + n; pt[ti++] = segs + s;
            }
            pv[segs * 2] = top;
            pc[segs * 2] = sway01 > 0.01f ? FoliageMeshes.WithFoliageAlpha(RealSnowSun, sway01) : RealSnowSun;
            b.AddSmoothIndexed(pv, pc, pt, normalUpBias: 0.25f);
        }

        // =====================================================================================
        //  5. FROST PEAK (GLACIER) REAL-LOOK MESH BUILDERS
        // =====================================================================================

        static void AddFracturedIceBlade(SceneryMeshBuilder b, Vector3 basePos, float widthX, float thickZ, float height,
                                         float yawRad, float leanX, float leanZ, float topTiltX, float topTiltZ,
                                         float uvScale, int crackSideA, int crackSideB, int seed,
                                         bool snowCap, bool addIcicles)
        {
            // Asymmetric 6-vertex chisel/blade profile with thin bevelled left/right edges (verts 0 & 3)!
            const int sides = 6;
            float[] lx = { -0.50f, -0.26f,  0.26f,  0.50f,  0.24f, -0.28f };
            float[] lz = { -0.10f, -0.50f, -0.46f,  0.10f,  0.50f,  0.46f };
            float cosY = Mathf.Cos(yawRad);
            float sinY = Mathf.Sin(yawRad);

            float[] yF = { -0.14f, 0.28f, 0.66f, 1.00f };
            float[] wF = {  1.10f, 1.00f, 0.88f, 0.66f };
            float[] tF = {  1.14f, 0.96f, 0.78f, 0.50f }; // tapers thinner toward upper crest so thin edges glow light!

            var rings = new Vector3[yF.Length][];
            for (int r = 0; r < yF.Length; r++)
            {
                rings[r] = new Vector3[sides];
                // Subtle diagonal cleavage step at mid-height so blades look fractured, never smooth boxes!
                float stepShiftX = r >= 2 ? (SceneryNoise.Hash(seed, 5, 11) - 0.5f) * widthX * 0.14f : 0f;
                float stepShiftZ = r >= 2 ? (SceneryNoise.Hash(seed, 7, 13) - 0.5f) * thickZ * 0.14f : 0f;
                for (int s = 0; s < sides; s++)
                {
                    float jW = 0.88f + 0.24f * SceneryNoise.Hash(r * 13 + s, seed, 19);
                    float jT = 0.86f + 0.26f * SceneryNoise.Hash(r * 17 + s, seed, 23);
                    // Pinch in at crack sides for visible deep fracture clefts!
                    bool isCrackVert = (s == crackSideA || s == crackSideB);
                    float crackIn = (isCrackVert && r > 0 && r < yF.Length - 1) ? 0.80f : 1.0f;

                    float px = lx[s] * widthX * wF[r] * jW * crackIn + stepShiftX;
                    float pz = lz[s] * thickZ * tF[r] * jT * crackIn + stepShiftZ;
                    float wx = px * cosY - pz * sinY;
                    float wz = px * sinY + pz * cosY;

                    float yJit = r == yF.Length - 1
                        ? (px * topTiltX * 0.42f + pz * topTiltZ * 0.38f + (SceneryNoise.Hash(s, seed, 31) - 0.5f) * 0.35f)
                        : (SceneryNoise.Hash(r * 11 + s, seed, 29) - 0.5f) * 0.26f;

                    rings[r][s] = new Vector3(
                        basePos.x + wx + leanX * yF[r],
                        basePos.y + yF[r] * height + yJit,
                        basePos.z + wz + leanZ * yF[r]);
                }
            }

            Vector3 refC = basePos + new Vector3(leanX * 0.5f, height * 0.45f, leanZ * 0.5f);
            Vector2 uvOff = new Vector2(SceneryNoise.Hash(seed, 37, 41) * 4.5f, SceneryNoise.Hash(seed, 43, 47) * 4.5f);

            for (int r = 0; r < yF.Length - 1; r++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int n = (s + 1) % sides;
                    Vector3 v0 = rings[r][s];
                    Vector3 v1 = rings[r + 1][s];
                    Vector3 v2 = rings[r + 1][n];
                    Vector3 v3 = rings[r][n];

                    Vector3 fc = (v0 + v1 + v2 + v3) * 0.25f;
                    Vector3 fn = Vector3.Cross(v1 - v0, v2 - v0);
                    if (Vector3.Dot(fn, fc - refC) < 0f) fn = -fn;
                    fn = fn.sqrMagnitude > 1e-6f ? fn.normalized : Vector3.right;
                    float sun = Mathf.Clamp01(Vector3.Dot(fn, AlpineSunDir) * 0.55f + 0.50f);

                    if (fn.y >= 0.50f)
                    {
                        // White snow & frost resting cleanly on any upward-facing fractured ledge!
                        SetSurf(b, RealLook.Snow, 0.30f, false, Mathf.Lerp(0.10f, 0f, sun));
                        Color sc = Color.Lerp(RealSnowShd, RealSnowSun, sun);
                        AddOutwardQuad(b, v0, v1, v2, v3, refC, sc, sc, sc, sc, 0.16f);
                        continue;
                    }

                    bool isCrackFace = (s == crackSideA || s == crackSideB);
                    bool thinVertS = (s == 0 || s == 3);
                    bool thinVertN = (n == 0 || n == 3);
                    bool isBevelEdge = thinVertS || thinVertN;

                    if (isCrackFace)
                    {
                        // Deep sapphire blue strictly inside the recessed fracture cracks!
                        SetSurf(b, RealLook.Ice, 0.24f, false, 0.46f);
                        Color cLow = RealIceCrack;
                        Color cHi  = r == yF.Length - 2 ? RealIceDeep : Color.Lerp(RealIceCrack, RealIceDeep, 0.55f);
                        AddIceQuadTiled(b, v0, v1, v2, v3, refC, cLow, cHi, cHi, cLow, uvScale, uvOff);
                    }
                    else
                    {
                        // Translucent light turquoise body, noticeably lighter/brighter at thin bevelled edges!
                        bool overhang = fn.y < -0.14f;
                        float shade = overhang ? 0.22f : (isBevelEdge ? 0.01f : Mathf.Lerp(0.10f, 0.01f, sun));
                        float tint  = isBevelEdge ? 0.22f : 0.30f;
                        SetSurf(b, RealLook.Ice, tint, false, shade);

                        Color bodyBot = r == 0 ? Color.Lerp(RealIceDeep, RealIceMid, 0.42f + sun * 0.45f) : Color.Lerp(RealIceMid, RealIceFrost, sun * 0.52f);
                        Color bodyTop = r == 0 ? Color.Lerp(RealIceMid, RealIceFrost, 0.35f + sun * 0.45f) : Color.Lerp(RealIceFrost, RealIceThinEdge, r == yF.Length - 2 ? 0.55f : 0.22f);
                        if (overhang)
                        {
                            bodyBot = Color.Lerp(bodyBot, RealIceDeep, 0.42f);
                            bodyTop = Color.Lerp(bodyTop, RealIceMid, 0.30f);
                        }

                        // Brighten vertices on the thin bevelled blade edges (s == 0 or 3) for realistic thin-ice translucency!
                        Color c0 = thinVertS ? Color.Lerp(bodyBot, RealIceThinEdge, r == 0 ? 0.40f : 0.72f) : bodyBot;
                        Color c1 = thinVertS ? Color.Lerp(bodyTop, RealIceThinEdge, r >= 1 ? 0.85f : 0.58f) : bodyTop;
                        Color c2 = thinVertN ? Color.Lerp(bodyTop, RealIceThinEdge, r >= 1 ? 0.85f : 0.58f) : bodyTop;
                        Color c3 = thinVertN ? Color.Lerp(bodyBot, RealIceThinEdge, r == 0 ? 0.40f : 0.72f) : bodyBot;

                        AddIceQuadTiled(b, v0, v1, v2, v3, refC, c0, c1, c2, c3, uvScale, uvOff);
                    }
                }
            }

            // Fractured sheared blade top (split into 2 clean quads): white snow cap & frost on upper faces!
            var topR = rings[yF.Length - 1];
            Vector3 topN = Vector3.Cross(topR[1] - topR[0], topR[2] - topR[0]);
            if (Vector3.Dot(topN, Vector3.up) < 0f) topN = -topN;
            topN = topN.sqrMagnitude > 1e-6f ? topN.normalized : Vector3.up;

            if (snowCap && topN.y >= 0.42f)
            {
                SetSurf(b, RealLook.Snow, 0.28f, false, 0.03f);
                AddOutwardQuad(b, topR[0], topR[1], topR[2], topR[3], refC, RealSnowSun, RealSnowMid, RealSnowMid, RealSnowSun, 0.20f);
                AddOutwardQuad(b, topR[0], topR[3], topR[4], topR[5], refC, RealSnowSun, RealSnowSun, RealSnowShd, RealSnowShd, 0.20f);

                // Sculpted frosted snow cap pillow perched on the sheared top ledge!
                Vector3 capC = (topR[0] + topR[1] + topR[2] + topR[3] + topR[4] + topR[5]) / 6f;
                AddRealSnowCapPad(b, capC + Vector3.up * 0.04f,
                    new Vector3(widthX * 0.34f, Mathf.Clamp(height * 0.055f, 0.14f, 0.42f), thickZ * 0.34f), seed + 79);
            }
            else
            {
                SetSurf(b, RealLook.Ice, 0.22f, false, 0.02f);
                AddIceQuadTiled(b, topR[0], topR[1], topR[2], topR[3], refC, RealIceThinEdge, RealIceFrost, RealIceFrost, RealIceThinEdge, uvScale, uvOff);
                AddIceQuadTiled(b, topR[0], topR[3], topR[4], topR[5], refC, RealIceThinEdge, RealIceThinEdge, RealIceFrost, RealIceFrost, uvScale, uvOff);
            }

            if (addIcicles)
            {
                int overhangIdx = leanX >= 0f ? 2 : 5;
                Vector3 icP = Vector3.Lerp(rings[2][overhangIdx], rings[2][(overhangIdx + 1) % sides], 0.45f);
                AddRealIcicle(b, icP - Vector3.up * 0.05f, 0.09f, 0.55f + 0.55f * SceneryNoise.Hash(seed, 59, 61), seed + 91);
            }
        }

        static void AddIceQuadTiled(SceneryMeshBuilder b, Vector3 v0, Vector3 v1, Vector3 v2, Vector3 v3,
                                    Vector3 refCenter, Color c0, Color c1, Color c2, Color c3,
                                    float uvScale, Vector2 uvOffset)
        {
            Vector3 fc = (v0 + v1 + v2 + v3) * 0.25f;
            Vector3 n = Vector3.Cross(v1 - v0, v2 - v0);
            if (Vector3.Dot(n, fc - refCenter) < 0f)
            {
                Vector3 tv = v1; v1 = v3; v3 = tv;
                Color tc = c1; c1 = c3; c3 = tc;
                n = -n;
            }
            n = n.sqrMagnitude > 1e-6f ? n.normalized : Vector3.right;
            Vector2 uv0, uv1, uv2, uv3;
            if (Mathf.Abs(n.y) > 0.72f)
            {
                uv0 = new Vector2(v0.x, v0.z) * uvScale + uvOffset;
                uv1 = new Vector2(v1.x, v1.z) * uvScale + uvOffset;
                uv2 = new Vector2(v2.x, v2.z) * uvScale + uvOffset;
                uv3 = new Vector2(v3.x, v3.z) * uvScale + uvOffset;
            }
            else
            {
                Vector3 t = Vector3.Cross(Vector3.up, n);
                t = t.sqrMagnitude > 1e-6f ? t.normalized : Vector3.right;
                uv0 = new Vector2(Vector3.Dot(v0, t), v0.y) * uvScale + uvOffset;
                uv1 = new Vector2(Vector3.Dot(v1, t), v1.y) * uvScale + uvOffset;
                uv2 = new Vector2(Vector3.Dot(v2, t), v2.y) * uvScale + uvOffset;
                uv3 = new Vector2(Vector3.Dot(v3, t), v3.y) * uvScale + uvOffset;
            }
            b.AddQuadWithUV(v0, v1, v2, v3, c0, c1, c2, c3, uv0, uv1, uv2, uv3);
        }

        static Mesh BuildRealBlueIceCliff(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 72150 + variant * 509;

            // Fractured glacier ice cliff built from 5 overlapping tall leaning blades & sheared ice blocks
            // with bevelled light-turquoise edges, deep blue ONLY in the cracks, 3.8..4.7 m Ice tiles,
            // white snow caps on upper faces, hanging icicles, and banked snow drifts at the foot!
            float dirSign = (variant % 2 == 0) ? 1f : -1f;
            float baseYaw = variant * 0.45f;

            // Central dominant leaning ice wall blade.
            AddFracturedIceBlade(b,
                basePos: new Vector3(0f, 0f, 0f),
                widthX: 4.8f + variant * 0.42f,
                thickZ: 2.35f + (variant % 2) * 0.35f,
                height: 7.6f + variant * 1.05f,
                yawRad: baseYaw,
                leanX: dirSign * 1.35f,
                leanZ: 0.52f,
                topTiltX: dirSign * 0.55f,
                topTiltZ: 0.28f,
                uvScale: 0.66f, // 3.0 / 0.66 = 4.55 m Ice tile
                crackSideA: 1, crackSideB: 4,
                seed: seed + 11, snowCap: true, addIcicles: true);

            // Flanking tall sheared blade leaning more steeply across the fracture seam (creates deep blue crack between!).
            AddFracturedIceBlade(b,
                basePos: new Vector3(dirSign * 2.45f, -0.05f, 0.65f),
                widthX: 3.35f + (variant % 3) * 0.30f,
                thickZ: 1.65f,
                height: 6.2f + variant * 0.75f,
                yawRad: baseYaw + dirSign * 0.38f,
                leanX: dirSign * 1.95f,
                leanZ: 0.85f,
                topTiltX: dirSign * 0.72f,
                topTiltZ: -0.25f,
                uvScale: 0.72f, // 4.17 m Ice tile
                crackSideA: 4, crackSideB: 5,
                seed: seed + 53, snowCap: true, addIcicles: true);

            // Counter-leaning fractured blade on the opposite shoulder.
            AddFracturedIceBlade(b,
                basePos: new Vector3(-dirSign * 2.55f, -0.05f, -0.45f),
                widthX: 3.10f,
                thickZ: 1.75f,
                height: 5.5f + (variant % 2) * 1.10f,
                yawRad: baseYaw - dirSign * 0.46f,
                leanX: -dirSign * 1.05f,
                leanZ: -0.62f,
                topTiltX: -dirSign * 0.48f,
                topTiltZ: 0.32f,
                uvScale: 0.64f, // 4.69 m Ice tile
                crackSideA: 1, crackSideB: 2,
                seed: seed + 97, snowCap: true, addIcicles: false);

            // Lower sheared buttress shard & snow-capped front ice ledge.
            AddFracturedIceBlade(b,
                basePos: new Vector3(dirSign * 0.65f, -0.10f, -1.65f),
                widthX: 2.55f,
                thickZ: 1.25f,
                height: 3.8f + (variant % 3) * 0.45f,
                yawRad: baseYaw + 0.62f,
                leanX: dirSign * 0.75f,
                leanZ: -0.95f,
                topTiltX: 0.35f,
                topTiltZ: -0.45f,
                uvScale: 0.78f, // 3.85 m Ice tile
                crackSideA: 4, crackSideB: -1,
                seed: seed + 149, snowCap: true, addIcicles: false);

            // Sculpted snow drifts banked naturally around the foot of the fractured ice cliff!
            AddRealSnowCapPad(b, new Vector3(dirSign * 2.65f, 0.34f, 1.35f), new Vector3(2.85f, 0.72f, 1.95f), seed + 211, foot: 0.15f);
            AddRealSnowCapPad(b, new Vector3(-dirSign * 2.25f, 0.28f, -1.35f), new Vector3(2.45f, 0.58f, 1.85f), seed + 257, foot: 0.15f);
            AddRealSnowCapPad(b, new Vector3(0.25f, 0.22f, 2.05f), new Vector3(2.60f, 0.52f, 1.55f), seed + 293, foot: 0.15f);

            SetSurf(b, 0);
            return b.ToMesh("BlueIceCliff_" + variant + "|R");
        }

        static Mesh BuildRealIceSerac(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 72650 + variant * 383;

            // Dramatic tall leaning fractured ice blades & blocks (light turquoise, bright thin bevelled edges,
            // deep sapphire blue strictly in the cleavage cracks, white snow cap, 3.8..4.6 m Ice tiles, foot drifts!).
            float leanSign = (variant == 1) ? -1f : 1f;
            int bladeCount = variant == 2 ? 4 : 3;

            // Main towering leaning serac blade.
            AddFracturedIceBlade(b,
                basePos: new Vector3(0f, 0f, 0f),
                widthX: 2.35f + variant * 0.22f,
                thickZ: 1.25f,
                height: 6.8f + variant * 0.45f,
                yawRad: variant * 0.55f,
                leanX: leanSign * 1.75f,
                leanZ: 0.65f,
                topTiltX: leanSign * 0.68f,
                topTiltZ: 0.32f,
                uvScale: 0.68f, // 4.41 m Ice tile
                crackSideA: 4, crackSideB: -1,
                seed: seed + 13, snowCap: true, addIcicles: true);

            // Second tightly parallel cleaved blade tilted slightly steeper (deep-blue crack seam between them!).
            AddFracturedIceBlade(b,
                basePos: new Vector3(leanSign * 1.15f, -0.06f, 0.52f),
                widthX: 1.75f,
                thickZ: 0.96f,
                height: 5.0f + variant * 0.35f,
                yawRad: variant * 0.55f + leanSign * 0.28f,
                leanX: leanSign * 1.92f,
                leanZ: 0.42f,
                topTiltX: leanSign * 0.55f,
                topTiltZ: -0.28f,
                uvScale: 0.74f, // 4.05 m Ice tile
                crackSideA: 1, crackSideB: -1,
                seed: seed + 47, snowCap: true, addIcicles: true);

            // Third jagged side blade splitting off at an acute angle.
            AddFracturedIceBlade(b,
                basePos: new Vector3(-leanSign * 1.05f, -0.06f, -0.58f),
                widthX: 1.55f,
                thickZ: 0.88f,
                height: 3.9f + (variant % 2) * 0.65f,
                yawRad: variant * 0.55f - leanSign * 0.42f,
                leanX: leanSign * 0.68f,
                leanZ: -0.88f,
                topTiltX: -0.35f,
                topTiltZ: -0.42f,
                uvScale: 0.76f, // 3.95 m Ice tile
                crackSideA: 4, crackSideB: -1,
                seed: seed + 83, snowCap: true, addIcicles: false);

            if (bladeCount >= 4)
            {
                AddFracturedIceBlade(b,
                    basePos: new Vector3(leanSign * 0.35f, -0.08f, -1.10f),
                    widthX: 1.25f,
                    thickZ: 0.72f,
                    height: 3.1f,
                    yawRad: variant * 0.55f + 0.95f,
                    leanX: -leanSign * 0.55f,
                    leanZ: -0.78f,
                    topTiltX: 0.45f,
                    topTiltZ: -0.35f,
                    uvScale: 0.80f, // 3.75 m Ice tile
                    crackSideA: 1, crackSideB: -1,
                    seed: seed + 127, snowCap: true, addIcicles: false);
            }

            // Sculpted snow drifts piled up around the base of the serac blades!
            AddRealSnowCapPad(b, new Vector3(-leanSign * 0.55f, 0.28f, 0.75f), new Vector3(2.05f, 0.56f, 1.55f), seed + 163, foot: 0.15f);
            AddRealSnowCapPad(b, new Vector3(leanSign * 1.10f, 0.22f, -0.65f), new Vector3(1.65f, 0.46f, 1.35f), seed + 197, foot: 0.15f);

            SetSurf(b, 0);
            return b.ToMesh("IceSerac_" + variant + "|R");
        }

        static void AddSnowCrackWedge(SceneryMeshBuilder b, Vector3 pA, Vector3 pB, Vector3 outDir, float halfW, float depth)
        {
            Vector3 seg = pB - pA;
            if (seg.sqrMagnitude < 0.002f) return;
            Vector3 dir = seg.normalized;
            Vector3 outN = outDir.sqrMagnitude > 1e-4f ? outDir.normalized : Vector3.up;
            Vector3 perp = Vector3.Cross(outN, dir);
            if (perp.sqrMagnitude < 1e-4f) perp = Vector3.Cross(Vector3.right, dir);
            perp.Normalize();

            Vector3 backA = pA - outN * depth;
            Vector3 backB = pB - outN * depth;
            Vector3 lA = pA - perp * halfW;
            Vector3 rA = pA + perp * halfW;
            Vector3 lB = pB - perp * halfW;
            Vector3 rB = pB + perp * halfW;
            Vector3 crestA = pA + outN * (halfW * 0.35f);
            Vector3 crestB = pB + outN * (halfW * 0.35f);

            SetSurf(b, RealLook.Snow, 0.28f, false, 0.05f);
            AddOutwardQuad(b, lA, lB, crestB, crestA, (backA + backB) * 0.5f, RealSnowShd, RealSnowShd, RealSnowSun, RealSnowSun, 0.22f);
            AddOutwardQuad(b, crestA, crestB, rB, rA, (backA + backB) * 0.5f, RealSnowSun, RealSnowSun, RealSnowMid, RealSnowMid, 0.22f);
        }

        static Mesh BuildRealAlpineRockRidge(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 73150 + variant * 449;

            // Heavily broken, angular fractured alpine granite outcrop built from interlocking jagged crags,
            // deep diagonal & vertical rock cleavage fissures packed with snow, and crisp snow caps on ledges & tops!
            float ridgeLen = 7.8f + variant * 1.35f;
            float ridgeH   = 4.7f + variant * 0.88f;
            float ridgeW   = 3.4f + (variant % 2) * 0.65f;

            const int cragCount = 5;
            var cragCenters = new Vector3[cragCount];
            var cragTops    = new Vector3[cragCount];

            for (int c = 0; c < cragCount; c++)
            {
                float u = (c + 0.5f) / cragCount;
                float s = u * 2f - 1f;
                float env = Mathf.Sin(u * Mathf.PI);
                float cx = s * ridgeLen * 0.44f + (SceneryNoise.Hash(c, seed, 5) - 0.5f) * 0.45f;
                float cz = Mathf.Sin(s * Mathf.PI) * (variant == 1 ? -0.78f : 0.72f)
                         + (SceneryNoise.Hash(c, seed, 9) - 0.5f) * 0.75f;
                float ch = ridgeH * (0.48f + 0.58f * Mathf.Pow(Mathf.Max(0.12f, env), 0.68f))
                         * (0.82f + 0.34f * SceneryNoise.Hash(c, seed, 13));
                float rx = (ridgeLen / cragCount) * (0.76f + 0.28f * SceneryNoise.Hash(c, seed, 17));
                float rz = ridgeW * (0.44f + 0.34f * env) * (0.82f + 0.32f * SceneryNoise.Hash(c, seed, 23));

                cragCenters[c] = new Vector3(cx, 0f, cz);
                cragTops[c] = new Vector3(cx, ch, cz);

                AddFracturedAlpineRockChunk(b, new Vector3(cx, -0.30f, cz), rx, ch + 0.30f, rz,
                    (c & 1) == 0 ? RealLook.Cliff : RealLook.Rock, seed + c * 73, brokenCleft: true);

                // Snow pillow resting on top of the highest/flatter crag ledges!
                if (ch > ridgeH * 0.45f)
                {
                    AddRealSnowCapPad(b, new Vector3(cx, ch * 0.94f, cz),
                        new Vector3(rx * 0.64f, 0.26f + 0.10f * env, rz * 0.58f), seed + 300 + c * 29);
                }
            }

            // Pack bright white snow wedges right into the fracture cracks & stepped gullies between adjacent crags!
            for (int c = 0; c < cragCount - 1; c++)
            {
                Vector3 seamMid = (cragCenters[c] + cragCenters[c + 1]) * 0.5f;
                float seamH = Mathf.Min(cragTops[c].y, cragTops[c + 1].y) * 0.72f;
                // Diagonal snow-filled crack running down the front (+Z) and back (-Z) clefts between crags!
                Vector3 topFront = new Vector3(seamMid.x + 0.14f, seamH, seamMid.z + ridgeW * 0.18f);
                Vector3 botFront = new Vector3(seamMid.x - 0.38f, 0.35f, seamMid.z + ridgeW * 0.58f);
                AddSnowCrackWedge(b, botFront, topFront, new Vector3(0f, 0.42f, 0.91f), halfW: 0.22f, depth: 0.24f);

                Vector3 topBack = new Vector3(seamMid.x - 0.12f, seamH * 0.88f, seamMid.z - ridgeW * 0.16f);
                Vector3 botBack = new Vector3(seamMid.x + 0.35f, 0.30f, seamMid.z - ridgeW * 0.56f);
                AddSnowCrackWedge(b, botBack, topBack, new Vector3(0f, 0.45f, -0.89f), halfW: 0.20f, depth: 0.22f);
            }

            // Broken angular talus buttresses & rock shards scattered at the foot.
            for (int k = 0; k < 3; k++)
            {
                float bx = (k - 1) * (ridgeLen * 0.28f) + (SceneryNoise.Hash(k, seed, 41) - 0.5f) * 0.65f;
                float bz = ((k & 1) == 0 ? 1f : -1f) * (ridgeW * 0.54f);
                float bh = 1.15f + 0.65f * SceneryNoise.Hash(k, seed, 47);
                AddFracturedAlpineRockChunk(b, new Vector3(bx, -0.18f, bz), 1.15f, bh, 0.92f, RealLook.Rock, seed + 500 + k * 61, brokenCleft: false);
            }

            // Banked wind snow drifts tucked against both ends of the rock outcrop!
            AddRealSnowCapPad(b, new Vector3(0.45f, 0.26f, ridgeW * 0.62f), new Vector3(ridgeLen * 0.40f, 0.56f, 1.50f), seed + 613, foot: 0.15f);
            AddRealSnowCapPad(b, new Vector3(-ridgeLen * 0.32f, 0.22f, -ridgeW * 0.52f), new Vector3(ridgeLen * 0.28f, 0.46f, 1.25f), seed + 641, foot: 0.15f);

            SetSurf(b, 0);
            return b.ToMesh("AlpineRockRidge_" + variant + "|R");
        }

        static void AddFracturedAlpineRockChunk(SceneryMeshBuilder b, Vector3 basePos, float rx, float ry, float rz,
                                                int rockSurf, int seed, bool brokenCleft = false, int sides = 7)
        {
            // 4 rings with a jagged mid-height fracture ledge so rocks read as sharply broken & angular!
            float[] yf = { -0.22f, 0.36f, 0.54f, 0.88f };
            float[] rf = {  1.08f, 0.98f, 0.84f, 0.62f };
            float leanX = (SceneryNoise.Hash(seed, 3, 13) - 0.5f) * rx * 0.35f;
            float leanZ = (SceneryNoise.Hash(seed, 5, 17) - 0.5f) * rz * 0.30f;
            int cleftSide = brokenCleft ? (Mathf.Abs(seed) % sides) : -1;

            var rings = new Vector3[yf.Length][];
            for (int r = 0; r < yf.Length; r++)
            {
                rings[r] = new Vector3[sides];
                for (int s = 0; s < sides; s++)
                {
                    float a = (s / (float)sides) * (Mathf.PI * 2f) + seed * 0.23f;
                    float j = 0.70f + 0.48f * SceneryNoise.Hash(r * 17 + s, seed, 7);
                    // Pinch one side sharply inward to carve a visible vertical rock fracture crack!
                    float cleftMul = (s == cleftSide && r >= 1) ? 0.68f : 1.0f;
                    // Create a flat snow-catching rock shelf on two adjacent faces between r=1 and r=2!
                    float shelfMul = (r == 2 && (s == 1 || s == 2)) ? 0.78f : 1.0f;
                    float yJ = r == 3
                        ? (SceneryNoise.Hash(s, seed, 19) - 0.5f) * 0.24f * ry
                        : (r == 2 ? (SceneryNoise.Hash(s, seed, 29) - 0.5f) * 0.10f * ry : 0f);
                    rings[r][s] = basePos + new Vector3(
                        Mathf.Cos(a) * rx * rf[r] * j * cleftMul * shelfMul + leanX * yf[r],
                        yf[r] * ry + yJ,
                        Mathf.Sin(a) * rz * rf[r] * j * cleftMul * shelfMul + leanZ * yf[r]);
                }
            }
            Vector3 refC = basePos + new Vector3(leanX * 0.5f, ry * 0.38f, leanZ * 0.5f);
            for (int r = 0; r < yf.Length - 1; r++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int n = (s + 1) % sides;
                    bool inCleft = (s == cleftSide || n == cleftSide);
                    AddNormalSnowRockQuad(b, rings[r][s], rings[r + 1][s], rings[r + 1][n], rings[r][n],
                        rockSurf, 0.24f, inCleft ? 0.42f : (r == 0 ? 0.22f : 0.08f), true, refC);
                }
            }
            Vector3 topC = basePos + new Vector3(leanX + 0.06f, ry * 1.00f, leanZ - 0.04f);
            for (int s = 0; s < sides; s++)
            {
                int n = (s + 1) % sides;
                AddNormalSnowRockTri(b, topC, rings[yf.Length - 1][n], rings[yf.Length - 1][s], rockSurf, 0.24f, 0.06f, true, refC);
            }

            // Tuck a narrow ribbon of white snow right inside the carved fracture cleft!
            if (brokenCleft && cleftSide >= 0)
            {
                Vector3 cleftBot = Vector3.Lerp(rings[0][cleftSide], rings[1][cleftSide], 0.4f);
                Vector3 cleftTop = rings[3][cleftSide];
                Vector3 outN = (rings[1][cleftSide] - refC);
                outN.y = Mathf.Max(0.25f, outN.y);
                AddSnowCrackWedge(b, cleftBot, cleftTop, outN, halfW: Mathf.Clamp(rx * 0.11f, 0.10f, 0.22f), depth: 0.14f);
            }
        }

        static Mesh BuildRealSnowyBoulder(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 73650 + variant * 293;

            float rx = 1.38f + variant * 0.26f;
            float ry = 0.98f + (variant % 2) * 0.26f;
            float rz = 1.18f + ((variant + 1) % 3) * 0.22f;

            // Sharply broken twin granite halves separated by a visible snow-packed diagonal cleavage crack!
            AddFracturedAlpineRockChunk(b, new Vector3(-rx * 0.18f, 0f, -rz * 0.10f), rx * 0.88f, ry * 1.04f, rz * 0.86f, RealLook.Rock, seed, brokenCleft: true);
            AddFracturedAlpineRockChunk(b, new Vector3( rx * 0.56f, -0.06f,  rz * 0.26f), rx * 0.60f, ry * 0.72f, rz * 0.56f, RealLook.Rock, seed + 53, brokenCleft: false, sides: 5);

            // Crisp white snow packed straight into the split between the main boulder and cleaved shoulder!
            AddSnowCrackWedge(b,
                new Vector3(rx * 0.22f, 0.12f, rz * 0.56f),
                new Vector3(rx * 0.26f, ry * 0.76f, -rz * 0.12f),
                new Vector3(0.35f, 0.78f, 0.52f), halfW: 0.16f, depth: 0.16f);

            // Sculpted snow cap resting on the upper flat crown + tiny banked drift at toe.
            AddRealSnowCapPad(b, new Vector3(-rx * 0.10f, ry * 0.94f, -rz * 0.06f), new Vector3(rx * 0.58f, 0.24f, rz * 0.52f), seed + 89);

            SetSurf(b, 0);
            return b.ToMesh("SnowyBoulder_" + variant + "|R");
        }

        static Mesh BuildRealSnowdriftMound(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 74150 + variant * 353;

            const int lenSegs = 6;
            const int profSegs = 4;
            int cols = lenSegs + 1;
            int rows = profSegs + 1;

            float[] profZ = { -1.12f, -0.56f, 0.00f, 0.30f, 0.70f };
            float[] profH = { -0.15f,  0.54f, 1.00f, 0.38f, -0.15f };
            float curve = variant == 0 ? 0.34f : (variant == 1 ? -0.28f : 0.20f);

            var verts = new Vector3[cols * rows];
            var vCols = new Color[cols * rows];

            for (int ix = 0; ix < cols; ix++)
            {
                float u = ix / (float)lenSegs;
                float s = u * 2f - 1f;
                float env = Mathf.Sin(u * Mathf.PI);
                float spineZ = curve * (1f - s * s) + Mathf.Sin(u * Mathf.PI * 2f) * 0.08f;
                for (int iz = 0; iz < rows; iz++)
                {
                    float wEnv = 0.34f + 0.66f * env;
                    float yPos = profH[iz] < 0f ? profH[iz] : profH[iz] * Mathf.Pow(Mathf.Max(0f, env), 0.72f)
                        * (0.92f + 0.16f * SceneryNoise.Hash(ix, iz, seed));
                    int idx = ix * rows + iz;
                    verts[idx] = new Vector3(s * 1.06f, yPos, spineZ + profZ[iz] * wEnv);

                    if (iz == 0)      vCols[idx] = RealSnowShd;
                    else if (iz == 1) vCols[idx] = RealSnowMid;
                    else if (iz == 2) vCols[idx] = RealSnowSun;
                    else if (iz == 3) vCols[idx] = RealSnowShd;
                    else              vCols[idx] = RealSnowDeep;
                }
            }

            for (int ix = 0; ix < lenSegs; ix++)
            {
                for (int iz = 0; iz < profSegs; iz++)
                {
                    SetSurf(b, RealLook.Snow, 0.30f, false, iz >= 3 ? 0.20f : 0.03f);
                    int a  = ix * rows + iz;
                    int bp = ix * rows + (iz + 1);
                    int cp = (ix + 1) * rows + (iz + 1);
                    int dp = (ix + 1) * rows + iz;
                    b.AddFlatQuad(verts[a], verts[bp], verts[cp], verts[dp],
                        vCols[a], vCols[bp], vCols[cp], vCols[dp], normalUpBias: iz < 2 ? 0.26f : 0.06f);
                }
            }

            SetSurf(b, 0);
            return b.ToMesh("Snowdrift_" + variant + "|R");
        }

        static Mesh BuildRealSnowDriftBank(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 74600 + variant * 271;

            // Asymmetric wind-tail snowdrift banking up against a standing tree, rock, hut or ice wall (+Z tail).
            const int segs = 5;
            float len = 2.8f + variant * 0.65f;
            float maxW = 1.45f + (variant % 2) * 0.35f;
            float maxH = 0.62f + (variant == 1 ? 0.22f : 0f);

            var grid = new Vector3[segs + 1, 3];
            for (int i = 0; i <= segs; i++)
            {
                float u = i / (float)segs;
                float z = Mathf.Lerp(-0.55f, len, u);
                float h = (i == 0 || i == segs) ? -0.10f : maxH * Mathf.Pow(1f - u, 1.35f) * Mathf.Sin(Mathf.Clamp01(u * 2.2f) * Mathf.PI * 0.5f + 0.25f);
                float w = maxW * Mathf.Lerp(1.0f, 0.16f, u) * (0.90f + 0.18f * SceneryNoise.Hash(i, seed, 5));
                float driftX = Mathf.Sin(u * Mathf.PI) * (variant == 1 ? -0.22f : 0.18f);
                grid[i, 0] = new Vector3(driftX - w, -0.10f, z);
                grid[i, 1] = new Vector3(driftX, h, z);
                grid[i, 2] = new Vector3(driftX + w, -0.10f, z);
            }

            for (int i = 0; i < segs; i++)
            {
                SetSurf(b, RealLook.Snow, 0.30f, false, 0.04f);
                b.AddFlatQuad(grid[i, 0], grid[i + 1, 0], grid[i + 1, 1], grid[i, 1],
                    RealSnowShd, RealSnowShd, RealSnowSun, RealSnowSun, normalUpBias: 0.25f);
                SetSurf(b, RealLook.Snow, 0.30f, false, 0.18f);
                b.AddFlatQuad(grid[i, 1], grid[i + 1, 1], grid[i + 1, 2], grid[i, 2],
                    RealSnowSun, RealSnowMid, RealSnowDeep, RealSnowShd, normalUpBias: 0.14f);
            }

            SetSurf(b, 0);
            return b.ToMesh("SnowDriftBank_" + variant + "|R");
        }

        static Mesh BuildRealAlpineLogHut(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 75150 + variant * 613;

            Color logSun      = new Color(0.54f, 0.38f, 0.24f);
            Color logDark     = new Color(0.32f, 0.22f, 0.14f);
            Color logEnd      = new Color(0.76f, 0.60f, 0.40f);
            Color plankMid    = new Color(0.48f, 0.35f, 0.23f);
            Color plankDark   = new Color(0.28f, 0.19f, 0.12f);
            Color shutterCol  = new Color(0.20f, 0.32f, 0.28f);
            Color shutterDk   = new Color(0.12f, 0.20f, 0.18f);
            Color ironDark    = new Color(0.18f, 0.19f, 0.21f);
            Color recessDark  = new Color(0.12f, 0.08f, 0.05f);

            float w = variant == 0 ? 5.8f : 6.4f;
            float d = variant == 0 ? 4.8f : 5.2f;
            float hw = w * 0.5f;
            float hd = d * 0.5f;

            // 1. Rough chipped alpine stone foundation plinth (extends -0.7 m below zero).
            SetSurf(b, RealLook.StoneBlock, 0.36f, false, 0.22f);
            AddChippedStoneBlock(b, new Vector3(0f, 0.10f, 0f), new Vector3(w + 0.56f, 1.60f, d + 0.56f),
                seed + 3, RealGreyRockDark, RealGreyRockMid, RealGreyRockLight, chipAmt: 0.04f);

            // Stone corner quoins & porch base blocks.
            SetSurf(b, RealLook.Rock, 0.26f, false, 0.28f);
            AddChippedStoneBlock(b, new Vector3(0f, 0.16f, hd + 0.85f), new Vector3(w + 0.32f, 1.24f, 1.48f),
                seed + 11, RealGreyRockDark, RealGreyRockMid, RealSnowMid, chipAmt: 0.05f);

            // Porch plank deck built from individual boards with tiny gaps and varied lengths!
            const int porchBoards = 6;
            for (int pb = 0; pb < porchBoards; pb++)
            {
                float bz = hd + 0.18f + pb * 0.24f;
                float bLen = w + 0.18f + (SceneryNoise.Hash(pb, seed, 19) - 0.5f) * 0.22f;
                SetSurf(b, RealLook.Planks, 0.45f, false, pb == 0 ? 0.22f : 0.06f);
                AddBox(b, new Vector3(0f, 0.85f, bz), new Vector3(bLen, 0.07f, 0.21f),
                    (pb & 1) == 0 ? plankMid : Color.Lerp(plankDark, plankMid, 0.7f), plankDark, RealSnowMid);
            }

            // 2. Walls built from SINGLE ROUND LOGS (6-sided cylinders with PineBark & cut honey end-grain!).
            const int logCourses = 7;
            float wallBaseY = 0.90f;
            float courseH = 0.38f;
            float logR = 0.195f;
            float wallTopY = wallBaseY + logCourses * courseH;

            for (int cIdx = 0; cIdx < logCourses; cIdx++)
            {
                float cyFB = wallBaseY + (cIdx + 0.5f) * courseH;
                float cyLR = cyFB + courseH * 0.45f; // saddle-notched interlocking corner offset!
                float extA = 0.42f + 0.12f * SceneryNoise.Hash(cIdx, seed, 29);
                float extB = 0.42f + 0.12f * SceneryNoise.Hash(cIdx, seed, 37);
                Color lCol = (cIdx & 1) == 0 ? logSun : Color.Lerp(logDark, logSun, 0.62f);

                SetSurf(b, RealLook.PineBark, 0.46f, false, cIdx == 0 ? 0.34f : 0.14f);
                // Front & back round logs (along X).
                AddSmoothWrappedCylinder(b, new Vector3(-hw - extA, cyFB,  hd - 0.18f), new Vector3(hw + extB, cyFB,  hd - 0.18f),
                    logR, logR * 0.96f, 6, logDark, lCol, true, true, cIdx * 0.7f, RealLook.Planks, logEnd);
                AddSmoothWrappedCylinder(b, new Vector3(-hw - extB, cyFB, -hd + 0.18f), new Vector3(hw + extA, cyFB, -hd + 0.18f),
                    logR, logR * 0.96f, 6, logDark, lCol, true, true, cIdx * 0.7f + 1.1f, RealLook.Planks, logEnd);
                // Left & right round logs (along Z).
                if (cIdx < logCourses - 1)
                {
                    AddSmoothWrappedCylinder(b, new Vector3(-hw + 0.18f, cyLR, -hd - extA), new Vector3(-hw + 0.18f, cyLR, hd + extB),
                        logR, logR * 0.96f, 6, logDark, lCol, true, true, cIdx * 0.7f + 2.3f, RealLook.Planks, logEnd);
                    AddSmoothWrappedCylinder(b, new Vector3( hw - 0.18f, cyLR, -hd - extB), new Vector3( hw - 0.18f, cyLR, hd + extA),
                        logR, logR * 0.96f, 6, logDark, lCol, true, true, cIdx * 0.7f + 3.1f, RealLook.Planks, logEnd);
                }
            }

            // Inner dark shadow chinking core so zero gaps show between round logs.
            SetSurf(b, RealLook.Planks, 0.30f, false, 0.55f);
            AddBox(b, new Vector3(0f, (wallBaseY + wallTopY) * 0.5f, 0f),
                new Vector3(w - 0.34f, wallTopY - wallBaseY, d - 0.34f), recessDark, recessDark, recessDark);

            // 3. Stacked shortening round gable logs at +Z and -Z up to ridge beam!
            float ridgeY = wallTopY + 2.25f;
            const int gableLogs = 6;
            for (int g = 0; g < gableLogs; g++)
            {
                float u = (g + 0.5f) / gableLogs;
                float gy = Mathf.Lerp(wallTopY, ridgeY - 0.14f, u);
                float halfSpan = Mathf.Max(0.32f, hw * (1f - u * 0.92f));
                SetSurf(b, RealLook.PineBark, 0.46f, false, 0.18f);
                AddSmoothWrappedCylinder(b, new Vector3(-halfSpan, gy,  hd - 0.18f), new Vector3(halfSpan, gy,  hd - 0.18f),
                    0.16f, 0.16f, 5, logDark, logSun, true, true, g * 0.6f, RealLook.Planks, logEnd);
                AddSmoothWrappedCylinder(b, new Vector3(-halfSpan, gy, -hd + 0.18f), new Vector3(halfSpan, gy, -hd + 0.18f),
                    0.16f, 0.16f, 5, logDark, logSun, true, true, g * 0.6f, RealLook.Planks, logEnd);
            }
            // Projecting round ridge pole & two roof purlins.
            float roofOverX = hw + 1.15f;
            float roofFrontZ = hd + 1.75f;
            float roofBackZ  = -hd - 0.95f;
            SetSurf(b, RealLook.PineBark, 0.46f, false, 0.25f);
            AddSmoothWrappedCylinder(b, new Vector3(0f, ridgeY - 0.08f, roofBackZ - 0.12f), new Vector3(0f, ridgeY - 0.08f, roofFrontZ + 0.16f),
                0.15f, 0.15f, 6, logDark, logSun, true, true, 0f, RealLook.Planks, logEnd);

            // 4. Framed plank front door with jambs, lintel, Z-brace, iron hinges & round porch posts!
            float doorTopY = wallBaseY + 1.96f;
            SetSurf(b, RealLook.Planks, 0.48f, turn: true, shade: 0.26f);
            // Outer door frame (left/right jambs + header lintel).
            AddBox(b, new Vector3(-0.62f, wallBaseY + 0.98f, hd + 0.04f), new Vector3(0.14f, 2.02f, 0.22f), plankMid, plankDark, logSun);
            AddBox(b, new Vector3( 0.62f, wallBaseY + 0.98f, hd + 0.04f), new Vector3(0.14f, 2.02f, 0.22f), plankMid, plankDark, logSun);
            SetSurf(b, RealLook.Planks, 0.48f, turn: false, shade: 0.22f);
            AddBox(b, new Vector3(0f, doorTopY + 0.06f, hd + 0.06f), new Vector3(1.42f, 0.16f, 0.24f), logSun, plankDark, RealSnowMid);
            // Individual vertical door boards with narrow recessed grooves.
            SetSurf(b, RealLook.Planks, 0.46f, turn: true, shade: 0.30f);
            for (int db = 0; db < 5; db++)
            {
                float bx = Mathf.Lerp(-0.44f, 0.44f, db / 4f);
                AddBox(b, new Vector3(bx, wallBaseY + 0.96f, hd + 0.02f), new Vector3(0.20f, 1.92f, 0.10f),
                    (db & 1) == 0 ? plankDark : Color.Lerp(plankDark, plankMid, 0.55f), plankDark, plankMid);
            }
            // Iron strap hinges & latch handle.
            SetSurf(b, RealLook.RustMetal, 0.32f, false, 0.18f);
            AddBox(b, new Vector3(-0.34f, wallBaseY + 1.56f, hd + 0.09f), new Vector3(0.46f, 0.06f, 0.04f), ironDark, ironDark, ironDark);
            AddBox(b, new Vector3(-0.34f, wallBaseY + 0.42f, hd + 0.09f), new Vector3(0.46f, 0.06f, 0.04f), ironDark, ironDark, ironDark);
            AddBox(b, new Vector3( 0.40f, wallBaseY + 0.98f, hd + 0.10f), new Vector3(0.06f, 0.18f, 0.06f), ironDark, ironDark, ironDark);

            // Round cedar porch posts + angled knee braces + porch iron lantern!
            for (int sp = -1; sp <= 1; sp += 2)
            {
                float px = sp * (hw - 0.35f);
                SetSurf(b, RealLook.PineBark, 0.46f, false, 0.14f);
                AddSmoothWrappedCylinder(b, new Vector3(px, wallBaseY - 0.04f, hd + 1.32f), new Vector3(px, wallTopY + 0.12f, hd + 1.32f),
                    0.15f, 0.14f, 6, logDark, logSun, false, false, 0f);
                SetSurf(b, RealLook.Planks, 0.46f, false, 0.24f);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(px, wallTopY - 0.62f, hd + 1.32f),
                    new Vector3(px - sp * 0.58f, wallTopY + 0.04f, hd + 1.32f), 0.06f, 0.06f, plankDark, logSun, Vector3.forward);
            }
            // Wrought-iron hanging porch lantern beside the doorway (paired with glow glass in AlpineHutWindowGlow!).
            float lantX = variant == 0 ? 0.88f : -0.88f;
            float lantY = doorTopY - 0.18f;
            float lantZ = hd + 0.32f;
            SetSurf(b, RealLook.RustMetal, 0.32f, false, 0.16f);
            AddBox(b, new Vector3(lantX, lantY + 0.24f, hd + 0.16f), new Vector3(0.05f, 0.05f, 0.34f), ironDark, ironDark, ironDark);
            AddBox(b, new Vector3(lantX, lantY + 0.15f, lantZ), new Vector3(0.24f, 0.06f, 0.24f), ironDark, ironDark, RealSnowMid);
            AddBox(b, new Vector3(lantX, lantY - 0.15f, lantZ), new Vector3(0.22f, 0.05f, 0.22f), ironDark, ironDark, ironDark);

            // 5. Framed recessed windows with sills, muntins, shutters & snow sills (glowing glass is in AlpineHutWindowGlow!).
            float winY = wallBaseY + 1.44f;
            float[] frontWinX = { -hw * 0.56f, hw * 0.56f };
            for (int wi = 0; wi < frontWinX.Length; wi++)
            {
                AddFramedCabinWindowZ(b, frontWinX[wi], winY, hd + 0.02f, 0.94f, 0.90f, withShutters: true,
                    plankDark, logSun, shutterCol, shutterDk, ironDark, recessDark);
            }
            // Small front gable attic window.
            AddFramedCabinWindowZ(b, 0f, wallTopY + 1.05f, hd + 0.01f, 0.62f, 0.62f, withShutters: false,
                plankDark, logSun, shutterCol, shutterDk, ironDark, recessDark);
            // Side wall framed windows (-X and +X).
            AddFramedCabinWindowX(b, -hw - 0.02f, winY, 0.20f, 1.04f, 0.90f, -1f, plankDark, logSun, recessDark);
            AddFramedCabinWindowX(b,  hw + 0.02f, winY, 0.20f, 1.04f, 0.90f,  1f, plankDark, logSun, recessDark);

            // 6. Overhanging timber roof eaves, exposed rafter tails, thick sculpted snow roof & clustered icicles!
            float eaveY = wallTopY - 0.30f;
            SetSurf(b, RealLook.Planks, 0.45f, false, 0.38f);
            AddRoofSlab(b, -roofOverX, 0f, eaveY, ridgeY, roofBackZ, roofFrontZ, 0.17f, plankDark, plankDark, plankMid);
            AddRoofSlab(b,  roofOverX, 0f, eaveY, ridgeY, roofBackZ, roofFrontZ, 0.17f, plankDark, plankDark, plankMid);

            // Exposed rafter tails protruding neatly along both eaves.
            const int rafters = 7;
            for (int r = 0; r < rafters; r++)
            {
                float rz = Mathf.Lerp(roofBackZ + 0.35f, roofFrontZ - 0.35f, r / (float)(rafters - 1));
                AddBox(b, new Vector3(-roofOverX + 0.14f, eaveY - 0.06f, rz), new Vector3(0.45f, 0.12f, 0.11f), plankDark, plankDark, plankMid);
                AddBox(b, new Vector3( roofOverX - 0.14f, eaveY - 0.06f, rz), new Vector3(0.45f, 0.12f, 0.11f), plankDark, plankDark, plankMid);
            }

            // Thick lumpy undulating snow blanket draped over both roof slopes!
            const int snowSegsZ = 4;
            for (int sz = 0; sz < snowSegsZ; sz++)
            {
                float z0 = Mathf.Lerp(roofBackZ - 0.12f, roofFrontZ + 0.12f, sz / (float)snowSegsZ);
                float z1 = Mathf.Lerp(roofBackZ - 0.12f, roofFrontZ + 0.12f, (sz + 1) / (float)snowSegsZ);
                float thL = 0.48f + 0.14f * SceneryNoise.Hash(sz, seed, 61);
                float thR = 0.48f + 0.14f * SceneryNoise.Hash(sz, seed, 67);
                SetSurf(b, RealLook.Snow, 0.30f, false, 0.10f);
                AddRoofSlab(b, -roofOverX - 0.14f, 0f, eaveY + 0.16f, ridgeY + 0.17f, z0, z1, thL, RealSnowMid, RealSnowShd, RealSnowSun);
                SetSurf(b, RealLook.Snow, 0.30f, false, 0.04f);
                AddRoofSlab(b,  roofOverX + 0.14f, 0f, eaveY + 0.16f, ridgeY + 0.17f, z0, z1, thR, RealSnowSun, RealSnowShd, RealSnowSun);
            }

            // Clustered slender icicles dangling along both overhanging eaves!
            for (int ic = 0; ic < 7; ic++)
            {
                float iz = Mathf.Lerp(roofBackZ + 0.35f, roofFrontZ - 0.35f, ic / 6f);
                float iLen = 0.36f + 0.38f * SceneryNoise.Hash(ic, seed, 73);
                AddRealIcicle(b, new Vector3(-roofOverX + 0.04f, eaveY - 0.02f, iz), 0.065f, iLen, seed + ic * 13);
                AddRealIcicle(b, new Vector3( roofOverX - 0.04f, eaveY - 0.02f, iz), 0.065f, iLen * 0.90f, seed + ic * 29);
            }

            // 7. Stacked rough-stone chimney + iron stove-pipe flue cap + snow shoulder!
            float chimX = variant == 0 ? (hw * 0.52f) : (-hw * 0.52f);
            float chimZ = -hd * 0.35f;
            SetSurf(b, RealLook.StoneBlock, 0.34f, false, 0.18f);
            AddChippedStoneBlock(b, new Vector3(chimX, ridgeY + 0.35f, chimZ), new Vector3(0.96f, 2.48f, 0.96f),
                seed + 97, RealGreyRockDark, RealGreyRockMid, RealGreyRockLight, chipAmt: 0.05f);
            SetSurf(b, RealLook.Snow, 0.30f, false, 0.04f);
            AddChippedStoneBlock(b, new Vector3(chimX, ridgeY + 1.62f, chimZ), new Vector3(1.14f, 0.22f, 1.14f),
                seed + 103, RealSnowShd, RealSnowMid, RealSnowSun, chipAmt: 0.06f);
            // Iron chimney rain cowl & flange right at chimney top.
            SetSurf(b, RealLook.RustMetal, 0.35f, false, 0.16f);
            AddSmoothWrappedCylinder(b, new Vector3(chimX, ridgeY + 1.72f, chimZ), new Vector3(chimX, ridgeY + 2.02f, chimZ),
                0.20f, 0.18f, 6, ironDark, new Color(0.28f, 0.26f, 0.25f), true, false);

            // 8. Stacked round firewood billets + leaning wooden skis + snowdrifts against foundation!
            float stackX = variant == 0 ? (-hw - 0.42f) : (hw + 0.42f);
            for (int row = 0; row < 3; row++)
            {
                for (int col = 0; col < 3; col++)
                {
                    float fy = 0.96f + row * 0.24f;
                    float fz = -0.82f + col * 0.28f;
                    float lenJit = 0.58f + (SceneryNoise.Hash(row * 5 + col, seed, 113) - 0.5f) * 0.10f;
                    SetSurf(b, RealLook.PineBark, 0.46f, false, 0.24f);
                    AddSmoothWrappedCylinder(b, new Vector3(stackX - lenJit * 0.5f, fy, fz), new Vector3(stackX + lenJit * 0.5f, fy, fz),
                        0.11f, 0.10f, 5, logDark, logSun, true, true, 0f, RealLook.Planks, logEnd);
                }
            }
            // Pair of wooden skis leaning against the cabin front wall beside the door!
            SetSurf(b, RealLook.Planks, 0.42f, true, 0.08f);
            Color skiCol = variant == 0 ? new Color(0.56f, 0.22f, 0.16f) : new Color(0.20f, 0.34f, 0.44f);
            for (int sk = 0; sk < 2; sk++)
            {
                float sx = (variant == 0 ? 0.96f : -0.96f) + sk * 0.16f;
                GreenWorldMeshes.AddOrientedBeam(b,
                    new Vector3(sx, 0.90f, hd + 0.42f),
                    new Vector3(sx + 0.04f, 2.52f, hd + 0.08f),
                    0.052f, 0.016f, plankDark, skiCol, Vector3.forward);
            }

            // Banked snowdrifts hugging the foundation walls & porch corners!
            AddRealSnowCapPad(b, new Vector3(-hw - 0.45f, 0.34f, 0.65f), new Vector3(1.15f, 0.58f, 2.35f), seed + 131, foot: 0.15f);
            AddRealSnowCapPad(b, new Vector3( hw + 0.45f, 0.30f, -0.55f), new Vector3(1.05f, 0.52f, 2.15f), seed + 139, foot: 0.15f);
            AddRealSnowCapPad(b, new Vector3(0f, 0.24f, -hd - 0.55f), new Vector3(2.85f, 0.60f, 1.10f), seed + 149, foot: 0.15f);

            SetSurf(b, 0);
            return b.ToMesh("AlpineLogHut_" + variant + "|R");
        }

        static void AddFramedCabinWindowZ(SceneryMeshBuilder b, float cx, float cy, float wallZ, float w, float h,
                                          bool withShutters, Color darkW, Color lightW, Color shutC, Color shutDk,
                                          Color ironC, Color backC)
        {
            float hw = w * 0.5f;
            float hh = h * 0.5f;
            // Recessed dark interior box.
            SetSurf(b, 0, 0f, false, 0.50f);
            AddBox(b, new Vector3(cx, cy, wallZ - 0.02f), new Vector3(w - 0.06f, h - 0.06f, 0.08f), backC, backC, backC);

            // Outer frame jambs, top lintel & sill.
            SetSurf(b, RealLook.Planks, 0.46f, true, 0.18f);
            AddBox(b, new Vector3(cx - hw - 0.04f, cy, wallZ + 0.04f), new Vector3(0.09f, h + 0.14f, 0.14f), lightW, darkW, lightW);
            AddBox(b, new Vector3(cx + hw + 0.04f, cy, wallZ + 0.04f), new Vector3(0.09f, h + 0.14f, 0.14f), lightW, darkW, lightW);
            SetSurf(b, RealLook.Planks, 0.46f, false, 0.16f);
            AddBox(b, new Vector3(cx, cy + hh + 0.05f, wallZ + 0.05f), new Vector3(w + 0.22f, 0.10f, 0.16f), lightW, darkW, RealSnowMid);
            AddBox(b, new Vector3(cx, cy - hh - 0.05f, wallZ + 0.07f), new Vector3(w + 0.26f, 0.09f, 0.20f), lightW, darkW, RealSnowSun);
            // Cross muntin bars proud of the glowing glass pane (glass sits at wallZ + 0.045).
            AddBox(b, new Vector3(cx, cy, wallZ + 0.068f), new Vector3(0.045f, h - 0.04f, 0.04f), darkW, darkW, lightW);
            AddBox(b, new Vector3(cx, cy, wallZ + 0.068f), new Vector3(w - 0.04f, 0.045f, 0.04f), darkW, darkW, lightW);

            if (withShutters)
            {
                SetSurf(b, RealLook.Planks, 0.36f, true, 0.14f);
                AddBox(b, new Vector3(cx - hw - 0.24f, cy, wallZ + 0.06f), new Vector3(0.28f, h + 0.04f, 0.07f), shutC, shutDk, shutC);
                AddBox(b, new Vector3(cx + hw + 0.24f, cy, wallZ + 0.06f), new Vector3(0.28f, h + 0.04f, 0.07f), shutC, shutDk, shutC);
                SetSurf(b, RealLook.RustMetal, 0.30f, false, 0.12f);
                AddBox(b, new Vector3(cx - hw - 0.18f, cy + hh * 0.55f, wallZ + 0.10f), new Vector3(0.22f, 0.04f, 0.02f), ironC, ironC, ironC);
                AddBox(b, new Vector3(cx + hw + 0.18f, cy + hh * 0.55f, wallZ + 0.10f), new Vector3(0.22f, 0.04f, 0.02f), ironC, ironC, ironC);
            }
        }

        static void AddFramedCabinWindowX(SceneryMeshBuilder b, float wallX, float cy, float cz, float w, float h,
                                          float sideSign, Color darkW, Color lightW, Color backC)
        {
            float hw = w * 0.5f;
            float hh = h * 0.5f;
            SetSurf(b, 0, 0f, false, 0.50f);
            AddBox(b, new Vector3(wallX - sideSign * 0.02f, cy, cz), new Vector3(0.08f, h - 0.06f, w - 0.06f), backC, backC, backC);

            SetSurf(b, RealLook.Planks, 0.46f, true, 0.18f);
            AddBox(b, new Vector3(wallX + sideSign * 0.04f, cy, cz - hw - 0.04f), new Vector3(0.14f, h + 0.14f, 0.09f), lightW, darkW, lightW);
            AddBox(b, new Vector3(wallX + sideSign * 0.04f, cy, cz + hw + 0.04f), new Vector3(0.14f, h + 0.14f, 0.09f), lightW, darkW, lightW);
            SetSurf(b, RealLook.Planks, 0.46f, false, 0.16f);
            AddBox(b, new Vector3(wallX + sideSign * 0.05f, cy + hh + 0.05f, cz), new Vector3(0.16f, 0.10f, w + 0.22f), lightW, darkW, RealSnowMid);
            AddBox(b, new Vector3(wallX + sideSign * 0.07f, cy - hh - 0.05f, cz), new Vector3(0.20f, 0.09f, w + 0.26f), lightW, darkW, RealSnowSun);
            AddBox(b, new Vector3(wallX + sideSign * 0.068f, cy, cz), new Vector3(0.04f, h - 0.04f, 0.045f), darkW, darkW, lightW);
            AddBox(b, new Vector3(wallX + sideSign * 0.068f, cy, cz), new Vector3(0.04f, 0.045f, w - 0.04f), darkW, darkW, lightW);
        }

        static Mesh BuildRealAlpineHutWindowGlow(int variant)
        {
            var b = new SceneryMeshBuilder();
            SetSurf(b, 0, 0f, false, 0f);

            float w = variant == 0 ? 5.8f : 6.4f;
            float d = variant == 0 ? 4.8f : 5.2f;
            float hw = w * 0.5f;
            float hd = d * 0.5f;
            float wallBaseY = 0.90f;
            float wallTopY = wallBaseY + 7 * 0.38f;
            float winY = wallBaseY + 1.44f;

            // Warm hearth glow gradient (brighter amber at lower half, softer golden-orange near ceiling).
            Color glowBot = new Color(1.00f, 0.90f, 0.62f);
            Color glowTop = new Color(0.82f, 0.60f, 0.34f);

            // Front (+Z) twin windows.
            float[] frontWinX = { -hw * 0.56f, hw * 0.56f };
            float fz = hd + 0.065f;
            for (int i = 0; i < frontWinX.Length; i++)
            {
                float cx = frontWinX[i];
                AddWindowGlowQuadZ(b, cx - 0.43f, cx + 0.43f, winY - 0.41f, winY + 0.41f, fz, glowBot, glowTop);
            }
            // Small front gable attic window (slightly dimmer warm lamp; keep alpha = 1 so zero foliage sway!).
            AddWindowGlowQuadZ(b, -0.27f, 0.27f, wallTopY + 1.05f - 0.27f, wallTopY + 1.05f + 0.27f, hd + 0.055f,
                new Color(glowBot.r * 0.85f, glowBot.g * 0.85f, glowBot.b * 0.85f, 1f),
                new Color(glowTop.r * 0.80f, glowTop.g * 0.80f, glowTop.b * 0.80f, 1f));

            // Left (-X) & Right (+X) side windows.
            float lx = -hw - 0.065f;
            float rx =  hw + 0.065f;
            // Facing -X: (z1, y0) -> (z1, y1) -> (z0, y1) -> (z0, y0) => Cross((0,+1,0), (0,+1,-1)) = (-1,0,0) = -X!
            b.AddFlatQuad(
                new Vector3(lx, winY - 0.41f, 0.20f + 0.48f),
                new Vector3(lx, winY + 0.41f, 0.20f + 0.48f),
                new Vector3(lx, winY + 0.41f, 0.20f - 0.48f),
                new Vector3(lx, winY - 0.41f, 0.20f - 0.48f),
                glowBot, glowTop, glowTop, glowBot);
            // Facing +X: (z0, y0) -> (z0, y1) -> (z1, y1) -> (z1, y0) => Cross((0,+1,0), (0,+1,+1)) = (+1,0,0) = +X!
            b.AddFlatQuad(
                new Vector3(rx, winY - 0.41f, 0.20f - 0.48f),
                new Vector3(rx, winY + 0.41f, 0.20f - 0.48f),
                new Vector3(rx, winY + 0.41f, 0.20f + 0.48f),
                new Vector3(rx, winY - 0.41f, 0.20f + 0.48f),
                glowBot, glowTop, glowTop, glowBot);

            // Warm porch lantern glass globe beside the front doorway!
            float lantX = variant == 0 ? 0.88f : -0.88f;
            float lantY = wallBaseY + 1.96f - 0.18f;
            float lantZ = hd + 0.32f;
            AddBox(b, new Vector3(lantX, lantY, lantZ), new Vector3(0.16f, 0.24f, 0.16f),
                glowBot, glowTop, glowBot);

            return b.ToMesh("AlpineHutWinGlow_" + variant + "|R");
        }

        static Mesh BuildRealAlpineLanternPost()
        {
            var b = new SceneryMeshBuilder();
            Color woodDark = new Color(0.28f, 0.20f, 0.14f);
            Color woodMid  = new Color(0.46f, 0.34f, 0.23f);
            Color ironDark = new Color(0.18f, 0.19f, 0.21f);

            // Split pine lantern post buried in a small snow drift + wrought-iron arm + hooded lantern frame.
            SetSurf(b, RealLook.PineBark, 0.46f, false, 0.20f);
            AddSmoothWrappedCylinder(b, new Vector3(0f, -0.35f, 0f), new Vector3(0.04f, 2.75f, 0f),
                0.13f, 0.10f, 5, woodDark, woodMid, true, false, 0f, RealLook.Planks, woodMid);
            AddRealSnowCapPad(b, new Vector3(0.04f, 2.76f, 0f), new Vector3(0.17f, 0.11f, 0.17f), 75911);

            // Cross arm + diagonal timber brace pointing toward +Z (toward the road).
            SetSurf(b, RealLook.Planks, 0.46f, false, 0.16f);
            AddBox(b, new Vector3(0.02f, 2.52f, 0.34f), new Vector3(0.11f, 0.11f, 0.78f), woodMid, woodDark, RealSnowSun);
            GreenWorldMeshes.AddOrientedBeam(b, new Vector3(0.02f, 2.02f, 0.06f), new Vector3(0.02f, 2.48f, 0.50f),
                0.045f, 0.045f, woodDark, woodMid, Vector3.right);

            // Wrought-iron lantern cap, bottom base & corner bars hanging at (0.02, 2.18, 0.64).
            SetSurf(b, RealLook.RustMetal, 0.32f, false, 0.18f);
            AddBox(b, new Vector3(0.02f, 2.42f, 0.64f), new Vector3(0.04f, 0.14f, 0.04f), ironDark, ironDark, ironDark);
            AddBox(b, new Vector3(0.02f, 2.34f, 0.64f), new Vector3(0.32f, 0.08f, 0.32f), ironDark, ironDark, RealSnowSun);
            AddBox(b, new Vector3(0.02f, 1.98f, 0.64f), new Vector3(0.28f, 0.06f, 0.28f), ironDark, ironDark, ironDark);

            // Banked snow collar at the base of the lantern post.
            AddRealSnowCapPad(b, new Vector3(-0.08f, 0.18f, -0.06f), new Vector3(0.62f, 0.34f, 0.58f), 75937, foot: 0.15f);

            SetSurf(b, 0);
            return b.ToMesh("AlpineLanternPost|R");
        }

        static Mesh BuildRealAlpineLanternGlow()
        {
            var b = new SceneryMeshBuilder();
            SetSurf(b, 0, 0f, false, 0f);
            Color warmBot = new Color(1.00f, 0.92f, 0.62f, 1f);
            Color warmTop = new Color(0.92f, 0.68f, 0.34f, 1f);
            AddBox(b, new Vector3(0.02f, 2.16f, 0.64f), new Vector3(0.20f, 0.30f, 0.20f), warmBot, warmTop, warmBot);
            return b.ToMesh("AlpineLanternGlow|R");
        }

        static void AddWindowGlowQuadZ(SceneryMeshBuilder b, float x0, float x1, float y0, float y1, float z, Color botC, Color topC)
        {
            // Facing +Z: Cross((0,+1,0), (-1,+1,0)) = (0,0,+1) = +Z!
            b.AddFlatQuad(
                new Vector3(x1, y0, z), new Vector3(x1, y1, z),
                new Vector3(x0, y1, z), new Vector3(x0, y0, z),
                botC, topC, topC, botC);
        }

        static Mesh BuildRealAlpineChimneySmoke(int variant)
        {
            var b = new SceneryMeshBuilder();
            SetSurf(b, 0, 0f, false, 0f);
            int seed = 75850 + variant * 313;

            Color smokeDark = new Color(0.76f, 0.81f, 0.86f);
            Color smokeMid  = new Color(0.87f, 0.90f, 0.93f);
            Color smokeTop  = new Color(0.94f, 0.96f, 0.98f);

            float driftX = variant == 0 ? 2.4f : (variant == 1 ? -2.1f : 1.8f);
            float driftZ = variant == 2 ? -1.9f : 1.5f;

            const int puffs = 5;
            for (int p = 0; p < puffs; p++)
            {
                float u = p / (float)(puffs - 1);
                float curl = Mathf.Sin(u * Mathf.PI * 1.4f + variant) * 0.45f;
                Vector3 center = new Vector3(
                    driftX * u * u + curl,
                    0.35f + u * 6.2f,
                    driftZ * u * u - curl * 0.6f);
                float rx = Mathf.Lerp(0.32f, 1.38f, u);
                float ry = Mathf.Lerp(0.34f, 0.96f, u);
                float rz = Mathf.Lerp(0.30f, 1.28f, u);
                FoliageMeshes.AddOrganicCanopyLobe(b, center, new Vector3(rx, ry, rz),
                    segs: 6, rings: 2, noiseAmp: 0.16f, seed: seed + p * 37,
                    minY: center.y - ry, maxY: center.y + ry,
                    smokeDark, smokeMid, smokeTop);
            }

            return b.ToMesh("AlpineChimneySmoke_" + variant + "|R");
        }

        static Mesh BuildRealIceCrystalCluster(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 76150 + variant * 419;

            // Fractured light-turquoise ice blades & sheared shards with bevelled edges, deep blue in inner cracks,
            // 3.5..4.5 m Ice tiles, snow/frost on upper faces & snow drift cushion at the foot!
            AddRealSnowCapPad(b, new Vector3(0f, 0.20f, 0f), new Vector3(1.42f, 0.42f, 1.28f), seed, foot: 0.15f);

            int blocks = 3 + (variant % 2);
            for (int k = 0; k < blocks; k++)
            {
                float h  = (k == 0 ? 2.85f : (1.35f + 1.05f * SceneryNoise.Hash(k, seed, 5))) + variant * 0.20f;
                float wx = k == 0 ? 1.15f : (0.62f + 0.36f * SceneryNoise.Hash(k, seed, 13));
                float tz = k == 0 ? 0.66f : (0.38f + 0.24f * SceneryNoise.Hash(k, seed, 17));
                float ang = (k / (float)blocks) * (Mathf.PI * 2f) + variant * 0.7f;
                float ox = k == 0 ? 0f : Mathf.Cos(ang) * 0.56f;
                float oz = k == 0 ? 0f : Mathf.Sin(ang) * 0.56f;
                float lx = k == 0 ? 0.28f : Mathf.Cos(ang) * 0.62f;
                float lz = k == 0 ? -0.14f : Mathf.Sin(ang) * 0.62f;

                AddFracturedIceBlade(b,
                    basePos: new Vector3(ox, -0.12f, oz),
                    widthX: wx, thickZ: tz, height: h,
                    yawRad: ang + 0.35f,
                    leanX: lx, leanZ: lz,
                    topTiltX: 0.48f * ((k & 1) == 0 ? 1f : -1f),
                    topTiltZ: 0.32f,
                    uvScale: 0.76f, // ~3.95 m Ice tile
                    crackSideA: k > 0 ? 4 : -1, crackSideB: -1,
                    seed: seed + k * 41, snowCap: (k == 0 || k == 1), addIcicles: false);
            }

            SetSurf(b, 0);
            return b.ToMesh("IceCrystal_" + variant + "|R");
        }

        /// <summary>A beam without its hidden ends (the foot is in the snow, rails end inside the posts).</summary>
        static void AddOpenBeam(SceneryMeshBuilder b, Vector3 foot, Vector3 end, float halfW, float halfH,
                                Color colDark, Color colLight, Vector3 upHint, bool capEnd)
        {
            Vector3 fwd = (end - foot).normalized;
            Vector3 r = Vector3.Cross(upHint, fwd).normalized * halfW;
            Vector3 u = Vector3.Cross(fwd, r).normalized * halfH;
            Vector3 a00 = foot - r - u, a10 = foot + r - u, a11 = foot + r + u, a01 = foot - r + u;
            Vector3 b00 = end - r - u, b10 = end + r - u, b11 = end + r + u, b01 = end - r + u;
            b.AddFlatQuad(a01, b01, b11, a11, colLight, colLight, colLight, colLight);
            b.AddFlatQuad(a10, b10, b00, a00, colDark, colDark, colDark, colDark);
            b.AddFlatQuad(a10, a11, b11, b10, colDark, colLight, colLight, colDark);
            b.AddFlatQuad(b00, b01, a01, a00, colDark, colLight, colLight, colDark);
            if (capEnd) b.AddFlatQuad(b10, b11, b01, b00, colDark, colLight, colLight, colDark);
        }

        static Mesh BuildRealSkiFenceBay(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 77150 + variant * 311;

            // Split-wood alpine mountain fence half buried in wind-sculpted snow drifts!
            Color woodSun   = new Color(0.56f, 0.42f, 0.29f);
            Color woodMid   = new Color(0.44f, 0.33f, 0.23f);
            Color woodDark  = new Color(0.28f, 0.21f, 0.15f);
            Color woodGrey  = new Color(0.54f, 0.49f, 0.44f); // weathered silver-brown split pine

            float len = SkiFenceBayLength;
            float postH = 1.58f;

            // 1. Two rough split/round mountain-pine fence posts with slight lean, wire ties & snow caps.
            float[] postZs = { 0.0f, len * 0.5f };
            for (int pIdx = 0; pIdx < postZs.Length; pIdx++)
            {
                float pz = postZs[pIdx];
                float pTop = postH + (SceneryNoise.Hash(pIdx, seed, 5) - 0.5f) * 0.14f;
                float leanX = (SceneryNoise.Hash(pIdx, seed, 9) - 0.5f) * 0.09f;
                float leanZ = (SceneryNoise.Hash(pIdx, seed, 11) - 0.5f) * 0.08f;

                SetSurf(b, RealLook.PineBark, 0.46f, false, 0.20f);
                AddSmoothWrappedCylinder(b, new Vector3(0.06f, -0.22f, pz), new Vector3(0.06f + leanX, pTop, pz + leanZ),
                    0.125f, 0.105f, 5, woodDark, woodMid, true, false, pIdx * 0.5f, RealLook.Planks, woodSun);

                // Snow cushion resting on top of each post!
                AddRealSnowCapPad(b, new Vector3(0.06f + leanX, pTop + 0.005f, pz + leanZ),
                    new Vector3(0.135f, 0.10f, 0.135f), seed + pIdx * 23);

            }

            // 2. Twin rough split horizontal rails (slight uneven vertical tilt & gaps at ends).
            float lowTilt = (SceneryNoise.Hash(variant, seed, 17) - 0.5f) * 0.08f;
            float hiTilt  = (SceneryNoise.Hash(variant, seed, 21) - 0.5f) * 0.08f;
            SetSurf(b, RealLook.Planks, 0.46f, false, 0.24f);
            AddOpenBeam(b, new Vector3(0.02f, 0.46f - lowTilt, -0.05f),
                new Vector3(0.02f, 0.46f + lowTilt, len + 0.05f), 0.055f, 0.065f, woodDark, woodMid, Vector3.up, capEnd: false);
            SetSurf(b, RealLook.Planks, 0.46f, false, 0.12f);
            AddOpenBeam(b, new Vector3(0.02f, 1.18f + hiTilt, -0.05f),
                new Vector3(0.02f, 1.18f - hiTilt, len + 0.05f), 0.058f, 0.068f, woodDark, woodSun, Vector3.up, capEnd: false);

            // Narrow snow strip perched along top of the upper split rail!
            SetSurf(b, RealLook.Snow, 0.30f, false, 0.04f);
            AddOpenBeam(b, new Vector3(0.02f, 1.26f + hiTilt, 0.15f),
                new Vector3(0.02f, 1.26f - hiTilt, len - 0.15f), 0.055f, 0.040f, RealSnowShd, RealSnowSun, Vector3.up, capEnd: false);

            // 3. Rough split-wood vertical/slightly crooked pickets of different widths & lengths, half buried!
            const int picketCount = 7;
            float baseTilt = variant == 1 ? -0.10f : 0.10f;
            for (int k = 0; k < picketCount; k++)
            {
                float sz = (k + 0.5f) * (len / picketCount) + (SceneryNoise.Hash(k, seed, 29) - 0.5f) * 0.12f;
                float pH = 1.24f + (SceneryNoise.Hash(k, seed, 31) - 0.4f) * 0.32f;
                float pW = 0.110f + 0.050f * SceneryNoise.Hash(k, seed, 37);
                float tilt = baseTilt + (SceneryNoise.Hash(k, seed, 41) - 0.5f) * 0.14f;
                float xJit = -0.07f + (SceneryNoise.Hash(k, seed, 43) - 0.5f) * 0.03f;
                Vector3 bot = new Vector3(xJit, -0.05f, sz - tilt * 0.42f);
                Vector3 top = new Vector3(xJit, pH, sz + tilt * 0.42f);
                Color pCol = (k % 3 == 0) ? woodGrey : ((k & 1) == 0 ? woodSun : woodMid);

                SetSurf(b, RealLook.Planks, 0.46f, turn: true, shade: 0.16f);
                AddOpenBeam(b, bot, top, pW * 0.5f, 0.024f, woodDark, pCol, Vector3.right, capEnd: true);
            }

            // 4. Heavy sculpted snow drifts burying the lower half of the split-wood fence!
            float d1H = 0.52f + 0.16f * SceneryNoise.Hash(variant, seed, 53);
            float d2H = 0.44f + 0.18f * SceneryNoise.Hash(variant, seed, 59);
            AddRealSnowCapPad(b, new Vector3(0.46f, d1H * 0.55f, len * 0.30f), new Vector3(0.76f, d1H, len * 0.42f), seed + 61, foot: 0.45f);
            AddRealSnowCapPad(b, new Vector3(0.36f, d2H * 0.55f, len * 0.74f), new Vector3(0.68f, d2H, len * 0.38f), seed + 71, foot: 0.45f);
            // Smaller snow lip spilling under the lower rail on the track-facing base (strictly <= 0.18m inward, never on road!).
            AddRealSnowCapPad(b, new Vector3(-0.08f, 0.22f, len * 0.52f), new Vector3(0.28f, 0.28f, len * 0.44f), seed + 83, foot: 0.45f);

            SetSurf(b, 0);
            return b.ToMesh("SkiFenceBay_" + variant + "|R");
        }

        public static Mesh BuildFrozenLakeIceReal(BiomeWorldLayout.BasinSite lake, int seed)
        {
            var b = new SceneryMeshBuilder();
            const int segs = 28;
            const int rings = 4;
            float[] rFrac = { 0.32f, 0.64f, 0.94f, 1.24f };
            Color[] ringCols =
            {
                new Color(0.24f, 0.50f, 0.72f), // deep clear dark-blue center ice
                new Color(0.38f, 0.64f, 0.82f), // mid translucent glacier blue
                new Color(0.60f, 0.80f, 0.92f), // frosted pale shore ice
                new Color(0.80f, 0.89f, 0.96f)  // snow-crusted outer tuck under bank
            };

            var pts = new Vector3[rings, segs];
            for (int r = 0; r < rings; r++)
            {
                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f);
                    float w = 1f + 0.11f * Mathf.Sin(a * 3f + seed * 0.37f) + 0.065f * Mathf.Cos(a * 5f - seed * 0.23f);
                    pts[r, j] = BiomeWorldLayout.BasinWorldPoint(lake,
                        Mathf.Cos(a) * lake.RadiusX * rFrac[r] * w,
                        Mathf.Sin(a) * lake.RadiusZ * rFrac[r] * w,
                        lake.SurfaceY);
                }
            }

            Vector3 center = new Vector3(lake.Center.x, lake.SurfaceY, lake.Center.z);
            SetSurf(b, RealLook.Ice, 0.42f, false, 0.16f);
            for (int j = 0; j < segs; j++)
            {
                int jN = (j + 1) % segs;
                b.AddFlatTriangle(center, pts[0, jN], pts[0, j], ringCols[0], ringCols[0], ringCols[0]);
            }

            for (int r = 0; r < rings - 1; r++)
            {
                SetSurf(b, r == rings - 2 ? RealLook.PatchySnow : RealLook.Ice, r == rings - 2 ? 0.34f : 0.42f, false, r == 0 ? 0.12f : 0.04f);
                for (int j = 0; j < segs; j++)
                {
                    int jN = (j + 1) % segs;
                    b.AddFlatQuad(pts[r, j], pts[r, jN], pts[r + 1, jN], pts[r + 1, j],
                        ringCols[r], ringCols[r], ringCols[r + 1], ringCols[r + 1]);
                }
            }

            SetSurf(b, 0);
            return b.ToMesh("FrozenLakeIceReal");
        }

        static Mesh BuildRealFrozenLakeDetailsMesh(BiomeWorldLayout.BasinSite lake, int seed)
        {
            var b = new SceneryMeshBuilder();
            const int segs = 28;
            float yCrack = lake.SurfaceY + 0.032f;
            float yRim   = lake.SurfaceY + 0.072f;

            // 1. Snow-drifted shoreline collar with Snow photo surface.
            for (int j = 0; j < segs; j++)
            {
                float a0 = (j / (float)segs) * (Mathf.PI * 2f);
                float a1 = ((j + 1) / (float)segs) * (Mathf.PI * 2f);
                float w0 = 1f + 0.11f * Mathf.Sin(a0 * 3f + seed * 0.37f) + 0.065f * Mathf.Cos(a0 * 5f - seed * 0.23f);
                float w1 = 1f + 0.11f * Mathf.Sin(a1 * 3f + seed * 0.37f) + 0.065f * Mathf.Cos(a1 * 5f - seed * 0.23f);

                Vector3 in0  = BiomeWorldLayout.BasinWorldPoint(lake, Mathf.Cos(a0) * lake.RadiusX * 0.80f * w0, Mathf.Sin(a0) * lake.RadiusZ * 0.80f * w0, yCrack);
                Vector3 out0 = BiomeWorldLayout.BasinWorldPoint(lake, Mathf.Cos(a0) * lake.RadiusX * 1.15f * w0, Mathf.Sin(a0) * lake.RadiusZ * 1.15f * w0, yRim);
                Vector3 in1  = BiomeWorldLayout.BasinWorldPoint(lake, Mathf.Cos(a1) * lake.RadiusX * 0.80f * w1, Mathf.Sin(a1) * lake.RadiusZ * 0.80f * w1, yCrack);
                Vector3 out1 = BiomeWorldLayout.BasinWorldPoint(lake, Mathf.Cos(a1) * lake.RadiusX * 1.15f * w1, Mathf.Sin(a1) * lake.RadiusZ * 1.15f * w1, yRim);

                SetSurf(b, RealLook.Snow, 0.30f, false, (j % 3 == 0) ? 0.14f : 0.03f);
                Color snowEdge = (j % 3) == 0 ? RealSnowShd : RealSnowSun;
                b.AddFlatQuad(in0, in1, out1, out0, RealIceFrost, RealIceFrost, snowEdge, snowEdge);
            }

            // 2. Pressure cracks & curved skate glide arcs across the ice surface.
            SetSurf(b, RealLook.Ice, 0.30f, false, 0.04f);
            Color skateBright = new Color(0.90f, 0.96f, 1.00f);
            Color skateSoft   = new Color(0.68f, 0.85f, 0.95f);
            int scratchCount = lake.RadiusX >= 22f ? 20 : 12;
            for (int cIdx = 0; cIdx < scratchCount; cIdx++)
            {
                float cx = (SceneryNoise.Hash(cIdx, seed, 7) - 0.5f) * lake.RadiusX * 0.90f;
                float cz = (SceneryNoise.Hash(cIdx, seed, 13) - 0.5f) * lake.RadiusZ * 0.90f;
                float arcRad = Mathf.Min(lake.RadiusX, lake.RadiusZ) * (0.20f + 0.34f * SceneryNoise.Hash(cIdx, seed, 19));
                float startA = SceneryNoise.Hash(cIdx, seed, 29) * (Mathf.PI * 2f);
                float sweepA = (0.75f + 1.35f * SceneryNoise.Hash(cIdx, seed, 37)) * ((cIdx & 1) == 0 ? 1f : -1f);
                float halfW  = 0.048f + 0.036f * SceneryNoise.Hash(cIdx, seed, 43);

                const int arcSteps = 6;
                Vector3 prevPt = Vector3.zero;
                bool hasPrev = false;

                for (int sIdx = 0; sIdx <= arcSteps; sIdx++)
                {
                    float u = sIdx / (float)arcSteps;
                    float a = startA + sweepA * u;
                    float rLocal = arcRad * (0.86f + 0.28f * u);
                    float lx = cx + Mathf.Cos(a) * rLocal;
                    float lz = cz + Mathf.Sin(a) * rLocal;
                    float ex = lx / Mathf.Max(2f, lake.RadiusX);
                    float ez = lz / Mathf.Max(2f, lake.RadiusZ);
                    if (ex * ex + ez * ez > 0.60f) { hasPrev = false; continue; }

                    Vector3 curPt = BiomeWorldLayout.BasinWorldPoint(lake, lx, lz, yCrack + 0.005f * (cIdx % 3));
                    if (hasPrev)
                    {
                        Vector3 seg = curPt - prevPt;
                        seg.y = 0f;
                        if (seg.sqrMagnitude > 0.04f)
                        {
                            float wPrev = halfW * Mathf.Sin(Mathf.Clamp01((sIdx - 0.5f) / arcSteps) * Mathf.PI * 0.85f + 0.15f);
                            float wCur  = halfW * Mathf.Sin(Mathf.Clamp01((sIdx + 0.2f) / arcSteps) * Mathf.PI * 0.85f + 0.15f);
                            Vector3 perp = Vector3.Cross(Vector3.up, seg.normalized);
                            Color colA = (cIdx % 3 == 0) ? skateBright : skateSoft;
                            AddUpwardQuadAuto(b,
                                prevPt - perp * wPrev, curPt - perp * wCur,
                                curPt + perp * wCur, prevPt + perp * wPrev,
                                colA, skateBright, skateBright, colA);
                        }
                    }
                    prevPt = curPt;
                    hasPrev = true;
                }
            }

            SetSurf(b, 0);
            return b.ToMesh("FrozenLakeDetails|R");
        }

        /// <summary>
        /// Emits a shallow recessed parallel twin ski track strip along <paramref name="pts"/> onto <paramref name="b"/>
        /// using the Snow surface (depressed blue-shadow grooves flanked by crisp sunlit white snow edges).
        /// </summary>
        public static void AddSkiTrackRibbon(SceneryMeshBuilder b, List<Vector3> pts)
        {
            if (b == null || pts == null || pts.Count < 2) return;
            const float trackHalfGap = 0.22f; // 0.44 m between parallel skis
            const float grooveHalfW  = 0.085f;
            const float rimHalfW     = 0.145f;

            for (int side = -1; side <= 1; side += 2)
            {
                float lat = side * trackHalfGap;
                for (int i = 0; i < pts.Count - 1; i++)
                {
                    Vector3 a = pts[i];
                    Vector3 c = pts[i + 1];
                    Vector3 dir = c - a;
                    dir.y = 0f;
                    if (dir.sqrMagnitude < 0.01f) continue;
                    dir.Normalize();
                    Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;

                    Vector3 aC = a + right * lat;
                    Vector3 cC = c + right * lat;

                    // Shallow recessed groove center (cool powder-blue shadow) + raised snow rim edges!
                    Vector3 aL = aC - right * rimHalfW + Vector3.up * 0.045f;
                    Vector3 aGL = aC - right * grooveHalfW + Vector3.up * 0.014f;
                    Vector3 aGR = aC + right * grooveHalfW + Vector3.up * 0.014f;
                    Vector3 aR = aC + right * rimHalfW + Vector3.up * 0.045f;

                    Vector3 cL = cC - right * rimHalfW + Vector3.up * 0.045f;
                    Vector3 cGL = cC - right * grooveHalfW + Vector3.up * 0.014f;
                    Vector3 cGR = cC + right * grooveHalfW + Vector3.up * 0.014f;
                    Vector3 cR = cC + right * rimHalfW + Vector3.up * 0.045f;

                    SetSurf(b, RealLook.Snow, 0.28f, false, 0.24f);
                    AddUpwardQuadAuto(b, aGL, cGL, cGR, aGR, RealSnowDeep, RealSnowDeep, RealSnowShd, RealSnowShd);
                    SetSurf(b, RealLook.Snow, 0.28f, false, 0.02f);
                    AddUpwardQuadAuto(b, aL, cL, cGL, aGL, RealSnowSun, RealSnowSun, RealSnowShd, RealSnowShd);
                    AddUpwardQuadAuto(b, aGR, cGR, cR, aR, RealSnowShd, RealSnowShd, RealSnowSun, RealSnowSun);
                }
            }
            SetSurf(b, 0);
        }

        /// <summary>
        /// Emits one shallow boot footprint impression (depressed blue-shadow oval sole + crisp raised rim).
        /// </summary>
        public static void AddSnowFootprint(SceneryMeshBuilder b, Vector3 pos, Vector3 fwd, float footSide)
        {
            Vector3 f = new Vector3(fwd.x, 0f, fwd.z);
            if (f.sqrMagnitude < 1e-4f) f = Vector3.forward;
            f.Normalize();
            Vector3 r = Vector3.Cross(Vector3.up, f).normalized;
            Vector3 c = pos + r * (footSide * 0.16f);

            // Outer raised snow lip + inner recessed boot depression.
            Vector3 oF = c + f * 0.19f + Vector3.up * 0.042f;
            Vector3 oB = c - f * 0.18f + Vector3.up * 0.042f;
            Vector3 oL = c - r * 0.11f + Vector3.up * 0.042f;
            Vector3 oR = c + r * 0.11f + Vector3.up * 0.042f;

            Vector3 iF = c + f * 0.13f + Vector3.up * 0.012f;
            Vector3 iB = c - f * 0.12f + Vector3.up * 0.012f;
            Vector3 iL = c - r * 0.065f + Vector3.up * 0.012f;
            Vector3 iR = c + r * 0.065f + Vector3.up * 0.012f;

            SetSurf(b, RealLook.Snow, 0.28f, false, 0.30f);
            AddUpwardQuadAuto(b, iB, iL, iF, iR, RealSnowDeep, RealSnowDeep, RealSnowShd, RealSnowShd);
            SetSurf(b, RealLook.Snow, 0.28f, false, 0.04f);
            AddUpwardQuadAuto(b, oB, oL, iL, iB, RealSnowSun, RealSnowSun, RealSnowShd, RealSnowShd);
            AddUpwardQuadAuto(b, oL, oF, iF, iL, RealSnowSun, RealSnowSun, RealSnowShd, RealSnowShd);
            AddUpwardQuadAuto(b, oF, oR, iR, iF, RealSnowSun, RealSnowSun, RealSnowShd, RealSnowShd);
            AddUpwardQuadAuto(b, oR, oB, iB, iR, RealSnowSun, RealSnowSun, RealSnowShd, RealSnowShd);
            SetSurf(b, 0);
        }

        // =====================================================================================
        //  6. EMBER RIDGE & ASH BATTALION (VOLCANO) REAL-LOOK MESH BUILDERS
        // =====================================================================================

        static Mesh BuildRealBasaltColumnCluster(int variant, bool far, bool lavaLit)
        {
            var b = new SceneryMeshBuilder();
            int seed = 81150 + variant * 521 + (far ? 317 : 0) + (lavaLit ? 97 : 0);

            // Tight honeycomb-packed cluster of 5 to 14 touching six-sided basalt columns
            // (0.5 to 1.1 m thick, varied stepped heights, slight coherent lean, broken flat tops,
            // crisp horizontal fracture cracks) plus fallen snapped column segments at the foot!
            float baseHexYaw = variant * 0.42f + 0.18f;
            float baseR = far ? 0.44f : (0.36f + (variant % 2) * 0.04f); // diameter ~0.72..0.88 m (0.5..1.1 m with jitter!)
            float clusterLeanX = (variant % 2 == 0 ? 1f : -1f) * (0.06f + 0.03f * (variant % 3));
            float clusterLeanZ = (variant < 2 ? 0.05f : -0.05f);

            // Honeycomb hex-lattice offsets (in units of center-to-center spacing = sqrt(3) * baseR)
            // Center (0,0), inner ring of 6 touching neighbours, outer ring of 7 more touching neighbours = 14 slots!
            float s3 = 1.73205f;
            Vector2[] hexGrid =
            {
                new Vector2( 0.0f,  0.0f),
                new Vector2( s3,    0.0f),
                new Vector2( s3*0.5f,  1.5f),
                new Vector2(-s3*0.5f,  1.5f),
                new Vector2(-s3,    0.0f),
                new Vector2(-s3*0.5f, -1.5f),
                new Vector2( s3*0.5f, -1.5f),
                new Vector2( s3*1.5f,  1.5f),
                new Vector2( 0.0f,     3.0f),
                new Vector2(-s3*1.5f,  1.5f),
                new Vector2(-s3*1.5f, -1.5f),
                new Vector2( 0.0f,    -3.0f),
                new Vector2( s3*1.5f, -1.5f),
                new Vector2( s3*2.0f,  0.0f)
            };

            int[] nearCounts = { 9, 11, 14, 10 };
            int colCount = far ? (5 + (variant % 3)) : nearCounts[Mod(variant, nearCounts.Length)];
            float cosY = Mathf.Cos(baseHexYaw);
            float sinY = Mathf.Sin(baseHexYaw);

            for (int cIdx = 0; cIdx < colCount; cIdx++)
            {
                Vector2 g = hexGrid[cIdx] * (baseR * 0.96f); // slightly < 1.0 so neighbouring hex faces touch cleanly!
                float cx = g.x * cosY - g.y * sinY + (SceneryNoise.Hash(cIdx, seed, 3) - 0.5f) * 0.05f;
                float cz = g.x * sinY + g.y * cosY + (SceneryNoise.Hash(cIdx, seed, 5) - 0.5f) * 0.05f;

                // Column thickness strictly in 0.5..1.1 m range (radius 0.27..0.52 m).
                float rMul = cIdx == 0 ? 1.12f : (0.82f + 0.36f * SceneryNoise.Hash(cIdx, seed, 7));
                float hexR = Mathf.Clamp(baseR * rMul, 0.26f, 0.53f);

                // Stepped dramatic organ-pipe heights: tallest at center/inner core, stepped down to low stumps at outer rim!
                float ringTier = cIdx == 0 ? 0f : (cIdx <= 6 ? 1f : 2f);
                float hMin = ringTier == 0f ? 5.6f : (ringTier == 1f ? 2.6f : 1.15f);
                float hMax = ringTier == 0f ? 7.6f : (ringTier == 1f ? 6.0f : 3.45f);
                float colH = Mathf.Lerp(hMin, hMax, SceneryNoise.Hash(cIdx, seed, 13)) + variant * 0.22f;

                float colLeanX = (clusterLeanX + (SceneryNoise.Hash(cIdx, seed, 17) - 0.5f) * 0.05f) * colH;
                float colLeanZ = (clusterLeanZ + (SceneryNoise.Hash(cIdx, seed, 19) - 0.5f) * 0.05f) * colH;
                float topTilt = (SceneryNoise.Hash(cIdx, seed, 23) - 0.5f) * 0.26f;
                float colYaw = baseHexYaw + (SceneryNoise.Hash(cIdx, seed, 29) - 0.5f) * 0.10f;
                int crackCount = far ? 0 : (colH > 5.2f ? 2 : (colH > 2.5f ? 1 : 0));

                AddRealHexBasaltColumn(b, new Vector3(cx, -0.75f, cz), hexR, colH + 0.75f,
                    colYaw, colLeanX, colLeanZ, topTilt, seed + cIdx * 37, crackCount, lavaLit);
            }

            // Fallen broken hexagonal basalt column segments & rubble scree piled around the foot!
            if (!far)
            {
                int fallenCount = 2 + (variant % 3); // 2..4 fallen broken column pieces
                for (int f = 0; f < fallenCount; f++)
                {
                    float fa = (f / (float)fallenCount) * (Mathf.PI * 2f) + variant * 0.85f + 0.35f;
                    float dist = baseR * (3.1f + 0.85f * SceneryNoise.Hash(f, seed, 47));
                    Vector3 fPos = new Vector3(Mathf.Cos(fa) * dist, 0.16f, Mathf.Sin(fa) * dist);
                    float fYaw = fa + 1.15f + (SceneryNoise.Hash(f, seed, 53) - 0.5f) * 0.9f;
                    float fLen = 0.85f + 0.95f * SceneryNoise.Hash(f, seed, 59);
                    float fRad = 0.26f + 0.14f * SceneryNoise.Hash(f, seed, 61);
                    float fTilt = 0.06f + 0.22f * SceneryNoise.Hash(f, seed, 67);
                    bool litPiece = lavaLit && fPos.z > -0.1f;
                    AddFallenHexBasaltPiece(b, fPos, fRad, fLen, fYaw, fTilt, seed + 500 + f * 31, litPiece);
                }

                // Low broken Rubble scree tucked at column roots.
                for (int r = 0; r < 2; r++)
                {
                    float ra = r * 3.05f + variant * 0.9f + 0.5f;
                    float rr = baseR * 2.85f;
                    Vector3 rPos = new Vector3(Mathf.Cos(ra) * rr, 0.10f, Mathf.Sin(ra) * rr);
                    bool litChunk = lavaLit && rPos.z > -0.2f;
                    SetSurf(b, RealLook.Rubble, litChunk ? 0.10f : 0.22f, false, 0.26f);
                    Color botC = litChunk ? RealLavaBounceDim : RealBasaltBlack;
                    Color sideC = litChunk ? Color.Lerp(RealBasaltDark, RealLavaBounceDim, 0.40f) : RealBasaltMid;
                    AddChippedStoneBlock(b, rPos, new Vector3(0.88f, 0.42f, 0.72f), seed + 700 + r * 31,
                        botC, sideC, RealBasaltEdge, chipAmt: 0.14f);
                }
            }

            SetSurf(b, 0);
            return b.ToMesh((far ? "BasaltFar_" : (lavaLit ? "BasaltClusterLava_" : "BasaltCluster_")) + variant + "|R");
        }

        static void AddRealHexBasaltColumn(SceneryMeshBuilder b, Vector3 baseCenter, float radius, float height,
                                           float yaw, float leanX, float leanZ, float topTilt,
                                           int seed, int crackCount, bool lavaLit)
        {
            const int sides = 6;
            // Build ring pairs for each column segment separated by crisp recessed horizontal crack grooves!
            int segCount = crackCount + 1;
            // Ring layout: for each segment we emit [segBot, segTop], with a recessed crack groove between segTop[i] and segBot[i+1]!
            int ringCount = segCount * 2;
            var rings = new Vector3[ringCount][];
            var isCrackBand = new bool[ringCount - 1];

            float[] segBreaks = new float[segCount + 1];
            segBreaks[0] = 0f;
            segBreaks[segCount] = 1f;
            for (int k = 1; k < segCount; k++)
            {
                float frac = k / (float)segCount;
                segBreaks[k] = Mathf.Clamp(frac + (SceneryNoise.Hash(k, seed, 17) - 0.5f) * 0.14f, 0.22f, 0.82f);
            }

            // Precompute consistent hex corner radii so the column looks genuinely 6-sided and prismatic!
            var cornerMul = new float[sides];
            for (int s = 0; s < sides; s++)
                cornerMul[s] = 0.93f + 0.14f * SceneryNoise.Hash(s, seed, 11);

            float tiltAng = SceneryNoise.Hash(seed, 5, 23) * (Mathf.PI * 2f);
            float tiltCos = Mathf.Cos(tiltAng);
            float tiltSin = Mathf.Sin(tiltAng);

            float slipX = 0f;
            float slipZ = 0f;
            for (int seg = 0; seg < segCount; seg++)
            {
                if (seg > 0)
                {
                    // Tiny geological shear shift across horizontal fracture cracks!
                    slipX += (SceneryNoise.Hash(seg, seed, 31) - 0.5f) * 0.055f;
                    slipZ += (SceneryNoise.Hash(seg, seed, 37) - 0.5f) * 0.055f;
                }

                float u0 = segBreaks[seg] + (seg > 0 ? 0.012f : 0f);
                float u1 = segBreaks[seg + 1] - (seg < segCount - 1 ? 0.012f : 0f);
                int rBotIdx = seg * 2;
                int rTopIdx = seg * 2 + 1;
                rings[rBotIdx] = new Vector3[sides];
                rings[rTopIdx] = new Vector3[sides];

                if (seg < segCount - 1)
                    isCrackBand[rTopIdx] = true; // band from rTopIdx -> rTopIdx + 1 is the horizontal fracture crack!

                for (int s = 0; s < sides; s++)
                {
                    float a = yaw + (s / (float)sides) * (Mathf.PI * 2f);
                    float ca = Mathf.Cos(a);
                    float sa = Mathf.Sin(a);
                    float rLocal = radius * cornerMul[s];

                    // Base ring of this segment (indented slightly at crack lips for crisp dark horizontal fracture!).
                    float rScaleBot = (seg == 0) ? 1.03f : 0.92f;
                    float rScaleTop = (seg == segCount - 1) ? 0.97f : 0.92f;

                    Vector3 cBot = baseCenter + new Vector3(leanX * u0 + slipX, height * u0, leanZ * u0 + slipZ);
                    Vector3 cTop = baseCenter + new Vector3(leanX * u1 + slipX, height * u1, leanZ * u1 + slipZ);

                    float topDy = (seg == segCount - 1)
                        ? ((ca * tiltCos + sa * tiltSin) * topTilt * radius + (SceneryNoise.Hash(s, seed, 43) - 0.5f) * 0.05f)
                        : (SceneryNoise.Hash(seg * 11 + s, seed, 47) - 0.5f) * 0.035f;
                    float botDy = (seg > 0)
                        ? (SceneryNoise.Hash(seg * 13 + s, seed, 53) - 0.5f) * 0.035f
                        : 0f;

                    rings[rBotIdx][s] = new Vector3(cBot.x + ca * rLocal * rScaleBot, cBot.y + botDy, cBot.z + sa * rLocal * rScaleBot);
                    rings[rTopIdx][s] = new Vector3(cTop.x + ca * rLocal * rScaleTop, cTop.y + topDy, cTop.z + sa * rLocal * rScaleTop);
                }
            }

            // Emit column side faces + dark recessed horizontal crack grooves!
            for (int r = 0; r < ringCount - 1; r++)
            {
                bool crack = isCrackBand[r];
                for (int s = 0; s < sides; s++)
                {
                    int n = (s + 1) % sides;
                    Vector3 v0 = rings[r][s];
                    Vector3 v1 = rings[r + 1][s];
                    Vector3 v2 = rings[r + 1][n];
                    Vector3 v3 = rings[r][n];

                    Vector3 fn = Vector3.Cross(v1 - v0, v2 - v0);
                    fn = fn.sqrMagnitude > 1e-6f ? fn.normalized : Vector3.right;
                    float sun = Mathf.Clamp01(Vector3.Dot(fn, AlpineSunDir) * 0.52f + 0.44f);

                    if (crack)
                    {
                        SetSurf(b, RealLook.BurntGround, 0.14f, false, 0.62f);
                        b.AddFlatQuad(v0, v1, v2, v3, RealBasaltBlack, RealBasaltBlack, RealBasaltBlack, RealBasaltBlack);
                    }
                    else
                    {
                        float lavaFace = lavaLit ? Mathf.Clamp01(fn.z * 0.65f + 0.40f) : 0f;
                        float botGlow = lavaLit && r == 0 ? lavaFace * 0.80f : 0f;
                        float topGlow = lavaLit && r == 0 ? lavaFace * 0.25f : 0f;

                        float tint = (botGlow > 0.25f) ? 0.08f : 0.22f;
                        float shade = r == 0 ? 0.26f : 0.12f;
                        SetSurf(b, (s % 3 == 0) ? RealLook.BurntGround : RealLook.Rock, tint, false, shade);

                        Color baseBot = Color.Lerp(RealBasaltBlack, RealBasaltDark, sun * 0.60f);
                        Color baseTop = Color.Lerp(RealBasaltDark, RealBasaltEdge, 0.30f + sun * 0.68f);
                        Color cBot = botGlow > 0.01f ? Color.Lerp(baseBot, RealLavaBounceHot, botGlow) : baseBot;
                        Color cTop = topGlow > 0.01f ? Color.Lerp(baseTop, RealLavaBounceDim, topGlow) : baseTop;

                        b.AddFlatQuad(v0, v1, v2, v3, cBot, cTop, cTop, cBot);
                    }
                }
            }

            // Broken flat / slightly slanted hexagonal top (NOT a cone peak!).
            SetSurf(b, RealLook.BurntGround, 0.24f, false, 0.08f);
            var topRing = rings[ringCount - 1];
            Vector3 topCenter = Vector3.zero;
            for (int s = 0; s < sides; s++) topCenter += topRing[s];
            topCenter /= sides;
            topCenter.y += 0.02f; // flat fractured basalt cleavage cap!

            Color capMid = Color.Lerp(RealBasaltMid, RealAshMid, 0.30f);
            for (int s = 0; s < sides; s++)
            {
                int n = (s + 1) % sides;
                b.AddFlatTriangle(topCenter, topRing[n], topRing[s], RealBasaltEdge, capMid, capMid, normalUpBias: 0.26f);
            }
        }

        static void AddFallenHexBasaltPiece(SceneryMeshBuilder b, Vector3 basePos, float radius, float length,
                                            float yaw, float tiltUp, int seed, bool lavaLit)
        {
            const int sides = 6;
            Vector3 dir = new Vector3(Mathf.Sin(yaw), tiltUp, Mathf.Cos(yaw)).normalized;
            Vector3 refAxis = Mathf.Abs(dir.y) < 0.9f ? Vector3.up : Vector3.right;
            Vector3 sideA = Vector3.Cross(refAxis, dir).normalized;
            Vector3 sideB = Vector3.Cross(dir, sideA).normalized;

            Vector3 pA = basePos - dir * (length * 0.5f);
            Vector3 pB = basePos + dir * (length * 0.5f);
            var ringA = new Vector3[sides];
            var ringB = new Vector3[sides];

            for (int s = 0; s < sides; s++)
            {
                float a = (s / (float)sides) * (Mathf.PI * 2f) + seed * 0.31f;
                float rMul = 0.90f + 0.20f * SceneryNoise.Hash(s, seed, 7);
                Vector3 radial = (sideA * Mathf.Cos(a) + sideB * Mathf.Sin(a)) * (radius * rMul);
                float endJitA = (SceneryNoise.Hash(s, seed, 13) - 0.5f) * 0.08f;
                float endJitB = (SceneryNoise.Hash(s, seed, 19) - 0.5f) * 0.08f;
                ringA[s] = pA + radial + dir * endJitA;
                ringB[s] = pB + radial * 0.94f + dir * endJitB;
            }

            Vector3 midC = (pA + pB) * 0.5f;
            SetSurf(b, RealLook.Rock, lavaLit ? 0.12f : 0.22f, false, 0.20f);
            for (int s = 0; s < sides; s++)
            {
                int n = (s + 1) % sides;
                Vector3 fc = (ringA[s] + ringB[s] + ringB[n] + ringA[n]) * 0.25f;
                Vector3 fn = (fc - midC).normalized;
                float sun = Mathf.Clamp01(Vector3.Dot(fn, AlpineSunDir) * 0.50f + 0.45f);
                Color c = Color.Lerp(RealBasaltDark, RealBasaltEdge, sun);
                if (lavaLit && fn.z > 0.1f)
                    c = Color.Lerp(c, RealLavaBounceDim, 0.42f);
                AddOutwardQuad(b, ringA[s], ringB[s], ringB[n], ringA[n], midC, c, c, c, c, 0f);
            }

            // Broken hexagonal fracture end caps!
            SetSurf(b, RealLook.BurntGround, 0.24f, false, 0.14f);
            for (int s = 0; s < sides; s++)
            {
                int n = (s + 1) % sides;
                AddOutwardTri(b, pA, ringA[s], ringA[n], midC, RealBasaltMid, RealBasaltDark, RealBasaltDark);
                AddOutwardTri(b, pB, ringB[n], ringB[s], midC, RealBasaltEdge, RealBasaltMid, RealBasaltMid);
            }
        }

        static Mesh BuildRealBasaltSpireRock(int variant, bool lavaLit)
        {
            var b = new SceneryMeshBuilder();
            int seed = 82150 + variant * 337 + (lavaLit ? 73 : 0);

            // Broken angular lava block + companion cleaved shard (Rock & Rubble, dark tint, ash-dusted flat tops).
            AddRealVolcanoRockChunk(b, Vector3.zero,
                1.45f + variant * 0.24f, 1.35f + (variant % 3) * 0.42f, 1.25f + ((variant + 1) % 2) * 0.32f,
                seed, lavaLit);
            AddRealVolcanoRockChunk(b, new Vector3(0.95f * (variant % 2 == 0 ? 1f : -1f), -0.06f, 0.52f),
                0.78f, 0.72f, 0.66f, seed + 61, lavaLit);

            SetSurf(b, 0);
            return b.ToMesh((lavaLit ? "BasaltRockLava_" : "BasaltRock_") + variant + "|R");
        }

        static void AddRealVolcanoRockChunk(SceneryMeshBuilder b, Vector3 basePos, float rx, float ry, float rz, int seed, bool lavaLit)
        {
            const int sides = 6;
            var bot = new Vector3[sides];
            var mid = new Vector3[sides];
            var top = new Vector3[sides];
            for (int s = 0; s < sides; s++)
            {
                float a = (s / (float)sides) * (Mathf.PI * 2f) + seed * 0.19f;
                float jb = 0.78f + 0.38f * SceneryNoise.Hash(s, seed, 5);
                float jm = 0.74f + 0.34f * SceneryNoise.Hash(s, seed, 17);
                bot[s] = basePos + new Vector3(Mathf.Cos(a) * rx * jb, -0.35f, Mathf.Sin(a) * rz * jb);
                mid[s] = basePos + new Vector3(Mathf.Cos(a) * rx * 0.76f * jm, ry * 0.58f, Mathf.Sin(a) * rz * 0.76f * jm);
                float hJit = ry * (0.88f + 0.24f * SceneryNoise.Hash(s, seed, 29));
                top[s] = basePos + new Vector3(Mathf.Cos(a) * rx * 0.42f * jm, hJit, Mathf.Sin(a) * rz * 0.42f * jm);
            }
            Vector3 capC = basePos + new Vector3((SceneryNoise.Hash(seed, 3, 7) - 0.5f) * 0.3f, ry * 1.06f, 0.08f);

            for (int s = 0; s < sides; s++)
            {
                int n = (s + 1) % sides;
                Vector3 fn = Vector3.Cross(mid[s] - bot[s], mid[n] - bot[s]);
                fn = fn.sqrMagnitude > 1e-6f ? fn.normalized : Vector3.right;
                float sun = Mathf.Clamp01(Vector3.Dot(fn, AlpineSunDir) * 0.50f + 0.45f);
                float lavaW = lavaLit ? Mathf.Clamp01(fn.z * 0.70f + 0.45f) : 0f;

                SetSurf(b, RealLook.Rock, lavaW > 0.25f ? 0.06f : 0.16f, false, 0.24f);
                Color cBot = lavaW > 0.01f ? Color.Lerp(RealBasaltBlack, RealLavaBounceHot, lavaW * 0.90f) : RealBasaltBlack;
                Color cMid = lavaW > 0.01f
                    ? Color.Lerp(Color.Lerp(RealBasaltDark, RealBasaltMid, sun), RealLavaBounceDim, lavaW * 0.45f)
                    : Color.Lerp(RealBasaltDark, RealBasaltEdge, sun);
                b.AddFlatQuad(bot[s], mid[s], mid[n], bot[n], cBot, cMid, cMid, cBot);

                SetSurf(b, RealLook.Rubble, 0.18f, false, 0.12f);
                Color cTop = Color.Lerp(RealBasaltMid, RealAshMid, sun * 0.55f);
                b.AddFlatQuad(mid[s], top[s], top[n], mid[n], cMid, cTop, cTop, cMid);

                SetSurf(b, RealLook.BurntGround, 0.20f, false, 0.06f);
                b.AddFlatTriangle(capC, top[n], top[s], RealAshMid, cTop, cTop, normalUpBias: 0.25f);
            }
        }

        static Mesh BuildRealCooledLavaCrustPlate(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 83150 + variant * 281;
            float rx = 1.65f + variant * 0.35f;
            float rz = 1.25f + ((variant + 1) % 2) * 0.30f;
            AddRealInlineCrustPlate(b, Vector3.zero, rx, rz, variant * 0.6f, seed, hotRim: true);
            SetSurf(b, 0);
            return b.ToMesh("LavaCrust_" + variant + "|R");
        }

        static Mesh BuildRealSmokingVentCone(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 84150 + variant * 401;

            const int sides = 9;
            float baseR = 2.45f + variant * 0.45f;
            float topR  = 0.92f + variant * 0.14f;
            float h     = 2.65f + variant * 0.55f;

            var bot   = new Vector3[sides];
            var mid   = new Vector3[sides];
            var rim   = new Vector3[sides];
            var inner = new Vector3[sides];

            for (int s = 0; s < sides; s++)
            {
                float a = (s / (float)sides) * (Mathf.PI * 2f) + variant * 0.4f;
                float j = 0.80f + 0.36f * SceneryNoise.Hash(s, seed, 7);
                float jagH = (SceneryNoise.Hash(s, seed, 17) - 0.5f) * 0.44f;
                float cx = Mathf.Cos(a);
                float sz = Mathf.Sin(a);

                bot[s]   = new Vector3(cx * baseR * j, -0.45f, sz * baseR * j);
                mid[s]   = new Vector3(cx * (baseR * 0.68f) * j, h * 0.48f, sz * (baseR * 0.68f) * j);
                rim[s]   = new Vector3(cx * topR * j, h + jagH, sz * topR * j);
                inner[s] = new Vector3(cx * topR * 0.54f, h - 0.38f, sz * topR * 0.54f);
            }

            for (int s = 0; s < sides; s++)
            {
                int n = (s + 1) % sides;
                Vector3 fn = Vector3.Cross(mid[s] - bot[s], mid[n] - bot[s]);
                fn = fn.sqrMagnitude > 1e-6f ? fn.normalized : Vector3.right;
                float sun = Mathf.Clamp01(Vector3.Dot(fn, AlpineSunDir) * 0.50f + 0.45f);
                Color cMid = Color.Lerp(RealBasaltDark, RealBasaltEdge, sun);

                SetSurf(b, RealLook.BurntGround, 0.18f, false, 0.24f);
                b.AddFlatQuad(bot[s], mid[s], mid[n], bot[n], RealBasaltBlack, cMid, cMid, RealBasaltBlack);

                // Upper exterior lip catches warm ember light spilling out of the throat!
                SetSurf(b, RealLook.Rubble, 0.12f, false, 0.16f);
                Color rimWarm = Color.Lerp(RealBasaltMid, RealLavaBounceDim, 0.65f);
                b.AddFlatQuad(mid[s], rim[s], rim[n], mid[n], cMid, rimWarm, rimWarm, cMid);

                // Inner crater throat painted bright molten orange bounce!
                SetSurf(b, RealLook.Rock, 0.04f, false, 0.22f);
                b.AddFlatQuad(rim[s], inner[s], inner[n], rim[n], RealLavaBounceDim, RealLavaBounceHot, RealLavaBounceHot, RealLavaBounceDim);
            }

            // Broken scorched rock chunks ringing the crater lip.
            SetSurf(b, RealLook.Rock, 0.14f, false, 0.18f);
            for (int k = 0; k < 4; k++)
            {
                int si = (k * 2 + variant) % sides;
                AddChippedStoneBlock(b, rim[si] - Vector3.up * 0.06f, new Vector3(0.55f, 0.34f, 0.48f),
                    seed + k * 41, RealLavaBounceDim, RealBasaltMid, RealAshMid, chipAmt: 0.14f);
            }

            SetSurf(b, 0);
            return b.ToMesh("SmokingVent_" + variant + "|R");
        }

        static Mesh BuildRealVentThroatGlow()
        {
            var b = new SceneryMeshBuilder();
            SetSurf(b, RealLook.CrackedEarth, 0f, false, 0f);
            const int sides = 8;
            Vector3 center = Vector3.zero;
            var midR = new Vector3[sides];
            var outR = new Vector3[sides];
            for (int s = 0; s < sides; s++)
            {
                float a = (s / (float)sides) * (Mathf.PI * 2f);
                midR[s] = new Vector3(Mathf.Cos(a) * 0.34f, -0.02f, Mathf.Sin(a) * 0.34f);
                outR[s] = new Vector3(Mathf.Cos(a) * 0.64f, -0.07f, Mathf.Sin(a) * 0.64f);
            }
            for (int s = 0; s < sides; s++)
            {
                int n = (s + 1) % sides;
                b.AddFlatTriangle(center, midR[n], midR[s], RealLavaCore, RealLavaFlowMid, RealLavaFlowMid);
                b.AddFlatQuad(midR[s], midR[n], outR[n], outR[s], RealLavaFlowMid, RealLavaFlowMid, RealLavaEdgeCool, RealLavaEdgeCool);
            }
            SetSurf(b, 0);
            return b.ToMesh("VentThroatGlow|R");
        }

        static Mesh BuildRealStaticSmokePlume(int variant)
        {
            var b = new SceneryMeshBuilder();
            SetSurf(b, 0, 0f, false, 0f);
            int seed = 85150 + variant * 277;

            Color ashWarm  = new Color(0.54f, 0.25f, 0.14f);
            Color ashMid   = new Color(0.28f, 0.26f, 0.29f);
            Color ashLight = new Color(0.48f, 0.46f, 0.49f);

            float driftX = variant == 0 ? 1.85f : (variant == 1 ? -1.65f : 1.35f);
            float driftZ = variant == 2 ? -1.45f : 1.25f;

            const int puffs = 5;
            for (int p = 0; p < puffs; p++)
            {
                float u = p / (float)(puffs - 1);
                Vector3 center = new Vector3(
                    driftX * u * u + (SceneryNoise.Hash(p, seed, 5) - 0.5f) * 0.45f,
                    0.50f + u * 5.8f,
                    driftZ * u * u + (SceneryNoise.Hash(p, seed, 11) - 0.5f) * 0.45f);
                float rx = Mathf.Lerp(0.60f, 1.98f, u);
                float ry = Mathf.Lerp(0.62f, 1.42f, u);
                float rz = Mathf.Lerp(0.56f, 1.85f, u);
                Color cBot = p == 0 ? ashWarm : Color.Lerp(ashMid, ashLight, u * 0.35f);
                Color cTop = Color.Lerp(ashMid, ashLight, Mathf.Clamp01(u * 0.85f + 0.15f));
                Color cMid = Color.Lerp(cBot, cTop, 0.52f);
                FoliageMeshes.AddOrganicCanopyLobe(b, center, new Vector3(rx, ry, rz),
                    segs: 6, rings: 2, noiseAmp: 0.18f, seed: seed + p * 43,
                    minY: center.y - ry, maxY: center.y + ry,
                    cBot, cMid, cTop);
            }

            return b.ToMesh("SmokePlume_" + variant + "|R");
        }

        static Mesh BuildRealSteamVentPlume(int variant)
        {
            var b = new SceneryMeshBuilder();
            SetSurf(b, 0, 0f, false, 0f);
            int seed = 85650 + variant * 317;

            Color steamBot = new Color(0.64f, 0.66f, 0.69f);
            Color steamMid = new Color(0.79f, 0.81f, 0.84f);
            Color steamTop = new Color(0.89f, 0.91f, 0.93f);

            float driftX = variant == 0 ? 1.55f : (variant == 1 ? -1.40f : 1.05f);
            float driftZ = variant == 1 ? -1.30f : 1.15f;

            const int puffs = 5;
            for (int p = 0; p < puffs; p++)
            {
                float u = p / (float)(puffs - 1);
                Vector3 center = new Vector3(
                    driftX * u * u + (SceneryNoise.Hash(p, seed, 7) - 0.5f) * 0.35f,
                    0.40f + u * 5.2f,
                    driftZ * u * u + (SceneryNoise.Hash(p, seed, 13) - 0.5f) * 0.35f);
                float rx = Mathf.Lerp(0.44f, 1.58f, u);
                float ry = Mathf.Lerp(0.52f, 1.18f, u);
                float rz = Mathf.Lerp(0.44f, 1.48f, u);
                FoliageMeshes.AddOrganicCanopyLobe(b, center, new Vector3(rx, ry, rz),
                    segs: 6, rings: 2, noiseAmp: 0.16f, seed: seed + p * 29,
                    minY: center.y - ry, maxY: center.y + ry,
                    steamBot, steamMid, steamTop);
            }

            return b.ToMesh("SteamPlume_" + variant + "|R");
        }

        static Mesh BuildRealNearFieldLavaPoolRim(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 85950 + variant * 409;

            // Fractured dark basalt rim rocks with strong orange lava light painted on all inward-facing surfaces!
            const int stones = 9;
            float rx = 2.05f + variant * 0.25f;
            float rz = 1.65f + (variant % 2) * 0.28f;

            for (int k = 0; k < stones; k++)
            {
                float ang = (k / (float)stones) * (Mathf.PI * 2f) + variant * 0.4f
                    + (SceneryNoise.Hash(k, seed, 5) - 0.5f) * 0.22f;
                float rMul = 0.90f + 0.20f * SceneryNoise.Hash(k, seed, 11);
                float sx = Mathf.Cos(ang) * rx * rMul;
                float sz = Mathf.Sin(ang) * rz * rMul;
                float stoneR = 0.58f + 0.32f * SceneryNoise.Hash(k, seed, 17);
                float stoneH = 0.42f + 0.48f * SceneryNoise.Hash(k, seed, 23);

                const int sides = 5;
                var botR = new Vector3[sides];
                var topR = new Vector3[sides];
                for (int s = 0; s < sides; s++)
                {
                    float sa = (s / (float)sides) * (Mathf.PI * 2f) + k * 0.7f;
                    float j = 0.76f + 0.38f * SceneryNoise.Hash(k * 7 + s, seed, 31);
                    float dx = Mathf.Cos(sa) * stoneR * j;
                    float dz = Mathf.Sin(sa) * stoneR * j;
                    botR[s] = new Vector3(sx + dx, -0.25f, sz + dz);
                    topR[s] = new Vector3(sx + dx * 0.68f, stoneH, sz + dz * 0.68f);
                }
                Vector3 capC = new Vector3(sx, stoneH + 0.14f, sz);
                for (int s = 0; s < sides; s++)
                {
                    int n = (s + 1) % sides;
                    Vector3 fMid = (topR[s] + topR[n]) * 0.5f;
                    float inwardDot = -(fMid.x - sx) * sx - (fMid.z - sz) * sz;
                    bool facesLava = inwardDot > 0f;

                    SetSurf(b, RealLook.Rock, facesLava ? 0.04f : 0.16f, false, facesLava ? 0.08f : 0.24f);
                    Color cBot = facesLava ? RealLavaBounceHot : RealBasaltBlack;
                    Color cTop = facesLava ? Color.Lerp(RealBasaltMid, RealLavaBounceDim, 0.72f) : RealBasaltMid;
                    b.AddFlatQuad(botR[s], topR[s], topR[n], botR[n], cBot, cTop, cTop, cBot);

                    SetSurf(b, RealLook.BurntGround, 0.18f, false, 0.08f);
                    b.AddFlatTriangle(capC, topR[n], topR[s], RealBasaltEdge, cTop, cTop, normalUpBias: 0.25f);
                }
            }

            // Interlocking dark cooled crust plates covering ~68% of the lava pocket, leaving sharp glowing magma fissures!
            for (int p = 0; p < 4; p++)
            {
                float pa = (p / 4f) * (Mathf.PI * 2f) + variant * 0.85f + 0.3f;
                float pr = p == 0 ? 0.22f : 0.52f;
                Vector3 pc = new Vector3(Mathf.Cos(pa) * rx * pr, 0.16f, Mathf.Sin(pa) * rz * pr);
                AddRealInlineCrustPlate(b, pc, p == 0 ? 0.68f : 0.62f, p == 0 ? 0.54f : 0.48f, pa + 0.5f, seed + 83 + p * 29, hotRim: true);
            }

            SetSurf(b, 0);
            return b.ToMesh("NearLavaPoolRim_" + variant + "|R");
        }

        static Mesh BuildRealNearFieldLavaPoolGlow(int variant)
        {
            var b = new SceneryMeshBuilder();
            SetSurf(b, RealLook.CrackedEarth, 0f, false, 0f);
            int seed = 85950 + variant * 409;

            const int sides = 10;
            float rx = (2.05f + variant * 0.25f) * 0.94f;
            float rz = (1.65f + (variant % 2) * 0.28f) * 0.94f;

            Vector3 center = new Vector3(0f, 0.145f, 0f);
            var midR = new Vector3[sides];
            var outR = new Vector3[sides];
            for (int s = 0; s < sides; s++)
            {
                float a = (s / (float)sides) * (Mathf.PI * 2f) + variant * 0.4f;
                float j = 0.88f + 0.20f * SceneryNoise.Hash(s, seed, 41);
                midR[s] = new Vector3(Mathf.Cos(a) * rx * 0.52f * j, 0.135f, Mathf.Sin(a) * rz * 0.52f * j);
                outR[s] = new Vector3(Mathf.Cos(a) * rx * j, 0.115f, Mathf.Sin(a) * rz * j);
            }
            for (int s = 0; s < sides; s++)
            {
                int n = (s + 1) % sides;
                b.AddFlatTriangle(center, midR[n], midR[s], RealLavaCore, RealLavaFlowMid, RealLavaFlowMid);
                b.AddFlatQuad(midR[s], midR[n], outR[n], outR[s], RealLavaFlowMid, RealLavaFlowMid, RealLavaEdgeCool, RealLavaEdgeCool);
            }

            SetSurf(b, 0);
            return b.ToMesh("NearLavaPoolGlow_" + variant + "|R");
        }

        static Mesh BuildRealVolcanoGiantFern(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 86150 + variant * 313;

            // Real hardy volcanic-edge fern built from curved Fern (card 10) leaf cards!
            SetSurf(b, RealLook.Bark, 0.30f, false, 0.35f);
            AddSmoothWrappedCylinder(b, new Vector3(0f, -0.22f, 0f), new Vector3(0f, 0.26f, 0f),
                0.28f, 0.19f, 5, RealBasaltDark, new Color(0.24f, 0.20f, 0.14f), true, false);

            Color fernDeep = new Color(0.48f, 0.58f, 0.36f); // realistic dusty olive-green (not plastic neon!)
            Color fernSun  = new Color(0.68f, 0.78f, 0.46f);
            Vector3 crownCentre = new Vector3(0f, 0.55f, 0f);

            int frondCount = 8 + (variant % 3);
            for (int f = 0; f < frondCount; f++)
            {
                bool inner = f >= frondCount - 3;
                float a = (f / (float)frondCount) * (Mathf.PI * 2f) + variant * 0.55f
                        + (SceneryNoise.Hash(f, seed, 5) - 0.5f) * 0.26f;
                Vector3 rad = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 tang = new Vector3(-rad.z, 0f, rad.x);

                float reach = (inner ? 1.35f : 2.10f) + 0.38f * SceneryNoise.Hash(f, seed, 11);
                float rise  = (inner ? 1.55f : 1.05f) + 0.24f * SceneryNoise.Hash(f, seed, 17);
                float width = inner ? 0.72f : 0.96f;

                Vector3 foot = rad * 0.10f + Vector3.up * 0.20f;
                Vector3 upVec = rad * reach + Vector3.up * rise;
                Vector3 sideVec = tang * width;
                float sun = Mathf.Clamp01((rad.x * AlpineSunDir.x + rad.z * AlpineSunDir.z) * 0.5f + 0.52f);
                Color tint = Color.Lerp(fernDeep, fernSun, sun);

                b.AddLeafCard(foot, upVec, sideVec, 10, tint, crownCentre,
                    0.05f, 0.54f, inner ? 0.16f : 0.06f, 1);
            }

            SetSurf(b, 0);
            return b.ToMesh("GiantFern_" + variant + "|R");
        }

        static Mesh BuildRealVolcanoRopeBridge()
        {
            var b = new SceneryMeshBuilder();
            const int seed = 87150;

            Color plankSun  = new Color(0.50f, 0.36f, 0.24f);
            Color plankDark = new Color(0.26f, 0.18f, 0.12f);
            Color postCol   = new Color(0.38f, 0.27f, 0.18f);
            Color ropeSun   = new Color(0.72f, 0.62f, 0.44f);
            Color ropeDark  = new Color(0.45f, 0.38f, 0.26f);
            Color ironBolt  = new Color(0.22f, 0.20f, 0.19f);

            float halfSpan = RopeBridgeSpan * 0.5f;
            float halfW    = 1.45f;
            float deckEndY = 1.85f;
            float sagAmt   = 0.74f;

            // 1. Stacked irregular basalt bank abutments with orange lava bounce light painted onto inner/lower faces!
            float[] endZs = { -halfSpan, halfSpan };
            for (int eIdx = 0; eIdx < endZs.Length; eIdx++)
            {
                float ez = endZs[eIdx];
                float bankDir = eIdx == 0 ? -1f : 1f;

                SetSurf(b, RealLook.StoneBlock, 0.14f, false, 0.26f);
                AddChippedStoneBlock(b, new Vector3(0f, -0.35f, ez + bankDir * 0.95f),
                    new Vector3(4.15f, 4.25f, 2.35f), seed + eIdx * 19,
                    RealLavaBounceDim, RealBasaltMid, RealBasaltEdge, chipAmt: 0.05f);

                // Individual heavy ramp sill timbers.
                SetSurf(b, RealLook.Planks, 0.46f, false, 0.18f);
                AddBox(b, new Vector3(0f, deckEndY - 0.12f, ez + bankDir * 0.35f),
                    new Vector3(3.25f, 0.26f, 0.92f), plankSun, plankDark, plankSun);

                // Round timber anchor posts with bolted iron collar bands + angled hemp guy-ropes!
                float[] sideXs = { -halfW - 0.18f, halfW + 0.18f };
                for (int sIdx = 0; sIdx < sideXs.Length; sIdx++)
                {
                    float sx = sideXs[sIdx];
                    SetSurf(b, RealLook.Bark, 0.42f, false, 0.18f);
                    AddSmoothWrappedCylinder(b, new Vector3(sx, deckEndY - 0.35f, ez), new Vector3(sx, deckEndY + 2.65f, ez),
                        0.18f, 0.16f, 6, plankDark, postCol, true, false, 0f, RealLook.Planks, plankSun);

                    // Iron mounting collar & bolt heads where cables anchor to post!
                    SetSurf(b, RealLook.RustMetal, 0.35f, false, 0.14f);
                    AddBox(b, new Vector3(sx, deckEndY + 2.15f, ez), new Vector3(0.40f, 0.14f, 0.40f), ironBolt, ironBolt, ironBolt);
                    AddBox(b, new Vector3(sx, deckEndY + 0.02f, ez), new Vector3(0.40f, 0.14f, 0.40f), ironBolt, ironBolt, ironBolt);

                    // Guy-rope anchored back to a basalt tie-down stone.
                    SetSurf(b, RealLook.Linen, 0.42f, false, 0.10f);
                    Vector3 postTop = new Vector3(sx, deckEndY + 2.25f, ez);
                    Vector3 anchorP = new Vector3(sx * 1.08f, deckEndY - 0.15f, ez + bankDir * 1.85f);
                    GreenWorldMeshes.AddOrientedBeam(b, postTop, anchorP, 0.055f, 0.055f, ropeDark, ropeSun, Vector3.up);
                }
            }

            // 2. Sagging twin catenary handrail ropes, deck cables & vertical rope droppers!
            const int cableSegs = 12;
            float[] railXs = { -halfW - 0.16f, halfW + 0.16f };
            for (int side = 0; side < 2; side++)
            {
                float rx = railXs[side];
                Vector3 prevHand = Vector3.zero;
                Vector3 prevDeck = Vector3.zero;

                for (int cIdx = 0; cIdx <= cableSegs; cIdx++)
                {
                    float u = cIdx / (float)cableSegs;
                    float zPos = Mathf.Lerp(-halfSpan, halfSpan, u);
                    float sag = Mathf.Sin(u * Mathf.PI) * sagAmt;
                    float swayLat = Mathf.Sin(u * Mathf.PI) * (side == 0 ? 0.08f : -0.08f);
                    Vector3 curDeck = new Vector3(rx * 0.90f, deckEndY - sag, zPos);
                    Vector3 curHand = new Vector3(rx + swayLat, deckEndY + 2.15f - sag * 1.52f, zPos);

                    if (cIdx > 0)
                    {
                        SetSurf(b, RealLook.Linen, 0.42f, false, 0.10f);
                        GreenWorldMeshes.AddOrientedBeam(b, prevHand, curHand, 0.062f, 0.062f, ropeDark, ropeSun, Vector3.up);
                        GreenWorldMeshes.AddOrientedBeam(b, prevDeck, curDeck, 0.072f, 0.072f, ropeDark, ropeSun, Vector3.up);
                    }
                    if (cIdx > 0 && cIdx < cableSegs)
                    {
                        SetSurf(b, RealLook.Linen, 0.42f, true, 0.14f);
                        GreenWorldMeshes.AddOrientedBeam(b, curDeck, curHand, 0.036f, 0.036f, ropeDark, ropeSun, Vector3.forward);
                    }
                    prevHand = curHand;
                    prevDeck = curDeck;
                }
            }

            // 3. Individual weathered deck planks of slightly varied lengths with real gaps & warm lava underglow!
            const int plankCount = 21;
            for (int pIdx = 0; pIdx < plankCount; pIdx++)
            {
                float u = (pIdx + 0.5f) / plankCount;
                float zPos = Mathf.Lerp(-halfSpan + 0.24f, halfSpan - 0.24f, u);
                float sagWeight = Mathf.Sin(u * Mathf.PI);
                float py = deckEndY - sagWeight * sagAmt + 0.06f;
                float wobbleX = (SceneryNoise.Hash(pIdx, seed, 7) - 0.5f) * 0.20f;
                float lenJit  = (SceneryNoise.Hash(pIdx, seed, 11) - 0.5f) * 0.26f;
                float tiltY   = (SceneryNoise.Hash(pIdx, seed, 13) - 0.5f) * 0.09f;
                float boardHW = 0.115f + 0.025f * SceneryNoise.Hash(pIdx, seed, 17);

                // Underside of central planks catches warm orange bounce from the molten lava directly below!
                Color pBot = Color.Lerp(plankDark, RealLavaBounceDim, sagWeight * 0.62f);
                Color pTop = (pIdx % 3 == 0) ? Color.Lerp(plankDark, plankSun, 0.62f) : plankSun;

                SetSurf(b, RealLook.Planks, sagWeight > 0.5f ? 0.34f : 0.48f, false, 0.12f);
                Vector3 pL = new Vector3(-halfW - lenJit * 0.5f + wobbleX, py - tiltY, zPos);
                Vector3 pR = new Vector3( halfW + lenJit * 0.5f + wobbleX, py + tiltY, zPos);
                GreenWorldMeshes.AddOrientedBeam(b, pL, pR, boardHW, 0.042f, pBot, pTop, Vector3.up);

                // Iron bolt/nail straps at every 3rd plank where it clamps the deck cables.
                if ((pIdx % 3) == 1)
                {
                    SetSurf(b, RealLook.RustMetal, 0.30f, false, 0.12f);
                    AddBox(b, new Vector3(-halfW * 0.85f, py + 0.055f, zPos), new Vector3(0.08f, 0.03f, 0.08f), ironBolt, ironBolt, ironBolt);
                    AddBox(b, new Vector3( halfW * 0.85f, py + 0.055f, zPos), new Vector3(0.08f, 0.03f, 0.08f), ironBolt, ironBolt, ironBolt);
                }
            }

            SetSurf(b, 0);
            return b.ToMesh("VolcanoRopeBridge|R");
        }

        /// <summary>
        /// Emits a single irregular angular broken basalt rock block for the real-look Volcano roadside wall:
        /// 6-sided faceted boulder with varied turns/tilts, dark grey-brown Rock/BurntGround/Rubble surface,
        /// and ZERO flat glowing faces.
        /// </summary>
        public static void AddRealBrokenBasaltWallBlock(SceneryMeshBuilder b, Vector3 baseCenter,
                                                        Vector3 alongDir, Vector3 outDir,
                                                        float halfLen, float halfThick, float botY, float topY,
                                                        float yawRad, float pitchRad, float rollRad,
                                                        int rockSurf, int seed)
        {
            Quaternion rot = Quaternion.LookRotation(alongDir, Vector3.up)
                           * Quaternion.Euler(pitchRad * Mathf.Rad2Deg, yawRad * Mathf.Rad2Deg, rollRad * Mathf.Rad2Deg);
            float h = Mathf.Max(0.45f, topY - botY);
            Vector3 pivot = new Vector3(baseCenter.x, botY + h * 0.45f, baseCenter.z);

            // Asymmetric 6-sided angular fractured basalt block profile (NO plain rectangular box!).
            const int sides = 6;
            float[] px = { -0.96f, -0.58f,  0.64f,  1.00f,  0.54f, -0.62f };
            float[] pz = { -0.18f, -1.00f, -0.94f,  0.22f,  0.98f,  0.92f };
            float[] yFrac = { -0.45f, 0.08f, 0.55f };
            float[] sFrac = {  1.08f, 1.00f, 0.78f };

            var rings = new Vector3[3][];
            for (int r = 0; r < 3; r++)
            {
                rings[r] = new Vector3[sides];
                for (int s = 0; s < sides; s++)
                {
                    float jx = 0.82f + 0.36f * SceneryNoise.Hash(r * 13 + s, seed, 7);
                    float jz = 0.82f + 0.36f * SceneryNoise.Hash(r * 17 + s, seed, 13);
                    float jy = r == 2 ? (SceneryNoise.Hash(s, seed, 23) - 0.5f) * 0.24f * h : 0f;
                    // Local X = thickness (across road), local Z = length (along wall).
                    Vector3 loc = new Vector3(
                        px[s] * halfThick * sFrac[r] * jx,
                        yFrac[r] * h + jy,
                        pz[s] * halfLen * sFrac[r] * jz);
                    rings[r][s] = pivot + rot * loc;
                }
            }

            Vector3 topCenter = pivot + rot * new Vector3(
                (SceneryNoise.Hash(seed, 3, 29) - 0.5f) * halfThick * 0.25f,
                h * 0.62f,
                (SceneryNoise.Hash(seed, 5, 31) - 0.5f) * halfLen * 0.25f);

            for (int r = 0; r < 2; r++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int n = (s + 1) % sides;
                    Vector3 v0 = rings[r][s];
                    Vector3 v1 = rings[r + 1][s];
                    Vector3 v2 = rings[r + 1][n];
                    Vector3 v3 = rings[r][n];

                    Vector3 fc = (v0 + v1 + v2 + v3) * 0.25f;
                    Vector3 fn = Vector3.Cross(v1 - v0, v2 - v0);
                    if (Vector3.Dot(fn, fc - pivot) < 0f) fn = -fn;
                    fn = fn.sqrMagnitude > 1e-6f ? fn.normalized : Vector3.right;
                    float sun = Mathf.Clamp01(Vector3.Dot(fn, AlpineSunDir) * 0.50f + 0.45f);

                    int surf = (r == 0 && (s & 1) == 0) ? RealLook.BurntGround : rockSurf;
                    SetSurf(b, surf, 0.24f, false, r == 0 ? 0.28f : 0.12f);
                    Color cBot = Color.Lerp(RealBasaltBlack, RealBasaltDark, sun * 0.60f);
                    Color cTop = Color.Lerp(RealBasaltDark, RealBasaltEdge, 0.26f + sun * 0.70f);
                    AddOutwardQuad(b, v0, v1, v2, v3, pivot, cBot, cTop, cTop, cBot, 0f);
                }
            }

            // Broken angled volcanic basalt cap (dusted with dark grey-brown ash).
            SetSurf(b, RealLook.BurntGround, 0.26f, false, 0.08f);
            for (int s = 0; s < sides; s++)
            {
                int n = (s + 1) % sides;
                AddOutwardTri(b, topCenter, rings[2][n], rings[2][s], pivot, RealBasaltEdge, RealBasaltMid, RealBasaltMid);
            }
            SetSurf(b, 0);
        }

        /// <summary>
        /// Emits a thin uneven glowing magma vein (2 to 5 cm wide) recessed deep inside a gap between
        /// broken basalt wall blocks: bright yellow core in the middle, warm orange at the edges,
        /// fading smoothly out to dark ember at the outer margin and tips so it never reads as a flat panel.
        /// </summary>
        public static void AddRealWallGapVein(SceneryMeshBuilder b, Vector3 gapBase, Vector3 inNormal,
                                              Vector3 alongDir, float veinHeight, int seed)
        {
            SetSurf(b, 0, 0f, false, 0f);
            Vector3 fwdN = inNormal.sqrMagnitude > 1e-4f ? inNormal.normalized : Vector3.left;
            Vector3 sideD = alongDir.sqrMagnitude > 1e-4f ? alongDir.normalized : Vector3.forward;

            // Total width 2 to 5 cm -> half-width 0.010..0.025 m!
            float maxHalfW = Mathf.Lerp(0.012f, 0.025f, SceneryNoise.Hash(seed, 3, 11));
            int steps = 6;

            Color coreHot  = new Color(1.00f, 0.94f, 0.46f, 1f); // incandescent yellow center
            Color edgeWarm = new Color(0.88f, 0.30f, 0.04f, 1f); // molten orange edge
            Color tipFade  = new Color(0.06f, 0.015f, 0.004f, 1f); // fades out cleanly into shadowed crevice

            var leftV = new Vector3[steps + 1];
            var midV  = new Vector3[steps + 1];
            var rgtV  = new Vector3[steps + 1];
            var cMid  = new Color[steps + 1];
            var cEdge = new Color[steps + 1];

            float latOffset = 0f;
            for (int i = 0; i <= steps; i++)
            {
                float u = i / (float)steps;
                if (i > 0)
                    latOffset = Mathf.Clamp(latOffset + (SceneryNoise.Hash(i, seed, 19) - 0.5f) * 0.09f, -0.07f, 0.07f);
                float depthJitter = (SceneryNoise.Hash(i, seed, 29) - 0.5f) * 0.04f;
                Vector3 spineP = gapBase + Vector3.up * (u * veinHeight) + sideD * latOffset + fwdN * depthJitter;

                // Taper width cleanly to hairline points at bottom and top tips!
                float env = Mathf.Sin(u * Mathf.PI);
                float uneven = 0.68f + 0.52f * SceneryNoise.Hash(i, seed, 37);
                float hw = maxHalfW * Mathf.Max(0.14f, Mathf.Pow(Mathf.Max(0f, env), 0.65f) * uneven);

                // Tiny protruding ridge (1.4 cm forward on center spine) so the recessed vein reads from driving angles too!
                midV[i]  = spineP + fwdN * 0.014f;
                leftV[i] = spineP - sideD * hw;
                rgtV[i]  = spineP + sideD * hw;

                // Fade intensity smoothly toward both ends AND from hot yellow middle to dark orange outer edges!
                float heat = Mathf.Pow(Mathf.Max(0f, env), 0.72f);
                cMid[i]  = heat > 0.35f
                    ? Color.Lerp(edgeWarm, coreHot, (heat - 0.35f) / 0.65f)
                    : Color.Lerp(tipFade, edgeWarm, heat / 0.35f);
                cEdge[i] = Color.Lerp(tipFade, edgeWarm, heat * 0.62f);
            }

            for (int i = 0; i < steps; i++)
            {
                // Two angled narrow strips per segment (left-to-center and center-to-right), oriented toward +fwdN!
                EmitVeinQuad(b, leftV[i], leftV[i + 1], midV[i + 1], midV[i], fwdN, cEdge[i], cEdge[i + 1], cMid[i + 1], cMid[i]);
                EmitVeinQuad(b, midV[i], midV[i + 1], rgtV[i + 1], rgtV[i], fwdN, cMid[i], cMid[i + 1], cEdge[i + 1], cEdge[i]);
            }
        }

        static void EmitVeinQuad(SceneryMeshBuilder b, Vector3 v0, Vector3 v1, Vector3 v2, Vector3 v3,
                                 Vector3 expectNormal, Color c0, Color c1, Color c2, Color c3)
        {
            Vector3 n = Vector3.Cross(v1 - v0, v2 - v0);
            if (Vector3.Dot(n, expectNormal) >= 0f)
                b.AddFlatQuad(v0, v1, v2, v3, c0, c1, c2, c3);
            else
                b.AddFlatQuad(v0, v3, v2, v1, c0, c3, c2, c1);
        }

        static Mesh BuildRealVolcanoWallBay(int variant, bool glowPass)
        {
            var b = new SceneryMeshBuilder();
            int seed = 88150 + variant * 419;

            float len = VolcanoWallBayLength;
            const int blockCols = 3;
            float colW = len / blockCols;
            int gapWithVein = Mod(variant, blockCols - 1);

            if (!glowPass)
            {
                for (int cIdx = 0; cIdx < blockCols; cIdx++)
                {
                    float zMid = (cIdx + 0.5f) * colW;
                    float topH = 1.25f + (SceneryNoise.Hash(cIdx, seed, 11) - 0.5f) * 0.42f;
                    float xShift = 0.08f + (SceneryNoise.Hash(cIdx, seed, 17) - 0.5f) * 0.14f;
                    float halfT = 0.36f + 0.12f * SceneryNoise.Hash(cIdx, seed, 23);
                    float yaw = (SceneryNoise.Hash(cIdx, seed, 29) - 0.5f) * 0.44f;
                    float pitch = (SceneryNoise.Hash(cIdx, seed, 31) - 0.5f) * 0.16f;
                    float roll = (SceneryNoise.Hash(cIdx, seed, 37) - 0.5f) * 0.16f;
                    int surf = (cIdx % 3 == 0) ? RealLook.Rock : ((cIdx % 3 == 1) ? RealLook.BurntGround : RealLook.Rubble);

                    AddRealBrokenBasaltWallBlock(b,
                        new Vector3(xShift, 0f, zMid), Vector3.forward, Vector3.right,
                        colW * 0.41f, halfT, -0.25f, topH, yaw, pitch, roll, surf, seed + cIdx * 53);

                    if (cIdx < blockCols - 1)
                    {
                        // Low Rubble infill wedged inside the physical gap between broken basalt blocks!
                        float gapZ = (cIdx + 1) * colW;
                        SetSurf(b, RealLook.Rubble, 0.24f, false, 0.32f);
                        AddChippedStoneBlock(b, new Vector3(0.20f, 0.20f, gapZ), new Vector3(0.68f, 0.62f, 0.48f),
                            seed + 200 + cIdx * 41, RealBasaltBlack, RealBasaltDark, RealBasaltMid, chipAmt: 0.16f);
                    }
                }
                SetSurf(b, 0);
                return b.ToMesh("BasaltWallBay_" + variant + "|R");
            }
            else
            {
                float gapZ = (gapWithVein + 1) * colW;
                AddRealWallGapVein(b, new Vector3(-0.08f, 0.14f, gapZ), Vector3.left, Vector3.forward, 0.85f, seed + 503);
                SetSurf(b, 0);
                return b.ToMesh("WallCracksBay_" + variant + "|R");
            }
        }

        static Mesh BuildRealCharredVolcanoTree(int variant, bool far)
        {
            var b = new SceneryMeshBuilder();
            int seed = 89100 + variant * 439 + (far ? 211 : 0);

            // Charred, fire-scorched dead volcanic tree: blackened gnarled Bark trunk, broken limbs & BareTwigs (card 15)!
            Color charBlack = new Color(0.09f, 0.085f, 0.085f);
            Color charMid   = new Color(0.17f, 0.155f, 0.150f);
            Color charAsh   = new Color(0.28f, 0.265f, 0.260f);
            Color twigDark  = new Color(0.22f, 0.20f, 0.19f);
            Color twigAsh   = new Color(0.36f, 0.33f, 0.31f);

            float h = (far ? 8.2f : 7.4f) + variant * 0.85f;
            float baseR = 0.42f + (variant % 2) * 0.08f;
            float leanAz = variant * 1.55f + 0.4f;
            Vector3 leanDir = new Vector3(Mathf.Cos(leanAz), 0f, Mathf.Sin(leanAz));
            Vector3 sideDir = new Vector3(-leanDir.z, 0f, leanDir.x);

            // 1. Gnarled leaning charred trunk in 4 crooked sections.
            int segs = far ? 4 : 5;
            var spine = new Vector3[5];
            spine[0] = new Vector3(0f, -0.45f, 0f);
            spine[1] = leanDir * 0.30f + Vector3.up * (h * 0.24f);
            spine[2] = leanDir * 0.72f + sideDir * ((variant & 1) == 0 ? 0.22f : -0.22f) + Vector3.up * (h * 0.52f);
            spine[3] = leanDir * 1.15f + sideDir * ((variant & 1) == 0 ? -0.10f : 0.12f) + Vector3.up * (h * 0.78f);
            spine[4] = leanDir * 1.45f + Vector3.up * h;
            float[] rads = { baseR * 1.25f, baseR * 0.82f, baseR * 0.56f, baseR * 0.34f, baseR * 0.14f };

            float vRun = 0f;
            for (int i = 0; i < 4; i++)
            {
                SetSurf(b, i == 0 ? RealLook.BurntGround : RealLook.Bark, 0.16f, false, i == 0 ? 0.38f : 0.20f);
                Color cBot = i == 0 ? charBlack : charMid;
                Color cTop = i >= 2 ? charAsh : charMid;
                AddSmoothWrappedCylinder(b, spine[i], spine[i + 1], rads[i], rads[i + 1], segs, cBot, cTop,
                    capTop: (i == 3), capBot: false, vOffset: vRun);
                vRun += Vector3.Distance(spine[i], spine[i + 1]);
            }

            // Flared gnarled charred root buttresses gripping the ash floor (near only).
            if (!far)
            {
                SetSurf(b, RealLook.Bark, 0.16f, false, 0.35f);
                for (int r = 0; r < 3; r++)
                {
                    float ra = r * 2.1f + variant * 0.7f;
                    Vector3 rOut = new Vector3(Mathf.Cos(ra), 0f, Mathf.Sin(ra));
                    AddSmoothWrappedCylinder(b, new Vector3(rOut.x * 0.95f, -0.22f, rOut.z * 0.95f),
                        spine[1] * 0.45f + Vector3.up * 0.35f, 0.15f, 0.19f, 4, charBlack, charMid, false, false);
                }
            }

            // 2. Crooked broken dead limbs + BareTwigs (leaf card 15) crowning the burnt snag!
            Vector3 crownCentre = spine[3] + Vector3.up * 0.5f;
            int limbCount = far ? 2 : (3 + (variant % 2));
            for (int l = 0; l < limbCount; l++)
            {
                int attachIdx = l == 0 ? 2 : 3;
                Vector3 lStart = Vector3.Lerp(spine[attachIdx - 1], spine[attachIdx], 0.65f + 0.25f * (l & 1));
                float la = leanAz + (l - (limbCount - 1) * 0.5f) * 1.45f + (SceneryNoise.Hash(l, seed, 11) - 0.5f) * 0.5f;
                Vector3 lDir = new Vector3(Mathf.Cos(la), 0f, Mathf.Sin(la));
                float lLen = (far ? 2.4f : 2.1f) + 1.15f * SceneryNoise.Hash(l, seed, 17);
                float lRise = 0.95f + 0.90f * SceneryNoise.Hash(l, seed, 23);

                Vector3 lMid = lStart + lDir * (lLen * 0.55f) + Vector3.up * (lRise * 0.62f);
                Vector3 lEnd = lStart + lDir * lLen + Vector3.up * lRise;

                SetSurf(b, RealLook.Bark, 0.16f, false, 0.24f);
                AddSmoothWrappedCylinder(b, lStart, lMid, 0.18f, 0.11f, 4, charMid, charAsh, false, false);
                AddSmoothWrappedCylinder(b, lMid, lEnd, 0.11f, 0.05f, 4, charMid, charBlack, true, false);

                // Sprout crossed BareTwigs (card 15) along the branch & broken tip!
                Vector3 lPerp = new Vector3(-lDir.z, 0f, lDir.x);
                int twigCards = far ? 2 : 4;
                for (int tc = 0; tc < twigCards; tc++)
                {
                    float u = (tc + 0.5f) / twigCards;
                    Vector3 tFoot = Vector3.Lerp(lMid, lEnd, u);
                    float cardH = (far ? 2.4f : 1.75f) + 0.55f * SceneryNoise.Hash(l * 13 + tc, seed, 31);
                    float cardW = cardH * 0.95f;
                    Vector3 tUp = (lDir * 0.55f + Vector3.up * 0.84f + lPerp * ((tc & 1) == 0 ? 0.28f : -0.28f)).normalized * cardH;
                    Vector3 tSide = ((tc & 1) == 0 ? lPerp : (lDir * 0.65f - Vector3.up * 0.35f).normalized) * cardW;
                    Color tcCol = (tc & 1) == 0 ? twigAsh : twigDark;
                    b.AddLeafCard(tFoot - tUp * 0.12f, tUp, tSide, 15, tcCol, crownCentre,
                        0.02f, 0.12f, 0.16f, 0);
                }
            }

            // Crown summit BareTwigs (card 15) sprouting from the jagged main trunk top!
            int topCards = far ? 3 : 5;
            for (int tc = 0; tc < topCards; tc++)
            {
                float ta = (tc / (float)topCards) * (Mathf.PI * 2f) + variant * 0.6f;
                Vector3 tRad = new Vector3(Mathf.Cos(ta), 0f, Mathf.Sin(ta));
                Vector3 tTang = new Vector3(-tRad.z, 0f, tRad.x);
                float cH = (far ? 2.8f : 2.15f) + 0.65f * SceneryNoise.Hash(tc, seed, 47);
                Vector3 tUp = (tRad * 0.42f + Vector3.up * 0.90f).normalized * cH;
                b.AddLeafCard(spine[4] - Vector3.up * 0.45f, tUp, tTang * (cH * 0.92f), 15,
                    (tc & 1) == 0 ? twigAsh : twigDark, crownCentre,
                    0.03f, 0.14f, 0.12f, 0);
            }

            SetSurf(b, 0);
            return b.ToMesh((far ? "CharredTreeFar_" : "CharredTree_") + variant + "|R");
        }

        static Mesh BuildRealVolcanoAshDrift(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 89600 + variant * 293;

            // Sculptural wind-blown volcanic ash & fine cinder drift (BurntGround + StonyDirt).
            const int lenSegs = 5;
            const int profSegs = 4;
            int cols = lenSegs + 1;
            int rows = profSegs + 1;
            float[] profZ = { -1.05f, -0.48f, 0.00f, 0.34f, 0.72f };
            float[] profH = { -0.14f,  0.48f, 0.95f, 0.36f, -0.14f };
            float curve = variant == 0 ? 0.28f : (variant == 1 ? -0.24f : 0.16f);

            var verts = new Vector3[cols * rows];
            var vCols = new Color[cols * rows];
            for (int ix = 0; ix < cols; ix++)
            {
                float u = ix / (float)lenSegs;
                float s = u * 2f - 1f;
                float env = Mathf.Sin(u * Mathf.PI);
                float spineZ = curve * (1f - s * s);
                for (int iz = 0; iz < rows; iz++)
                {
                    float wEnv = 0.34f + 0.66f * env;
                    float yPos = profH[iz] < 0f ? profH[iz] : profH[iz] * Mathf.Pow(Mathf.Max(0f, env), 0.75f)
                        * (0.90f + 0.18f * SceneryNoise.Hash(ix, iz, seed));
                    int idx = ix * rows + iz;
                    verts[idx] = new Vector3(s * 1.05f, yPos, spineZ + profZ[iz] * wEnv);
                    if (iz == 0 || iz == 4) vCols[idx] = RealAshDark;
                    else if (iz == 2)       vCols[idx] = RealAshLight;
                    else                    vCols[idx] = RealAshMid;
                }
            }

            for (int ix = 0; ix < lenSegs; ix++)
            {
                for (int iz = 0; iz < profSegs; iz++)
                {
                    SetSurf(b, iz == 2 ? RealLook.StonyDirt : RealLook.BurntGround, 0.22f, false, iz >= 3 ? 0.26f : 0.08f);
                    int a = ix * rows + iz;
                    int bp = ix * rows + (iz + 1);
                    int cp = (ix + 1) * rows + (iz + 1);
                    int dp = (ix + 1) * rows + iz;
                    b.AddFlatQuad(verts[a], verts[bp], verts[cp], verts[dp],
                        vCols[a], vCols[bp], vCols[cp], vCols[dp], normalUpBias: 0.22f);
                }
            }

            SetSurf(b, 0);
            return b.ToMesh("VolcanoAshDrift_" + variant + "|R");
        }

        static Mesh BuildRealFallenCharredLog(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 89350 + variant * 331;

            Color charBlack = new Color(0.09f, 0.085f, 0.082f, 1f);
            Color charMid   = new Color(0.17f, 0.155f, 0.148f, 1f);
            Color charAsh   = new Color(0.28f, 0.265f, 0.255f, 1f);
            Color twigDark  = new Color(0.22f, 0.20f, 0.19f, 1f);

            float len = 3.5f + variant * 0.85f;
            float rRoot = 0.34f + (variant % 2) * 0.07f;
            float bow = (variant == 1 ? -0.26f : 0.24f);

            // Slightly bowed fallen charred trunk lying half-embedded along local Z.
            Vector3 p0 = new Vector3(0f, rRoot * 0.55f, -len * 0.50f);
            Vector3 p1 = new Vector3(bow * 0.65f, rRoot * 0.48f, -len * 0.12f);
            Vector3 p2 = new Vector3(bow, rRoot * 0.38f, len * 0.24f);
            Vector3 p3 = new Vector3(bow * 0.45f, rRoot * 0.22f, len * 0.50f);

            SetSurf(b, RealLook.Bark, 0.18f, false, 0.28f);
            AddSmoothWrappedCylinder(b, p0, p1, rRoot, rRoot * 0.84f, 5, charBlack, charMid, false, true, 0f, RealLook.BurntGround, charBlack);
            SetSurf(b, RealLook.Bark, 0.18f, false, 0.22f);
            AddSmoothWrappedCylinder(b, p1, p2, rRoot * 0.84f, rRoot * 0.62f, 5, charMid, charAsh, false, false, len * 0.38f);
            SetSurf(b, RealLook.BurntGround, 0.18f, false, 0.24f);
            AddSmoothWrappedCylinder(b, p2, p3, rRoot * 0.62f, rRoot * 0.24f, 5, charMid, charBlack, true, false, len * 0.74f, RealLook.Bark, charBlack);

            // Two broken charred branch snags sticking up off the fallen trunk + sparse BareTwigs (card 15).
            Vector3 crownRef = p2 + Vector3.up * 0.8f;
            for (int k = 0; k < 2; k++)
            {
                Vector3 attach = k == 0 ? Vector3.Lerp(p1, p2, 0.35f) : Vector3.Lerp(p2, p3, 0.40f);
                float side = k == 0 ? 1f : -1f;
                Vector3 tip = attach + new Vector3(side * (0.75f + 0.30f * SceneryNoise.Hash(k, seed, 7)),
                    0.58f + 0.35f * SceneryNoise.Hash(k, seed, 11),
                    0.55f);
                SetSurf(b, RealLook.Bark, 0.16f, false, 0.26f);
                AddSmoothWrappedCylinder(b, attach, tip, 0.11f, 0.04f, 4, charBlack, charAsh, true, false);

                if (k == 1)
                {
                    b.AddLeafCard(tip - Vector3.up * 0.15f, (tip - attach).normalized * 1.15f + Vector3.up * 0.45f,
                        Vector3.right * 0.95f, 15, twigDark, crownRef, 0.02f, 0.08f, 0.18f, 0);
                }
            }

            // Low dark ash bank drifted along the leeward side of the fallen log.
            SetSurf(b, RealLook.BurntGround, 0.24f, false, 0.26f);
            AddChippedStoneBlock(b, new Vector3(-rRoot * 0.85f, 0.08f, 0.05f), new Vector3(0.62f, 0.30f, len * 0.68f),
                seed + 71, RealAshDark, RealAshMid, RealAshLight, chipAmt: 0.14f);

            SetSurf(b, 0);
            return b.ToMesh("FallenCharredLog_" + variant + "|R");
        }

        static Mesh BuildRealVolcanoAshHeap(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 89750 + variant * 263;

            // Slumped conical heap of dark grey volcanic ash & cinders with protruding Rubble clinker chunks!
            const int sides = 9;
            float rx = 1.45f + variant * 0.32f;
            float rz = 1.25f + (variant % 2) * 0.30f;
            float h  = 0.56f + variant * 0.16f;

            var botR = new Vector3[sides];
            var midR = new Vector3[sides];
            for (int s = 0; s < sides; s++)
            {
                float a = (s / (float)sides) * (Mathf.PI * 2f) + variant * 0.4f;
                float j = 0.80f + 0.34f * SceneryNoise.Hash(s, seed, 5);
                botR[s] = new Vector3(Mathf.Cos(a) * rx * j, -0.14f, Mathf.Sin(a) * rz * j);
                midR[s] = new Vector3(Mathf.Cos(a) * rx * 0.52f * j, h * (0.60f + 0.22f * SceneryNoise.Hash(s, seed, 11)), Mathf.Sin(a) * rz * 0.52f * j);
            }
            Vector3 apex = new Vector3((SceneryNoise.Hash(seed, 3, 7) - 0.5f) * 0.26f, h, (SceneryNoise.Hash(seed, 5, 13) - 0.5f) * 0.24f);

            for (int s = 0; s < sides; s++)
            {
                int n = (s + 1) % sides;
                SetSurf(b, (s & 1) == 0 ? RealLook.BurntGround : RealLook.StonyDirt, 0.24f, false, 0.20f);
                b.AddFlatQuad(botR[s], midR[s], midR[n], botR[n], RealAshDark, RealAshMid, RealAshMid, RealAshDark, normalUpBias: 0.22f);
                SetSurf(b, RealLook.BurntGround, 0.22f, false, 0.10f);
                b.AddFlatTriangle(apex, midR[n], midR[s], RealAshLight, RealAshMid, RealAshMid, normalUpBias: 0.28f);
            }

            // 3 small charred clinker / rubble stones half-buried in the ash heap!
            SetSurf(b, RealLook.Rubble, 0.22f, false, 0.26f);
            for (int k = 0; k < 3; k++)
            {
                float ka = k * 2.15f + variant * 0.9f;
                Vector3 kp = new Vector3(Mathf.Cos(ka) * rx * 0.58f, h * 0.24f, Mathf.Sin(ka) * rz * 0.58f);
                AddChippedStoneBlock(b, kp, new Vector3(0.38f, 0.24f, 0.34f), seed + 90 + k * 23,
                    RealBasaltBlack, RealBasaltDark, RealBasaltMid, chipAmt: 0.16f);
            }

            SetSurf(b, 0);
            return b.ToMesh("VolcanoAshHeap_" + variant + "|R");
        }

        static Mesh BuildRealAshEmberCluster(int variant)
        {
            var b = new SceneryMeshBuilder();
            SetSurf(b, 0, 0f, false, 0f);
            int seed = 89910 + variant * 211;

            // Small irregular glowing coals & embers smoldering on top of an ash heap (glow mesh, yellow-orange center fading to dark red).
            Color coalHot  = new Color(1.00f, 0.84f, 0.34f, 1f);
            Color coalMid  = new Color(0.88f, 0.32f, 0.06f, 1f);
            Color coalCool = new Color(0.28f, 0.06f, 0.015f, 1f);

            int coalCount = 6 + (variant % 3);
            for (int k = 0; k < coalCount; k++)
            {
                float a = (k / (float)coalCount) * (Mathf.PI * 2f) + SceneryNoise.Hash(k, seed, 5) * 0.8f;
                float r = k == 0 ? 0.04f : (0.16f + 0.52f * SceneryNoise.Hash(k, seed, 11));
                float sz = 0.07f + 0.08f * SceneryNoise.Hash(k, seed, 17);
                float h  = 0.04f + 0.04f * SceneryNoise.Hash(k, seed, 23);
                // Follow gentle conical ash-heap slope down from center!
                float yDrop = -r * 0.26f;
                Vector3 c = new Vector3(Mathf.Cos(a) * r, yDrop + 0.03f, Mathf.Sin(a) * r);
                bool hot = (k <= 2);

                Color topC = hot ? coalHot : coalMid;
                Color botC = hot ? coalMid : coalCool;
                AddChippedStoneBlock(b, c, new Vector3(sz * 1.4f, h, sz * 1.2f), seed + k * 29,
                    botC, Color.Lerp(botC, topC, 0.55f), topC, chipAmt: 0.16f);
            }

            return b.ToMesh("AshEmberCluster_" + variant + "|R");
        }

        static Mesh BuildRealLavaRiverMesh(BiomeWorldLayout.LavaRiverPath river)
        {
            var b = new SceneryMeshBuilder();
            if (river.Points == null || river.Points.Length < 2) return b.ToMesh("LavaRiverGlow|R");

            // Subdivided 6-column molten lava channel: incandescent bright core in the middle of the flow,
            // cooling to dark ember red along banks, textured with CrackedEarth so ZERO plain orange surfaces!
            SetSurf(b, RealLook.CrackedEarth, 0f, false, 0f);
            var pts = river.Points;
            int n = pts.Length;
            float halfW = river.HalfWidth * 1.24f;
            const int colsAcross = 6;
            int vCols = colsAcross + 1;
            float[] latFracs = { -1.0f, -0.68f, -0.32f, 0.0f, 0.32f, 0.68f, 1.0f };

            var grid = new Vector3[n, vCols];
            var gCol = new Color[n, vCols];

            for (int i = 0; i < n; i++)
            {
                Vector3 tang = i == 0
                    ? (pts[1] - pts[0])
                    : (i == n - 1 ? (pts[n - 1] - pts[n - 2]) : (pts[i + 1] - pts[i - 1]));
                tang.y = 0f;
                if (tang.sqrMagnitude < 0.001f) tang = Vector3.forward;
                tang.Normalize();
                Vector3 right = Vector3.Cross(Vector3.up, tang).normalized;

                float wMul = 0.88f + 0.24f * Mathf.Sin(i * 0.85f);
                float surfY = pts[i].y - 0.50f;
                // Meandering incandescent core channel swaying subtly inside the lava flow!
                float hotShift = Mathf.Sin(i * 0.65f) * 0.16f;

                for (int c = 0; c < vCols; c++)
                {
                    float lf = latFracs[c];
                    Vector3 wp = new Vector3(pts[i].x + right.x * (halfW * wMul * lf), surfY, pts[i].z + right.z * (halfW * wMul * lf));
                    grid[i, c] = wp;

                    float distCore = Mathf.Abs(lf - hotShift);
                    float pulse = SceneryNoise.Fbm2D(wp.x * 0.14f, wp.z * 0.14f, 2, 913);
                    float heat = Mathf.Clamp01(1.0f - distCore * 1.05f + (pulse - 0.5f) * 0.28f);

                    Color col = heat > 0.55f
                        ? Color.Lerp(RealLavaFlowMid, RealLavaCore, (heat - 0.55f) / 0.45f)
                        : Color.Lerp(RealLavaEdgeCool, RealLavaFlowMid, heat / 0.55f);
                    gCol[i, c] = col;
                }
            }

            for (int i = 0; i < n - 1; i++)
            {
                for (int c = 0; c < colsAcross; c++)
                {
                    AddUpwardQuadAuto(b, grid[i, c], grid[i + 1, c], grid[i + 1, c + 1], grid[i, c + 1],
                        gCol[i, c], gCol[i + 1, c], gCol[i + 1, c + 1], gCol[i, c + 1]);
                }
            }

            SetSurf(b, 0);
            return b.ToMesh("LavaRiverGlow|R");
        }

        static Mesh BuildRealLavaRiverCrustMesh(BiomeWorldLayout.LavaRiverPath river, int seed)
        {
            var b = new SceneryMeshBuilder();
            if (river.Points == null || river.Points.Length < 2) return b.ToMesh("LavaRiverCrust|R");

            // Dense mosaic of dark fractured basalt crust plates covering ~75% of the lava flow,
            // tightly packed near cooler banks and cracked open along the hottest center seam!
            var pts = river.Points;
            int n = pts.Length;
            for (int i = 0; i < n - 1; i++)
            {
                Vector3 a = pts[i];
                Vector3 c = pts[i + 1];
                Vector3 seg = c - a;
                float segLen = seg.magnitude;
                if (segLen < 0.5f) continue;
                Vector3 tang = new Vector3(seg.x, 0f, seg.z).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, tang).normalized;

                int steps = Mathf.Max(1, Mathf.RoundToInt(segLen / 3.1f));
                for (int sIdx = 0; sIdx < steps; sIdx++)
                {
                    float u = (sIdx + 0.5f) / steps;
                    Vector3 p = Vector3.Lerp(a, c, u);
                    int cellSeed = seed + i * 73 + sIdx * 19;

                    // Left & right bank-side broad dark crust plates leaving a winding glowing crack down the middle!
                    float crackShift = Mathf.Sin((i + u) * 0.65f) * river.HalfWidth * 0.18f;
                    float gapHalf = (0.32f + 0.42f * SceneryNoise.Hash(i * 17 + sIdx, seed, 5)) * Mathf.Clamp(river.HalfWidth * 0.22f, 0.55f, 1.45f);

                    for (int side = -1; side <= 1; side += 2)
                    {
                        float plateLat = crackShift + side * (gapHalf + river.HalfWidth * (0.36f + 0.16f * SceneryNoise.Hash(i * 23 + sIdx, seed + side * 7, 11)));
                        float alongJit = (SceneryNoise.Hash(i * 19 + sIdx, seed + side * 13, 17) - 0.5f) * 1.1f;
                        Vector3 platePos = new Vector3(
                            p.x + right.x * plateLat + tang.x * alongJit,
                            p.y - 0.43f,
                            p.z + right.z * plateLat + tang.z * alongJit);
                        float rx = river.HalfWidth * (0.32f + 0.14f * SceneryNoise.Hash(i * 11 + sIdx, seed + side * 19, 23));
                        float rz = 1.25f + 0.85f * SceneryNoise.Hash(i * 13 + sIdx, seed + side * 29, 31);
                        float yaw = Mathf.Atan2(tang.x, tang.z) + (SceneryNoise.Hash(i * 29 + sIdx, seed + side * 31, 37) - 0.5f) * 0.75f;
                        AddRealInlineCrustPlate(b, platePos, rx, rz, yaw, cellSeed + side * 41, hotRim: true);
                    }

                    // Occasional mid-stream island crust shard splitting the central molten seam into braided cracks!
                    if (SceneryNoise.Hash(i * 31 + sIdx, seed, 43) > 0.42f)
                    {
                        Vector3 midPos = new Vector3(p.x + right.x * crackShift, p.y - 0.42f, p.z + right.z * crackShift);
                        float mRx = Mathf.Clamp(river.HalfWidth * 0.18f, 0.75f, 1.45f);
                        float mRz = 0.85f + 0.65f * SceneryNoise.Hash(i * 37 + sIdx, seed, 47);
                        float mYaw = SceneryNoise.Hash(i * 41 + sIdx, seed, 53) * Mathf.PI * 2f;
                        AddRealInlineCrustPlate(b, midPos, mRx, mRz, mYaw, cellSeed + 101, hotRim: true);
                    }

                    // Scorched basalt bank stones lining the river edges with orange bounce light facing the flow!
                    if ((sIdx & 1) == 0)
                    {
                        int bSide = ((i + sIdx) & 1) == 0 ? 1 : -1;
                        Vector3 bankPos = p + right * (bSide * river.HalfWidth * 1.06f);
                        bankPos.y = p.y - 0.20f;
                        SetSurf(b, RealLook.Rock, 0.08f, false, 0.22f);
                        AddChippedStoneBlock(b, bankPos, new Vector3(1.45f, 0.82f, 1.25f), cellSeed + 157,
                            RealLavaBounceHot, RealLavaBounceDim, RealBasaltMid, chipAmt: 0.14f);
                    }
                }
            }

            SetSurf(b, 0);
            return b.ToMesh("LavaRiverCrust|R");
        }

        public static Mesh BuildLavaPoolGlowReal(BiomeWorldLayout.BasinSite pool, int seed)
        {
            var b = new SceneryMeshBuilder();
            SetSurf(b, RealLook.CrackedEarth, 0f, false, 0f);

            const int segs = 24;
            const int rings = 4;
            float[] rFrac = { 0.28f, 0.60f, 0.94f, 1.24f };
            Color[] rCol =
            {
                RealLavaCore,
                Color.Lerp(RealLavaFlowMid, RealLavaCore, 0.45f),
                RealLavaFlowMid,
                RealLavaEdgeCool
            };

            var pts = new Vector3[rings, segs];
            for (int r = 0; r < rings; r++)
            {
                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f);
                    float w = 1f + 0.11f * Mathf.Sin(a * 3f + seed * 0.37f) + 0.065f * Mathf.Cos(a * 5f - seed * 0.23f);
                    pts[r, j] = BiomeWorldLayout.BasinWorldPoint(pool,
                        Mathf.Cos(a) * pool.RadiusX * rFrac[r] * w,
                        Mathf.Sin(a) * pool.RadiusZ * rFrac[r] * w,
                        pool.SurfaceY);
                }
            }

            Vector3 center = new Vector3(pool.Center.x, pool.SurfaceY, pool.Center.z);
            for (int j = 0; j < segs; j++)
            {
                int jN = (j + 1) % segs;
                b.AddFlatTriangle(center, pts[0, jN], pts[0, j], RealLavaCore, rCol[0], rCol[0]);
            }

            for (int r = 0; r < rings - 1; r++)
            {
                for (int j = 0; j < segs; j++)
                {
                    int jN = (j + 1) % segs;
                    b.AddFlatQuad(pts[r, j], pts[r, jN], pts[r + 1, jN], pts[r + 1, j],
                        rCol[r], rCol[r], rCol[r + 1], rCol[r + 1]);
                }
            }

            SetSurf(b, 0);
            return b.ToMesh("LavaPoolGlowReal");
        }

        static Mesh BuildRealLavaPoolCrustMesh(BiomeWorldLayout.BasinSite pool, int seed)
        {
            var b = new SceneryMeshBuilder();

            // Outer ring of broad dark cooled crust plates + inner ring of fractured crust plates
            // covering ~75% of the magma pool, leaving vivid glowing cracks radiating from the hot center!
            const int outerPlates = 9;
            for (int k = 0; k < outerPlates; k++)
            {
                float ang = (k / (float)outerPlates) * (Mathf.PI * 2f) + (SceneryNoise.Hash(k, seed, 5) - 0.5f) * 0.28f;
                float distF = 0.66f + 0.16f * SceneryNoise.Hash(k, seed, 11);
                Vector3 pos = BiomeWorldLayout.BasinWorldPoint(pool,
                    Mathf.Cos(ang) * pool.RadiusX * distF,
                    Mathf.Sin(ang) * pool.RadiusZ * distF,
                    pool.SurfaceY + 0.055f);
                float rx = pool.RadiusX * (0.24f + 0.08f * SceneryNoise.Hash(k, seed, 17));
                float rz = pool.RadiusZ * (0.22f + 0.08f * SceneryNoise.Hash(k, seed, 23));
                float yaw = ang + SceneryNoise.Hash(k, seed, 29) * 0.9f;
                AddRealInlineCrustPlate(b, pos, rx, rz, yaw, seed + k * 41, hotRim: true);
            }

            const int innerPlates = 5;
            for (int k = 0; k < innerPlates; k++)
            {
                float ang = (k / (float)innerPlates) * (Mathf.PI * 2f) + 0.42f + (SceneryNoise.Hash(k, seed, 37) - 0.5f) * 0.35f;
                float distF = 0.24f + 0.14f * SceneryNoise.Hash(k, seed, 43);
                Vector3 pos = BiomeWorldLayout.BasinWorldPoint(pool,
                    Mathf.Cos(ang) * pool.RadiusX * distF,
                    Mathf.Sin(ang) * pool.RadiusZ * distF,
                    pool.SurfaceY + 0.062f);
                float rx = pool.RadiusX * (0.16f + 0.06f * SceneryNoise.Hash(k, seed, 53));
                float rz = pool.RadiusZ * (0.15f + 0.06f * SceneryNoise.Hash(k, seed, 59));
                float yaw = ang + 1.1f;
                AddRealInlineCrustPlate(b, pos, rx, rz, yaw, seed + 200 + k * 47, hotRim: true);
            }

            SetSurf(b, 0);
            return b.ToMesh("LavaPoolCrust|R");
        }

        static void AddRealInlineCrustPlate(SceneryMeshBuilder b, Vector3 center, float rx, float rz, float yaw, int seed, bool hotRim)
        {
            const int sides = 6;
            float cosY = Mathf.Cos(yaw);
            float sinY = Mathf.Sin(yaw);
            var rimBot = new Vector3[sides];
            var rimTop = new Vector3[sides];

            float thick = 0.13f + 0.09f * SceneryNoise.Hash(seed, 5, 13);
            for (int s = 0; s < sides; s++)
            {
                float a = (s / (float)sides) * (Mathf.PI * 2f);
                float j = 0.72f + 0.44f * SceneryNoise.Hash(s, seed, 11);
                float lx = Mathf.Cos(a) * rx * j;
                float lz = Mathf.Sin(a) * rz * j;
                float wx = lx * cosY - lz * sinY;
                float wz = lx * sinY + lz * cosY;
                rimBot[s] = new Vector3(center.x + wx, center.y - 0.03f, center.z + wz);
                rimTop[s] = new Vector3(center.x + wx * 0.86f, center.y + thick * (0.82f + 0.34f * SceneryNoise.Hash(s, seed, 19)), center.z + wz * 0.86f);
            }

            Vector3 topC = center + new Vector3(0f, thick + 0.06f, 0f);
            for (int s = 0; s < sides; s++)
            {
                int n = (s + 1) % sides;
                // Glowing magma-lit bevel edge touching molten cracks (low SurfaceTint keeps hot orange alive!).
                SetSurf(b, RealLook.Rock, hotRim ? 0.04f : 0.16f, false, hotRim ? 0.06f : 0.24f);
                Color bevelBot = hotRim ? RealLavaBounceHot : RealBasaltBlack;
                Color bevelTop = hotRim ? Color.Lerp(RealBasaltDark, RealLavaBounceDim, 0.38f) : RealBasaltMid;
                b.AddFlatQuad(rimBot[s], rimTop[s], rimTop[n], rimBot[n], bevelBot, bevelTop, bevelTop, bevelBot);

                // Charred rough dark basalt crust plate top (BurntGround / Rock, dark charcoal!).
                SetSurf(b, (s & 1) == 0 ? RealLook.BurntGround : RealLook.Rock, 0.15f, false, 0.14f);
                Vector3 fMid = (rimTop[s] + rimTop[n]) * 0.5f - center;
                float sun = Mathf.Clamp01(0.50f + 0.50f * (fMid.x * 0.74f + fMid.z * 0.67f) / Mathf.Max(0.2f, rx));
                Color topFace = Color.Lerp(RealBasaltBlack, RealBasaltMid, sun);
                b.AddFlatTriangle(topC, rimTop[n], rimTop[s], RealBasaltDark, topFace, topFace, normalUpBias: 0.30f);
            }
        }

        // =====================================================================================
        //  7. REAL-LOOK VOLCANO HORIZON & HERO STRATOVOLCANO MOUNTAIN (NO POLYGON SMOKE!)
        // =====================================================================================

        static float WrapAngleDeltaLocal(float a, float b)
        {
            float d = (a - b) % (Mathf.PI * 2f);
            if (d > Mathf.PI) d -= Mathf.PI * 2f;
            if (d < -Mathf.PI) d += Mathf.PI * 2f;
            return d;
        }

        /// <summary>
        /// Builds the real-look Volcano horizon ring and monumental Hero Stratovolcano mountain:
        ///   - Natural concave volcanic cone carved with deep radial erosion gullies and crisp ridges,
        ///   - Broken jagged asymmetric crater rim with collapsed lava breach notches,
        ///   - Layered rough old cooled lava streams (Rubble / BurntGround) radiating down the flanks,
        ///   - Wide active flowing glowing lava bands overlaid with dark fractured crust plates (NO thin zigzag lines!),
        ///   - ZERO static polygon smoke mesh (caller spawns 3..4 overlapping big RealSmoke.Plumes at craterTopPos!).
        /// </summary>
        public static void BuildRealVolcanoHorizonMeshes(TrackDefinition def, TrackField field,
                                                         out Mesh rockMesh, out Mesh glowMesh, out Vector3 craterTopPos)
        {
            Vector3 mid = field.TrackMid;
            float halfSpanX = (field.TrackMax.x - field.TrackMin.x) * 0.5f;
            float halfSpanZ = (field.TrackMax.z - field.TrackMin.z) * 0.5f;

            float innerRx = Mathf.Clamp(halfSpanX + 205f, 355f, 455f);
            float innerRz = Mathf.Clamp(halfSpanZ + 215f, 345f, 445f);
            float outerRx = innerRx + 88f;
            float outerRz = innerRz + 88f;

            int seed = (def.Name != null ? def.Name.GetHashCode() : 71) ^ ((int)def.Theme * 5381);
            float baseY = field.SlabTopY - 12f;

            var rockB = new SceneryMeshBuilder();
            var glowB = new SceneryMeshBuilder();

            // 1. Inner rugged dark volcanic caldera ridge ring + distant hazy outer basalt range.
            AddRealVolcanoCalderaRing(rockB, mid, baseY - 2f, innerRx + 6f, innerRz + 6f, outer: false, seed: seed);
            AddRealVolcanoCalderaRing(rockB, mid, baseY - 10f, outerRx + 16f, outerRz + 16f, outer: true, seed: seed + 619);

            // 2. Natural Hero Stratovolcano cone on the NNW horizon (~118 deg, matching SceneryHorizon framing!).
            float heroAz = 118f * Mathf.Deg2Rad;
            Vector3 coneCenter = new Vector3(
                mid.x + Mathf.Cos(heroAz) * (innerRx + 46f),
                baseY - 8f,
                mid.z + Mathf.Sin(heroAz) * (innerRz + 46f));
            const float baseRx = 268f;
            const float baseRz = 228f;
            const float craterRadius = 48f;
            const float height = 150f;

            AddRealHeroVolcanoMountain(rockB, glowB, coneCenter, mid, baseRx, baseRz, craterRadius, height, seed + 911);
            craterTopPos = new Vector3(coneCenter.x, coneCenter.y + height - 6f, coneCenter.z);

            SetSurf(rockB, 0);
            SetSurf(glowB, 0);
            rockMesh = rockB.ToMesh("HorizonRing_Volcano|R");
            glowMesh = glowB.TriangleCount > 0 ? glowB.ToMesh("HeroVolcanoLavaGlow|R") : null;
        }

        static void AddRealVolcanoCalderaRing(SceneryMeshBuilder b, Vector3 center, float baseY,
                                              float rx, float rz, bool outer, int seed)
        {
            int azSegs = outer ? 60 : 88;
            const int rows = 5;
            float[] rOffs = outer
                ? new[] { -40f, -14f, 6f, 44f, 88f }
                : new[] { -48f, -18f, 0f, 32f, 70f };
            float[] hFrac = { 0.00f, 0.52f, 1.00f, 0.72f, 0.00f };

            Color cFoot  = outer ? new Color(0.16f, 0.14f, 0.15f, 1f) : new Color(0.10f, 0.095f, 0.095f, 1f);
            Color cMid   = outer ? new Color(0.24f, 0.20f, 0.20f, 1f) : new Color(0.17f, 0.155f, 0.150f, 1f);
            Color cRidge = outer ? new Color(0.32f, 0.25f, 0.23f, 1f) : new Color(0.25f, 0.220f, 0.205f, 1f);

            var grid = new Vector3[rows, azSegs];
            var cols = new Color[rows, azSegs];

            for (int j = 0; j < azSegs; j++)
            {
                float a = (j / (float)azSegs) * (Mathf.PI * 2f);
                float ca = Mathf.Cos(a);
                float sa = Mathf.Sin(a);

                float broad = SceneryNoise.Fbm2D(ca * 2.4f + 7.2f, sa * 2.4f - 5.1f, 3, seed + 13);
                float ridge = SceneryNoise.Ridged2D(ca * 5.8f - 3.9f, sa * 5.8f + 8.4f, 2, seed + 47);
                float peakH = outer
                    ? Mathf.Lerp(40f, 90f, Mathf.Clamp01(broad * 0.68f + ridge * 0.36f))
                    : Mathf.Lerp(26f, 82f, Mathf.Clamp01(broad * 0.66f + ridge * 0.40f));

                if (!outer)
                {
                    float dHero = Mathf.Abs(WrapAngleDeltaLocal(a, 118f * Mathf.Deg2Rad)) / 0.36f;
                    if (dHero < 2.0f)
                        peakH *= Mathf.Lerp(1.0f, 0.40f, Mathf.Exp(-dHero * dHero));
                }

                float rJit = 0.94f + 0.14f * SceneryNoise.Value2D(ca * 3.5f, sa * 3.5f, seed + 83);
                for (int r = 0; r < rows; r++)
                {
                    float wx = center.x + ca * (rx * rJit + rOffs[r]);
                    float wz = center.z + sa * (rz * rJit + rOffs[r]);
                    float wy = baseY + peakH * hFrac[r];
                    grid[r, j] = new Vector3(wx, wy, wz);
                    cols[r, j] = (r == 0 || r == 4) ? cFoot : (r == 1 ? cMid : cRidge);
                }
            }

            SetSurf(b, RealLook.Cliff, outer ? 0.16f : 0.22f, false, outer ? 0.10f : 0.20f);
            for (int r = 0; r < rows - 1; r++)
            {
                for (int j = 0; j < azSegs; j++)
                {
                    int jNext = (j + 1) % azSegs;
                    Vector3 v00 = grid[r, j];
                    Vector3 v01 = grid[r, jNext];
                    Vector3 v10 = grid[r + 1, j];
                    Vector3 v11 = grid[r + 1, jNext];

                    Vector3 faceCenter = (v00 + v01 + v10 + v11) * 0.25f;
                    Vector3 toTrack = new Vector3(center.x - faceCenter.x, 0f, center.z - faceCenter.z).normalized;
                    Vector3 expected = r < 2 ? (toTrack * 0.75f + Vector3.up * 0.65f) : (-toTrack * 0.65f + Vector3.up * 0.75f);

                    Vector3 rawN = Vector3.Cross(v01 - v00, v11 - v00);
                    if (Vector3.Dot(rawN, expected) >= 0f)
                        b.AddFlatQuad(v00, v01, v11, v10, cols[r, j], cols[r, jNext], cols[r + 1, jNext], cols[r + 1, j]);
                    else
                        b.AddFlatQuad(v00, v10, v11, v01, cols[r, j], cols[r + 1, j], cols[r + 1, jNext], cols[r, jNext]);
                }
            }
        }

        static Vector3 SampleRealVolcanoMountain(Vector3 baseCenter, float baseRx, float baseRz, float craterRadius,
                                                 float height, float ang, float elevT, float trackFacingAng, int seed,
                                                 out float ridgeFactor)
        {
            float ca = Mathf.Cos(ang);
            float sa = Mathf.Sin(ang);

            // Natural sweeping concave stratovolcano profile (steep rocky summit, sweeping eroded alluvial apron).
            float radFrac = Mathf.Pow(1f - elevT, 1.48f);
            float rX = Mathf.Lerp(craterRadius * 1.06f, baseRx, radFrac);
            float rZ = Mathf.Lerp(craterRadius * 0.94f, baseRz, radFrac);

            // Asymmetric west shoulder ridge & eastern secondary buttress so silhouette is never a toy cone!
            float dWest = WrapAngleDeltaLocal(ang, trackFacingAng - 1.35f);
            float westShoulder = Mathf.Exp(-(dWest * dWest) / 0.26f) * Mathf.Sin(Mathf.Clamp01(elevT * 1.12f) * Mathf.PI) * 0.24f;
            float dEast = WrapAngleDeltaLocal(ang, trackFacingAng + 1.48f);
            float eastButtress = Mathf.Exp(-(dEast * dEast) / 0.20f) * (1f - elevT * 0.62f) * 0.18f;

            // Prominent radial erosion gullies & sharp intervening volcanic ridges fanning down the cone flanks!
            float flankEnv = Mathf.Sin(Mathf.Clamp01(elevT * 1.08f) * Mathf.PI);
            float radRidgeA = SceneryNoise.Ridged2D(ca * 3.8f + elevT * 0.45f + 4.2f, sa * 3.8f - elevT * 0.35f - 6.1f, 3, seed + 17);
            float radRidgeB = 0.5f + 0.5f * Mathf.Sin(ang * 11f + elevT * 1.6f + Mathf.Sin(ang * 4f) * 1.1f);
            ridgeFactor = Mathf.Clamp01(radRidgeA * 0.65f + radRidgeB * 0.35f);
            float gullyRelief = (ridgeFactor - 0.48f) * 0.20f * flankEnv;

            float asymMul = 1.0f + gullyRelief + westShoulder + eastButtress;

            // Broken jagged crater rim with rocky teeth + two deep collapsed breach notches for active lava rivers!
            float rimWeight = SceneryNoise.SmoothStep(0.64f, 1.0f, elevT);
            float rimCrag = (SceneryNoise.Fbm2D(ca * 6.2f - 2.1f, sa * 6.2f + 6.7f, 3, seed + 61) - 0.5f) * 32f
                          + Mathf.Sin(ang * 3f + 0.7f) * 8.5f + Mathf.Cos(ang * 7f - 1.4f) * 6.2f;
            float dNotchA = WrapAngleDeltaLocal(ang, trackFacingAng - 0.26f);
            float dNotchB = WrapAngleDeltaLocal(ang, trackFacingAng + 0.30f);
            float breachNotch = (Mathf.Exp(-(dNotchA * dNotchA) / 0.042f) + 0.90f * Mathf.Exp(-(dNotchB * dNotchB) / 0.048f)) * 17.5f;

            // Carve subtle shallow channels along the two active river gully corridors so lava sits naturally in them!
            float channelCarve = (Mathf.Exp(-(dNotchA * dNotchA) / 0.018f) + Mathf.Exp(-(dNotchB * dNotchB) / 0.020f)) * 0.055f * flankEnv;
            asymMul -= channelCarve;

            float y = baseCenter.y + height * elevT + (rimCrag - breachNotch) * rimWeight
                    + westShoulder * 36f + (ridgeFactor - 0.5f) * 11f * flankEnv;
            return new Vector3(baseCenter.x + ca * rX * asymMul, y, baseCenter.z + sa * rZ * asymMul);
        }

        static void AddRealHeroVolcanoMountain(SceneryMeshBuilder rockB, SceneryMeshBuilder glowB,
                                               Vector3 baseCenter, Vector3 trackMid,
                                               float baseRx, float baseRz, float craterRadius, float height, int seed)
        {
            const int sides = 56;
            float[] elevRings = { 0.00f, 0.11f, 0.23f, 0.36f, 0.50f, 0.64f, 0.78f, 0.90f, 1.00f };
            float trackFacingAng = Mathf.Atan2(trackMid.z - baseCenter.z, trackMid.x - baseCenter.x);

            Color ashFoot   = new Color(0.095f, 0.088f, 0.088f, 1f);
            Color ashGully  = new Color(0.115f, 0.105f, 0.102f, 1f);
            Color ashRidge  = new Color(0.215f, 0.190f, 0.178f, 1f);
            Color upperCrag = new Color(0.255f, 0.215f, 0.195f, 1f);
            Color rimWarm   = new Color(0.460f, 0.195f, 0.100f, 1f);

            var rings = new Vector3[elevRings.Length][];
            var ridgeF = new float[elevRings.Length][];
            for (int r = 0; r < elevRings.Length; r++)
            {
                rings[r] = new Vector3[sides];
                ridgeF[r] = new float[sides];
                for (int s = 0; s < sides; s++)
                {
                    float ang = (s / (float)sides) * (Mathf.PI * 2f);
                    rings[r][s] = SampleRealVolcanoMountain(baseCenter, baseRx, baseRz, craterRadius, height,
                        ang, elevRings[r], trackFacingAng, seed, out ridgeF[r][s]);
                }
            }

            Vector3 volcSun = new Vector3(0.58f, 0.48f, -0.66f).normalized;

            // 1. Sculpted volcanic cone with gullies & sharp ridges (Cliff / Rock / BurntGround).
            for (int r = 0; r < elevRings.Length - 1; r++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int nIdx = (s + 1) % sides;
                    Vector3 v0 = rings[r][s];
                    Vector3 v1 = rings[r + 1][s];
                    Vector3 v2 = rings[r + 1][nIdx];
                    Vector3 v3 = rings[r][nIdx];

                    Vector3 faceN = Vector3.Cross(v1 - v0, v2 - v0);
                    faceN = faceN.sqrMagnitude > 1e-6f ? faceN.normalized : Vector3.up;
                    float lit = Mathf.Clamp01(Vector3.Dot(faceN, volcSun) * 0.55f + 0.45f);
                    float rf = (ridgeF[r][s] + ridgeF[r + 1][s] + ridgeF[r][nIdx] + ridgeF[r + 1][nIdx]) * 0.25f;

                    int surf = rf > 0.56f ? RealLook.Cliff : (r <= 2 ? RealLook.BurntGround : RealLook.Rock);
                    float shade = rf < 0.42f ? 0.34f : Mathf.Lerp(0.24f, 0.06f, lit);
                    SetSurf(rockB, surf, 0.22f, false, shade);

                    Color cBot = r == 0 ? ashFoot : Color.Lerp(ashGully, ashRidge, rf * 0.72f + lit * 0.28f);
                    Color cTop = r == elevRings.Length - 2
                        ? Color.Lerp(upperCrag, rimWarm, 0.32f + lit * 0.22f)
                        : Color.Lerp(ashGully, upperCrag, rf * 0.75f + lit * 0.25f);

                    rockB.AddFlatQuad(v0, v1, v2, v3, cBot, cTop, cTop, cBot);
                }
            }

            // 2. Broken jagged inner crater headwall + recessed glowing magma cauldron floor!
            var topRing = rings[elevRings.Length - 1];
            var innerCrater = new Vector3[sides];
            Vector3 craterCenter = new Vector3(baseCenter.x, baseCenter.y + height - 18.0f, baseCenter.z);
            for (int s = 0; s < sides; s++)
            {
                Vector3 toRim = topRing[s] - baseCenter;
                toRim.y = 0f;
                float inset = 0.62f + 0.08f * SceneryNoise.Hash(s, seed, 71);
                innerCrater[s] = new Vector3(
                    baseCenter.x + toRim.x * inset,
                    craterCenter.y + 1.8f,
                    baseCenter.z + toRim.z * inset);
            }
            for (int s = 0; s < sides; s++)
            {
                int nIdx = (s + 1) % sides;
                SetSurf(rockB, RealLook.Cliff, 0.10f, false, 0.14f);
                rockB.AddFlatQuad(topRing[s], innerCrater[s], innerCrater[nIdx], topRing[nIdx],
                    upperCrag, RealLavaBounceHot, RealLavaBounceHot, upperCrag);

                SetSurf(glowB, RealLook.CrackedEarth, 0f, false, 0f);
                glowB.AddFlatTriangle(craterCenter, innerCrater[nIdx], innerCrater[s],
                    RealLavaCore, RealLavaFlowMid, RealLavaFlowMid);
            }

            // 3. Layered old cooled lava streams with rough terraced Rubble / BurntGround surface!
            float[] oldStarts = { -0.92f, -0.52f, 0.02f, 0.56f, 0.96f };
            float[] oldDrifts = { -0.18f,  0.14f, -0.12f, 0.16f, 0.22f };
            float[] oldEnds   = {  0.12f,  0.18f,  0.22f, 0.14f, 0.20f };
            for (int ol = 0; ol < oldStarts.Length; ol++)
            {
                EmitMountainOldLavaStream(rockB, baseCenter, baseRx, baseRz, craterRadius, height,
                    trackFacingAng, trackFacingAng + oldStarts[ol],
                    startElev: 0.88f - (ol % 2) * 0.10f, endElev: oldEnds[ol],
                    driftRad: oldDrifts[ol], widthMetres: 18f + (ol % 3) * 6f,
                    coneSeed: seed, streamSeed: seed + 400 + ol * 59);
            }

            // 4. Active glowing lava rivers as WIDE FLOWING BANDS with dark basalt crust plates on them (NO thin zigzag lines!)
            float[] actStarts = { -0.26f, 0.30f, -0.74f };
            float[] actEnds   = {  0.16f, 0.20f,  0.34f };
            float[] actDrifts = { -0.14f, 0.18f, -0.22f };
            float[] actWidths = { 18.5f, 16.5f, 12.0f };

            for (int af = 0; af < actStarts.Length; af++)
            {
                float forkAng;
                float forkElev = af == 0 ? 0.58f : 0.54f;
                EmitMountainCrustedLavaBand(rockB, glowB, baseCenter, baseRx, baseRz, craterRadius, height,
                    trackFacingAng, trackFacingAng + actStarts[af],
                    startElev: 0.98f, endElev: actEnds[af],
                    driftRad: actDrifts[af], meanderAmp: 0.09f,
                    bandWidth: actWidths[af], steps: 18,
                    coneSeed: seed, flowSeed: seed + 700 + af * 83,
                    forkElev: af < 2 ? forkElev : -1f, out forkAng);

                if (af < 2)
                {
                    float unusedAng;
                    EmitMountainCrustedLavaBand(rockB, glowB, baseCenter, baseRx, baseRz, craterRadius, height,
                        trackFacingAng, forkAng,
                        startElev: forkElev, endElev: 0.26f,
                        driftRad: af == 0 ? 0.24f : -0.22f, meanderAmp: 0.07f,
                        bandWidth: 10.5f, steps: 12,
                        coneSeed: seed, flowSeed: seed + 1100 + af * 67,
                        forkElev: -1f, out unusedAng);
                }
            }
            // ZERO polygon smoke mesh emitted here — DecorateVolcano places 3..4 big RealSmoke.Plumes above crater!
        }

        static void EmitMountainOldLavaStream(SceneryMeshBuilder rockB, Vector3 baseCenter,
                                              float baseRx, float baseRz, float craterRadius, float height,
                                              float trackFacingAng, float startAng, float startElev, float endElev,
                                              float driftRad, float widthMetres, int coneSeed, int streamSeed)
        {
            const int steps = 12;
            float ph = SceneryNoise.Hash(streamSeed, 3, 11) * 6.28f;
            var leftToe = new Vector3[steps + 1];
            var leftTop = new Vector3[steps + 1];
            var rgtTop  = new Vector3[steps + 1];
            var rgtToe  = new Vector3[steps + 1];

            for (int i = 0; i <= steps; i++)
            {
                float u = i / (float)steps;
                float elevT = Mathf.Lerp(startElev, endElev, u);
                float ang = startAng + driftRad * u + Mathf.Sin(u * 4.5f + ph) * 0.07f * u;
                float unusedRf;
                Vector3 surfP = SampleRealVolcanoMountain(baseCenter, baseRx, baseRz, craterRadius, height,
                    ang, elevT, trackFacingAng, coneSeed, out unusedRf);

                Vector3 outXZ = new Vector3(surfP.x - baseCenter.x, 0f, surfP.z - baseCenter.z);
                if (outXZ.sqrMagnitude < 1f) outXZ = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                outXZ.Normalize();
                Vector3 proudN = (outXZ * 0.84f + Vector3.up * 0.54f).normalized;
                Vector3 tang = Vector3.Cross(Vector3.up, outXZ).normalized;

                float spread = Mathf.Lerp(0.55f, 1.25f, u) * (0.85f + 0.30f * SceneryNoise.Hash(i, streamSeed, 17));
                float hw = widthMetres * 0.5f * spread;
                float thick = (2.8f + 2.4f * SceneryNoise.Hash(i, streamSeed, 23)) * Mathf.Sin(Mathf.Clamp01(u * 0.92f + 0.06f) * Mathf.PI);

                leftToe[i] = surfP - tang * (hw * 1.18f) - proudN * 1.2f;
                leftTop[i] = surfP - tang * (hw * 0.78f) + proudN * thick;
                rgtTop[i]  = surfP + tang * (hw * 0.78f) + proudN * (thick * (0.88f + 0.24f * SceneryNoise.Hash(i, streamSeed, 29)));
                rgtToe[i]  = surfP + tang * (hw * 1.18f) - proudN * 1.2f;
            }

            Color leveeDark = new Color(0.09f, 0.085f, 0.085f, 1f);
            Color streamRough = new Color(0.155f, 0.140f, 0.132f, 1f);
            Color streamHi = new Color(0.225f, 0.200f, 0.185f, 1f);

            for (int i = 0; i < steps; i++)
            {
                Vector3 outRef = ((leftTop[i] + rgtTop[i]) * 0.5f - baseCenter);
                outRef.y = Mathf.Max(0.4f, outRef.y * 0.1f);
                SetSurf(rockB, RealLook.BurntGround, 0.24f, false, 0.32f);
                EmitVeinQuad(rockB, leftToe[i], leftToe[i + 1], leftTop[i + 1], leftTop[i], outRef, leveeDark, leveeDark, streamRough, streamRough);
                EmitVeinQuad(rockB, rgtTop[i], rgtTop[i + 1], rgtToe[i + 1], rgtToe[i], outRef, streamRough, streamRough, leveeDark, leveeDark);

                // Rough terraced top surface of the cooled lava flow!
                SetSurf(rockB, (i & 1) == 0 ? RealLook.Rubble : RealLook.Rock, 0.26f, false, 0.16f);
                Color cA = (i & 1) == 0 ? streamRough : streamHi;
                Color cB = (i & 1) == 0 ? streamHi : streamRough;
                EmitVeinQuad(rockB, leftTop[i], leftTop[i + 1], rgtTop[i + 1], rgtTop[i], outRef, cA, cB, cB, cA);
            }
        }

        static void EmitMountainCrustedLavaBand(SceneryMeshBuilder rockB, SceneryMeshBuilder glowB,
                                                Vector3 baseCenter, float baseRx, float baseRz, float craterRadius, float height,
                                                float trackFacingAng, float startAng, float startElev, float endElev,
                                                float driftRad, float meanderAmp, float bandWidth, int steps,
                                                int coneSeed, int flowSeed, float forkElev, out float forkAngOut)
        {
            float ph1 = SceneryNoise.Hash(flowSeed, 3, 11) * 6.28f;
            float freq1 = 3.8f + 1.6f * SceneryNoise.Hash(flowSeed, 13, 29);

            forkAngOut = startAng;
            float bestForkDiff = float.MaxValue;

            var cPts    = new Vector3[steps + 1];
            var pNorms  = new Vector3[steps + 1];
            var tangs   = new Vector3[steps + 1];
            var halfWs  = new float[steps + 1];

            // 4-column ribbon across the flowing lava band: outerL -> coreL -> coreR -> outerR!
            var gOL = new Vector3[steps + 1];
            var gCL = new Vector3[steps + 1];
            var gCR = new Vector3[steps + 1];
            var gOR = new Vector3[steps + 1];

            for (int i = 0; i <= steps; i++)
            {
                float u = i / (float)steps;
                float elevT = Mathf.Lerp(startElev, endElev, u);
                float envM = SceneryNoise.SmoothStep(0.0f, 0.18f, u);
                float ang = startAng + driftRad * u + Mathf.Sin(u * freq1 + ph1) * meanderAmp * envM;

                if (forkElev > 0f)
                {
                    float diff = Mathf.Abs(elevT - forkElev);
                    if (diff < bestForkDiff) { bestForkDiff = diff; forkAngOut = ang; }
                }

                float unusedRf;
                Vector3 surfP = SampleRealVolcanoMountain(baseCenter, baseRx, baseRz, craterRadius, height,
                    ang, elevT, trackFacingAng, coneSeed, out unusedRf);

                Vector3 outXZ = new Vector3(surfP.x - baseCenter.x, 0f, surfP.z - baseCenter.z);
                if (outXZ.sqrMagnitude < 1f) outXZ = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                outXZ.Normalize();
                Vector3 proudN = (outXZ * 0.86f + Vector3.up * 0.51f).normalized;
                Vector3 tang = Vector3.Cross(Vector3.up, outXZ).normalized;

                // Gentle broad swelling river band tapering smoothly at lower cooling toe.
                float swell = 0.82f + 0.34f * Mathf.Sin(u * 7.5f + ph1);
                float toeTaper = SceneryNoise.SmoothStep(1.0f, 0.78f, u);
                float hw = bandWidth * 0.5f * swell * Mathf.Max(0.22f, toeTaper);

                Vector3 cp = surfP + proudN * 3.0f;
                cPts[i]   = cp;
                pNorms[i] = proudN;
                tangs[i]  = tang;
                halfWs[i] = hw;

                gOL[i] = cp - tang * hw;
                gCL[i] = cp - tang * (hw * 0.36f) + proudN * 0.25f;
                gCR[i] = cp + tang * (hw * 0.36f) + proudN * 0.25f;
                gOR[i] = cp + tang * hw;
            }

            // 1. Emit wide glowing lava band (bright molten yellow-orange center fading to dark red-ember at edges & toe!).
            SetSurf(glowB, RealLook.CrackedEarth, 0f, false, 0f);
            for (int i = 0; i < steps; i++)
            {
                float u0 = i / (float)steps;
                float u1 = (i + 1) / (float)steps;
                float cool0 = 1f - u0 * 0.42f;
                float cool1 = 1f - u1 * 0.42f;
                Color core0 = Color.Lerp(RealLavaFlowMid, RealLavaCore, cool0);
                Color core1 = Color.Lerp(RealLavaFlowMid, RealLavaCore, cool1);
                Color edge0 = Color.Lerp(RealLavaEdgeCool, RealLavaFlowMid, cool0 * 0.45f);
                Color edge1 = Color.Lerp(RealLavaEdgeCool, RealLavaFlowMid, cool1 * 0.45f);

                Vector3 expN = pNorms[i];
                EmitVeinQuad(glowB, gOL[i], gOL[i + 1], gCL[i + 1], gCL[i], expN, edge0, edge1, core1, core0);
                EmitVeinQuad(glowB, gCL[i], gCL[i + 1], gCR[i + 1], gCR[i], expN, core0, core1, core1, core0);
                EmitVeinQuad(glowB, gCR[i], gCR[i + 1], gOR[i + 1], gOR[i], expN, core0, core1, edge1, edge0);

                // Raised dark cooled basalt bank levees hugging both edges of the glowing flow!
                SetSurf(rockB, RealLook.Rock, 0.16f, false, 0.24f);
                Vector3 lOuter0 = gOL[i] - tangs[i] * 3.2f - pNorms[i] * 1.4f;
                Vector3 lOuter1 = gOL[i + 1] - tangs[i + 1] * 3.2f - pNorms[i + 1] * 1.4f;
                Vector3 lCrest0 = gOL[i] + tangs[i] * (halfWs[i] * 0.22f) + pNorms[i] * 1.1f;
                Vector3 lCrest1 = gOL[i + 1] + tangs[i + 1] * (halfWs[i + 1] * 0.22f) + pNorms[i + 1] * 1.1f;
                EmitVeinQuad(rockB, lOuter0, lOuter1, lCrest1, lCrest0, expN, RealBasaltBlack, RealBasaltBlack, RealLavaBounceDim, RealLavaBounceDim);

                Vector3 rOuter0 = gOR[i] + tangs[i] * 3.2f - pNorms[i] * 1.4f;
                Vector3 rOuter1 = gOR[i + 1] + tangs[i + 1] * 3.2f - pNorms[i + 1] * 1.4f;
                Vector3 rCrest0 = gOR[i] - tangs[i] * (halfWs[i] * 0.22f) + pNorms[i] * 1.1f;
                Vector3 rCrest1 = gOR[i + 1] - tangs[i + 1] * (halfWs[i + 1] * 0.22f) + pNorms[i + 1] * 1.1f;
                EmitVeinQuad(rockB, rCrest0, rCrest1, rOuter1, rOuter0, expN, RealLavaBounceDim, RealLavaBounceDim, RealBasaltBlack, RealBasaltBlack);

                // 2. Dark fractured basalt crust plates floating right across the glowing lava river band!
                if (i >= 1 && i < steps - 1)
                {
                    Vector3 segMid = (cPts[i] + cPts[i + 1]) * 0.5f;
                    Vector3 flowDir = (cPts[i + 1] - cPts[i]).normalized;
                    float segLen = Vector3.Distance(cPts[i], cPts[i + 1]);
                    float hwMid = (halfWs[i] + halfWs[i + 1]) * 0.5f;

                    // Alternating broad crust rafts on left/right + occasional mid-channel island plate so molten river braids!
                    int platesHere = (i % 2 == 0) ? 2 : 1;
                    for (int p = 0; p < platesHere; p++)
                    {
                        float latFrac = platesHere == 2
                            ? (p == 0 ? -0.44f : 0.44f) + (SceneryNoise.Hash(i * 7 + p, flowSeed, 31) - 0.5f) * 0.16f
                            : (SceneryNoise.Hash(i, flowSeed, 37) - 0.5f) * 0.52f;
                        float pW = hwMid * (platesHere == 2 ? 0.42f : 0.50f) * (0.82f + 0.34f * SceneryNoise.Hash(i * 5 + p, flowSeed, 41));
                        float pL = segLen * (0.42f + 0.22f * SceneryNoise.Hash(i * 5 + p, flowSeed, 43));

                        Vector3 pc = segMid + tangs[i] * (latFrac * hwMid) + expN * 0.95f;
                        AddMountainCrustRaft(rockB, pc, tangs[i], flowDir, expN, pW, pL, flowSeed + i * 29 + p * 17);
                    }
                }
            }
        }

        static void AddMountainCrustRaft(SceneryMeshBuilder b, Vector3 center, Vector3 across, Vector3 along,
                                         Vector3 normal, float halfW, float halfL, int seed)
        {
            const int sides = 5;
            var rim = new Vector3[sides];
            for (int s = 0; s < sides; s++)
            {
                float a = (s / (float)sides) * (Mathf.PI * 2f) + seed * 0.41f;
                float j = 0.74f + 0.44f * SceneryNoise.Hash(s, seed, 7);
                rim[s] = center + across * (Mathf.Cos(a) * halfW * j) + along * (Mathf.Sin(a) * halfL * j);
            }
            Vector3 apex = center + normal * 0.75f;
            SetSurf(b, (seed & 1) == 0 ? RealLook.BurntGround : RealLook.Rock, 0.18f, false, 0.20f);
            for (int s = 0; s < sides; s++)
            {
                int n = (s + 1) % sides;
                Vector3 triN = Vector3.Cross(rim[n] - apex, rim[s] - apex);
                Color rimC = Color.Lerp(RealBasaltDark, RealLavaBounceDim, 0.30f);
                if (Vector3.Dot(triN, normal) >= 0f)
                    b.AddFlatTriangle(apex, rim[n], rim[s], RealBasaltBlack, rimC, rimC);
                else
                    b.AddFlatTriangle(apex, rim[s], rim[n], RealBasaltBlack, rimC, rimC);
            }
        }
    }
}
