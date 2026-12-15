using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>Everything the race needs to know about a freshly generated track.</summary>
    public class BuiltTrack
    {
        public TrackDefinition Definition;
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

            // Rotate the loop so index 0 lands on the straightest stretch. Everything downstream
            // (start line, grid, checkpoints, the protected start zone) is anchored to index 0, and
            // if that falls on a hairpin the grid wraps around the corner into the arch and the
            // guard wall instead of lining up behind the line.
            int straightest = FindStraightestIndex(centers);
            if (straightest > 0)
            {
                var rotated = new List<Vector3>(n);
                for (int i = 0; i < n; i++) rotated.Add(centers[(i + straightest) % n]);
                centers = rotated;
            }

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
                if (stylizedTerrain || stylizedWater)
                {
                    var groundMr = ground.GetComponent<MeshRenderer>();
                    if (groundMr != null) groundMr.enabled = false;
                }
            }

            Material roadMat = sky
                ? MatFactory.Solid(new Color(0.96f, 0.97f, 1f), 0.08f)
                : MatFactory.Solid(def.Road, 0.18f);
            var roadGo = Build.MeshObject("Road", surfaces,
                Ribbon(lat, centers, rights, -half, half, 0.02f, 5f), roadMat, true);
            if (stylizedWater || stylizedSky)
            {
                // Keep Road collider intact for boat/plane physics; stylized water ribbon or cumulus
                // cloud deck renders visually in its place.
                var roadMr = roadGo.GetComponent<MeshRenderer>();
                if (roadMr != null) roadMr.enabled = false;
            }

            // Opaque cloud deck: translucent shoulders under translucent walls flicker-fought on
            // mobile GPUs (transparent sort order is unstable). Boat shoulders are open water.
            Material shoulderMat;
            if (sky) shoulderMat = MatFactory.Solid(new Color(0.93f, 0.95f, 1f), 0.06f);
            else if (water) shoulderMat = MatFactory.Solid(Palette.Darker(def.Road, 0.15f), 0.65f);
            else shoulderMat = MatFactory.Solid(def.Ground, 0.1f);
            var shoulderL = Build.MeshObject("Shoulder_L", surfaces,
                Ribbon(lat, centers, rights, -half - 26f, -half, -0.12f, 8f), shoulderMat, true);
            var shoulderR = Build.MeshObject("Shoulder_R", surfaces,
                Ribbon(lat, centers, rights, half, half + 26f, -0.12f, 8f), shoulderMat, true);
            if (!sky)
            {
                shoulderL.AddComponent<OffRoadSurface>();
                shoulderR.AddComponent<OffRoadSurface>();
            }
            if (stylizedTerrain || stylizedWater || stylizedSky)
            {
                // Keep shoulder colliders and OffRoadSurface physics intact, while hiding the
                // flat monochrome ribbons so stylized terrain, water or cloud decks show cleanly.
                var mrL = shoulderL.GetComponent<MeshRenderer>();
                var mrR = shoulderR.GetComponent<MeshRenderer>();
                if (mrL != null) mrL.enabled = false;
                if (mrR != null) mrR.enabled = false;
            }

            var edgeL = Build.MeshObject("EdgeLine_L", surfaces,
                Ribbon(lat, centers, rights, -half + 0.15f, -half + 0.75f, 0.06f, 4f),
                MatFactory.Solid(def.EdgeLine, 0.3f), false);
            var edgeR = Build.MeshObject("EdgeLine_R", surfaces,
                Ribbon(lat, centers, rights, half - 0.75f, half - 0.15f, 0.06f, 4f),
                MatFactory.Solid(def.EdgeLine, 0.3f), false);
            if (stylizedWater || stylizedSky)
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
                    MatFactory.Solid(def.EdgeLine, 0.3f), false);
                var dashR = Build.MeshObject("LaneDash_R", surfaces,
                    DashedRibbon(lat, centers, rights, lane - 0.25f, lane + 0.25f, 0.06f, 4, 3),
                    MatFactory.Solid(def.EdgeLine, 0.3f), false);
                if (stylizedWater || stylizedSky)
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
                    MatFactory.Solid(def.EdgeLine, 0.3f), false);
            }

            // Alternating curb blocks read instantly as "edge of the road" (clouds and water don't
            // have curbs — the boat channel is marked by its foam edge lines instead).
            if (!sky && !water)
            {
                Build.MeshObject("Curb_A", surfaces,
                    DashedRibbon(lat, centers, rights, -half - 1.1f, -half, 0.10f, 2, 2),
                    MatFactory.Solid(def.Curb, 0.25f), false);
                Build.MeshObject("Curb_B", surfaces,
                    DashedRibbon(lat, centers, rights, half, half + 1.1f, 0.10f, 2, 2),
                    MatFactory.Solid(def.Curb, 0.25f), false);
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
            BuildStartLine(result, centers, rights, 0, def);

            // ---- checkpoints ---------------------------------------------------------------
            var cpRoot = Build.Empty("Checkpoints", result.Root).transform;
            int stride = Mathf.Max(1, n / CheckpointCount);
            for (int c = 0; c < CheckpointCount; c++)
            {
                int idx = (c * stride) % n;
                Vector3 pos = centers[idx] + Vector3.up * 2.6f;
                Quaternion rot = Quaternion.LookRotation(Vector3.Cross(rights[idx], Vector3.up), Vector3.up);
                var go = Build.TriggerBox("Checkpoint_" + c, cpRoot, pos, new Vector3(def.Width + 8f, 6f, 2.5f), rot);
                go.transform.localPosition = pos;
                var cp = go.AddComponent<Checkpoint>();
                cp.Index = c;
                cp.WaypointIndex = idx;
                cp.IsFinishLine = c == 0;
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
                result.ObstacleWaypoints.Add(i % n);

            // ---- shortcut ----------------------------------------------------------------------
            BuildShortcut(result, centers, rights, def);

            // ---- visual terrain (non-Classic land tracks; slab + shoulder colliders stay intact)
            if (stylizedTerrain)
                TrackTerrain.Build(surfaces, def, centers, result.ShortcutPoints, rights);

            // ---- scenery ----------------------------------------------------------------------
            TrackDecorator.Decorate(result, centers, rights);

            Vector3 sum = Vector3.zero;
            for (int i = 0; i < n; i++) sum += centers[i];
            result.Center = sum / n;

            return result;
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
            int idx0 = 0;
            for (int i = 0; i < 5; i++)
            {
                int back = 4 + i * 3;                     // ~3 samples ≈ 9 m between rows
                int idx = ((idx0 - back) % n + n) % n;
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
            var dirt = Build.MeshObject("DirtPath", root,
                OpenRibbon(path, pathRights, -3.6f, 3.6f, 0.05f, 5f),
                MatFactory.Solid(Palette.Darker(def.Ground, 0.45f), 0.08f), true);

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
        static Mesh OpenRibbon(List<Vector3> centers, List<Vector3> rights, float from, float to, float yOffset, float uvScale)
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
                         float offset, float height, bool faceRight)
        {
            int n = centers.Count;
            var verts = new Vector3[n * 2];
            var uvs = new Vector2[n * 2];
            var tris = new int[n * 6];

            float dist = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector3 basePos = centers[i] + rights[i] * lat(i, offset);
                verts[i * 2] = basePos;
                verts[i * 2 + 1] = basePos + Vector3.up * height;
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
    }
}
