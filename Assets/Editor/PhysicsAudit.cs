using System.Collections.Generic;
using System.Text;
using CartoonRacer;
using UnityEditor;
using UnityEngine;

namespace CartoonRacerEditor
{
    /// <summary>
    /// Headless physics regression audit, run via:
    /// Unity.exe -batchmode -quit -executeMethod CartoonRacerEditor.PhysicsAudit.Run
    /// Builds every campaign level in edit mode and verifies, with the real physics engine:
    ///   A) every spawn slot is free of scenery,
    ///   B) everything that must be solid has a non-trigger collider,
    ///   C) a car-sized body fired at the boundary walls cannot tunnel through,
    ///   D) no track ribbon folds over itself (the "invisible wall" class of bug).
    /// Exits 0 when clean, 2 when any check fails.
    /// </summary>
    public static class PhysicsAudit
    {
        static int _failures;
        static StringBuilder _report;

        // Objects that must carry at least one SOLID (non-trigger) collider when present.
        static readonly string[] MustBeSolid =
        {
            "FencePost", "FenceRail", "Trunk", "ChocolateRock", "GumDrop", "Machine", "Bollard",
            "Stick", "CandyCane", "RollingBoulder", "MovingWall", "FallingCrate", "Buoy",
            "FloatingLog", "BreakableBarrier", "Wall_L", "Wall_R", "Floor", "Sand",
            // Phase 8 environment props that racers can hit.
            "Bale", "Cart", "Crystal",
            // Scenery kit solid landmarks and sandstone formations.
            "MesaButte", "StoneArch",
            // Tigris Riverside houses, bridge piers and market stalls.
            "BaghdadiHouse", "BridgePier", "MarketStall"
        };

        public static void Run()
        {
            _failures = 0;
            _report = new StringBuilder("\n===== PHYSICS AUDIT =====\n");

            var previousSim = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;

            try
            {
                for (int i = 0; i < Levels.All.Length; i++)
                    AuditLevel(i);
            }
            finally
            {
                Physics.simulationMode = previousSim;
            }

            _report.AppendLine(_failures == 0
                ? "RESULT: ALL CHECKS PASSED"
                : "RESULT: " + _failures + " FAILURES");
            Debug.Log(_report.ToString());

            if (_failures > 0) EditorApplication.Exit(2);
        }

        static void AuditLevel(int index)
        {
            var level = Levels.All[index];
            var def = level.MakeDef();
            var root = new GameObject("AuditRoot_" + index);
            var line = new StringBuilder();
            line.Append("L").Append((index + 1).ToString("00")).Append(" ").Append(level.Name).Append(": ");

            try
            {
                List<Pose> spawns;
                float wallLateralLimit;
                Vector3 wallTestOrigin, wallTestDir;
                BuiltTrack track = null;

                if (level.Battle)
                {
                    var arena = ArenaBuilder.Generate(def, root.transform);
                    spawns = arena.Spawns;
                    wallTestOrigin = arena.Center + Vector3.up * (def.Vehicle == VehicleType.Plane ? 6f : 1f);
                    wallTestDir = Vector3.forward;
                    wallLateralLimit = arena.Radius + 6f;
                }
                else
                {
                    track = TrackBuilder.Generate(def, root.transform);
                    var obstacles = root.AddComponent<ObstacleManager>();
                    obstacles.BuildFor(track);

                    spawns = track.StartGrid;
                    int wp = 30;
                    float height = def.Vehicle == VehicleType.Plane ? 5f : 1f;
                    wallTestOrigin = track.Waypoints.Point(wp) + Vector3.up * height;
                    wallTestDir = track.Waypoints.Right(wp);
                    wallLateralLimit = 12f + def.Width * 0.5f;   // wall sits at half+2
                }

                Physics.SyncTransforms();
                if (track != null) CheckCourse(track, line);

                // ---- A: spawn clearance ------------------------------------------------------
                int blockedSpawns = 0;
                var blockers = new StringBuilder();
                foreach (var pose in spawns)
                {
                    var hits = Physics.OverlapBox(pose.position + pose.rotation * new Vector3(0f, 1.05f, 0f),
                        new Vector3(0.9f, 0.62f, 2.15f), pose.rotation, ~0, QueryTriggerInteraction.Ignore);
                    foreach (var h in hits)
                    {
                        // The floor/road directly under a slot is expected on sloped ground only.
                        if (h.name == "Road" || h.name == "Floor" || h.name.StartsWith("Shoulder")) continue;
                        blockedSpawns++;
                        blockers.Append(h.name).Append(" ");
                    }
                }
                Check(line, blockedSpawns == 0, "spawns", "blocked by: " + blockers);

                // ---- B: solid collider audit -------------------------------------------------
                var missing = new StringBuilder();
                int missingCount = 0;
                foreach (var tr in root.GetComponentsInChildren<Transform>())
                {
                    if (System.Array.IndexOf(MustBeSolid, tr.name) < 0) continue;
                    bool solid = false;
                    foreach (var col in tr.GetComponentsInChildren<Collider>())
                        if (!col.isTrigger) { solid = true; break; }
                    if (!solid)
                    {
                        missingCount++;
                        if (missingCount <= 4) missing.Append(tr.name).Append(" ");
                    }
                }
                Check(line, missingCount == 0, "solids", missingCount + " missing: " + missing);

                // ---- C: ballistic wall test --------------------------------------------------
                var bullet = CreateTestCar(wallTestOrigin, wallTestDir);
                bullet.linearVelocity = wallTestDir * 40f;
                for (int s = 0; s < 90; s++) Physics.Simulate(0.02f);
                float travelled = Vector3.Dot(bullet.position - wallTestOrigin, wallTestDir);
                Check(line, travelled < wallLateralLimit, "wall-stop",
                    "car tunnelled " + travelled.ToString("F1") + "m (limit " + wallLateralLimit.ToString("F1") + ")");
                Object.DestroyImmediate(bullet.gameObject);

                // ---- D: ribbon fold audit ----------------------------------------------------
                if (track != null)
                {
                    int folds = 0;
                    var roadTr = root.transform.Find(track.Root.name) != null ? null : track.Root.Find("Surfaces/Road");
                    if (roadTr == null) roadTr = FindDeep(root.transform, "Road");
                    var mf = roadTr != null ? roadTr.GetComponent<MeshFilter>() : null;
                    if (mf != null && mf.sharedMesh != null)
                    {
                        var verts = mf.sharedMesh.vertices;
                        int n = verts.Length / 2;
                        for (int i = 0; i < n; i++)
                        {
                            int j = (i + 1) % n;
                            Vector3 centreDir = track.Waypoints.Point(j) - track.Waypoints.Point(i);
                            Vector3 leftDir = verts[j * 2] - verts[i * 2];
                            Vector3 rightDir = verts[j * 2 + 1] - verts[i * 2 + 1];
                            centreDir.y = 0f; leftDir.y = 0f; rightDir.y = 0f;
                            if (Vector3.Dot(leftDir, centreDir) < -0.01f) folds++;
                            if (Vector3.Dot(rightDir, centreDir) < -0.01f) folds++;
                        }
                    }
                    Check(line, folds == 0, "folds", folds + " folded road quads");
                }
                else
                {
                    line.Append("folds:n/a ");
                }

                // ---- E: drivable corridor ----------------------------------------------------
                // Walks the whole lap sweeping a box the size of THIS level's vehicle across the
                // road. If no lateral offset is clear at some waypoint, that corner is closed —
                // which is invisible to the fold check when the blocker is scenery or a wall that
                // was pulled inwards. Wide vehicles (tanks, planes) fail here long before cars do.
                if (track != null)
                {
                    Vector3 half; float rideY;
                    VehicleBox(def.Vehicle, out half, out rideY);

                    var wp = track.Waypoints;
                    int n = wp.Count;
                    int blocked = 0;
                    int firstBlocked = -1;
                    float narrowest = 999f;
                    var culprits = new StringBuilder();

                    for (int i = 0; i < n; i++)
                    {
                        Vector3 c = wp.Point(i);
                        Vector3 right = wp.Right(i);
                        Vector3 fwd = wp.Forward(i);
                        if (fwd.sqrMagnitude < 0.001f) continue;
                        Quaternion rot = Quaternion.LookRotation(fwd, Vector3.up);
                        float lane = wp.Width * 0.5f - half.x;
                        if (lane <= 0f) continue;

                        int free = 0;
                        const float step = 0.5f;
                        for (float o = -lane; o <= lane; o += step)
                        {
                            Vector3 p = c + right * o + Vector3.up * (rideY + half.y);
                            if (!Physics.CheckBox(p, half, rot, ~0, QueryTriggerInteraction.Ignore)) free++;
                        }

                        float freeWidth = free * step;
                        if (freeWidth < narrowest) narrowest = freeWidth;

                        if (free == 0)
                        {
                            blocked++;
                            if (firstBlocked < 0)
                            {
                                firstBlocked = i;
                                var hits = Physics.OverlapBox(c + Vector3.up * (rideY + half.y), half, rot,
                                    ~0, QueryTriggerInteraction.Ignore);
                                for (int h = 0; h < hits.Length && h < 4; h++)
                                    culprits.Append(hits[h].name).Append(" ");
                            }
                        }
                    }

                    Check(line, blocked == 0, "corridor",
                        blocked + " blocked wp (first " + firstBlocked + " by: " + culprits + ")");
                    line.Append("[gap ").Append(narrowest.ToString("F1")).Append("m] ");
                }
            }
            catch (System.Exception e)
            {
                _failures++;
                line.Append("EXCEPTION: ").Append(e.Message);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }

            _report.AppendLine(line.ToString());
        }

        /// <summary>Half-extents and ride height of each vehicle, matching CarFactory's colliders.</summary>
        static void VehicleBox(VehicleType vehicle, out Vector3 half, out float rideY)
        {
            switch (vehicle)
            {
                case VehicleType.Plane:
                    half = new Vector3(2.45f, 0.55f, 2.2f); rideY = 4.6f; break;
                case VehicleType.Boat:
                    half = new Vector3(0.95f, 0.5f, 2.25f); rideY = 1.15f; break;
                case VehicleType.Speedboat:
                    half = new Vector3(0.75f, 0.45f, 2.55f); rideY = 1.05f; break;
                case VehicleType.Bike:
                    half = new Vector3(0.4f, 0.6f, 1.7f); rideY = 0.85f; break;
                case VehicleType.Tank:
                    half = new Vector3(1.25f, 0.7f, 2.2f); rideY = 0.95f; break;
                default:
                    half = new Vector3(0.9f, 0.5f, 2.0f); rideY = 0.9f; break;
            }
        }

        static void CheckCourse(BuiltTrack track, StringBuilder line)
        {
            var def = track.Definition;
            var wp = track.Waypoints;
            if (def.AuthoredStart)
            {
                bool ready = Vector3.Distance(wp.Point(0), def.ControlPoints[0]) < .05f;
                foreach (var slot in track.StartGrid)
                    ready &= Vector3.Angle(slot.rotation * Vector3.right, wp.Right(0)) <= 12f;
                Check(line, ready, "start", "start moved or grid bends");
            }
            if (!def.HasOverpass) return;

            int upper = -1, lower = -1;
            float best = 30 * 30;
            for (int i = 0; i < wp.Count; i++)
            {
                for (int j = i + 35; j <= i + wp.Count - 35; j++)
                {
                    Vector3 d = wp.Point(i) - wp.Point(j);
                    if (d.y < 3.5f) continue;
                    float dist = d.x * d.x + d.z * d.z;
                    if (dist >= best) continue;
                    best = dist;
                    upper = i;
                    lower = wp.Wrap(j);
                }
            }
            int supports = 0;
            foreach (Transform part in track.Root.GetComponentsInChildren<Transform>())
                if (part.name == "Pier" && part.parent.name == "Overpass") supports++;
            Check(line, upper >= 0 && supports == 4, "piers", "missing deck or supports");
            if (upper < 0) return;
            var field = new TrackField(def, wp.Points, null, 48f);
            var walls = new[] { FindDeep(track.Root, "Wall_L"), FindDeep(track.Root, "Wall_R") };
            bool clear = true, correct = true;
            foreach (int branch in new[] { upper, lower })
            {
                for (int i = -6; i <= 6; i++)
                {
                    int index = wp.Wrap(branch + i);
                    Vector3 point = wp.Point(index);
                    // Respawning three samples ahead at a lateral offset must stay on this branch.
                    int found = wp.NearestIndex(point + Vector3.up * 1.2f + wp.Right(index) * 3f, wp.Wrap(index - 3), 20);
                    correct &= Mathf.Abs(found - index) <= 1;
                    if (branch == lower)
                    {
                        field.QueryTrack(point.x, point.z, out _, out float ground, out _);
                        clear &= ground < point.y + .3f;
                    }
                    foreach (var wall in walls)
                    {
                        if (wall == null) { clear = false; continue; }
                        var ray = new Ray(point + Vector3.up, wp.Forward(index));
                        if (wall.GetComponent<Collider>().Raycast(ray, out _, 5f)) clear = false;
                    }
                }
            }
            Check(line, clear && wp.Point(upper).y - wp.Point(lower).y > 6, "bridge", "blocked crossing");
            Check(line, correct, "branch", "reset switched roads");
        }

        static void Check(StringBuilder line, bool ok, string label, string failDetail)
        {
            if (ok)
            {
                line.Append(label).Append(":OK ");
            }
            else
            {
                _failures++;
                line.Append(label).Append(":FAIL(").Append(failDetail.Trim()).Append(") ");
            }
        }

        /// <summary>A car-shaped continuous-collision rigidbody used as the tunneling probe.</summary>
        static Rigidbody CreateTestCar(Vector3 position, Vector3 forward)
        {
            var go = new GameObject("AuditTestCar");
            go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward, Vector3.up));
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0f, 0f);
            box.size = new Vector3(1.7f, 0.8f, 3.9f);
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 950f;
            rb.useGravity = false;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            return rb;
        }

        static Transform FindDeep(Transform root, string name)
        {
            foreach (var tr in root.GetComponentsInChildren<Transform>())
                if (tr.name == name) return tr;
            return null;
        }
    }
}
