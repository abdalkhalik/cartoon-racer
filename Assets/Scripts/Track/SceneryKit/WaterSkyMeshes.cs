using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    public struct WaterFoamSpot
    {
        public Vector2 Pos;
        public float FoamRadius;
        public float ShallowRadius;

        public WaterFoamSpot(float x, float z, float foamRadius, float shallowRadius)
        {
            Pos = new Vector2(x, z);
            FoamRadius = foamRadius;
            ShallowRadius = shallowRadius;
        }
    }

    /// <summary>
    /// Cached procedural vertex-coloured meshes for the four water levels (Candy Bay, Choco Rapids,
    /// Sugar Sprint, Thunder Bay) and two sky levels (Sky Meadow, Sky Factory).
    /// All scenery props share the single SceneryLit material (plus Glow for lights/gates/thrusters
    /// and CartoonRacer/Water for water surfaces). Strictly zero text, letters, numbers, flags or
    /// religious symbols. Never touches <see cref="UnityEngine.Random"/>.
    /// </summary>
    public static class WaterSkyMeshes
    {
        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Cache.Clear();
        }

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
                mesh.name = "WaterSky_" + cacheKey;
                Cache[cacheKey] = mesh;
            }
            return mesh;
        }

        static int Mod(int v, int m) => ((v % m) + m) % m;

        // =====================================================================================
        //  REAL-LOOK SHARED GEOMETRY HELPERS (used only when SceneryMeshBuilder.BakeSurfaces)
        // =====================================================================================

        internal static void SetSurf(SceneryMeshBuilder b, int surface, float tint = 0.55f, bool turn = false, float shade = 0f)
        {
            b.Surface = surface;
            b.SurfaceTint = tint;
            b.SurfaceTurn = turn;
            b.SurfaceShade = shade;
        }

        /// <summary>
        /// Wrapped-UV cylinder/frustum with optional subtle dent/organic irregularity so metal buoys,
        /// timber pilings, masts and lighthouse drums never read as sterile toy primitives.
        /// </summary>
        internal static void AddWrappedCylinder(SceneryMeshBuilder b, Vector3 bot, Vector3 top,
                                                float rBot, float rTop, int segs,
                                                Color cBot, Color cTop,
                                                bool capTop = true, bool capBot = false,
                                                float dentAmp = 0f, int dentSeed = 0)
        {
            Vector3 axis = top - bot;
            float len = axis.magnitude;
            if (len < 1e-4f || segs < 3) return;
            Vector3 dir = axis / len;
            Vector3 refV = Mathf.Abs(dir.y) < 0.92f ? Vector3.up : Vector3.right;
            Vector3 tx = Vector3.Cross(refV, dir).normalized;
            Vector3 tz = Vector3.Cross(dir, tx).normalized;

            float circ = Mathf.PI * (rBot + rTop);
            var pB = new Vector3[segs];
            var pT = new Vector3[segs];
            var nR = new Vector3[segs];

            for (int i = 0; i < segs; i++)
            {
                float a = (i / (float)segs) * (Mathf.PI * 2f);
                Vector3 rad = tx * Mathf.Cos(a) + tz * Mathf.Sin(a);
                float dB = dentAmp > 0f ? (1f + (SceneryNoise.Hash(i, dentSeed, 3) - 0.5f) * 2f * dentAmp) : 1f;
                float dT = dentAmp > 0f ? (1f + (SceneryNoise.Hash(i, dentSeed, 11) - 0.5f) * 2f * dentAmp) : 1f;
                pB[i] = bot + rad * (rBot * dB);
                pT[i] = top + rad * (rTop * dT);
                nR[i] = rad;
            }

            for (int i = 0; i < segs; i++)
            {
                int iNext = (i + 1) % segs;
                float u0 = (i / (float)segs) * circ;
                float u1 = ((i + 1) / (float)segs) * circ;
                // Winding verified outward: Cross(pT[i]-pB[i] (+axis), pT[iNext]-pB[i] (+axis+tangent)) = +radial
                // Wait: Cross(dir, tz) = -tx -> so (pB[i], pB[iNext], pT[iNext], pT[i]) has Cross(tangent, axis) = +radial!
                // Let's verify at i=0: rad=tx, next=tz -> (pB[1]-pB[0]) = +tz, (pT[0]-pB[0]) = +dir. Cross(+tz, +dir) = +tx OUTWARD!
                b.AddSmoothQuadWithUV(
                    pB[i], pB[iNext], pT[iNext], pT[i],
                    nR[i], nR[iNext], nR[iNext], nR[i],
                    cBot, cBot, cTop, cTop,
                    new Vector2(u0, 0f), new Vector2(u1, 0f), new Vector2(u1, len), new Vector2(u0, len));
            }

            if (capTop)
            {
                for (int i = 0; i < segs; i++)
                {
                    int iNext = (i + 1) % segs;
                    b.AddFlatTriangle(top, pT[i], pT[iNext], cTop, cTop, cTop);
                }
            }
            if (capBot)
            {
                for (int i = 0; i < segs; i++)
                {
                    int iNext = (i + 1) % segs;
                    b.AddFlatTriangle(bot, pB[iNext], pB[i], cBot, cBot, cBot);
                }
            }
        }

        /// <summary>Curved wrapped-UV bark or pipe limb along a polyline of control points.</summary>
        internal static void AddWrappedLimb(SceneryMeshBuilder b, Vector3[] pts, float[] rads, int segs,
                                            Color cBot, Color cTop, int seed, float knotAmp = 0.08f, bool capTip = false)
        {
            if (pts == null || pts.Length < 2 || segs < 3) return;
            int rings = pts.Length;
            var ringPts = new Vector3[rings][];
            var ringNorms = new Vector3[rings][];
            var vCoord = new float[rings];

            Vector3 prevRight = Vector3.right;
            for (int r = 0; r < rings; r++)
            {
                Vector3 tang = r == 0 ? (pts[1] - pts[0])
                    : (r == rings - 1 ? (pts[r] - pts[r - 1]) : (pts[r + 1] - pts[r - 1]));
                if (tang.sqrMagnitude < 1e-6f) tang = Vector3.up;
                tang.Normalize();

                Vector3 right = prevRight - tang * Vector3.Dot(prevRight, tang);
                if (right.sqrMagnitude < 1e-4f)
                    right = Vector3.Cross(Mathf.Abs(tang.y) < 0.9f ? Vector3.up : Vector3.forward, tang);
                right.Normalize();
                Vector3 fwd = Vector3.Cross(tang, right).normalized;
                prevRight = right;

                if (r > 0) vCoord[r] = vCoord[r - 1] + Vector3.Distance(pts[r - 1], pts[r]);

                ringPts[r] = new Vector3[segs];
                ringNorms[r] = new Vector3[segs];
                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f);
                    Vector3 radDir = right * Mathf.Cos(a) + fwd * Mathf.Sin(a);
                    float knot = 1f + (SceneryNoise.Hash(r * 13 + j, seed, 19) - 0.5f) * 2f * knotAmp;
                    ringPts[r][j] = pts[r] + radDir * (rads[r] * knot);
                    ringNorms[r][j] = radDir;
                }
            }

            for (int r = 0; r < rings - 1; r++)
            {
                float t0 = r / (float)(rings - 1);
                float t1 = (r + 1) / (float)(rings - 1);
                Color col0 = Color.Lerp(cBot, cTop, t0);
                Color col1 = Color.Lerp(cBot, cTop, t1);
                float circ = Mathf.PI * (rads[r] + rads[r + 1]);
                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    float u0 = (j / (float)segs) * circ;
                    float u1 = ((j + 1) / (float)segs) * circ;
                    // Verify at j=0: ringPts[r][0]=right, ringPts[r][1]=fwd -> (p1-p0)=fwd, (pTop-p0)=tang.
                    // Cross(fwd, tang) = +right OUTWARD!
                    b.AddSmoothQuadWithUV(
                        ringPts[r][j], ringPts[r][jNext], ringPts[r + 1][jNext], ringPts[r + 1][j],
                        ringNorms[r][j], ringNorms[r][jNext], ringNorms[r + 1][jNext], ringNorms[r + 1][j],
                        col0, col0, col1, col1,
                        new Vector2(u0, vCoord[r]), new Vector2(u1, vCoord[r]),
                        new Vector2(u1, vCoord[r + 1]), new Vector2(u0, vCoord[r + 1]));
                }
            }

            if (capTip)
            {
                int last = rings - 1;
                Vector3 tip = pts[last];
                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    b.AddFlatTriangle(tip, ringPts[last][j], ringPts[last][jNext], cTop, cTop, cTop);
                }
            }
        }

        /// <summary>Multi-segment sagging catenary rope or cable between two anchor points.</summary>
        internal static void AddCatenaryRope(SceneryMeshBuilder b, Vector3 a, Vector3 c,
                                             float sag, float radius, int segs, Color cDark, Color cLight)
        {
            Vector3 prev = a;
            for (int i = 1; i <= segs; i++)
            {
                float t = i / (float)segs;
                Vector3 next = Vector3.Lerp(a, c, t);
                next.y -= 4f * t * (1f - t) * sag;
                GreenWorldMeshes.AddOrientedBeam(b, prev, next, radius, radius, cDark, cLight, Vector3.up);
                prev = next;
            }
        }

        /// <summary>Individual planked deck boards with real gaps, varied overhangs and board-to-board colour variation.</summary>
        internal static void AddPlankDeck(SceneryMeshBuilder b, float x0, float x1, float yTop, float z0, float z1,
                                          bool boardsAlongX, float boardPitch, float gap, float thickness,
                                          Color sideCol, Color boardA, Color boardB, int seed, float endVar = 0.08f)
        {
            float span = boardsAlongX ? (z1 - z0) : (x1 - x0);
            int count = Mathf.Max(1, Mathf.RoundToInt(span / boardPitch));
            float step = span / count;
            float w = Mathf.Max(0.06f, step - gap);

            for (int i = 0; i < count; i++)
            {
                float h0 = SceneryNoise.Hash(i, seed, 5);
                float h1 = SceneryNoise.Hash(i, seed, 13);
                float h2 = SceneryNoise.Hash(i, seed, 29);
                float yJit = (h0 - 0.5f) * 0.018f;
                float trim0 = (h1 - 0.5f) * endVar;
                float trim1 = (h2 - 0.5f) * endVar;
                Color topC = Color.Lerp(boardA, boardB, h0);
                Color sideC = Palette.Darker(Color.Lerp(sideCol, topC, 0.35f), 0.16f);

                if (boardsAlongX)
                {
                    float bz0 = z0 + i * step + gap * 0.5f;
                    float bz1 = bz0 + w;
                    GreenWorldMeshes.AddAxisBox(b, x0 + trim0, x1 + trim1, yTop - thickness + yJit, yTop + yJit, bz0, bz1,
                        sideC, topC, Palette.Lighter(topC, 0.05f), includeBottom: true);
                }
                else
                {
                    float bx0 = x0 + i * step + gap * 0.5f;
                    float bx1 = bx0 + w;
                    GreenWorldMeshes.AddAxisBox(b, bx0, bx1, yTop - thickness + yJit, yTop + yJit, z0 + trim0, z1 + trim1,
                        sideC, topC, Palette.Lighter(topC, 0.05f), includeBottom: true);
                }
            }
        }

        /// <summary>Recessed framed window with outer timber/stone frame, sill, mullion and dark glass pane.</summary>
        static void AddFramedWindow(SceneryMeshBuilder b, Vector3 center, Vector3 right, Vector3 up, Vector3 outward,
                                    float width, float height, Color frameCol, Color glassCol, Color sillCol,
                                    int frameSurf, int sillSurf, float frameTint = 0.45f)
        {
            float hw = width * 0.5f;
            float hh = height * 0.5f;
            float bar = Mathf.Min(width, height) * 0.11f;
            float depth = 0.09f;

            // Shadowed window recess + glass pane.
            SetSurf(b, RealLook.None, 0f, false, 0.18f);
            Vector3 gBL = center - right * (hw - bar) - up * (hh - bar) + outward * 0.015f;
            Vector3 gBR = center + right * (hw - bar) - up * (hh - bar) + outward * 0.015f;
            Vector3 gTR = center + right * (hw - bar) + up * (hh - bar) + outward * 0.015f;
            Vector3 gTL = center - right * (hw - bar) + up * (hh - bar) + outward * 0.015f;
            Color gTop = Palette.Lighter(glassCol, 0.14f);
            Color gBot = Palette.Darker(glassCol, 0.16f);
            // Cross(gTR - gBL, gBR - gBL) = Cross(+R+U, +R) = -outward -> use (gBL, gTL, gTR, gBR) so Cross(+U, +R) = +outward? Wait:
            // Check right-handed: right=+X, up=+Y -> Cross(+Y, +X) = -Z. We want Cross(b-a, c-a) along +outward!
            Vector3 testN = Vector3.Cross(gTL - gBL, gTR - gBL);
            if (Vector3.Dot(testN, outward) >= 0f)
                b.AddFlatQuad(gBL, gTL, gTR, gBR, gBot, gTop, gTop, gBot);
            else
                b.AddFlatQuad(gBL, gBR, gTR, gTL, gBot, gBot, gTop, gTop);

            // Projecting frame bars + centre mullion cross.
            SetSurf(b, frameSurf, frameTint, false, 0.08f);
            Color fDk = Palette.Darker(frameCol, 0.22f);
            Vector3 fOff = outward * (depth * 0.55f);
            GreenWorldMeshes.AddOrientedBeam(b, center - right * hw + up * (hh - bar * 0.45f) + fOff, center + right * hw + up * (hh - bar * 0.45f) + fOff, bar * 0.55f, depth * 0.55f, fDk, frameCol, outward);
            GreenWorldMeshes.AddOrientedBeam(b, center - right * (hw - bar * 0.45f) - up * hh + fOff, center - right * (hw - bar * 0.45f) + up * hh + fOff, bar * 0.55f, depth * 0.55f, fDk, frameCol, outward);
            GreenWorldMeshes.AddOrientedBeam(b, center + right * (hw - bar * 0.45f) - up * hh + fOff, center + right * (hw - bar * 0.45f) + up * hh + fOff, bar * 0.55f, depth * 0.55f, fDk, frameCol, outward);
            // Mullion crossbars.
            GreenWorldMeshes.AddOrientedBeam(b, center - up * (hh - bar) + outward * 0.035f, center + up * (hh - bar) + outward * 0.035f, bar * 0.28f, 0.03f, fDk, frameCol, outward);
            GreenWorldMeshes.AddOrientedBeam(b, center - right * (hw - bar) + outward * 0.035f, center + right * (hw - bar) + outward * 0.035f, bar * 0.28f, 0.03f, fDk, frameCol, outward);

            // Projecting stone/wood sill.
            SetSurf(b, sillSurf, 0.55f, false, 0.14f);
            GreenWorldMeshes.AddOrientedBeam(b,
                center - right * (hw + bar * 0.6f) - up * (hh + bar * 0.35f) + outward * (depth * 0.85f),
                center + right * (hw + bar * 0.6f) - up * (hh + bar * 0.35f) + outward * (depth * 0.85f),
                bar * 0.72f, depth * 0.90f, Palette.Darker(sillCol, 0.22f), sillCol, outward);
        }

        /// <summary>Small bolt heads spaced evenly around a vertical-axis circular flange.</summary>
        internal static void AddBoltRing(SceneryMeshBuilder b, Vector3 center, float ringRad, int count, float boltR, Color col)
        {
            Color dk = Palette.Darker(col, 0.25f);
            for (int i = 0; i < count; i++)
            {
                float a = (i / (float)count) * (Mathf.PI * 2f);
                float bx = center.x + Mathf.Cos(a) * ringRad;
                float bz = center.z + Mathf.Sin(a) * ringRad;
                GreenWorldMeshes.AddAxisBox(b, bx - boltR, bx + boltR, center.y - boltR * 0.6f, center.y + boltR * 0.9f,
                    bz - boltR, bz + boltR, dk, col, Palette.Lighter(col, 0.10f));
            }
        }

        /// <summary>Irregular angular fractured rock outcrop with chipped edges and dark wet tidal foot.</summary>
        static void AddFracturedRock(SceneryMeshBuilder b, Vector3 center, Vector3 radii, int seed,
                                     int rockSurf, float surfTint, Color wetCol, Color midCol, Color topCol,
                                     float wetBandY = 0.35f)
        {
            const int segs = 9;
            float[] yFrac  = { -0.95f, -0.35f, 0.15f, 0.62f, 0.95f };
            float[] rScale = {  1.15f,  1.06f, 0.95f, 0.72f, 0.38f };
            int rings = yFrac.Length;
            int strips = rings - 1;
            var ringVerts = new Vector3[rings * segs];
            var botCols = new Color[strips * segs];
            var topCols = new Color[strips * segs];

            for (int r = 0; r < rings; r++)
            {
                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f) + seed * 0.17f;
                    // Sharp angular rock fracture facets via asymmetric harmonics + hash.
                    float ang = 0.78f + 0.24f * Mathf.Abs(Mathf.Sin(a * 2.5f + seed)) + 0.26f * SceneryNoise.Hash(j * 11 + r * 7, seed, 19);
                    float yJ = (SceneryNoise.Hash(j * 5 + r * 17, seed, 31) - 0.5f) * radii.y * 0.22f;
                    ringVerts[r * segs + j] = center + new Vector3(
                        Mathf.Cos(a) * radii.x * rScale[r] * ang,
                        yFrac[r] * radii.y + yJ,
                        Mathf.Sin(a) * radii.z * rScale[r] * ang);
                }
            }

            // Emit lower wet tidal rock band with higher SurfaceShade, then upper dry rock strata.
            for (int s = 0; s < strips; s++)
            {
                bool isWet = (center.y + yFrac[s] * radii.y) < wetBandY;
                SetSurf(b, rockSurf, surfTint, false, isWet ? 0.46f : (s == 1 ? 0.20f : 0.06f));
                Color c0 = isWet ? wetCol : (s == 1 ? Color.Lerp(wetCol, midCol, 0.55f) : midCol);
                Color c1 = isWet ? Color.Lerp(wetCol, midCol, 0.35f) : (s >= 2 ? topCol : midCol);

                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    Vector3 a0 = ringVerts[s * segs + j];
                    Vector3 b0 = ringVerts[s * segs + jNext];
                    Vector3 a1 = ringVerts[(s + 1) * segs + j];
                    Vector3 b1 = ringVerts[(s + 1) * segs + jNext];
                    // Outward winding: Cross(b0-a0 (+ccw), a1-a0 (+up)) -> check at j=0 (+X), jNext (+Z): +Z x +Y = -X (INWARD!).
                    // So use (a0, a1, b1, b0): Cross(+Y, +Z) = +X OUTWARD!
                    b.AddFlatQuad(a0, a1, b1, b0, c0, c1, c1, c0);
                }
            }

            SetSurf(b, rockSurf, surfTint, false, 0.02f);
            Vector3 apex = center + new Vector3(
                (SceneryNoise.Hash(1, seed, 41) - 0.5f) * radii.x * 0.25f,
                radii.y * 1.04f,
                (SceneryNoise.Hash(2, seed, 43) - 0.5f) * radii.z * 0.25f);
            int last = (rings - 1) * segs;
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                b.AddFlatTriangle(apex, ringVerts[last + jNext], ringVerts[last + j], Palette.Lighter(topCol, 0.08f), topCol, topCol);
            }
        }

        // =====================================================================================
        //  REAL-ONLY PUBLIC ACCESSORS (called by WaterSkyDecorator only when BakeSurfaces is on)
        // =====================================================================================

        public static Mesh RealLighthouse() =>
            GetOrCreate("RealLighthouse", BuildRealLighthouse);

        public static Mesh HarbourPier(float length)
        {
            int rounded = Mathf.Clamp(Mathf.RoundToInt(length), 12, 42);
            return GetOrCreate("HarbourPier_" + rounded, () => BuildHarbourPierMesh(rounded));
        }

        public static Mesh CoastalRockGroyne(int variant) =>
            GetOrCreate("CoastalRockGroyne_" + Mod(variant, 3), () => BuildCoastalRockGroyne(Mod(variant, 3)));

        public static Mesh CoastalRockyPoint(int variant) =>
            GetOrCreate("CoastalRockyPoint_" + Mod(variant, 3), () => BuildCoastalRockyPoint(Mod(variant, 3)));

        public static Mesh HarbourDockClutter(int variant) =>
            GetOrCreate("HarbourDockClutter_" + Mod(variant, 3), () => BuildHarbourDockClutter(Mod(variant, 3)));

        public static Mesh CandyParasolSet(int variant) =>
            GetOrCreate("CandyParasolSet_" + Mod(variant, 3), () => BuildCandyParasolSet(Mod(variant, 3)));

        // =====================================================================================
        //  PUBLIC ACCESSORS — WATER PROPS & COASTAL LANDMARKS
        // =====================================================================================

        public static Mesh ChannelBuoyBody(int variant, bool candyStyle) =>
            GetOrCreate((candyStyle ? "CandyBuoy_" : "SeaBuoy_") + Mod(variant, 2), () => BuildChannelBuoyBody(Mod(variant, 2), candyStyle));

        public static Mesh ChannelBuoyLight() =>
            GetOrCreate("BuoyLight", BuildChannelBuoyLight);

        public static Mesh LollipopPalm(int variant) =>
            GetOrCreate("LollipopPalm_" + Mod(variant, 4), () => BuildLollipopPalm(Mod(variant, 4)));

        public static Mesh CandyBeachHut(int variant) =>
            GetOrCreate("CandyBeachHut_" + Mod(variant, 3), () => BuildCandyBeachHut(Mod(variant, 3)));

        public static Mesh WaferPier(float length)
        {
            int rounded = Mathf.Clamp(Mathf.RoundToInt(length), 12, 42);
            return GetOrCreate("WaferPier_" + rounded, () => BuildWaferPierMesh(rounded));
        }

        public static Mesh CandyIslet(int variant) =>
            GetOrCreate("CandyIslet_" + Mod(variant, 3), () => BuildIsletBase(Mod(variant, 3), candyStyle: true));

        public static Mesh TemperateIslet(int variant) =>
            GetOrCreate("TempIslet_" + Mod(variant, 3), () => BuildIsletBase(Mod(variant, 3), candyStyle: false));

        public static Mesh TemperateHeadlandCliff(int variant, bool far)
        {
            bool useFar = far || LightWorldHelper.IsLight;
            return GetOrCreate((useFar ? "TempHeadlandFar_" : "TempHeadland_") + Mod(variant, 4),
                () => BuildTemperateHeadlandCliff(Mod(variant, 4), useFar));
        }

        public static Mesh CoastalPine(int variant) =>
            LightWorldHelper.IsLight
                ? FoliageMeshes.ForestFarTree(true, variant)
                : GetOrCreate("CoastalPine_" + Mod(variant, 3), () => BuildCoastalPine(Mod(variant, 3)));

        public static Mesh MooredBoat(int variant) =>
            GetOrCreate("MooredBoat_" + Mod(variant, 3), () => BuildMooredBoat(Mod(variant, 3)));

        public static Mesh HarbourCottage(int variant) =>
            GetOrCreate("HarbourCottage_" + Mod(variant, 2), () => BuildHarbourCottage(Mod(variant, 2)));

        public static Mesh RainShaft(int variant) =>
            GetOrCreate("RainShaft_" + Mod(variant, 3), () => BuildRainShaft(Mod(variant, 3)));

        // =====================================================================================
        //  PUBLIC ACCESSORS — CLOUDS & SKY LEVEL LANDMARKS
        // =====================================================================================

        public static Mesh CumulusCloud(int variant, bool towering, bool moody)
        {
            int v = Mod(variant, 4);
            string tag = (towering ? "TowerCloud_" : "Cumulus_") + (moody ? "Moody_" : "Sun_") + v;
            return GetOrCreate(tag, () => BuildCumulusCloud(v, towering, moody, industrial: false));
        }

        public static Mesh IndustrialCumulusCloud(int variant, bool towering)
        {
            int v = Mod(variant, 4);
            string tag = (towering ? "TowerCloudInd_" : "CumulusInd_") + v;
            return GetOrCreate(tag, () => BuildCumulusCloud(v, towering, moody: false, industrial: true));
        }

        public static Mesh CloudBankPuff(int variant, bool moody, bool industrial = false)
        {
            int v = Mod(variant, 3);
            string styleTag = moody ? "Moody_" : (industrial ? "Ind_" : "Sun_");
            return GetOrCreate("CloudBankPuff_" + styleTag + v, () => BuildCloudBankPuff(v, moody, industrial));
        }

        public static Mesh CloudWisp(int variant, bool industrial = false)
        {
            int v = Mod(variant, 2);
            return GetOrCreate((industrial ? "CloudWispInd_" : "CloudWispSun_") + v, () => BuildCloudWisp(v, industrial));
        }

        public static Mesh SkyRingGateBody(float halfWidth, int variant, bool factoryStyle)
        {
            int hwKey = Mathf.RoundToInt(halfWidth * 10f);
            int v = Mod(variant, 2);
            return GetOrCreate((factoryStyle ? "SkyGateFact_" : "SkyGateMdw_") + hwKey + "_" + v,
                () => BuildSkyRingGate(halfWidth, v, factoryStyle, glowPass: false));
        }

        public static Mesh SkyRingGateGlow(float halfWidth, int variant, bool factoryStyle)
        {
            int hwKey = Mathf.RoundToInt(halfWidth * 10f);
            int v = Mod(variant, 2);
            return GetOrCreate((factoryStyle ? "SkyGateFactGlow_" : "SkyGateMdwGlow_") + hwKey + "_" + v,
                () => BuildSkyRingGate(halfWidth, v, factoryStyle, glowPass: true));
        }

        public static Mesh FloatingIsland(int variant, bool withWaterfall, bool factoryStyle)
        {
            int v = Mod(variant, 3);
            string tag = (factoryStyle ? "FloatIslFact_" : "FloatIslMdw_") + (withWaterfall ? "WF_" : "Dry_") + v;
            return GetOrCreate(tag, () => BuildFloatingIsland(v, withWaterfall, factoryStyle));
        }

        /// <summary>The stream and waterfall of a real floating island, in the island's own space.</summary>
        public static Mesh IslandFall(int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("IslandFall_" + v, () => BuildIslandFall(v));
        }

        public static Mesh HotAirBalloon(int variant) =>
            GetOrCreate("HotAirBalloon_" + Mod(variant, 4), () => BuildHotAirBalloon(Mod(variant, 4)));

        public static Mesh AirshipBody(int variant) =>
            GetOrCreate("AirshipBody_" + Mod(variant, 3), () => BuildAirship(Mod(variant, 3), glowPass: false));

        public static Mesh AirshipGlow(int variant) =>
            GetOrCreate("AirshipGlow_" + Mod(variant, 3), () => BuildAirship(Mod(variant, 3), glowPass: true));

        public static Mesh FloatingCargoPlatformBody(int variant) =>
            GetOrCreate("CargoPlatBody_" + Mod(variant, 3), () => BuildFloatingCargoPlatform(Mod(variant, 3), glowPass: false));

        public static Mesh FloatingCargoPlatformGlow(int variant) =>
            GetOrCreate("CargoPlatGlow_" + Mod(variant, 3), () => BuildFloatingCargoPlatform(Mod(variant, 3), glowPass: true));

        public static Mesh FloatingGantryBody(float halfWidth, int variant)
        {
            int hwKey = Mathf.RoundToInt(halfWidth * 10f);
            return GetOrCreate("FloatGantryBody_" + hwKey + "_" + Mod(variant, 2),
                () => BuildFloatingGantry(halfWidth, Mod(variant, 2), glowPass: false));
        }

        public static Mesh FloatingGantryGlow(float halfWidth, int variant)
        {
            int hwKey = Mathf.RoundToInt(halfWidth * 10f);
            return GetOrCreate("FloatGantryGlow_" + hwKey + "_" + Mod(variant, 2),
                () => BuildFloatingGantry(halfWidth, Mod(variant, 2), glowPass: true));
        }

        // =====================================================================================
        //  1. WATER SURFACE MESHES (CartoonRacer/Water: R=depth, G=foam, B=waveAmp, A=chocoAccent)
        // =====================================================================================

        public static float SampleWaterHeight(List<Vector3> centers, float halfWidth, float minY, float x, float z, out float minDist)
        {
            int n = centers.Count;
            float bestD2 = float.MaxValue;
            int bestIdx = 0;
            // Stride-2 coarse search then refine neighbours for fast deterministic evaluation.
            for (int i = 0; i < n; i += 2)
            {
                float dx = x - centers[i].x;
                float dz = z - centers[i].z;
                float d2 = dx * dx + dz * dz;
                if (d2 < bestD2) { bestD2 = d2; bestIdx = i; }
            }
            for (int off = -2; off <= 2; off++)
            {
                int idx = ((bestIdx + off) % n + n) % n;
                float dx = x - centers[idx].x;
                float dz = z - centers[idx].z;
                float d2 = dx * dx + dz * dz;
                if (d2 < bestD2) { bestD2 = d2; bestIdx = idx; }
            }

            minDist = Mathf.Sqrt(bestD2);
            float trackY = centers[bestIdx].y;
            float farSeaY = minY - 0.14f;
            float t = SceneryNoise.SmoothStep(halfWidth + 10f, halfWidth + 125f, minDist);
            return Mathf.Lerp(trackY, farSeaY, t);
        }

        /// <summary>
        /// Subdivided closed racing water channel spanning cleanly between the clamped left/right
        /// wall polylines with an extra outer skirt tucked under the shores.
        /// Encodes depth (R), channel-edge foam (G), wave mask (B) and chocolate mouth accent (A).
        /// </summary>
        public static Mesh BuildWaterChannelMesh(Vector3[] lineL, Vector3[] lineR,
                                                 List<Vector3> centers, List<Vector3> rights,
                                                 bool isChocoRapids, Vector3 chocoMouthPos, float chocoMouthRadius)
        {
            int n = centers.Count;
            // 11 cross-section columns: outer-left tuck, left foam edge, left shallow, mid-left,
            // deep-left, deep-center, deep-right, mid-right, right shallow, right foam edge, outer-right tuck.
            const int cols = 11;
            float[] uCol     = { -0.11f, 0.00f, 0.07f, 0.18f, 0.34f, 0.50f, 0.66f, 0.82f, 0.93f, 1.00f, 1.11f };
            float[] depthCol = {  0.00f, 0.04f, 0.24f, 0.62f, 0.92f, 1.00f, 0.92f, 0.62f, 0.24f, 0.04f, 0.00f };
            float[] foamCol  = {  1.00f, 0.92f, 0.42f, 0.00f, 0.00f, 0.00f, 0.00f, 0.00f, 0.42f, 0.92f, 1.00f };
            float[] waveCol  = {  0.22f, 0.45f, 0.78f, 0.96f, 1.00f, 1.00f, 1.00f, 0.96f, 0.78f, 0.45f, 0.22f };

            int vertCount = n * cols;
            var verts = new Vector3[vertCount];
            var norms = new Vector3[vertCount];
            var colors = new Color[vertCount];
            var uvs = new Vector2[vertCount];
            var tris = new int[n * (cols - 1) * 6];

            float distAlong = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector3 pL = lineL[i];
                Vector3 pR = lineR[i];
                Vector3 outL = BiomePlaceUtil.OutwardDir(pL, centers[i], rights[i], -1);
                Vector3 outR = BiomePlaceUtil.OutwardDir(pR, centers[i], rights[i],  1);
                float baseY = centers[i].y + 0.02f;

                for (int c = 0; c < cols; c++)
                {
                    Vector3 pos;
                    if (c == 0)
                        pos = pL + outL * 2.8f;
                    else if (c == cols - 1)
                        pos = pR + outR * 2.8f;
                    else
                        pos = Vector3.Lerp(pL, pR, uCol[c]);

                    pos.y = (c == 0 || c == cols - 1) ? (baseY - 0.04f) : baseY;

                    float foam = foamCol[c];
                    float accent = 0f;
                    if (isChocoRapids && chocoMouthRadius > 1f)
                    {
                        float dMouth = Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(chocoMouthPos.x, chocoMouthPos.z));
                        if (dMouth < chocoMouthRadius * 1.4f)
                        {
                            float swirl = 1f - SceneryNoise.SmoothStep(chocoMouthRadius * 0.25f, chocoMouthRadius * 1.35f, dMouth);
                            accent = swirl * 0.85f;
                            foam = Mathf.Clamp01(foam + swirl * (1f - swirl) * 2.2f);
                        }
                    }

                    int vi = i * cols + c;
                    verts[vi] = pos;
                    norms[vi] = Vector3.up;
                    uvs[vi] = new Vector2(c / (float)(cols - 1), distAlong * 0.1f);
                    colors[vi] = new Color(depthCol[c], foam, waveCol[c], accent);
                }

                distAlong += Vector3.Distance(centers[i], centers[(i + 1) % n]);
            }

            int ti = 0;
            for (int i = 0; i < n; i++)
            {
                int iNext = (i + 1) % n;
                int r0 = i * cols;
                int r1 = iNext * cols;
                for (int c = 0; c < cols - 1; c++)
                {
                    int a = r0 + c;
                    int b = r0 + c + 1;
                    int c2 = r1 + c;
                    int d = r1 + c + 1;
                    // Upward +Y winding: cross(c2-a (+fwd), b-a (+right)) = +Y!
                    tris[ti++] = a; tris[ti++] = c2; tris[ti++] = b;
                    tris[ti++] = b; tris[ti++] = c2; tris[ti++] = d;
                }
            }

            var mesh = new Mesh { name = "WaterChannel" };
            mesh.indexFormat = vertCount > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.colors = colors;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Open sea mesh covering the bay around the track and extending 880 m to the horizon,
        /// smoothly matching local water elevation near shores and ducking cleanly below the racing
        /// channel so there is zero z-fighting and zero horizon void.
        /// </summary>
        public static Mesh BuildOpenSeaMesh(List<Vector3> centers, float halfWidth, Vector3 trackMin, Vector3 trackMax,
                                            List<WaterFoamSpot> foamSpots,
                                            bool isChocoRapids, Vector3 chocoMouthPos, float chocoMouthRadius)
        {
            Vector3 mid = (trackMin + trackMax) * 0.5f;
            float innerHalfX = (trackMax.x - trackMin.x) * 0.5f + 165f;
            float innerHalfZ = (trackMax.z - trackMin.z) * 0.5f + 165f;
            float outerHalfX = innerHalfX + 760f;
            float outerHalfZ = innerHalfZ + 760f;
            float minY = trackMin.y;

            const int innerSegs = 68;
            int ivPerSide = innerSegs + 1;
            int innerVertCount = ivPerSide * ivPerSide;

            // Outer ocean ring (4 sides x 4 rings) connecting inner grid perimeter smoothly to 925 m horizon!
            const int outerRings = 4;
            int perimCount = innerSegs * 4;
            int outerVertCount = perimCount * (outerRings + 1);
            int totalVerts = innerVertCount + outerVertCount;

            var verts = new Vector3[totalVerts];
            var norms = new Vector3[totalVerts];
            var colors = new Color[totalVerts];
            var uvs = new Vector2[totalVerts];

            int innerTriCount = innerSegs * innerSegs * 6;
            int outerTriCount = perimCount * outerRings * 6;
            var tris = new int[innerTriCount + outerTriCount];

            // ---- Inner high-resolution sea grid ----
            for (int iz = 0; iz < ivPerSide; iz++)
            {
                float vz = iz / (float)innerSegs;
                float z = Mathf.Lerp(mid.z - innerHalfZ, mid.z + innerHalfZ, vz);
                for (int ix = 0; ix < ivPerSide; ix++)
                {
                    float ux = ix / (float)innerSegs;
                    float x = Mathf.Lerp(mid.x - innerHalfX, mid.x + innerHalfX, ux);

                    float distTrack;
                    float waterY = SampleWaterHeight(centers, halfWidth, minY, x, z, out distTrack);

                    // Duck underneath the opaque racing channel so they never z-fight.
                    float duck = 1f - SceneryNoise.SmoothStep(halfWidth + 1.8f, halfWidth + 4.8f, distTrack);
                    float y = waterY - 0.04f - duck * 0.65f;

                    float depth = SceneryNoise.SmoothStep(halfWidth + 2.5f, halfWidth + 32f, distTrack);
                    float foam = 1f - SceneryNoise.SmoothStep(halfWidth + 1.5f, halfWidth + 7.5f, distTrack);
                    float waveMask = Mathf.Lerp(0.45f, 1.0f, depth);
                    float accent = 0f;

                    // Paint shallow turquoise halos and lapping foam rings around every islet, pier and cliff!
                    if (foamSpots != null)
                    {
                        for (int fi = 0; fi < foamSpots.Count; fi++)
                        {
                            WaterFoamSpot sp = foamSpots[fi];
                            float sdx = x - sp.Pos.x;
                            float sdz = z - sp.Pos.y;
                            float d2 = sdx * sdx + sdz * sdz;
                            float maxR = sp.ShallowRadius;
                            if (d2 >= maxR * maxR) continue;
                            float d = Mathf.Sqrt(d2);
                            float localDepth = SceneryNoise.SmoothStep(sp.FoamRadius * 0.72f, sp.ShallowRadius, d);
                            depth = Mathf.Min(depth, localDepth);
                            float localFoam = 1f - SceneryNoise.SmoothStep(sp.FoamRadius * 0.62f, sp.FoamRadius * 1.22f, d);
                            foam = Mathf.Max(foam, localFoam);
                        }
                    }

                    if (isChocoRapids && chocoMouthRadius > 1f)
                    {
                        float dMouth = Vector2.Distance(new Vector2(x, z), new Vector2(chocoMouthPos.x, chocoMouthPos.z));
                        if (dMouth < chocoMouthRadius * 1.5f)
                        {
                            float sw = 1f - SceneryNoise.SmoothStep(chocoMouthRadius * 0.25f, chocoMouthRadius * 1.45f, dMouth);
                            accent = sw * 0.90f;
                            foam = Mathf.Max(foam, sw * (1f - sw) * 2.1f);
                        }
                    }

                    int idx = iz * ivPerSide + ix;
                    verts[idx] = new Vector3(x, y, z);
                    norms[idx] = Vector3.up;
                    uvs[idx] = new Vector2(ux * 16f, vz * 16f);
                    colors[idx] = new Color(depth, foam, waveMask, accent);
                }
            }

            int ti = 0;
            for (int iz = 0; iz < innerSegs; iz++)
            {
                int r0 = iz * ivPerSide;
                int r1 = r0 + ivPerSide;
                for (int ix = 0; ix < innerSegs; ix++)
                {
                    int p00 = r0 + ix;
                    int p10 = p00 + 1;
                    int p01 = r1 + ix;
                    int p11 = p01 + 1;
                    // +Y upward winding: Cross(p01-p00 (+Z), p11-p00 (+X+Z)) = +Y!
                    tris[ti++] = p00; tris[ti++] = p01; tris[ti++] = p11;
                    tris[ti++] = p00; tris[ti++] = p11; tris[ti++] = p10;
                }
            }

            // ---- Outer horizon ocean skirt (clockwise perimeter around inner grid) ----
            // Perimeter order: bottom (+X), right (+Z), top (-X), left (-Z) so moving outward keeps +Y normal cleanly!
            var perimBase = new Vector3[perimCount];
            var perimDir = new Vector2[perimCount];
            int pk = 0;
            for (int ix = 0; ix < innerSegs; ix++)
            {
                Vector3 v = verts[ix];
                perimBase[pk] = v;
                perimDir[pk] = new Vector2((v.x - mid.x) / innerHalfX, (v.z - mid.z) / innerHalfZ);
                pk++;
            }
            for (int iz = 0; iz < innerSegs; iz++)
            {
                Vector3 v = verts[iz * ivPerSide + innerSegs];
                perimBase[pk] = v;
                perimDir[pk] = new Vector2((v.x - mid.x) / innerHalfX, (v.z - mid.z) / innerHalfZ);
                pk++;
            }
            for (int ix = innerSegs; ix > 0; ix--)
            {
                Vector3 v = verts[innerSegs * ivPerSide + ix];
                perimBase[pk] = v;
                perimDir[pk] = new Vector2((v.x - mid.x) / innerHalfX, (v.z - mid.z) / innerHalfZ);
                pk++;
            }
            for (int iz = innerSegs; iz > 0; iz--)
            {
                Vector3 v = verts[iz * ivPerSide];
                perimBase[pk] = v;
                perimDir[pk] = new Vector2((v.x - mid.x) / innerHalfX, (v.z - mid.z) / innerHalfZ);
                pk++;
            }

            float farSeaY = minY - 0.18f;
            float[] ringFracs = { 0f, 0.14f, 0.36f, 0.66f, 1.00f };
            for (int r = 0; r <= outerRings; r++)
            {
                float rf = ringFracs[r];
                for (int k = 0; k < perimCount; k++)
                {
                    int idx = innerVertCount + r * perimCount + k;
                    Vector3 bPt = perimBase[k];
                    float wx = Mathf.Lerp(bPt.x, mid.x + perimDir[k].x * outerHalfX, rf);
                    float wz = Mathf.Lerp(bPt.z, mid.z + perimDir[k].y * outerHalfZ, rf);
                    float wy = Mathf.Lerp(bPt.y, farSeaY, rf);
                    verts[idx] = new Vector3(wx, wy, wz);
                    norms[idx] = Vector3.up;
                    uvs[idx] = new Vector2(wx * 0.02f, wz * 0.02f);
                    colors[idx] = new Color(1.0f, 0.0f, Mathf.Lerp(1.0f, 0.35f, rf), 0f);
                }
            }

            for (int r = 0; r < outerRings; r++)
            {
                int row0 = innerVertCount + r * perimCount;
                int row1 = innerVertCount + (r + 1) * perimCount;
                for (int k = 0; k < perimCount; k++)
                {
                    int kNext = (k + 1) % perimCount;
                    int a = row0 + k;
                    int b = row0 + kNext;
                    int c = row1 + kNext;
                    int d = row1 + k;
                    // On bottom edge (z=-innerHalfZ), b-a = +X, d-a = -Z. Cross(+X, -Z) = +Y!
                    tris[ti++] = a; tris[ti++] = b; tris[ti++] = c;
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = d;
                }
            }

            var mesh = new Mesh { name = "OpenSea" };
            mesh.indexFormat = totalVerts > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.colors = colors;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        // =====================================================================================
        //  2. WATER PROPS (Banded Buoys, Lollipop Palms, Candy Huts, Wafer Piers, Cliffs, Boats)
        // =====================================================================================

        static Mesh BuildChannelBuoyBody(int variant, bool candyStyle)
        {
            var b = new SceneryMeshBuilder();
            Color stripeA = candyStyle
                ? (variant == 0 ? new Color(0.95f, 0.22f, 0.42f) : new Color(0.16f, 0.80f, 0.68f))
                : (variant == 0 ? new Color(0.88f, 0.20f, 0.16f) : new Color(0.94f, 0.56f, 0.12f));
            Color stripeADark = Palette.Darker(stripeA, 0.32f);
            Color stripeWht   = new Color(0.94f, 0.95f, 0.96f);
            Color whtShd      = new Color(0.74f, 0.78f, 0.82f);
            Color rimDark     = candyStyle ? new Color(0.32f, 0.16f, 0.08f) : new Color(0.20f, 0.24f, 0.28f);
            Color cageCol     = candyStyle ? new Color(0.96f, 0.88f, 0.68f) : new Color(0.34f, 0.38f, 0.42f);

            if (SceneryMeshBuilder.BakeSurfaces)
            {
                int seed = (candyStyle ? 88100 : 88500) + variant * 131;
                const int segsR = 10;
                if (candyStyle)
                {
                    Color chocBase = new Color(0.26f, 0.14f, 0.08f);
                    Color glazeA = stripeA;
                    Color glazeDark = Palette.Darker(stripeA, 0.26f);
                    Color icingCream = new Color(0.96f, 0.93f, 0.88f);
                    Color bronzeCol = new Color(0.62f, 0.42f, 0.24f);

                    // Dipped dark chocolate submerged skirt (wet foot shade).
                    SetSurf(b, RealLook.Chocolate, 0.62f, false, 0.42f);
                    AddWrappedCylinder(b, new Vector3(0f, -0.55f, 0f), new Vector3(0f, 0.24f, 0f), 0.78f, 0.87f, segsR, chocBase, Palette.Lighter(chocBase, 0.08f), true, false, 0.04f, seed + 1);
                    // Piped icing flotation collar.
                    SetSurf(b, RealLook.Icing, 0.52f, false, 0.12f);
                    AddWrappedCylinder(b, new Vector3(0f, 0.22f, 0f), new Vector3(0f, 0.46f, 0f), 0.94f, 0.89f, segsR, Palette.Darker(icingCream, 0.14f), icingCream, true, false, 0.03f, seed + 5);
                    // Glazed hard-candy & icing banded buoy drum.
                    SetSurf(b, RealLook.HardCandy, 0.38f, false, 0.08f);
                    AddWrappedCylinder(b, new Vector3(0f, 0.45f, 0f), new Vector3(0f, 1.02f, 0f), 0.73f, 0.60f, segsR, glazeDark, glazeA, false, false, 0.025f, seed + 9);
                    SetSurf(b, RealLook.Icing, 0.56f, false, 0.06f);
                    AddWrappedCylinder(b, new Vector3(0f, 1.02f, 0f), new Vector3(0f, 1.56f, 0f), 0.60f, 0.48f, segsR, Palette.Darker(icingCream, 0.15f), icingCream, false, false, 0.02f, seed + 13);
                    SetSurf(b, RealLook.HardCandy, 0.38f, false, 0.06f);
                    AddWrappedCylinder(b, new Vector3(0f, 1.56f, 0f), new Vector3(0f, 1.98f, 0f), 0.48f, 0.39f, segsR, glazeDark, glazeA, true, false, 0.02f, seed + 17);
                    // Bronze-caramel riveted collar & tripod beacon cage.
                    SetSurf(b, RealLook.RustMetal, 0.45f, false, 0.14f);
                    AddBoltRing(b, new Vector3(0f, 0.46f, 0f), 0.82f, 8, 0.038f, bronzeCol);
                    for (int leg = 0; leg < 3; leg++)
                    {
                        float a = leg * (Mathf.PI * 2f / 3f) + 0.3f;
                        float aNext = (leg + 1) * (Mathf.PI * 2f / 3f) + 0.3f;
                        Vector3 bot = new Vector3(Mathf.Cos(a) * 0.31f, 1.92f, Mathf.Sin(a) * 0.31f);
                        Vector3 top = new Vector3(Mathf.Cos(a) * 0.16f, 2.52f, Mathf.Sin(a) * 0.16f);
                        Vector3 midA = Vector3.Lerp(bot, top, 0.48f);
                        Vector3 midB = Vector3.Lerp(
                            new Vector3(Mathf.Cos(aNext) * 0.31f, 1.92f, Mathf.Sin(aNext) * 0.31f),
                            new Vector3(Mathf.Cos(aNext) * 0.16f, 2.52f, Mathf.Sin(aNext) * 0.16f), 0.48f);
                        GreenWorldMeshes.AddOrientedBeam(b, bot, top, 0.044f, 0.044f, chocBase, bronzeCol, Vector3.right);
                        GreenWorldMeshes.AddOrientedBeam(b, midA, midB, 0.028f, 0.028f, chocBase, bronzeCol, Vector3.up);
                    }
                    AddWrappedCylinder(b, new Vector3(0f, 2.48f, 0f), new Vector3(0f, 2.62f, 0f), 0.26f, 0.24f, 8, chocBase, bronzeCol, true, true);
                    SetSurf(b, RealLook.HardCandy, 0.36f, false, 0.04f);
                    AddWrappedCylinder(b, new Vector3(0f, 2.98f, 0f), new Vector3(0f, 3.14f, 0f), 0.23f, 0.05f, 8, glazeDark, glazeA, true, false);
                }
                else
                {
                    // Real maritime steel navigation buoy: barnacle-fouled wet skirt, dented rusted painted plates, bolted deck flange, padeyes & lantern cage.
                    Color barnacleCol = new Color(0.18f, 0.23f, 0.21f);
                    Color rustCol = new Color(0.46f, 0.27f, 0.16f);
                    Color paintCol = variant == 0 ? new Color(0.76f, 0.21f, 0.17f) : new Color(0.84f, 0.48f, 0.14f);
                    Color paintDk = Palette.Darker(paintCol, 0.32f);
                    Color whtWeath = new Color(0.84f, 0.84f, 0.81f);
                    Color ironDk = new Color(0.24f, 0.26f, 0.28f);

                    // Wet barnacle-crusted submerged float skirt.
                    SetSurf(b, RealLook.MossyRock, 0.62f, false, 0.48f);
                    AddWrappedCylinder(b, new Vector3(0f, -0.55f, 0f), new Vector3(0f, 0.24f, 0f), 0.78f, 0.86f, segsR, barnacleCol, Palette.Darker(rustCol, 0.25f), true, false, 0.06f, seed + 3);
                    // Dented steel waterline bumper rim with rust streaks.
                    SetSurf(b, RealLook.RustMetal, 0.34f, false, 0.26f);
                    AddWrappedCylinder(b, new Vector3(0f, 0.22f, 0f), new Vector3(0f, 0.47f, 0f), 0.94f, 0.89f, segsR, rustCol, paintDk, true, false, 0.055f, seed + 7);
                    // Painted maritime steel bands (low SurfaceTint keeps red/orange/white readable while showing rust pits!).
                    SetSurf(b, RealLook.RustMetal, 0.24f, false, 0.14f);
                    AddWrappedCylinder(b, new Vector3(0f, 0.46f, 0f), new Vector3(0f, 1.03f, 0f), 0.72f, 0.60f, segsR, paintDk, paintCol, false, false, 0.045f, seed + 13);
                    SetSurf(b, RealLook.RustMetal, 0.22f, false, 0.10f);
                    AddWrappedCylinder(b, new Vector3(0f, 1.02f, 0f), new Vector3(0f, 1.56f, 0f), 0.60f, 0.48f, segsR, Palette.Darker(whtWeath, 0.20f), whtWeath, false, false, 0.040f, seed + 19);
                    SetSurf(b, RealLook.RustMetal, 0.24f, false, 0.12f);
                    AddWrappedCylinder(b, new Vector3(0f, 1.55f, 0f), new Vector3(0f, 1.98f, 0f), 0.48f, 0.38f, segsR, paintDk, paintCol, true, false, 0.035f, seed + 23);

                    // Bolted flange ring + lifting padeye brackets + riveted tripod tower with cross-bracing.
                    SetSurf(b, RealLook.RustMetal, 0.56f, false, 0.22f);
                    AddBoltRing(b, new Vector3(0f, 0.47f, 0f), 0.82f, 8, 0.040f, ironDk);
                    AddBoltRing(b, new Vector3(0f, 1.98f, 0f), 0.33f, 6, 0.032f, rustCol);
                    for (int lug = 0; lug < 2; lug++)
                    {
                        float la = lug * Mathf.PI + 0.55f;
                        Vector3 lp = new Vector3(Mathf.Cos(la) * 0.78f, 0.54f, Mathf.Sin(la) * 0.78f);
                        GreenWorldMeshes.AddAxisBox(b, lp.x - 0.07f, lp.x + 0.07f, 0.46f, 0.66f, lp.z - 0.07f, lp.z + 0.07f, ironDk, rustCol, ironDk);
                    }
                    for (int leg = 0; leg < 3; leg++)
                    {
                        float a = leg * (Mathf.PI * 2f / 3f) + 0.3f;
                        float aNext = (leg + 1) * (Mathf.PI * 2f / 3f) + 0.3f;
                        Vector3 bot = new Vector3(Mathf.Cos(a) * 0.31f, 1.92f, Mathf.Sin(a) * 0.31f);
                        Vector3 top = new Vector3(Mathf.Cos(a) * 0.16f, 2.52f, Mathf.Sin(a) * 0.16f);
                        Vector3 botN = new Vector3(Mathf.Cos(aNext) * 0.31f, 1.92f, Mathf.Sin(aNext) * 0.31f);
                        Vector3 topN = new Vector3(Mathf.Cos(aNext) * 0.16f, 2.52f, Mathf.Sin(aNext) * 0.16f);
                        GreenWorldMeshes.AddOrientedBeam(b, bot, top, 0.042f, 0.042f, ironDk, rustCol, Vector3.right);
                        GreenWorldMeshes.AddOrientedBeam(b, Vector3.Lerp(bot, top, 0.45f), Vector3.Lerp(botN, topN, 0.45f), 0.026f, 0.026f, ironDk, cageCol, Vector3.up);
                        // Vertical cage guard bars around the lantern lens.
                        GreenWorldMeshes.AddOrientedBeam(b, new Vector3(Mathf.Cos(a) * 0.22f, 2.56f, Mathf.Sin(a) * 0.22f),
                            new Vector3(Mathf.Cos(a) * 0.20f, 3.00f, Mathf.Sin(a) * 0.20f), 0.020f, 0.020f, ironDk, cageCol, Vector3.right);
                    }
                    AddWrappedCylinder(b, new Vector3(0f, 2.48f, 0f), new Vector3(0f, 2.62f, 0f), 0.26f, 0.24f, 8, ironDk, rustCol, true, true);
                    SetSurf(b, RealLook.RustMetal, 0.28f, false, 0.14f);
                    AddWrappedCylinder(b, new Vector3(0f, 2.98f, 0f), new Vector3(0f, 3.15f, 0f), 0.24f, 0.05f, 8, paintDk, paintCol, true, false);
                }
                return b.ToMesh((candyStyle ? "CandyBuoy_" : "SeaBuoy_") + variant);
            }

            const int segs = 8;
            // Submerged float skirt & thick waterline collar so the buoy sits solidly in waves.
            FoliageMeshes.AddCylinder(b, new Vector3(0f, -0.55f, 0f), new Vector3(0f, 0.24f, 0f), 0.78f, 0.86f, segs, rimDark, stripeADark, true, false);
            FoliageMeshes.AddCylinder(b, new Vector3(0f, 0.22f, 0f), new Vector3(0f, 0.46f, 0f), 0.92f, 0.88f, segs, rimDark, stripeA, true, false);
            // Banded tapered maritime buoy body (3 bold horizontal bands).
            FoliageMeshes.AddCylinder(b, new Vector3(0f, 0.45f, 0f), new Vector3(0f, 1.02f, 0f), 0.72f, 0.60f, segs, stripeADark, stripeA, false, false);
            FoliageMeshes.AddCylinder(b, new Vector3(0f, 1.02f, 0f), new Vector3(0f, 1.56f, 0f), 0.60f, 0.48f, segs, whtShd, stripeWht, false, false);
            FoliageMeshes.AddCylinder(b, new Vector3(0f, 1.56f, 0f), new Vector3(0f, 1.98f, 0f), 0.48f, 0.38f, segs, stripeADark, stripeA, true, false);

            // Tripod metal/wafer beacon lattice supporting the glowing top lantern.
            for (int leg = 0; leg < 3; leg++)
            {
                float a = leg * (Mathf.PI * 2f / 3f) + 0.3f;
                Vector3 bot = new Vector3(Mathf.Cos(a) * 0.30f, 1.92f, Mathf.Sin(a) * 0.30f);
                Vector3 top = new Vector3(Mathf.Cos(a) * 0.16f, 2.52f, Mathf.Sin(a) * 0.16f);
                GreenWorldMeshes.AddOrientedBeam(b, bot, top, 0.045f, 0.045f, rimDark, cageCol, Vector3.right);
            }
            FoliageMeshes.AddCylinder(b, new Vector3(0f, 2.48f, 0f), new Vector3(0f, 2.62f, 0f), 0.25f, 0.23f, 6, rimDark, cageCol, true, true);
            FoliageMeshes.AddCylinder(b, new Vector3(0f, 2.98f, 0f), new Vector3(0f, 3.12f, 0f), 0.22f, 0.06f, 6, stripeADark, stripeA, true, false);

            return b.ToMesh((candyStyle ? "CandyBuoy_" : "SeaBuoy_") + variant);
        }

        static Mesh BuildChannelBuoyLight()
        {
            var b = new SceneryMeshBuilder();
            FoliageMeshes.AddCylinder(b, new Vector3(0f, 2.60f, 0f), new Vector3(0f, 3.00f, 0f), 0.18f, 0.16f, 6, Color.white, Color.white, true, true);
            return b.ToMesh("BuoyLight");
        }

        static Mesh BuildLollipopPalm(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 91100 + variant * 283;
            var rng = new System.Random(seed);

            // Candy-striped curving palm trunk (wafer caramel + pastel icing rings) + vibrant candy palm fronds!
            Color barkA = variant % 2 == 0 ? new Color(0.86f, 0.64f, 0.36f) : new Color(0.96f, 0.88f, 0.78f);
            Color barkB = variant == 0
                ? new Color(0.95f, 0.38f, 0.56f)
                : (variant == 1 ? new Color(0.24f, 0.82f, 0.72f) : (variant == 2 ? new Color(0.96f, 0.68f, 0.22f) : new Color(0.70f, 0.48f, 0.92f)));
            Color frondBase = variant == 0
                ? new Color(0.18f, 0.78f, 0.62f) // mint palm fronds
                : (variant == 1 ? new Color(0.94f, 0.36f, 0.58f) // strawberry pink fronds
                : (variant == 2 ? new Color(0.28f, 0.76f, 0.38f) // lime candy fronds
                : new Color(0.24f, 0.72f, 0.94f))); // blueberry aqua fronds
            Color frondTip  = Palette.Lighter(frondBase, 0.22f);
            Color frondDark = Palette.Darker(frondBase, 0.28f);
            Color dropCol   = variant % 2 == 0 ? new Color(0.98f, 0.82f, 0.20f) : new Color(0.96f, 0.30f, 0.48f);

            float height = SceneryNoise.Range(rng, 7.6f, 10.4f);
            float leanX  = SceneryNoise.Range(rng, 1.3f, 2.5f) * (variant % 2 == 0 ? 1f : -1f);
            float leanZ  = SceneryNoise.Range(rng, -0.9f, 0.9f);

            if (SceneryMeshBuilder.BakeSurfaces)
            {
                // Pastry-craft coastal palm: segmented PalmBark / Wafer trunk with caramel & icing bands, chocolate truffle coconuts, and real feather-leaf palm fronds!
                const int rings = 10;
                Vector3 crownPos = Vector3.zero;
                for (int r = 0; r < rings; r++)
                {
                    float u0 = r / (float)rings;
                    float u1 = (r + 1) / (float)rings;
                    Vector3 p0 = new Vector3(leanX * u0 * u0, Mathf.Lerp(-0.65f, height, u0), leanZ * u0 * u0);
                    Vector3 p1 = new Vector3(leanX * u1 * u1, Mathf.Lerp(-0.65f, height, u1), leanZ * u1 * u1);
                    float rad0 = Mathf.Lerp(0.45f, 0.21f, u0);
                    float rad1 = Mathf.Lerp(0.45f, 0.21f, u1);
                    bool isAccent = (r & 1) == 1 && r > 0 && r < rings - 1;
                    float shade = r == 0 ? 0.34f : (r == rings - 1 ? 0.26f : 0.08f);
                    if (isAccent)
                    {
                        SetSurf(b, RealLook.Icing, 0.32f, false, shade);
                        AddWrappedCylinder(b, p0, p1, rad0 * 0.94f, rad1 * 1.09f, 7, Palette.Darker(barkB, 0.18f), barkB, false, false, 0.05f, seed + r * 17);
                    }
                    else
                    {
                        SetSurf(b, r < 2 ? RealLook.PalmBark : RealLook.Wafer, 0.62f, false, shade);
                        AddWrappedCylinder(b, p0, p1, rad0 * 0.95f, rad1 * 1.07f, 7, Palette.Darker(barkA, 0.22f), barkA, r == rings - 1, false, 0.06f, seed + r * 19);
                    }
                    crownPos = p1;
                }

                // Dark chocolate truffle coconuts dusted beneath the crown.
                SetSurf(b, RealLook.Chocolate, 0.68f, false, 0.24f);
                Color chocTrf = new Color(0.28f, 0.15f, 0.09f);
                for (int c = 0; c < 4; c++)
                {
                    float a = c * (Mathf.PI * 0.5f) + variant * 0.45f;
                    Vector3 cp = crownPos + new Vector3(Mathf.Cos(a) * 0.42f, -0.34f - (c & 1) * 0.10f, Mathf.Sin(a) * 0.42f);
                    AddFracturedRock(b, cp, new Vector3(0.24f, 0.27f, 0.24f), seed + 70 + c * 11,
                        RealLook.Chocolate, 0.64f, Palette.Darker(chocTrf, 0.25f), chocTrf, Color.Lerp(chocTrf, dropCol, 0.22f), -99f);
                }

                // 10 arching wafer-bark spines carrying layered botanical feather-leaf palm cards (submesh 1 = RealLook.Leaves).
                const int frondCount = 10;
                Vector3 normalCenter = crownPos - Vector3.up * 0.8f;
                // Blend candy palette gently toward botanical palm green so leaf atlas photos look real yet candy-bay bright.
                Color palmLeafCol = Color.Lerp(new Color(0.36f, 0.66f, 0.34f), frondBase, 0.38f);
                Color palmTipCol = Color.Lerp(new Color(0.56f, 0.78f, 0.40f), frondTip, 0.34f);

                for (int f = 0; f < frondCount; f++)
                {
                    float az = (f / (float)frondCount) * (Mathf.PI * 2f) + variant * 0.35f + SceneryNoise.Range(rng, -0.14f, 0.14f);
                    bool upper = (f & 1) == 0;
                    float len = upper ? SceneryNoise.Range(rng, 2.95f, 3.65f) : SceneryNoise.Range(rng, 3.45f, 4.25f);
                    float lift = upper ? 1.50f : 0.88f;
                    float drop = upper ? -0.20f : -1.25f;

                    Vector3 horiz = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));
                    Vector3 sideDir = new Vector3(-horiz.z, 0f, horiz.x);
                    Vector3 fBase = crownPos + Vector3.up * (upper ? 0.16f : 0.02f);

                    var spine = new Vector3[4];
                    var sRads = new[] { 0.068f, 0.048f, 0.030f, 0.015f };
                    for (int k = 0; k < 4; k++)
                    {
                        float u = k / 3f;
                        float archY = Mathf.Sin(u * Mathf.PI) * lift + u * u * drop;
                        spine[k] = fBase + horiz * (len * u) + Vector3.up * archY;
                    }
                    SetSurf(b, RealLook.PalmBark, 0.50f, false, 0.14f);
                    AddWrappedLimb(b, spine, sRads, 4, Palette.Darker(barkA, 0.25f), palmLeafCol, seed + f * 31, 0.04f, true);

                    // 3 overlapping bent feather-leaf cards along each arching frond spine (30 cards total!).
                    for (int k = 0; k < 3; k++)
                    {
                        Vector3 segStart = spine[k];
                        Vector3 segEnd = spine[k + 1];
                        Vector3 segUp = (segEnd - segStart) * 1.18f;
                        float cardW = Mathf.Lerp(1.15f, 0.72f, k / 2f) * (upper ? 0.92f : 1.05f);
                        Color lc = Color.Lerp(palmLeafCol, palmTipCol, k / 2f);
                        float sway0 = Mathf.Lerp(0.10f, 0.58f, k / 3f);
                        float sway1 = Mathf.Lerp(0.32f, 0.88f, (k + 1) / 3f);
                        float tilt = (k == 1 ? 0.18f : -0.14f);
                        Vector3 cardSide = (sideDir + Vector3.up * tilt).normalized * cardW;
                        b.AddLeafCard(segStart - segUp * 0.08f, segUp, cardSide, RealPlants.CardFeatherLeaves, lc,
                            normalCenter, sway0, sway1, shade: upper ? 0.04f : 0.16f, bend: 1);
                    }
                }

                return b.ToMesh("LollipopPalm_" + variant);
            }

            const int classicRings = 9;
            Vector3 classicCrownPos = Vector3.zero;

            for (int r = 0; r < classicRings; r++)
            {
                float u0 = r / (float)classicRings;
                float u1 = (r + 1) / (float)classicRings;
                Vector3 p0 = new Vector3(leanX * u0 * u0, Mathf.Lerp(-0.65f, height, u0), leanZ * u0 * u0);
                Vector3 p1 = new Vector3(leanX * u1 * u1, Mathf.Lerp(-0.65f, height, u1), leanZ * u1 * u1);
                float rad0 = Mathf.Lerp(0.42f, 0.21f, u0);
                float rad1 = Mathf.Lerp(0.42f, 0.21f, u1);
                Color ringCol = (r & 1) == 0 ? barkA : barkB;
                FoliageMeshes.AddSmoothCylinder(b, p0, p1, rad0 * 0.94f, rad1 * 1.06f, 6, Palette.Darker(ringCol, 0.20f), ringCol, r == classicRings - 1, false);
                classicCrownPos = p1;
            }

            // Three glossy rounded candy-drop coconuts tucked beneath the fronds (60 tris).
            for (int c = 0; c < 3; c++)
            {
                float a = c * 2.094f + variant * 0.5f;
                Vector3 cp = classicCrownPos + new Vector3(Mathf.Cos(a) * 0.44f, -0.34f, Mathf.Sin(a) * 0.44f);
                FoliageMeshes.AddSmoothBerryOrNut(b, cp, new Vector3(0.28f, 0.30f, 0.28f),
                    Palette.Darker(dropCol, 0.28f), dropCol, Palette.Lighter(dropCol, 0.20f), sway01: 0.14f);
            }

            // 10 lush smooth 5-segment arching candy palm fronds (400 tris -> 574 tris total <= 900)!
            const int classicFrondCount = 10;
            Vector3 crownCenter = classicCrownPos + Vector3.up * 0.35f;
            for (int f = 0; f < classicFrondCount; f++)
            {
                float az = (f / (float)classicFrondCount) * (Mathf.PI * 2f) + variant * 0.35f + SceneryNoise.Range(rng, -0.14f, 0.14f);
                bool upper = (f & 1) == 0;
                float len = upper ? SceneryNoise.Range(rng, 2.85f, 3.55f) : SceneryNoise.Range(rng, 3.35f, 4.15f);
                float lift = upper ? 1.48f : 0.85f;
                float drop = upper ? -0.22f : -1.28f;
                FoliageMeshes.AddSmoothPalmFrond(b, classicCrownPos + Vector3.up * (upper ? 0.18f : 0.04f), az,
                    len, lift, drop, upper ? 0.78f : 0.88f, segs: 5, baseSway: 0.15f, tipSway: 0.88f,
                    frondBase, frondTip, frondDark, crownCenter);
            }

            return b.ToMesh("LollipopPalm_" + variant);
        }

        static Mesh BuildCandyBeachHut(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color waferDark = new Color(0.56f, 0.34f, 0.16f);
            Color waferMid  = new Color(0.86f, 0.64f, 0.34f);
            Color waferSun  = new Color(0.95f, 0.78f, 0.48f);
            Color wallCol = variant == 0
                ? new Color(0.98f, 0.88f, 0.90f) // strawberry milk pastel
                : (variant == 1 ? new Color(0.76f, 0.95f, 0.89f) : new Color(0.99f, 0.95f, 0.76f)); // mint or lemon cream
            Color wallShd = Palette.Darker(wallCol, 0.20f);
            Color stripeA = variant == 0
                ? new Color(0.95f, 0.28f, 0.48f)
                : (variant == 1 ? new Color(0.18f, 0.78f, 0.72f) : new Color(0.96f, 0.56f, 0.16f));
            Color stripeB = new Color(0.98f, 0.97f, 0.94f);
            Color doorCol = new Color(0.32f, 0.16f, 0.09f);

            const float deckY = 1.65f;
            const float hw = 2.35f;
            const float hd = 2.25f;
            const float porchZ = 1.35f;

            if (SceneryMeshBuilder.BakeSurfaces)
            {
                int seed = 91500 + variant * 97;
                Color chocDk = new Color(0.24f, 0.12f, 0.06f);
                Color biscMid = new Color(0.78f, 0.56f, 0.30f);
                Color creamCol = new Color(0.96f, 0.93f, 0.86f);
                Color glassCol = new Color(0.24f, 0.30f, 0.36f);

                // 6 chocolate-dipped wafer pilings (dark wet foot shade) + diagonal underside cross-braces.
                float[] sxR = { -hw + 0.25f, hw - 0.25f };
                float[] szR = { -hd + 0.25f, 0.20f, hd + porchZ - 0.22f };
                for (int ix = 0; ix < sxR.Length; ix++)
                {
                    for (int iz = 0; iz < szR.Length; iz++)
                    {
                        SetSurf(b, RealLook.Chocolate, 0.65f, false, 0.44f);
                        AddWrappedCylinder(b, new Vector3(sxR[ix], -2.60f, szR[iz]), new Vector3(sxR[ix], 0.25f, szR[iz]), 0.18f, 0.16f, 6, chocDk, waferDark, false, false, 0.04f, seed + ix * 7 + iz);
                        SetSurf(b, RealLook.Wafer, 0.60f, false, 0.20f);
                        AddWrappedCylinder(b, new Vector3(sxR[ix], 0.24f, szR[iz]), new Vector3(sxR[ix], deckY, szR[iz]), 0.16f, 0.14f, 6, waferDark, waferMid, false, false, 0.03f, seed + 30 + ix * 7 + iz);
                    }
                }
                SetSurf(b, RealLook.Chocolate, 0.60f, false, 0.36f);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(-hw + 0.25f, -0.35f, hd + porchZ - 0.22f), new Vector3(hw - 0.25f, deckY - 0.22f, hd + porchZ - 0.22f), 0.07f, 0.07f, chocDk, waferDark, Vector3.forward);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(hw - 0.25f, -0.35f, hd + porchZ - 0.22f), new Vector3(-hw + 0.25f, deckY - 0.22f, hd + porchZ - 0.22f), 0.07f, 0.07f, chocDk, waferDark, Vector3.forward);
                // Under-deck chocolate floor joists.
                GreenWorldMeshes.AddAxisBox(b, -hw - 0.10f, hw + 0.10f, deckY - 0.30f, deckY - 0.12f, -hd - 0.08f, hd + porchZ - 0.08f, chocDk, waferDark, waferDark, includeBottom: true);

                // Individual staggered wafer porch planks with gaps + framed steps.
                SetSurf(b, RealLook.Wafer, 0.58f, false, 0.08f);
                AddPlankDeck(b, -hw - 0.18f, hw + 0.18f, deckY, -hd - 0.16f, hd + porchZ, true, 0.42f, 0.045f, 0.12f, waferDark, waferMid, waferSun, seed + 51, 0.10f);
                // Step stringers & wafer treads.
                SetSurf(b, RealLook.Biscuit, 0.58f, false, 0.16f);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(-0.78f, deckY - 0.05f, hd + porchZ), new Vector3(-0.78f, deckY - 1.48f, hd + porchZ + 1.45f), 0.07f, 0.12f, chocDk, biscMid, Vector3.right);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(0.78f, deckY - 0.05f, hd + porchZ), new Vector3(0.78f, deckY - 1.48f, hd + porchZ + 1.45f), 0.07f, 0.12f, chocDk, biscMid, Vector3.right);
                SetSurf(b, RealLook.Wafer, 0.58f, false, 0.08f);
                for (int st = 0; st < 3; st++)
                {
                    float sy = deckY - (st + 1) * 0.44f;
                    float sz = hd + porchZ + 0.15f + st * 0.42f;
                    GreenWorldMeshes.AddAxisBox(b, -0.78f, 0.78f, sy - 0.07f, sy + 0.06f, sz - 0.17f, sz + 0.17f, chocDk, waferMid, waferSun, includeBottom: true);
                }

                // Candy-striped HardCandy/Icing porch columns with biscuit plinths & porch railing!
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    float px = sx * (hw - 0.14f);
                    float pz = hd + porchZ - 0.18f;
                    SetSurf(b, RealLook.Biscuit, 0.58f, false, 0.16f);
                    GreenWorldMeshes.AddAxisBox(b, px - 0.17f, px + 0.17f, deckY, deckY + 0.24f, pz - 0.17f, pz + 0.17f, waferDark, biscMid, waferSun);
                    for (int band = 0; band < 4; band++)
                    {
                        float by0 = deckY + 0.24f + band * 0.535f;
                        float by1 = by0 + 0.535f;
                        bool red = (band & 1) == 0;
                        SetSurf(b, red ? RealLook.HardCandy : RealLook.Icing, red ? 0.34f : 0.56f, false, 0.08f);
                        AddWrappedCylinder(b, new Vector3(px, by0, pz), new Vector3(px, by1, pz), 0.11f, 0.105f, 7,
                            red ? Palette.Darker(stripeA, 0.20f) : Palette.Darker(creamCol, 0.14f), red ? stripeA : creamCol, band == 3, false);
                    }
                    // Side porch biscuit railing.
                    SetSurf(b, RealLook.Icing, 0.52f, false, 0.10f);
                    GreenWorldMeshes.AddOrientedBeam(b, new Vector3(px, deckY + 0.88f, hd - 0.12f), new Vector3(px, deckY + 0.88f, pz), 0.055f, 0.065f, Palette.Darker(creamCol, 0.18f), creamCol, Vector3.up);
                }

                // Pastry hut body: Biscuit wainscot base + textured Sponge/WornPlaster upper walls + Biscuit corner quoins.
                float wallTopR = deckY + 2.55f;
                float peakYR = wallTopR + 2.15f;
                SetSurf(b, RealLook.Biscuit, 0.62f, false, 0.18f);
                GreenWorldMeshes.AddAxisBox(b, -hw + 0.18f, hw - 0.18f, deckY, deckY + 0.62f, -hd + 0.14f, hd - 0.08f, waferDark, biscMid, biscMid);
                SetSurf(b, RealLook.Sponge, 0.42f, false, 0.10f);
                GreenWorldMeshes.AddAxisBox(b, -hw + 0.22f, hw - 0.22f, deckY + 0.60f, wallTopR, -hd + 0.18f, hd - 0.12f, wallShd, wallCol, wallCol);
                // Corner icing/biscuit trim pilasters.
                SetSurf(b, RealLook.Icing, 0.52f, false, 0.08f);
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        float cx = sx * (hw - 0.20f);
                        float cz = sz > 0 ? (hd - 0.11f) : (-hd + 0.17f);
                        GreenWorldMeshes.AddAxisBox(b, cx - 0.11f, cx + 0.11f, deckY + 0.58f, wallTopR + 0.04f, cz - 0.11f, cz + 0.11f, Palette.Darker(creamCol, 0.16f), creamCol, creamCol);
                    }
                }

                // Deeply framed chocolate-bar panelled front door with biscuit lintel & step.
                SetSurf(b, RealLook.Icing, 0.48f, false, 0.12f);
                GreenWorldMeshes.AddAxisBox(b, -0.68f, 0.68f, deckY, deckY + 2.12f, hd - 0.14f, hd + 0.03f, Palette.Darker(creamCol, 0.20f), creamCol, creamCol);
                SetSurf(b, RealLook.Chocolate, 0.62f, false, 0.22f);
                GreenWorldMeshes.AddAxisBox(b, -0.54f, 0.54f, deckY + 0.04f, deckY + 1.98f, hd - 0.08f, hd + 0.07f, chocDk, doorCol, doorCol);
                // Recessed door panels + candy brass knob.
                GreenWorldMeshes.AddAxisBox(b, -0.40f, 0.40f, deckY + 0.24f, deckY + 0.92f, hd + 0.05f, hd + 0.10f, chocDk, Palette.Lighter(doorCol, 0.08f), doorCol);
                GreenWorldMeshes.AddAxisBox(b, -0.40f, 0.40f, deckY + 1.12f, deckY + 1.80f, hd + 0.05f, hd + 0.10f, chocDk, Palette.Lighter(doorCol, 0.08f), doorCol);
                SetSurf(b, RealLook.HardCandy, 0.35f, false, 0.05f);
                GreenWorldMeshes.AddAxisBox(b, 0.34f, 0.44f, deckY + 0.96f, deckY + 1.06f, hd + 0.07f, hd + 0.15f, waferDark, waferSun, waferSun);

                // Framed side windows with recessed glass, mullions & Wafer shutters!
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    Vector3 wCen = new Vector3(sx * (hw - 0.21f), deckY + 1.38f, 0f);
                    Vector3 wOut = new Vector3(sx, 0f, 0f);
                    Vector3 wRight = new Vector3(0f, 0f, -sx);
                    AddFramedWindow(b, wCen, wRight, Vector3.up, wOut, 1.12f, 0.96f, creamCol, glassCol, biscMid, RealLook.Icing, RealLook.Biscuit, 0.50f);
                    // Side shutters flanking each window.
                    SetSurf(b, RealLook.Wafer, 0.45f, false, 0.12f);
                    for (int sh = -1; sh <= 1; sh += 2)
                    {
                        float sz = sh * 0.78f;
                        float xMin = sx > 0 ? (hw - 0.22f) : (-hw + 0.12f);
                        float xMax = sx > 0 ? (hw - 0.12f) : (-hw + 0.22f);
                        GreenWorldMeshes.AddAxisBox(b, xMin, xMax, deckY + 0.90f, deckY + 1.86f, sz - 0.18f, sz + 0.18f, Palette.Darker(stripeA, 0.25f), stripeA, stripeA);
                    }
                }

                // Front & back gable walls with shadowed eave band.
                SetSurf(b, RealLook.Sponge, 0.42f, false, 0.16f);
                b.AddFlatTriangle(new Vector3(hw - 0.22f, wallTopR, hd - 0.12f), new Vector3(0f, peakYR, hd - 0.12f), new Vector3(-hw + 0.22f, wallTopR, hd - 0.12f), wallShd, wallCol, wallShd);
                b.AddFlatTriangle(new Vector3(-hw + 0.22f, wallTopR, -hd + 0.18f), new Vector3(0f, peakYR, -hd + 0.18f), new Vector3(hw - 0.22f, wallTopR, -hd + 0.18f), wallShd, wallCol, wallShd);

                // Overhanging gabled patisserie roof: alternating Icing & HardCandy strips, shadowed wafer soffit underside, chocolate bargeboards & scalloped meringue eave drips!
                float eaveXR = hw + 0.68f;
                float eaveYR = wallTopR - 0.38f;
                float z0R = -hd - 0.48f;
                float z1R = hd + porchZ + 0.44f;
                const int rStripes = 8;
                for (int s = 0; s < rStripes; s++)
                {
                    float sz0 = Mathf.Lerp(z0R, z1R, s / (float)rStripes);
                    float sz1 = Mathf.Lerp(z0R, z1R, (s + 1) / (float)rStripes);
                    bool accent = (s & 1) == 0;
                    Color rc = accent ? stripeA : creamCol;
                    Color rcShd = Palette.Darker(rc, 0.20f);
                    float stepLift = accent ? 0.03f : 0f;

                    Vector3 l0 = new Vector3(-eaveXR, eaveYR + stepLift, sz0);
                    Vector3 l1 = new Vector3(-eaveXR, eaveYR + stepLift, sz1);
                    Vector3 p0 = new Vector3(0f, peakYR + 0.18f + stepLift, sz0);
                    Vector3 p1 = new Vector3(0f, peakYR + 0.18f + stepLift, sz1);
                    Vector3 r0 = new Vector3(eaveXR, eaveYR + stepLift, sz0);
                    Vector3 r1 = new Vector3(eaveXR, eaveYR + stepLift, sz1);

                    SetSurf(b, accent ? RealLook.HardCandy : RealLook.Meringue, accent ? 0.34f : 0.56f, false, 0.06f);
                    b.AddFlatQuad(l0, l1, p1, p0, rcShd, rcShd, rc, rc);
                    b.AddFlatQuad(p0, p1, r1, r0, rc, rc, rcShd, rcShd);

                    // Shadowed roof overhang underside (strong SurfaceShade = 0.38f).
                    SetSurf(b, RealLook.Wafer, 0.58f, false, 0.38f);
                    b.AddFlatQuad(l0 - Vector3.up * 0.18f, p0 - Vector3.up * 0.18f, p1 - Vector3.up * 0.18f, l1 - Vector3.up * 0.18f, waferDark, waferDark, waferDark, waferDark);
                    b.AddFlatQuad(p0 - Vector3.up * 0.18f, r0 - Vector3.up * 0.18f, r1 - Vector3.up * 0.18f, p1 - Vector3.up * 0.18f, waferDark, waferDark, waferDark, waferDark);

                    // Piped frosting scallop drops along left & right eaves.
                    SetSurf(b, RealLook.Icing, 0.58f, false, 0.10f);
                    float midZ = (sz0 + sz1) * 0.5f;
                    float dropLen = 0.22f + 0.14f * SceneryNoise.Hash(s, seed, 77);
                    GreenWorldMeshes.AddAxisBox(b, -eaveXR - 0.05f, -eaveXR + 0.08f, eaveYR - dropLen, eaveYR + 0.03f, midZ - 0.14f, midZ + 0.14f, Palette.Darker(creamCol, 0.18f), creamCol, creamCol);
                    GreenWorldMeshes.AddAxisBox(b, eaveXR - 0.08f, eaveXR + 0.05f, eaveYR - dropLen, eaveYR + 0.03f, midZ - 0.14f, midZ + 0.14f, Palette.Darker(creamCol, 0.18f), creamCol, creamCol);
                }

                // Chocolate fascia bargeboards on front & back gable edges + piped meringue ridge roll.
                SetSurf(b, RealLook.Chocolate, 0.62f, false, 0.16f);
                for (int ez = 0; ez < 2; ez++)
                {
                    float gz = ez == 0 ? z0R : z1R;
                    GreenWorldMeshes.AddOrientedBeam(b, new Vector3(-eaveXR, eaveYR - 0.06f, gz), new Vector3(0f, peakYR + 0.16f, gz), 0.10f, 0.12f, chocDk, doorCol, Vector3.up);
                    GreenWorldMeshes.AddOrientedBeam(b, new Vector3(eaveXR, eaveYR - 0.06f, gz), new Vector3(0f, peakYR + 0.16f, gz), 0.10f, 0.12f, chocDk, doorCol, Vector3.up);
                }
                SetSurf(b, RealLook.Meringue, 0.58f, false, 0.04f);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(0f, peakYR + 0.24f, z0R - 0.05f), new Vector3(0f, peakYR + 0.24f, z1R + 0.05f), 0.16f, 0.16f, Palette.Darker(creamCol, 0.16f), creamCol, Vector3.up);

                return b.ToMesh("CandyBeachHut_" + variant);
            }

            // 6 wafer-biscuit pilings plunging -2.6 m so huts stand cleanly on sloped pastel beaches or shallow water.
            float[] sxList = { -hw + 0.25f, hw - 0.25f };
            float[] szList = { -hd + 0.25f, 0.20f, hd + porchZ - 0.22f };
            for (int ix = 0; ix < sxList.Length; ix++)
            {
                for (int iz = 0; iz < szList.Length; iz++)
                {
                    FoliageMeshes.AddCylinder(b, new Vector3(sxList[ix], -2.60f, szList[iz]),
                        new Vector3(sxList[ix], deckY, szList[iz]), 0.17f, 0.14f, 5, waferDark, waferMid, false, false);
                }
            }

            // Crispy wafer porch deck + front wooden steps.
            GreenWorldMeshes.AddAxisBox(b, -hw - 0.18f, hw + 0.18f, deckY - 0.22f, deckY, -hd - 0.16f, hd + porchZ,
                waferDark, waferMid, waferSun, includeBottom: true);
            for (int st = 0; st < 3; st++)
            {
                float sy = deckY - (st + 1) * 0.44f;
                float sz = hd + porchZ + 0.15f + st * 0.42f;
                GreenWorldMeshes.AddAxisBox(b, -0.75f, 0.75f, sy - 0.08f, sy + 0.06f, sz - 0.16f, sz + 0.16f, waferDark, waferMid, waferSun);
            }
            // Candy-striped porch posts.
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float px = sx * (hw - 0.14f);
                FoliageMeshes.AddCylinder(b, new Vector3(px, deckY, hd + porchZ - 0.18f),
                    new Vector3(px, deckY + 2.38f, hd + porchZ - 0.18f), 0.11f, 0.10f, 5, stripeA, stripeB, true, false);
            }

            // Pastel clapboard hut body + chocolate door + cheerful window trim.
            float wallTop = deckY + 2.55f;
            float peakY = wallTop + 2.15f;
            GreenWorldMeshes.AddAxisBox(b, -hw + 0.22f, hw - 0.22f, deckY, wallTop, -hd + 0.18f, hd - 0.12f, wallShd, wallCol, wallCol);
            GreenWorldMeshes.AddAxisBox(b, -0.58f, 0.58f, deckY, deckY + 2.02f, hd - 0.12f, hd + 0.05f, doorCol, doorCol, stripeA);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float wx = sx * (hw - 0.20f);
                GreenWorldMeshes.AddAxisBox(b, sx > 0 ? wx - 0.04f : wx - 0.14f, sx > 0 ? wx + 0.14f : wx + 0.04f,
                    deckY + 0.90f, deckY + 1.85f, -0.60f, 0.60f, Palette.Darker(stripeA, 0.20f), stripeA, stripeB);
            }

            // Front & back gable triangles.
            b.AddFlatTriangle(new Vector3( hw - 0.22f, wallTop,  hd - 0.12f), new Vector3(0f, peakY,  hd - 0.12f), new Vector3(-hw + 0.22f, wallTop,  hd - 0.12f), wallShd, wallCol, wallShd);
            b.AddFlatTriangle(new Vector3(-hw + 0.22f, wallTop, -hd + 0.18f), new Vector3(0f, peakY, -hd + 0.18f), new Vector3( hw - 0.22f, wallTop, -hd + 0.18f), wallShd, wallCol, wallShd);

            // Bold candy-striped gabled beach roof overhanging the porch!
            float eaveX = hw + 0.64f;
            float eaveY = wallTop - 0.36f;
            float z0 = -hd - 0.45f;
            float z1 = hd + porchZ + 0.42f;
            const int stripes = 6;
            for (int s = 0; s < stripes; s++)
            {
                float sz0 = Mathf.Lerp(z0, z1, s / (float)stripes);
                float sz1 = Mathf.Lerp(z0, z1, (s + 1) / (float)stripes);
                Color rc = (s & 1) == 0 ? stripeA : stripeB;
                Color rcShd = Palette.Darker(rc, 0.24f);

                Vector3 l0 = new Vector3(-eaveX, eaveY, sz0);
                Vector3 l1 = new Vector3(-eaveX, eaveY, sz1);
                Vector3 p0 = new Vector3(0f, peakY + 0.18f, sz0);
                Vector3 p1 = new Vector3(0f, peakY + 0.18f, sz1);
                Vector3 r0 = new Vector3( eaveX, eaveY, sz0);
                Vector3 r1 = new Vector3( eaveX, eaveY, sz1);

                b.AddFlatQuad(l0, l1, p1, p0, rcShd, rcShd, rc, rc);
                b.AddFlatQuad(p0, p1, r1, r0, rc, rc, rcShd, rcShd);
                b.AddFlatQuad(l0 - Vector3.up * 0.18f, p0 - Vector3.up * 0.18f, p1 - Vector3.up * 0.18f, l1 - Vector3.up * 0.18f, rcShd, rcShd, rcShd, rcShd);
                b.AddFlatQuad(p0 - Vector3.up * 0.18f, r0 - Vector3.up * 0.18f, r1 - Vector3.up * 0.18f, p1 - Vector3.up * 0.18f, rcShd, rcShd, rcShd, rcShd);
            }
            GreenWorldMeshes.AddOrientedBeam(b, new Vector3(0f, peakY + 0.20f, z0), new Vector3(0f, peakY + 0.20f, z1), 0.14f, 0.14f, waferDark, stripeB, Vector3.up);

            return b.ToMesh("CandyBeachHut_" + variant);
        }

        static Mesh BuildWaferPierMesh(float length)
        {
            var b = new SceneryMeshBuilder();
            Color chocDark  = new Color(0.26f, 0.13f, 0.06f);
            Color waferMid  = new Color(0.88f, 0.66f, 0.34f);
            Color waferSun  = new Color(0.96f, 0.81f, 0.48f);
            Color candyRed  = new Color(0.95f, 0.24f, 0.42f);
            Color icingWht  = new Color(0.98f, 0.96f, 0.92f);
            Color taffyRope = new Color(0.32f, 0.84f, 0.78f);

            const float hw = 2.55f;
            float clampedLen = Mathf.Clamp(length, 12f, 42f);

            if (SceneryMeshBuilder.BakeSurfaces)
            {
                int seed = 91800 + Mathf.RoundToInt(clampedLen) * 31;
                Color biscCol = new Color(0.76f, 0.54f, 0.28f);
                Color rustCaramel = new Color(0.56f, 0.36f, 0.20f);
                Color ropeHemp = new Color(0.76f, 0.68f, 0.54f);

                // Heavy dark-chocolate longitudinal girder beams & transverse bearers underneath (shadowed underside).
                SetSurf(b, RealLook.Chocolate, 0.65f, false, 0.36f);
                GreenWorldMeshes.AddAxisBox(b, -hw + 0.22f, -hw + 0.54f, -0.36f, -0.04f, -2.0f, clampedLen, chocDark, chocDark, chocDark, includeBottom: true);
                GreenWorldMeshes.AddAxisBox(b, hw - 0.54f, hw - 0.22f, -0.36f, -0.04f, -2.0f, clampedLen, chocDark, chocDark, chocDark, includeBottom: true);
                GreenWorldMeshes.AddAxisBox(b, -0.18f, 0.18f, -0.34f, -0.04f, -2.0f, clampedLen, chocDark, chocDark, chocDark, includeBottom: true);

                // Individual staggered crispy Wafer planks with real gaps & slightly varied edge lengths!
                SetSurf(b, RealLook.Wafer, 0.58f, false, 0.06f);
                AddPlankDeck(b, -hw, hw, 0.14f, -2.0f, clampedLen, true, 0.62f, 0.06f, 0.16f, chocDark, waferMid, waferSun, seed + 11, 0.16f);

                // Wet chocolate-dipped pilings + biscuit cross-braces + HardCandy/Icing bollards + sagging braided ropes!
                const float rPileStep = 4.6f;
                int rPileRows = Mathf.FloorToInt(clampedLen / rPileStep);
                for (int r = 0; r <= rPileRows; r++)
                {
                    float pz = r * rPileStep;
                    SetSurf(b, RealLook.Chocolate, 0.64f, false, 0.36f);
                    GreenWorldMeshes.AddAxisBox(b, -hw + 0.10f, hw - 0.10f, -0.52f, -0.26f, pz - 0.16f, pz + 0.16f, chocDark, chocDark, chocDark, includeBottom: true);

                    for (int side = -1; side <= 1; side += 2)
                    {
                        float px = side * (hw - 0.20f);
                        // Wet submerged chocolate base -> wafer upper piling.
                        SetSurf(b, RealLook.Chocolate, 0.66f, false, 0.46f);
                        AddWrappedCylinder(b, new Vector3(px, -4.40f, pz), new Vector3(px, 0.25f, pz), 0.25f, 0.21f, 7, chocDark, biscCol, false, false, 0.04f, seed + r * 7 + side);
                        // Caramel-iron collar ring at deck level.
                        SetSurf(b, RealLook.RustMetal, 0.50f, false, 0.18f);
                        AddWrappedCylinder(b, new Vector3(px, 0.16f, pz), new Vector3(px, 0.30f, pz), 0.23f, 0.23f, 7, chocDark, rustCaramel, true, false);
                        // HardCandy & Icing bollard top.
                        SetSurf(b, RealLook.HardCandy, 0.35f, false, 0.08f);
                        AddWrappedCylinder(b, new Vector3(px, 0.28f, pz), new Vector3(px, 0.70f, pz), 0.19f, 0.19f, 7, Palette.Darker(candyRed, 0.22f), candyRed, false, false, 0.02f, seed + r * 11);
                        SetSurf(b, RealLook.Icing, 0.55f, false, 0.06f);
                        AddWrappedCylinder(b, new Vector3(px, 0.69f, pz), new Vector3(px, 1.08f, pz), 0.20f, 0.17f, 7, Palette.Darker(icingWht, 0.14f), icingWht, true, false, 0.02f, seed + r * 13);

                        if (r < rPileRows)
                        {
                            float nextZ = (r + 1) * rPileStep;
                            SetSurf(b, RealLook.Linen, 0.46f, false, 0.12f);
                            Color ropeCol = Color.Lerp(ropeHemp, taffyRope, 0.35f);
                            AddCatenaryRope(b, new Vector3(px, 0.88f, pz), new Vector3(px, 0.88f, nextZ), 0.30f, 0.048f, 4, Palette.Darker(ropeCol, 0.26f), ropeCol);
                        }
                    }
                }

                // Wide T-head deck built from individual staggered wafer boards + biscuit crates & linen sugar sacks!
                SetSurf(b, RealLook.Chocolate, 0.64f, false, 0.36f);
                GreenWorldMeshes.AddAxisBox(b, -hw - 1.55f, hw + 1.55f, -0.36f, -0.02f, clampedLen - 2.4f, clampedLen + 3.2f, chocDark, chocDark, chocDark, includeBottom: true);
                SetSurf(b, RealLook.Wafer, 0.58f, true, 0.06f);
                AddPlankDeck(b, -hw - 1.7f, hw + 1.7f, 0.16f, clampedLen - 2.6f, clampedLen + 3.4f, false, 0.64f, 0.055f, 0.16f, chocDark, waferMid, waferSun, seed + 93, 0.14f);

                for (int sx = -1; sx <= 1; sx += 2)
                {
                    float tx = sx * (hw + 1.3f);
                    SetSurf(b, RealLook.Chocolate, 0.66f, false, 0.46f);
                    AddWrappedCylinder(b, new Vector3(tx, -4.40f, clampedLen + 3.0f), new Vector3(tx, 0.25f, clampedLen + 3.0f), 0.25f, 0.22f, 7, chocDark, biscCol, false, false, 0.04f, seed + 120 + sx);
                    SetSurf(b, RealLook.HardCandy, 0.35f, false, 0.08f);
                    AddWrappedCylinder(b, new Vector3(tx, 0.25f, clampedLen + 3.0f), new Vector3(tx, 1.15f, clampedLen + 3.0f), 0.22f, 0.19f, 7, Palette.Darker(candyRed, 0.22f), candyRed, true, false);
                }

                // Small patisserie pier props on T-head corner (biscuit crate + linen sugar sack).
                SetSurf(b, RealLook.Biscuit, 0.60f, false, 0.14f);
                GreenWorldMeshes.AddAxisBox(b, -hw - 1.25f, -hw - 0.15f, 0.16f, 1.05f, clampedLen + 0.65f, clampedLen + 1.75f, chocDark, biscCol, waferSun);
                SetSurf(b, RealLook.Linen, 0.60f, false, 0.16f);
                AddFracturedRock(b, new Vector3(-hw - 0.55f, 0.52f, clampedLen + 2.25f), new Vector3(0.46f, 0.38f, 0.38f), seed + 151,
                    RealLook.Linen, 0.62f, Palette.Darker(ropeHemp, 0.22f), icingWht, icingWht, -99f);

                return b.ToMesh("WaferPier_" + Mathf.RoundToInt(clampedLen));
            }

            // Chocolate-cream girder beams underneath the wafer deck.
            GreenWorldMeshes.AddAxisBox(b, -hw + 0.25f, -hw + 0.52f, -0.34f, -0.02f, -2.0f, clampedLen, chocDark, chocDark, chocDark);
            GreenWorldMeshes.AddAxisBox(b,  hw - 0.52f,  hw - 0.25f, -0.34f, -0.02f, -2.0f, clampedLen, chocDark, chocDark, chocDark);

            // Crispy golden wafer planks along the pier.
            const float plankStep = 1.25f;
            int plankCount = Mathf.CeilToInt((clampedLen + 2.0f) / plankStep);
            for (int p = 0; p < plankCount; p++)
            {
                float z0 = -2.0f + p * plankStep;
                float z1 = Mathf.Min(clampedLen, z0 + plankStep * 0.90f);
                Color pc = (p & 1) == 0 ? waferSun : waferMid;
                GreenWorldMeshes.AddAxisBox(b, -hw, hw, -0.04f, 0.14f, z0, z1, chocDark, pc, Palette.Lighter(pc, 0.08f));
            }

            // Chocolate pilings plunged -4.4 m into the seabed + candy-striped bollards & taffy ropes!
            const float pileStep = 4.6f;
            int pileRows = Mathf.FloorToInt(clampedLen / pileStep);
            for (int r = 0; r <= pileRows; r++)
            {
                float pz = r * pileStep;
                for (int side = -1; side <= 1; side += 2)
                {
                    float px = side * (hw - 0.20f);
                    FoliageMeshes.AddCylinder(b, new Vector3(px, -4.40f, pz), new Vector3(px, 0.25f, pz),
                        0.24f, 0.20f, 6, chocDark, waferMid, false, false);
                    FoliageMeshes.AddCylinder(b, new Vector3(px, 0.24f, pz), new Vector3(px, 0.68f, pz),
                        0.19f, 0.19f, 6, candyRed, candyRed, false, false);
                    FoliageMeshes.AddCylinder(b, new Vector3(px, 0.68f, pz), new Vector3(px, 1.08f, pz),
                        0.19f, 0.17f, 6, icingWht, icingWht, true, false);

                    if (r < pileRows)
                    {
                        float nextZ = (r + 1) * pileStep;
                        float midZ = (pz + nextZ) * 0.5f;
                        GreenWorldMeshes.AddOrientedBeam(b, new Vector3(px, 0.88f, pz), new Vector3(px, 0.66f, midZ), 0.045f, 0.045f, Palette.Darker(taffyRope, 0.25f), taffyRope, Vector3.up);
                        GreenWorldMeshes.AddOrientedBeam(b, new Vector3(px, 0.66f, midZ), new Vector3(px, 0.88f, nextZ), 0.045f, 0.045f, Palette.Darker(taffyRope, 0.25f), taffyRope, Vector3.up);
                    }
                }
            }

            // Wide wafer T-head pier platform at the seaward tip.
            GreenWorldMeshes.AddAxisBox(b, -hw - 1.7f, hw + 1.7f, -0.10f, 0.16f, clampedLen - 2.6f, clampedLen + 3.4f, chocDark, waferMid, waferSun);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                FoliageMeshes.AddCylinder(b, new Vector3(sx * (hw + 1.3f), -4.40f, clampedLen + 3.0f),
                    new Vector3(sx * (hw + 1.3f), 1.15f, clampedLen + 3.0f), 0.24f, 0.20f, 6, chocDark, candyRed, true, false);
            }

            return b.ToMesh("WaferPier_" + Mathf.RoundToInt(clampedLen));
        }

        static Mesh BuildIsletBase(int variant, bool candyStyle)
        {
            var b = new SceneryMeshBuilder();
            int seed = (candyStyle ? 92100 : 92600) + variant * 313;

            Color wetBase, midCol, topCol;
            if (candyStyle)
            {
                wetBase = new Color(0.76f, 0.58f, 0.36f); // wet caramel sand
                midCol  = new Color(0.95f, 0.84f, 0.66f); // pastel biscuit beach sand
                topCol  = variant == 0
                    ? new Color(0.98f, 0.78f, 0.86f) // strawberry frosting crest
                    : (variant == 1 ? new Color(0.74f, 0.94f, 0.84f) : new Color(0.99f, 0.92f, 0.70f)); // mint or cream crest
            }
            else
            {
                wetBase = new Color(0.18f, 0.22f, 0.24f); // wet coastal tide granite
                midCol  = new Color(0.42f, 0.44f, 0.43f); // grey sea rock
                topCol  = variant == 1 ? new Color(0.32f, 0.52f, 0.28f) : new Color(0.40f, 0.58f, 0.30f); // temperate turf cap
            }

            const int segs = 10;
            float rx = variant == 0 ? 5.6f : (variant == 1 ? 6.8f : 4.8f);
            float rz = variant == 0 ? 4.8f : (variant == 1 ? 5.2f : 5.4f);
            float h  = variant == 0 ? 2.4f : (variant == 1 ? 3.2f : 2.1f);

            if (SceneryMeshBuilder.BakeSurfaces)
            {
                const int rSegs = 12;
                float[] yF = { -1.35f, -0.05f, 0.44f, 0.86f, 1.00f };
                float[] rS = {  1.48f,  1.20f, 0.96f, 0.77f, 0.56f };
                int rc = yF.Length;
                var rv = new Vector3[rc * rSegs];
                for (int r = 0; r < rc; r++)
                {
                    float y = yF[r] * h;
                    for (int j = 0; j < rSegs; j++)
                    {
                        float a = (j / (float)rSegs) * (Mathf.PI * 2f) + variant * 0.4f;
                        float jagged = candyStyle
                            ? (0.86f + 0.20f * Mathf.Sin(a * 3f + variant) + 0.14f * SceneryNoise.Hash(j * 7 + r * 13, seed, 5))
                            : (0.80f + 0.22f * Mathf.Abs(Mathf.Sin(a * 2.5f + variant)) + 0.22f * SceneryNoise.Hash(j * 9 + r * 11, seed, 9));
                        float yJit = r >= 1 && r <= 3 ? (SceneryNoise.Hash(j, seed + r * 17, 15) - 0.5f) * 0.26f : 0f;
                        rv[r * rSegs + j] = new Vector3(
                            Mathf.Cos(a) * rx * rS[r] * jagged,
                            y + yJit,
                            Mathf.Sin(a) * rz * rS[r] * jagged);
                    }
                }

                // Emit each vertical stratum with its own authentic photo surface & wet foot occlusion!
                for (int s = 0; s < rc - 1; s++)
                {
                    if (candyStyle)
                    {
                        int surf = s == 0 ? RealLook.BeachSand : (s == 1 ? RealLook.Biscuit : (s == 2 ? RealLook.Sponge : RealLook.Icing));
                        float tint = s == 3 ? 0.44f : 0.64f;
                        float shade = s == 0 ? 0.44f : (s == 1 ? 0.22f : 0.06f);
                        SetSurf(b, surf, tint, false, shade);
                    }
                    else
                    {
                        int surf = s == 0 ? RealLook.MossyRock : (s <= 2 ? RealLook.MossCliff : RealLook.Grass);
                        float tint = s == 3 ? 0.60f : 0.68f;
                        float shade = s == 0 ? 0.50f : (s == 1 ? 0.28f : (s == 2 ? 0.12f : 0.04f));
                        SetSurf(b, surf, tint, false, shade);
                    }
                    Color c0 = s == 0 ? wetBase : (s == 1 ? wetBase : (s == 2 ? midCol : topCol));
                    Color c1 = s == 0 ? wetBase : (s == 1 ? midCol : (s == 2 ? topCol : Palette.Lighter(topCol, 0.08f)));

                    for (int j = 0; j < rSegs; j++)
                    {
                        int jNext = (j + 1) % rSegs;
                        Vector3 a0 = rv[s * rSegs + j];
                        Vector3 b0 = rv[s * rSegs + jNext];
                        Vector3 a1 = rv[(s + 1) * rSegs + j];
                        Vector3 b1 = rv[(s + 1) * rSegs + jNext];
                        // Verified outward: a0=(+X), b0=(+Z), a1=(+X,+Y) -> Cross(a1-a0, b0-a0) = Cross(+Y, +Z) = +X OUTWARD!
                        b.AddFlatQuad(a0, a1, b1, b0, c0, c1, c1, c0);
                    }
                }

                // Cap dome with Icing/Meringue (candy) or Grass (temperate).
                SetSurf(b, candyStyle ? RealLook.Icing : RealLook.Grass, candyStyle ? 0.46f : 0.62f, false, 0.02f);
                Vector3 capC = new Vector3(0f, h * 1.12f, 0f);
                int topRing = (rc - 1) * rSegs;
                for (int j = 0; j < rSegs; j++)
                {
                    int jNext = (j + 1) % rSegs;
                    b.AddFlatTriangle(capC, rv[topRing + jNext], rv[topRing + j], Palette.Lighter(topCol, 0.08f), topCol, topCol);
                }

                if (candyStyle)
                {
                    // Biscuit crumb chunks & draped icing lobes along the shoreline.
                    for (int k = 0; k < 3; k++)
                    {
                        float a = k * 2.1f + variant * 0.9f;
                        Vector3 bp = new Vector3(Mathf.Cos(a) * rx * 0.78f, 0.28f, Mathf.Sin(a) * rz * 0.78f);
                        AddFracturedRock(b, bp, new Vector3(1.1f, 0.65f, 0.95f), seed + 200 + k * 19,
                            RealLook.Biscuit, 0.65f, wetBase, midCol, Palette.Lighter(midCol, 0.08f), 0.15f);
                    }
                }
                else
                {
                    // Craggy sea-rock boulder beside the islet + real coastal grass tufts (submesh 1 = RealLook.Leaves)!
                    float ra = variant * 1.9f + 0.6f;
                    AddFracturedRock(b, new Vector3(Mathf.Cos(ra) * rx * 0.85f, 0.35f, Mathf.Sin(ra) * rz * 0.85f),
                        new Vector3(1.85f, 1.35f, 1.55f), seed + 311, RealLook.MossyRock, 0.66f, wetBase, midCol, Palette.Lighter(midCol, 0.06f), 0.45f);

                    var rngG = new System.Random(seed + 401);
                    Vector3 normC = new Vector3(0f, -6f, 0f);
                    Color grassTint = new Color(0.76f, 0.84f, 0.68f);
                    for (int g = 0; g < 10; g++)
                    {
                        float ga = SceneryNoise.Range(rngG, 0f, Mathf.PI * 2f);
                        float gr = SceneryNoise.Range(rngG, 0.15f, 0.62f);
                        Vector3 foot = new Vector3(Mathf.Cos(ga) * rx * gr, h * Mathf.Lerp(1.06f, 0.82f, gr), Mathf.Sin(ga) * rz * gr);
                        float w = SceneryNoise.Range(rngG, 0.78f, 1.18f);
                        float th = SceneryNoise.Range(rngG, 0.55f, 0.95f);
                        int card = (g % 3 == 0) ? RealPlants.CardDryGrass : RealPlants.CardLongGrass;
                        for (int c = 0; c < 2; c++)
                        {
                            float ca = ga + c * 1.55f;
                            Vector3 side = new Vector3(Mathf.Cos(ca), 0f, Mathf.Sin(ca)) * w;
                            b.AddLeafCard(foot - Vector3.up * 0.08f, Vector3.up * th, side, card, grassTint, normC, 0f, 0.65f, 0.08f, bend: 1);
                        }
                    }
                }

                return b.ToMesh((candyStyle ? "CandyIslet_" : "TempIslet_") + variant);
            }

            float[] yFrac  = { -1.35f, -0.08f, 0.45f, 0.88f, 1.00f };
            float[] rScale = {  1.45f,  1.18f, 0.96f, 0.76f, 0.58f };
            Color[] stripBot = { wetBase, wetBase, midCol, topCol };
            Color[] stripTop = { wetBase, midCol,  topCol, Palette.Lighter(topCol, 0.10f) };

            int ringCount = yFrac.Length;
            int strips = ringCount - 1;
            var ringVerts = new Vector3[ringCount * segs];
            var botCols = new Color[strips * segs];
            var topCols = new Color[strips * segs];

            for (int r = 0; r < ringCount; r++)
            {
                float y = yFrac[r] * h;
                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f) + variant * 0.4f;
                    float lobe = 0.84f + 0.22f * Mathf.Sin(a * 3f + variant) + 0.14f * SceneryNoise.Hash(j * 7 + r * 13, seed, 5);
                    ringVerts[r * segs + j] = new Vector3(
                        Mathf.Cos(a) * rx * rScale[r] * lobe,
                        y,
                        Mathf.Sin(a) * rz * rScale[r] * lobe);
                }
            }
            for (int s = 0; s < strips; s++)
            {
                for (int j = 0; j < segs; j++)
                {
                    botCols[s * segs + j] = stripBot[s];
                    topCols[s * segs + j] = stripTop[s];
                }
            }

            b.AddStratifiedLoft(ringVerts, ringCount, segs, botCols, topCols,
                capTop: true, capCenter: new Vector3(0f, h * 1.12f, 0f),
                capCenterCol: Palette.Lighter(topCol, 0.12f), capEdgeCol: topCol, creaseCos: 0.72f);

            return b.ToMesh((candyStyle ? "CandyIslet_" : "TempIslet_") + variant);
        }

        static Mesh BuildTemperateHeadlandCliff(int variant, bool far)
        {
            var b = new SceneryMeshBuilder();
            int seed = 93100 + variant * 419 + (far ? 800 : 0);

            // Rugged dark slate coastal sea cliff crowned with lush temperate emerald-olive headland turf!
            Color tideWet   = new Color(0.16f, 0.20f, 0.22f);
            Color rockDark  = new Color(0.30f, 0.33f, 0.35f);
            Color rockMid   = new Color(0.44f, 0.46f, 0.47f);
            Color rockBand  = new Color(0.56f, 0.56f, 0.53f);
            Color turfEdge  = new Color(0.28f, 0.46f, 0.24f);
            Color turfMid   = new Color(0.36f, 0.56f, 0.28f);
            Color turfSun   = new Color(0.46f, 0.65f, 0.34f);

            int segs = far ? 9 : 13;
            float rx = variant == 0 ? 12.5f : (variant == 1 ? 15.0f : (variant == 2 ? 11.0f : 13.8f));
            float rz = variant == 0 ? 8.2f  : (variant == 1 ? 9.5f  : (variant == 2 ? 7.6f  : 8.8f));
            float height = variant == 0 ? 12.8f : (variant == 1 ? 16.5f : (variant == 2 ? 10.4f : 14.5f));

            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealHeadland(b, variant, far, rx, rz, seed);

            var poly = new Vector2[segs];
            for (int j = 0; j < segs; j++)
            {
                float a = (j / (float)segs) * (Mathf.PI * 2f) + variant * 0.32f;
                float lobe = 1.0f + 0.18f * Mathf.Sin(a * 3f + variant) + 0.10f * Mathf.Cos(a * 5f - variant);
                lobe *= 0.90f + 0.20f * SceneryNoise.Hash(j, seed, 11);
                poly[j] = new Vector2(Mathf.Cos(a) * rx * lobe, Mathf.Sin(a) * rz * lobe);
            }

            float[] yFrac   = { -0.32f, 0.04f, 0.28f, 0.55f, 0.78f, 0.91f, 1.00f };
            float[] rScale  = {  1.52f, 1.24f, 1.05f, 0.96f, 0.92f, 0.86f, 0.72f };
            Color[] stripBot = { tideWet, rockDark, rockMid,  rockDark, rockBand, turfEdge };
            Color[] stripTop = { rockDark, rockMid, rockBand, rockMid,  turfEdge, turfMid  };

            int ringCount = yFrac.Length;
            int strips = ringCount - 1;
            var ringVerts = new Vector3[ringCount * segs];
            var botCols = new Color[strips * segs];
            var topCols = new Color[strips * segs];

            for (int r = 0; r < ringCount; r++)
            {
                float y = yFrac[r] * height;
                for (int j = 0; j < segs; j++)
                {
                    float jr = 0.92f + 0.16f * SceneryNoise.Hash(r * 17 + j, seed, 23);
                    float yJit = r >= ringCount - 2 ? (SceneryNoise.Hash(j, seed, 37) - 0.5f) * 1.1f : 0f;
                    ringVerts[r * segs + j] = new Vector3(poly[j].x * rScale[r] * jr, y + yJit, poly[j].y * rScale[r] * jr);
                }
            }
            for (int s = 0; s < strips; s++)
            {
                for (int j = 0; j < segs; j++)
                {
                    botCols[s * segs + j] = stripBot[s];
                    topCols[s * segs + j] = stripTop[s];
                }
            }

            b.AddStratifiedLoft(ringVerts, ringCount, segs, botCols, topCols,
                capTop: true, capCenter: new Vector3(0f, height + 2.2f, 0f),
                capCenterCol: turfSun, capEdgeCol: turfMid, creaseCos: 0.70f);

            // Lower rocky cliff shoulder terrace on near cliffs for dramatic coastal silhouette.
            if (!far)
            {
                Vector3 shOff = new Vector3((variant % 2 == 0 ? 1f : -1f) * rx * 0.58f, -1.8f, rz * 0.26f);
                FoliageMeshes.AddOrganicCanopyLobe(b, shOff + Vector3.up * (height * 0.28f),
                    new Vector3(rx * 0.48f, height * 0.34f, rz * 0.54f),
                    segs: 8, rings: 2, noiseAmp: 0.18f, seed: seed + 173,
                    minY: -2.5f, maxY: height * 0.65f, tideWet, rockMid, turfMid);
            }

            return b.ToMesh((far ? "TempHeadlandFar_" : "TempHeadland_") + variant);
        }

        // ---- Real headland: a small piece of coast, steep on the weather side, sloping to the sea on the other --------

        static readonly float[] RealHeadPeak = { 12.2f, 15.5f, 9.95f, 13.6f };

        /// <summary>Outline (0..1.3), where the top ends (0..1) and how steep the side is, for one direction from the middle.</summary>
        static void RealHeadShape(int variant, float a, out float lobe, out float edge, out float steep)
        {
            float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            int s = 7700 + variant * 53;
            lobe = 1.06f + 0.52f * (SceneryNoise.Value2D(ca * 1.25f + 5.3f, sa * 1.25f + 9.1f, s) - 0.5f)
                         + 0.26f * (SceneryNoise.Value2D(ca * 3.4f + 2.7f, sa * 3.4f + 4.4f, s + 9) - 0.5f);
            float lee = 0.5f + 0.5f * Mathf.Cos(a - 0.9f - variant * 1.7f);   // 1 = the sheltered, sloping side
            float n = SceneryNoise.Value2D(ca * 2.1f + 8.8f, sa * 2.1f + 1.9f, s + 17) - 0.5f;
            steep = Mathf.Clamp01(1.12f - lee * 1.05f + n * 0.55f);
            edge = Mathf.Lerp(0.30f, 0.80f, steep) + n * 0.10f;
            if (variant == 2) edge = Mathf.Max(edge, 0.55f);                   // the lighthouse stands on this one
        }

        static float RealHeadProfile(int variant, float t, float edge, float steep, float x, float z)
        {
            float peak = RealHeadPeak[variant];
            float roll = (SceneryNoise.Fbm2D(x * 0.13f + 3.7f, z * 0.13f + 8.2f, 2, 7900 + variant) - 0.5f) * 2f;
            float bump = roll * (variant == 2 ? Mathf.Clamp01(t * 2.4f - 0.9f) : 1f) * 1.35f;
            float rim = peak * Mathf.Lerp(0.62f, 0.86f, steep);
            if (t <= edge)
            {
                float k = t / edge;
                return Mathf.Lerp(peak, rim, k * k) + bump;
            }
            float u = Mathf.Clamp01((t - edge) / (1f - edge));
            float down = Mathf.Lerp(Mathf.Pow(1f - u, 1.25f), 1f - SceneryNoise.SmoothStep(-0.15f, 1.0f, u), steep);
            float under = t > 1f ? (t - 1f) * 16f : 0f;
            return (rim + bump) * down - under;
        }

        /// <summary>Height of the real headland above its own foot, for standing trees on it.</summary>
        public static float RealHeadlandHeight(int variant, float x, float z)
        {
            variant = Mod(variant, 4);
            RealHeadSize(variant, out float rx, out float rz);
            float a = Mathf.Atan2(z / rz, x / rx);
            RealHeadShape(variant, a, out float lobe, out float edge, out float steep);
            float t = Mathf.Sqrt(x * x / (rx * rx) + z * z / (rz * rz)) / lobe;
            return RealHeadProfile(variant, t, edge, steep, x, z);
        }

        static void RealHeadSize(int variant, out float rx, out float rz)
        {
            rx = variant == 0 ? 12.5f : (variant == 1 ? 15.0f : (variant == 2 ? 11.0f : 13.8f));
            rz = variant == 0 ? 8.2f  : (variant == 1 ? 9.5f  : (variant == 2 ? 7.6f  : 8.8f));
        }

        static Mesh BuildRealHeadland(SceneryMeshBuilder b, int variant, bool far, float rx, float rz, int seed)
        {
            int segs = far ? 26 : 40;
            float[] inner = far ? new[] { 0f, 0.55f, 0.94f } : new[] { 0f, 0.34f, 0.66f, 0.95f };
            float[] outer = far ? new[] { 0.16f, 0.42f, 0.70f, 1.0f } : new[] { 0.10f, 0.26f, 0.42f, 0.58f, 0.75f, 0.90f, 1.0f };
            int rings = inner.Length + outer.Length + 1;

            var pos = new Vector3[rings * segs];
            var nrm = new Vector3[rings * segs];
            for (int j = 0; j < segs; j++)
            {
                float a = j / (float)segs * Mathf.PI * 2f;
                RealHeadShape(variant, a, out float lobe, out float edge, out float steep);
                Vector3 dir = new Vector3(Mathf.Cos(a) * rx, 0f, Mathf.Sin(a) * rz);
                Vector3 push = dir.normalized;
                for (int r = 0; r < rings; r++)
                {
                    float t = r < inner.Length ? inner[r] * edge
                            : r < rings - 1 ? edge + (1f - edge) * outer[r - inner.Length] : 1.22f;
                    Vector3 p = dir * (t * lobe);
                    p.y = RealHeadProfile(variant, t, edge, steep, p.x, p.z);
                    if (r >= inner.Length)
                    {
                        // Ledges and clefts of the cliff.
                        float cleft = SceneryNoise.Fbm3D(p.x * 0.42f, p.y * 0.16f, p.z * 0.42f, 2, seed) - 0.5f;
                        float ledge = SceneryNoise.Value2D(p.y * 0.62f + variant * 3.1f, a * 1.4f, seed + 31) - 0.5f;
                        float m = Mathf.Lerp(0.5f, 1f, steep) * (r == rings - 1 ? 0.5f : 1f);
                        p += push * ((cleft * 3.4f + ledge * 1.7f) * m);
                        p.y += cleft * 0.9f * (r == rings - 1 ? 0f : 1f);
                    }
                    pos[r * segs + j] = p;
                }
            }

            for (int r = 0; r < rings - 1; r++)
                for (int j = 0; j < segs; j++)
                {
                    int jn = (j + 1) % segs;
                    int o0 = (r + 1) * segs + j, i0 = r * segs + j, i1 = r * segs + jn, o1 = (r + 1) * segs + jn;
                    Vector3 n = Vector3.Cross(pos[i1] - pos[o0], pos[o1] - pos[i0]);
                    if (n.y < 0f && Vector3.Dot(n, pos[o0]) < 0f) n = -n;
                    nrm[o0] += n; nrm[i0] += n; nrm[i1] += n; nrm[o1] += n;
                }
            Vector3 topN = Vector3.zero;
            for (int j = 0; j < segs; j++) topN += nrm[j];
            for (int j = 0; j < segs; j++) nrm[j] = topN;

            Color wet = new Color(0.13f, 0.14f, 0.14f), rockA = new Color(0.27f, 0.27f, 0.26f), rockB = new Color(0.40f, 0.39f, 0.36f);
            Color turfA = new Color(0.17f, 0.21f, 0.11f), turfB = new Color(0.27f, 0.29f, 0.16f);
            Vector2 UvRock(int r, int j) { Vector3 p = pos[r * segs + j % segs]; return new Vector2(j / (float)segs * Mathf.PI * (rx + rz), p.y + r * 0.35f); }
            Vector2 UvTop(int r, int j) { Vector3 p = pos[r * segs + j % segs]; return new Vector2(p.x, p.z); }
            Color ColRock(int r, int j)
            {
                Vector3 p = pos[r * segs + j % segs];
                float k = SceneryNoise.Fbm3D(p.x * 0.3f, p.y * 0.7f, p.z * 0.3f, 2, seed + 71);
                return Color.Lerp(wet, Color.Lerp(rockA, rockB, k), Mathf.Clamp01((p.y - 0.5f) * 0.45f));
            }
            Color ColTop(int r, int j)
            {
                Vector3 p = pos[r * segs + j % segs];
                return Color.Lerp(turfA, turfB, SceneryNoise.Fbm2D(p.x * 0.35f, p.z * 0.35f, 2, seed + 83));
            }

            for (int r = 0; r < rings - 1; r++)
                for (int j = 0; j < segs; j++)
                {
                    int jn = j + 1, m = jn % segs;
                    int o0 = (r + 1) * segs + j, i0 = r * segs + j, i1 = r * segs + m, o1 = (r + 1) * segs + m;
                    float up = (nrm[o0].normalized.y + nrm[i0].normalized.y + nrm[i1].normalized.y + nrm[o1].normalized.y) * 0.25f;
                    float yMid = (pos[o0].y + pos[i0].y) * 0.5f;
                    bool turf = yMid > 1.7f && up > 0.70f + (SceneryNoise.Hash(r, j, seed) - 0.5f) * 0.12f;
                    if (turf)
                    {
                        SetSurf(b, RealLook.Grass, 0.50f, false, 0.05f);
                        b.AddSmoothQuadWithUV(pos[o0], pos[i0], pos[i1], pos[o1], nrm[o0], nrm[i0], nrm[i1], nrm[o1],
                            ColTop(r + 1, j), ColTop(r, j), ColTop(r, jn), ColTop(r + 1, jn),
                            UvTop(r + 1, j), UvTop(r, j), UvTop(r, jn), UvTop(r + 1, jn));
                    }
                    else
                    {
                        SetSurf(b, yMid < 1.7f ? RealLook.MossyRock : RealLook.MossCliff, 0.45f, false, 0.16f);
                        b.AddSmoothQuadWithUV(pos[o0], pos[i0], pos[i1], pos[o1], nrm[o0], nrm[i0], nrm[i1], nrm[o1],
                            ColRock(r + 1, j), ColRock(r, j), ColRock(r, jn), ColRock(r + 1, jn),
                            UvRock(r + 1, j), UvRock(r, j), UvRock(r, jn), UvRock(r + 1, jn));
                    }
                }

            if (!far)
            {
                // Boulders that fell from the cliff lie at its foot, half under water.
                for (int k = 0; k < 5; k++)
                {
                    float a = (k + SceneryNoise.Hash(k, seed, 3) * 0.8f) / 5f * Mathf.PI * 2f;
                    RealHeadShape(variant, a, out float lobe, out _, out _);
                    float s = 0.9f + 1.5f * SceneryNoise.Hash(k, seed, 5);
                    AddFracturedRock(b, new Vector3(Mathf.Cos(a) * rx * lobe * 1.06f, 0.15f * s, Mathf.Sin(a) * rz * lobe * 1.06f),
                        new Vector3(s * 1.25f, s * 0.85f, s), seed + 300 + k * 17, RealLook.MossyRock, 0.45f, wet, rockA, rockB, 0.8f);
                }
                // Wind-blown grass along the top.
                var rng = new System.Random(seed + 257);
                Vector3 low = new Vector3(0f, RealHeadPeak[variant] - 8f, 0f);
                for (int g = 0; g < 16; g++)
                {
                    float a = SceneryNoise.Range(rng, 0f, Mathf.PI * 2f);
                    RealHeadShape(variant, a, out float lobe, out float edge, out _);
                    float t = edge * SceneryNoise.Range(rng, variant == 2 ? 0.70f : 0.25f, 1.0f) * lobe;
                    Vector3 foot = new Vector3(Mathf.Cos(a) * rx * t, 0f, Mathf.Sin(a) * rz * t);
                    foot.y = RealHeadlandHeight(variant, foot.x, foot.z) - 0.12f;
                    float w = SceneryNoise.Range(rng, 0.8f, 1.3f), ga = SceneryNoise.Range(rng, 0f, Mathf.PI * 2f);
                    b.AddLeafCard(foot, Vector3.up * SceneryNoise.Range(rng, 0.55f, 1.0f), new Vector3(Mathf.Cos(ga), 0f, Mathf.Sin(ga)) * w,
                        g % 3 == 0 ? RealPlants.CardDryGrass : RealPlants.CardLongGrass, new Color(0.52f, 0.56f, 0.44f), low, 0f, 0.62f, 0.10f, bend: 1);
                }
            }
            SetSurf(b, 0);
            return b.ToMesh((far ? "TempHeadlandFar_" : "TempHeadland_") + variant);
        }

        static Mesh BuildCoastalPine(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 94100 + variant * 211;
            Color barkDark = new Color(0.24f, 0.17f, 0.12f);
            Color barkMid  = new Color(0.40f, 0.30f, 0.22f);
            Color leafDark = new Color(0.11f, 0.25f, 0.16f);
            Color leafMid  = new Color(0.18f, 0.38f, 0.22f);
            Color leafSun  = new Color(0.29f, 0.52f, 0.29f);

            float h = variant == 0 ? 9.5f : (variant == 1 ? 11.4f : 8.2f);
            float leanX = variant == 1 ? 0.85f : (variant == 2 ? -0.65f : 0.45f);
            float leanZ = variant == 0 ? 0.32f : -0.28f;

            if (SceneryMeshBuilder.BakeSurfaces)
            {
                // Real wind-sculpted coastal pine: wrapped Bark leaning trunk & gnarled boughs + real pine-needle leaf cards (submesh 1)!
                var rngP = new System.Random(seed + 19);
                SetSurf(b, RealLook.Bark, 0.68f, false, 0.16f);
                var rTrunkPts = new[]
                {
                    new Vector3(0f, -0.55f, 0f),
                    new Vector3(leanX * 0.18f, h * 0.24f, leanZ * 0.18f),
                    new Vector3(leanX * 0.56f, h * 0.52f, leanZ * 0.56f),
                    new Vector3(leanX * 0.92f, h * 0.78f, leanZ * 0.88f),
                    new Vector3(leanX * 1.02f, h * 0.90f, leanZ * 0.96f)
                };
                var rTrunkRads = new[] { 0.48f, 0.35f, 0.25f, 0.15f, 0.08f };
                AddWrappedLimb(b, rTrunkPts, rTrunkRads, 6, barkDark, barkMid, seed + 5, 0.09f, true);

                // Exposed gnarled surface roots gripping the cliff edge.
                for (int rt = 0; rt < 3; rt++)
                {
                    float ra = rt * 2.1f + variant * 0.8f;
                    Vector3 rd = new Vector3(Mathf.Cos(ra), 0f, Mathf.Sin(ra));
                    AddWrappedLimb(b,
                        new[] { new Vector3(0f, 0.35f, 0f), rd * 0.55f + Vector3.up * 0.05f, rd * 1.15f - Vector3.up * 0.42f },
                        new[] { 0.20f, 0.14f, 0.06f }, 4, barkDark, barkMid, seed + 21 + rt, 0.08f, true);
                }

                // 5 wind-swept primary limbs holding tiered pine boughs.
                Vector3[] boughTips = new Vector3[6];
                boughTips[0] = rTrunkPts[4] + Vector3.up * 0.45f;
                for (int br = 0; br < 5; br++)
                {
                    float u = Mathf.Lerp(0.46f, 0.82f, br / 4f);
                    Vector3 start = new Vector3(leanX * u * 1.05f, h * u, leanZ * u * 0.95f);
                    float az = br * 1.38f + variant * 0.7f;
                    // Push outer boughs subtly along leanX to read as salt-wind sculpted.
                    Vector3 dir = new Vector3(Mathf.Cos(az) + leanX * 0.45f, 0.26f, Mathf.Sin(az) + leanZ * 0.35f).normalized;
                    float len = Mathf.Lerp(2.45f, 1.55f, br / 4f);
                    Vector3 mid = start + dir * (len * 0.54f) + Vector3.up * 0.18f;
                    Vector3 tip = start + dir * len + Vector3.up * 0.10f;
                    AddWrappedLimb(b, new[] { start, mid, tip }, new[] { 0.16f, 0.11f, 0.05f }, 4, barkDark, barkMid, seed + 60 + br * 13, 0.07f, true);
                    boughTips[br + 1] = tip;
                }

                // Layered pine-needle cards (CardPineTuft = 2, submesh 1 = RealLook.Leaves) around each bough pad.
                Vector3 normCenter = new Vector3(leanX * 0.78f, h * 0.64f, leanZ * 0.72f);
                Color pineDark = new Color(0.54f, 0.64f, 0.56f);
                Color pineMid  = new Color(0.72f, 0.82f, 0.68f);
                Color pineSun  = new Color(0.86f, 0.94f, 0.78f);

                for (int k = 0; k < boughTips.Length; k++)
                {
                    Vector3 pad = boughTips[k];
                    int tufts = k == 0 ? 9 : 7;
                    float padRad = k == 0 ? 1.55f : 1.35f;
                    for (int t = 0; t < tufts; t++)
                    {
                        float a = (t / (float)tufts) * (Mathf.PI * 2f) + SceneryNoise.Range(rngP, -0.35f, 0.35f);
                        float rr = SceneryNoise.Range(rngP, 0.15f, padRad);
                        float dy = SceneryNoise.Range(rngP, -0.32f, 0.55f);
                        Vector3 foot = pad + new Vector3(Mathf.Cos(a) * rr, dy, Mathf.Sin(a) * rr);
                        float cw = SceneryNoise.Range(rngP, 1.35f, 1.95f);
                        float ch = SceneryNoise.Range(rngP, 1.05f, 1.55f);
                        Vector3 outDir = new Vector3(Mathf.Cos(a), SceneryNoise.Range(rngP, 0.25f, 0.72f), Mathf.Sin(a)).normalized;
                        Vector3 upVec = outDir * ch;
                        Vector3 sideVec = Vector3.Cross(Vector3.up, outDir);
                        if (sideVec.sqrMagnitude < 0.05f) sideVec = Vector3.right;
                        sideVec = sideVec.normalized * cw;

                        float ht = Mathf.Clamp01((foot.y - h * 0.45f) / (h * 0.55f));
                        Color c = ht > 0.62f ? Color.Lerp(pineMid, pineSun, (ht - 0.62f) / 0.38f)
                                             : Color.Lerp(pineDark, pineMid, ht / 0.62f);
                        b.AddLeafCard(foot, upVec, sideVec, RealPlants.CardPineTuft, c, normCenter,
                            swayFoot: 0.18f, swayTop: 0.64f, shade: Mathf.Lerp(0.22f, 0.03f, ht), bend: 0);
                    }
                }

                return b.ToMesh("CoastalPine_" + variant);
            }

            // Smooth curved wind-swept coastal pine trunk + 2 angled branches (68 tris, alpha = 1).
            var trunkPts = new[]
            {
                new Vector3(0f, -0.50f, 0f),
                new Vector3(leanX * 0.22f, h * 0.26f, leanZ * 0.22f),
                new Vector3(leanX * 0.62f, h * 0.54f, leanZ * 0.62f),
                new Vector3(leanX, h * 0.80f, leanZ)
            };
            var trunkRads = new[] { 0.46f, 0.34f, 0.24f, 0.13f };
            FoliageMeshes.AddSmoothTaperedLimb(b, trunkPts, trunkRads, segs: 6, barkMid, barkDark, seed,
                shadeTopUnderCanopy: true, capTip: false);

            Vector3 fork = trunkPts[2];
            FoliageMeshes.AddSmoothTaperedLimb(b,
                new[] { fork, fork + new Vector3(leanX * 0.55f + 0.85f, h * 0.12f, 0.45f), fork + new Vector3(leanX * 0.85f + 1.55f, h * 0.18f, 0.72f) },
                new[] { 0.18f, 0.12f, 0.06f }, segs: 4, barkMid, barkDark, seed + 41, shadeTopUnderCanopy: true, capTip: false);
            FoliageMeshes.AddSmoothTaperedLimb(b,
                new[] { fork + Vector3.up * 0.45f, fork + new Vector3(-0.75f, h * 0.16f, -0.55f), fork + new Vector3(-1.35f, h * 0.24f, -0.88f) },
                new[] { 0.16f, 0.11f, 0.05f }, segs: 4, barkMid, barkDark, seed + 79, shadeTopUnderCanopy: true, capTip: false);

            // 7 varied-size smooth wind-sculpted umbrella pine bough clusters (7 x 80 = 560 tris -> 628 tris total <= 900)!
            Vector3 crownCenter = new Vector3(leanX * 0.82f, h * 0.72f, leanZ * 0.75f);
            Vector3 crownRadii = new Vector3(3.8f, h * 0.36f, 3.6f);
            float minY = h * 0.36f;
            float maxY = h * 1.06f;

            Vector3[] offsets =
            {
                new Vector3(leanX * 0.92f, h * 0.88f, leanZ * 0.82f),                         // high sunlit crown umbrella
                new Vector3(leanX * 0.98f + 1.65f, h * 0.72f, leanZ * 0.65f + 0.85f),         // wind-pushed outer bough
                new Vector3(leanX * 0.62f - 1.55f, h * 0.76f, leanZ * 0.60f - 0.95f),         // counter-shoulder bough
                new Vector3(leanX * 0.78f + 0.45f, h * 0.66f, leanZ * 0.85f - 1.55f),         // mid back-side cushion
                new Vector3(leanX * 0.72f - 0.55f, h * 0.62f, leanZ * 0.75f + 1.48f),         // mid front-side cushion
                new Vector3(leanX * 0.50f + 1.40f, h * 0.48f, leanZ * 0.45f - 0.45f),         // low coastal wind-swept skirt
                new Vector3(leanX * 0.88f - 0.35f, h * 0.96f, leanZ * 0.80f + 0.30f)          // top sunlit crest puff
            };
            Vector3[] rads =
            {
                new Vector3(2.45f, 1.15f, 2.30f),
                new Vector3(1.95f, 0.92f, 1.82f),
                new Vector3(1.78f, 0.88f, 1.72f),
                new Vector3(1.65f, 0.84f, 1.58f),
                new Vector3(1.58f, 0.82f, 1.52f),
                new Vector3(1.82f, 0.78f, 1.68f),
                new Vector3(1.32f, 0.72f, 1.28f)
            };

            for (int k = 0; k < offsets.Length; k++)
            {
                FoliageMeshes.AddSmoothCrownLobe(b, offsets[k], rads[k],
                    highDetail: true, scallopAmp: 0.16f, seed: seed + k * 53,
                    crownCenter, crownRadii, minY, maxY,
                    swayMinY: h * 0.34f, swayMaxY: maxY, maxSwayWeight: 0.82f,
                    leafDark, leafMid, leafSun);
            }

            return b.ToMesh("CoastalPine_" + variant);
        }

        static Mesh BuildMooredBoat(int variant)
        {
            var b = new SceneryMeshBuilder();
            // Crafted wooden harbour trawler / coastal fishing boat / mast skiff — ZERO flags, ZERO letters/numbers!
            Color hullBot = variant == 0
                ? new Color(0.16f, 0.28f, 0.42f) // navy hull
                : (variant == 1 ? new Color(0.72f, 0.20f, 0.18f) : new Color(0.18f, 0.42f, 0.34f)); // harbour red or forest green
            Color hullTop = new Color(0.92f, 0.91f, 0.86f);
            Color deckCol = new Color(0.68f, 0.54f, 0.36f);
            Color deckDk  = new Color(0.42f, 0.31f, 0.19f);
            Color cabinCol = new Color(0.90f, 0.90f, 0.87f);
            Color roofCol  = variant == 1 ? new Color(0.22f, 0.34f, 0.46f) : new Color(0.74f, 0.26f, 0.20f);
            Color windowDk = new Color(0.14f, 0.19f, 0.24f);
            Color mastCol  = new Color(0.56f, 0.44f, 0.28f);

            float halfL = variant == 0 ? 4.4f : (variant == 1 ? 3.8f : 3.2f);
            float halfW = variant == 0 ? 1.55f : 1.32f;

            if (SceneryMeshBuilder.BakeSurfaces)
            {
                int seed = 94500 + variant * 83;
                Color antiFoul = new Color(0.28f, 0.14f, 0.13f);
                Color fenderDk = new Color(0.16f, 0.16f, 0.18f);
                Color ropeCol  = new Color(0.76f, 0.68f, 0.54f);
                Color rustCol  = new Color(0.46f, 0.32f, 0.24f);

                // Wet dark antifouling lower hull + weathered lapstrake Planks topsides + timber gunwale rail.
                SetSurf(b, RealLook.Planks, 0.36f, false, 0.45f);
                GreenWorldMeshes.AddAxisBox(b, -halfW, halfW, -0.55f, 0.14f, -halfL * 0.85f, halfL * 0.42f, Palette.Darker(antiFoul, 0.25f), antiFoul, deckDk, includeBottom: false);
                SetSurf(b, RealLook.Planks, 0.34f, false, 0.14f);
                GreenWorldMeshes.AddAxisBox(b, -halfW * 1.05f, halfW * 1.05f, 0.13f, 0.70f, -halfL * 0.87f, halfL * 0.42f, hullBot, hullTop, deckCol);

                // Pointed bow prow with flared sheer & stem post.
                Vector3 bowBotR = new Vector3(0f, -0.45f, halfL * 1.12f);
                Vector3 bowTopR = new Vector3(0f, 0.86f, halfL * 1.18f);
                Vector3 lBotR = new Vector3(-halfW, -0.50f, halfL * 0.42f);
                Vector3 rBotR = new Vector3(halfW, -0.50f, halfL * 0.42f);
                Vector3 lTopR = new Vector3(-halfW * 1.05f, 0.70f, halfL * 0.42f);
                Vector3 rTopR = new Vector3(halfW * 1.05f, 0.70f, halfL * 0.42f);
                b.AddFlatQuad(lBotR, bowBotR, bowTopR, lTopR, hullBot, hullBot, hullTop, hullTop);
                b.AddFlatQuad(bowBotR, rBotR, rTopR, bowTopR, hullBot, hullBot, hullTop, hullTop);
                SetSurf(b, RealLook.Planks, 0.62f, false, 0.08f);
                b.AddFlatTriangle(lTopR, bowTopR, rTopR, deckCol, deckCol, deckCol);

                // Individual weathered planked deck boards + gunwale cap rails + hanging rubber/leather fenders!
                AddPlankDeck(b, -halfW * 0.96f, halfW * 0.96f, 0.72f, -halfL * 0.82f, halfL * 0.40f, false, 0.28f, 0.025f, 0.06f, deckDk, deckCol, Palette.Lighter(deckCol, 0.08f), seed + 7, 0.04f);
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    SetSurf(b, RealLook.Planks, 0.58f, false, 0.10f);
                    GreenWorldMeshes.AddAxisBox(b, sx * halfW - 0.08f, sx * halfW + 0.08f, 0.70f, 0.84f, -halfL * 0.86f, halfL * 0.42f, deckDk, mastCol, deckCol);
                    // Hanging harbour bumpers along port & starboard flanks.
                    SetSurf(b, RealLook.Leather, 0.42f, false, 0.22f);
                    for (int fd = 0; fd < 3; fd++)
                    {
                        float fz = Mathf.Lerp(-halfL * 0.58f, halfL * 0.20f, fd / 2f);
                        AddWrappedCylinder(b, new Vector3(sx * (halfW * 1.09f), 0.16f, fz), new Vector3(sx * (halfW * 1.09f), 0.64f, fz), 0.10f, 0.10f, 6, fenderDk, fenderDk, true, true);
                    }
                }

                // Iron mooring bollards at bow & stern.
                SetSurf(b, RealLook.RustMetal, 0.58f, false, 0.20f);
                AddWrappedCylinder(b, new Vector3(0f, 0.72f, halfL * 0.82f), new Vector3(0f, 1.02f, halfL * 0.82f), 0.09f, 0.11f, 6, fenderDk, rustCol, true, false);
                AddWrappedCylinder(b, new Vector3(-halfW * 0.72f, 0.72f, -halfL * 0.72f), new Vector3(-halfW * 0.72f, 0.98f, -halfL * 0.72f), 0.08f, 0.09f, 6, fenderDk, rustCol, true, false);

                if (variant < 2)
                {
                    float cw = halfW * 0.68f;
                    // Weathered painted wheelhouse + overhanging roof brow + framed bridge windows!
                    SetSurf(b, RealLook.WornPlaster, 0.42f, false, 0.10f);
                    GreenWorldMeshes.AddAxisBox(b, -cw, cw, 0.70f, 2.26f, -halfL * 0.35f, halfL * 0.28f, Palette.Darker(cabinCol, 0.22f), cabinCol, cabinCol);
                    SetSurf(b, RealLook.RustMetal, 0.32f, false, 0.12f);
                    GreenWorldMeshes.AddAxisBox(b, -cw * 1.12f, cw * 1.12f, 2.22f, 2.48f, -halfL * 0.44f, halfL * 0.40f, Palette.Darker(roofCol, 0.26f), roofCol, roofCol, includeBottom: true);

                    AddFramedWindow(b, new Vector3(0f, 1.72f, halfL * 0.28f), Vector3.right, Vector3.up, Vector3.forward, cw * 1.56f, 0.56f, mastCol, windowDk, deckDk, RealLook.Planks, RealLook.Planks, 0.52f);
                    for (int sx = -1; sx <= 1; sx += 2)
                        AddFramedWindow(b, new Vector3(sx * cw, 1.72f, -halfL * 0.04f), new Vector3(0f, 0f, -sx), Vector3.up, new Vector3(sx, 0f, 0f), halfL * 0.42f, 0.52f, mastCol, windowDk, deckDk, RealLook.Planks, RealLook.Planks, 0.52f);

                    // Rusted exhaust stack, bare derrick mast & taut cables (strictly zero flags!).
                    SetSurf(b, RealLook.RustMetal, 0.62f, false, 0.22f);
                    AddWrappedCylinder(b, new Vector3(cw * 0.65f, 2.42f, -halfL * 0.22f), new Vector3(cw * 0.65f, 3.35f, -halfL * 0.26f), 0.10f, 0.09f, 6, fenderDk, rustCol, true, false);
                    SetSurf(b, RealLook.Bark, 0.60f, false, 0.12f);
                    AddWrappedCylinder(b, new Vector3(0f, 2.42f, -0.25f), new Vector3(0f, 4.48f, -0.35f), 0.085f, 0.052f, 6, deckDk, mastCol, true, false);
                    // Slanted cargo boom over the aft deck with its stay, and a forestay to the bow. Never a crossbar:
                    // on top of a white cabin that reads as a cross.
                    AddWrappedCylinder(b, new Vector3(0f, 2.62f, -0.30f), new Vector3(0f, 3.72f, -halfL * 0.72f), 0.060f, 0.040f, 6, deckDk, mastCol, true, true);
                    GreenWorldMeshes.AddOrientedBeam(b, new Vector3(0f, 4.40f, -0.35f), new Vector3(0f, 3.70f, -halfL * 0.71f), 0.012f, 0.012f, fenderDk, rustCol, Vector3.up);
                    GreenWorldMeshes.AddOrientedBeam(b, new Vector3(0f, 4.40f, -0.33f), new Vector3(0f, 0.92f, halfL * 1.10f), 0.012f, 0.012f, fenderDk, rustCol, Vector3.up);

                    // Aft deck wooden fish crates & coiled hemp rope + draped net!
                    SetSurf(b, RealLook.Planks, 0.62f, false, 0.14f);
                    GreenWorldMeshes.AddAxisBox(b, -halfW * 0.68f, -halfW * 0.12f, 0.72f, 1.32f, -halfL * 0.74f, -halfL * 0.44f, deckDk, deckCol, Palette.Lighter(deckCol, 0.08f));
                    SetSurf(b, RealLook.Linen, 0.58f, false, 0.16f);
                    AddWrappedCylinder(b, new Vector3(halfW * 0.45f, 0.72f, -halfL * 0.58f), new Vector3(halfW * 0.45f, 0.96f, -halfL * 0.58f), 0.34f, 0.30f, 8, Palette.Darker(ropeCol, 0.20f), ropeCol, true, false);
                }
                else
                {
                    // Coastal timber skiff/sailboat with bare Bark mast, furled Linen sail & wooden thwarts (zero flags!).
                    SetSurf(b, RealLook.Planks, 0.62f, false, 0.12f);
                    GreenWorldMeshes.AddAxisBox(b, -halfW * 0.88f, halfW * 0.88f, 0.52f, 0.64f, -halfL * 0.28f, -halfL * 0.08f, deckDk, mastCol, deckCol);
                    SetSurf(b, RealLook.Bark, 0.62f, false, 0.12f);
                    AddWrappedCylinder(b, new Vector3(0f, 0.68f, 0.20f), new Vector3(0f, 5.45f, 0.20f), 0.095f, 0.055f, 6, deckDk, mastCol, true, false);
                    // Furled canvas sail bundled along the wooden boom.
                    SetSurf(b, RealLook.Linen, 0.58f, false, 0.10f);
                    AddWrappedCylinder(b, new Vector3(0f, 1.56f, 0.16f), new Vector3(0f, 1.62f, -halfL * 0.78f), 0.14f, 0.11f, 7, Palette.Darker(hullTop, 0.18f), hullTop, true, true, 0.06f, seed + 41);
                    // Coiled bow mooring rope.
                    AddWrappedCylinder(b, new Vector3(0f, 0.72f, halfL * 0.52f), new Vector3(0f, 0.90f, halfL * 0.52f), 0.28f, 0.24f, 7, Palette.Darker(ropeCol, 0.22f), ropeCol, true, false);
                }

                return b.ToMesh("MooredBoat_" + variant);
            }

            // Tapered hull body box + pointed prow wedge.
            GreenWorldMeshes.AddAxisBox(b, -halfW, halfW, -0.55f, 0.15f, -halfL * 0.85f, halfL * 0.42f, Palette.Darker(hullBot, 0.28f), hullBot, deckDk, includeBottom: false);
            GreenWorldMeshes.AddAxisBox(b, -halfW * 1.04f, halfW * 1.04f, 0.14f, 0.68f, -halfL * 0.86f, halfL * 0.42f, hullBot, hullTop, deckCol);

            // Pointed bow prow (verified outward port/starboard/top winding).
            Vector3 bowBot = new Vector3(0f, -0.45f, halfL * 1.12f);
            Vector3 bowTop = new Vector3(0f,  0.82f, halfL * 1.18f);
            Vector3 lBot   = new Vector3(-halfW, -0.50f, halfL * 0.42f);
            Vector3 rBot   = new Vector3( halfW, -0.50f, halfL * 0.42f);
            Vector3 lTop   = new Vector3(-halfW * 1.04f, 0.68f, halfL * 0.42f);
            Vector3 rTop   = new Vector3( halfW * 1.04f, 0.68f, halfL * 0.42f);
            b.AddFlatQuad(lBot, bowBot, bowTop, lTop, hullBot, hullBot, hullTop, hullTop);
            b.AddFlatQuad(bowBot, rBot, rTop, bowTop, hullBot, hullBot, hullTop, hullTop);
            b.AddFlatTriangle(lTop, bowTop, rTop, deckCol, deckCol, deckCol);

            // Wooden wheelhouse cabin on trawler variants (0 and 1); plain timber mast & boom on variant 2 (zero flags!).
            if (variant < 2)
            {
                float cw = halfW * 0.68f;
                GreenWorldMeshes.AddAxisBox(b, -cw, cw, 0.65f, 2.25f, -halfL * 0.35f, halfL * 0.28f, Palette.Darker(cabinCol, 0.22f), cabinCol, cabinCol);
                GreenWorldMeshes.AddAxisBox(b, -cw * 1.08f, cw * 1.08f, 2.20f, 2.46f, -halfL * 0.42f, halfL * 0.35f, Palette.Darker(roofCol, 0.25f), roofCol, roofCol);
                // Dark wheelhouse bridge windows.
                GreenWorldMeshes.AddAxisBox(b, -cw * 0.82f, cw * 0.82f, 1.48f, 1.98f, halfL * 0.24f, halfL * 0.31f, windowDk, windowDk, windowDk);
                // Plain radio/derrick mast (no pennant/flag!).
                FoliageMeshes.AddCylinder(b, new Vector3(0f, 2.40f, -0.25f), new Vector3(0f, 4.45f, -0.35f), 0.08f, 0.05f, 5, deckDk, mastCol, true, false);
                // Slanted cargo boom over the aft deck (a crossbar would look like a cross).
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(0f, 2.62f, -0.30f), new Vector3(0f, 3.72f, -halfL * 0.72f), 0.05f, 0.05f, deckDk, mastCol, Vector3.right);
            }
            else
            {
                // Coastal sailboat hull with plain bare mast & boom + furled canvas roll (zero flags!).
                FoliageMeshes.AddCylinder(b, new Vector3(0f, 0.65f, 0.20f), new Vector3(0f, 5.45f, 0.20f), 0.09f, 0.055f, 6, deckDk, mastCol, true, false);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(0f, 1.55f, 0.20f), new Vector3(0f, 1.62f, -halfL * 0.78f), 0.07f, 0.07f, deckDk, hullTop, Vector3.up);
            }

            return b.ToMesh("MooredBoat_" + variant);
        }

        static Mesh BuildHarbourCottage(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color stoneBase = new Color(0.36f, 0.38f, 0.40f);
            Color wallCol   = variant == 0 ? new Color(0.86f, 0.85f, 0.80f) : new Color(0.68f, 0.72f, 0.74f);
            Color wallShd   = Palette.Darker(wallCol, 0.24f);
            Color slateDk   = new Color(0.20f, 0.24f, 0.30f);
            Color slateMid  = new Color(0.32f, 0.37f, 0.44f);
            Color trimCol   = variant == 0 ? new Color(0.18f, 0.34f, 0.48f) : new Color(0.64f, 0.22f, 0.18f);
            Color winWarm   = new Color(0.92f, 0.78f, 0.44f); // cozy lit cottage window tint

            float hw = variant == 0 ? 3.6f : 4.2f;
            float hd = variant == 0 ? 2.8f : 3.1f;
            float wallH = 3.4f;
            float peakH = 5.9f;

            if (SceneryMeshBuilder.BakeSurfaces)
            {
                Color stoneDk = Palette.Darker(stoneBase, 0.28f);
                Color timberDk = new Color(0.28f, 0.20f, 0.14f);
                Color timberMid = new Color(0.46f, 0.34f, 0.22f);
                Color terraCol = new Color(0.68f, 0.36f, 0.24f);

                // Wet StoneBlock coastal seawall plinth sunk -2.2 m + stone entrance step.
                SetSurf(b, RealLook.StoneBlock, 0.65f, false, 0.42f);
                GreenWorldMeshes.AddAxisBox(b, -hw - 0.26f, hw + 0.26f, -2.20f, 0.15f, -hd - 0.26f, hd + 0.26f, stoneDk, stoneBase, stoneBase);
                SetSurf(b, RealLook.StoneBlock, 0.62f, false, 0.18f);
                GreenWorldMeshes.AddAxisBox(b, -hw - 0.20f, hw + 0.20f, 0.14f, 0.56f, -hd - 0.20f, hd + 0.20f, stoneDk, stoneBase, Palette.Lighter(stoneBase, 0.08f));
                GreenWorldMeshes.AddAxisBox(b, -0.78f, 0.78f, 0.24f, 0.52f, hd + 0.18f, hd + 0.68f, stoneDk, stoneBase, Palette.Lighter(stoneBase, 0.08f));

                // Weathered coastal WornPlaster/Plaster cottage walls + projecting StoneBlock corner quoins.
                SetSurf(b, variant == 0 ? RealLook.WornPlaster : RealLook.Plaster, 0.52f, false, 0.10f);
                GreenWorldMeshes.AddAxisBox(b, -hw, hw, 0.52f, wallH, -hd, hd, wallShd, wallCol, wallCol);
                SetSurf(b, RealLook.StoneBlock, 0.60f, false, 0.14f);
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        for (int q = 0; q < 4; q++)
                        {
                            float qy0 = 0.56f + q * 0.70f;
                            float qx = (q & 1) == 0 ? 0.34f : 0.22f;
                            float qz = (q & 1) == 0 ? 0.22f : 0.34f;
                            GreenWorldMeshes.AddAxisBox(b, sx * hw - qx * 0.5f, sx * hw + qx * 0.5f, qy0, qy0 + 0.64f,
                                sz * hd - qz * 0.5f, sz * hd + qz * 0.5f, stoneDk, stoneBase, Palette.Lighter(stoneBase, 0.06f));
                        }
                    }
                }

                // Deeply framed timber front door + stone lintel.
                SetSurf(b, RealLook.StoneBlock, 0.62f, false, 0.16f);
                GreenWorldMeshes.AddAxisBox(b, -0.76f, 0.76f, 2.42f, 2.66f, hd - 0.04f, hd + 0.16f, stoneDk, stoneBase, stoneBase);
                SetSurf(b, RealLook.Planks, 0.36f, false, 0.18f);
                GreenWorldMeshes.AddAxisBox(b, -0.60f, 0.60f, 0.52f, 2.44f, hd - 0.04f, hd + 0.10f, Palette.Darker(trimCol, 0.26f), trimCol, trimCol);
                GreenWorldMeshes.AddAxisBox(b, -0.48f, 0.48f, 0.56f, 2.34f, hd + 0.06f, hd + 0.13f, Palette.Darker(trimCol, 0.30f), Palette.Lighter(trimCol, 0.08f), trimCol);

                // Framed mullioned front & side windows with stone sills & slatted Planks shutters!
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    float wx = sx * (hw * 0.58f);
                    AddFramedWindow(b, new Vector3(wx, 1.88f, hd), Vector3.right, Vector3.up, Vector3.forward, 1.06f, 0.98f, wallCol, winWarm, stoneBase, RealLook.Planks, RealLook.StoneBlock, 0.38f);
                    // Side shutter flaps.
                    SetSurf(b, RealLook.Planks, 0.36f, false, 0.14f);
                    for (int sh = -1; sh <= 1; sh += 2)
                        GreenWorldMeshes.AddAxisBox(b, wx + sh * 0.68f - 0.16f, wx + sh * 0.68f + 0.16f, 1.38f, 2.36f, hd - 0.02f, hd + 0.10f, Palette.Darker(trimCol, 0.26f), trimCol, trimCol);
                }
                AddFramedWindow(b, new Vector3(hw, 1.88f, 0f), Vector3.back, Vector3.up, Vector3.right, 1.02f, 0.94f, wallCol, winWarm, stoneBase, RealLook.Planks, RealLook.StoneBlock, 0.38f);
                AddFramedWindow(b, new Vector3(-hw, 1.88f, 0f), Vector3.forward, Vector3.up, Vector3.left, 1.02f, 0.94f, wallCol, winWarm, stoneBase, RealLook.Planks, RealLook.StoneBlock, 0.38f);

                // Front & back plaster gable triangles (shaded under roof overhang).
                SetSurf(b, variant == 0 ? RealLook.WornPlaster : RealLook.Plaster, 0.52f, false, 0.18f);
                b.AddFlatTriangle(new Vector3(hw, wallH, hd), new Vector3(0f, peakH, hd), new Vector3(-hw, wallH, hd), wallShd, wallCol, wallShd);
                b.AddFlatTriangle(new Vector3(-hw, wallH, -hd), new Vector3(0f, peakH, -hd), new Vector3(hw, wallH, -hd), wallShd, wallCol, wallShd);

                // Overhanging steep slate-tinted RoofTile gable roof + shadowed Planks soffit + timber bargeboards & ridge!
                float eaveXR = hw + 0.60f;
                float eaveYR = wallH - 0.38f;
                float z0R = -hd - 0.50f;
                float z1R = hd + 0.50f;
                SetSurf(b, RealLook.RoofTile, 0.36f, false, 0.08f);
                b.AddFlatQuad(new Vector3(-eaveXR, eaveYR, z0R), new Vector3(-eaveXR, eaveYR, z1R), new Vector3(0f, peakH + 0.16f, z1R), new Vector3(0f, peakH + 0.16f, z0R), slateDk, slateDk, slateMid, slateMid);
                b.AddFlatQuad(new Vector3(0f, peakH + 0.16f, z0R), new Vector3(0f, peakH + 0.16f, z1R), new Vector3(eaveXR, eaveYR, z1R), new Vector3(eaveXR, eaveYR, z0R), slateMid, slateMid, slateDk, slateDk);
                // Shadowed roof overhang underside.
                SetSurf(b, RealLook.Planks, 0.60f, false, 0.40f);
                b.AddFlatQuad(new Vector3(-eaveXR, eaveYR - 0.16f, z0R), new Vector3(0f, peakH, z0R), new Vector3(0f, peakH, z1R), new Vector3(-eaveXR, eaveYR - 0.16f, z1R), timberDk, timberDk, timberDk, timberDk);
                b.AddFlatQuad(new Vector3(0f, peakH, z0R), new Vector3(eaveXR, eaveYR - 0.16f, z0R), new Vector3(eaveXR, eaveYR - 0.16f, z1R), new Vector3(0f, peakH, z1R), timberDk, timberDk, timberDk, timberDk);
                // Timber bargeboards & slate ridge roll.
                SetSurf(b, RealLook.Planks, 0.58f, false, 0.14f);
                for (int ez = 0; ez < 2; ez++)
                {
                    float gz = ez == 0 ? z0R : z1R;
                    GreenWorldMeshes.AddOrientedBeam(b, new Vector3(-eaveXR, eaveYR - 0.06f, gz), new Vector3(0f, peakH + 0.14f, gz), 0.10f, 0.10f, timberDk, timberMid, Vector3.up);
                    GreenWorldMeshes.AddOrientedBeam(b, new Vector3(eaveXR, eaveYR - 0.06f, gz), new Vector3(0f, peakH + 0.14f, gz), 0.10f, 0.10f, timberDk, timberMid, Vector3.up);
                }
                SetSurf(b, RealLook.StoneBlock, 0.42f, false, 0.12f);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(0f, peakH + 0.20f, z0R), new Vector3(0f, peakH + 0.20f, z1R), 0.14f, 0.14f, slateDk, slateMid, Vector3.up);

                // StoneBlock/RedBrick chimney stack with corbelled cap & twin clay chimney pots!
                SetSurf(b, variant == 0 ? RealLook.StoneBlock : RealLook.RedBrick, 0.62f, false, 0.12f);
                float chX0 = hw * 0.42f;
                float chX1 = chX0 + 0.96f;
                GreenWorldMeshes.AddAxisBox(b, chX0, chX1, wallH + 0.35f, peakH + 1.10f, -0.46f, 0.46f, stoneDk, stoneBase, stoneBase);
                GreenWorldMeshes.AddAxisBox(b, chX0 - 0.08f, chX1 + 0.08f, peakH + 1.06f, peakH + 1.24f, -0.54f, 0.54f, stoneDk, stoneBase, Palette.Lighter(stoneBase, 0.06f));
                SetSurf(b, RealLook.RedBrick, 0.48f, false, 0.10f);
                for (int pt = 0; pt < 2; pt++)
                {
                    float pz = pt == 0 ? -0.22f : 0.22f;
                    AddWrappedCylinder(b, new Vector3((chX0 + chX1) * 0.5f, peakH + 1.22f, pz), new Vector3((chX0 + chX1) * 0.5f, peakH + 1.66f, pz), 0.13f, 0.10f, 7, Palette.Darker(terraCol, 0.22f), terraCol, true, false);
                }

                return b.ToMesh("HarbourCottage_" + variant);
            }

            // Stone seawall foundation sunk -2.2 m into coastal headland rock.
            GreenWorldMeshes.AddAxisBox(b, -hw - 0.25f, hw + 0.25f, -2.20f, 0.55f, -hd - 0.25f, hd + 0.25f, Palette.Darker(stoneBase, 0.28f), stoneBase, stoneBase);
            GreenWorldMeshes.AddAxisBox(b, -hw, hw, 0.50f, wallH, -hd, hd, wallShd, wallCol, wallCol);

            // Front door & cozy glowing warm-tinted window shutters.
            GreenWorldMeshes.AddAxisBox(b, -0.58f, 0.58f, 0.50f, 2.45f, hd - 0.05f, hd + 0.12f, Palette.Darker(trimCol, 0.25f), trimCol, trimCol);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float wx = sx * (hw * 0.58f);
                GreenWorldMeshes.AddAxisBox(b, wx - 0.52f, wx + 0.52f, 1.40f, 2.38f, hd - 0.04f, hd + 0.10f, trimCol, winWarm, winWarm);
            }

            // Steep coastal slate gable roof + stone chimney.
            b.AddFlatTriangle(new Vector3( hw, wallH,  hd), new Vector3(0f, peakH,  hd), new Vector3(-hw, wallH,  hd), wallShd, wallCol, wallShd);
            b.AddFlatTriangle(new Vector3(-hw, wallH, -hd), new Vector3(0f, peakH, -hd), new Vector3( hw, wallH, -hd), wallShd, wallCol, wallShd);

            float eaveX = hw + 0.55f;
            float eaveY = wallH - 0.34f;
            float z0 = -hd - 0.45f;
            float z1 =  hd + 0.45f;
            b.AddFlatQuad(new Vector3(-eaveX, eaveY, z0), new Vector3(-eaveX, eaveY, z1), new Vector3(0f, peakH + 0.15f, z1), new Vector3(0f, peakH + 0.15f, z0), slateDk, slateDk, slateMid, slateMid);
            b.AddFlatQuad(new Vector3(0f, peakH + 0.15f, z0), new Vector3(0f, peakH + 0.15f, z1), new Vector3(eaveX, eaveY, z1), new Vector3(eaveX, eaveY, z0), slateMid, slateMid, slateDk, slateDk);

            // Stone chimney stack.
            GreenWorldMeshes.AddAxisBox(b, hw * 0.42f, hw * 0.42f + 0.95f, wallH + 0.4f, peakH + 1.15f, -0.45f, 0.45f, Palette.Darker(stoneBase, 0.24f), stoneBase, wallCol);

            return b.ToMesh("HarbourCottage_" + variant);
        }

        static Mesh BuildRainShaft(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return new Mesh { name = "RainShaft_" + variant };

            var b = new SceneryMeshBuilder();
            int seed = 95100 + variant * 137;
            // Distant slender angled misty rain streaks falling from heavy storm-cloud undersides into far coastal mist.
            // Coloured to sit naturally in Thunder Bay's moody fog (zero lightning, shared SceneryLit!).
            Color topCol = new Color(0.46f, 0.53f, 0.61f);
            Color midCol = new Color(0.54f, 0.61f, 0.68f);
            Color botCol = new Color(0.50f, 0.58f, 0.66f);

            const int ribbons = 7;
            for (int r = 0; r < ribbons; r++)
            {
                float ox = (r - (ribbons - 1) * 0.5f) * 5.2f + (SceneryNoise.Hash(r, seed, 3) - 0.5f) * 3.0f;
                float oz = (SceneryNoise.Hash(r, seed, 7) - 0.5f) * 14f;
                float dropH = 52f + SceneryNoise.Hash(r, seed, 11) * 18f;
                float slantX = 6.5f + variant * 1.4f;
                float w = 0.42f + SceneryNoise.Hash(r, seed, 17) * 0.35f;

                Vector3 tL = new Vector3(ox - w, 0f, oz);
                Vector3 tR = new Vector3(ox + w, 0f, oz);
                Vector3 bL = new Vector3(ox + slantX - w * 1.2f, -dropH, oz);
                Vector3 bR = new Vector3(ox + slantX + w * 1.2f, -dropH, oz);

                // Two crossed thin vertical strips so the distant rain shaft reads from any azimuth.
                b.AddFlatQuad(bL, tL, tR, bR, botCol, topCol, topCol, botCol, normalUpBias: 0.75f);
                b.AddFlatQuad(bR, tR, tL, bL, botCol, topCol, topCol, botCol, normalUpBias: 0.75f);

                Vector3 tF = new Vector3(ox, 0f, oz - w);
                Vector3 tB = new Vector3(ox, 0f, oz + w);
                Vector3 bF = new Vector3(ox + slantX, -dropH, oz - w * 1.2f);
                Vector3 bB = new Vector3(ox + slantX, -dropH, oz + w * 1.2f);
                b.AddFlatQuad(bF, tF, tB, bB, midCol, topCol, topCol, midCol, normalUpBias: 0.75f);
                b.AddFlatQuad(bB, tB, tF, bF, midCol, topCol, topCol, midCol, normalUpBias: 0.75f);
            }

            return b.ToMesh("RainShaft_" + variant);
        }

        // =====================================================================================
        //  2B. REAL-ONLY SHORE, HARBOUR & PATISSERIE MESHES (strictly per-world loaded layers)
        // =====================================================================================

        static Mesh BuildRealLighthouse()
        {
            var b = new SceneryMeshBuilder();
            // Strictly uses Thunder Bay loaded layers: StoneBlock, WornPlaster, Plaster, Planks, RustMetal.
            Color stoneWet = new Color(0.20f, 0.23f, 0.25f);
            Color stoneMid = new Color(0.48f, 0.50f, 0.50f);
            Color stoneSun = new Color(0.66f, 0.67f, 0.65f);
            Color redPaint = new Color(0.76f, 0.19f, 0.16f);
            Color redDark  = new Color(0.48f, 0.11f, 0.10f);
            Color whtPaint = new Color(0.86f, 0.85f, 0.81f);
            Color whtShade = new Color(0.66f, 0.68f, 0.69f);
            Color ironDark = new Color(0.18f, 0.20f, 0.22f);
            Color rustIron = new Color(0.42f, 0.28f, 0.20f);
            Color timberDk = new Color(0.28f, 0.20f, 0.14f);
            Color glassDk  = new Color(0.22f, 0.28f, 0.32f);

            const int segs = 12;
            const int seed = 95400;

            // Battered octagonal StoneBlock seawall plinth with wet dark tide base & overhanging stone coping.
            SetSurf(b, RealLook.StoneBlock, 0.66f, false, 0.48f);
            AddWrappedCylinder(b, new Vector3(0f, -4.20f, 0f), new Vector3(0f, 0.65f, 0f), 4.42f, 3.96f, 8, stoneWet, stoneMid, false, false, 0.03f, seed + 1);
            SetSurf(b, RealLook.StoneBlock, 0.62f, false, 0.20f);
            AddWrappedCylinder(b, new Vector3(0f, 0.64f, 0f), new Vector3(0f, 2.58f, 0f), 3.96f, 3.66f, 8, stoneMid, stoneSun, true, false, 0.02f, seed + 5);
            SetSurf(b, RealLook.StoneBlock, 0.60f, false, 0.12f);
            AddWrappedCylinder(b, new Vector3(0f, 2.56f, 0f), new Vector3(0f, 2.98f, 0f), 3.86f, 3.78f, 8, stoneMid, stoneSun, true, true, 0.015f, seed + 9);

            // Stone entrance steps & recessed heavy timber lighthouse door on +Z face.
            for (int st = 0; st < 3; st++)
            {
                float sy = 2.05f + st * 0.28f;
                float sz = 3.15f - st * 0.24f;
                GreenWorldMeshes.AddAxisBox(b, -0.78f, 0.78f, sy - 0.14f, sy + 0.14f, sz - 0.20f, sz + 0.22f, stoneWet, stoneMid, stoneSun);
            }
            SetSurf(b, RealLook.StoneBlock, 0.62f, false, 0.22f);
            GreenWorldMeshes.AddAxisBox(b, -0.74f, 0.74f, 2.86f, 4.92f, 2.48f, 3.02f, stoneWet, stoneMid, stoneSun);
            SetSurf(b, RealLook.Planks, 0.44f, false, 0.26f);
            GreenWorldMeshes.AddAxisBox(b, -0.54f, 0.54f, 2.92f, 4.74f, 2.66f, 3.08f, timberDk, new Color(0.42f, 0.22f, 0.16f), timberDk);

            // 6 bold alternating weathered red & white masonry bands (y = 2.85 .. 16.05 m).
            const int bands = 6;
            const float botY = 2.85f;
            const float topY = 16.05f;
            const float botR = 2.86f;
            const float topR = 1.62f;

            for (int k = 0; k < bands; k++)
            {
                float u0 = k / (float)bands;
                float u1 = (k + 1) / (float)bands;
                float y0 = Mathf.Lerp(botY, topY, u0);
                float y1 = Mathf.Lerp(botY, topY, u1);
                float r0 = Mathf.Lerp(botR, topR, u0);
                float r1 = Mathf.Lerp(botR, topR, u1);
                bool isRed = (k & 1) == 0;
                float bandShade = k == 0 ? 0.22f : (k == bands - 1 ? 0.18f : 0.08f);
                SetSurf(b, isRed ? RealLook.WornPlaster : RealLook.Plaster, isRed ? 0.26f : 0.48f, false, bandShade);
                AddWrappedCylinder(b, new Vector3(0f, y0, 0f), new Vector3(0f, y1, 0f),
                    r0, r1, segs, isRed ? redDark : whtShade, isRed ? redPaint : whtPaint, k == bands - 1, false, 0.012f, seed + 20 + k * 7);
            }

            // Recessed framed porthole / stair windows spiraling up the masonry tower.
            for (int w = 0; w < 4; w++)
            {
                float wu = 0.24f + w * 0.18f;
                float wy = Mathf.Lerp(botY, topY, wu);
                float wr = Mathf.Lerp(botR, topR, wu) - 0.04f;
                float wa = (w * 1.45f) + 0.45f;
                Vector3 outDir = new Vector3(Mathf.Cos(wa), 0f, Mathf.Sin(wa));
                Vector3 rightDir = new Vector3(-outDir.z, 0f, outDir.x);
                AddFramedWindow(b, new Vector3(outDir.x * wr, wy, outDir.z * wr), rightDir, Vector3.up, outDir,
                    0.72f, 0.92f, ironDark, glassDk, stoneSun, RealLook.RustMetal, RealLook.StoneBlock, 0.48f);
            }

            // Corbelled StoneBlock gallery deck + brackets + iron railing balusters & double handrails!
            SetSurf(b, RealLook.StoneBlock, 0.60f, false, 0.28f);
            for (int c = 0; c < segs; c++)
            {
                float a = (c / (float)segs) * (Mathf.PI * 2f);
                Vector3 cBot = new Vector3(Mathf.Cos(a) * (topR * 0.98f), topY - 0.72f, Mathf.Sin(a) * (topR * 0.98f));
                Vector3 cTop = new Vector3(Mathf.Cos(a) * (topR * 1.40f), topY + 0.02f, Mathf.Sin(a) * (topR * 1.40f));
                GreenWorldMeshes.AddOrientedBeam(b, cBot, cTop, 0.13f, 0.14f, stoneWet, stoneMid, Vector3.up);
            }
            SetSurf(b, RealLook.StoneBlock, 0.58f, false, 0.14f);
            AddWrappedCylinder(b, new Vector3(0f, topY - 0.06f, 0f), new Vector3(0f, topY + 0.45f, 0f),
                topR * 1.18f, topR * 1.46f, segs, stoneMid, stoneSun, true, true);

            SetSurf(b, RealLook.RustMetal, 0.56f, false, 0.16f);
            float railR = topR * 1.39f;
            for (int j = 0; j < segs; j++)
            {
                float a0 = (j / (float)segs) * (Mathf.PI * 2f);
                float a1 = ((j + 1) / (float)segs) * (Mathf.PI * 2f);
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * railR, topY + 0.45f, Mathf.Sin(a0) * railR);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * railR, topY + 0.45f, Mathf.Sin(a1) * railR);
                AddWrappedCylinder(b, p0, p0 + Vector3.up * 0.96f, 0.045f, 0.042f, 5, ironDark, rustIron, true, false);
                GreenWorldMeshes.AddOrientedBeam(b, p0 + Vector3.up * 0.92f, p1 + Vector3.up * 0.92f, 0.045f, 0.045f, ironDark, rustIron, Vector3.up);
                GreenWorldMeshes.AddOrientedBeam(b, p0 + Vector3.up * 0.48f, p1 + Vector3.up * 0.48f, 0.032f, 0.032f, ironDark, rustIron, Vector3.up);
            }

            // Lantern room base drum + iron mullion bars framing the 16.55..18.72 glow cylinder!
            float lanternBot = topY + 0.45f;
            float lanternTop = lanternBot + 2.25f;
            SetSurf(b, RealLook.RustMetal, 0.45f, false, 0.18f);
            AddWrappedCylinder(b, new Vector3(0f, lanternBot, 0f), new Vector3(0f, lanternBot + 0.36f, 0f),
                topR * 0.96f, topR * 0.96f, segs, ironDark, rustIron, true, false);
            for (int j = 0; j < 8; j++)
            {
                float a = (j / 8f) * (Mathf.PI * 2f);
                float mr = topR * 0.96f;
                Vector3 mb = new Vector3(Mathf.Cos(a) * mr, lanternBot + 0.30f, Mathf.Sin(a) * mr);
                Vector3 mt = new Vector3(Mathf.Cos(a) * mr, lanternTop + 0.05f, Mathf.Sin(a) * mr);
                GreenWorldMeshes.AddOrientedBeam(b, mb, mt, 0.055f, 0.055f, ironDark, rustIron, Vector3.right);
            }

            // Weathered painted red-iron cupola dome roof with riveted overhang, vent cap & lightning finial!
            SetSurf(b, RealLook.RustMetal, 0.28f, false, 0.14f);
            AddWrappedCylinder(b, new Vector3(0f, lanternTop - 0.05f, 0f), new Vector3(0f, lanternTop + 0.34f, 0f),
                topR * 1.18f, topR * 1.12f, segs, redDark, redPaint, true, true);
            AddWrappedCylinder(b, new Vector3(0f, lanternTop + 0.32f, 0f), new Vector3(0f, lanternTop + 1.48f, 0f),
                topR * 1.04f, topR * 0.56f, segs, redDark, redPaint, false, false);
            AddWrappedCylinder(b, new Vector3(0f, lanternTop + 1.46f, 0f), new Vector3(0f, lanternTop + 2.38f, 0f),
                topR * 0.56f, 0.16f, segs, redDark, redPaint, true, false);
            SetSurf(b, RealLook.RustMetal, 0.58f, false, 0.10f);
            AddWrappedCylinder(b, new Vector3(0f, lanternTop + 2.35f, 0f), new Vector3(0f, lanternTop + 2.95f, 0f), 0.18f, 0.04f, 6, ironDark, rustIron, true, false);

            return b.ToMesh("RealLighthouse");
        }

        static Mesh BuildHarbourPierMesh(float length)
        {
            var b = new SceneryMeshBuilder();
            // Strictly uses Thunder Bay loaded layers: Planks, Bark, RustMetal, Linen.
            Color wetTimber = new Color(0.18f, 0.17f, 0.15f);
            Color beamDark  = new Color(0.28f, 0.22f, 0.16f);
            Color plankA    = new Color(0.58f, 0.49f, 0.38f);
            Color plankB    = new Color(0.46f, 0.40f, 0.32f);
            Color ironDark  = new Color(0.22f, 0.23f, 0.24f);
            Color rustIron  = new Color(0.46f, 0.30f, 0.20f);
            Color hempRope  = new Color(0.74f, 0.67f, 0.52f);
            Color netCol    = new Color(0.32f, 0.42f, 0.38f);

            const float hw = 2.75f;
            float clampedLen = Mathf.Clamp(length, 12f, 42f);
            int seed = 95700 + Mathf.RoundToInt(clampedLen) * 29;

            // Shadowed heavy longitudinal timber stringers underneath.
            SetSurf(b, RealLook.Planks, 0.64f, false, 0.38f);
            GreenWorldMeshes.AddAxisBox(b, -hw + 0.22f, -hw + 0.56f, -0.38f, -0.04f, -2.0f, clampedLen, wetTimber, beamDark, beamDark, includeBottom: true);
            GreenWorldMeshes.AddAxisBox(b, hw - 0.56f, hw - 0.22f, -0.38f, -0.04f, -2.0f, clampedLen, wetTimber, beamDark, beamDark, includeBottom: true);
            GreenWorldMeshes.AddAxisBox(b, -0.18f, 0.18f, -0.36f, -0.04f, -2.0f, clampedLen, wetTimber, beamDark, beamDark, includeBottom: true);

            // Individual weathered deck planks with gaps & uneven lengths!
            SetSurf(b, RealLook.Planks, 0.62f, false, 0.08f);
            AddPlankDeck(b, -hw, hw, 0.14f, -2.0f, clampedLen, true, 0.54f, 0.055f, 0.14f, beamDark, plankA, plankB, seed + 7, 0.20f);

            // Weathered bark-timber pilings with dark wet tidal algae foot, iron tie bands, iron mooring bollards & sagging hemp ropes!
            const float pileStep = 4.5f;
            int pileRows = Mathf.FloorToInt(clampedLen / pileStep);
            for (int r = 0; r <= pileRows; r++)
            {
                float pz = r * pileStep;
                SetSurf(b, RealLook.Planks, 0.64f, false, 0.36f);
                GreenWorldMeshes.AddAxisBox(b, -hw + 0.12f, hw - 0.12f, -0.56f, -0.28f, pz - 0.16f, pz + 0.16f, wetTimber, beamDark, beamDark, includeBottom: true);

                for (int side = -1; side <= 1; side += 2)
                {
                    float px = side * (hw - 0.20f);
                    // Submerged wet barnacle timber piling.
                    SetSurf(b, RealLook.Bark, 0.68f, false, 0.48f);
                    AddWrappedCylinder(b, new Vector3(px, -4.40f, pz), new Vector3(px, 0.16f, pz), 0.24f, 0.21f, 7, wetTimber, beamDark, false, false, 0.05f, seed + r * 7 + side);
                    // Dry weathered upper piling post.
                    SetSurf(b, RealLook.Bark, 0.64f, false, 0.14f);
                    AddWrappedCylinder(b, new Vector3(px, 0.15f, pz), new Vector3(px, 1.08f, pz), 0.21f, 0.18f, 7, beamDark, plankB, true, false, 0.04f, seed + 40 + r * 7 + side);
                    // Rusted iron strap band & bollard cleat.
                    SetSurf(b, RealLook.RustMetal, 0.60f, false, 0.20f);
                    AddWrappedCylinder(b, new Vector3(px, 0.72f, pz), new Vector3(px, 0.84f, pz), 0.205f, 0.205f, 7, ironDark, rustIron, true, true);
                    if ((r & 1) == 0)
                    {
                        float bx = side * (hw - 0.56f);
                        AddWrappedCylinder(b, new Vector3(bx, 0.14f, pz), new Vector3(bx, 0.52f, pz), 0.14f, 0.12f, 7, ironDark, rustIron, false, false);
                        AddWrappedCylinder(b, new Vector3(bx, 0.50f, pz), new Vector3(bx, 0.60f, pz), 0.17f, 0.15f, 7, ironDark, rustIron, true, true);
                    }

                    if (r < pileRows)
                    {
                        float nextZ = (r + 1) * pileStep;
                        SetSurf(b, RealLook.Linen, 0.64f, false, 0.14f);
                        AddCatenaryRope(b, new Vector3(px, 0.88f, pz), new Vector3(px, 0.88f, nextZ), 0.34f, 0.046f, 4, Palette.Darker(hempRope, 0.26f), hempRope);
                    }
                }
            }

            // Wide T-head jetty deck built from staggered transverse planks + wooden fish crates, coiled hemp rope & draped net!
            float headZ0 = clampedLen - 2.8f;
            float headZ1 = clampedLen + 3.6f;
            SetSurf(b, RealLook.Planks, 0.64f, false, 0.38f);
            GreenWorldMeshes.AddAxisBox(b, -hw - 1.50f, hw + 1.50f, -0.38f, -0.02f, headZ0 + 0.15f, headZ1 - 0.15f, wetTimber, beamDark, beamDark, includeBottom: true);
            SetSurf(b, RealLook.Planks, 0.62f, true, 0.08f);
            AddPlankDeck(b, -hw - 1.65f, hw + 1.65f, 0.16f, headZ0, headZ1, false, 0.58f, 0.055f, 0.14f, beamDark, plankA, plankB, seed + 131, 0.18f);

            for (int sx = -1; sx <= 1; sx += 2)
            {
                float tx = sx * (hw + 1.25f);
                SetSurf(b, RealLook.Bark, 0.68f, false, 0.48f);
                AddWrappedCylinder(b, new Vector3(tx, -4.40f, headZ1 - 0.35f), new Vector3(tx, 0.20f, headZ1 - 0.35f), 0.26f, 0.22f, 7, wetTimber, beamDark, false, false, 0.05f, seed + 160 + sx);
                SetSurf(b, RealLook.Bark, 0.64f, false, 0.14f);
                AddWrappedCylinder(b, new Vector3(tx, 0.18f, headZ1 - 0.35f), new Vector3(tx, 1.18f, headZ1 - 0.35f), 0.22f, 0.19f, 7, beamDark, plankB, true, false, 0.04f, seed + 170 + sx);
            }

            // Wooden fish crates, coiled rope & draped fishing net bundle on T-head.
            SetSurf(b, RealLook.Planks, 0.64f, false, 0.16f);
            GreenWorldMeshes.AddAxisBox(b, -hw - 1.20f, -hw - 0.15f, 0.16f, 0.92f, headZ0 + 1.2f, headZ0 + 2.3f, beamDark, plankA, plankA);
            GreenWorldMeshes.AddAxisBox(b, -hw - 1.05f, -hw - 0.20f, 0.92f, 1.56f, headZ0 + 1.4f, headZ0 + 2.25f, beamDark, plankB, plankA);
            SetSurf(b, RealLook.Linen, 0.62f, false, 0.16f);
            AddWrappedCylinder(b, new Vector3(hw + 0.45f, 0.16f, headZ0 + 2.2f), new Vector3(hw + 0.45f, 0.46f, headZ0 + 2.2f), 0.44f, 0.38f, 8, Palette.Darker(hempRope, 0.24f), hempRope, true, false);
            AddFracturedRock(b, new Vector3(-hw - 0.45f, 0.48f, headZ0 + 3.2f), new Vector3(0.62f, 0.36f, 0.56f), seed + 211,
                RealLook.Linen, 0.42f, Palette.Darker(netCol, 0.26f), netCol, Palette.Lighter(netCol, 0.08f), -99f);

            return b.ToMesh("HarbourPier_" + Mathf.RoundToInt(clampedLen));
        }

        static Mesh BuildCoastalRockGroyne(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 95800 + variant * 173;
            Color wetRock = new Color(0.16f, 0.20f, 0.22f);
            Color midRock = new Color(0.38f, 0.41f, 0.42f);
            Color topRock = new Color(0.50f, 0.52f, 0.50f);
            Color wetWood = new Color(0.18f, 0.16f, 0.14f);
            Color dryWood = new Color(0.44f, 0.37f, 0.30f);
            Color ironDk  = new Color(0.24f, 0.24f, 0.25f);

            // Jagged rocky breakwater spine extending along +Z (0 .. 18 m) with wet dark tidal base & weathered timber marker posts.
            const int boulders = 6;
            for (int i = 0; i < boulders; i++)
            {
                float u = i / (float)(boulders - 1);
                float z = u * 15.5f;
                float x = (SceneryNoise.Hash(i, seed, 5) - 0.5f) * 1.4f;
                float rX = Mathf.Lerp(2.9f, 1.5f, u) * (0.85f + 0.30f * SceneryNoise.Hash(i, seed, 11));
                float rY = Mathf.Lerp(2.3f, 1.15f, u) * (0.85f + 0.30f * SceneryNoise.Hash(i, seed, 17));
                float rZ = Mathf.Lerp(2.8f, 1.7f, u);
                AddFracturedRock(b, new Vector3(x, rY * 0.28f - 0.35f, z), new Vector3(rX, rY, rZ), seed + i * 29,
                    (i & 1) == 0 ? RealLook.MossyRock : RealLook.MossCliff, 0.66f, wetRock, midRock, topRock, 0.65f);
            }

            // 3 weathered Bark breakwater posts banded in RustMetal!
            for (int p = 0; p < 3; p++)
            {
                float pz = 4.2f + p * 5.6f;
                float px = (p % 2 == 0 ? 0.55f : -0.55f);
                SetSurf(b, RealLook.Bark, 0.66f, false, 0.44f);
                AddWrappedCylinder(b, new Vector3(px, -1.8f, pz), new Vector3(px, 0.6f, pz), 0.22f, 0.19f, 6, wetWood, dryWood, false, false, 0.05f, seed + 200 + p);
                SetSurf(b, RealLook.Bark, 0.62f, false, 0.14f);
                AddWrappedCylinder(b, new Vector3(px, 0.58f, pz), new Vector3(px, 2.35f - p * 0.25f, pz), 0.19f, 0.16f, 6, wetWood, dryWood, true, false, 0.04f, seed + 220 + p);
                SetSurf(b, RealLook.RustMetal, 0.58f, false, 0.20f);
                AddWrappedCylinder(b, new Vector3(px, 1.55f - p * 0.15f, pz), new Vector3(px, 1.70f - p * 0.15f, pz), 0.185f, 0.185f, 6, ironDk, new Color(0.46f, 0.30f, 0.20f), true, true);
            }

            return b.ToMesh("CoastalRockGroyne_" + variant);
        }

        static Mesh BuildCoastalRockyPoint(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 95900 + variant * 197;
            Color wetRock = new Color(0.15f, 0.19f, 0.21f);
            Color midRock = new Color(0.37f, 0.40f, 0.41f);
            Color topRock = new Color(0.48f, 0.51f, 0.48f);

            // Dramatic jagged sea-stack cluster with wet tidal base and stepped coastal crag facets.
            float mainH = variant == 0 ? 5.6f : (variant == 1 ? 6.8f : 4.8f);
            AddFracturedRock(b, new Vector3(0f, mainH * 0.24f - 0.6f, 0f), new Vector3(5.2f, mainH * 0.68f, 4.4f), seed + 7,
                RealLook.MossCliff, 0.68f, wetRock, midRock, topRock, 0.85f);
            AddFracturedRock(b, new Vector3(3.8f, mainH * 0.12f - 0.7f, 1.8f), new Vector3(3.4f, mainH * 0.42f, 3.1f), seed + 37,
                RealLook.MossyRock, 0.66f, wetRock, midRock, topRock, 0.75f);
            AddFracturedRock(b, new Vector3(-3.4f, mainH * 0.08f - 0.8f, -1.6f), new Vector3(3.0f, mainH * 0.34f, 2.8f), seed + 67,
                RealLook.MossyRock, 0.66f, wetRock, midRock, topRock, 0.70f);

            return b.ToMesh("CoastalRockyPoint_" + variant);
        }

        static Mesh BuildHarbourDockClutter(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 95950 + variant * 113;
            Color woodDk  = new Color(0.28f, 0.21f, 0.15f);
            Color woodA   = new Color(0.60f, 0.49f, 0.36f);
            Color woodB   = new Color(0.48f, 0.40f, 0.30f);
            Color ropeCol = new Color(0.76f, 0.68f, 0.52f);
            Color netCol  = new Color(0.28f, 0.40f, 0.36f);
            Color rustA   = variant == 1 ? new Color(0.68f, 0.24f, 0.18f) : new Color(0.26f, 0.40f, 0.48f);
            Color ironDk  = new Color(0.20f, 0.22f, 0.24f);

            // Slatted wooden fish crates with corner battens.
            SetSurf(b, RealLook.Planks, 0.64f, false, 0.14f);
            GreenWorldMeshes.AddAxisBox(b, -0.72f, 0.24f, 0f, 0.68f, -0.45f, 0.45f, woodDk, woodA, woodA);
            GreenWorldMeshes.AddAxisBox(b, -0.58f, 0.14f, 0.68f, 1.24f, -0.34f, 0.36f, woodDk, woodB, woodA);
            if (variant != 2)
                GreenWorldMeshes.AddAxisBox(b, 0.32f, 1.04f, 0f, 0.52f, -0.22f, 0.48f, woodDk, woodB, woodA);

            // Coiled hemp mooring rope + draped fishing net bundle.
            SetSurf(b, RealLook.Linen, 0.62f, false, 0.16f);
            AddWrappedCylinder(b, new Vector3(0.76f, 0f, -0.62f), new Vector3(0.76f, 0.28f, -0.62f), 0.38f, 0.33f, 8, Palette.Darker(ropeCol, 0.24f), ropeCol, true, false);
            AddFracturedRock(b, new Vector3(-0.78f, 0.24f, 0.62f), new Vector3(0.55f, 0.28f, 0.48f), seed + 17,
                RealLook.Linen, 0.40f, Palette.Darker(netCol, 0.26f), netCol, Palette.Lighter(netCol, 0.08f), -99f);

            // Dented weathered steel harbour drum / spare float buoy.
            SetSurf(b, RealLook.RustMetal, 0.32f, false, 0.18f);
            AddWrappedCylinder(b, new Vector3(-0.92f, 0f, -0.42f), new Vector3(-0.92f, 0.94f, -0.42f), 0.31f, 0.30f, 8, ironDk, rustA, true, false, 0.04f, seed + 31);
            SetSurf(b, RealLook.RustMetal, 0.56f, false, 0.20f);
            AddWrappedCylinder(b, new Vector3(-0.92f, 0.30f, -0.42f), new Vector3(-0.92f, 0.36f, -0.42f), 0.325f, 0.325f, 8, ironDk, ironDk, true, true);
            AddWrappedCylinder(b, new Vector3(-0.92f, 0.62f, -0.42f), new Vector3(-0.92f, 0.68f, -0.42f), 0.325f, 0.325f, 8, ironDk, ironDk, true, true);

            return b.ToMesh("HarbourDockClutter_" + variant);
        }

        static Mesh BuildCandyParasolSet(int variant)
        {
            var b = new SceneryMeshBuilder();
            // Strictly uses CandyCanyon+Boat loaded layers: Linen, Planks, Wafer, Biscuit, HardCandy.
            Color stripeA = variant == 0
                ? new Color(0.92f, 0.26f, 0.44f)
                : (variant == 1 ? new Color(0.18f, 0.76f, 0.68f) : new Color(0.95f, 0.62f, 0.18f));
            Color stripeB = new Color(0.97f, 0.95f, 0.90f);
            Color towelCol = variant == 0 ? new Color(0.20f, 0.78f, 0.72f) : (variant == 1 ? new Color(0.94f, 0.34f, 0.52f) : new Color(0.96f, 0.78f, 0.24f));
            Color woodDk = new Color(0.46f, 0.28f, 0.14f);
            Color woodSun = new Color(0.84f, 0.64f, 0.38f);

            // Slightly tilted wooden/wafer parasol pole + brass collar.
            Vector3 poleBot = new Vector3(0f, -0.35f, 0f);
            Vector3 poleTop = new Vector3(0.22f, 2.48f, -0.10f);
            SetSurf(b, RealLook.Planks, 0.58f, false, 0.16f);
            AddWrappedCylinder(b, poleBot, poleTop, 0.055f, 0.048f, 6, woodDk, woodSun, true, false);

            // 10-panel scalloped Linen beach parasol canopy with shadowed underside & valance fringe!
            const int segs = 10;
            Vector3 apex = poleTop + Vector3.up * 0.34f;
            var rim = new Vector3[segs];
            var fringe = new Vector3[segs];
            for (int j = 0; j < segs; j++)
            {
                float a = (j / (float)segs) * (Mathf.PI * 2f);
                Vector3 rOff = new Vector3(Mathf.Cos(a) * 1.74f, -0.44f, Mathf.Sin(a) * 1.74f);
                rim[j] = poleTop + rOff;
                fringe[j] = rim[j] - Vector3.up * 0.20f;
            }
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                Color c = (j & 1) == 0 ? stripeA : stripeB;
                Color cShd = Palette.Darker(c, 0.24f);
                SetSurf(b, RealLook.Linen, 0.42f, false, 0.06f);
                b.AddFlatTriangle(apex, rim[jNext], rim[j], c, c, c, normalUpBias: 0.25f);
                b.AddFlatQuad(fringe[j], rim[j], rim[jNext], fringe[jNext], cShd, c, c, cShd);
                // Shadowed canopy underside.
                SetSurf(b, RealLook.Linen, 0.46f, false, 0.36f);
                b.AddFlatTriangle(poleTop, rim[j], rim[jNext], cShd, cShd, cShd);
            }

            // Wooden slatted loungers with Linen draped towels!
            for (int l = 0; l < (variant == 2 ? 1 : 2); l++)
            {
                Vector3 lp = l == 0 ? new Vector3(-1.05f, 0f, 0.85f) : new Vector3(1.05f, 0f, 0.95f);
                Color tc = l == 0 ? towelCol : stripeA;
                SetSurf(b, RealLook.Wafer, 0.60f, false, 0.14f);
                GreenWorldMeshes.AddAxisBox(b, lp.x - 0.38f, lp.x + 0.38f, 0.26f, 0.35f, lp.z - 0.65f, lp.z + 0.95f, woodDk, woodSun, woodSun, includeBottom: true);
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    GreenWorldMeshes.AddAxisBox(b, lp.x + sx * 0.30f - 0.04f, lp.x + sx * 0.30f + 0.04f, -0.05f, 0.28f, lp.z - 0.56f, lp.z - 0.48f, woodDk, woodDk, woodSun);
                    GreenWorldMeshes.AddAxisBox(b, lp.x + sx * 0.30f - 0.04f, lp.x + sx * 0.30f + 0.04f, -0.05f, 0.28f, lp.z + 0.78f, lp.z + 0.86f, woodDk, woodDk, woodSun);
                }
                SetSurf(b, RealLook.Linen, 0.42f, false, 0.08f);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(lp.x, 0.34f, lp.z - 0.55f), new Vector3(lp.x, 0.92f, lp.z - 1.15f), 0.36f, 0.048f, Palette.Darker(tc, 0.22f), tc, Vector3.up);
                GreenWorldMeshes.AddAxisBox(b, lp.x - 0.34f, lp.x + 0.34f, 0.35f, 0.41f, lp.z - 0.54f, lp.z + 0.84f, Palette.Darker(tc, 0.20f), tc, Palette.Lighter(tc, 0.08f));
            }

            return b.ToMesh("CandyParasolSet_" + variant);
        }

        // =====================================================================================
        //  3. SMOOTH PUFFY CUMULUS CLOUDS & BILLOWING CLOUD-DECK FLIGHT LANE
        // =====================================================================================

        sealed class SmoothMeshBuilder
        {
            readonly List<Vector3> _verts = new List<Vector3>(1024);
            readonly List<Vector3> _norms = new List<Vector3>(1024);
            readonly List<Color> _cols = new List<Color>(1024);
            readonly List<Vector2> _uvs = new List<Vector2>(1024);
            readonly List<int> _tris = new List<int>(2048);

            public void AddSmoothIndexed(Vector3[] verts, Vector3[] norms, Color[] cols, Vector2[] uvs, int[] tris)
            {
                int vBase = _verts.Count;
                for (int i = 0; i < verts.Length; i++)
                {
                    _verts.Add(verts[i]);
                    _norms.Add(norms[i]);
                    _cols.Add(cols[i]);
                    _uvs.Add(uvs[i]);
                }
                for (int i = 0; i < tris.Length; i++)
                    _tris.Add(vBase + tris[i]);
            }

            public Mesh ToMesh(string meshName)
            {
                var mesh = new Mesh { name = meshName };
                mesh.indexFormat = _verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                mesh.vertices = _verts.ToArray();
                mesh.normals = _norms.ToArray();
                mesh.colors = _cols.ToArray();
                mesh.uv = _uvs.ToArray();
                mesh.triangles = _tris.ToArray();
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        struct CloudPalette
        {
            public Color BaseCol;
            public Color MidCol;
            public Color CrownCol;
            public Color WarmRimCol;
            public float RimStrength;
        }

        // Cloud meshes bake their warm sun-side rim along local +Z/+Y; WaterSkyDecorator aligns cloud yaw toward the world sun.
        static readonly Vector3 CloudLocalSunDir = new Vector3(0f, 0.56f, 0.828f).normalized;

        static CloudPalette GetCloudPalette(bool moody, bool industrial)
        {
            if (moody)
            {
                // Thunder Bay storm clouds: brooding slate-grey flat bases rising to lighter silver-grey tops.
                return new CloudPalette
                {
                    BaseCol     = new Color(0.26f, 0.32f, 0.41f),
                    MidCol      = new Color(0.47f, 0.54f, 0.63f),
                    CrownCol    = new Color(0.76f, 0.81f, 0.87f),
                    WarmRimCol  = new Color(0.88f, 0.91f, 0.95f),
                    RimStrength = 0.40f
                };
            }
            if (industrial)
            {
                // Sky Factory accent clouds: soft cool slate-blue bases, bright silver-white crowns, gentle warm rim.
                return new CloudPalette
                {
                    BaseCol     = new Color(0.47f, 0.56f, 0.69f),
                    MidCol      = new Color(0.75f, 0.81f, 0.89f),
                    CrownCol    = new Color(0.92f, 0.95f, 0.98f),
                    WarmRimCol  = new Color(0.99f, 0.94f, 0.84f),
                    RimStrength = 0.55f
                };
            }
            // Sunlit sky cumulus: soft powder blue-grey bases, bright white crowns, warm creamy rim on the sun side.
            return new CloudPalette
            {
                BaseCol     = new Color(0.54f, 0.65f, 0.80f),
                MidCol      = new Color(0.81f, 0.87f, 0.94f),
                CrownCol    = new Color(0.95f, 0.97f, 0.99f),
                WarmRimCol  = new Color(1.00f, 0.95f, 0.83f),
                RimStrength = 0.66f
            };
        }

        static float SampleCloudBump(Vector3 dir, float bumpAmp, int seed)
        {
            float n = SceneryNoise.Fbm3D(dir.x * 1.15f + 2.3f, dir.y * 1.15f - 1.7f, dir.z * 1.15f + 4.1f, 2, seed);
            float wave = Mathf.Sin(dir.x * 2.3f + seed * 0.17f) * Mathf.Cos(dir.z * 2.1f - seed * 0.13f);
            return 1f + ((n - 0.5f) * 1.70f + wave * 0.14f) * bumpAmp;
        }

        static Vector3 EvaluateCloudLobeVertex(Vector3 center, Vector3 radii, Vector3 dir,
                                               float bumpAmp, int seed, float flatBaseY, float flatBand)
        {
            float disp = SampleCloudBump(dir, bumpAmp, seed);
            float yCompress = dir.y < 0f ? Mathf.Lerp(1f, 0.68f, -dir.y) : 1f;
            Vector3 p = center + new Vector3(
                dir.x * radii.x * disp,
                dir.y * radii.y * disp * yCompress,
                dir.z * radii.z * disp);

            // C1-smooth monotonic soft-floor clamp flattens cloud bottoms cleanly without hard creases or inverted tris.
            float yRef = flatBaseY + flatBand;
            if (p.y < yRef)
            {
                float below = yRef - p.y;
                p.y = yRef - flatBand * (below / (flatBand + 0.95f * below));
            }
            return p;
        }

        /// <summary>
        /// Dedicated smooth puffy cloud lobe builder: ellipsoid with at least 14 segments and 8 rings,
        /// smooth shared area-weighted normals, gentle low-frequency organic bumps, flattened base,
        /// and height + sun-side warm rim vertex colouring.
        /// </summary>
        static void AddSmoothCloudLobe(SmoothMeshBuilder b, Vector3 center, Vector3 radii,
                                       int segs, int rings, float bumpAmp, int seed,
                                       float flatBaseY, float flatBand, float minY, float maxY,
                                       Vector3 cloudCenter, Vector3 cloudExtent, CloudPalette pal)
        {
            int sCount = Mathf.Max(14, segs);
            int rCount = Mathf.Max(8, rings);
            int totalVerts = rCount * sCount + 2;
            int botIdx = 0;
            int topIdx = totalVerts - 1;

            var verts = new Vector3[totalVerts];
            var norms = new Vector3[totalVerts];
            var cols  = new Color[totalVerts];
            var uvs   = new Vector2[totalVerts];

            verts[botIdx] = EvaluateCloudLobeVertex(center, radii, Vector3.down, bumpAmp, seed, flatBaseY, flatBand);
            uvs[botIdx]   = new Vector2(0.5f, 0f);

            for (int r = 0; r < rCount; r++)
            {
                float vFrac = (r + 1) / (float)(rCount + 1);
                float elev = Mathf.Lerp(-Mathf.PI * 0.5f, Mathf.PI * 0.5f, vFrac);
                float ce = Mathf.Cos(elev);
                float se = Mathf.Sin(elev);

                for (int j = 0; j < sCount; j++)
                {
                    float az = (j / (float)sCount) * (Mathf.PI * 2f);
                    Vector3 dir = new Vector3(Mathf.Cos(az) * ce, se, Mathf.Sin(az) * ce);
                    int vIdx = 1 + r * sCount + j;
                    verts[vIdx] = EvaluateCloudLobeVertex(center, radii, dir, bumpAmp, seed, flatBaseY, flatBand);
                    uvs[vIdx]   = new Vector2(j / (float)sCount, vFrac);
                }
            }

            verts[topIdx] = EvaluateCloudLobeVertex(center, radii, Vector3.up, bumpAmp, seed, flatBaseY, flatBand);
            uvs[topIdx]   = new Vector2(0.5f, 1f);

            var tris = new int[2 * rCount * sCount * 3];
            int ti = 0;

            // Bottom cap (-Y outward)
            for (int j = 0; j < sCount; j++)
            {
                int jNext = (j + 1) % sCount;
                tris[ti++] = botIdx;
                tris[ti++] = 1 + j;
                tris[ti++] = 1 + jNext;
            }

            // Middle latitude strips (verified radial outward)
            for (int r = 0; r < rCount - 1; r++)
            {
                int row0 = 1 + r * sCount;
                int row1 = 1 + (r + 1) * sCount;
                for (int j = 0; j < sCount; j++)
                {
                    int jNext = (j + 1) % sCount;
                    int p00 = row0 + j;
                    int p01 = row0 + jNext;
                    int p10 = row1 + j;
                    int p11 = row1 + jNext;
                    tris[ti++] = p00; tris[ti++] = p10; tris[ti++] = p11;
                    tris[ti++] = p00; tris[ti++] = p11; tris[ti++] = p01;
                }
            }

            // Top cap (+Y outward)
            int lastRow = 1 + (rCount - 1) * sCount;
            for (int j = 0; j < sCount; j++)
            {
                int jNext = (j + 1) % sCount;
                tris[ti++] = topIdx;
                tris[ti++] = lastRow + jNext;
                tris[ti++] = lastRow + j;
            }

            // Smooth shared area-weighted vertex normals across the entire lobe.
            for (int k = 0; k < tris.Length; k += 3)
            {
                int i0 = tris[k];
                int i1 = tris[k + 1];
                int i2 = tris[k + 2];
                Vector3 faceN = Vector3.Cross(verts[i1] - verts[i0], verts[i2] - verts[i0]);
                norms[i0] += faceN;
                norms[i1] += faceN;
                norms[i2] += faceN;
            }

            float ySpan = Mathf.Max(0.5f, maxY - minY);
            float invEx = 1f / Mathf.Max(0.5f, cloudExtent.x);
            float invEy = 1f / Mathf.Max(0.5f, cloudExtent.y);
            float invEz = 1f / Mathf.Max(0.5f, cloudExtent.z);

            for (int vi = 0; vi < totalVerts; vi++)
            {
                Vector3 p = verts[vi];
                Vector3 geomN = norms[vi].sqrMagnitude > 1e-8f ? norms[vi].normalized : Vector3.up;
                Vector3 rel = p - cloudCenter;
                Vector3 hullN = new Vector3(rel.x * invEx, rel.y * invEy, rel.z * invEz);
                if (hullN.sqrMagnitude > 1e-8f)
                    hullN.Normalize();
                else
                    hullN = geomN;

                // Blend gently with the cohesive cloud-envelope normal so overlapping lobes read as one soft volume.
                Vector3 smoothN = Vector3.Lerp(geomN, hullN, 0.24f).normalized;
                norms[vi] = smoothN;

                float hNorm = Mathf.Clamp01((p.y - minY) / ySpan);
                float upFactor = Mathf.Clamp01(smoothN.y * 0.50f + 0.50f);
                float shadeT = Mathf.Clamp01(hNorm * 0.62f + upFactor * 0.38f);
                if (smoothN.y < -0.15f)
                    shadeT *= Mathf.Lerp(1f, 0.42f, Mathf.Clamp01((-smoothN.y - 0.15f) / 0.65f));

                Color col = shadeT < 0.48f
                    ? Color.Lerp(pal.BaseCol, pal.MidCol, shadeT / 0.48f)
                    : Color.Lerp(pal.MidCol, pal.CrownCol, (shadeT - 0.48f) / 0.52f);

                // Warm rim on the sun-facing upper flank & crown.
                float sunAlign = Mathf.Clamp01(Vector3.Dot(smoothN, CloudLocalSunDir));
                float sunPosBias = Mathf.Clamp01((Vector3.Dot(rel, CloudLocalSunDir) * invEz) * 0.45f + 0.55f);
                float rimMask = Mathf.Pow(sunAlign, 1.35f) * SceneryNoise.SmoothStep(0.28f, 0.88f, hNorm) * sunPosBias;
                col = Color.Lerp(col, pal.WarmRimCol, Mathf.Clamp01(rimMask * pal.RimStrength));

                // Soft cool shadow enrichment on the anti-sun underside flank.
                float backShadow = Mathf.Clamp01(-Vector3.Dot(smoothN, CloudLocalSunDir)) * (1f - hNorm * 0.55f);
                col = Color.Lerp(col, pal.BaseCol, backShadow * 0.24f);

                cols[vi] = col;
            }

            b.AddSmoothIndexed(verts, norms, cols, uvs, tris);
        }

        // ---- Photorealistic volumetric cloud builder (many overlapping noisy lumps, flat dark bases, UV0.w occlusion) ----

        static Vector3[] _cloudIcoVerts;
        static int[] _cloudIcoTris;

        static void EnsureCloudIco()
        {
            if (_cloudIcoVerts != null) return;
            // Subdivided icosahedron (level 1): 42 vertices, 80 isotropic triangles, zero pole pinching!
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var verts = new List<Vector3>(42)
            {
                new Vector3(-1f,  t, 0f).normalized, new Vector3( 1f,  t, 0f).normalized,
                new Vector3(-1f, -t, 0f).normalized, new Vector3( 1f, -t, 0f).normalized,
                new Vector3(0f, -1f,  t).normalized, new Vector3(0f,  1f,  t).normalized,
                new Vector3(0f, -1f, -t).normalized, new Vector3(0f,  1f, -t).normalized,
                new Vector3( t, 0f, -1f).normalized, new Vector3( t, 0f,  1f).normalized,
                new Vector3(-t, 0f, -1f).normalized, new Vector3(-t, 0f,  1f).normalized
            };
            int[] baseTris =
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
                1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
                4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
            };
            // Verify outward winding once: check first tri dot(Cross(b-a, c-a), a) > 0; flip if needed.
            Vector3 testCross = Vector3.Cross(verts[baseTris[1]] - verts[baseTris[0]], verts[baseTris[2]] - verts[baseTris[0]]);
            if (Vector3.Dot(testCross, verts[baseTris[0]]) < 0f)
            {
                for (int i = 0; i < baseTris.Length; i += 3)
                {
                    int tmp = baseTris[i + 1];
                    baseTris[i + 1] = baseTris[i + 2];
                    baseTris[i + 2] = tmp;
                }
            }

            var midCache = new Dictionary<long, int>(32);
            var subTris = new List<int>(240);
            int GetMid(int a, int b)
            {
                long key = a < b ? (((long)a << 32) | (uint)b) : (((long)b << 32) | (uint)a);
                int idx;
                if (midCache.TryGetValue(key, out idx)) return idx;
                idx = verts.Count;
                verts.Add((verts[a] + verts[b]).normalized);
                midCache[key] = idx;
                return idx;
            }
            for (int i = 0; i < baseTris.Length; i += 3)
            {
                int a = baseTris[i];
                int b = baseTris[i + 1];
                int c = baseTris[i + 2];
                int ab = GetMid(a, b);
                int bc = GetMid(b, c);
                int ca = GetMid(c, a);
                subTris.Add(a);  subTris.Add(ab); subTris.Add(ca);
                subTris.Add(b);  subTris.Add(bc); subTris.Add(ab);
                subTris.Add(c);  subTris.Add(ca); subTris.Add(bc);
                subTris.Add(ab); subTris.Add(bc); subTris.Add(ca);
            }
            _cloudIcoVerts = verts.ToArray();
            _cloudIcoTris = subTris.ToArray();
        }

        struct RealCloudLump
        {
            public Vector3 Center;
            public Vector3 Radii;
            public float NoiseAmp;
            public int Seed;
        }

        struct RealCloudPalette
        {
            public Color UnderBase;
            public Color ShadowSide;
            public Color MidBody;
            public Color SunCrown;
            public Color WarmRim;
            public float RimStrength;
            public float BaseOccMax;
        }

        static RealCloudPalette GetRealCloudPalette(bool moody, bool industrial)
        {
            if (moody)
            {
                // Thunder Bay storm clouds: dark heavy slate undersides, cool rain-laden grey flanks, muted silver sunlit rims.
                return new RealCloudPalette
                {
                    UnderBase   = new Color(0.22f, 0.27f, 0.35f, 1f),
                    ShadowSide  = new Color(0.36f, 0.42f, 0.51f, 1f),
                    MidBody     = new Color(0.54f, 0.59f, 0.66f, 1f),
                    SunCrown    = new Color(0.76f, 0.80f, 0.85f, 1f),
                    WarmRim     = new Color(0.86f, 0.89f, 0.92f, 1f),
                    RimStrength = 0.34f,
                    BaseOccMax  = 0.62f
                };
            }
            if (industrial)
            {
                // Sky Factory real Sunset mood: warm apricot-peach sunlit rims & golden crowns over dusty slate-lavender flat bases!
                return new RealCloudPalette
                {
                    UnderBase   = new Color(0.35f, 0.38f, 0.48f, 1f),
                    ShadowSide  = new Color(0.52f, 0.55f, 0.65f, 1f),
                    MidBody     = new Color(0.76f, 0.74f, 0.76f, 1f),
                    SunCrown    = new Color(0.95f, 0.89f, 0.83f, 1f),
                    WarmRim     = new Color(1.00f, 0.78f, 0.58f, 1f),
                    RimStrength = 0.72f,
                    BaseOccMax  = 0.56f
                };
            }
            // Sky Meadow real clear daylight: deep cool powder blue-grey flat undersides, bright sunlit cream tops!
            return new RealCloudPalette
            {
                UnderBase   = new Color(0.41f, 0.50f, 0.64f, 1f),
                ShadowSide  = new Color(0.58f, 0.67f, 0.79f, 1f),
                MidBody     = new Color(0.83f, 0.87f, 0.92f, 1f),
                SunCrown    = new Color(0.96f, 0.97f, 0.98f, 1f),
                WarmRim     = new Color(1.00f, 0.94f, 0.82f, 1f),
                RimStrength = 0.60f,
                BaseOccMax  = 0.52f
            };
        }

        static float SampleCloud3ScaleNoise(Vector3 p, int seed)
        {
            // Three distinct noise scales: macro billow (0.28), medium cauliflower puffs (0.72), fine torn vapor detail (1.65).
            float n1 = SceneryNoise.Fbm3D(p.x * 0.28f + 1.9f, p.y * 0.28f - 1.3f, p.z * 0.28f + 3.7f, 1, seed + 11) - 0.5f;
            float n2 = SceneryNoise.Fbm3D(p.x * 0.72f - 4.1f, p.y * 0.72f + 2.6f, p.z * 0.72f - 1.8f, 1, seed + 47) - 0.5f;
            float n3 = SceneryNoise.Fbm3D(p.x * 1.65f + 7.3f, p.y * 1.65f - 5.2f, p.z * 1.65f + 2.4f, 1, seed + 97) - 0.5f;
            return n1 * 1.15f + n2 * 0.65f + n3 * 0.32f;
        }

        /// <summary>
        /// Builds a real volumetric cloud bank from many overlapping 3-scale-noisy icosphere lumps,
        /// flattened dark atmospheric condensation base, inter-lump crevice occlusion in UV0.w,
        /// and warm-sun / cool-shadow vertex colours (alpha strictly 1.0 so no leaf sway!).
        /// </summary>
        static Mesh BuildRealCloudFromLumps(string meshName, RealCloudLump[] lumps,
                                            float flatBaseY, float flatBand, float minY, float maxY,
                                            Vector3 cloudCenter, Vector3 cloudExtent,
                                            RealCloudPalette pal, float scaleRef)
        {
            EnsureCloudIco();
            int icoV = _cloudIcoVerts.Length;
            int icoT = _cloudIcoTris.Length;
            int lumpCount = lumps.Length;
            int totalV = lumpCount * icoV;
            int totalT = lumpCount * icoT;

            var verts = new Vector3[totalV];
            var norms = new Vector3[totalV];
            var cols  = new Color[totalV];
            var uv4   = new List<Vector4>(totalV);
            var tris  = new int[totalT];

            float invScale = 1f / Mathf.Max(0.5f, scaleRef);
            float ySpan = Mathf.Max(0.5f, maxY - minY);
            float invEx = 1f / Mathf.Max(0.5f, cloudExtent.x);
            float invEy = 1f / Mathf.Max(0.5f, cloudExtent.y);
            float invEz = 1f / Mathf.Max(0.5f, cloudExtent.z);

            for (int l = 0; l < lumpCount; l++)
            {
                RealCloudLump lp = lumps[l];
                int vBase = l * icoV;
                int tBase = l * icoT;

                for (int i = 0; i < icoV; i++)
                {
                    Vector3 d = _cloudIcoVerts[i];
                    Vector3 rawPos = lp.Center + new Vector3(d.x * lp.Radii.x, d.y * lp.Radii.y, d.z * lp.Radii.z);
                    float n3 = SampleCloud3ScaleNoise(rawPos * invScale, lp.Seed);
                    float disp = 1f + n3 * lp.NoiseAmp;
                    float yComp = d.y < 0f ? Mathf.Lerp(1f, 0.62f, -d.y) : 1f;
                    Vector3 p = lp.Center + new Vector3(
                        d.x * lp.Radii.x * disp,
                        d.y * lp.Radii.y * disp * yComp,
                        d.z * lp.Radii.z * disp);

                    // C1 flat atmospheric condensation base.
                    float yRef = flatBaseY + flatBand;
                    if (p.y < yRef)
                    {
                        float below = yRef - p.y;
                        p.y = yRef - flatBand * (below / (flatBand + 1.05f * below));
                    }
                    verts[vBase + i] = p;
                }

                for (int t = 0; t < icoT; t++)
                    tris[tBase + t] = vBase + _cloudIcoTris[t];

                // Area-weighted smooth normals per lump.
                for (int t = 0; t < icoT; t += 3)
                {
                    int i0 = vBase + _cloudIcoTris[t];
                    int i1 = vBase + _cloudIcoTris[t + 1];
                    int i2 = vBase + _cloudIcoTris[t + 2];
                    Vector3 fn = Vector3.Cross(verts[i1] - verts[i0], verts[i2] - verts[i0]);
                    norms[i0] += fn;
                    norms[i1] += fn;
                    norms[i2] += fn;
                }
            }

            // Second pass: cohesive envelope normals, inter-lump crevice occlusion, flat base darkening, warm sun / cool shadow colouring.
            for (int l = 0; l < lumpCount; l++)
            {
                int vBase = l * icoV;
                for (int i = 0; i < icoV; i++)
                {
                    int vi = vBase + i;
                    Vector3 p = verts[vi];
                    Vector3 geomN = norms[vi].sqrMagnitude > 1e-8f ? norms[vi].normalized : Vector3.up;
                    Vector3 rel = p - cloudCenter;
                    Vector3 hullN = new Vector3(rel.x * invEx, rel.y * invEy, rel.z * invEz);
                    hullN = hullN.sqrMagnitude > 1e-8f ? hullN.normalized : geomN;
                    Vector3 smoothN = Vector3.Lerp(geomN, hullN, 0.30f).normalized;
                    norms[vi] = smoothN;

                    // Crevice occlusion where this lump tucks inside neighbouring lumps!
                    float crevice = 0f;
                    for (int o = 0; o < lumpCount; o++)
                    {
                        if (o == l) continue;
                        RealCloudLump ol = lumps[o];
                        Vector3 dp = p - ol.Center;
                        float u2 = (dp.x * dp.x) / (ol.Radii.x * ol.Radii.x + 1e-4f)
                                 + (dp.y * dp.y) / (ol.Radii.y * ol.Radii.y + 1e-4f)
                                 + (dp.z * dp.z) / (ol.Radii.z * ol.Radii.z + 1e-4f);
                        if (u2 < 1.35f)
                            crevice += Mathf.Clamp01((1.35f - u2) * 0.42f);
                    }
                    crevice = Mathf.Clamp01(crevice * 0.55f);

                    float hNorm = Mathf.Clamp01((p.y - minY) / ySpan);
                    float upFactor = Mathf.Clamp01(smoothN.y * 0.50f + 0.50f);
                    float baseFlatMask = 1f - SceneryNoise.SmoothStep(0.02f, 0.36f, hNorm);
                    float downMask = Mathf.Clamp01((-smoothN.y - 0.05f) / 0.72f);

                    // UV0.w = SurfaceShade occlusion for SceneryReal.shader (dark flat belly & inter-lump crevices, bright open crown).
                    float shadeOcc = Mathf.Clamp01(
                        baseFlatMask * pal.BaseOccMax * 0.85f
                        + downMask * pal.BaseOccMax * 0.52f
                        + crevice * 0.28f
                        - hNorm * 0.14f);
                    shadeOcc = Mathf.Clamp(shadeOcc, 0f, pal.BaseOccMax);

                    float sunDot = Vector3.Dot(smoothN, CloudLocalSunDir);
                    float sunAlign = Mathf.Clamp01(sunDot * 0.5f + 0.5f);
                    float shadeT = Mathf.Clamp01(hNorm * 0.56f + upFactor * 0.32f + sunAlign * 0.16f - crevice * 0.22f - downMask * 0.28f);

                    Color col;
                    if (shadeT < 0.34f)
                        col = Color.Lerp(pal.UnderBase, pal.ShadowSide, shadeT / 0.34f);
                    else if (shadeT < 0.70f)
                        col = Color.Lerp(pal.ShadowSide, pal.MidBody, (shadeT - 0.34f) / 0.36f);
                    else
                        col = Color.Lerp(pal.MidBody, pal.SunCrown, (shadeT - 0.70f) / 0.30f);

                    // Warm golden/creamy sun-side silver lining on upper sunlit flanks.
                    float sunPosBias = Mathf.Clamp01((Vector3.Dot(rel, CloudLocalSunDir) * invEz) * 0.45f + 0.55f);
                    float rimMask = Mathf.Pow(Mathf.Clamp01(sunDot), 1.25f) * SceneryNoise.SmoothStep(0.22f, 0.82f, hNorm) * sunPosBias;
                    col = Color.Lerp(col, pal.WarmRim, Mathf.Clamp01(rimMask * pal.RimStrength));

                    // Cool blue-grey shadow tint on anti-sun flanks & deep base crevices.
                    float coolMask = Mathf.Clamp01(-sunDot) * (1f - hNorm * 0.42f);
                    col = Color.Lerp(col, pal.ShadowSide, coolMask * 0.32f);
                    col.a = 1f; // strictly 1.0 so SceneryReal.shader never triggers leaf wind sway!

                    cols[vi] = col;
                    uv4.Add(new Vector4(0f, 0f, 0f, shadeOcc));
                }
            }

            var mesh = new Mesh { name = meshName };
            mesh.indexFormat = totalV > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.colors = cols;
            mesh.SetUVs(0, uv4);
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Combines delicate semi-transparent torn cloud wisp ribbons into a single mesh rendered with
        /// <see cref="MatFactory.TransparentSurface"/> + <see cref="FXTextures.SoftPuff"/> (1 draw call,
        /// safe camera near-fade so planes never get screen-washed).
        /// </summary>
        public static Mesh BuildTornCloudWispRibbonMesh(Vector3[] centers, Vector3[] dirs,
                                                        float[] lengths, float[] widths,
                                                        Color topTint, Color botTint, int seed)
        {
            int count = centers != null ? centers.Length : 0;
            if (count == 0) return new Mesh { name = "TornCloudWisps_Empty" };

            // Each torn wisp = 2 gently tilted crossed soft strips (8 verts, 4 tris per wisp).
            int totalV = count * 8;
            int totalT = count * 12;
            var verts = new Vector3[totalV];
            var norms = new Vector3[totalV];
            var cols  = new Color[totalV];
            var uvs   = new Vector2[totalV];
            var tris  = new int[totalT];

            for (int i = 0; i < count; i++)
            {
                Vector3 c = centers[i];
                Vector3 fwd = dirs[i];
                fwd.y = 0f;
                fwd = fwd.sqrMagnitude > 1e-5f ? fwd.normalized : Vector3.forward;
                Vector3 side = new Vector3(-fwd.z, 0f, fwd.x);
                float hl = lengths[i] * 0.5f;
                float hw = widths[i] * 0.5f;
                float roll = (SceneryNoise.Hash(i, seed, 7) - 0.5f) * 0.28f;

                int vb = i * 8;
                int tb = i * 12;

                // Strip 0: gently horizontal wind-sheared ribbon.
                Vector3 s0 = (side + Vector3.up * roll).normalized * hw;
                verts[vb + 0] = c - fwd * hl - s0;
                verts[vb + 1] = c + fwd * hl - s0;
                verts[vb + 2] = c + fwd * hl + s0;
                verts[vb + 3] = c - fwd * hl + s0;
                uvs[vb + 0] = new Vector2(0f, 0f);
                uvs[vb + 1] = new Vector2(1f, 0f);
                uvs[vb + 2] = new Vector2(1f, 1f);
                uvs[vb + 3] = new Vector2(0f, 1f);
                norms[vb + 0] = norms[vb + 1] = norms[vb + 2] = norms[vb + 3] = Vector3.up;
                cols[vb + 0] = botTint; cols[vb + 1] = topTint; cols[vb + 2] = topTint; cols[vb + 3] = botTint;

                // Strip 1: tilted wispy veil adding soft thickness when viewed from the side.
                Vector3 upTilt = (Vector3.up * 0.72f + side * 0.42f).normalized * (hw * 0.62f);
                verts[vb + 4] = c - fwd * (hl * 0.85f) - upTilt;
                verts[vb + 5] = c + fwd * (hl * 0.85f) - upTilt;
                verts[vb + 6] = c + fwd * (hl * 0.85f) + upTilt;
                verts[vb + 7] = c - fwd * (hl * 0.85f) + upTilt;
                uvs[vb + 4] = new Vector2(0f, 0f);
                uvs[vb + 5] = new Vector2(1f, 0f);
                uvs[vb + 6] = new Vector2(1f, 1f);
                uvs[vb + 7] = new Vector2(0f, 1f);
                norms[vb + 4] = norms[vb + 5] = norms[vb + 6] = norms[vb + 7] = Vector3.up;
                cols[vb + 4] = botTint; cols[vb + 5] = botTint; cols[vb + 6] = topTint; cols[vb + 7] = topTint;

                tris[tb + 0] = vb + 0; tris[tb + 1] = vb + 1; tris[tb + 2] = vb + 2;
                tris[tb + 3] = vb + 0; tris[tb + 4] = vb + 2; tris[tb + 5] = vb + 3;
                tris[tb + 6] = vb + 4; tris[tb + 7] = vb + 5; tris[tb + 8] = vb + 6;
                tris[tb + 9] = vb + 4; tris[tb + 10] = vb + 6; tris[tb + 11] = vb + 7;
            }

            var mesh = new Mesh { name = "TornCloudWisps" };
            mesh.indexFormat = totalV > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.colors = cols;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh BuildCumulusCloud(int variant, bool towering, bool moody, bool industrial)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
            {
                int rSeed = 96100 + variant * 353 + (towering ? 1200 : 0) + (moody ? 2500 : 0) + (industrial ? 3900 : 0);
                var rRng = new System.Random(rSeed);
                RealCloudPalette rPal = GetRealCloudPalette(moody, industrial);

                if (!towering)
                {
                    // 11 overlapping 3-scale noisy soft lumps (462 verts, 880 tris) — flat dark underside, billowing sunlit cauliflower crest!
                    float flatBaseYR = -1.05f;
                    float flatBandR  = 1.55f;
                    float minYR      = -1.05f;
                    float maxYR      = 4.75f;
                    Vector3 cCenter = new Vector3(0f, 1.15f, 0f);
                    Vector3 cExtent = new Vector3(6.4f, 3.3f, 4.7f);
                    float cShiftX = variant == 0 ? -0.75f : (variant == 1 ? 0.85f : (variant == 2 ? -0.25f : 1.05f));
                    float cShiftZ = (variant & 1) == 0 ? 0.35f : -0.35f;

                    var lumps = new RealCloudLump[11];
                    // Broad flat condensation shelf built from 4 overlapping base pillows.
                    lumps[0] = new RealCloudLump { Center = new Vector3(0f, -0.10f, 0f), Radii = new Vector3(4.2f, 1.75f, 3.2f), NoiseAmp = 0.20f, Seed = rSeed + 11 };
                    lumps[1] = new RealCloudLump { Center = new Vector3(-3.4f, -0.05f, SceneryNoise.Range(rRng, -0.6f, 0.7f)), Radii = new Vector3(2.85f, 1.50f, 2.55f), NoiseAmp = 0.22f, Seed = rSeed + 23 };
                    lumps[2] = new RealCloudLump { Center = new Vector3( 3.4f, -0.10f, SceneryNoise.Range(rRng, -0.7f, 0.6f)), Radii = new Vector3(2.80f, 1.45f, 2.50f), NoiseAmp = 0.22f, Seed = rSeed + 37 };
                    lumps[3] = new RealCloudLump { Center = new Vector3(SceneryNoise.Range(rRng, -1.2f, 1.2f), 0.15f, 2.05f), Radii = new Vector3(2.75f, 1.55f, 2.05f), NoiseAmp = 0.24f, Seed = rSeed + 53 };
                    // Mid billowing flank puffs.
                    lumps[4] = new RealCloudLump { Center = new Vector3(SceneryNoise.Range(rRng, -1.2f, 1.2f), 0.25f, -1.95f), Radii = new Vector3(2.70f, 1.55f, 2.00f), NoiseAmp = 0.24f, Seed = rSeed + 71 };
                    lumps[5] = new RealCloudLump { Center = new Vector3(-2.45f, SceneryNoise.Range(rRng, 0.95f, 1.45f), 0.45f), Radii = new Vector3(2.35f, 1.75f, 2.15f), NoiseAmp = 0.25f, Seed = rSeed + 89 };
                    lumps[6] = new RealCloudLump { Center = new Vector3( 2.40f, SceneryNoise.Range(rRng, 0.85f, 1.35f), -0.40f), Radii = new Vector3(2.30f, 1.70f, 2.10f), NoiseAmp = 0.25f, Seed = rSeed + 107 };
                    // Rising cauliflower upper domes & sunlit summit turrets!
                    lumps[7] = new RealCloudLump { Center = new Vector3(cShiftX, SceneryNoise.Range(rRng, 1.85f, 2.25f), cShiftZ), Radii = new Vector3(2.75f, 2.25f, 2.45f), NoiseAmp = 0.26f, Seed = rSeed + 127 };
                    lumps[8] = new RealCloudLump { Center = new Vector3(cShiftX - 1.55f, SceneryNoise.Range(rRng, 1.65f, 2.15f), -cShiftZ * 0.8f), Radii = new Vector3(2.05f, 1.80f, 1.90f), NoiseAmp = 0.27f, Seed = rSeed + 149 };
                    lumps[9] = new RealCloudLump { Center = new Vector3(cShiftX + 1.45f, SceneryNoise.Range(rRng, 1.55f, 2.05f), cShiftZ * 0.9f), Radii = new Vector3(1.95f, 1.70f, 1.85f), NoiseAmp = 0.27f, Seed = rSeed + 173 };
                    lumps[10] = new RealCloudLump { Center = new Vector3(cShiftX * 0.7f, SceneryNoise.Range(rRng, 2.75f, 3.25f), cShiftZ * 0.5f), Radii = new Vector3(1.85f, 1.65f, 1.70f), NoiseAmp = 0.28f, Seed = rSeed + 199 };

                    return BuildRealCloudFromLumps("Cumulus_" + variant, lumps, flatBaseYR, flatBandR, minYR, maxYR, cCenter, cExtent, rPal, scaleRef: 2.8f);
                }
                else
                {
                    // 15 overlapping 3-scale noisy cauliflower lumps (630 verts, 1200 tris) — grand towering cumulonimbus!
                    float flatBaseYR = -1.6f;
                    float flatBandR  = 3.2f;
                    float minYR      = -1.6f;
                    float maxYR      = 21.2f;
                    Vector3 cCenter = new Vector3(0f, 7.2f, 0f);
                    Vector3 cExtent = new Vector3(17.0f, 12.8f, 12.0f);
                    float sShift = variant == 0 ? 1.8f : (variant == 1 ? -2.2f : (variant == 2 ? 0.6f : -1.2f));

                    var lumps = new RealCloudLump[15];
                    // Broad dark flat atmospheric shelf (5 overlapping base pillows).
                    lumps[0] = new RealCloudLump { Center = new Vector3(0f, 0.5f, 0f), Radii = new Vector3(11.5f, 4.2f, 8.6f), NoiseAmp = 0.20f, Seed = rSeed + 19 };
                    lumps[1] = new RealCloudLump { Center = new Vector3(-9.8f, 0.8f, 1.8f), Radii = new Vector3(7.6f, 3.9f, 6.8f), NoiseAmp = 0.22f, Seed = rSeed + 37 };
                    lumps[2] = new RealCloudLump { Center = new Vector3( 9.8f, 0.7f, -1.6f), Radii = new Vector3(7.8f, 3.8f, 6.8f), NoiseAmp = 0.22f, Seed = rSeed + 59 };
                    lumps[3] = new RealCloudLump { Center = new Vector3(-2.5f, 1.2f, 6.2f), Radii = new Vector3(7.8f, 4.0f, 5.4f), NoiseAmp = 0.23f, Seed = rSeed + 79 };
                    lumps[4] = new RealCloudLump { Center = new Vector3( 2.8f, 1.1f, -6.0f), Radii = new Vector3(7.6f, 3.9f, 5.4f), NoiseAmp = 0.23f, Seed = rSeed + 101 };
                    // Mid convective billowing tiers (5 overlapping shoulders).
                    lumps[5] = new RealCloudLump { Center = new Vector3(-7.6f, SceneryNoise.Range(rRng, 4.2f, 5.4f), 1.4f), Radii = new Vector3(6.6f, 4.6f, 5.9f), NoiseAmp = 0.24f, Seed = rSeed + 127 };
                    lumps[6] = new RealCloudLump { Center = new Vector3( 7.8f, SceneryNoise.Range(rRng, 3.8f, 5.0f), -1.5f), Radii = new Vector3(6.8f, 4.5f, 6.0f), NoiseAmp = 0.24f, Seed = rSeed + 149 };
                    lumps[7] = new RealCloudLump { Center = new Vector3(sShift * 0.5f, SceneryNoise.Range(rRng, 5.6f, 6.8f), 4.2f), Radii = new Vector3(6.2f, 4.7f, 5.2f), NoiseAmp = 0.25f, Seed = rSeed + 173 };
                    lumps[8] = new RealCloudLump { Center = new Vector3(-sShift * 0.4f, SceneryNoise.Range(rRng, 5.2f, 6.4f), -4.0f), Radii = new Vector3(6.0f, 4.5f, 5.2f), NoiseAmp = 0.25f, Seed = rSeed + 197 };
                    lumps[9] = new RealCloudLump { Center = new Vector3(sShift - 4.2f, SceneryNoise.Range(rRng, 8.6f, 9.8f), -0.8f), Radii = new Vector3(5.6f, 5.0f, 5.2f), NoiseAmp = 0.26f, Seed = rSeed + 223 };
                    // Upper towering cauliflower domes & sunlit summit turrets!
                    lumps[10] = new RealCloudLump { Center = new Vector3(sShift + 4.0f, SceneryNoise.Range(rRng, 8.4f, 9.6f), 1.2f), Radii = new Vector3(5.5f, 4.9f, 5.1f), NoiseAmp = 0.26f, Seed = rSeed + 241 };
                    lumps[11] = new RealCloudLump { Center = new Vector3(sShift, SceneryNoise.Range(rRng, 10.6f, 11.8f), 0.4f), Radii = new Vector3(6.2f, 5.6f, 5.6f), NoiseAmp = 0.27f, Seed = rSeed + 269 };
                    float tOff = (variant & 1) == 0 ? -1.8f : 1.9f;
                    lumps[12] = new RealCloudLump { Center = new Vector3(sShift + tOff, SceneryNoise.Range(rRng, 14.8f, 16.0f), -0.4f), Radii = new Vector3(4.6f, 4.4f, 4.4f), NoiseAmp = 0.28f, Seed = rSeed + 293 };
                    lumps[13] = new RealCloudLump { Center = new Vector3(sShift - tOff * 1.15f, SceneryNoise.Range(rRng, 13.4f, 14.8f), 1.4f), Radii = new Vector3(4.1f, 3.9f, 3.9f), NoiseAmp = 0.28f, Seed = rSeed + 317 };
                    lumps[14] = new RealCloudLump { Center = new Vector3(sShift + tOff * 0.45f, SceneryNoise.Range(rRng, 17.2f, 18.4f), 0.2f), Radii = new Vector3(3.3f, 3.2f, 3.1f), NoiseAmp = 0.28f, Seed = rSeed + 347 };

                    return BuildRealCloudFromLumps("TowerCloud_" + variant, lumps, flatBaseYR, flatBandR, minYR, maxYR, cCenter, cExtent, rPal, scaleRef: 6.5f);
                }
            }

            var b = new SmoothMeshBuilder();
            int seed = 96100 + variant * 353 + (towering ? 1200 : 0) + (moody ? 2500 : 0) + (industrial ? 3900 : 0);
            var rng = new System.Random(seed);
            CloudPalette pal = GetCloudPalette(moody, industrial);

            if (!towering)
            {
                // 4 larger overlapping smooth lobes with a flattened cumulus base (~960 tris total).
                float flatBaseY = -1.05f;
                float flatBand  = 1.65f;
                float minY      = -1.05f;
                float maxY      = 4.65f;
                Vector3 cloudCenter = new Vector3(0f, 1.15f, 0f);
                Vector3 cloudExtent = new Vector3(6.2f, 3.2f, 4.6f);

                float crownShiftX = variant == 0 ? -0.75f : (variant == 1 ? 0.85f : (variant == 2 ? -0.25f : 1.05f));
                float crownShiftZ = (variant & 1) == 0 ? 0.35f : -0.35f;

                // Broad flattened base pillow.
                AddSmoothCloudLobe(b, new Vector3(0f, -0.05f, 0f),
                    new Vector3(5.3f + SceneryNoise.Range(rng, -0.3f, 0.4f), 2.05f, 3.9f + SceneryNoise.Range(rng, -0.2f, 0.3f)),
                    segs: 16, rings: 8, bumpAmp: 0.085f, seed: seed + 11,
                    flatBaseY, flatBand, minY, maxY, cloudCenter, cloudExtent, pal);

                // Lofty central-offset crown puff.
                AddSmoothCloudLobe(b, new Vector3(crownShiftX, SceneryNoise.Range(rng, 1.75f, 2.20f), crownShiftZ),
                    new Vector3(SceneryNoise.Range(rng, 3.2f, 3.7f), SceneryNoise.Range(rng, 2.35f, 2.75f), SceneryNoise.Range(rng, 2.85f, 3.30f)),
                    segs: 16, rings: 8, bumpAmp: 0.095f, seed: seed + 47,
                    flatBaseY, flatBand, minY, maxY, cloudCenter, cloudExtent, pal);

                // Left billowing shoulder puff.
                AddSmoothCloudLobe(b, new Vector3(SceneryNoise.Range(rng, -3.7f, -2.9f), SceneryNoise.Range(rng, 0.65f, 1.25f), SceneryNoise.Range(rng, -0.7f, 0.7f)),
                    new Vector3(SceneryNoise.Range(rng, 2.65f, 3.15f), SceneryNoise.Range(rng, 1.75f, 2.15f), SceneryNoise.Range(rng, 2.40f, 2.85f)),
                    segs: 14, rings: 8, bumpAmp: 0.090f, seed: seed + 83,
                    flatBaseY, flatBand, minY, maxY, cloudCenter, cloudExtent, pal);

                // Right billowing shoulder puff.
                AddSmoothCloudLobe(b, new Vector3(SceneryNoise.Range(rng, 2.9f, 3.8f), SceneryNoise.Range(rng, 0.55f, 1.15f), SceneryNoise.Range(rng, -0.7f, 0.7f)),
                    new Vector3(SceneryNoise.Range(rng, 2.60f, 3.20f), SceneryNoise.Range(rng, 1.65f, 2.10f), SceneryNoise.Range(rng, 2.35f, 2.80f)),
                    segs: 14, rings: 8, bumpAmp: 0.090f, seed: seed + 127,
                    flatBaseY, flatBand, minY, maxY, cloudCenter, cloudExtent, pal);

                return b.ToMesh("Cumulus_" + variant);
            }
            else
            {
                // Grand towering cumulus horizon cloud / stormhead built from 5 large overlapping smooth lobes (~1,184 tris total).
                float flatBaseY = -1.6f;
                float flatBand  = 3.4f;
                float minY      = -1.6f;
                float maxY      = 20.6f;
                Vector3 cloudCenter = new Vector3(0f, 7.2f, 0f);
                Vector3 cloudExtent = new Vector3(16.5f, 12.5f, 11.5f);

                float summitShift = variant == 0 ? 1.8f : (variant == 1 ? -2.2f : (variant == 2 ? 0.6f : -1.2f));

                // Wide flat-bottomed cloud base shelf.
                AddSmoothCloudLobe(b, new Vector3(0f, 0.6f, 0f),
                    new Vector3(14.6f, 4.7f, 10.4f),
                    segs: 16, rings: 8, bumpAmp: 0.085f, seed: seed + 19,
                    flatBaseY, flatBand, minY, maxY, cloudCenter, cloudExtent, pal);

                // Left & right billowing mid-level shoulders.
                AddSmoothCloudLobe(b, new Vector3(-8.2f + SceneryNoise.Range(rng, -0.8f, 0.8f), SceneryNoise.Range(rng, 3.8f, 5.1f), SceneryNoise.Range(rng, 0.4f, 2.2f)),
                    new Vector3(SceneryNoise.Range(rng, 7.8f, 9.0f), SceneryNoise.Range(rng, 4.8f, 5.6f), SceneryNoise.Range(rng, 7.0f, 8.0f)),
                    segs: 14, rings: 8, bumpAmp: 0.090f, seed: seed + 61,
                    flatBaseY, flatBand, minY, maxY, cloudCenter, cloudExtent, pal);

                AddSmoothCloudLobe(b, new Vector3(8.5f + SceneryNoise.Range(rng, -0.8f, 0.8f), SceneryNoise.Range(rng, 3.4f, 4.8f), SceneryNoise.Range(rng, -2.2f, -0.3f)),
                    new Vector3(SceneryNoise.Range(rng, 8.0f, 9.2f), SceneryNoise.Range(rng, 4.6f, 5.4f), SceneryNoise.Range(rng, 7.2f, 8.2f)),
                    segs: 14, rings: 8, bumpAmp: 0.090f, seed: seed + 109,
                    flatBaseY, flatBand, minY, maxY, cloudCenter, cloudExtent, pal);

                // Grand billowing cauliflower main dome.
                AddSmoothCloudLobe(b, new Vector3(summitShift, SceneryNoise.Range(rng, 9.2f, 10.4f), 0.4f),
                    new Vector3(SceneryNoise.Range(rng, 7.4f, 8.4f), SceneryNoise.Range(rng, 6.3f, 7.2f), SceneryNoise.Range(rng, 6.6f, 7.5f)),
                    segs: 16, rings: 8, bumpAmp: 0.095f, seed: seed + 173,
                    flatBaseY, flatBand, minY, maxY, cloudCenter, cloudExtent, pal);

                // Sunlit crowning summit turret.
                float turretOffX = (variant & 1) == 0 ? -1.4f : 1.6f;
                AddSmoothCloudLobe(b, new Vector3(summitShift + turretOffX, SceneryNoise.Range(rng, 14.6f, 16.0f), -0.3f),
                    new Vector3(SceneryNoise.Range(rng, 5.0f, 5.8f), SceneryNoise.Range(rng, 4.6f, 5.4f), SceneryNoise.Range(rng, 4.7f, 5.4f)),
                    segs: 14, rings: 8, bumpAmp: 0.100f, seed: seed + 241,
                    flatBaseY, flatBand, minY, maxY, cloudCenter, cloudExtent, pal);

                return b.ToMesh("TowerCloud_" + variant);
            }
        }

        static Mesh BuildCloudBankPuff(int variant, bool moody, bool industrial)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
            {
                int rSeed = 96800 + variant * 277 + (moody ? 1400 : 0) + (industrial ? 2900 : 0);
                var rRng = new System.Random(rSeed);
                RealCloudPalette rPal = GetRealCloudPalette(moody, industrial);

                // 7 overlapping 3-scale noisy lumps (294 verts < 342 old!) dissolving the cloud-deck edge naturally.
                float flatBaseYR = -1.25f;
                float flatBandR  = 1.40f;
                float minYR      = -1.25f;
                float maxYR      = 3.25f;
                Vector3 cCenter = new Vector3(0f, 0.55f, 0f);
                Vector3 cExtent = new Vector3(4.7f, 2.5f, 3.7f);
                float sx = variant == 0 ? -0.95f : (variant == 1 ? 1.05f : -0.35f);

                var lumps = new[]
                {
                    new RealCloudLump { Center = new Vector3(0f, -0.15f, 0f), Radii = new Vector3(3.2f, 1.45f, 2.75f), NoiseAmp = 0.22f, Seed = rSeed + 13 },
                    new RealCloudLump { Center = new Vector3(-2.35f, -0.05f, 0.55f), Radii = new Vector3(2.15f, 1.30f, 2.00f), NoiseAmp = 0.24f, Seed = rSeed + 31 },
                    new RealCloudLump { Center = new Vector3( 2.35f, -0.10f, -0.50f), Radii = new Vector3(2.10f, 1.25f, 1.95f), NoiseAmp = 0.24f, Seed = rSeed + 53 },
                    new RealCloudLump { Center = new Vector3(sx, SceneryNoise.Range(rRng, 1.05f, 1.45f), 0.35f), Radii = new Vector3(2.15f, 1.65f, 2.00f), NoiseAmp = 0.26f, Seed = rSeed + 79 },
                    new RealCloudLump { Center = new Vector3(-sx * 1.15f, SceneryNoise.Range(rRng, 0.65f, 1.05f), -0.55f), Radii = new Vector3(1.95f, 1.35f, 1.85f), NoiseAmp = 0.26f, Seed = rSeed + 107 },
                    new RealCloudLump { Center = new Vector3(0.35f, 0.45f, 1.65f), Radii = new Vector3(1.90f, 1.25f, 1.55f), NoiseAmp = 0.25f, Seed = rSeed + 139 },
                    new RealCloudLump { Center = new Vector3(sx * 0.6f, SceneryNoise.Range(rRng, 1.75f, 2.15f), -0.15f), Radii = new Vector3(1.45f, 1.20f, 1.35f), NoiseAmp = 0.28f, Seed = rSeed + 173 }
                };

                return BuildRealCloudFromLumps("CloudBankPuff_" + variant, lumps, flatBaseYR, flatBandR, minYR, maxYR, cCenter, cExtent, rPal, scaleRef: 2.2f);
            }

            var b = new SmoothMeshBuilder();
            int seed = 96800 + variant * 277 + (moody ? 1400 : 0) + (industrial ? 2900 : 0);
            var rng = new System.Random(seed);
            CloudPalette pal = GetCloudPalette(moody, industrial);

            // Compact 3-lobe smooth flattened cloud bank puff (~672 tris) that dissolves the cloud-deck lane edge!
            float flatBaseY = -1.25f;
            float flatBand  = 1.45f;
            float minY      = -1.25f;
            float maxY      = 3.10f;
            Vector3 cloudCenter = new Vector3(0f, 0.55f, 0f);
            Vector3 cloudExtent = new Vector3(4.5f, 2.4f, 3.6f);

            float shiftX = variant == 0 ? -0.95f : (variant == 1 ? 1.05f : -0.35f);

            AddSmoothCloudLobe(b, new Vector3(0f, -0.10f, 0f),
                new Vector3(3.65f, 1.65f, 3.10f),
                segs: 14, rings: 8, bumpAmp: 0.085f, seed: seed + 13,
                flatBaseY, flatBand, minY, maxY, cloudCenter, cloudExtent, pal);

            AddSmoothCloudLobe(b, new Vector3(shiftX, SceneryNoise.Range(rng, 0.95f, 1.35f), 0.35f),
                new Vector3(SceneryNoise.Range(rng, 2.45f, 2.85f), SceneryNoise.Range(rng, 1.65f, 2.00f), SceneryNoise.Range(rng, 2.25f, 2.65f)),
                segs: 14, rings: 8, bumpAmp: 0.090f, seed: seed + 53,
                flatBaseY, flatBand, minY, maxY, cloudCenter, cloudExtent, pal);

            AddSmoothCloudLobe(b, new Vector3(-shiftX * 1.25f, SceneryNoise.Range(rng, 0.45f, 0.85f), -0.50f),
                new Vector3(SceneryNoise.Range(rng, 2.25f, 2.65f), SceneryNoise.Range(rng, 1.35f, 1.65f), SceneryNoise.Range(rng, 2.05f, 2.45f)),
                segs: 14, rings: 8, bumpAmp: 0.085f, seed: seed + 97,
                flatBaseY, flatBand, minY, maxY, cloudCenter, cloudExtent, pal);

            return b.ToMesh("CloudBankPuff_" + variant);
        }

        static Mesh BuildCloudWisp(int variant, bool industrial)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
            {
                int rSeed = 96950 + variant * 193 + (industrial ? 1700 : 0);
                RealCloudPalette rPal = GetRealCloudPalette(moody: false, industrial: industrial);

                // 5 elongated wind-sheared ragged cloud fragments (210 verts < 228 old!).
                float flatBaseYR = -0.60f;
                float flatBandR  = 0.78f;
                float minYR      = -0.60f;
                float maxYR      = 1.85f;
                Vector3 cCenter = new Vector3(0f, 0.28f, 0f);
                Vector3 cExtent = new Vector3(4.8f, 1.4f, 2.5f);
                float sgn = variant == 0 ? 1f : -1f;

                var lumps = new[]
                {
                    new RealCloudLump { Center = new Vector3(-2.45f * sgn, 0.02f, -0.35f), Radii = new Vector3(2.15f, 0.72f, 1.35f), NoiseAmp = 0.28f, Seed = rSeed + 17 },
                    new RealCloudLump { Center = new Vector3(-0.75f * sgn, 0.16f,  0.10f), Radii = new Vector3(2.35f, 0.96f, 1.75f), NoiseAmp = 0.26f, Seed = rSeed + 41 },
                    new RealCloudLump { Center = new Vector3( 1.15f * sgn, 0.36f,  0.24f), Radii = new Vector3(2.10f, 1.02f, 1.60f), NoiseAmp = 0.27f, Seed = rSeed + 67 },
                    new RealCloudLump { Center = new Vector3( 2.85f * sgn, 0.22f, -0.18f), Radii = new Vector3(1.75f, 0.68f, 1.20f), NoiseAmp = 0.30f, Seed = rSeed + 97 },
                    new RealCloudLump { Center = new Vector3( 0.25f * sgn, 0.68f, -0.12f), Radii = new Vector3(1.45f, 0.78f, 1.15f), NoiseAmp = 0.28f, Seed = rSeed + 131 }
                };

                return BuildRealCloudFromLumps("CloudWisp_" + variant, lumps, flatBaseYR, flatBandR, minYR, maxYR, cCenter, cExtent, rPal, scaleRef: 1.9f);
            }

            var b = new SmoothMeshBuilder();
            int seed = 96950 + variant * 193 + (industrial ? 1700 : 0);
            CloudPalette pal = GetCloudPalette(moody: false, industrial: industrial);

            // Airy 2-lobe smooth flattened cloud wisp (~448 tris).
            float flatBaseY = -0.65f;
            float flatBand  = 0.85f;
            float minY      = -0.65f;
            float maxY      = 1.85f;
            Vector3 cloudCenter = new Vector3(0f, 0.30f, 0f);
            Vector3 cloudExtent = new Vector3(4.2f, 1.4f, 2.6f);

            float dirSign = variant == 0 ? 1f : -1f;
            AddSmoothCloudLobe(b, new Vector3(-1.15f * dirSign, 0.08f, -0.15f),
                new Vector3(3.05f, 1.12f, 2.15f),
                segs: 14, rings: 8, bumpAmp: 0.080f, seed: seed + 17,
                flatBaseY, flatBand, minY, maxY, cloudCenter, cloudExtent, pal);

            AddSmoothCloudLobe(b, new Vector3(1.35f * dirSign, 0.42f, 0.22f),
                new Vector3(2.35f, 1.22f, 1.90f),
                segs: 14, rings: 8, bumpAmp: 0.085f, seed: seed + 67,
                flatBaseY, flatBand, minY, maxY, cloudCenter, cloudExtent, pal);

            return b.ToMesh("CloudWisp_" + variant);
        }

        static float SmoothMax(float a, float b, float k)
        {
            float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k);
            return Mathf.Lerp(a, b, h) + k * h * (1f - h);
        }

        /// <summary>
        /// Smooth C1 cellular billowing mound field in [0, 1] for the sky cloud-deck lane:
        /// broad rounded cumulus pillows (~8.4 m spacing) separated by soft curved hollows.
        /// </summary>
        static float SampleLaneBillow(float x, float z, int seed)
        {
            const float cellSize = 8.4f;
            int gx = Mathf.FloorToInt(x / cellSize);
            int gz = Mathf.FloorToInt(z / cellSize);

            float best = 0f;
            for (int dz = -1; dz <= 1; dz++)
            {
                int cz = gz + dz;
                for (int dx = -1; dx <= 1; dx++)
                {
                    int cx = gx + dx;
                    float jx = 0.18f + 0.64f * SceneryNoise.Hash(cx * 31 + 7, cz * 17 + 13, seed);
                    float jz = 0.18f + 0.64f * SceneryNoise.Hash(cx * 19 + 11, cz * 37 + 5, seed + 43);
                    float px = (cx + jx) * cellSize;
                    float pz = (cz + jz) * cellSize;

                    float rad = cellSize * (0.62f + 0.24f * SceneryNoise.Hash(cx * 13 + cz * 29, seed, 71));
                    float amp = 0.80f + 0.22f * SceneryNoise.Hash(cx * 23 - cz * 11, seed, 97);

                    float ddx = x - px;
                    float ddz = z - pz;
                    float u2 = (ddx * ddx + ddz * ddz) / (rad * rad);
                    if (u2 < 1f)
                    {
                        float s = 1f - u2;
                        float dome = s * s * amp;
                        best = SmoothMax(best, dome, 0.22f);
                    }
                }
            }

            float broadSwell = SceneryNoise.Fbm2D(x * 0.028f + 3.1f, z * 0.028f - 5.4f, 2, seed + 137);
            return Mathf.Clamp01(best * 0.82f + broadSwell * 0.24f - 0.04f);
        }

        /// <summary>
        /// Smooth, visibly lumpy billowing cumulus cloud deck underneath the flight lane:
        /// gentle rolling mounds (&lt;= 0.15 m vertical variation inside the driving width so plane
        /// clearance is unaffected), larger organic billows just outside the edges, smooth shared
        /// normals, soft blue-grey hollows between mounds, and sunlit crowns.
        /// </summary>
        public static Mesh BuildCloudDeckLaneMesh(Vector3[] lineL, Vector3[] lineR,
                                                  List<Vector3> centers, List<Vector3> rights,
                                                  bool factoryStyle, int seed)
        {
            int n = centers.Count;
            const int sub = 2;
            int rows = n * sub;
            const int prof = 21; // 0..3 left outer/shoulder, 4..14 lane interior (11 pts), 15..18 right shoulder/outer, 19..20 belly

            Color topBright = factoryStyle ? new Color(0.90f, 0.92f, 0.95f) : new Color(0.92f, 0.94f, 0.97f);
            Color warmCrest = factoryStyle ? new Color(0.94f, 0.93f, 0.90f) : new Color(0.96f, 0.95f, 0.91f);
            Color topMid    = factoryStyle ? new Color(0.72f, 0.78f, 0.87f) : new Color(0.75f, 0.82f, 0.91f);
            Color hollowCol = factoryStyle ? new Color(0.52f, 0.61f, 0.74f) : new Color(0.56f, 0.67f, 0.82f);
            Color rimShade  = factoryStyle ? new Color(0.49f, 0.58f, 0.70f) : new Color(0.55f, 0.66f, 0.80f);
            Color underCol  = factoryStyle ? new Color(0.38f, 0.46f, 0.58f) : new Color(0.45f, 0.56f, 0.72f);

            bool realBake = SceneryMeshBuilder.BakeSurfaces;
            if (realBake)
            {
                if (factoryStyle)
                {
                    // Sky Factory Sunset cloud deck: apricot-kissed crests over dusty slate-lavender hollows & dark belly.
                    topBright = new Color(0.94f, 0.88f, 0.84f);
                    warmCrest = new Color(0.98f, 0.89f, 0.83f);
                    topMid    = new Color(0.73f, 0.72f, 0.77f);
                    hollowCol = new Color(0.47f, 0.50f, 0.60f);
                    rimShade  = new Color(0.44f, 0.47f, 0.58f);
                    underCol  = new Color(0.32f, 0.35f, 0.45f);
                }
                else
                {
                    // Sky Meadow real clear sky cloud deck: warm cream tops, deep cool powder-blue hollows & dark flat undersides.
                    // The noon sun adds a lot: lighter tops than these end as one white area without any shape.
                    topBright = new Color(0.78f, 0.81f, 0.86f);
                    warmCrest = new Color(0.84f, 0.81f, 0.76f);
                    topMid    = new Color(0.61f, 0.69f, 0.80f);
                    hollowCol = new Color(0.40f, 0.51f, 0.68f);
                    rimShade  = new Color(0.40f, 0.51f, 0.68f);
                    underCol  = new Color(0.36f, 0.45f, 0.60f);
                }
            }

            // Match WorldLook sun direction for Sky Meadow vs Sky Factory so sunlit mound crests align with the directional sun.
            Vector3 worldSunDir = -(Quaternion.Euler(realBake ? (factoryStyle ? 16f : 43f) : (factoryStyle ? 32f : 30f), factoryStyle ? -42f : 42f, 0f) * Vector3.forward);
            int billowSeed = seed + 51;

            int vertCount = rows * prof;
            var verts   = new Vector3[vertCount];
            var norms   = new Vector3[vertCount];
            var cols    = new Color[vertCount];
            var uvs     = new Vector2[vertCount];
            var uv4     = realBake ? new List<Vector4>(vertCount) : null;
            var billows = new float[vertCount];

            for (int rIdx = 0; rIdx < rows; rIdx++)
            {
                int i0 = rIdx / sub;
                int i1 = (i0 + 1) % n;
                float frac = (rIdx % sub) / (float)sub;
                float sIdx = i0 + frac;
                float loopAng = (sIdx / (float)n) * (Mathf.PI * 2f);

                Vector3 pL = Vector3.Lerp(lineL[i0], lineL[i1], frac);
                Vector3 pR = Vector3.Lerp(lineR[i0], lineR[i1], frac);
                Vector3 cen = Vector3.Lerp(centers[i0], centers[i1], frac);
                Vector3 rgt = Vector3.Lerp(rights[i0], rights[i1], frac);
                if (rgt.sqrMagnitude > 1e-6f) rgt.Normalize();
                else rgt = rights[i0];

                Vector3 outL = BiomePlaceUtil.OutwardDir(pL, cen, rgt, -1);
                Vector3 outR = BiomePlaceUtil.OutwardDir(pR, cen, rgt,  1);
                float baseY = cen.y;

                // Seamless periodic outer-edge cloud bank modulation + world-space cellular billows.
                float fL1 = Mathf.Sin(loopAng * 13f + seed * 0.13f);
                float fL2 = Mathf.Cos(loopAng * 27f - seed * 0.21f);
                float fR1 = Mathf.Sin(loopAng * 11f + 2.1f + seed * 0.17f);
                float fR2 = Mathf.Cos(loopAng * 25f + 1.3f - seed * 0.19f);

                Vector3 probeCrestL = pL + outL * 2.1f;
                Vector3 probeCrestR = pR + outR * 2.1f;
                float bCrestL = SampleLaneBillow(probeCrestL.x, probeCrestL.z, billowSeed);
                float bCrestR = SampleLaneBillow(probeCrestR.x, probeCrestR.z, billowSeed);

                float crestOutL = 1.75f + 0.85f * bCrestL;
                float crestOutR = 1.75f + 0.85f * bCrestR;
                float edgePushL = Mathf.Max(crestOutL + 1.35f, 4.7f + 1.55f * fL1 + 0.70f * fL2 + 1.35f * bCrestL);
                float edgePushR = Mathf.Max(crestOutR + 1.35f, 4.7f + 1.55f * fR1 + 0.70f * fR2 + 1.35f * bCrestR);

                float ridgeHL = 0.48f + 0.88f * bCrestL + 0.34f * fL1 + 0.16f * fL2;
                float ridgeHR = 0.48f + 0.88f * bCrestR + 0.34f * fR1 + 0.16f * fR2;
                float bellyDepth = 4.6f + 1.15f * Mathf.Sin(loopAng * 9f + 0.8f);

                int rowBase = rIdx * prof;

                // 0: outer-left lower curl tucked under the cloud edge.
                verts[rowBase + 0] = new Vector3(pL.x + outL.x * (edgePushL + 1.75f), baseY - 1.60f - bCrestL * 0.30f, pL.z + outL.z * (edgePushL + 1.75f));
                billows[rowBase + 0] = 0f;

                // 1: outer-left billowing flank.
                verts[rowBase + 1] = new Vector3(pL.x + outL.x * (edgePushL + 0.45f), baseY + ridgeHL * 0.50f, pL.z + outL.z * (edgePushL + 0.45f));
                billows[rowBase + 1] = bCrestL * 0.45f;

                // 2: outer-left raised cloud bank crest (larger billows just outside the lane edge!).
                verts[rowBase + 2] = new Vector3(pL.x + outL.x * crestOutL, baseY + ridgeHL, pL.z + outL.z * crestOutL);
                billows[rowBase + 2] = bCrestL;

                // 3: left edge shoulder just outside Wall_L.
                Vector3 shL = pL + outL * 0.40f;
                float bShL = SampleLaneBillow(shL.x, shL.z, billowSeed);
                verts[rowBase + 3] = new Vector3(shL.x, baseY - 0.10f + bShL * 0.30f, shL.z);
                billows[rowBase + 3] = bShL;

                // 4..14: 11 interior lane stations — gentle rolling cloud mounds strictly <= 0.142 m variation
                //        and strictly below baseY - 0.10 m so planes' clearance is completely unaffected!
                for (int k = 0; k < 11; k++)
                {
                    float u = Mathf.Lerp(0.04f, 0.96f, k / 10f);
                    Vector3 lp = Vector3.Lerp(pL, pR, u);
                    float bVal = SampleLaneBillow(lp.x, lp.z, billowSeed);
                    float yOff = -0.250f + bVal * 0.142f; // [-0.250 m .. -0.108 m], max variation 0.142 m <= 0.15 m
                    verts[rowBase + 4 + k] = new Vector3(lp.x, baseY + yOff, lp.z);
                    billows[rowBase + 4 + k] = bVal;
                }

                // 15: right edge shoulder just outside Wall_R.
                Vector3 shR = pR + outR * 0.40f;
                float bShR = SampleLaneBillow(shR.x, shR.z, billowSeed);
                verts[rowBase + 15] = new Vector3(shR.x, baseY - 0.10f + bShR * 0.30f, shR.z);
                billows[rowBase + 15] = bShR;

                // 16: outer-right raised cloud bank crest.
                verts[rowBase + 16] = new Vector3(pR.x + outR.x * crestOutR, baseY + ridgeHR, pR.z + outR.z * crestOutR);
                billows[rowBase + 16] = bCrestR;

                // 17: outer-right billowing flank.
                verts[rowBase + 17] = new Vector3(pR.x + outR.x * (edgePushR + 0.45f), baseY + ridgeHR * 0.50f, pR.z + outR.z * (edgePushR + 0.45f));
                billows[rowBase + 17] = bCrestR * 0.45f;

                // 18: outer-right lower curl.
                verts[rowBase + 18] = new Vector3(pR.x + outR.x * (edgePushR + 1.75f), baseY - 1.60f - bCrestR * 0.30f, pR.z + outR.z * (edgePushR + 1.75f));
                billows[rowBase + 18] = 0f;

                // 19 & 20: thick rounded cumulus belly underneath the deck.
                Vector3 bellyR = Vector3.Lerp(pL, pR, 0.72f);
                verts[rowBase + 19] = new Vector3(bellyR.x, baseY - bellyDepth * 0.90f, bellyR.z);
                billows[rowBase + 19] = 0f;

                Vector3 bellyL = Vector3.Lerp(pL, pR, 0.28f);
                verts[rowBase + 20] = new Vector3(bellyL.x, baseY - bellyDepth * 0.90f, bellyL.z);
                billows[rowBase + 20] = 0f;

                for (int p = 0; p < prof; p++)
                    uvs[rowBase + p] = new Vector2(p / (float)prof, sIdx * 0.25f);
            }

            // Build closed smooth tubular strip around the entire loop.
            var tris = new int[rows * prof * 6];
            int ti = 0;
            for (int rIdx = 0; rIdx < rows; rIdx++)
            {
                int nextRow = (rIdx + 1) % rows;
                int r0 = rIdx * prof;
                int r1 = nextRow * prof;
                for (int p = 0; p < prof; p++)
                {
                    int pNext = (p + 1) % prof;
                    int a00 = r0 + p;
                    int a01 = r0 + pNext;
                    int a10 = r1 + p;
                    int a11 = r1 + pNext;

                    // Verified outward winding: Cross(a10-a00 (+fwd), a11-a00 (+fwd+right)) = +Y on top, -Y on belly.
                    tris[ti++] = a00; tris[ti++] = a10; tris[ti++] = a11;
                    tris[ti++] = a00; tris[ti++] = a11; tris[ti++] = a01;
                }
            }

            // Accumulate smooth area-weighted shared normals across every quad.
            for (int k = 0; k < tris.Length; k += 3)
            {
                int i0 = tris[k];
                int i1 = tris[k + 1];
                int i2 = tris[k + 2];
                Vector3 faceN = Vector3.Cross(verts[i1] - verts[i0], verts[i2] - verts[i0]);
                norms[i0] += faceN;
                norms[i1] += faceN;
                norms[i2] += faceN;
            }

            // Sculpt smooth pillowy normals & hollow-to-crest cloud shading across the deck.
            const float gradEps = 0.45f;
            for (int rIdx = 0; rIdx < rows; rIdx++)
            {
                int rowBase = rIdx * prof;
                for (int p = 0; p < prof; p++)
                {
                    int vi = rowBase + p;
                    Vector3 geomN = norms[vi].sqrMagnitude > 1e-8f ? norms[vi].normalized : Vector3.up;
                    Vector3 pos = verts[vi];
                    float bVal = billows[vi];

                    if (p >= 3 && p <= 15)
                    {
                        // Perturb vertex normals smoothly using the analytical billow gradient so gentle <= 0.15 m mounds
                        // catch crisp sunlit crests and cool shadowed slopes without raising geometry into plane clearance!
                        float dBdx = (SampleLaneBillow(pos.x + gradEps, pos.z, billowSeed) - SampleLaneBillow(pos.x - gradEps, pos.z, billowSeed)) / (2f * gradEps);
                        float dBdz = (SampleLaneBillow(pos.x, pos.z + gradEps, billowSeed) - SampleLaneBillow(pos.x, pos.z - gradEps, billowSeed)) / (2f * gradEps);
                        Vector3 billowN = new Vector3(-dBdx * 2.55f, 1.0f, -dBdz * 2.55f).normalized;
                        float blend = (p >= 4 && p <= 14) ? 0.85f : 0.48f;
                        Vector3 finalN = Vector3.Lerp(geomN, billowN, blend).normalized;
                        // Light spreads inside a cloud: it is bright from every side, most of all under a low sun.
                        if (realBake) finalN = (finalN + worldSunDir * (factoryStyle ? 1.15f : 0.45f)).normalized;
                        norms[vi] = finalN;

                        float sunFace = Mathf.Clamp01(Vector3.Dot(finalN, worldSunDir));
                        float sunBoost = Mathf.Clamp01((sunFace - 0.14f) / 0.68f);
                        float shadeT = Mathf.Clamp01(bVal * 0.76f + sunBoost * 0.24f);
                        Color laneCol = shadeT < 0.48f
                            ? Color.Lerp(hollowCol, topMid, shadeT / 0.48f)
                            : Color.Lerp(topMid, topBright, (shadeT - 0.48f) / 0.52f);

                        float crestWarm = SceneryNoise.SmoothStep(0.66f, 0.96f, bVal) * SceneryNoise.SmoothStep(0.45f, 0.88f, sunFace);
                        cols[vi] = Color.Lerp(laneCol, warmCrest, crestWarm * 0.45f);
                    }
                    else if (p == 2 || p == 16)
                    {
                        norms[vi] = geomN;
                        float sunFace = Mathf.Clamp01(Vector3.Dot(geomN, worldSunDir));
                        float shadeT = Mathf.Clamp01(bVal * 0.65f + sunFace * 0.35f);
                        Color crestCol = shadeT < 0.45f
                            ? Color.Lerp(rimShade, topMid, shadeT / 0.45f)
                            : Color.Lerp(topMid, topBright, (shadeT - 0.45f) / 0.55f);
                        cols[vi] = Color.Lerp(crestCol, warmCrest, SceneryNoise.SmoothStep(0.62f, 0.95f, bVal) * sunFace * 0.42f);
                    }
                    else if (p == 1 || p == 17)
                    {
                        norms[vi] = geomN;
                        cols[vi] = Color.Lerp(underCol, rimShade, 0.55f + bVal * 0.45f);
                    }
                    else
                    {
                        norms[vi] = geomN;
                        cols[vi] = underCol;
                    }

                    if (realBake)
                    {
                        cols[vi].a = 1f;
                        float occW = (p >= 4 && p <= 14) ? Mathf.Lerp(0.24f, 0.0f, bVal)
                            : ((p == 2 || p == 3 || p == 15 || p == 16) ? Mathf.Lerp(0.30f, 0.04f, bVal)
                            : ((p == 1 || p == 17) ? 0.36f : 0.50f));
                        uv4.Add(new Vector4(0f, 0f, 0f, occW));
                    }
                }
            }

            var mesh = new Mesh { name = "CloudDeckLane" };
            mesh.indexFormat = vertCount > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.vertices = verts;
            mesh.normals = norms;
            if (realBake)
                mesh.SetUVs(0, uv4);
            else
                mesh.uv = uvs;
            mesh.colors = cols;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        // =====================================================================================
        //  4. SKY LEVEL RING GATES & FLOATING LANDMARKS
        // =====================================================================================

        static Mesh BuildSkyRingGate(float halfWidth, int variant, bool factoryStyle, bool glowPass)
        {
            var b = new SceneryMeshBuilder();
            // Wide sculpted aerial hoop spanning cleanly around the flight lane so planes fly right through!
            // Shapes ONLY — zero letters, zero numbers, zero flags!
            float rx = halfWidth + 1.45f;
            float ry = 6.9f;
            float centerY = 3.85f;

            Color frameDark = factoryStyle ? new Color(0.20f, 0.24f, 0.30f) : new Color(0.76f, 0.80f, 0.88f);
            Color frameMain = factoryStyle ? new Color(0.36f, 0.41f, 0.48f) : new Color(0.95f, 0.96f, 0.98f);
            Color accentCol = factoryStyle
                ? (variant == 0 ? new Color(0.92f, 0.44f, 0.14f) : new Color(0.14f, 0.68f, 0.76f))
                : (variant == 0 ? new Color(0.98f, 0.78f, 0.24f) : new Color(0.28f, 0.78f, 0.96f));

            // Build upper & full hoop arc (from -25 deg below horizon on right around top to 205 deg on left)
            // so the ring sweeps gracefully out of the cloud deck edges and arches high overhead!
            const int arcSteps = 14;
            float aStart = -22f * Mathf.Deg2Rad;
            float aEnd   = 202f * Mathf.Deg2Rad;

            if (SceneryMeshBuilder.BakeSurfaces)
            {
                // Same opening as before. Sky Factory: painted steel. Sky Meadow: painted canvas over a steel frame, like the
                // gates of an air show (the rust photo under white paint looks like lichen).
                int steelSurf = factoryStyle ? RealLook.PaintedSteel : RealLook.Linen;
                float steelTint = factoryStyle ? 0.24f : 0.12f;
                Color steelBolt = factoryStyle ? new Color(0.24f, 0.27f, 0.32f) : new Color(0.44f, 0.46f, 0.50f);
                if (!factoryStyle) frameDark = new Color(0.30f, 0.32f, 0.36f);
                Color housingDk = new Color(0.16f, 0.18f, 0.22f);

                for (int k = 0; k < arcSteps; k++)
                {
                    float u0 = k / (float)arcSteps;
                    float u1 = (k + 1) / (float)arcSteps;
                    float ang0 = Mathf.Lerp(aStart, aEnd, u0);
                    float ang1 = Mathf.Lerp(aStart, aEnd, u1);
                    float angMid = (ang0 + ang1) * 0.5f;

                    Vector3 p0 = new Vector3(Mathf.Cos(ang0) * rx, centerY + Mathf.Sin(ang0) * ry, 0f);
                    Vector3 p1 = new Vector3(Mathf.Cos(ang1) * rx, centerY + Mathf.Sin(ang1) * ry, 0f);
                    Vector3 in0 = new Vector3(Mathf.Cos(ang0) * (rx - 0.64f), centerY + Mathf.Sin(ang0) * (ry - 0.64f), 0f);
                    Vector3 in1 = new Vector3(Mathf.Cos(ang1) * (rx - 0.64f), centerY + Mathf.Sin(ang1) * (ry - 0.64f), 0f);
                    Vector3 midIn = (in0 + in1) * 0.5f;
                    Vector3 midOut = (p0 + p1) * 0.5f;
                    Vector3 radDir = new Vector3(Mathf.Cos(angMid), Mathf.Sin(angMid), 0f).normalized;

                    if (glowPass)
                    {
                        // Discrete aviation guide lamps mounted inside the inner ring housings (clear readability, real lamps not neon tube!).
                        GreenWorldMeshes.AddOrientedBeam(b, Vector3.Lerp(in0, in1, 0.22f), Vector3.Lerp(in0, in1, 0.78f),
                            0.14f, 0.18f, Color.white, Color.white, Vector3.forward);
                        if (k == 3 || k == 6 || k == 7 || k == 10)
                        {
                            // Lamp in the holder that the body pass mounts on the ring.
                            GreenWorldMeshes.AddOrientedBeam(b, midOut + radDir * 0.62f, midOut + radDir * 0.92f,
                                0.13f, 0.13f, Color.white, Color.white, Vector3.forward);
                        }
                    }
                    else
                    {
                        Color segCol = (k % 3 == 1) ? accentCol : frameMain;
                        Color segDk = Palette.Darker(segCol, 0.28f);

                        // Main riveted outer box-section painted steel beam + inner flange rail + diagonal truss brace!
                        SetSurf(b, steelSurf, steelTint, false, 0.08f);
                        GreenWorldMeshes.AddOrientedBeam(b, p0, p1, 0.40f, 0.58f, segDk, segCol, Vector3.forward);
                        SetSurf(b, RealLook.RustMetal, factoryStyle ? 0.44f : 0.30f, false, 0.18f);
                        GreenWorldMeshes.AddOrientedBeam(b, in0, in1, 0.12f, 0.42f, frameDark, steelBolt, Vector3.forward);
                        GreenWorldMeshes.AddOrientedBeam(b, p0, in1, 0.08f, 0.14f, frameDark, steelBolt, Vector3.forward);

                        // Bolted flange collar & visible bolt studs at every ring joint!
                        Vector3 rad0 = new Vector3(Mathf.Cos(ang0), Mathf.Sin(ang0), 0f).normalized;
                        GreenWorldMeshes.AddOrientedBeam(b, in0 - rad0 * 0.06f, p0 + rad0 * 0.36f, 0.10f, 0.66f, frameDark, steelBolt, Vector3.forward);
                        for (int bz = -1; bz <= 1; bz += 2)
                        {
                            Vector3 bp = p0 + rad0 * 0.10f + Vector3.forward * (bz * 0.58f);
                            GreenWorldMeshes.AddAxisBox(b, bp.x - 0.07f, bp.x + 0.07f, bp.y - 0.07f, bp.y + 0.07f, bp.z - 0.05f, bp.z + 0.05f, housingDk, steelBolt, steelBolt);
                        }

                        if (k == 3 || k == 6 || k == 7 || k == 10)
                        {
                            // Lamp holder on the ring: foot plate, four bars and a cap around the lamp.
                            Vector3 tan = Vector3.Cross(Vector3.forward, radDir).normalized;
                            GreenWorldMeshes.AddOrientedBeam(b, midOut + radDir * 0.34f, midOut + radDir * 0.60f, 0.20f, 0.20f, housingDk, housingDk, Vector3.forward);
                            GreenWorldMeshes.AddOrientedBeam(b, midOut + radDir * 0.92f, midOut + radDir * 1.02f, 0.21f, 0.21f, housingDk, housingDk, Vector3.forward);
                            for (int ca = -1; ca <= 1; ca += 2)
                                for (int cb = -1; cb <= 1; cb += 2)
                                {
                                    Vector3 co = tan * (ca * 0.17f) + Vector3.forward * (cb * 0.17f);
                                    GreenWorldMeshes.AddOrientedBeam(b, midOut + radDir * 0.58f + co, midOut + radDir * 0.94f + co, 0.022f, 0.022f, housingDk, housingDk, Vector3.forward);
                                }
                        }

                        // Dark steel hooded lamp bezel behind each inner guide lamp.
                        GreenWorldMeshes.AddOrientedBeam(b, Vector3.Lerp(in0, in1, 0.16f) + radDir * 0.14f, Vector3.Lerp(in0, in1, 0.84f) + radDir * 0.14f,
                            0.18f, 0.26f, housingDk, housingDk, Vector3.forward);

                        // Riveted aerodynamic outer wingtip fins & beacon brackets at 45, 90, 135 deg.
                        if (k == 3 || k == 7 || k == 11)
                        {
                            SetSurf(b, steelSurf, steelTint, false, 0.08f);
                            GreenWorldMeshes.AddOrientedBeam(b, p0, p0 + rad0 * 1.48f, 0.24f, 0.38f, Palette.Darker(accentCol, 0.26f), accentCol, Vector3.forward);
                            SetSurf(b, RealLook.RustMetal, 0.50f, false, 0.18f);
                            GreenWorldMeshes.AddOrientedBeam(b, p0 + rad0 * 0.62f, p1 + radDir * 0.22f, 0.08f, 0.12f, frameDark, steelBolt, Vector3.forward);
                        }
                    }
                }

                return b.ToMesh((factoryStyle ? "SkyGateFact" : "SkyGateMdw") + (glowPass ? "Glow_" : "_") + variant);
            }

            for (int k = 0; k < arcSteps; k++)
            {
                float u0 = k / (float)arcSteps;
                float u1 = (k + 1) / (float)arcSteps;
                float ang0 = Mathf.Lerp(aStart, aEnd, u0);
                float ang1 = Mathf.Lerp(aStart, aEnd, u1);

                Vector3 p0 = new Vector3(Mathf.Cos(ang0) * rx, centerY + Mathf.Sin(ang0) * ry, 0f);
                Vector3 p1 = new Vector3(Mathf.Cos(ang1) * rx, centerY + Mathf.Sin(ang1) * ry, 0f);
                Vector3 in0 = new Vector3(Mathf.Cos(ang0) * (rx - 0.62f), centerY + Mathf.Sin(ang0) * (ry - 0.62f), 0f);
                Vector3 in1 = new Vector3(Mathf.Cos(ang1) * (rx - 0.62f), centerY + Mathf.Sin(ang1) * (ry - 0.62f), 0f);

                if (glowPass)
                {
                    // Luminous inner route-guide glow ring + outer wingtip chevron nodes!
                    GreenWorldMeshes.AddOrientedBeam(b, in0, in1, 0.22f, 0.26f, Color.white, Color.white, Vector3.forward);
                    if (k == 3 || k == 6 || k == 7 || k == 10)
                    {
                        Vector3 mid = (p0 + p1) * 0.5f;
                        Vector3 outDir = new Vector3(mid.x / rx, (mid.y - centerY) / ry, 0f).normalized;
                        FoliageMeshes.AddDiamondPuff(b, mid + outDir * 0.75f, new Vector3(0.42f, 0.42f, 0.52f), Color.white, Color.white, Color.white);
                    }
                }
                else
                {
                    // Outer aerodynamic sculpted ring shell + contrasting accent ribs!
                    Color segCol = (k % 3 == 1) ? accentCol : frameMain;
                    GreenWorldMeshes.AddOrientedBeam(b, p0, p1, 0.42f, 0.56f, frameDark, segCol, Vector3.forward);

                    // Sculpted outer fin tabs at 45°, 90°, 135° for crisp readable skyway silhouette.
                    if (k == 3 || k == 7 || k == 11)
                    {
                        Vector3 outDir = new Vector3(Mathf.Cos(ang0), Mathf.Sin(ang0), 0f).normalized;
                        GreenWorldMeshes.AddOrientedBeam(b, p0, p0 + outDir * 1.45f, 0.24f, 0.36f, frameDark, accentCol, Vector3.forward);
                    }
                }
            }

            return b.ToMesh((factoryStyle ? "SkyGateFact" : "SkyGateMdw") + (glowPass ? "Glow_" : "_") + variant);
        }

        const int IslandSides = 12, IslandRings = 6;
        static readonly Vector3 IslandCrown = new Vector3(0f, 1.88f, 0f);

        static void IslandSize(int variant, out float rx, out float rz, out float depth)
        {
            rx = variant == 0 ? 11.5f : (variant == 1 ? 14.0f : 9.6f);
            rz = variant == 0 ? 9.8f : (variant == 1 ? 11.8f : 9.2f);
            depth = variant == 0 ? 16.5f : (variant == 1 ? 20.0f : 13.5f);
        }

        /// <summary>The rock rings of a real floating island from the bottom up; the last one is the edge of the meadow.</summary>
        static Vector3[] RealIslandRock(int variant, int seed)
        {
            float rx, rz, depth;
            IslandSize(variant, out rx, out rz, out depth);
            var rPoly = new Vector2[IslandSides];
            for (int j = 0; j < IslandSides; j++)
            {
                float a = (j / (float)IslandSides) * (Mathf.PI * 2f) + variant * 0.4f;
                float lobe = 0.82f + 0.20f * Mathf.Sin(a * 3f + variant) + 0.22f * SceneryNoise.Hash(j, seed, 5);
                rPoly[j] = new Vector2(Mathf.Cos(a) * rx * lobe, Mathf.Sin(a) * rz * lobe);
            }

            float[] rYV = { -depth, -depth * 0.62f, -depth * 0.28f, -1.25f, 0.05f, 1.00f };
            float[] rRS = {  0.07f,  0.38f,          0.76f,          1.05f, 1.04f, 0.94f };
            var rv = new Vector3[IslandRings * IslandSides];
            for (int r = 0; r < IslandRings; r++)
            {
                for (int j = 0; j < IslandSides; j++)
                {
                    float jr = 0.84f + 0.30f * SceneryNoise.Hash(r * 13 + j, seed, 17);
                    float yJ = (r > 0 && r < IslandRings - 1) ? (SceneryNoise.Hash(j, seed + r * 19, 23) - 0.5f) * 1.15f : 0f;
                    rv[r * IslandSides + j] = new Vector3(rPoly[j].x * rRS[r] * jr, rYV[r] + yJ, rPoly[j].y * rRS[r] * jr);
                }
            }
            return rv;
        }

        /// <summary>How far the rock ring reaches towards +Z between -halfW and halfW, and how high it is there.</summary>
        static float IslandFront(Vector3[] rock, int ring, float halfW, out float y)
        {
            float best = float.MinValue;
            y = 0f;
            for (int k = -3; k <= 3; k++)
            {
                float x = halfW * k / 3f;
                for (int j = 0; j < IslandSides; j++)
                {
                    Vector3 p = rock[ring * IslandSides + j], q = rock[ring * IslandSides + (j + 1) % IslandSides];
                    if ((p.x > x) == (q.x > x)) continue;
                    Vector3 at = Vector3.Lerp(p, q, (x - p.x) / (q.x - p.x));
                    if (at.z <= best || at.z < 0f) continue;
                    best = at.z;
                    y = at.y;
                }
            }
            return best;
        }

        /// <summary>Height of the meadow on a real island; past its edge the height of the edge.</summary>
        static float IslandMeadow(Vector3[] rock, float x, float z)
        {
            int top = (IslandRings - 1) * IslandSides;
            for (int j = 0; j < IslandSides; j++)
            {
                Vector3 p = rock[top + j], q = rock[top + (j + 1) % IslandSides];
                float det = p.x * q.z - p.z * q.x;
                if (Mathf.Abs(det) < 1e-5f) continue;
                float u = (x * q.z - z * q.x) / det, w = (p.x * z - p.z * x) / det; // point = u * p + w * q
                if (u < 0f || w < 0f) continue;
                float sum = u + w;
                if (sum > 1f) { u /= sum; w /= sum; sum = 1f; }
                return IslandCrown.y * (1f - sum) + p.y * u + q.y * w;
            }
            return IslandCrown.y;
        }

        const float IslandStream = 1.45f; // half as wide as the stream

        static Mesh BuildIslandFall(int variant)
        {
            int seed = 97100 + variant * 409;
            Vector3[] rock = RealIslandRock(variant, seed);
            float lipY, y;
            float lipZ = IslandFront(rock, IslandRings - 1, IslandStream, out lipY);
            // The water has to clear the rock that sticks out under the edge.
            float speed = 1.8f;
            for (int ring = IslandRings - 2; ring >= 2; ring--)
            {
                float z = IslandFront(rock, ring, IslandStream * 1.2f, out y);
                float t = RealFalls.Seconds(lipY - y);
                if (t > 0.05f) speed = Mathf.Max(speed, (z + 0.45f - lipZ) / Mathf.Max(0.05f, RealFalls.Reach(1f, t)));
            }
            return RealFalls.Build("IslandFall", new RealFalls.Shape
            {
                Lip = new Vector3(0f, lipY, lipZ),
                HalfWidth = IslandStream,
                Drop = 30f,
                Throw = Mathf.Min(speed, 4.5f),
                RunIn = lipZ * 0.52f,
                Bed = (x, z) => IslandMeadow(rock, x, z),
                Seed = seed + 71
            });
        }

        static Mesh BuildFloatingIsland(int variant, bool withWaterfall, bool factoryStyle)
        {
            var b = new SceneryMeshBuilder();
            int seed = 97100 + variant * 409 + (factoryStyle ? 900 : 0);

            Color rockDeep = factoryStyle ? new Color(0.22f, 0.25f, 0.30f) : new Color(0.32f, 0.28f, 0.24f);
            Color rockMid  = factoryStyle ? new Color(0.36f, 0.40f, 0.46f) : new Color(0.52f, 0.46f, 0.38f);
            Color rockRim  = factoryStyle ? new Color(0.48f, 0.53f, 0.58f) : new Color(0.64f, 0.58f, 0.47f);
            Color topEdge  = factoryStyle ? new Color(0.34f, 0.38f, 0.44f) : new Color(0.28f, 0.56f, 0.25f);
            Color topMain  = factoryStyle ? new Color(0.44f, 0.48f, 0.54f) : new Color(0.40f, 0.68f, 0.30f);
            Color topSun   = factoryStyle ? new Color(0.56f, 0.60f, 0.66f) : new Color(0.52f, 0.76f, 0.36f);

            const int segs = 10;
            float rx, rz, depth;
            IslandSize(variant, out rx, out rz, out depth);

            if (SceneryMeshBuilder.BakeSurfaces)
            {
                if (factoryStyle)
                {
                    // Sky Factory floating platform: heavy riveted industrial steel sky-dock (strictly RobotFactory loaded layers — NO Cliff/Rock!).
                    Color steelDk = new Color(0.18f, 0.21f, 0.26f);
                    Color steelMd = new Color(0.36f, 0.41f, 0.48f);
                    Color steelLt = new Color(0.54f, 0.59f, 0.64f);
                    Color concCol = new Color(0.52f, 0.52f, 0.50f);
                    Color hazCol  = variant == 0 ? new Color(0.86f, 0.42f, 0.16f) : new Color(0.18f, 0.62f, 0.68f);
                    Color rustCol = new Color(0.46f, 0.30f, 0.20f);

                    float hw = rx * 0.92f;
                    float hd = rz * 0.92f;

                    // Upper ConcreteFloor + TreadPlate landing/machinery deck matching classic top elevation (y = 0.0 .. 1.35 m).
                    SetSurf(b, RealLook.ConcreteFloor, 0.62f, false, 0.08f);
                    GreenWorldMeshes.AddAxisBox(b, -hw, hw, -0.45f, 1.10f, -hd, hd, steelDk, concCol, Palette.Lighter(concCol, 0.08f), includeBottom: true);
                    SetSurf(b, RealLook.TreadPlate, 0.64f, false, 0.06f);
                    GreenWorldMeshes.AddAxisBox(b, -hw * 0.72f, hw * 0.72f, 1.06f, 1.26f, -hd * 0.72f, hd * 0.72f, steelDk, steelMd, steelLt);
                    // Chipped painted steel hazard edge girder + bolted flange plates.
                    SetSurf(b, RealLook.PaintedSteel, 0.28f, false, 0.12f);
                    GreenWorldMeshes.AddAxisBox(b, -hw - 0.32f, hw + 0.32f, 0.15f, 1.15f, -hd - 0.32f, -hd + 0.25f, Palette.Darker(hazCol, 0.30f), hazCol, hazCol);
                    GreenWorldMeshes.AddAxisBox(b, -hw - 0.32f, hw + 0.32f, 0.15f, 1.15f, hd - 0.25f, hd + 0.32f, Palette.Darker(hazCol, 0.30f), hazCol, hazCol);
                    GreenWorldMeshes.AddAxisBox(b, -hw - 0.32f, -hw + 0.25f, 0.15f, 1.15f, -hd, hd, Palette.Darker(hazCol, 0.30f), hazCol, hazCol);
                    GreenWorldMeshes.AddAxisBox(b, hw - 0.25f, hw + 0.32f, 0.15f, 1.15f, -hd, hd, Palette.Darker(hazCol, 0.30f), hazCol, hazCol);

                    // Deep riveted steel girder undercarriage converging downward to a dark heavy engine core!
                    float coreY = -depth * 0.64f;
                    SetSurf(b, RealLook.RustMetal, 0.56f, false, 0.40f);
                    GreenWorldMeshes.AddAxisBox(b, -hw * 0.42f, hw * 0.42f, coreY, -0.40f, -hd * 0.42f, hd * 0.42f, steelDk, steelMd, steelDk, includeBottom: true);
                    // 4 heavy angled corner truss legs + cross-bracing struts.
                    for (int sx = -1; sx <= 1; sx += 2)
                    {
                        for (int sz = -1; sz <= 1; sz += 2)
                        {
                            Vector3 topC = new Vector3(sx * (hw - 0.6f), -0.35f, sz * (hd - 0.6f));
                            Vector3 botC = new Vector3(sx * (hw * 0.36f), coreY + 0.4f, sz * (hd * 0.36f));
                            GreenWorldMeshes.AddOrientedBeam(b, botC, topC, 0.48f, 0.48f, steelDk, steelMd, Vector3.right);
                            GreenWorldMeshes.AddOrientedBeam(b, new Vector3(sx * (hw - 0.6f), -0.35f, 0f), botC, 0.24f, 0.24f, steelDk, rustCol, Vector3.forward);
                        }
                    }

                    // Suspended industrial steel pressure tanks & flanged exhaust pipes hanging beneath the deck!
                    SetSurf(b, RealLook.PaintedSteel, 0.36f, false, 0.32f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float tx = side * (hw * 0.56f);
                        AddWrappedCylinder(b, new Vector3(tx, -3.4f, -hd * 0.58f), new Vector3(tx, -3.4f, hd * 0.58f), 1.45f, 1.45f, 10, steelDk, side > 0 ? hazCol : steelLt, true, true, 0.02f, seed + 40 + side);
                        SetSurf(b, RealLook.RustMetal, 0.58f, false, 0.28f);
                        AddWrappedCylinder(b, new Vector3(tx, -1.95f, -hd * 0.35f), new Vector3(tx, -0.35f, -hd * 0.35f), 0.32f, 0.32f, 6, steelDk, rustCol, false, false);
                        AddWrappedCylinder(b, new Vector3(tx, -1.95f,  hd * 0.35f), new Vector3(tx, -0.35f,  hd * 0.35f), 0.32f, 0.32f, 6, steelDk, rustCol, false, false);
                        SetSurf(b, RealLook.PaintedSteel, 0.36f, false, 0.32f);
                    }
                    // Central underside vertical exhaust thruster bell & pipe ring.
                    SetSurf(b, RealLook.RustMetal, 0.62f, false, 0.46f);
                    AddWrappedCylinder(b, new Vector3(0f, coreY - 2.6f, 0f), new Vector3(0f, coreY + 0.2f, 0f), 2.55f, 1.95f, 10, steelDk, rustCol, false, true);

                    // Compact corrugated pump/generator shack & pipe manifold tucked near rear deck edge (leaves center clear for landmarks!).
                    SetSurf(b, RealLook.Corrugated, 0.46f, false, 0.14f);
                    GreenWorldMeshes.AddAxisBox(b, -hw * 0.84f, -hw * 0.38f, 1.10f, 3.65f, -hd * 0.84f, -hd * 0.42f, steelDk, steelMd, steelLt);
                    SetSurf(b, RealLook.RustMetal, 0.56f, false, 0.16f);
                    AddWrappedCylinder(b, new Vector3(-hw * 0.36f, 1.10f, -hd * 0.64f), new Vector3(-hw * 0.36f, 5.20f, -hd * 0.64f), 0.34f, 0.28f, 7, steelDk, rustCol, true, false);
                    // Corner perimeter handrail stanchions.
                    for (int sx = -1; sx <= 1; sx += 2)
                    {
                        for (int sz = -1; sz <= 1; sz += 2)
                        {
                            float px = sx * (hw - 0.15f);
                            float pz = sz * (hd - 0.15f);
                            GreenWorldMeshes.AddAxisBox(b, px - 0.14f, px + 0.14f, 1.12f, 2.35f, pz - 0.14f, pz + 0.14f, steelDk, hazCol, hazCol);
                        }
                    }

                    return b.ToMesh("FloatIslFact_" + variant);
                }

                // Sky Meadow real floating island: craggy MossCliff/MossyRock underside + dangling Bark roots + Grass meadow cap + real leaf cards!
                const int rSegs = IslandSides, rCount = IslandRings;
                Vector3[] rv = RealIslandRock(variant, seed);

                // Stratified craggy cliff belly (strong underside shade!) rising to overhanging grassy rim!
                for (int s = 0; s < rCount - 1; s++)
                {
                    int surf = s <= 2 ? RealLook.MossCliff : (s == 3 ? RealLook.MossyRock : RealLook.Grass);
                    float tint = s == 4 ? 0.60f : 0.66f;
                    float shade = s == 0 ? 0.48f : (s == 1 ? 0.38f : (s == 2 ? 0.26f : (s == 3 ? 0.18f : 0.05f)));
                    SetSurf(b, surf, tint, false, shade);
                    Color c0 = s <= 1 ? rockDeep : (s == 2 ? rockMid : (s == 3 ? rockRim : topEdge));
                    Color c1 = s == 0 ? rockDeep : (s == 1 ? rockMid : (s == 2 ? rockRim : (s == 3 ? topEdge : topMain)));
                    for (int j = 0; j < rSegs; j++)
                    {
                        int jNext = (j + 1) % rSegs;
                        b.AddFlatQuad(rv[s * rSegs + j], rv[(s + 1) * rSegs + j], rv[(s + 1) * rSegs + jNext], rv[s * rSegs + jNext], c0, c1, c1, c0);
                    }
                }

                // Rolling meadow turf crown.
                SetSurf(b, RealLook.Grass, 0.62f, false, 0.02f);
                Vector3 capC = IslandCrown;
                int topRing = (rCount - 1) * rSegs;
                for (int j = 0; j < rSegs; j++)
                {
                    int jNext = (j + 1) % rSegs;
                    b.AddFlatTriangle(capC, rv[topRing + jNext], rv[topRing + j], topSun, topMain, topMain);
                }

                // Companion fractured floating rock chunks suspended below!
                AddFracturedRock(b, new Vector3(rx * 0.58f, -depth * 0.54f, rz * 0.36f), new Vector3(2.3f, 2.7f, 2.1f), seed + 221,
                    RealLook.MossyRock, 0.66f, rockDeep, rockMid, rockRim, 99f);
                AddFracturedRock(b, new Vector3(-rx * 0.48f, -depth * 0.42f, -rz * 0.42f), new Vector3(1.6f, 2.1f, 1.5f), seed + 263,
                    RealLook.MossyRock, 0.66f, rockDeep, rockMid, rockRim, 99f);

                // Dangling gnarled Bark hanging roots trailing down beneath the rocky overhang!
                SetSurf(b, RealLook.Bark, 0.68f, false, 0.34f);
                Color rootDk = new Color(0.24f, 0.17f, 0.11f);
                Color rootMd = new Color(0.38f, 0.28f, 0.19f);
                for (int rt = 0; rt < 6; rt++)
                {
                    float ra = (rt / 6f) * (Mathf.PI * 2f) + variant * 0.8f;
                    Vector3 rStart = new Vector3(Mathf.Cos(ra) * rx * 0.78f, -0.6f, Mathf.Sin(ra) * rz * 0.78f);
                    float dropLen = 4.2f + SceneryNoise.Hash(rt, seed, 71) * 5.2f;
                    float swayX = (SceneryNoise.Hash(rt, seed, 83) - 0.5f) * 1.4f;
                    float swayZ = (SceneryNoise.Hash(rt, seed, 89) - 0.5f) * 1.4f;
                    var rootPts = new[]
                    {
                        rStart,
                        rStart + new Vector3(swayX * 0.35f, -dropLen * 0.38f, swayZ * 0.35f),
                        rStart + new Vector3(-swayX * 0.25f, -dropLen * 0.72f, swayZ * 0.65f),
                        rStart + new Vector3(swayX * 0.45f, -dropLen, -swayZ * 0.30f)
                    };
                    var rootRads = new[] { 0.18f, 0.13f, 0.08f, 0.03f };
                    AddWrappedLimb(b, rootPts, rootRads, 4, rootMd, rootDk, seed + 300 + rt * 17, 0.12f, true);
                }

                // Real grass & wildflower leaf cards sprouting on top of the meadow island (submesh 1 = RealLook.Leaves)!
                var rngG = new System.Random(seed + 419);
                Vector3 normC = new Vector3(0f, -8f, 0f);
                Color grassTint = new Color(0.82f, 0.90f, 0.74f);
                Color flowerTint = new Color(0.96f, 0.94f, 0.86f);
                for (int g = 0; g < 18; g++)
                {
                    float ga = SceneryNoise.Range(rngG, 0f, Mathf.PI * 2f);
                    float gr = SceneryNoise.Range(rngG, 0.18f, 0.82f);
                    float gx = Mathf.Cos(ga) * rx * gr;
                    float gz = Mathf.Sin(ga) * rz * gr;
                    float gy = Mathf.Lerp(1.82f, 0.96f, gr);
                    int card = (g % 5 == 0) ? RealPlants.CardFlowers : ((g & 1) == 0 ? RealPlants.CardLongGrass : RealPlants.CardGrass);
                    Color tc = card == RealPlants.CardFlowers ? flowerTint : grassTint;
                    float cw = SceneryNoise.Range(rngG, 0.90f, 1.40f);
                    float ch = SceneryNoise.Range(rngG, 0.62f, 1.15f);
                    for (int c = 0; c < 2; c++)
                    {
                        float ca = ga + c * 1.55f;
                        Vector3 side = new Vector3(Mathf.Cos(ca), 0f, Mathf.Sin(ca)) * cw;
                        b.AddLeafCard(new Vector3(gx, gy - 0.10f, gz), Vector3.up * ch, side, card, tc, normC, 0f, 0.62f, 0.06f, bend: 1);
                    }
                }

                // Mossy stones on both sides of the stream, and the ones it springs from (the water is BuildIslandFall).
                if (withWaterfall)
                {
                    float edgeY;
                    float edgeZ = IslandFront(rv, IslandRings - 1, IslandStream, out edgeY);
                    float[] sx = { -2.05f, 2.05f, -0.75f, 0.70f, 0.05f, -1.75f, 1.70f };
                    float[] sz = { 0.86f, 0.88f, 0.45f, 0.44f, 0.39f, 0.66f, 0.62f };
                    float[] size = { 1.00f, 1.05f, 0.80f, 0.72f, 0.95f, 0.46f, 0.52f };
                    for (int k = 0; k < sx.Length; k++)
                    {
                        float z = edgeZ * sz[k];
                        AddFracturedRock(b, new Vector3(sx[k], IslandMeadow(rv, sx[k], z) + 0.10f * size[k], z),
                            new Vector3(1.15f, 0.72f, 1.05f) * size[k], seed + 501 + k * 8,
                            RealLook.MossyRock, 0.68f, rockDeep, rockMid, topEdge, 2.0f);
                    }
                }

                return b.ToMesh("FloatIslMdw_" + variant);
            }

            var poly = new Vector2[segs];
            for (int j = 0; j < segs; j++)
            {
                float a = (j / (float)segs) * (Mathf.PI * 2f) + variant * 0.4f;
                float lobe = 0.86f + 0.18f * Mathf.Sin(a * 3f + variant) + 0.14f * SceneryNoise.Hash(j, seed, 5);
                poly[j] = new Vector2(Mathf.Cos(a) * rx * lobe, Mathf.Sin(a) * rz * lobe);
            }

            // Tapered jagged floating rock crag rising from bottom spire (-depth) up to broad lush deck (+1.2 m)!
            float[] yVals   = { -depth, -depth * 0.62f, -depth * 0.28f, -1.2f, 0.0f, 0.95f };
            float[] rScales = {  0.08f,  0.38f,          0.74f,          1.02f, 1.05f, 0.94f };
            Color[] sBot    = { rockDeep, rockDeep, rockMid, rockRim, topEdge };
            Color[] sTop    = { rockDeep, rockMid,  rockRim, topEdge, topMain };

            int rings = yVals.Length;
            int strips = rings - 1;
            var rVerts = new Vector3[rings * segs];
            var bCols  = new Color[strips * segs];
            var tCols  = new Color[strips * segs];

            for (int r = 0; r < rings; r++)
            {
                for (int j = 0; j < segs; j++)
                {
                    float jr = 0.88f + 0.24f * SceneryNoise.Hash(r * 13 + j, seed, 17);
                    rVerts[r * segs + j] = new Vector3(poly[j].x * rScales[r] * jr, yVals[r], poly[j].y * rScales[r] * jr);
                }
            }
            for (int s = 0; s < strips; s++)
            {
                for (int j = 0; j < segs; j++)
                {
                    bCols[s * segs + j] = sBot[s];
                    tCols[s * segs + j] = sTop[s];
                }
            }

            b.AddStratifiedLoft(rVerts, rings, segs, bCols, tCols,
                capTop: true, capCenter: new Vector3(0f, 1.85f, 0f),
                capCenterCol: topSun, capEdgeCol: topMain, creaseCos: 0.72f);

            // Companion mini floating boulder hanging beneath the island!
            FoliageMeshes.AddOrganicCanopyLobe(b, new Vector3(rx * 0.55f, -depth * 0.55f, rz * 0.35f),
                new Vector3(2.4f, 2.8f, 2.2f), 6, 2, 0.22f, seed + 221, -depth, 0f, rockDeep, rockMid, rockRim);

            // Cascading sky waterfall spilling off the +Z lip into a billowing spray mist puff!
            if (withWaterfall && !factoryStyle)
            {
                Color waterTop  = new Color(0.32f, 0.82f, 0.96f);
                Color waterMid  = new Color(0.56f, 0.90f, 0.99f);
                Color waterFoam = new Color(0.94f, 0.98f, 1.00f);

                // Small spring pond on the island crest feeding the waterfall.
                FoliageMeshes.AddCylinder(b, new Vector3(0f, 0.85f, rz * 0.32f), new Vector3(0f, 1.32f, rz * 0.32f),
                    rx * 0.34f, rx * 0.30f, 8, waterTop, waterMid, true, false);

                // Thick plunging double-sided waterfall sheet falling -30 m down into the sky!
                float wfHalfW = 1.65f;
                float wfZ = rz * 0.92f;
                const int wfSegs = 6;
                for (int w = 0; w < wfSegs; w++)
                {
                    float u0 = w / (float)wfSegs;
                    float u1 = (w + 1) / (float)wfSegs;
                    float y0 = Mathf.Lerp(1.15f, -30.0f, u0);
                    float y1 = Mathf.Lerp(1.15f, -30.0f, u1);
                    float z0 = wfZ + Mathf.Sqrt(u0) * 3.8f;
                    float z1 = wfZ + Mathf.Sqrt(u1) * 3.8f;
                    float hw0 = wfHalfW * Mathf.Lerp(1.0f, 1.45f, u0);
                    float hw1 = wfHalfW * Mathf.Lerp(1.0f, 1.45f, u1);

                    Color c0 = Color.Lerp(waterTop, waterFoam, u0 * 0.85f);
                    Color c1 = Color.Lerp(waterTop, waterFoam, u1 * 0.85f);

                    Vector3 a0 = new Vector3(-hw0, y0, z0);
                    Vector3 b0 = new Vector3( hw0, y0, z0);
                    Vector3 a1 = new Vector3(-hw1, y1, z1);
                    Vector3 b1 = new Vector3( hw1, y1, z1);
                    b.AddFlatQuad(a1, a0, b0, b1, c1, c0, c0, c1, normalUpBias: 0.35f);
                    b.AddFlatQuad(b1, b0, a0, a1, c1, c0, c0, c1, normalUpBias: 0.35f);
                }

                // Mist cloud puff dispersing at the bottom of the waterfall!
                FoliageMeshes.AddOrganicCanopyLobe(b, new Vector3(0f, -30.5f, wfZ + 4.2f), new Vector3(4.6f, 2.2f, 3.8f),
                    segs: 7, rings: 2, noiseAmp: 0.22f, seed: seed + 441, minY: -33f, maxY: -28f,
                    new Color(0.68f, 0.82f, 0.94f), waterMid, waterFoam);
            }

            return b.ToMesh((factoryStyle ? "FloatIslFact_" : "FloatIslMdw_") + variant);
        }

        static Mesh BuildHotAirBalloon(int variant)
        {
            var b = new SceneryMeshBuilder();
            // Vivid striped hot-air balloon — strictly pure geometric bands & diamonds, ZERO text/numbers/flags!
            Color colA, colB, colC;
            if (variant == 0)
            {
                colA = new Color(0.94f, 0.24f, 0.22f); // bright crimson
                colB = new Color(0.99f, 0.82f, 0.18f); // sunny gold
                colC = new Color(0.97f, 0.97f, 0.95f); // crisp cream
            }
            else if (variant == 1)
            {
                colA = new Color(0.14f, 0.62f, 0.92f); // sky cerulean
                colB = new Color(0.98f, 0.50f, 0.16f); // warm tangerine
                colC = new Color(0.98f, 0.96f, 0.90f);
            }
            else if (variant == 2)
            {
                colA = new Color(0.18f, 0.74f, 0.46f); // meadow emerald
                colB = new Color(0.98f, 0.84f, 0.22f); // buttercup yellow
                colC = new Color(0.96f, 0.42f, 0.58f); // coral rose
            }
            else
            {
                colA = new Color(0.56f, 0.30f, 0.86f); // royal violet
                colB = new Color(0.22f, 0.82f, 0.80f); // bright aqua
                colC = new Color(0.98f, 0.95f, 0.86f);
            }

            Color wickerDark = new Color(0.42f, 0.28f, 0.14f);
            Color wickerMid  = new Color(0.66f, 0.48f, 0.26f);
            Color ropeCol    = new Color(0.32f, 0.26f, 0.20f);

            const int segs = 10;
            // Classic teardrop balloon envelope profile (y = 0 throat up to y = 11.4 crown).
            float[] ys   = { 0.00f, 1.40f, 3.20f, 5.40f, 7.60f, 9.60f, 10.95f };
            float[] rads = { 1.10f, 2.25f, 3.65f, 4.55f, 4.45f, 3.35f,  1.55f };

            if (SceneryMeshBuilder.BakeSurfaces)
            {
                // Real woven-fabric hot-air balloon: 12 billowed Linen gores with stitched vertical seam ribs, Leather throat & rim, RustMetal burner + fuel tanks, Thatch/Planks wicker gondola!
                const int gSegs = 12;
                Color leatherDk = new Color(0.28f, 0.16f, 0.09f);
                Color leatherMd = new Color(0.46f, 0.28f, 0.15f);
                Color ironDk    = new Color(0.22f, 0.24f, 0.26f);
                Color brassCol  = new Color(0.72f, 0.56f, 0.28f);

                var gRings = new Vector3[ys.Length][];
                for (int r = 0; r < ys.Length; r++)
                {
                    gRings[r] = new Vector3[gSegs];
                    for (int j = 0; j < gSegs; j++)
                    {
                        float a = (j / (float)gSegs) * (Mathf.PI * 2f);
                        gRings[r][j] = new Vector3(Mathf.Cos(a) * rads[r], ys[r], Mathf.Sin(a) * rads[r]);
                    }
                }

                // Multi-gore Linen fabric envelope (low tint = 0.24f keeps bright festival colours vibrant over real fabric weave!).
                for (int r = 0; r < ys.Length - 1; r++)
                {
                    bool eqBand = (r == 2 || r == 3);
                    float ringShade = r == 0 ? 0.34f : (r == 1 ? 0.18f : 0.04f);
                    SetSurf(b, RealLook.Linen, 0.24f, false, ringShade);
                    for (int j = 0; j < gSegs; j++)
                    {
                        int jNext = (j + 1) % gSegs;
                        Color baseC = eqBand ? (((j + r) & 1) == 0 ? colB : colC) : ((j & 1) == 0 ? colA : colC);
                        Color botS = r == 0 ? Palette.Darker(baseC, 0.26f) : Palette.Darker(baseC, 0.10f);
                        Color topS = r >= 4 ? Palette.Lighter(baseC, 0.10f) : baseC;
                        // Billowed gore center slightly puffed outward between vertical load-tape seams!
                        float aMid = ((j + 0.5f) / gSegs) * (Mathf.PI * 2f);
                        float puff0 = rads[r] * 1.035f;
                        float puff1 = rads[r + 1] * 1.035f;
                        Vector3 m0 = new Vector3(Mathf.Cos(aMid) * puff0, ys[r], Mathf.Sin(aMid) * puff0);
                        Vector3 m1 = new Vector3(Mathf.Cos(aMid) * puff1, ys[r + 1], Mathf.Sin(aMid) * puff1);
                        b.AddFlatQuad(gRings[r][j], gRings[r + 1][j], m1, m0, botS, topS, Palette.Lighter(topS, 0.04f), Palette.Lighter(botS, 0.04f), normalUpBias: 0.12f);
                        b.AddFlatQuad(m0, m1, gRings[r + 1][jNext], gRings[r][jNext], Palette.Lighter(botS, 0.04f), Palette.Lighter(topS, 0.04f), topS, botS, normalUpBias: 0.12f);
                    }
                }

                // Crown cap + top deflation vent ring.
                SetSurf(b, RealLook.Linen, 0.24f, false, 0.02f);
                Vector3 apexR = new Vector3(0f, 11.55f, 0f);
                int lastGR = ys.Length - 1;
                for (int j = 0; j < gSegs; j++)
                {
                    int jNext = (j + 1) % gSegs;
                    Color c = (j & 1) == 0 ? colA : colB;
                    b.AddFlatTriangle(apexR, gRings[lastGR][jNext], gRings[lastGR][j], Palette.Lighter(c, 0.12f), c, c);
                }

                // Leather throat skirt & metal burner hoop with twin propane burner nozzles!
                SetSurf(b, RealLook.Leather, 0.56f, false, 0.30f);
                AddWrappedCylinder(b, new Vector3(0f, -0.35f, 0f), new Vector3(0f, 0.16f, 0f), 1.06f, 1.14f, gSegs, leatherDk, leatherMd, false, false);
                SetSurf(b, RealLook.RustMetal, 0.56f, false, 0.20f);
                AddWrappedCylinder(b, new Vector3(-0.22f, -1.05f, 0f), new Vector3(-0.22f, -0.45f, 0f), 0.14f, 0.16f, 6, ironDk, brassCol, true, true);
                AddWrappedCylinder(b, new Vector3( 0.22f, -1.05f, 0f), new Vector3( 0.22f, -0.45f, 0f), 0.14f, 0.16f, 6, ironDk, brassCol, true, true);
                GreenWorldMeshes.AddAxisBox(b, -0.78f, 0.78f, -1.10f, -0.96f, -0.78f, 0.78f, ironDk, ironDk, brassCol);

                // Woven wicker basket (Thatch photo surface!) with Leather padded bolster rim & 4 braided Linen suspension cables!
                SetSurf(b, RealLook.Thatch, 0.62f, false, 0.18f);
                GreenWorldMeshes.AddAxisBox(b, -1.05f, 1.05f, -3.55f, -2.02f, -1.05f, 1.05f, wickerDark, wickerMid, Palette.Lighter(wickerMid, 0.10f), includeBottom: true);
                SetSurf(b, RealLook.Leather, 0.58f, false, 0.12f);
                GreenWorldMeshes.AddAxisBox(b, -1.14f, 1.14f, -2.06f, -1.88f, -1.14f, 1.14f, leatherDk, leatherMd, leatherMd, includeBottom: true);
                SetSurf(b, RealLook.Linen, 0.60f, false, 0.16f);
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        GreenWorldMeshes.AddOrientedBeam(b,
                            new Vector3(sx * 0.94f, -1.92f, sz * 0.94f),
                            new Vector3(sx * 0.74f,  0.08f, sz * 0.74f),
                            0.042f, 0.042f, ropeCol, Palette.Lighter(ropeCol, 0.20f), Vector3.right);
                    }
                }

                return b.ToMesh("HotAirBalloon_" + variant);
            }

            var rings = new Vector3[ys.Length][];
            for (int r = 0; r < ys.Length; r++)
            {
                rings[r] = new Vector3[segs];
                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f);
                    rings[r][j] = new Vector3(Mathf.Cos(a) * rads[r], ys[r], Mathf.Sin(a) * rads[r]);
                }
            }

            for (int r = 0; r < ys.Length - 1; r++)
            {
                bool eqBand = (r == 2 || r == 3);
                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    Color baseC = eqBand
                        ? (((j + r) & 1) == 0 ? colB : colC)
                        : ((j & 1) == 0 ? colA : colC);
                    Color botShade = r == 0 ? Palette.Darker(baseC, 0.28f) : Palette.Darker(baseC, 0.12f);
                    Color topShade = r >= 4 ? Palette.Lighter(baseC, 0.12f) : baseC;
                    b.AddFlatQuad(rings[r][j], rings[r + 1][j], rings[r + 1][jNext], rings[r][jNext],
                        botShade, topShade, topShade, botShade, normalUpBias: 0.15f);
                }
            }

            // Crown cap at top of envelope.
            Vector3 apex = new Vector3(0f, 11.55f, 0f);
            int topR = ys.Length - 1;
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                Color c = (j & 1) == 0 ? colA : colB;
                b.AddFlatTriangle(apex, rings[topR][jNext], rings[topR][j], Palette.Lighter(c, 0.14f), c, c);
            }

            // Woven wicker passenger basket suspended by 4 cables below the throat.
            GreenWorldMeshes.AddAxisBox(b, -1.05f, 1.05f, -3.55f, -1.95f, -1.05f, 1.05f, wickerDark, wickerMid, Palette.Lighter(wickerMid, 0.12f), includeBottom: true);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    GreenWorldMeshes.AddOrientedBeam(b,
                        new Vector3(sx * 0.92f, -1.95f, sz * 0.92f),
                        new Vector3(sx * 0.72f,  0.10f, sz * 0.72f),
                        0.04f, 0.04f, ropeCol, ropeCol, Vector3.right);
                }
            }

            return b.ToMesh("HotAirBalloon_" + variant);
        }

        /// <summary>How much the hull of an airship faces forward at one ring (from the change of its radius).</summary>
        static float HullSlope(float[] zFracs, float[] rFracs, int ring, float len, float maxR)
        {
            int a = Mathf.Max(0, ring - 1), c = Mathf.Min(zFracs.Length - 1, ring + 1);
            return -(rFracs[c] - rFracs[a]) * maxR / Mathf.Max(0.01f, (zFracs[c] - zFracs[a]) * len);
        }

        static Mesh BuildAirship(int variant, bool glowPass)
        {
            var b = new SceneryMeshBuilder();
            // Industrial dirigible airship for Sky Factory — strictly zero text, letters, numbers or flags!
            Color hullDark  = new Color(0.26f, 0.30f, 0.36f);
            Color hullMid   = variant == 1 ? new Color(0.62f, 0.65f, 0.68f) : new Color(0.52f, 0.56f, 0.62f);
            Color hullLight = new Color(0.76f, 0.80f, 0.84f);
            Color stripeCol = variant == 0
                ? new Color(0.92f, 0.42f, 0.14f) // safety orange
                : (variant == 1 ? new Color(0.14f, 0.64f, 0.72f) : new Color(0.90f, 0.72f, 0.16f)); // industrial teal or hazard gold
            Color stripeDk  = Palette.Darker(stripeCol, 0.30f);

            float len = variant == 1 ? 26f : 22f;
            float maxR = variant == 1 ? 5.2f : 4.4f;

            if (SceneryMeshBuilder.BakeSurfaces)
            {
                if (glowPass)
                {
                    // Discrete nose docking lamp, cabin window panes, and port/starboard nacelle navigation lights.
                    GreenWorldMeshes.AddAxisBox(b, -0.34f, 0.34f, -0.34f, 0.34f, len * 0.51f, len * 0.545f, Color.white, Color.white, Color.white);
                    for (int w = 0; w < 4; w++)
                    {
                        float wz = Mathf.Lerp(-1.8f, 2.2f, w / 3f);
                        GreenWorldMeshes.AddAxisBox(b, -1.19f, 1.19f, -maxR - 1.12f, -maxR - 0.64f, wz - 0.38f, wz + 0.38f, Color.white, Color.white, Color.white);
                    }
                    GreenWorldMeshes.AddAxisBox(b, -maxR * 0.95f - 0.26f, -maxR * 0.95f + 0.26f, -maxR * 0.35f - 0.26f, -maxR * 0.35f + 0.26f, -2.75f, -2.35f, Color.white, Color.white, Color.white);
                    GreenWorldMeshes.AddAxisBox(b,  maxR * 0.95f - 0.26f,  maxR * 0.95f + 0.26f, -maxR * 0.35f - 0.26f, -maxR * 0.35f + 0.26f, -2.75f, -2.35f, Color.white, Color.white, Color.white);
                    return b.ToMesh("AirshipGlow_" + variant);
                }

                // Real ribbed dirigible airship: doped Linen / PaintedSteel gasbag panels, longitudinal girder spines, bolted nose mooring cap, braced Corrugated tail fins, riveted steel gondola & ducted RustMetal engines!
                const int rSegs = 20;
                float[] rZFracs = { -0.50f, -0.38f, -0.18f, 0.06f, 0.28f, 0.42f, 0.50f };
                float[] rRFracs = {  0.14f,  0.62f,  0.94f, 1.00f, 0.88f, 0.54f, 0.12f };
                Color rustCol = new Color(0.46f, 0.32f, 0.22f);

                var rRings = new Vector3[rZFracs.Length][];
                for (int r = 0; r < rZFracs.Length; r++)
                {
                    rRings[r] = new Vector3[rSegs];
                    float z = rZFracs[r] * len;
                    float rad = rRFracs[r] * maxR;
                    for (int j = 0; j < rSegs; j++)
                    {
                        float a = (j / (float)rSegs) * (Mathf.PI * 2f);
                        rRings[r][j] = new Vector3(Mathf.Cos(a) * rad, Mathf.Sin(a) * rad * 0.92f, z);
                    }
                }

                for (int r = 0; r < rZFracs.Length - 1; r++)
                {
                    bool bandRing = (r == 2 || r == 4);
                    float nz0 = HullSlope(rZFracs, rRFracs, r, len, maxR), nz1 = HullSlope(rZFracs, rRFracs, r + 1, len, maxR);
                    for (int j = 0; j < rSegs; j++)
                    {
                        int jNext = (j + 1) % rSegs;
                        float ny = (rRings[r][j].y + rRings[r][jNext].y) * 0.5f / Mathf.Max(0.1f, maxR);
                        float underShade = ny < -0.15f ? Mathf.Clamp01((-ny - 0.15f) * 0.48f) : 0.04f;
                        SetSurf(b, bandRing ? RealLook.PaintedSteel : RealLook.Linen, bandRing ? 0.24f : 0.42f, false, underShade);
                        Color baseC = bandRing ? stripeCol : hullMid;
                        Color c = ny > 0.25f ? Palette.Lighter(baseC, 0.14f) : (ny < -0.25f ? Palette.Darker(baseC, 0.26f) : baseC);
                        float aj = (j / (float)rSegs) * (Mathf.PI * 2f), an = ((j + 1) / (float)rSegs) * (Mathf.PI * 2f);
                        Vector3 dj = new Vector3(Mathf.Cos(aj) * 0.92f, Mathf.Sin(aj), 0f), dn = new Vector3(Mathf.Cos(an) * 0.92f, Mathf.Sin(an), 0f);
                        b.AddSmoothQuadWithUV(rRings[r][j], rRings[r][jNext], rRings[r + 1][jNext], rRings[r + 1][j],
                            (dj + Vector3.forward * nz0).normalized, (dn + Vector3.forward * nz0).normalized,
                            (dn + Vector3.forward * nz1).normalized, (dj + Vector3.forward * nz1).normalized, c, c, c, c,
                            new Vector2(aj * maxR, rRings[r][j].z), new Vector2(an * maxR, rRings[r][j].z),
                            new Vector2(an * maxR, rRings[r + 1][j].z), new Vector2(aj * maxR, rRings[r + 1][j].z));
                    }
                }

                // Raised longitudinal structural ribs along the dorsal, ventral & side meridians!
                SetSurf(b, RealLook.RustMetal, 0.52f, false, 0.16f);
                for (int rib = 0; rib < 4; rib++)
                {
                    int j = rib * (rSegs / 4);
                    for (int r = 1; r < rZFracs.Length - 2; r++)
                        GreenWorldMeshes.AddOrientedBeam(b, rRings[r][j], rRings[r + 1][j], 0.12f, 0.12f, hullDark, rustCol, Vector3.up);
                }

                // Bolted steel nose mooring cap & dark tail cone.
                SetSurf(b, RealLook.RustMetal, 0.48f, false, 0.14f);
                Vector3 tailT = new Vector3(0f, 0f, -len * 0.535f);
                Vector3 noseT = new Vector3(0f, 0f,  len * 0.535f);
                int lr = rZFracs.Length - 1;
                for (int j = 0; j < rSegs; j++)
                {
                    int jNext = (j + 1) % rSegs;
                    b.AddFlatTriangle(noseT, rRings[lr][j], rRings[lr][jNext], stripeCol, stripeDk, stripeDk);
                    b.AddFlatTriangle(tailT, rRings[0][jNext], rRings[0][j], hullDark, hullDark, hullDark);
                }

                // Braced Corrugated / PaintedSteel cruciform stabilizer tail fins + rigging struts!
                float fZ0 = -len * 0.44f;
                float fZ1 = -len * 0.24f;
                SetSurf(b, RealLook.Corrugated, 0.28f, false, 0.10f);
                GreenWorldMeshes.AddAxisBox(b, -0.18f, 0.18f,  maxR * 0.45f,  maxR * 1.28f, fZ0, fZ1, stripeDk, stripeCol, stripeCol);
                GreenWorldMeshes.AddAxisBox(b, -0.18f, 0.18f, -maxR * 1.12f, -maxR * 0.45f, fZ0, fZ1, stripeDk, stripeCol, stripeCol);
                SetSurf(b, RealLook.PaintedSteel, 0.34f, false, 0.12f);
                GreenWorldMeshes.AddAxisBox(b, -maxR * 1.32f, -maxR * 0.45f, -0.18f, 0.18f, fZ0, fZ1, hullDark, hullLight, hullLight);
                GreenWorldMeshes.AddAxisBox(b,  maxR * 0.45f,  maxR * 1.32f, -0.18f, 0.18f, fZ0, fZ1, hullDark, hullLight, hullLight);
                // Diagonal fin bracing struts.
                SetSurf(b, RealLook.RustMetal, 0.55f, false, 0.18f);
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    GreenWorldMeshes.AddOrientedBeam(b, new Vector3(sx * maxR * 0.92f, 0f, (fZ0 + fZ1) * 0.5f), new Vector3(0f, maxR * 0.95f, (fZ0 + fZ1) * 0.5f), 0.08f, 0.08f, hullDark, rustCol, Vector3.forward);
                    GreenWorldMeshes.AddOrientedBeam(b, new Vector3(sx * maxR * 0.92f, 0f, (fZ0 + fZ1) * 0.5f), new Vector3(0f, -maxR * 0.88f, (fZ0 + fZ1) * 0.5f), 0.08f, 0.08f, hullDark, rustCol, Vector3.forward);
                }

                // Riveted PaintedSteel underslung control gondola with roof overhang, window mullions & twin ducted RustMetal engine nacelles!
                SetSurf(b, RealLook.PaintedSteel, 0.38f, false, 0.24f);
                GreenWorldMeshes.AddAxisBox(b, -1.14f, 1.14f, -maxR - 1.88f, -maxR + 0.35f, -3.25f, 3.65f, hullDark, hullMid, hullLight, includeBottom: true);
                SetSurf(b, RealLook.RustMetal, 0.52f, false, 0.20f);
                GreenWorldMeshes.AddAxisBox(b, -1.24f, 1.24f, -maxR - 0.54f, -maxR - 0.34f, -3.35f, 3.80f, hullDark, hullDark, rustCol, includeBottom: true);
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    float ex = sx * (maxR * 0.92f);
                    GreenWorldMeshes.AddOrientedBeam(b, new Vector3(sx * 1.0f, -maxR * 0.72f, -1.2f), new Vector3(ex, -maxR * 0.38f, -1.2f), 0.16f, 0.16f, hullDark, hullMid, Vector3.up);
                    GreenWorldMeshes.AddOrientedBeam(b, new Vector3(sx * 1.0f, -maxR * 0.72f,  0.4f), new Vector3(ex, -maxR * 0.38f, -0.2f), 0.12f, 0.12f, hullDark, rustCol, Vector3.up);
                    SetSurf(b, RealLook.PaintedSteel, 0.28f, false, 0.16f);
                    AddWrappedCylinder(b, new Vector3(ex, -maxR * 0.38f, -2.5f), new Vector3(ex, -maxR * 0.38f, 0.65f), 0.58f, 0.44f, 10, stripeDk, stripeCol, true, true);
                    // Exhaust pipe & rear prop shroud ring.
                    SetSurf(b, RealLook.RustMetal, 0.62f, false, 0.24f);
                    AddWrappedCylinder(b, new Vector3(ex, -maxR * 0.38f, -2.75f), new Vector3(ex, -maxR * 0.38f, -2.35f), 0.68f, 0.68f, 10, hullDark, rustCol, false, false);
                }

                return b.ToMesh("AirshipBody_" + variant);
            }

            if (glowPass)
            {
                // Glowing nose beacon, tail navigation lights and illuminated gondola cabin windows!
                FoliageMeshes.AddDiamondPuff(b, new Vector3(0f, 0f, len * 0.51f), new Vector3(0.45f, 0.45f, 0.45f), Color.white, Color.white, Color.white);
                GreenWorldMeshes.AddAxisBox(b, -1.18f, 1.18f, -maxR - 1.15f, -maxR - 0.62f, -2.2f, 2.8f, Color.white, Color.white, Color.white);
                FoliageMeshes.AddDiamondPuff(b, new Vector3(-maxR * 0.95f, -maxR * 0.35f, -2.5f), new Vector3(0.36f, 0.36f, 0.36f), Color.white, Color.white, Color.white);
                FoliageMeshes.AddDiamondPuff(b, new Vector3( maxR * 0.95f, -maxR * 0.35f, -2.5f), new Vector3(0.36f, 0.36f, 0.36f), Color.white, Color.white, Color.white);
                return b.ToMesh("AirshipGlow_" + variant);
            }

            // Streamlined cigar-shaped gasbag hull along Z (-len/2 tail .. +len/2 nose).
            const int segs = 10;
            float[] zFracs = { -0.50f, -0.38f, -0.18f, 0.06f, 0.28f, 0.42f, 0.50f };
            float[] rFracs = {  0.14f,  0.62f,  0.94f, 1.00f, 0.88f, 0.54f, 0.12f };

            var rings = new Vector3[zFracs.Length][];
            for (int r = 0; r < zFracs.Length; r++)
            {
                rings[r] = new Vector3[segs];
                float z = zFracs[r] * len;
                float rad = rFracs[r] * maxR;
                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f);
                    rings[r][j] = new Vector3(Mathf.Cos(a) * rad, Mathf.Sin(a) * rad * 0.92f, z);
                }
            }

            for (int r = 0; r < zFracs.Length - 1; r++)
            {
                bool bandRing = (r == 2 || r == 4);
                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    float ny = (rings[r][j].y + rings[r][jNext].y) * 0.5f / Mathf.Max(0.1f, maxR);
                    Color baseC = bandRing ? stripeCol : hullMid;
                    Color c = ny > 0.25f ? Palette.Lighter(baseC, 0.16f) : (ny < -0.25f ? Palette.Darker(baseC, 0.28f) : baseC);
                    // Verified outward radial winding for ring along +Z: (r, j) -> (r, jNext) -> (r+1, jNext) -> (r+1, j)
                    // Check at j=0 (+X), jNext (+Y): (+Y - +X) x (+Z) = (+X, +Y) OUTWARD!
                    b.AddFlatQuad(rings[r][j], rings[r][jNext], rings[r + 1][jNext], rings[r + 1][j], c, c, c, c);
                }
            }

            // Nose & tail cone caps.
            Vector3 tailTip = new Vector3(0f, 0f, -len * 0.53f);
            Vector3 noseTip = new Vector3(0f, 0f,  len * 0.53f);
            int lastR = zFracs.Length - 1;
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                b.AddFlatTriangle(noseTip, rings[lastR][j], rings[lastR][jNext], stripeCol, stripeCol, stripeCol);
                b.AddFlatTriangle(tailTip, rings[0][jNext], rings[0][j], hullDark, hullDark, hullDark);
            }

            // 4 cruciform steel tail stabilizer fins!
            float finZ0 = -len * 0.44f;
            float finZ1 = -len * 0.24f;
            // Vertical top & bottom fins.
            GreenWorldMeshes.AddAxisBox(b, -0.18f, 0.18f,  maxR * 0.45f,  maxR * 1.28f, finZ0, finZ1, stripeDk, stripeCol, stripeCol);
            GreenWorldMeshes.AddAxisBox(b, -0.18f, 0.18f, -maxR * 1.12f, -maxR * 0.45f, finZ0, finZ1, stripeDk, stripeCol, stripeCol);
            // Horizontal port & starboard fins.
            GreenWorldMeshes.AddAxisBox(b, -maxR * 1.32f, -maxR * 0.45f, -0.18f, 0.18f, finZ0, finZ1, hullDark, hullLight, hullLight);
            GreenWorldMeshes.AddAxisBox(b,  maxR * 0.45f,  maxR * 1.32f, -0.18f, 0.18f, finZ0, finZ1, hullDark, hullLight, hullLight);

            // Underslung riveted steel gondola + side engine nacelles.
            GreenWorldMeshes.AddAxisBox(b, -1.12f, 1.12f, -maxR - 1.85f, -maxR + 0.35f, -3.2f, 3.6f, hullDark, hullMid, hullLight, includeBottom: true);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float ex = sx * (maxR * 0.92f);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(sx * 1.0f, -maxR * 0.72f, -1.2f), new Vector3(ex, -maxR * 0.38f, -1.2f), 0.16f, 0.16f, hullDark, hullMid, Vector3.up);
                FoliageMeshes.AddCylinder(b, new Vector3(ex, -maxR * 0.38f, -2.5f), new Vector3(ex, -maxR * 0.38f, 0.6f), 0.56f, 0.44f, 8, stripeDk, stripeCol, true, true);
            }

            return b.ToMesh("AirshipBody_" + variant);
        }

        static Mesh BuildFloatingCargoPlatform(int variant, bool glowPass)
        {
            var b = new SceneryMeshBuilder();
            Color steelDark  = new Color(0.20f, 0.23f, 0.28f);
            Color steelMid   = new Color(0.38f, 0.42f, 0.48f);
            Color steelLight = new Color(0.56f, 0.61f, 0.68f);
            Color orangeCol  = new Color(0.92f, 0.42f, 0.14f);
            Color tealCol    = new Color(0.14f, 0.64f, 0.72f);
            Color yellowCol  = new Color(0.92f, 0.74f, 0.14f);

            float hw = variant == 0 ? 7.5f : (variant == 1 ? 6.2f : 8.4f);
            float hd = variant == 0 ? 6.5f : (variant == 1 ? 5.6f : 6.2f);

            if (SceneryMeshBuilder.BakeSurfaces)
            {
                if (glowPass)
                {
                    for (int sx = -1; sx <= 1; sx += 2)
                    {
                        for (int sz = -1; sz <= 1; sz += 2)
                        {
                            Vector3 thr = new Vector3(sx * (hw - 1.35f), -2.45f, sz * (hd - 1.35f));
                            AddWrappedCylinder(b, thr - Vector3.up * 0.30f, thr + Vector3.up * 0.08f, 0.96f, 0.68f, 8, Color.white, Color.white, false, true);
                            GreenWorldMeshes.AddAxisBox(b, sx * hw - 0.18f, sx * hw + 0.18f, 1.36f, 1.66f, sz * hd - 0.18f, sz * hd + 0.18f, Color.white, Color.white, Color.white);
                        }
                    }
                    return b.ToMesh("CargoPlatGlow_" + variant);
                }

                Color rustCol = new Color(0.46f, 0.30f, 0.20f);
                Color rimColR = (variant & 1) == 0 ? orangeCol : tealCol;

                // TreadPlate upper deck + PaintedSteel hull skirt + shadowed RustMetal belly truss!
                SetSurf(b, RealLook.TreadPlate, 0.62f, false, 0.08f);
                GreenWorldMeshes.AddAxisBox(b, -hw, hw, -0.35f, 0.26f, -hd, hd, steelDark, steelMid, steelLight, includeBottom: true);
                SetSurf(b, RealLook.PaintedSteel, 0.42f, false, 0.24f);
                GreenWorldMeshes.AddAxisBox(b, -hw + 0.25f, hw - 0.25f, -1.18f, -0.32f, -hd + 0.25f, hd - 0.25f, steelDark, steelMid, steelDark, includeBottom: true);
                SetSurf(b, RealLook.RustMetal, 0.58f, false, 0.42f);
                GreenWorldMeshes.AddAxisBox(b, -hw + 1.25f, hw - 1.25f, -2.08f, -1.12f, -hd + 1.25f, hd - 1.25f, steelDark, steelDark, rustCol, includeBottom: true);

                // Bolted painted steel hazard perimeter bumper + safety handrail cables!
                SetSurf(b, RealLook.PaintedSteel, 0.26f, false, 0.12f);
                GreenWorldMeshes.AddAxisBox(b, -hw - 0.20f, hw + 0.20f, -0.46f, 0.14f, -hd - 0.20f, hd + 0.20f, Palette.Darker(rimColR, 0.28f), rimColR, rimColR);

                for (int sx = -1; sx <= 1; sx += 2)
                {
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        float tx = sx * (hw - 1.35f);
                        float tz = sz * (hd - 1.35f);
                        SetSurf(b, RealLook.RustMetal, 0.56f, false, 0.30f);
                        AddWrappedCylinder(b, new Vector3(tx, -2.36f, tz), new Vector3(tx, -0.84f, tz), 1.34f, 1.06f, 10, steelDark, steelLight, false, true);
                        AddBoltRing(b, new Vector3(tx, -1.15f, tz), 1.18f, 6, 0.08f, rustCol);
                        // Corner stanchions + beacon cage.
                        SetSurf(b, RealLook.PaintedSteel, 0.26f, false, 0.10f);
                        GreenWorldMeshes.AddAxisBox(b, sx * hw - 0.16f, sx * hw + 0.16f, 0.22f, 1.36f, sz * hd - 0.16f, sz * hd + 0.16f, steelDark, yellowCol, yellowCol);
                    }
                }
                // Perimeter top safety rails connecting corner stanchions.
                SetSurf(b, RealLook.RustMetal, 0.44f, false, 0.12f);
                for (int sx = -1; sx <= 1; sx += 2)
                    GreenWorldMeshes.AddOrientedBeam(b, new Vector3(sx * hw, 1.12f, -hd), new Vector3(sx * hw, 1.12f, hd), 0.055f, 0.055f, steelDark, yellowCol, Vector3.up);
                for (int sz = -1; sz <= 1; sz += 2)
                    GreenWorldMeshes.AddOrientedBeam(b, new Vector3(-hw, 1.12f, sz * hd), new Vector3(hw, 1.12f, sz * hd), 0.055f, 0.055f, steelDark, yellowCol, Vector3.up);

                // Corrugated steel shipping containers with corner castings + horizontal industrial tank & pipe run (ZERO text!).
                Color cAR = variant == 0 ? tealCol : orangeCol;
                Color cBR = variant == 2 ? new Color(0.30f, 0.44f, 0.60f) : yellowCol;
                SetSurf(b, RealLook.Corrugated, 0.26f, false, 0.12f);
                GreenWorldMeshes.AddAxisBox(b, -hw * 0.62f, -0.35f, 0.26f, 3.15f, -hd * 0.58f, hd * 0.42f, Palette.Darker(cAR, 0.30f), cAR, Palette.Lighter(cAR, 0.10f));
                // Container corner frame rails.
                SetSurf(b, RealLook.RustMetal, 0.52f, false, 0.18f);
                GreenWorldMeshes.AddAxisBox(b, -hw * 0.64f, -0.33f, 2.98f, 3.18f, -hd * 0.60f, hd * 0.44f, steelDark, steelDark, steelMid);

                SetSurf(b, RealLook.Corrugated, 0.26f, false, 0.12f);
                GreenWorldMeshes.AddAxisBox(b, 0.45f, hw * 0.64f, 0.26f, 2.75f, -hd * 0.42f, hd * 0.56f, Palette.Darker(cBR, 0.30f), cBR, Palette.Lighter(cBR, 0.10f));

                if (variant != 1)
                {
                    // Pressurized steel cargo cylinder strapped atop containers with bolted bands & pipe elbow!
                    SetSurf(b, RealLook.PaintedSteel, 0.32f, false, 0.10f);
                    AddWrappedCylinder(b, new Vector3(-hw * 0.36f, 4.10f, -hd * 0.12f), new Vector3(hw * 0.34f, 4.10f, -hd * 0.12f), 1.02f, 1.02f, 10, Palette.Darker(orangeCol, 0.28f), orangeCol, true, true);
                    SetSurf(b, RealLook.RustMetal, 0.58f, false, 0.18f);
                    AddWrappedCylinder(b, new Vector3(-hw * 0.20f, 4.10f, -hd * 0.12f), new Vector3(-hw * 0.14f, 4.10f, -hd * 0.12f), 1.08f, 1.08f, 10, steelDark, rustCol, true, true);
                    AddWrappedCylinder(b, new Vector3( hw * 0.14f, 4.10f, -hd * 0.12f), new Vector3( hw * 0.20f, 4.10f, -hd * 0.12f), 1.08f, 1.08f, 10, steelDark, rustCol, true, true);
                }

                return b.ToMesh("CargoPlatBody_" + variant);
            }

            if (glowPass)
            {
                // 4 glowing underside anti-gravity hover thruster pads + corner amber beacons!
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        Vector3 thr = new Vector3(sx * (hw - 1.35f), -2.45f, sz * (hd - 1.35f));
                        FoliageMeshes.AddCylinder(b, thr - Vector3.up * 0.35f, thr + Vector3.up * 0.10f, 1.05f, 0.72f, 8, Color.white, Color.white, false, true);
                        FoliageMeshes.AddDiamondPuff(b, new Vector3(sx * hw, 1.55f, sz * hd), new Vector3(0.32f, 0.36f, 0.32f), Color.white, Color.white, Color.white);
                    }
                }
                return b.ToMesh("CargoPlatGlow_" + variant);
            }

            // Heavy steel hovering cargo platform hull + chamfered underside belly.
            GreenWorldMeshes.AddAxisBox(b, -hw, hw, -1.15f, 0.25f, -hd, hd, steelDark, steelMid, steelLight, includeBottom: true);
            GreenWorldMeshes.AddAxisBox(b, -hw + 1.2f, hw - 1.2f, -2.05f, -1.10f, -hd + 1.2f, hd - 1.2f, steelDark, steelDark, steelMid, includeBottom: true);
            // Bold orange/teal hazard perimeter rim.
            Color rimCol = (variant & 1) == 0 ? orangeCol : tealCol;
            GreenWorldMeshes.AddAxisBox(b, -hw - 0.18f, hw + 0.18f, -0.45f, 0.12f, -hd - 0.18f, hd + 0.18f, Palette.Darker(rimCol, 0.28f), rimCol, rimCol);

            // 4 corner steel hover thruster pods & safety stanchion posts.
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    float tx = sx * (hw - 1.35f);
                    float tz = sz * (hd - 1.35f);
                    FoliageMeshes.AddCylinder(b, new Vector3(tx, -2.35f, tz), new Vector3(tx, -0.85f, tz), 1.32f, 1.05f, 8, steelDark, steelLight, false, true);
                    GreenWorldMeshes.AddAxisBox(b, sx * hw - 0.16f, sx * hw + 0.16f, 0.20f, 1.35f, sz * hd - 0.16f, sz * hd + 0.16f, steelDark, yellowCol, yellowCol);
                }
            }

            // Plain unbranded shipping containers & crates resting on the floating cargo deck (ZERO text!).
            Color cA = variant == 0 ? tealCol : orangeCol;
            Color cB = variant == 2 ? new Color(0.30f, 0.44f, 0.60f) : yellowCol;
            GreenWorldMeshes.AddAxisBox(b, -hw * 0.62f, -0.35f, 0.25f, 3.15f, -hd * 0.58f, hd * 0.42f, Palette.Darker(cA, 0.30f), cA, Palette.Lighter(cA, 0.14f));
            GreenWorldMeshes.AddAxisBox(b,  0.45f, hw * 0.64f, 0.25f, 2.75f, -hd * 0.42f, hd * 0.56f, Palette.Darker(cB, 0.30f), cB, Palette.Lighter(cB, 0.14f));
            if (variant != 1)
                GreenWorldMeshes.AddAxisBox(b, -hw * 0.42f, hw * 0.35f, 3.12f, 5.45f, -hd * 0.35f, hd * 0.25f, Palette.Darker(orangeCol, 0.30f), orangeCol, Palette.Lighter(orangeCol, 0.14f));

            return b.ToMesh("CargoPlatBody_" + variant);
        }

        static Mesh BuildFloatingGantry(float halfWidth, int variant, bool glowPass)
        {
            var b = new SceneryMeshBuilder();
            // Hovering industrial sky-gantry framing straights of Sky Factory (high clearance >= 13.5 m, NO ground legs!).
            float legX = halfWidth + 4.8f;
            float deckY = 13.6f;
            float topY  = 16.0f;
            float podY  = 2.6f;

            Color steelDark  = new Color(0.19f, 0.22f, 0.27f);
            Color steelMid   = new Color(0.38f, 0.43f, 0.50f);
            Color steelLight = new Color(0.58f, 0.64f, 0.70f);
            Color accent     = (variant & 1) == 0 ? new Color(0.92f, 0.44f, 0.14f) : new Color(0.14f, 0.66f, 0.74f);
            Color accentDk   = Palette.Darker(accent, 0.28f);

            if (SceneryMeshBuilder.BakeSurfaces)
            {
                if (glowPass)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = side * legX;
                        AddWrappedCylinder(b, new Vector3(x, podY - 0.50f, 0f), new Vector3(x, podY + 0.08f, 0f), 0.96f, 0.68f, 8, Color.white, Color.white, false, true);
                        GreenWorldMeshes.AddAxisBox(b, x - 0.28f, x + 0.28f, topY + 0.45f, topY + 0.98f, -0.28f, 0.28f, Color.white, Color.white, Color.white);
                    }
                    // 5 discrete hooded underside approach guide lamps across the gantry span!
                    for (int l = 0; l < 5; l++)
                    {
                        float lx = Mathf.Lerp(-halfWidth * 0.62f, halfWidth * 0.62f, l / 4f);
                        GreenWorldMeshes.AddAxisBox(b, lx - 0.46f, lx + 0.46f, deckY - 0.44f, deckY - 0.12f, -0.34f, 0.34f, Color.white, Color.white, Color.white);
                    }
                    return b.ToMesh("FloatGantryGlow_" + variant);
                }

                Color rustCol = new Color(0.46f, 0.30f, 0.20f);

                // Suspended ducted hover-thruster pylons with bolted intake collars, fuel pipes & riveted side truss legs!
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * legX;
                    SetSurf(b, RealLook.PaintedSteel, 0.28f, false, 0.22f);
                    AddWrappedCylinder(b, new Vector3(x, podY, 0f), new Vector3(x, podY + 2.25f, 0f), 1.48f, 1.16f, 10, steelDark, accent, true, true);
                    SetSurf(b, RealLook.RustMetal, 0.58f, false, 0.24f);
                    AddBoltRing(b, new Vector3(x, podY + 2.22f, 0f), 1.05f, 8, 0.075f, rustCol);
                    // Vertical pressurized fuel pipe running up inner pylon flank.
                    AddWrappedCylinder(b, new Vector3(x - side * 0.72f, podY + 1.9f, 0f), new Vector3(x - side * 0.72f, deckY + 0.2f, 0f), 0.18f, 0.18f, 6, steelDark, rustCol, false, false);

                    SetSurf(b, RealLook.PaintedSteel, 0.36f, false, 0.14f);
                    GreenWorldMeshes.AddOrientedBeam(b, new Vector3(x, podY + 1.8f, -1.6f), new Vector3(x, topY, -0.75f), 0.34f, 0.34f, steelDark, steelMid, Vector3.right);
                    GreenWorldMeshes.AddOrientedBeam(b, new Vector3(x, podY + 1.8f,  1.6f), new Vector3(x, topY,  0.75f), 0.34f, 0.34f, steelDark, steelMid, Vector3.right);
                    GreenWorldMeshes.AddOrientedBeam(b, new Vector3(x, 6.2f, -1.35f), new Vector3(x, 6.2f, 1.35f), 0.20f, 0.20f, accentDk, accent, Vector3.up);
                    GreenWorldMeshes.AddOrientedBeam(b, new Vector3(x, 10.0f, -1.10f), new Vector3(x, 10.0f, 1.10f), 0.20f, 0.20f, accentDk, accent, Vector3.up);
                    // Rooftop warning beacon cage base.
                    SetSurf(b, RealLook.RustMetal, 0.56f, false, 0.16f);
                    GreenWorldMeshes.AddAxisBox(b, x - 0.42f, x + 0.42f, topY + 0.10f, topY + 0.46f, -0.42f, 0.42f, steelDark, rustCol, steelMid);
                }

                // Heavy riveted overhead steel box-girder + TreadPlate maintenance catwalk + handrails + bolted cross-bracing!
                SetSurf(b, RealLook.PaintedSteel, 0.26f, false, 0.16f);
                GreenWorldMeshes.AddAxisBox(b, -legX - 1.55f, legX + 1.55f, deckY, deckY + 0.60f, -1.28f, 1.28f, accentDk, accent, Palette.Lighter(accent, 0.10f), includeBottom: true);
                SetSurf(b, RealLook.TreadPlate, 0.62f, false, 0.08f);
                GreenWorldMeshes.AddAxisBox(b, -legX - 1.55f, legX + 1.55f, topY - 0.48f, topY + 0.16f, -1.04f, 1.04f, steelDark, steelMid, steelLight, includeBottom: true);
                // Overhead catwalk safety handrails.
                SetSurf(b, RealLook.RustMetal, 0.48f, false, 0.12f);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(-legX, topY + 1.02f,  0.96f), new Vector3(legX, topY + 1.02f,  0.96f), 0.055f, 0.055f, steelDark, rustCol, Vector3.up);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(-legX, topY + 1.02f, -0.96f), new Vector3(legX, topY + 1.02f, -0.96f), 0.055f, 0.055f, steelDark, rustCol, Vector3.up);

                int rTrussSteps = 8;
                for (int t = 0; t < rTrussSteps; t++)
                {
                    float x0 = Mathf.Lerp(-legX, legX, t / (float)rTrussSteps);
                    float x1 = Mathf.Lerp(-legX, legX, (t + 1) / (float)rTrussSteps);
                    float yA = (t & 1) == 0 ? deckY + 0.45f : topY - 0.35f;
                    float yB = (t & 1) == 0 ? topY - 0.35f : deckY + 0.45f;
                    SetSurf(b, RealLook.PaintedSteel, 0.28f, false, 0.12f);
                    GreenWorldMeshes.AddOrientedBeam(b, new Vector3(x0, yA,  0.92f), new Vector3(x1, yB,  0.92f), 0.13f, 0.13f, accentDk, accent, Vector3.forward);
                    GreenWorldMeshes.AddOrientedBeam(b, new Vector3(x0, yA, -0.92f), new Vector3(x1, yB, -0.92f), 0.13f, 0.13f, accentDk, accent, Vector3.forward);
                    // Vertical gusset post & catwalk rail stanchion.
                    SetSurf(b, RealLook.RustMetal, 0.56f, false, 0.18f);
                    GreenWorldMeshes.AddOrientedBeam(b, new Vector3(x0, deckY + 0.52f,  0.94f), new Vector3(x0, topY + 1.04f,  0.94f), 0.07f, 0.07f, steelDark, rustCol, Vector3.right);
                    GreenWorldMeshes.AddOrientedBeam(b, new Vector3(x0, deckY + 0.52f, -0.94f), new Vector3(x0, topY + 1.04f, -0.94f), 0.07f, 0.07f, steelDark, rustCol, Vector3.right);
                }

                // Hooded steel lamp housings under the gantry span.
                SetSurf(b, RealLook.RustMetal, 0.58f, false, 0.30f);
                for (int l = 0; l < 5; l++)
                {
                    float lx = Mathf.Lerp(-halfWidth * 0.62f, halfWidth * 0.62f, l / 4f);
                    GreenWorldMeshes.AddAxisBox(b, lx - 0.56f, lx + 0.56f, deckY - 0.22f, deckY + 0.04f, -0.44f, 0.44f, steelDark, steelDark, steelMid, includeBottom: true);
                }

                return b.ToMesh("FloatGantryBody_" + variant);
            }

            if (glowPass)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * legX;
                    // Glowing hover thrusters beneath both suspended side pylons + rooftop warning beacons!
                    FoliageMeshes.AddCylinder(b, new Vector3(x, podY - 0.55f, 0f), new Vector3(x, podY + 0.10f, 0f), 1.05f, 0.72f, 8, Color.white, Color.white, false, true);
                    FoliageMeshes.AddDiamondPuff(b, new Vector3(x, topY + 0.75f, 0f), new Vector3(0.45f, 0.50f, 0.45f), Color.white, Color.white, Color.white);
                }
                // Underside approach guide lights along the overhead truss span!
                GreenWorldMeshes.AddAxisBox(b, -halfWidth * 0.55f, halfWidth * 0.55f, deckY - 0.42f, deckY - 0.10f, -0.35f, 0.35f, Color.white, Color.white, Color.white);
                return b.ToMesh("FloatGantryGlow_" + variant);
            }

            // Left & right hovering thruster pylons strictly outside the flight corridor walls.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * legX;
                FoliageMeshes.AddCylinder(b, new Vector3(x, podY, 0f), new Vector3(x, podY + 2.2f, 0f), 1.45f, 1.15f, 8, steelDark, accent, true, true);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(x, podY + 1.8f, -1.6f), new Vector3(x, topY, -0.75f), 0.34f, 0.34f, steelDark, steelMid, Vector3.right);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(x, podY + 1.8f,  1.6f), new Vector3(x, topY,  0.75f), 0.34f, 0.34f, steelDark, steelMid, Vector3.right);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(x, 8.2f, -1.2f), new Vector3(x, 8.2f, 1.2f), 0.22f, 0.22f, accentDk, accent, Vector3.up);
            }

            // Heavy overhead steel lattice cross-span well above plane flight height.
            GreenWorldMeshes.AddAxisBox(b, -legX - 1.5f, legX + 1.5f, deckY, deckY + 0.58f, -1.25f, 1.25f, accentDk, accent, Palette.Lighter(accent, 0.14f));
            GreenWorldMeshes.AddAxisBox(b, -legX - 1.5f, legX + 1.5f, topY - 0.48f, topY + 0.14f, -1.00f, 1.00f, steelDark, steelMid, steelLight);
            int trussSteps = 8;
            for (int t = 0; t < trussSteps; t++)
            {
                float x0 = Mathf.Lerp(-legX, legX, t / (float)trussSteps);
                float x1 = Mathf.Lerp(-legX, legX, (t + 1) / (float)trussSteps);
                float yA = (t & 1) == 0 ? deckY + 0.45f : topY - 0.35f;
                float yB = (t & 1) == 0 ? topY - 0.35f : deckY + 0.45f;
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(x0, yA,  0.90f), new Vector3(x1, yB,  0.90f), 0.12f, 0.12f, accentDk, accent, Vector3.forward);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(x0, yA, -0.90f), new Vector3(x1, yB, -0.90f), 0.12f, 0.12f, accentDk, accent, Vector3.forward);
            }

            return b.ToMesh("FloatGantryBody_" + variant);
        }

        // =====================================================================================
        //  5. GROUND FAR BELOW SKY LEVELS (Patchwork Fields+River+Villages / Industrial City)
        // =====================================================================================

        public static Mesh BuildSkyMeadowGroundBelow(Vector3 mid, float halfExtent, float baseY, int seed)
        {
            var b = new SceneryMeshBuilder();
            bool realBake = SceneryMeshBuilder.BakeSurfaces;
            Color hazeCol = new Color(0.68f, 0.78f, 0.90f); // aerial daylight horizon haze for ground 250 m below
            const int segs = 48;
            int perSide = segs + 1;
            var verts = new Vector3[perSide * perSide];

            // Distinct pastoral patchwork field palette (low-contrast calm tones that sit beautifully under aerial haze!).
            Color[] fieldPalette =
            {
                new Color(0.32f, 0.56f, 0.24f), // lush meadow green
                new Color(0.42f, 0.64f, 0.28f), // sunlit pasture
                new Color(0.76f, 0.66f, 0.30f), // golden wheat field
                new Color(0.26f, 0.46f, 0.22f), // deep clover green
                new Color(0.56f, 0.48f, 0.30f), // warm tilled earth
                new Color(0.54f, 0.68f, 0.34f)  // pale sage field
            };
            int[] fieldSurfs =
            {
                RealLook.Grass, RealLook.Grass, RealLook.DryGrass,
                RealLook.Grass, RealLook.DirtRoad, RealLook.StonyDirt
            };
            Color riverCol = realBake ? new Color(0.30f, 0.48f, 0.66f) : new Color(0.20f, 0.56f, 0.80f);
            Color bankCol  = realBake ? Color.Lerp(new Color(0.66f, 0.60f, 0.44f), hazeCol, 0.22f) : new Color(0.72f, 0.68f, 0.48f);
            Color hedgeCol = realBake ? Color.Lerp(new Color(0.18f, 0.32f, 0.16f), hazeCol, 0.18f) : new Color(0.16f, 0.34f, 0.15f);

            for (int iz = 0; iz < perSide; iz++)
            {
                float vz = iz / (float)segs;
                float z = Mathf.Lerp(mid.z - halfExtent, mid.z + halfExtent, vz);
                for (int ix = 0; ix < perSide; ix++)
                {
                    float ux = ix / (float)segs;
                    float x = Mathf.Lerp(mid.x - halfExtent, mid.x + halfExtent, ux);

                    float hill = (SceneryNoise.Fbm2D(x * 0.0028f + 7.1f, z * 0.0028f - 4.3f, 2, seed + 19) - 0.5f) * 14f;
                    // Carve gentle valley along the winding river path!
                    float riverCenterX = mid.x + Mathf.Sin((z - mid.z) * 0.0042f + 0.8f) * 145f + (z - mid.z) * 0.24f;
                    float riverDist = Mathf.Abs(x - riverCenterX);
                    float riverDip = (1f - SceneryNoise.SmoothStep(18f, 52f, riverDist)) * 4.5f;
                    verts[iz * perSide + ix] = new Vector3(x, baseY + hill - riverDip, z);
                }
            }

            // Build patchwork field quads + raised dark-green hedgerows on field boundaries.
            for (int iz = 0; iz < segs; iz++)
            {
                for (int ix = 0; ix < segs; ix++)
                {
                    int p00 = iz * perSide + ix;
                    int p10 = p00 + 1;
                    int p01 = p00 + perSide;
                    int p11 = p01 + 1;

                    Vector3 v00 = verts[p00];
                    Vector3 v10 = verts[p10];
                    Vector3 v01 = verts[p01];
                    Vector3 v11 = verts[p11];
                    Vector3 cen = (v00 + v10 + v01 + v11) * 0.25f;

                    float riverCenterX = mid.x + Mathf.Sin((cen.z - mid.z) * 0.0042f + 0.8f) * 145f + (cen.z - mid.z) * 0.24f;
                    float riverDist = Mathf.Abs(cen.x - riverCenterX);

                    Color fc;
                    bool isRiver = riverDist < 20f;
                    if (isRiver)
                    {
                        if (realBake) SetSurf(b, RealLook.None, 0f, false, 0.06f);
                        fc = riverCol;
                    }
                    else if (riverDist < 31f)
                    {
                        if (realBake) SetSurf(b, RealLook.SandyGround, 0.55f, false, 0.06f);
                        fc = bankCol;
                    }
                    else
                    {
                        // Group 2x2 or 2x3 cells into clean rectangular patchwork farm plots!
                        int fx = ix / 2;
                        int fz = iz / 2;
                        int pick = Mathf.FloorToInt(SceneryNoise.Hash(fx * 17 + 3, fz * 23 + 7, seed + 101) * fieldPalette.Length) % fieldPalette.Length;
                        fc = realBake ? Color.Lerp(fieldPalette[pick], hazeCol, 0.26f) : fieldPalette[pick];
                        if (realBake) SetSurf(b, fieldSurfs[pick], 0.52f, false, 0.04f);
                    }

                    b.AddFlatQuad(v00, v01, v11, v10, fc, fc, fc, fc, normalUpBias: 0.45f);

                    // Raised dark hedgerows framing the rectangular patchwork field borders!
                    if (!isRiver && riverDist > 34f)
                    {
                        if (realBake) SetSurf(b, RealLook.Grass, 0.55f, false, 0.16f);
                        if ((ix % 2) == 0 && ix > 0 && ix < segs - 1)
                        {
                            GreenWorldMeshes.AddOrientedBeam(b, v00 + Vector3.up * 0.9f, v01 + Vector3.up * 0.9f, 1.35f, 1.25f, Palette.Darker(hedgeCol, 0.25f), hedgeCol, Vector3.up);
                        }
                        if ((iz % 2) == 0 && iz > 0 && iz < segs - 1)
                        {
                            GreenWorldMeshes.AddOrientedBeam(b, v00 + Vector3.up * 0.9f, v10 + Vector3.up * 0.9f, 1.35f, 1.25f, Palette.Darker(hedgeCol, 0.25f), hedgeCol, Vector3.up);
                        }
                    }
                }
            }

            // Scatter 14 compact miniature countryside villages (pitched cottages, barns & woodland groves) far below!
            Color cottageWall = realBake ? Color.Lerp(new Color(0.86f, 0.83f, 0.75f), hazeCol, 0.22f) : new Color(0.92f, 0.89f, 0.80f);
            Color roofRed     = realBake ? Color.Lerp(new Color(0.68f, 0.30f, 0.22f), hazeCol, 0.20f) : new Color(0.76f, 0.28f, 0.20f);
            Color roofThatch  = realBake ? Color.Lerp(new Color(0.70f, 0.58f, 0.36f), hazeCol, 0.20f) : new Color(0.78f, 0.64f, 0.34f);
            Color treeCol     = realBake ? Color.Lerp(new Color(0.22f, 0.42f, 0.20f), hazeCol, 0.24f) : new Color(0.22f, 0.46f, 0.20f);

            const int villages = 14;
            for (int v = 0; v < villages; v++)
            {
                float vx = mid.x + (SceneryNoise.Hash(v, seed, 31) - 0.5f) * (halfExtent * 1.45f);
                float vz = mid.z + (SceneryNoise.Hash(v, seed, 47) - 0.5f) * (halfExtent * 1.45f);
                float riverX = mid.x + Mathf.Sin((vz - mid.z) * 0.0042f + 0.8f) * 145f + (vz - mid.z) * 0.24f;
                if (Mathf.Abs(vx - riverX) < 38f) vx += (vx >= riverX ? 46f : -46f);

                float vy = baseY + (SceneryNoise.Fbm2D(vx * 0.0028f + 7.1f, vz * 0.0028f - 4.3f, 2, seed + 19) - 0.5f) * 14f;

                int houses = 5 + (v % 3);
                for (int h = 0; h < houses; h++)
                {
                    float a = (h / (float)houses) * (Mathf.PI * 2f) + v * 0.7f;
                    float rad = h == 0 ? 0f : (7.5f + SceneryNoise.Hash(v * 13 + h, seed, 59) * 10.5f);
                    float hx = vx + Mathf.Cos(a) * rad;
                    float hz = vz + Mathf.Sin(a) * rad;
                    float hw = 2.4f + (h % 2) * 0.9f;
                    float hd = 2.0f + ((h + 1) % 2) * 0.7f;
                    float hh = 2.6f + (h == 0 ? 1.4f : 0f);
                    bool tileRoof = (h % 2 == 0);
                    Color rc = tileRoof ? roofRed : roofThatch;

                    if (realBake) SetSurf(b, RealLook.WornPlaster, 0.52f, false, 0.12f);
                    GreenWorldMeshes.AddAxisBox(b, hx - hw, hx + hw, vy - 1.5f, vy + hh, hz - hd, hz + hd, Palette.Darker(cottageWall, 0.22f), cottageWall, rc);
                    if (realBake)
                    {
                        // Real pitched triangular gable roof (not a stacked box!).
                        SetSurf(b, tileRoof ? RealLook.RoofTile : RealLook.Thatch, 0.52f, false, 0.08f);
                        float peak = vy + hh + 1.85f;
                        float ex = hw + 0.35f;
                        float ez = hd + 0.30f;
                        Color rcDk = Palette.Darker(rc, 0.20f);
                        b.AddFlatQuad(new Vector3(hx - ex, vy + hh - 0.15f, hz - ez), new Vector3(hx - ex, vy + hh - 0.15f, hz + ez), new Vector3(hx, peak, hz + ez), new Vector3(hx, peak, hz - ez), rcDk, rcDk, rc, rc);
                        b.AddFlatQuad(new Vector3(hx, peak, hz - ez), new Vector3(hx, peak, hz + ez), new Vector3(hx + ex, vy + hh - 0.15f, hz + ez), new Vector3(hx + ex, vy + hh - 0.15f, hz - ez), rc, rc, rcDk, rcDk);
                    }
                    else
                    {
                        GreenWorldMeshes.AddAxisBox(b, hx - hw * 0.78f, hx + hw * 0.78f, vy + hh, vy + hh + 1.35f, hz - hd * 0.78f, hz + hd * 0.78f, Palette.Darker(rc, 0.22f), rc, Palette.Lighter(rc, 0.12f));
                    }
                }

                // Miniature village woodland cluster.
                if (realBake) SetSurf(b, RealLook.Grass, 0.58f, false, 0.14f);
                for (int t = 0; t < 4; t++)
                {
                    float ta = t * 1.57f + v * 0.9f;
                    Vector3 tp = new Vector3(vx + Mathf.Cos(ta) * 18f, vy + 2.4f, vz + Mathf.Sin(ta) * 18f);
                    if (realBake)
                        FoliageMeshes.AddOrganicCanopyLobe(b, tp, new Vector3(3.6f, 2.8f, 3.6f), 6, 2, 0.22f, seed + v * 41 + t * 13, vy, vy + 6f, Palette.Darker(treeCol, 0.26f), treeCol, Palette.Lighter(treeCol, 0.14f));
                    else
                        FoliageMeshes.AddDiamondPuff(b, tp, new Vector3(3.4f, 3.0f, 3.4f), treeCol, Palette.Darker(treeCol, 0.28f), Palette.Lighter(treeCol, 0.16f));
                }
            }

            return b.ToMesh("SkyMeadowGroundBelow");
        }

        public static Mesh BuildSkyFactoryGroundBelow(Vector3 mid, float halfExtent, float baseY, int seed, bool glowPass)
        {
            var b = new SceneryMeshBuilder();
            bool realBake = SceneryMeshBuilder.BakeSurfaces;
            Color hazeCol = new Color(0.56f, 0.48f, 0.46f); // warm industrial Sunset haze far below Sky Factory
            Color groundDark  = realBake ? Color.Lerp(new Color(0.20f, 0.22f, 0.26f), hazeCol, 0.26f) : new Color(0.16f, 0.18f, 0.22f);
            Color roadSteel   = realBake ? Color.Lerp(new Color(0.28f, 0.30f, 0.34f), hazeCol, 0.26f) : new Color(0.24f, 0.27f, 0.32f);
            Color blockA      = realBake ? Color.Lerp(new Color(0.28f, 0.31f, 0.36f), hazeCol, 0.24f) : new Color(0.24f, 0.28f, 0.34f);
            Color blockB      = realBake ? Color.Lerp(new Color(0.36f, 0.34f, 0.34f), hazeCol, 0.24f) : new Color(0.30f, 0.34f, 0.40f);
            Color roofTeal    = realBake ? Color.Lerp(new Color(0.22f, 0.42f, 0.46f), hazeCol, 0.24f) : new Color(0.16f, 0.42f, 0.48f);
            Color roofOrange  = realBake ? Color.Lerp(new Color(0.64f, 0.36f, 0.20f), hazeCol, 0.22f) : new Color(0.66f, 0.34f, 0.16f);
            Color stackCol    = realBake ? Color.Lerp(new Color(0.42f, 0.40f, 0.40f), hazeCol, 0.22f) : new Color(0.34f, 0.38f, 0.44f);
            Color steamBot    = realBake ? new Color(0.56f, 0.52f, 0.56f) : new Color(0.60f, 0.66f, 0.74f);
            Color steamTop    = realBake ? new Color(0.92f, 0.82f, 0.74f) : new Color(0.88f, 0.92f, 0.96f);

            const int grid = 14;
            float cellSpan = (halfExtent * 2f) / grid;

            if (!glowPass)
            {
                // Vast industrial concrete & asphalt yard slab far below.
                const int floorSegs = 12;
                float step = (halfExtent * 2f) / floorSegs;
                for (int iz = 0; iz < floorSegs; iz++)
                {
                    float z0 = mid.z - halfExtent + iz * step;
                    float z1 = z0 + step;
                    for (int ix = 0; ix < floorSegs; ix++)
                    {
                        float x0 = mid.x - halfExtent + ix * step;
                        float x1 = x0 + step;
                        bool even = ((ix + iz) & 1) == 0;
                        if (realBake) SetSurf(b, even ? RealLook.Asphalt : RealLook.ConcreteFloor, 0.54f, false, 0.08f);
                        Color c = even ? groundDark : roadSteel;
                        b.AddFlatQuad(new Vector3(x0, baseY, z0), new Vector3(x0, baseY, z1),
                            new Vector3(x1, baseY, z1), new Vector3(x1, baseY, z0), c, c, c, c);
                    }
                }
            }

            // Sprawling industrial plain: factory halls with sloped saw-tooth roofs, cylindrical tank farms, tall chimneys & soft hazy steam plumes!
            for (int gz = 0; gz < grid; gz++)
            {
                for (int gx = 0; gx < grid; gx++)
                {
                    float cx = mid.x - halfExtent + (gx + 0.5f) * cellSpan;
                    float cz = mid.z - halfExtent + (gz + 0.5f) * cellSpan;
                    float hRoll = SceneryNoise.Hash(gx * 19 + 5, gz * 29 + 11, seed + 211);
                    if (hRoll < 0.14f) continue; // open highway/yard avenue

                    float bw = cellSpan * (0.28f + 0.14f * SceneryNoise.Hash(gx, gz, seed + 307));
                    float bd = cellSpan * (0.28f + 0.14f * SceneryNoise.Hash(gz, gx, seed + 353));
                    float bh = 7f + SceneryNoise.Hash(gx + gz * 7, seed, 409) * 18f;

                    if (glowPass)
                    {
                        if (hRoll > 0.55f)
                        {
                            // Warm sodium factory window & furnace strips visible through cloud gaps!
                            GreenWorldMeshes.AddAxisBox(b, cx - bw * 0.72f, cx + bw * 0.72f, baseY + bh - 2.2f, baseY + bh - 0.8f,
                                cz - bd - 0.3f, cz + bd + 0.3f, Color.white, Color.white, Color.white);
                        }
                        continue;
                    }

                    bool brickBlock = ((gx + gz) & 1) == 1;
                    Color wallC = brickBlock ? blockB : blockA;
                    Color topC  = hRoll > 0.78f ? roofOrange : (hRoll > 0.54f ? roofTeal : Palette.Lighter(wallC, 0.14f));
                    if (realBake) SetSurf(b, brickBlock ? RealLook.RedBrick : RealLook.StainedWall, 0.50f, false, 0.14f);
                    GreenWorldMeshes.AddAxisBox(b, cx - bw, cx + bw, baseY - 1f, baseY + bh, cz - bd, cz + bd, groundDark, wallC, topC);

                    // Angled Corrugated saw-tooth roof bays on larger factory city blocks (real slope, not boxes!).
                    if (hRoll > 0.40f)
                    {
                        if (realBake)
                        {
                            SetSurf(b, RealLook.Corrugated, 0.44f, false, 0.08f);
                            float rPeak = baseY + bh + 4.2f;
                            for (int bay = 0; bay < 2; bay++)
                            {
                                float bx0 = bay == 0 ? (cx - bw * 0.90f) : (cx + bw * 0.04f);
                                float bx1 = bay == 0 ? (cx - bw * 0.04f) : (cx + bw * 0.90f);
                                b.AddFlatQuad(new Vector3(bx0, baseY + bh, cz - bd * 0.88f), new Vector3(bx0, baseY + bh, cz + bd * 0.88f),
                                    new Vector3(bx1, rPeak, cz + bd * 0.88f), new Vector3(bx1, rPeak, cz - bd * 0.88f), wallC, wallC, topC, topC);
                                b.AddFlatQuad(new Vector3(bx1, rPeak, cz - bd * 0.88f), new Vector3(bx1, rPeak, cz + bd * 0.88f),
                                    new Vector3(bx1, baseY + bh, cz + bd * 0.88f), new Vector3(bx1, baseY + bh, cz - bd * 0.88f), groundDark, groundDark, wallC, wallC);
                            }
                        }
                        else
                        {
                            GreenWorldMeshes.AddAxisBox(b, cx - bw * 0.85f, cx - bw * 0.10f, baseY + bh, baseY + bh + 3.6f, cz - bd * 0.85f, cz + bd * 0.85f, wallC, topC, Palette.Lighter(topC, 0.12f));
                            GreenWorldMeshes.AddAxisBox(b, cx + bw * 0.15f, cx + bw * 0.85f, baseY + bh, baseY + bh + 3.6f, cz - bd * 0.85f, cz + bd * 0.85f, wallC, topC, Palette.Lighter(topC, 0.12f));
                        }
                    }
                    else if (realBake && ((gx + gz * 2) % 4 == 0))
                    {
                        // Cylindrical PaintedSteel / RustMetal storage tank farm on low-rise industrial yards.
                        SetSurf(b, RealLook.PaintedSteel, 0.42f, false, 0.12f);
                        AddWrappedCylinder(b, new Vector3(cx + bw * 0.3f, baseY, cz + bd * 0.2f), new Vector3(cx + bw * 0.3f, baseY + 11f, cz + bd * 0.2f), 5.6f, 5.6f, 8, groundDark, stackCol, true, false);
                    }

                    // Tall industrial smokestacks with soft drifting sunset steam plumes rising upward toward the skyway!
                    if (((gx * 3 + gz * 5) % 5) == 0)
                    {
                        float sx = cx + bw * 0.65f;
                        float sz = cz - bd * 0.55f;
                        float stackH = 26f + SceneryNoise.Hash(gx, gz, seed + 521) * 18f;
                        if (realBake)
                        {
                            SetSurf(b, RealLook.ConcreteFloor, 0.56f, false, 0.14f);
                            AddWrappedCylinder(b, new Vector3(sx, baseY, sz), new Vector3(sx, baseY + stackH * 0.82f, sz), 3.2f, 2.0f, 8, groundDark, stackCol, false, false);
                            SetSurf(b, RealLook.PaintedSteel, 0.32f, false, 0.10f);
                            AddWrappedCylinder(b, new Vector3(sx, baseY + stackH * 0.82f, sz), new Vector3(sx, baseY + stackH, sz), 2.05f, 1.85f, 8, roofOrange, roofOrange, true, false);
                            SetSurf(b, RealLook.None, 0f, false, 0.22f);
                        }
                        else
                        {
                            FoliageMeshes.AddCylinder(b, new Vector3(sx, baseY, sz), new Vector3(sx, baseY + stackH * 0.82f, sz), 3.2f, 2.0f, 7, groundDark, stackCol, false, false);
                            FoliageMeshes.AddCylinder(b, new Vector3(sx, baseY + stackH * 0.82f, sz), new Vector3(sx, baseY + stackH, sz), 2.05f, 1.85f, 7, roofOrange, roofOrange, true, false);
                        }

                        // 4 rising steam puffs drifting downwind up through the industrial mist!
                        for (int sp = 0; sp < 4; sp++)
                        {
                            float su = sp / 3f;
                            Vector3 pPos = new Vector3(sx + su * 14f, baseY + stackH + 3.5f + su * 18f, sz + su * 6f);
                            float sr = Mathf.Lerp(3.2f, 8.2f, su);
                            if (realBake)
                                FoliageMeshes.AddOrganicCanopyLobe(b, pPos, new Vector3(sr * 1.15f, sr * 0.74f, sr), 6, 2, 0.22f, seed + gx * 37 + gz * 19 + sp * 11, pPos.y - sr, pPos.y + sr, steamBot, Color.Lerp(steamBot, steamTop, 0.55f), steamTop);
                            else
                                FoliageMeshes.AddDiamondPuff(b, pPos, new Vector3(sr * 1.15f, sr * 0.78f, sr),
                                    Color.Lerp(steamBot, steamTop, 0.5f + su * 0.35f), steamBot, steamTop);
                        }
                    }
                }
            }

            return b.ToMesh(glowPass ? "SkyFactoryGroundGlow" : "SkyFactoryGroundBelow");
        }
    }
}
