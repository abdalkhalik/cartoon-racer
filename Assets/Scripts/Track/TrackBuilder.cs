using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>Everything the race needs to know about a freshly generated track.</summary>
    public class BuiltTrack
    {
        public TrackDefinition Definition;
        internal TrackWorld World;
        public Transform Root;
        public WaypointTrack Waypoints;
        public List<Checkpoint> Checkpoints = new List<Checkpoint>();
        public List<Pose> StartGrid = new List<Pose>();
        public List<int> PowerUpWaypoints = new List<int>();
        public List<int> ObstacleWaypoints = new List<int>();
        public List<Vector3> ShortcutPoints = new List<Vector3>();
        public Vector3 Center;
        public float Length;
    }

    /// <summary>
    /// Generates a whole cartoon track from a handful of control points: road ribbon, painted
    /// edges, curbs, grass shoulders, guard walls, a start arch, checkpoints and theme scenery.
    /// </summary>
    public static class TrackBuilder
    {
        const int StepsPerSegment = 22;
        const int CheckpointCount = 20;   // ~70 m apart on the big laps, so respawns stay kind

        // Every track is resampled to this spacing between waypoints, however long its layout
        // is. All the index-based tuning (start zone size, grid rows, AI lookahead, sign
        // distances) assumes roughly this many metres per waypoint.
        const float SampleSpacing = 3.0f;

        // The start grid occupies the ~16 waypoints before the line, and the pack stays bunched for
        // a while after it. Nothing solid may be generated inside this window.
        const int StartZoneBefore = 26;   // waypoints before the line (covers the whole grid)
        const int StartZoneAfter = 26;    // waypoints after the line

        /// <summary>
        /// The waypoint with the least heading change around it — the middle of the longest
        /// straight. The start line, the grid and the pit-straight all key off this.
        /// </summary>
        static int FindStraightestIndex(List<Vector3> centers)
        {
            int n = centers.Count;
            if (n < 8) return 0;

            const int window = 10;
            int best = 0;
            float bestTurn = float.MaxValue;

            for (int i = 0; i < n; i++)
            {
                float turn = 0f;
                // Look mostly behind the candidate: that is where the grid will sit.
                for (int k = -window; k <= 3; k++)
                {
                    Vector3 a = (centers[Wrap(i + k + 1, n)] - centers[Wrap(i + k, n)]).normalized;
                    Vector3 b = (centers[Wrap(i + k + 2, n)] - centers[Wrap(i + k + 1, n)]).normalized;
                    turn += Vector3.Angle(a, b);
                }
                if (turn < bestTurn) { bestTurn = turn; best = i; }
            }
            return best;
        }

        /// <summary>
        /// Lateral offsets wider than a corner's radius fold a ribbon over itself. The rendered
        /// mesh shows only its front faces, but the MeshCollider collides from both sides — a
        /// folded wall is a literal invisible wall across the road. This builds a clamp that caps
        /// the inner-side offset of every sample by the local corner radius, so no ribbon (road,
        /// curb, edge line or wall) can ever fold, whatever the control points do.
        /// </summary>
        static System.Func<int, float, float> BuildLateralClamp(List<Vector3> centers)
        {
            int n = centers.Count;
            var maxInner = new float[n];
            var innerSign = new float[n];

            for (int i = 0; i < n; i++)
            {
                Vector3 a = centers[i] - centers[Wrap(i - 1, n)];
                Vector3 b = centers[Wrap(i + 1, n)] - centers[i];
                a.y = 0f;
                b.y = 0f;
                float angle = Vector3.Angle(a, b) * Mathf.Deg2Rad;
                float len = (a.magnitude + b.magnitude) * 0.5f;
                float radius = angle > 0.001f ? len / angle : 10000f;
                maxInner[i] = Mathf.Max(1.5f, radius * 0.85f);
                // Cross points up when the path bends right; the curve centre sits on that side.
                innerSign[i] = Vector3.Cross(a, b).y > 0f ? 1f : -1f;
            }

            // A pinch should ease in across neighbours rather than snap on one sample.
            var smoothed = new float[n];
            for (int i = 0; i < n; i++)
            {
                float m = maxInner[i];
                for (int k = -3; k <= 3; k++)
                    m = Mathf.Min(m, maxInner[Wrap(i + k, n)] + Mathf.Abs(k) * 1.2f);
                smoothed[i] = m;
            }

            return (i, offset) =>
            {
                int idx = Wrap(i, n);
                if (offset == 0f || Mathf.Sign(offset) != innerSign[idx]) return offset;  // outer side never folds
                return Mathf.Sign(offset) * Mathf.Min(Mathf.Abs(offset), smoothed[idx]);
            };
        }

        /// <summary>True when a waypoint index falls in the protected start/finish zone.</summary>
        static bool InStartZone(int index, int n)
        {
            int i = ((index % n) + n) % n;
            return i >= n - StartZoneBefore || i <= StartZoneAfter;
        }

        public static BuiltTrack Generate(TrackDefinition def, Transform parent = null)
        {
            var result = new BuiltTrack { Definition = def };

            var rootGo = Build.Empty("Track_" + def.Name.Replace(" ", ""), parent);
            result.Root = rootGo.transform;

            // ---- sample the centre line -------------------------------------------------
            // Dense spline first, then resample to uniform arc length: long straight segments
            // and short corner segments end up with identical waypoint spacing, so bigger
            // layouts do not stretch the spacing that grid/zone/AI tuning depends on.
            List<Vector3> centers = ResampleUniform(
                SampleClosedSpline(def.ControlPoints, StepsPerSegment), SampleSpacing);
            int n = centers.Count;

            // For legacy loops rotate so index 0 lands on the straightest stretch. Everything downstream
            // (start line, grid, checkpoints, the protected start zone) is anchored to index 0, and
            // if that falls on a hairpin the grid wraps around the corner into the arch and the
            // guard wall instead of lining up behind the line.
            int straightest = def.AuthoredStart ? 0 : FindStraightestIndex(centers);
            if (straightest > 0)
            {
                var rotated = new List<Vector3>(n);
                for (int i = 0; i < n; i++) rotated.Add(centers[(i + straightest) % n]);
                centers = rotated;
            }

            var crossing = def.Crossing = def.HasOverpass ? new TrackCrossings(centers) : null;
            var rights = new List<Vector3>(n);
            for (int i = 0; i < n; i++)
            {
                Vector3 fwd = (centers[(i + 1) % n] - centers[(i - 1 + n) % n]);
                fwd.y = 0f;
                if (fwd.sqrMagnitude < 0.0001f) fwd = Vector3.forward;
                fwd.Normalize();
                rights.Add(Vector3.Cross(Vector3.up, fwd).normalized);
            }

            var speeds = new List<float>(n);
            for (int i = 0; i < n; i++)
            {
                Vector3 a = (centers[(i + 1) % n] - centers[i]).normalized;
                Vector3 b = (centers[(i + 3) % n] - centers[(i + 1) % n]).normalized;
                float angle = Vector3.Angle(a, b);
                speeds.Add(Mathf.Clamp01(Mathf.InverseLerp(42f, 4f, angle) * 0.62f + 0.38f));
            }

            var wp = rootGo.AddComponent<WaypointTrack>();
            wp.Points = centers;
            wp.Rights = rights;
            wp.SpeedFactors = speeds;
            wp.Width = def.Width;
            wp.FlightGrades = def.AuthoredStart && def.Vehicle == VehicleType.Plane;
            wp.Rebuild();
            result.Waypoints = wp;
            result.Length = wp.TotalLength;

            float half = def.Width * 0.5f;

            var lat = BuildLateralClamp(centers);

            // Plane levels race in open sky: the "road" is a cloud lane, the shoulders are cloud
            // mist (colliders kept — the hover springs need a surface), and there is no ground.
            // Boat levels race on open water: everything around the channel is sea, not land.
            bool sky = def.Vehicle == VehicleType.Plane;
            bool water = def.Vehicle.IsWater();
            bool tank = def.Vehicle == VehicleType.Tank;
            bool stylizedTerrain = !sky && !water && LookSettings.Current != LookTier.Classic;
            bool stylizedWater = water && LookSettings.Current != LookTier.Classic;
            bool stylizedSky = sky && LookSettings.Current != LookTier.Classic;

            // ---- surfaces ----------------------------------------------------------------
            var surfaces = Build.Empty("Surfaces", result.Root).transform;
            var waterFloorColliders = water ? new List<Collider>(4) : null;

            if (!sky)
            {
                // A big ground slab under everything so the horizon never shows the void.
                Vector3 min = centers[0], max = centers[0];
                for (int i = 1; i < n; i++)
                {
                    min = Vector3.Min(min, centers[i]);
                    max = Vector3.Max(max, centers[i]);
                }
                Vector3 mid = (min + max) * 0.5f;
                float span = Mathf.Max(max.x - min.x, max.z - min.z) + 700f;
                Material groundMat = water
                    ? MatFactory.Solid(Palette.Darker(def.Road, 0.35f), 0.7f)   // deep open sea
                    : MatFactory.Solid(def.GroundAlt, 0.05f);
                var ground = Build.Part("Ground", PrimitiveType.Cube, surfaces,
                    new Vector3(mid.x, min.y - 1.1f, mid.z), new Vector3(span, 2f, span),
                    groundMat, Vector3.zero, true);
                ground.isStatic = true;
                ground.AddComponent<OffRoadSurface>().SpeedMultiplier = 0.55f;
                if (waterFloorColliders != null)
                {
                    var gc = ground.GetComponent<Collider>();
                    if (gc != null) waterFloorColliders.Add(gc);
                }
                if (stylizedTerrain || water)
                {
                    var groundMr = ground.GetComponent<MeshRenderer>();
                    if (groundMr != null) groundMr.enabled = false;
                }
            }

            Material roadMat = BuildRoadMaterial(def);
            var roadGo = Build.MeshObject("Road", surfaces,
                Ribbon(lat, centers, rights, -half, half, 0.02f, 5f), roadMat, true);
            if (waterFloorColliders != null)
            {
                var rc = roadGo.GetComponent<Collider>();
                if (rc != null) waterFloorColliders.Add(rc);
            }
            if (water || stylizedSky)
            {
                // Keep Road collider and mesh intact for PhysicsAudit / raycasts; the unified
                // real-wave water mesh or cumulus cloud deck renders visually in its place.
                var roadMr = roadGo.GetComponent<MeshRenderer>();
                if (roadMr != null) roadMr.enabled = false;
            }

            // Opaque cloud deck: translucent shoulders under translucent walls flicker-fought on
            // mobile GPUs (transparent sort order is unstable). Boat shoulders are open water.
            Material shoulderMat = MatFactory.TrackGround(def);
            // Wide off-road skirts would otherwise form a second roof over the underpass.
            float ShoulderOffset(int i, float offset)
            {
                if (crossing != null && crossing.Deck[i])
                    offset = Mathf.Clamp(offset, -half - 2, half + 2);
                return lat(i, offset);
            }
            var shoulderL = Build.MeshObject("Shoulder_L", surfaces,
                Ribbon(ShoulderOffset, centers, rights, -half - 26f, -half, -0.12f, 8f), shoulderMat, true);
            var shoulderR = Build.MeshObject("Shoulder_R", surfaces,
                Ribbon(ShoulderOffset, centers, rights, half, half + 26f, -0.12f, 8f), shoulderMat, true);
            if (waterFloorColliders != null)
            {
                var scL = shoulderL.GetComponent<Collider>();
                var scR = shoulderR.GetComponent<Collider>();
                if (scL != null) waterFloorColliders.Add(scL);
                if (scR != null) waterFloorColliders.Add(scR);
            }
            if (!sky)
            {
                shoulderL.AddComponent<OffRoadSurface>();
                shoulderR.AddComponent<OffRoadSurface>();
            }
            if (stylizedTerrain || water || stylizedSky)
            {
                // Keep shoulder colliders and OffRoadSurface physics intact, while hiding the
                // flat monochrome ribbons so stylized terrain, real water or cloud decks show cleanly.
                var mrL = shoulderL.GetComponent<MeshRenderer>();
                var mrR = shoulderR.GetComponent<MeshRenderer>();
                if (mrL != null) mrL.enabled = false;
                if (mrR != null) mrR.enabled = false;
            }

            Material edgeLineMat = MatFactory.TrackPaint(def, def.EdgeLine, false);
            var edgeL = Build.MeshObject("EdgeLine_L", surfaces,
                Ribbon(lat, centers, rights, -half + 0.15f, -half + 0.75f, 0.06f, 4f),
                edgeLineMat, false);
            var edgeR = Build.MeshObject("EdgeLine_R", surfaces,
                Ribbon(lat, centers, rights, half - 0.75f, half - 0.15f, 0.06f, 4f),
                edgeLineMat, false);
            if (water || stylizedSky)
            {
                var emrL = edgeL.GetComponent<MeshRenderer>();
                var emrR = edgeR.GetComponent<MeshRenderer>();
                if (emrL != null) emrL.enabled = false;
                if (emrR != null) emrR.enabled = false;
            }

            if (water || sky || tank)
            {
                // Boat channels and sky lanes are three lanes wide: two divider lines split them.
                float lane = half / 3f;
                var dashL = Build.MeshObject("LaneDash_L", surfaces,
                    DashedRibbon(lat, centers, rights, -lane - 0.25f, -lane + 0.25f, 0.06f, 4, 3),
                    edgeLineMat, false);
                var dashR = Build.MeshObject("LaneDash_R", surfaces,
                    DashedRibbon(lat, centers, rights, lane - 0.25f, lane + 0.25f, 0.06f, 4, 3),
                    edgeLineMat, false);
                if (water || stylizedSky)
                {
                    var dmrL = dashL.GetComponent<MeshRenderer>();
                    var dmrR = dashR.GetComponent<MeshRenderer>();
                    if (dmrL != null) dmrL.enabled = false;
                    if (dmrR != null) dmrR.enabled = false;
                }
            }
            else
            {
                Build.MeshObject("CentreDashes", surfaces,
                    DashedRibbon(lat, centers, rights, -0.3f, 0.3f, 0.06f, 4, 3),
                    edgeLineMat, false);
            }

            // Alternating curb blocks read instantly as "edge of the road" (clouds and water don't
            // have curbs — the boat channel is marked by its foam edge lines instead).
            if (!sky && !water)
            {
                Material curbMat = MatFactory.TrackPaint(def, def.Curb, true);
                Build.MeshObject("Curb_A", surfaces,
                    DashedRibbon(lat, centers, rights, -half - 1.1f, -half, 0.10f, 2, 2),
                    curbMat, false);
                Build.MeshObject("Curb_B", surfaces,
                    DashedRibbon(lat, centers, rights, half, half + 1.1f, 0.10f, 2, 2),
                    curbMat, false);
            }

            // ---- guard walls --------------------------------------------------------------
            // "Boarded": every course is fully enclosed. Planes get tall translucent fences so the
            // sky still reads open; boats get high boardwalk planks; cars keep low barriers.
            var walls = Build.Empty("Walls", result.Root).transform;
            Material wallMat = def.Vehicle == VehicleType.Plane
                ? MatFactory.Glass(def.Wall, 0.28f)
                : MatFactory.Solid(def.Wall, 0.2f);
            var wallL = Build.MeshObject("Wall_L", walls,
                Wall(lat, centers, rights, -half - 2.0f, def.WallHeight, true), wallMat, true);
            var wallR = Build.MeshObject("Wall_R", walls,
                Wall(lat, centers, rights, half + 2.0f, def.WallHeight, false), wallMat, true);
            // Keep the low visual guardrail, but contain airborne land vehicles through
            // jumps and banked turns. Steel Yard launches can clear 7 m above the road.
            // Extend below the curb as well so a leaning bike cannot slip underneath.
            if (def.Vehicle == VehicleType.Bike || def.Vehicle == VehicleType.Tank || def.Vehicle == VehicleType.Car)
            {
                const float containmentHeight = 16f; // Dirt Rally bikes exceeded 10 m in jump tests.
                wallL.GetComponent<MeshCollider>().sharedMesh = Wall(lat, centers, rights, -half - 2f, containmentHeight, true, 1f, crossing);
                wallR.GetComponent<MeshCollider>().sharedMesh = Wall(lat, centers, rights, half + 2f, containmentHeight, false, 1f, crossing);
            }
            if (stylizedWater || stylizedSky || (stylizedTerrain && (def.Theme == TrackTheme.Mesa || def.Theme == TrackTheme.Riverside
                || def.Theme == TrackTheme.SunnyMeadow || def.Theme == TrackTheme.Forest
                || def.Theme == TrackTheme.Farm || def.Theme == TrackTheme.Swamp
                || def.Theme == TrackTheme.Dunes || def.Theme == TrackTheme.Beach
                || def.Theme == TrackTheme.Glacier || def.Theme == TrackTheme.Volcano
                || def.Theme == TrackTheme.CandyCanyon || def.Theme == TrackTheme.RobotFactory
                || def.Theme == TrackTheme.NeonCity || def.Theme == TrackTheme.Mine)))
            {
                // Keep Wall_L and Wall_R colliders untouched for physics and PhysicsAudit;
                // stylized decorators build restyled visual-only walls, shores or cloud wisps along the same line.
                var wmrL = wallL.GetComponent<MeshRenderer>();
                var wmrR = wallR.GetComponent<MeshRenderer>();
                if (wmrL != null) wmrL.enabled = false;
                if (wmrR != null) wmrR.enabled = false;
            }

            // ---- start / finish -----------------------------------------------------------
            GameObject bridge = crossing?.AddStructure(surfaces, rights, def);
            VariantFeatures.BuildFor(result);
            if(def.FinishControl>=0)
            {
                def.FinishPoint=wp.NearestIndex(def.ControlPoints[def.FinishControl]);
                if(def.FinishPoint<CheckpointCount) throw new System.InvalidOperationException("Finish gate too close");
            }
            BuildStartLine(result, centers, rights, Mathf.Max(0,def.FinishPoint), def);

            // ---- checkpoints ---------------------------------------------------------------
            var cpRoot = Build.Empty("Checkpoints", result.Root).transform;
            int stride = Mathf.Max(1, n / CheckpointCount);
            for (int c = 0; c < CheckpointCount; c++)
            {
                int idx = def.FinishPoint>=0 ? c*def.FinishPoint/(CheckpointCount-1) : (c * stride) % n;
                Vector3 pos = centers[idx] + Vector3.up * 2.6f;
                Quaternion rot = Quaternion.LookRotation(Vector3.Cross(rights[idx], Vector3.up), Vector3.up);
                Vector3 triggerSize = new Vector3(def.Width + 8f, sky ? 28f : 6f, 2.5f);
                var go = Build.TriggerBox("Checkpoint_" + c, cpRoot, pos, triggerSize, rot);
                go.transform.localPosition = pos;
                if (sky)
                {
                    // Plane checkpoints: trigger centre sits 13 m above the road (2.6 + 10.4) with
                    // height 28 m while transform.position stays unchanged so respawns stay put.
                    var box = go.GetComponent<BoxCollider>();
                    if (box != null) box.center = new Vector3(0f, 10.4f, 0f);
                }
                var cp = go.AddComponent<Checkpoint>();
                cp.Index = c;
                cp.WaypointIndex = idx;
                cp.IsFinishLine = def.FinishPoint>=0 ? c==CheckpointCount-1 : c == 0;
                result.Checkpoints.Add(cp);
            }

            // ---- start grid ------------------------------------------------------------------
            BuildStartGrid(result, centers, rights, n);

            // ---- spawn slots for power-ups and obstacles -------------------------------------
            for (int i = 6; i < n; i += Mathf.Max(4, n / 14))
                result.PowerUpWaypoints.Add(i % n);

            // Keep hazards clear of the start/finish zone at both ends. The pack is bunched over
            // the opening stretch, and the grid itself sits on the waypoints *before* the line —
            // an obstacle there spawns on top of a parked car.
            for (int i = StartZoneAfter; i < n - StartZoneBefore; i += Mathf.Max(6, n / 16))
                if (crossing == null || (!crossing.Deck[i] && !crossing.Below[i]))
                    result.ObstacleWaypoints.Add(i % n);

            // ---- shortcut ----------------------------------------------------------------------
            BuildShortcut(result, centers, rights, def);

            // ---- visual terrain (non-Classic land tracks; slab + shoulder colliders stay intact)
            if (stylizedTerrain)
                TrackTerrain.Build(surfaces, def, centers, result.ShortcutPoints, rights);

            // ---- real photographic road, kerbs, markings & puddles (all ready land tracks except Riverside)
            if (!sky && !water && def.Theme != TrackTheme.Riverside && RealLook.ActiveFor(def))
                RealRoad.Build(surfaces, def, centers, rights, result.ShortcutPoints);

            // ---- scenery ----------------------------------------------------------------------
            SceneryChunks.Begin(centers);
            SceneryChunks.Add(result.Root.Find("StartFinish").gameObject);
            SceneryChunks.Add(bridge);
            for (int i = 0; i < VariantFeatures.Still.Count; i++) SceneryChunks.Add(VariantFeatures.Still[i]);
            VariantFeatures.Still.Clear();
            TrackDecorator.Decorate(result, centers, rights);
            CourseEvents.BuildFor(result);
            RealGround.Clear();
            CornerSigns.Build(result.Root, def, centers, rights);

            // ---- real water surface meshes & shared CPU/GPU wave field -----------------------
            if (water)
            {
                BuildWaterSurfaceAndField(result, def, centers, rights, lat, waterFloorColliders);
            }
            else
            {
                WaterSurface.ClearTrackField();
                WaterWakeMarks.ClearWakeField();
            }
            SceneryChunks.Finish();

            Vector3 sum = Vector3.zero;
            for (int i = 0; i < n; i++) sum += centers[i];
            result.Center = sum / n;

            SceneryMeshBuilder.ReleaseWeldMemory();
            return result;
        }

        // ==================================================================================
        static Material BuildRoadMaterial(TrackDefinition def)
        {
            if (def == null || LookSettings.Current == LookTier.Classic
                || def.Vehicle == VehicleType.Plane || def.Vehicle.IsWater()
                || RealLook.ActiveFor(def))
                return MatFactory.TrackRoad(def);

            MatFactory.TrackSurfaceKind kind = MatFactory.RoadKindFor(def);
            if (kind != MatFactory.TrackSurfaceKind.Asphalt && kind != MatFactory.TrackSurfaceKind.CityAsphalt)
                return MatFactory.TrackRoad(def);

            // Shift violet-tinted asphalt bases (e.g. 0.35/0.36/0.42 -> 0.36/0.37/0.40 and darker/lighter
            // equivalents proportionally) while leaving warm chocolate or stone roads untouched.
            Color rCol = def.Road;
            float maxRG = Mathf.Max(rCol.r, rCol.g);
            if (rCol.b <= maxRG + 0.035f)
                return MatFactory.TrackRoad(def);

            float r = Mathf.Clamp01(rCol.r * (0.36f / 0.35f));
            float g = Mathf.Clamp01(rCol.g * (0.37f / 0.36f));
            // Keep SunnyMeadow (0.36, 0.37, 0.44) anchored right around (0.36, 0.37, 0.40) without brightening it.
            if (rCol.r >= 0.355f && rCol.g >= 0.365f)
            {
                r = rCol.r;
                g = rCol.g;
            }
            float newMaxRG = Mathf.Max(r, g);
            float b = Mathf.Min(rCol.b * (0.40f / 0.42f), newMaxRG + newMaxRG * (0.03f / 0.37f));
            Color baseCol = new Color(r, g, Mathf.Clamp01(b), 1f);

            float metallic = def.Surface == SurfaceType.Metal ? 0.24f : 0f;
            float wetResp = def.Theme == TrackTheme.Mine ? 0.25f : 1f;
            float snowResp = (def.Theme == TrackTheme.Mine || def.Theme == TrackTheme.Volcano) ? 0f : 1f;

            return MatFactory.TrackSurface(kind, baseCol, def.Ground, def.DecorB, true, -1f, metallic, wetResp, snowResp);
        }

        // ==================================================================================
        static void BuildStartLine(BuiltTrack track, List<Vector3> centers, List<Vector3> rights, int index, TrackDefinition def)
        {
            var root = Build.Empty("StartFinish", track.Root).transform;
            Vector3 pos = centers[index];
            Vector3 right = rights[index];
            Vector3 fwd = Vector3.Cross(right, Vector3.up).normalized;
            Quaternion rot = Quaternion.LookRotation(fwd, Vector3.up);
            float half = def.Width * 0.5f;

            // Checkered strip painted across the road.
            int squares = Mathf.CeilToInt(def.Width / 1.25f);
            float sq = def.Width / squares;
            for (int i = 0; i < squares; i++)
            {
                for (int row = 0; row < 2; row++)
                {
                    bool white = ((i + row) % 2) == 0;
                    Vector3 p = pos + right * (-half + sq * (i + 0.5f)) + fwd * (row * sq - sq * 0.5f) + Vector3.up * 0.08f;
                    var block = Build.Part("Chk_" + i + "_" + row, PrimitiveType.Cube, root,
                        p, new Vector3(sq, 0.06f, sq), white ? Color.white : new Color(0.1f, 0.1f, 0.12f));
                    block.transform.localRotation = rot;
                }
            }

            // Arch over the line.
            Color archColor = def.Curb;
            var poleL = Build.Part("Pole_L", PrimitiveType.Cylinder, root,
                pos - right * (half + 1.8f) + Vector3.up * 3.2f, new Vector3(0.7f, 3.2f, 0.7f), archColor, Vector3.zero, true);
            var poleR = Build.Part("Pole_R", PrimitiveType.Cylinder, root,
                pos + right * (half + 1.8f) + Vector3.up * 3.2f, new Vector3(0.7f, 3.2f, 0.7f), archColor, Vector3.zero, true);
            poleL.isStatic = poleR.isStatic = true;

            var banner = Build.Part("Banner", PrimitiveType.Cube, root,
                pos + Vector3.up * 6.8f, new Vector3(def.Width + 5f, 1.6f, 0.5f), MatFactory.Glow(def.DecorA, 1.1f));
            banner.transform.localRotation = rot;

            var beam = Build.Part("Beam", PrimitiveType.Cube, root,
                pos + Vector3.up * 6.0f, new Vector3(def.Width + 5.6f, 0.35f, 0.9f), Palette.Chrome);
            beam.transform.localRotation = rot;
        }

        static void BuildStartGrid(BuiltTrack track, List<Vector3> centers, List<Vector3> rights, int n)
        {
            // Five staggered slots sitting just behind the start line.
            // Keep the authored line. On short straights (Ember Ridge), use a
            // 6 m stagger so the back row clears the preceding hairpin.
            int spacing = track.Definition.CloseGrid ? 2 : 3;
            if (track.Definition.AuthoredStart)
                for (int back = 4; back <= 16; back++)
                    if (Vector3.Angle(rights[Wrap(-back, n)], rights[0]) > 12f)
                    {
                        spacing = 2;
                        break;
                    }
            for (int i = 0; i < 5; i++)
            {
                int back = 4 + i * spacing;
                int idx = Wrap(-back, n);
                Vector3 right = rights[idx];
                Vector3 fwd = Vector3.Cross(right, Vector3.up).normalized;
                float lateral = (i % 2 == 0) ? -2.8f : 2.8f;
                Vector3 pos = centers[idx] + right * lateral + Vector3.up * 0.4f;
                track.StartGrid.Add(new Pose(pos, Quaternion.LookRotation(fwd, Vector3.up)));
            }
        }

        /// <summary>
        /// Cuts a dirt path straight across the tightest corner on the track. It is shorter than
        /// the road but slower to drive on, so taking it is a real decision rather than free time.
        /// A line of coins along it rewards drivers who commit.
        /// </summary>
        static void BuildShortcut(BuiltTrack track, List<Vector3> centers, List<Vector3> rights, TrackDefinition def)
        {
            int n = centers.Count;
            if (n < 40) return;

            // Find the sharpest sustained corner: the window with the most total heading change.
            // The whole span has to clear the start/finish zone — the tightest corner on a loop is
            // often the hairpin onto the straight, and carving a path there puts a solid mesh
            // right through the start grid, spawning every car inside it.
            int bestIndex = -1;
            float bestTurn = 0f;
            const int window = 7;
            for (int i = 0; i < n; i++)
            {
                if (def.Crossing != null && (def.Crossing.Deck[i] || def.Crossing.Below[i])) continue;
                if (InStartZone(i - window - 4, n) || InStartZone(i + window + 4, n) || InStartZone(i, n))
                    continue;

                float turn = 0f;
                for (int k = -window; k < window; k++)
                {
                    Vector3 a = (centers[Wrap(i + k + 1, n)] - centers[Wrap(i + k, n)]).normalized;
                    Vector3 b = (centers[Wrap(i + k + 2, n)] - centers[Wrap(i + k + 1, n)]).normalized;
                    turn += Vector3.Angle(a, b);
                }
                if (turn > bestTurn) { bestTurn = turn; bestIndex = i; }
            }

            if (bestIndex < 0 || bestTurn < 40f) return;

            Vector3 start = centers[Wrap(bestIndex - window, n)];
            Vector3 end = centers[Wrap(bestIndex + window, n)];
            float chord = Vector3.Distance(start, end);
            if (chord < 22f) return;

            // Only worth carving if it actually saves meaningful distance. A shallow bend produces
            // a "shortcut" no shorter than the road, which is just a confusing dirt patch.
            float alongTrack = 0f;
            for (int k = -window; k < window; k++)
                alongTrack += Vector3.Distance(centers[Wrap(bestIndex + k, n)], centers[Wrap(bestIndex + k + 1, n)]);
            if (alongTrack - chord < 12f) return;

            // A straight chord across a corner with a big height difference would float above the
            // ground at one end and bury itself at the other, leaving an invisible wall to hit.
            if (Mathf.Abs(start.y - end.y) > 2.5f) return;

            const int samples = 16;
            var path = new List<Vector3>(samples);
            var pathRights = new List<Vector3>(samples);
            Vector3 dir = (end - start);
            dir.y = 0f;
            dir.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, dir).normalized;

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)(samples - 1);
                Vector3 p = Vector3.Lerp(start, end, t);
                // Dip the middle slightly so the path reads as a worn track, not a floating plank.
                p.y -= Mathf.Sin(t * Mathf.PI) * 0.35f;
                path.Add(p);
                pathRights.Add(side);
            }

            var root = Build.Empty("Shortcut", track.Root).transform;
            Material dirtMat = LookSettings.Current == LookTier.Classic
                ? MatFactory.Solid(Palette.Darker(def.Ground, 0.45f), 0.08f)
                : MatFactory.TrackSurface(MatFactory.TrackSurfaceKind.Dirt,
                    Palette.Darker(def.Ground, 0.45f), def.Ground, def.DecorB, true);
            var dirt = Build.MeshObject("DirtPath", root,
                OpenRibbon(path, pathRights, -3.6f, 3.6f, 0.05f, 5f),
                dirtMat, true);

            var surface = dirt.AddComponent<OffRoadSurface>();
            surface.SpeedMultiplier = 0.86f;   // slower than tarmac, far better than open grass
            surface.ExtraDrag = 1.2f;

            // Little markers so players can spot the entrance.
            for (int s = -1; s <= 1; s += 2)
            {
                Build.Part("ShortcutMarker", PrimitiveType.Cylinder, root,
                    start + side * (s * 4.6f) + Vector3.up * 0.9f, new Vector3(0.35f, 0.9f, 0.35f),
                    MatFactory.Glow(def.DecorB, 1.6f));
                Build.Part("ShortcutMarker", PrimitiveType.Cylinder, root,
                    end + side * (s * 4.6f) + Vector3.up * 0.9f, new Vector3(0.35f, 0.9f, 0.35f),
                    MatFactory.Glow(def.DecorB, 1.6f));
            }

            for (int i = 2; i < samples - 2; i += 2)
                track.ShortcutPoints.Add(path[i] + Vector3.up * 1.1f);
        }

        static int Wrap(int index, int count)
        {
            return ((index % count) + count) % count;
        }

        /// <summary>Ribbon that does not loop back on itself — used for the shortcut path.</summary>
        internal static Mesh OpenRibbon(List<Vector3> centers, List<Vector3> rights, float from, float to, float yOffset, float uvScale)
        {
            int n = centers.Count;
            var verts = new Vector3[n * 2];
            var uvs = new Vector2[n * 2];
            var tris = new int[(n - 1) * 6];

            float dist = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector3 c = centers[i] + Vector3.up * yOffset;
                verts[i * 2] = c + rights[i] * from;
                verts[i * 2 + 1] = c + rights[i] * to;
                uvs[i * 2] = new Vector2(0f, dist / uvScale);
                uvs[i * 2 + 1] = new Vector2(1f, dist / uvScale);
                if (i < n - 1) dist += Vector3.Distance(centers[i], centers[i + 1]);

                if (i >= n - 1) continue;
                int a = i * 2;
                int b = i * 2 + 1;
                int c2 = (i + 1) * 2;
                int d = (i + 1) * 2 + 1;
                int t = i * 6;
                tris[t] = a; tris[t + 1] = c2; tris[t + 2] = b;
                tris[t + 3] = b; tris[t + 4] = c2; tris[t + 5] = d;
            }

            var mesh = new Mesh { name = "OpenRibbon" };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Redistributes a closed loop of samples to uniform spacing along its length.</summary>
        static List<Vector3> ResampleUniform(List<Vector3> pts, float spacing)
        {
            int n = pts.Count;
            if (n < 4) return pts;

            var cum = new float[n + 1];
            for (int i = 0; i < n; i++)
                cum[i + 1] = cum[i] + Vector3.Distance(pts[i], pts[(i + 1) % n]);
            float total = cum[n];
            if (total < spacing * 8f) return pts;

            int count = Mathf.Max(48, Mathf.RoundToInt(total / spacing));
            var result = new List<Vector3>(count);
            float step = total / count;
            int seg = 0;
            for (int k = 0; k < count; k++)
            {
                float d = k * step;
                while (seg < n - 1 && cum[seg + 1] < d) seg++;
                float segLen = cum[seg + 1] - cum[seg];
                float t = segLen > 0.0001f ? (d - cum[seg]) / segLen : 0f;
                result.Add(Vector3.Lerp(pts[seg], pts[(seg + 1) % n], t));
            }
            return result;
        }

        // ==================================================================================
        public static List<Vector3> SampleClosedSpline(Vector3[] control, int stepsPerSegment)
        {
            var points = new List<Vector3>();
            int c = control.Length;
            if (c < 4)
            {
                points.AddRange(control);
                return points;
            }

            for (int i = 0; i < c; i++)
            {
                Vector3 p0 = control[((i - 1) % c + c) % c];
                Vector3 p1 = control[i];
                Vector3 p2 = control[(i + 1) % c];
                Vector3 p3 = control[(i + 2) % c];
                for (int s = 0; s < stepsPerSegment; s++)
                    points.Add(CatmullRom(p0, p1, p2, p3, s / (float)stepsPerSegment));
            }
            return points;
        }

        static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * ((2f * p1) +
                           (-p0 + p2) * t +
                           (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                           (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        /// <summary>A flat closed ribbon between two lateral offsets of the centre line.</summary>
        static Mesh Ribbon(System.Func<int, float, float> lat, List<Vector3> centers, List<Vector3> rights,
                           float from, float to, float yOffset, float uvScale)
        {
            int n = centers.Count;
            var verts = new Vector3[n * 2];
            var uvs = new Vector2[n * 2];
            var tris = new int[n * 6];

            float dist = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector3 c = centers[i] + Vector3.up * yOffset;
                verts[i * 2] = c + rights[i] * lat(i, from);
                verts[i * 2 + 1] = c + rights[i] * lat(i, to);
                uvs[i * 2] = new Vector2(0f, dist / uvScale);
                uvs[i * 2 + 1] = new Vector2(1f, dist / uvScale);
                dist += Vector3.Distance(centers[i], centers[(i + 1) % n]);

                int a = i * 2;
                int b = i * 2 + 1;
                int c2 = ((i + 1) % n) * 2;
                int d = ((i + 1) % n) * 2 + 1;
                int t = i * 6;
                tris[t] = a; tris[t + 1] = c2; tris[t + 2] = b;
                tris[t + 3] = b; tris[t + 4] = c2; tris[t + 5] = d;
            }

            var mesh = new Mesh { name = "Ribbon" };
            mesh.indexFormat = n * 2 > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Ribbon broken into dashes — lane markings and curb blocks.</summary>
        static Mesh DashedRibbon(System.Func<int, float, float> lat, List<Vector3> centers, List<Vector3> rights,
                                 float from, float to, float yOffset, int on, int off)
        {
            int n = centers.Count;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            int period = Mathf.Max(1, on + off);

            for (int i = 0; i < n; i++)
            {
                if (i % period >= on) continue;
                int j = (i + 1) % n;
                Vector3 a = centers[i] + Vector3.up * yOffset;
                Vector3 b = centers[j] + Vector3.up * yOffset;
                int baseIdx = verts.Count;
                verts.Add(a + rights[i] * lat(i, from));
                verts.Add(a + rights[i] * lat(i, to));
                verts.Add(b + rights[j] * lat(j, from));
                verts.Add(b + rights[j] * lat(j, to));
                tris.Add(baseIdx); tris.Add(baseIdx + 2); tris.Add(baseIdx + 1);
                tris.Add(baseIdx + 1); tris.Add(baseIdx + 2); tris.Add(baseIdx + 3);
            }

            var mesh = new Mesh { name = "Dashes" };
            mesh.indexFormat = verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Vertical closed wall following the track edge, facing the road.</summary>
        static Mesh Wall(System.Func<int, float, float> lat, List<Vector3> centers, List<Vector3> rights,
                         float offset, float height, bool faceRight, float depth = 0f, TrackCrossings crossing = null)
        {
            int n = centers.Count;
            var verts = new Vector3[n * 2];
            var uvs = new Vector2[n * 2];
            var tris = new int[n * 6];

            float dist = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector3 basePos = centers[i] + rights[i] * lat(i, offset);
                verts[i * 2] = basePos - Vector3.up * depth;
                // The lower road's invisible jump barrier must not pierce the upper lane.
                float top = crossing != null && crossing.Below[i] ? Mathf.Min(5f, height) : height;
                verts[i * 2 + 1] = basePos + Vector3.up * top;
                uvs[i * 2] = new Vector2(dist / 4f, 0f);
                uvs[i * 2 + 1] = new Vector2(dist / 4f, 1f);
                dist += Vector3.Distance(centers[i], centers[(i + 1) % n]);

                int a = i * 2;
                int b = i * 2 + 1;
                int c = ((i + 1) % n) * 2;
                int d = ((i + 1) % n) * 2 + 1;
                int t = i * 6;
                if (faceRight)
                {
                    tris[t] = a; tris[t + 1] = b; tris[t + 2] = c;
                    tris[t + 3] = b; tris[t + 4] = d; tris[t + 5] = c;
                }
                else
                {
                    tris[t] = a; tris[t + 1] = c; tris[t + 2] = b;
                    tris[t + 3] = b; tris[t + 4] = c; tris[t + 5] = d;
                }
            }

            var mesh = new Mesh { name = "Wall" };
            mesh.indexFormat = n * 2 > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // ==================================================================================
        //  REAL WATER SURFACE MESHES & SHARED WAVE FIELD (WaterSurface + CRWater.shader)
        // ==================================================================================

        const string WaterMaterialTemplatePath = "CRMats/CR_Water";

        const float WaterFineBandRadius = 40.0f;            // m: distance from centre line using ~2 m water cells
        const float WaterCoarseCellSize = 8.0f;             // m: outer water grid cell size beyond 40 m
        const int WaterFineSubdivisions = 4;                // cells: 8 m / 4 = 2 m cells within the fine band
        const float WaterDomainMargin = 160.0f;             // m: outer grid extent past track bounds before horizon skirt
        const float WaterHorizonMargin = 720.0f;            // m: total horizon skirt reach past track bounds
        const int WaterHorizonRings = 4;                    // rings: concentric horizon rings beyond the detailed grid
        const int WaterChunkGrid = 4;                       // chunks per axis (4 x 4 static frustum-culled chunks)
        const int WaterMaxTotalVertices = 60000;            // verts: strict upper vertex budget per water level
        const int WaterTargetMaxVertices = 55000;           // verts: safety ceiling used to pick grid subdivision
        const float WaterFieldCellSize = 2.5f;              // m: cached CPU base-height & calm grid spacing
        const float WaterChannelBaseOffset = 0.02f;         // m: road/channel waterline offset above spline centers
        const float WaterFarSeaDrop = 0.45f;                // m: open-sea elevation below track min Y (matches horizon islands)
        const float WaterFarBlendStart = 55.0f;             // m: distance from centre line where elevation begins blending to far sea
        const float WaterFarBlendEnd = 155.0f;              // m: distance from centre line where elevation reaches far sea
        const float WaterShoreCalmZeroBand = 0.45f;         // m: clearance inside channel wall where wave amplitude reaches 0
        const float WaterShoreCalmFullDist = 3.20f;         // m: clearance inside channel wall where waves reach full amplitude
        const float WaterOuterShoreZeroBand = 3.20f;        // m: apron outside channel wall kept calm for beaches/boardwalks
        const float WaterOuterShoreFullDist = 15.0f;        // m: distance outside channel wall where open-sea waves reach full amplitude
        const float WaterStartLineCalmRadius = 7.5f;        // m: calm radius around start/finish line so start strip stays dry
        const float WaterStartLineCalmFullDist = 22.0f;     // m: distance past start line where full waves resume
        const float WaterStartGridCalmCap = 0.18f;          // unitless: gentle wave cap over start grid slots for clean launches
        const float WaterStartGridCalmRadius = 6.5f;        // m: calm core radius around each start grid slot
        const float WaterStartGridCalmFade = 14.0f;         // m: outer fade radius around each start grid slot
        const float WaterPropCalmPad = 1.6f;                // m: zero-wave margin around islands, docks, piers and cliffs
        const float WaterPropCalmFade = 6.5f;               // m: smooth calm ramp width outside obstacle margins
        const float WaterPropFoamWidth = 3.4f;              // m: shore foam ring width around islands, piers and cliffs
        const float WaterPropShallowWidth = 9.5f;           // m: shallow turquoise ring width around islands and cliffs
        const float WaterBoundsExtraPad = 0.75f;            // m: vertical frustum-cull margin added on top of wave amplitude

        const float WindDegCandyBay = 24f;                  // deg: prevailing wind direction for Candy Bay
        const float WindDegThunderBay = 38f;                // deg: storm wind direction for Thunder Bay
        const float WindDegChocoRapids = 16f;               // deg: canyon breeze direction for Choco Rapids
        const float WindDegSugarSprint = 32f;               // deg: cross-bay breeze direction for Sugar Sprint
        const float WindDegDefault = 25f;                   // deg: fallback wind direction for custom water levels

        struct WaterObstacleZone
        {
            public float MinX;
            public float MaxX;
            public float MinZ;
            public float MaxZ;
        }

        static readonly Dictionary<string, Material> ClassicWaterMaterials = new Dictionary<string, Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetWaterBuilderStatics()
        {
            ClassicWaterMaterials.Clear();
        }

        static float WaterWindDegreesFor(TrackDefinition def)
        {
            if (def == null) return WindDegDefault;
            if (def.Name == "Thunder Bay") return WindDegThunderBay;
            if (def.Name == "Choco Rapids") return WindDegChocoRapids;
            if (def.Name == "Sugar Sprint") return WindDegSugarSprint;
            if (def.Name == "Candy Bay") return WindDegCandyBay;
            return WindDegDefault;
        }

        static void BuildWaterSurfaceAndField(BuiltTrack result, TrackDefinition def,
                                              List<Vector3> centers, List<Vector3> rights,
                                              System.Func<int, float, float> lat,
                                              List<Collider> floorColliders)
        {
            int n = centers.Count;
            if (n < 4) return;

            float half = def.Width * 0.5f;
            float amplitude = Levels.WaveAmplitudeFor(def);
            float windDeg = WaterWindDegreesFor(def);

            // Reset wake trails and configure the single shared wave spectrum for CPU + GPU.
            WaterWakeMarks.ClearWakeField();
            WaterSurface.ResetAuditClock();
            WaterSurface.Configure(amplitude, windDeg);

            Vector3 trackMin = centers[0];
            Vector3 trackMax = centers[0];
            for (int i = 1; i < n; i++)
            {
                trackMin = Vector3.Min(trackMin, centers[i]);
                trackMax = Vector3.Max(trackMax, centers[i]);
            }
            float farSeaY = trackMin.y - WaterFarSeaDrop;

            // Spatial distance + smooth elevation field around the closed track loop.
            var field = new TrackField(def, centers, result.ShortcutPoints,
                pad: WaterDomainMargin + 40f, cellSize: 5f);

            // Gather island / pier / dock / cliff footprints from Scenery so water calms to zero there.
            var obstacles = CollectWaterObstacleZones(result.Root, field, half);

            // Locate optional Choco Rapids river-mouth inflow plume so bay water blends smoothly.
            bool hasChocoMouth;
            Vector2 chocoMouthXZ;
            float chocoMouthRadius;
            FindChocoMouthPlume(result.Root, def, out hasChocoMouth, out chocoMouthXZ, out chocoMouthRadius);

            // ---- 1. Build cached CPU base-height & calm grid (read identically by GPU mesh bake) ----
            float gridOriginX = trackMin.x - WaterDomainMargin;
            float gridOriginZ = trackMin.z - WaterDomainMargin;
            float gridSpanX = (trackMax.x - trackMin.x) + WaterDomainMargin * 2f;
            float gridSpanZ = (trackMax.z - trackMin.z) + WaterDomainMargin * 2f;
            int gridW = Mathf.Max(2, Mathf.CeilToInt(gridSpanX / WaterFieldCellSize) + 1);
            int gridH = Mathf.Max(2, Mathf.CeilToInt(gridSpanZ / WaterFieldCellSize) + 1);

            var baseYGrid = new float[gridW * gridH];
            var calmGrid = new float[gridW * gridH];

            Vector3 startCenter = centers[0];
            Vector3 startRight = rights[0];
            float startHalfSpan = half + 2.0f;

            RowWork.For(gridH, gz =>
            {
                float wz = gridOriginZ + gz * WaterFieldCellSize;
                int row = gz * gridW;
                for (int gx = 0; gx < gridW; gx++)
                {
                    float wx = gridOriginX + gx * WaterFieldCellSize;
                    float distToCenter;
                    float smoothY;
                    int nearestWp;
                    field.QueryTrack(wx, wz, out distToCenter, out smoothY, out nearestWp);

                    float farBlend = WaterSmoothStep(WaterFarBlendStart, WaterFarBlendEnd, distToCenter);
                    baseYGrid[row + gx] = Mathf.Lerp(smoothY + WaterChannelBaseOffset, farSeaY, farBlend);

                    calmGrid[row + gx] = EvaluateWaterCalm(wx, wz, distToCenter, nearestWp,
                        centers, rights, lat, half, startCenter, startRight, startHalfSpan,
                        result.StartGrid, obstacles);
                }
            });

            Collider[] floorArray = floorColliders != null && floorColliders.Count > 0
                ? floorColliders.ToArray()
                : null;

            WaterSurface.SetTrackField(gridOriginX, gridOriginZ, WaterFieldCellSize,
                gridW, gridH, baseYGrid, calmGrid, farSeaY, floorArray);
            WaterSurface.PushToShader();

            // ---- 2. Reuse per-level CR_Water material and retire legacy flat water meshes ----
            Material waterMat = ResolveWaterMaterialAndCleanupLegacy(result.Root, def, amplitude);

            // ---- 3. Build adaptive static chunked water mesh (<= 60k vertices) + horizon skirt ----
            var waterRootGo = Build.Empty("RealWaterSurface", result.Root);
            waterRootGo.isStatic = true;
            waterRootGo.AddComponent<WaterSurfaceDriver>();

            BuildAdaptiveWaterChunks(waterRootGo.transform, waterMat, field, centers, rights, lat,
                half, trackMin, trackMax, farSeaY, amplitude, obstacles,
                hasChocoMouth, chocoMouthXZ, chocoMouthRadius);
        }

        static float EvaluateWaterCalm(float x, float z, float distToCenter, int nearestWp,
                                       List<Vector3> centers, List<Vector3> rights,
                                       System.Func<int, float, float> lat, float half,
                                       Vector3 startCenter, Vector3 startRight, float startHalfSpan,
                                       List<Pose> startGrid, List<WaterObstacleZone> obstacles)
        {
            // Local wall offset respects inner-corner lateral clamping so shore edges never gap.
            Vector3 wpPos = centers[nearestWp];
            Vector3 wpRight = rights[nearestWp];
            float sideDot = (x - wpPos.x) * wpRight.x + (z - wpPos.z) * wpRight.z;
            float sideSign = sideDot >= 0f ? 1f : -1f;
            float localWallDist = Mathf.Abs(lat(nearestWp, sideSign * (half + 2.0f)));

            float calm;
            if (distToCenter < localWallDist)
            {
                float clearance = localWallDist - distToCenter;
                calm = WaterSmoothStep(WaterShoreCalmZeroBand, WaterShoreCalmFullDist, clearance);
            }
            else
            {
                float outDist = distToCenter - localWallDist;
                calm = WaterSmoothStep(WaterOuterShoreZeroBand, WaterOuterShoreFullDist, outDist);
            }

            if (calm <= 0.001f) return 0f;

            // Start/finish line stays calm so the checkered strip and arch poles stay crisp and dry.
            float sdx = x - startCenter.x;
            float sdz = z - startCenter.z;
            float proj = Mathf.Clamp(sdx * startRight.x + sdz * startRight.z, -startHalfSpan, startHalfSpan);
            float clx = startCenter.x + startRight.x * proj;
            float clz = startCenter.z + startRight.z * proj;
            float dStart = Mathf.Sqrt((x - clx) * (x - clx) + (z - clz) * (z - clz));
            if (dStart < WaterStartLineCalmFullDist)
                calm *= WaterSmoothStep(WaterStartLineCalmRadius, WaterStartLineCalmFullDist, dStart);

            // Start grid sits in the harbour quay behind the line: keep swell gentle for fair starts.
            if (startGrid != null && calm > WaterStartGridCalmCap)
            {
                for (int i = 0; i < startGrid.Count; i++)
                {
                    Vector3 gp = startGrid[i].position;
                    float gx = x - gp.x;
                    float gz = z - gp.z;
                    float gd2 = gx * gx + gz * gz;
                    if (gd2 < WaterStartGridCalmFade * WaterStartGridCalmFade)
                    {
                        float gd = Mathf.Sqrt(gd2);
                        float t = WaterSmoothStep(WaterStartGridCalmRadius, WaterStartGridCalmFade, gd);
                        float slotCap = Mathf.Lerp(WaterStartGridCalmCap, 1f, t);
                        if (calm > slotCap) calm = slotCap;
                    }
                }
            }

            if (calm <= 0.001f) return 0f;

            // Offshore islands, piers, docks, cliffs and huts: amplitude goes to 0 at every edge.
            for (int i = 0; i < obstacles.Count; i++)
            {
                WaterObstacleZone oz = obstacles[i];
                float dx = x < oz.MinX ? (oz.MinX - x) : (x > oz.MaxX ? (x - oz.MaxX) : 0f);
                float dz = z < oz.MinZ ? (oz.MinZ - z) : (z > oz.MaxZ ? (z - oz.MaxZ) : 0f);
                float d2 = dx * dx + dz * dz;
                float reach = WaterPropCalmPad + WaterPropCalmFade;
                if (d2 >= reach * reach) continue;

                float d = Mathf.Sqrt(d2);
                float cObs = WaterSmoothStep(WaterPropCalmPad, reach, d);
                if (cObs < calm) calm = cObs;
                if (calm <= 0.001f) return 0f;
            }

            return Mathf.Clamp01(calm);
        }

        static List<WaterObstacleZone> CollectWaterObstacleZones(Transform trackRoot, TrackField field, float half)
        {
            var zones = new List<WaterObstacleZone>(64);
            Transform scenery = trackRoot != null ? trackRoot.Find("Scenery") : null;
            if (scenery == null) return zones;

            var renderers = scenery.GetComponentsInChildren<MeshRenderer>(false);
            for (int i = 0; i < renderers.Length; i++)
            {
                MeshRenderer mr = renderers[i];
                if (mr == null) continue;
                string name = mr.gameObject.name;
                string parentName = mr.transform.parent != null ? mr.transform.parent.name : string.Empty;

                // Skip water surfaces, channel-long terrain strips, floating buoys/boats and overhead arches.
                if (parentName == "Buoy"
                    || name == "WaterChannelSurface" || name == "OpenSeaSurface" || name == "ChocoRiverMouthWater"
                    || name == "WaterShoreTerrain" || name == "WaterBoardwalkAndBooms"
                    || name == "SugarSprintArch" || name == "Buoy" || name == "BuoyLight"
                    || name == "MooredBoat" || name == "CoastalTree" || name == "LollipopPalm"
                    || name == "Foam" || name == "OffshoreIsletProps"
                    || name.StartsWith("CandyShoreDetail") || name.StartsWith("ThunderBayDetail")
                    || name.StartsWith("HorizonIsland"))
                    continue;

                Bounds b = SceneryChunks.BoxOfPoints(mr);
                Vector3 sz = b.size;
                if (sz.x < 0.25f || sz.z < 0.25f || sz.x > 65f || sz.z > 65f) continue;

                // Never damp the navigable centre of the racing channel (e.g. from overhead banners/props).
                float distCenter;
                float unusedY;
                int unusedWp;
                field.QueryTrack(b.center.x, b.center.z, out distCenter, out unusedY, out unusedWp);
                if (distCenter < half + 1.5f) continue;

                zones.Add(new WaterObstacleZone
                {
                    MinX = b.min.x,
                    MaxX = b.max.x,
                    MinZ = b.min.z,
                    MaxZ = b.max.z
                });
            }

            return zones;
        }

        static void FindChocoMouthPlume(Transform trackRoot, TrackDefinition def,
                                        out bool found, out Vector2 centerXZ, out float radius)
        {
            found = false;
            centerXZ = Vector2.zero;
            radius = 0f;
            if (def == null || def.Name != "Choco Rapids" || trackRoot == null) return;

            Transform mouth = trackRoot.Find("Scenery/Water_Surface/ChocoRiverMouthWater");
            if (mouth == null) return;
            var mf = mouth.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null && mf.sharedMesh.vertexCount > 0)
            {
                // First row of ChocoRiverMouth mesh sits right at the bay inflow mouth (u = 0).
                Vector3[] v = mf.sharedMesh.vertices;
                int rowSamples = Mathf.Min(7, v.Length);
                Vector3 sum = Vector3.zero;
                for (int i = 0; i < rowSamples; i++) sum += mouth.TransformPoint(v[i]);
                Vector3 avg = sum / rowSamples;
                found = true;
                centerXZ = new Vector2(avg.x, avg.z);
                radius = 26f;
            }
        }

        static Material ResolveWaterMaterialAndCleanupLegacy(Transform trackRoot, TrackDefinition def, float amplitude)
        {
            Material mat = null;
            Transform waterSurfaceGroup = trackRoot != null ? trackRoot.Find("Scenery/Water_Surface") : null;
            if (waterSurfaceGroup != null)
            {
                Transform oldChannel = waterSurfaceGroup.Find("WaterChannelSurface");
                if (oldChannel != null)
                {
                    var mr = oldChannel.GetComponent<MeshRenderer>();
                    if (mr != null && mr.sharedMaterial != null)
                        mat = mr.sharedMaterial;
                    DestroyBuildObject(oldChannel.gameObject);
                }

                Transform oldSea = waterSurfaceGroup.Find("OpenSeaSurface");
                if (oldSea != null)
                    DestroyBuildObject(oldSea.gameObject);

                Transform chocoMouth = waterSurfaceGroup.Find("ChocoRiverMouthWater");
                if (chocoMouth != null)
                    RemapChocoRiverMouthMesh(chocoMouth, amplitude);
            }

            if (mat == null && LookSettings.Current != LookTier.Classic)
                mat = WaterSkyDecorator.GetWaterMaterial(def);

            if (mat != null) return mat;

            // Classic tier (or headless build): clone the bundled CR_Water material asset so shader
            // stays included in builds without relying on Shader.Find.
            string key = def != null ? def.Name : "WaterDefault";
            Material cached;
            if (ClassicWaterMaterials.TryGetValue(key, out cached) && cached != null)
                return cached;

            Material template = Resources.Load<Material>(WaterMaterialTemplatePath);
            if (template != null)
            {
                mat = new Material(template) { name = "CR_Water_Classic_" + key.Replace(" ", "") };
                mat.enableInstancing = true;
                if (def != null)
                {
                    bool isThunder = def.Name == "Thunder Bay";
                    mat.SetColor("_ShallowColor", isThunder
                        ? new Color(0.11f, 0.56f, 0.62f)
                        : Palette.Lighter(def.Road, 0.25f));
                    mat.SetColor("_DeepColor", isThunder
                        ? new Color(0.04f, 0.18f, 0.40f)
                        : Palette.Darker(def.Road, 0.35f));
                    mat.SetColor("_SkyTintColor", Palette.Lighter(def.Sky, 0.18f));
                }
                ClassicWaterMaterials[key] = mat;
                return mat;
            }

            return MatFactory.Solid(def != null ? def.Road : new Color(0.14f, 0.52f, 0.88f), 0.72f);
        }

        static void RemapChocoRiverMouthMesh(Transform mouthTr, float amplitude)
        {
            var mf = mouthTr.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return;
            Mesh mesh = mf.sharedMesh;
            if (!mesh.isReadable) return;

            Vector3[] verts = mesh.vertices;
            Color[] cols = mesh.colors;
            if (cols == null || cols.Length != verts.Length) return;

            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 wpos = mouthTr.TransformPoint(verts[i]);
                Color c = cols[i];
                float oldChocoMask = c.a;
                // Remap chocolate accent to B and bake live WaterSurface.Calm into A.
                c.b = oldChocoMask;
                c.a = WaterSurface.Calm(wpos.x, wpos.z);
                cols[i] = c;
            }
            mesh.colors = cols;
            mesh.RecalculateBounds();
            ExpandWaterBounds(mesh, amplitude);
        }

        static void DestroyBuildObject(GameObject go)
        {
            if (go == null) return;
            if (Application.isPlaying) Object.Destroy(go);
            else Object.DestroyImmediate(go);
        }

        static void ExpandWaterBounds(Mesh mesh, float amplitude)
        {
            Bounds b = mesh.bounds;
            float pad = Mathf.Max(0.5f, amplitude + WaterBoundsExtraPad);
            b.Expand(new Vector3(0f, pad * 2f, 0f));
            mesh.bounds = b;
        }

        static void BuildAdaptiveWaterChunks(Transform parent, Material mat, TrackField field,
                                             List<Vector3> centers, List<Vector3> rights,
                                             System.Func<int, float, float> lat,
                                             float half, Vector3 trackMin, Vector3 trackMax,
                                             float farSeaY, float amplitude,
                                             List<WaterObstacleZone> obstacles,
                                             bool hasChocoMouth, Vector2 chocoMouthXZ, float chocoMouthRadius)
        {
            float minX = trackMin.x - WaterDomainMargin;
            float maxX = trackMax.x + WaterDomainMargin;
            float minZ = trackMin.z - WaterDomainMargin;
            float maxZ = trackMax.z + WaterDomainMargin;

            // Pick macro cell size & fine subdivision within strict 60k vertex budget.
            float macroSize = WaterCoarseCellSize;
            int subdiv = WaterFineSubdivisions;
            int macroCols = 0;
            int macroRows = 0;
            bool[] isFine = null;

            for (int attempt = 0; attempt < 5; attempt++)
            {
                macroCols = Mathf.Max(4, Mathf.CeilToInt((maxX - minX) / macroSize));
                macroRows = Mathf.Max(4, Mathf.CeilToInt((maxZ - minZ) / macroSize));
                isFine = new bool[macroCols * macroRows];
                float fineThreshold = WaterFineBandRadius + macroSize * 0.72f;
                int fineCount = 0;

                for (int mz = 0; mz < macroRows; mz++)
                {
                    float cz = minZ + (mz + 0.5f) * macroSize;
                    int row = mz * macroCols;
                    for (int mx = 0; mx < macroCols; mx++)
                    {
                        float cx = minX + (mx + 0.5f) * macroSize;
                        float dist;
                        float unusedY;
                        int unusedWp;
                        field.QueryTrack(cx, cz, out dist, out unusedY, out unusedWp);
                        if (dist <= fineThreshold)
                        {
                            isFine[row + mx] = true;
                            fineCount++;
                        }
                    }
                }

                int coarseCount = macroCols * macroRows - fineCount;
                int skirtVertsEst = 2 * (macroCols + macroRows) * (WaterHorizonRings + 1);
                int estVerts = Mathf.RoundToInt((fineCount * (subdiv * subdiv) + coarseCount * 1.6f) * 1.12f) + skirtVertsEst;
                if (estVerts <= WaterTargetMaxVertices)
                    break;

                if (subdiv > 3) subdiv = 3;
                else macroSize += 1.5f;
            }

            float fineStep = macroSize / subdiv;
            float domainMaxX = minX + macroCols * macroSize;
            float domainMaxZ = minZ + macroRows * macroSize;

            int chunkCols = Mathf.Min(WaterChunkGrid, macroCols);
            int chunkRows = Mathf.Min(WaterChunkGrid, macroRows);
            int totalVerticesBuilt = 0;

            var verts = new List<Vector3>(4096);
            var norms = new List<Vector3>(4096);
            var tris = new List<int>(16384);
            var vertMap = new Dictionary<long, int>(4096);
            var ringLoop = new List<int>(32);

            for (int cz = 0; cz < chunkRows; cz++)
            {
                int mz0 = (cz * macroRows) / chunkRows;
                int mz1 = ((cz + 1) * macroRows) / chunkRows;

                for (int cx = 0; cx < chunkCols; cx++)
                {
                    int mx0 = (cx * macroCols) / chunkCols;
                    int mx1 = ((cx + 1) * macroCols) / chunkCols;

                    verts.Clear();
                    norms.Clear();
                    tris.Clear();
                    vertMap.Clear();

                    for (int mz = mz0; mz < mz1; mz++)
                    {
                        int szBase = mz * subdiv;
                        for (int mx = mx0; mx < mx1; mx++)
                        {
                            int sxBase = mx * subdiv;
                            bool fine = isFine[mz * macroCols + mx];

                            if (fine)
                            {
                                for (int dz = 0; dz < subdiv; dz++)
                                {
                                    for (int dx = 0; dx < subdiv; dx++)
                                    {
                                        int i00 = GetOrAddWaterVertex(sxBase + dx,     szBase + dz,     minX, minZ, fineStep, verts, norms, vertMap);
                                        int i10 = GetOrAddWaterVertex(sxBase + dx + 1, szBase + dz,     minX, minZ, fineStep, verts, norms, vertMap);
                                        int i01 = GetOrAddWaterVertex(sxBase + dx,     szBase + dz + 1, minX, minZ, fineStep, verts, norms, vertMap);
                                        int i11 = GetOrAddWaterVertex(sxBase + dx + 1, szBase + dz + 1, minX, minZ, fineStep, verts, norms, vertMap);

                                        AddUpwardTri(tris, verts, i00, i01, i11);
                                        AddUpwardTri(tris, verts, i00, i11, i10);
                                    }
                                }
                            }
                            else
                            {
                                bool fineS = mz > 0 && isFine[(mz - 1) * macroCols + mx];
                                bool fineN = mz + 1 < macroRows && isFine[(mz + 1) * macroCols + mx];
                                bool fineW = mx > 0 && isFine[mz * macroCols + (mx - 1)];
                                bool fineE = mx + 1 < macroCols && isFine[mz * macroCols + (mx + 1)];

                                if (!fineS && !fineN && !fineW && !fineE)
                                {
                                    int i00 = GetOrAddWaterVertex(sxBase,          szBase,          minX, minZ, fineStep, verts, norms, vertMap);
                                    int i10 = GetOrAddWaterVertex(sxBase + subdiv, szBase,          minX, minZ, fineStep, verts, norms, vertMap);
                                    int i01 = GetOrAddWaterVertex(sxBase,          szBase + subdiv, minX, minZ, fineStep, verts, norms, vertMap);
                                    int i11 = GetOrAddWaterVertex(sxBase + subdiv, szBase + subdiv, minX, minZ, fineStep, verts, norms, vertMap);

                                    AddUpwardTri(tris, verts, i00, i01, i11);
                                    AddUpwardTri(tris, verts, i00, i11, i10);
                                }
                                else
                                {
                                    // Watertight center-fan transition eliminates T-junction cracks along fine/coarse borders.
                                    float centerX = minX + (mx + 0.5f) * macroSize;
                                    float centerZ = minZ + (mz + 0.5f) * macroSize;
                                    int iCenter = AddWaterVertex(centerX, centerZ, verts, norms);

                                    ringLoop.Clear();
                                    // South edge: west -> east
                                    int stepS = fineS ? 1 : subdiv;
                                    for (int s = 0; s < subdiv; s += stepS)
                                        ringLoop.Add(GetOrAddWaterVertex(sxBase + s, szBase, minX, minZ, fineStep, verts, norms, vertMap));
                                    // East edge: south -> north
                                    int stepE = fineE ? 1 : subdiv;
                                    for (int s = 0; s < subdiv; s += stepE)
                                        ringLoop.Add(GetOrAddWaterVertex(sxBase + subdiv, szBase + s, minX, minZ, fineStep, verts, norms, vertMap));
                                    // North edge: east -> west
                                    int stepN = fineN ? 1 : subdiv;
                                    for (int s = subdiv; s > 0; s -= stepN)
                                        ringLoop.Add(GetOrAddWaterVertex(sxBase + s, szBase + subdiv, minX, minZ, fineStep, verts, norms, vertMap));
                                    // West edge: north -> south
                                    int stepW = fineW ? 1 : subdiv;
                                    for (int s = subdiv; s > 0; s -= stepW)
                                        ringLoop.Add(GetOrAddWaterVertex(sxBase, szBase + s, minX, minZ, fineStep, verts, norms, vertMap));

                                    int ringCount = ringLoop.Count;
                                    for (int r = 0; r < ringCount; r++)
                                        AddUpwardTri(tris, verts, iCenter, ringLoop[(r + 1) % ringCount], ringLoop[r]);
                                }
                            }
                        }
                    }

                    if (verts.Count == 0 || tris.Count == 0) continue;
                    totalVerticesBuilt += verts.Count;

                    var cols = new Color[verts.Count];
                    RowWork.For(cols.Length, i => cols[i] = WaterVertexColor(verts[i].x, verts[i].z, field, centers, rights,
                        lat, half, obstacles, hasChocoMouth, chocoMouthXZ, chocoMouthRadius));

                    var mesh = new Mesh { name = "WaterChunk_" + cx + "_" + cz };
                    mesh.indexFormat = verts.Count > 65000
                        ? UnityEngine.Rendering.IndexFormat.UInt32
                        : UnityEngine.Rendering.IndexFormat.UInt16;
                    mesh.SetVertices(verts);
                    mesh.SetNormals(norms);
                    mesh.SetColors(cols);
                    mesh.SetTriangles(tris, 0);
                    mesh.RecalculateBounds();
                    ExpandWaterBounds(mesh, amplitude);

                    CreateStaticWaterChunkObject("WaterChunk_" + cx + "_" + cz, parent, mesh, mat);
                }
            }

            // Outer horizon skirt connects seamlessly to the detailed grid perimeter out to the fog horizon.
            int perimVerts = 2 * (macroCols + macroRows);
            int remainingBudget = WaterMaxTotalVertices - totalVerticesBuilt;
            int allowedRings = perimVerts > 0 ? Mathf.Min(WaterHorizonRings, (remainingBudget / perimVerts) - 1) : 0;
            if (allowedRings >= 1)
            {
                BuildHorizonWaterSkirt(parent, mat, minX, domainMaxX, minZ, domainMaxZ,
                    macroCols, macroRows, macroSize, allowedRings, farSeaY, amplitude);
            }
        }

        static void BuildHorizonWaterSkirt(Transform parent, Material mat,
                                           float minX, float maxX, float minZ, float maxZ,
                                           int macroCols, int macroRows, float macroSize,
                                           int horizonRings, float farSeaY, float amplitude)
        {
            // Perimeter coordinates walk strictly along the outer coarse grid vertices (0 cracks).
            var innerPts = new List<Vector2>(2 * (macroCols + macroRows));
            for (int x = 0; x < macroCols; x++) innerPts.Add(new Vector2(minX + x * macroSize, minZ));
            for (int z = 0; z < macroRows; z++) innerPts.Add(new Vector2(maxX, minZ + z * macroSize));
            for (int x = macroCols; x > 0; x--) innerPts.Add(new Vector2(minX + x * macroSize, maxZ));
            for (int z = macroRows; z > 0; z--) innerPts.Add(new Vector2(minX, minZ + z * macroSize));

            int perim = innerPts.Count;
            if (perim < 4) return;

            float midX = 0.5f * (minX + maxX);
            float midZ = 0.5f * (minZ + maxZ);
            float extraReach = Mathf.Max(120f, WaterHorizonMargin - WaterDomainMargin);

            int ringCount = horizonRings + 1;
            var verts = new List<Vector3>(perim * ringCount);
            var norms = new List<Vector3>(perim * ringCount);
            var cols = new List<Color>(perim * ringCount);
            var tris = new List<int>(perim * horizonRings * 6);

            for (int r = 0; r < ringCount; r++)
            {
                float t = r / (float)horizonRings;
                float expand = extraReach * t * t;
                for (int i = 0; i < perim; i++)
                {
                    Vector2 p = innerPts[i];
                    float dx = p.x - midX;
                    float dz = p.y - midZ;
                    float len = Mathf.Sqrt(dx * dx + dz * dz);
                    float nx = len > 0.01f ? dx / len : 1f;
                    float nz = len > 0.01f ? dz / len : 0f;

                    float wx = p.x + nx * expand;
                    float wz = p.y + nz * expand;
                    float wy = r == 0 ? WaterSurface.BaseHeight(wx, wz) : farSeaY;
                    float calm = r == 0 ? WaterSurface.Calm(wx, wz) : 1f;

                    verts.Add(new Vector3(wx, wy, wz));
                    norms.Add(Vector3.up);
                    cols.Add(new Color(1f, 0f, 0f, calm));
                }
            }

            for (int r = 0; r < horizonRings; r++)
            {
                int row0 = r * perim;
                int row1 = (r + 1) * perim;
                for (int i = 0; i < perim; i++)
                {
                    int iNext = (i + 1) % perim;
                    int a = row0 + i;
                    int b = row0 + iNext;
                    int c = row1 + i;
                    int d = row1 + iNext;
                    AddUpwardTri(tris, verts, a, c, d);
                    AddUpwardTri(tris, verts, a, d, b);
                }
            }

            var mesh = new Mesh { name = "WaterHorizonSkirt" };
            mesh.indexFormat = verts.Count > 65000
                ? UnityEngine.Rendering.IndexFormat.UInt32
                : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            ExpandWaterBounds(mesh, amplitude);

            CreateStaticWaterChunkObject("WaterHorizonSkirt", parent, mesh, mat);
        }

        static void CreateStaticWaterChunkObject(string name, Transform parent, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.isStatic = true;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;
        }

        static int GetOrAddWaterVertex(int sx, int sz, float minX, float minZ, float fineStep,
                                       List<Vector3> verts, List<Vector3> norms, Dictionary<long, int> vertMap)
        {
            long key = ((long)sx << 32) | (uint)sz;
            int idx;
            if (vertMap.TryGetValue(key, out idx))
                return idx;

            float wx = minX + sx * fineStep;
            float wz = minZ + sz * fineStep;
            idx = AddWaterVertex(wx, wz, verts, norms);
            vertMap[key] = idx;
            return idx;
        }

        static int AddWaterVertex(float wx, float wz, List<Vector3> verts, List<Vector3> norms)
        {
            int idx = verts.Count;
            verts.Add(new Vector3(wx, WaterSurface.BaseHeight(wx, wz), wz));
            norms.Add(Vector3.up);
            return idx;
        }

        /// <summary>Vertex colour of the water: depth (R), shore foam (G), chocolate tint (B) and calm (A).</summary>
        static Color WaterVertexColor(float wx, float wz, TrackField field,
                                      List<Vector3> centers, List<Vector3> rights,
                                      System.Func<int, float, float> lat, float half,
                                      List<WaterObstacleZone> obstacles,
                                      bool hasChocoMouth, Vector2 chocoMouthXZ, float chocoMouthRadius)
        {
            float calm = WaterSurface.Calm(wx, wz);

            float distToCenter;
            float unusedY;
            int nearestWp;
            field.QueryTrack(wx, wz, out distToCenter, out unusedY, out nearestWp);

            Vector3 wpPos = centers[nearestWp];
            Vector3 wpRight = rights[nearestWp];
            float sideSign = ((wx - wpPos.x) * wpRight.x + (wz - wpPos.z) * wpRight.z) >= 0f ? 1f : -1f;
            float localWallDist = Mathf.Abs(lat(nearestWp, sideSign * (half + 2.0f)));

            // Depth (R: 0 shallow turquoise -> 1 deep teal) and shore foam (G: 0 clear -> 1 foam rim).
            float distToWall = Mathf.Abs(distToCenter - localWallDist);
            float depth;
            if (distToCenter < localWallDist)
            {
                float clearWall = localWallDist - distToCenter;
                depth = Mathf.Lerp(0.12f, 0.86f, WaterSmoothStep(0.4f, 6.2f, clearWall));
            }
            else
            {
                depth = Mathf.Lerp(0.10f, 1.00f, WaterSmoothStep(2.0f, 24.0f, distToCenter - localWallDist));
            }

            float foam = 1f - WaterSmoothStep(0.2f, 3.6f, distToWall);

            // Shallow halo and shore foam around offshore islands, piers, docks and cliffs.
            for (int i = 0; i < obstacles.Count; i++)
            {
                WaterObstacleZone oz = obstacles[i];
                float dx = wx < oz.MinX ? (oz.MinX - wx) : (wx > oz.MaxX ? (wx - oz.MaxX) : 0f);
                float dz = wz < oz.MinZ ? (oz.MinZ - wz) : (wz > oz.MaxZ ? (wz - oz.MaxZ) : 0f);
                float d2 = dx * dx + dz * dz;
                if (d2 >= WaterPropShallowWidth * WaterPropShallowWidth) continue;

                float d = Mathf.Sqrt(d2);
                float obsDepth = WaterSmoothStep(0.5f, WaterPropShallowWidth, d);
                if (obsDepth < depth) depth = obsDepth;
                float obsFoam = 1f - WaterSmoothStep(0.3f, WaterPropFoamWidth, d);
                if (obsFoam > foam) foam = obsFoam;
            }

            // Optional Choco Rapids chocolate river mouth inflow tint (vertex color B).
            float chocoAccent = 0f;
            if (hasChocoMouth && chocoMouthRadius > 0.1f)
            {
                float mdx = wx - chocoMouthXZ.x;
                float mdz = wz - chocoMouthXZ.y;
                float md = Mathf.Sqrt(mdx * mdx + mdz * mdz);
                if (md < chocoMouthRadius)
                    chocoAccent = 0.72f * (1f - WaterSmoothStep(4f, chocoMouthRadius, md));
            }

            return new Color(Mathf.Clamp01(depth), Mathf.Clamp01(foam), Mathf.Clamp01(chocoAccent), calm);
        }

        static void AddUpwardTri(List<int> tris, List<Vector3> verts, int i0, int i1, int i2)
        {
            Vector3 a = verts[i0];
            Vector3 b = verts[i1];
            Vector3 c = verts[i2];
            float crossY = (b.z - a.z) * (c.x - a.x) - (b.x - a.x) * (c.z - a.z);
            if (crossY >= 0f)
            {
                tris.Add(i0); tris.Add(i1); tris.Add(i2);
            }
            else
            {
                tris.Add(i0); tris.Add(i2); tris.Add(i1);
            }
        }

        static float WaterSmoothStep(float edge0, float edge1, float x)
        {
            if (edge1 <= edge0) return x >= edge1 ? 1f : 0f;
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }
    }
}
