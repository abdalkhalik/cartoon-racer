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
            Mesh mesh;
            if (Cache.TryGetValue(key, out mesh) && mesh != null)
                return mesh;

            mesh = builder();
            if (mesh != null)
            {
                mesh.name = "GlacierVolcano_" + key;
                Cache[key] = mesh;
            }
            return mesh;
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
        public static Mesh AlpineChimneySmoke(int variant) => GetOrCreate("AlpineChimneySmoke_" + Mod(variant, 3), () => BuildAlpineChimneySmoke(Mod(variant, 3)));
        public static Mesh IceCrystalCluster(int variant)=> GetOrCreate("IceCrystal_" + Mod(variant, 3), () => BuildIceCrystalCluster(Mod(variant, 3)));
        public static Mesh SkiFenceBay(int variant)      => GetOrCreate("SkiFenceBay_" + Mod(variant, 3), () => BuildSkiFenceBay(Mod(variant, 3)));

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
        public static Mesh BasaltColumnFar(int variant)     => GetOrCreate("BasaltFar_" + Mod(variant, 3), () => BuildBasaltColumnCluster(Mod(variant, 3), far: true));
        public static Mesh BasaltSpireRock(int variant)     => GetOrCreate("BasaltRock_" + Mod(variant, 4), () => BuildBasaltSpireRock(Mod(variant, 4)));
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

                EmitCrackSegment(b, prevPt, nextPt, faceNormal, w0, w1);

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
                    EmitCrackSegment(b, bPrev, bNext, faceNormal, w0, w1);

                    bCurU = bNextU;
                    bCurV = bNextV;
                    bPrev = bNext;
                }
            }
        }

        static void EmitCrackSegment(SceneryMeshBuilder b, Vector3 a, Vector3 c, Vector3 faceNormal, float wA, float wC)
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
                b.AddFlatQuad(v0, v1, v2, v3, Color.white, Color.white, Color.white, Color.white);
            else
                b.AddFlatQuad(v0, v3, v2, v1, Color.white, Color.white, Color.white, Color.white);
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
    }
}
