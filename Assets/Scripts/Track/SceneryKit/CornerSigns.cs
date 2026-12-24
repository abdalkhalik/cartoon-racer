using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Roadside corner warning signs for all land tracks: bright safety-yellow diamond front facing
    /// oncoming drivers with a thick raised black bent arrow matching the upcoming turn direction
    /// (left or right; straight stretches receive no sign), grey galvanized metal back and rear post.
    /// Rendered with the shared <c>CartoonRacer/SceneryLit</c> material (vertex alpha 246/255 on the
    /// front face enables retro-reflective readability in fog and at night without wind sway).
    /// Also cleanly disables backwards legacy <c>WarningSign</c> objects spawned by <see cref="ObstacleManager"/>
    /// on non-Classic tiers so no empty rear-facing signs remain on the roadside.
    /// </summary>
    public static class CornerSigns
    {
        // Encodes retro-reflective sign face in SceneryLit (strictly in [0.952, 0.985], >= 0.95 -> zero sway).
        const float SignFaceAlpha = 246f / 255f;

        static Mesh _leftTurnMesh;
        static Mesh _rightTurnMesh;

        public static void ClearCache()
        {
            _leftTurnMesh = null;
            _rightTurnMesh = null;
        }

        public static Mesh LeftTurnMesh()
        {
            if (_leftTurnMesh == null)
                _leftTurnMesh = BuildCornerSignMesh(turnRight: false);
            return _leftTurnMesh;
        }

        public static Mesh RightTurnMesh()
        {
            if (_rightTurnMesh == null)
                _rightTurnMesh = BuildCornerSignMesh(turnRight: true);
            return _rightTurnMesh;
        }

        /// <summary>
        /// Places corner warning signs ahead of genuine left and right turns on all non-Classic
        /// land tracks, and attaches the lightweight legacy sign guard for all non-Plane non-Classic tracks.
        /// </summary>
        public static void Build(Transform trackRoot, TrackDefinition def,
                                 List<Vector3> centers, List<Vector3> rights)
        {
            if (trackRoot == null || def == null || centers == null || rights == null) return;

            bool isLight = LightWorldHelper.IsLight;
            if (isLight)
                LightWorldHelper.UpgradeTrackDecoratorWorldIfNeeded(trackRoot, def, centers, rights);

            if (!isLight && def.Vehicle == VehicleType.Plane) return;

            var signsRoot = new GameObject("CornerSigns").transform;
            signsRoot.SetParent(trackRoot, false);
            var retirer = signsRoot.gameObject.AddComponent<LegacyWarningSignRetirer>();
            retirer.Theme = def.Theme;

            // Plane and Water levels have no roadside verge; retiring legacy signs and upgrading Light boxes/boulders is sufficient.
            if (def.Vehicle == VehicleType.Plane || def.Vehicle.IsWater()) return;

            int n = centers.Count;
            if (n < 36) return;

            // 1. Compute per-waypoint horizontal forward vectors and signed turn deltas (degrees).
            //    In Unity left-handed space: Cross(prevFwd, curFwd).y > 0 means RIGHT turn, < 0 means LEFT turn.
            var fwds = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 d = centers[(i + 1) % n] - centers[i];
                d.y = 0f;
                fwds[i] = d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.forward;
            }

            var deltaYaw = new float[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 prev = fwds[(i - 1 + n) % n];
                Vector3 cur = fwds[i];
                float sinY = Vector3.Cross(prev, cur).y;
                float cosY = Mathf.Clamp(Vector3.Dot(prev, cur), -1f, 1f);
                deltaYaw[i] = Mathf.Atan2(sinY, cosY) * Mathf.Rad2Deg;
            }

            // 2. Integrate signed heading change over a 14-waypoint (~42 m) corner window.
            const int Window = 14;
            var windowTurn = new float[n];
            for (int i = 0; i < n; i++)
            {
                float sum = 0f;
                for (int k = 0; k < Window; k++)
                    sum += deltaYaw[(i + k) % n];
                windowTurn[i] = sum;
            }

            // 3. Extract distinct corners (|turn| >= 32 deg; straight-on stretches & mild kinks are skipped).
            const float CornerThresholdDeg = 32f;
            const int MinSignSpacingWps = 24; // ~72 m minimum spacing between signs
            const int LeadWaypoints = 8;      // ~24 m ahead of corner entry

            var placedSignWps = new List<int>(16);
            bool useRealDirect = !isLight && RealLook.ActiveFor(def) && def.Theme != TrackTheme.Riverside;
            bool useLitPanel = useRealDirect && (def.Theme == TrackTheme.NeonCity || def.Name == "Neon Moto GP");
            Material sceneryMat = useRealDirect ? RealLook.Surface() : MatFactory.Scenery(Color.white, 0f);
            Material litGlowMat = useLitPanel ? RealLook.Glow(new Color(1.00f, 0.72f, 0.16f), 2.15f) : null;
            Transform litGlowRoot = null;
            if (useLitPanel)
            {
                litGlowRoot = new GameObject("CornerSigns_LitPanels").transform;
                litGlowRoot.SetParent(signsRoot, false);
            }
            float half = def.Width * 0.5f;
            int placedCount = 0;

            int cursor = 0;
            while (cursor < n)
            {
                float turn = windowTurn[cursor];
                if (Mathf.Abs(turn) < CornerThresholdDeg)
                {
                    cursor++;
                    continue;
                }

                bool turnRight = turn > 0f;
                int runStart = cursor;
                int bestIdx = cursor;
                float bestAbs = Mathf.Abs(turn);

                cursor++;
                while (cursor < n)
                {
                    float t = windowTurn[cursor];
                    if (Mathf.Abs(t) < CornerThresholdDeg * 0.72f || (t > 0f) != turnRight)
                        break;
                    if (Mathf.Abs(t) > bestAbs)
                    {
                        bestAbs = Mathf.Abs(t);
                        bestIdx = cursor;
                    }
                    cursor++;
                }

                // Anchor the sign ~24 m ahead of corner entry (clamped relative to peak curvature).
                int entryWp = Mathf.Min(runStart + 2, bestIdx);
                int signWp = ((entryWp - LeadWaypoints) % n + n) % n;

                // Keep start/finish gantry unobstructed.
                if (signWp < 10 || signWp > n - 12) continue;

                // Enforce circular minimum spacing from already-placed signs.
                bool tooClose = false;
                for (int p = 0; p < placedSignWps.Count; p++)
                {
                    int diff = Mathf.Abs(signWp - placedSignWps[p]);
                    int circ = Mathf.Min(diff, n - diff);
                    if (circ < MinSignSpacingWps) { tooClose = true; break; }
                }
                if (tooClose) continue;

                // Place on the OUTSIDE of the upcoming turn (left verge for a right turn, right verge for a left turn).
                int preferredSide = turnRight ? -1 : 1;
                Vector3 pos = Vector3.zero;
                int chosenSide = 0;

                for (int attempt = 0; attempt < 2; attempt++)
                {
                    int side = attempt == 0 ? preferredSide : -preferredSide;
                    Vector3 cand = centers[signWp] + rights[signWp] * (side * (half + 2.75f));
                    if (TrackDecorator.ClearOfRoad(centers, cand, half + 1.85f))
                    {
                        pos = cand;
                        chosenSide = side;
                        break;
                    }
                }
                if (chosenSide == 0) continue;

                // Ground on stylized terrain when available, clamped safely around local road elevation.
                float roadY = centers[signWp].y;
                float sampledY = TrackTerrain.SampleHeight(pos.x, pos.z);
                pos.y = Mathf.Clamp(sampledY, roadY - 0.55f, roadY + 1.35f) - 0.05f;

                // Face directly toward oncoming drivers (-fwd), angled ~9 deg gently toward the road centreline.
                Vector3 fwd = fwds[signWp];
                Vector3 faceDir = -fwd - rights[signWp] * (chosenSide * 0.16f);
                faceDir.y = 0f;
                if (faceDir.sqrMagnitude < 1e-6f) faceDir = -fwd;
                faceDir.Normalize();

                Quaternion rot = Quaternion.LookRotation(faceDir, Vector3.up);
                Mesh signMesh = useRealDirect
                    ? RealHazardMeshes.CornerSign(def.Theme, turnRight, forceLitBox: useLitPanel)
                    : (turnRight ? RightTurnMesh() : LeftTurnMesh());
                BiomePlaceUtil.PlaceSceneryMesh(turnRight ? "CornerSign_R" : "CornerSign_L",
                    signsRoot, signMesh, sceneryMat, pos, rot, Vector3.one, castShadows: !isLight);

                if (useLitPanel && litGlowRoot != null)
                {
                    BiomePlaceUtil.PlaceSceneryMesh(turnRight ? "CornerSignGlow_R" : "CornerSignGlow_L",
                        litGlowRoot, RealHazardMeshes.CornerSignLitPanel(turnRight), litGlowMat,
                        pos, rot, Vector3.one, castShadows: false);
                }

                placedSignWps.Add(signWp);
                placedCount++;
            }

            if (placedCount > 0)
            {
                StaticBatchingUtility.Combine(signsRoot.gameObject);
                if (litGlowRoot != null && litGlowRoot.childCount > 0)
                    StaticBatchingUtility.Combine(litGlowRoot.gameObject);
            }
        }

        // =====================================================================================
        //  PROCEDURAL CORNER WARNING SIGN MESH
        //  Local space:
        //    +Z = front face (points toward oncoming driver)
        //    -Z = back face (grey metal + galvanized post strictly behind plate)
        //    +X = oncoming driver's LEFT  (when transform.forward faces oncoming traffic)
        //    -X = oncoming driver's RIGHT (when transform.forward faces oncoming traffic)
        // =====================================================================================

        static Mesh BuildCornerSignMesh(bool turnRight)
        {
            var b = new SceneryMeshBuilder();

            const float cy = 2.75f;      // diamond centre height above roadside ground
            const float R = 1.18f;       // diamond outer half-diagonal (2.36 m tip-to-tip)
            const float zFront = 0.055f; // yellow front plate plane
            const float zBack = -0.055f; // grey metal back plate plane

            Color yellowBot = new Color(0.95f, 0.75f, 0.09f, SignFaceAlpha);
            Color yellowMid = new Color(0.99f, 0.82f, 0.12f, SignFaceAlpha);
            Color yellowTop = new Color(1.00f, 0.87f, 0.17f, SignFaceAlpha);

            Color arrowBlack = new Color(0.06f, 0.06f, 0.075f, SignFaceAlpha);
            Color arrowSide = new Color(0.04f, 0.04f, 0.055f, SignFaceAlpha);

            Color metalBackBot = new Color(0.45f, 0.48f, 0.53f, 1f);
            Color metalBackMid = new Color(0.51f, 0.54f, 0.59f, 1f);
            Color metalBackTop = new Color(0.57f, 0.60f, 0.65f, 1f);
            Color metalRim = new Color(0.36f, 0.39f, 0.44f, 1f);

            Color postDark = new Color(0.35f, 0.38f, 0.43f, 1f);
            Color postLight = new Color(0.53f, 0.56f, 0.61f, 1f);

            // 1. Galvanized grey metal post strictly BEHIND the plate (z = -0.145, r = 0.085 -> front at -0.060 < zBack).
            //    Extends -1.60 m underground so signs never float on sloped roadside embankments.
            FoliageMeshes.AddSmoothCylinder(b,
                new Vector3(0f, -1.60f, -0.145f),
                new Vector3(0f, 3.12f, -0.145f),
                0.090f, 0.080f, 8, postDark, postLight, capTop: true, capBot: false);

            // Rear mounting brackets clamping the post to the grey metal back plate (strictly behind zBack).
            AddRearBox(b, new Vector3(0f, 2.18f, -0.105f), new Vector3(0.24f, 0.11f, 0.105f), postDark, metalRim);
            AddRearBox(b, new Vector3(0f, 2.94f, -0.105f), new Vector3(0.24f, 0.11f, 0.105f), postDark, metalRim);

            // 2. Diamond sign body: front yellow plate (+Z), grey metal back (-Z), chamfered metallic rim.
            Vector3 fTop = new Vector3(0f, cy + R, zFront);
            Vector3 fPosX = new Vector3(R, cy, zFront);
            Vector3 fBot = new Vector3(0f, cy - R, zFront);
            Vector3 fNegX = new Vector3(-R, cy, zFront);

            Vector3 bTop = new Vector3(0f, cy + R, zBack);
            Vector3 bPosX = new Vector3(R, cy, zBack);
            Vector3 bBot = new Vector3(0f, cy - R, zBack);
            Vector3 bNegX = new Vector3(-R, cy, zBack);

            // Front (+Z) safety-yellow diamond face.
            AddOrientedQuad(b, fBot, fPosX, fTop, fNegX, yellowBot, yellowMid, yellowTop, yellowMid, Vector3.forward);

            // Back (-Z) grey metal face.
            AddOrientedQuad(b, bBot, bNegX, bTop, bPosX, metalBackBot, metalBackMid, metalBackTop, metalBackMid, Vector3.back);

            // Four metallic rim edges connecting front and back.
            AddOrientedQuad(b, fTop, fPosX, bPosX, bTop, metalRim, metalRim, metalRim, metalRim, new Vector3(1f, 1f, 0f));
            AddOrientedQuad(b, fPosX, fBot, bBot, bPosX, metalRim, metalRim, metalRim, metalRim, new Vector3(1f, -1f, 0f));
            AddOrientedQuad(b, fBot, fNegX, bNegX, bBot, metalRim, metalRim, metalRim, metalRim, new Vector3(-1f, -1f, 0f));
            AddOrientedQuad(b, fNegX, fTop, bTop, bNegX, metalRim, metalRim, metalRim, metalRim, new Vector3(-1f, 1f, 0f));

            // 3. Crisp black inset diamond border frame proud of the yellow front face (+0.013 m).
            const float rOut = 1.07f;
            const float rIn = 0.96f;
            const float zBorder = zFront + 0.013f;

            Vector2[] outRing =
            {
                new Vector2(0f, cy + rOut),
                new Vector2(rOut, cy),
                new Vector2(0f, cy - rOut),
                new Vector2(-rOut, cy)
            };
            Vector2[] inRing =
            {
                new Vector2(0f, cy + rIn),
                new Vector2(rIn, cy),
                new Vector2(0f, cy - rIn),
                new Vector2(-rIn, cy)
            };

            for (int e = 0; e < 4; e++)
            {
                int eNext = (e + 1) % 4;
                AddRaisedFrontQuad(b, outRing[e], outRing[eNext], inRing[eNext], inRing[e],
                    zFront, zBorder, arrowBlack, arrowSide);
            }

            // 4. Thick black bent corner arrow proud of the yellow face (+0.023 m).
            //    s = +1 -> local +X (driver's LEFT); s = -1 -> local -X (driver's RIGHT).
            float s = turnRight ? -1f : 1f;
            const float zArrow = zFront + 0.023f;

            // Vertical stem (0.24 m wide) rising into the corner bend.
            Vector2 stBL = new Vector2(-0.30f * s, cy - 0.52f);
            Vector2 stBR = new Vector2(-0.06f * s, cy - 0.52f);
            Vector2 stTR = new Vector2(-0.06f * s, cy + 0.06f);
            Vector2 stTL = new Vector2(-0.30f * s, cy + 0.06f);
            AddRaisedFrontQuad(b, stBL, stBR, stTR, stTL, zFront, zArrow, arrowBlack, arrowSide);

            // Smooth 4-segment rounded 90-degree corner bend (constant 0.24 m stroke width).
            Vector2 pivot = new Vector2(-0.06f * s, cy + 0.06f);
            Vector2[] arc =
            {
                new Vector2(-0.300f * s, cy + 0.060f),
                new Vector2(-0.282f * s, cy + 0.152f),
                new Vector2(-0.230f * s, cy + 0.230f),
                new Vector2(-0.152f * s, cy + 0.282f),
                new Vector2(-0.060f * s, cy + 0.300f)
            };
            for (int k = 0; k < arc.Length - 1; k++)
                AddRaisedFrontTri(b, pivot, arc[k], arc[k + 1], zFront, zArrow, arrowBlack, arrowSide);

            // Horizontal turn arm extending from the elbow into the arrowhead base.
            Vector2 armBL = new Vector2(-0.06f * s, cy + 0.06f);
            Vector2 armBR = new Vector2( 0.22f * s, cy + 0.06f);
            Vector2 armTR = new Vector2( 0.22f * s, cy + 0.30f);
            Vector2 armTL = new Vector2(-0.06f * s, cy + 0.30f);
            AddRaisedFrontQuad(b, armBL, armBR, armTR, armTL, zFront, zArrow, arrowBlack, arrowSide);

            // Bold triangular arrowhead pointing strictly in the turn direction (+s).
            Vector2 headBot = new Vector2(0.18f * s, cy - 0.12f);
            Vector2 headTop = new Vector2(0.18f * s, cy + 0.48f);
            Vector2 headTip = new Vector2(0.68f * s, cy + 0.18f);
            AddRaisedFrontTri(b, headBot, headTip, headTop, zFront, zArrow, arrowBlack, arrowSide);

            return b.ToMesh(turnRight ? "CornerSign_Right" : "CornerSign_Left");
        }

        static void AddOrientedTri(SceneryMeshBuilder b, Vector3 a, Vector3 p1, Vector3 p2,
                                   Color ca, Color c1, Color c2, Vector3 expectedOut)
        {
            if (Vector3.Dot(Vector3.Cross(p1 - a, p2 - a), expectedOut) >= 0f)
                b.AddFlatTriangle(a, p1, p2, ca, c1, c2);
            else
                b.AddFlatTriangle(a, p2, p1, ca, c2, c1);
        }

        static void AddOrientedQuad(SceneryMeshBuilder b, Vector3 a, Vector3 p1, Vector3 p2, Vector3 p3,
                                    Color ca, Color c1, Color c2, Color c3, Vector3 expectedOut)
        {
            if (Vector3.Dot(Vector3.Cross(p1 - a, p2 - a), expectedOut) >= 0f)
                b.AddFlatQuad(a, p1, p2, p3, ca, c1, c2, c3);
            else
                b.AddFlatQuad(a, p3, p2, p1, ca, c3, c2, c1);
        }

        static void AddRaisedFrontQuad(SceneryMeshBuilder b, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3,
                                       float zBase, float zTop, Color faceCol, Color sideCol)
        {
            Vector3 t0 = new Vector3(p0.x, p0.y, zTop);
            Vector3 t1 = new Vector3(p1.x, p1.y, zTop);
            Vector3 t2 = new Vector3(p2.x, p2.y, zTop);
            Vector3 t3 = new Vector3(p3.x, p3.y, zTop);
            AddOrientedQuad(b, t0, t1, t2, t3, faceCol, faceCol, faceCol, faceCol, Vector3.forward);

            // Extruded side edges keep the raised relief solid from oblique camera angles.
            Vector2[] loop = { p0, p1, p2, p3 };
            Vector2 cent = (p0 + p1 + p2 + p3) * 0.25f;
            for (int i = 0; i < 4; i++)
            {
                Vector2 a = loop[i];
                Vector2 c = loop[(i + 1) % 4];
                Vector2 mid = (a + c) * 0.5f;
                Vector3 outN = new Vector3(mid.x - cent.x, mid.y - cent.y, 0f);
                if (outN.sqrMagnitude < 1e-6f) outN = Vector3.up;
                AddOrientedQuad(b,
                    new Vector3(a.x, a.y, zBase),
                    new Vector3(c.x, c.y, zBase),
                    new Vector3(c.x, c.y, zTop),
                    new Vector3(a.x, a.y, zTop),
                    sideCol, sideCol, sideCol, sideCol, outN);
            }
        }

        static void AddRaisedFrontTri(SceneryMeshBuilder b, Vector2 p0, Vector2 p1, Vector2 p2,
                                      float zBase, float zTop, Color faceCol, Color sideCol)
        {
            Vector3 t0 = new Vector3(p0.x, p0.y, zTop);
            Vector3 t1 = new Vector3(p1.x, p1.y, zTop);
            Vector3 t2 = new Vector3(p2.x, p2.y, zTop);
            AddOrientedTri(b, t0, t1, t2, faceCol, faceCol, faceCol, Vector3.forward);

            Vector2[] loop = { p0, p1, p2 };
            Vector2 cent = (p0 + p1 + p2) / 3f;
            for (int i = 0; i < 3; i++)
            {
                Vector2 a = loop[i];
                Vector2 c = loop[(i + 1) % 3];
                Vector2 mid = (a + c) * 0.5f;
                Vector3 outN = new Vector3(mid.x - cent.x, mid.y - cent.y, 0f);
                if (outN.sqrMagnitude < 1e-6f) outN = Vector3.up;
                AddOrientedQuad(b,
                    new Vector3(a.x, a.y, zBase),
                    new Vector3(c.x, c.y, zBase),
                    new Vector3(c.x, c.y, zTop),
                    new Vector3(a.x, a.y, zTop),
                    sideCol, sideCol, sideCol, sideCol, outN);
            }
        }

        static void AddRearBox(SceneryMeshBuilder b, Vector3 center, Vector3 size, Color darkCol, Color lightCol)
        {
            Vector3 h = size * 0.5f;
            Vector3 p000 = center + new Vector3(-h.x, -h.y, -h.z);
            Vector3 p100 = center + new Vector3( h.x, -h.y, -h.z);
            Vector3 p110 = center + new Vector3( h.x,  h.y, -h.z);
            Vector3 p010 = center + new Vector3(-h.x,  h.y, -h.z);
            Vector3 p001 = center + new Vector3(-h.x, -h.y,  h.z);
            Vector3 p101 = center + new Vector3( h.x, -h.y,  h.z);
            Vector3 p111 = center + new Vector3( h.x,  h.y,  h.z);
            Vector3 p011 = center + new Vector3(-h.x,  h.y,  h.z);

            AddOrientedQuad(b, p000, p010, p110, p100, darkCol, lightCol, lightCol, darkCol, Vector3.back);
            AddOrientedQuad(b, p010, p011, p111, p110, lightCol, lightCol, lightCol, lightCol, Vector3.up);
            AddOrientedQuad(b, p000, p100, p101, p001, darkCol, darkCol, darkCol, darkCol, Vector3.down);
            AddOrientedQuad(b, p100, p110, p111, p101, darkCol, lightCol, lightCol, darkCol, Vector3.right);
            AddOrientedQuad(b, p001, p011, p010, p000, darkCol, lightCol, lightCol, darkCol, Vector3.left);
        }
    }

    /// <summary>
    /// Zero-allocation guard attached to the <c>CornerSigns</c> root on all tracks.
    /// Whenever <see cref="ObstacleManager"/> or <see cref="PowerUpManager"/> populates its container:
    ///   - Hides backwards legacy <c>WarningSign</c> objects so only the lit corner-arrow signs show.
    ///   - On Light (<see cref="LookTier.Classic"/>), upgrades rolling boulders to themed vertex-coloured
    ///     <see cref="HazardMeshes"/> variants and upgrades power-up boxes to the crafted rounded star cube
    ///     without shadows or transparent glass passes.
    /// </summary>
    public sealed class LegacyWarningSignRetirer : MonoBehaviour
    {
        public TrackTheme Theme = TrackTheme.SunnyMeadow;

        Transform _directorRoot;
        Transform _lastObstacles;
        int _lastObsCount = -1;
        Transform _lastPowerUps;
        int _lastPuCount = -1;
        int _boulderSeq;

        void LateUpdate()
        {
            if (_directorRoot == null)
            {
                Transform p = transform.parent;
                while (p != null)
                {
                    if (p.Find("Obstacles") != null || p.Find("PowerUps") != null)
                    {
                        _directorRoot = p;
                        break;
                    }
                    p = p.parent;
                }
                if (_directorRoot == null) return;
            }

            bool isLight = LightWorldHelper.IsLight;

            Transform obs = _directorRoot.Find("Obstacles");
            if (obs != null && (obs != _lastObstacles || obs.childCount != _lastObsCount))
            {
                int count = obs.childCount;
                for (int i = 0; i < count; i++)
                {
                    Transform child = obs.GetChild(i);
                    if (child == null) continue;
                    if (child.name == "WarningSign" && child.gameObject.activeSelf)
                        child.gameObject.SetActive(false);
                    else if (isLight && child.name == "RollingBoulder")
                        UpgradeLightBoulder(child);
                }
                _lastObstacles = obs;
                _lastObsCount = count;
            }

            if (!isLight) return;

            Transform pus = _directorRoot.Find("PowerUps");
            if (pus != null && (pus != _lastPowerUps || pus.childCount != _lastPuCount))
            {
                int count = pus.childCount;
                for (int i = 0; i < count; i++)
                {
                    Transform child = pus.GetChild(i);
                    if (child != null && child.name == "PowerUpBox")
                        UpgradeLightPowerUpBox(child);
                }
                _lastPowerUps = pus;
                _lastPuCount = count;
            }
        }

        void UpgradeLightBoulder(Transform boulder)
        {
            if (boulder.Find("LightBoulder") != null) return;

            DisableNamedRenderer(boulder.Find("Rock"));
            DisableNamedRenderer(boulder.Find("Speckle"));
            DisableNamedRenderer(boulder.Find("Speckle2"));
            DisableNamedRenderer(boulder.Find("Speckle3"));

            int variant = _boulderSeq++;
            Material sceneryMat = MatFactory.Scenery(Color.white);

            if (Theme == TrackTheme.NeonCity)
            {
                AttachLightMesh("LightBoulder", boulder, HazardMeshes.BoulderRock(Theme, variant),
                    MatFactory.Solid(new Color(0.76f, 0.82f, 0.90f), 0.94f, 0.88f), 1f);
                AttachLightMesh("LightBoulderCyan", boulder, HazardMeshes.BoulderNeonBands(true),
                    MatFactory.Glow(new Color(0.15f, 0.94f, 1.0f), 1.9f), 1f);
                AttachLightMesh("LightBoulderPink", boulder, HazardMeshes.BoulderNeonBands(false),
                    MatFactory.Glow(new Color(1.0f, 0.22f, 0.76f), 1.8f), 1f);
            }
            else if (Theme == TrackTheme.CandyCanyon)
            {
                AttachLightMesh("LightBoulder", boulder, HazardMeshes.BoulderRock(Theme, variant), sceneryMat, 1f);
            }
            else
            {
                AttachLightMesh("LightBoulder", boulder, HazardMeshes.BoulderRock(Theme, variant), sceneryMat, 1f);
                if (Theme == TrackTheme.Volcano)
                {
                    AttachLightMesh("LightBoulderLava", boulder, HazardMeshes.BoulderVolcanoCore(),
                        MatFactory.Glow(new Color(1.0f, 0.34f, 0.08f), 1.45f), 1f);
                }
                else if (Theme == TrackTheme.RobotFactory)
                {
                    AttachLightMesh("LightBoulderRivets", boulder, HazardMeshes.BoulderRobotRivets(),
                        MatFactory.Solid(new Color(0.68f, 0.72f, 0.78f), 0.72f, 0.82f), 1f);
                }
                else if (Theme == TrackTheme.Mine)
                {
                    AttachLightMesh("LightBoulderCrystals", boulder, HazardMeshes.BoulderGeodeCrystals(),
                        MatFactory.Glow(new Color(0.58f, 0.88f, 1.0f), 1.65f), 1f);
                }
            }
        }

        static void UpgradeLightPowerUpBox(Transform boxRoot)
        {
            Transform vis = boxRoot.Find("Visual");
            if (vis == null || vis.Find("LightItemCube") != null) return;

            var existing = vis.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] != null) existing[i].enabled = false;
            }

            AttachLightMesh("LightItemCube", vis, PowerUpMeshes.ItemBoxCube(),
                MatFactory.Solid(new Color(1.00f, 0.77f, 0.14f), 0.92f, 0.18f), 0.85f);
            AttachLightMesh("LightItemEmblems", vis, PowerUpMeshes.ItemBoxEmblems(),
                MatFactory.Glow(new Color(0.56f, 0.96f, 1.00f), 1.85f), 0.85f);
        }

        static void DisableNamedRenderer(Transform child)
        {
            if (child == null) return;
            var mr = child.GetComponent<MeshRenderer>();
            if (mr != null) mr.enabled = false;
        }

        static void AttachLightMesh(string name, Transform parent, Mesh mesh, Material mat, float scale)
        {
            if (mesh == null) return;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * scale;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }
    }
}
