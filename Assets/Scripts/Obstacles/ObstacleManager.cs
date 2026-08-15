using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Populates a generated track with hazards. Each obstacle gets a warning sign a few car
    /// lengths earlier so nothing feels unfair, and every type is re-skinned per track theme.
    /// </summary>
    public class ObstacleManager : MonoBehaviour
    {
        Transform _root;
        WaypointTrack _wp;
        readonly List<GameObject> _spawned = new List<GameObject>();

        /// <summary>XZ clearance from every centre-line point — see TrackDecorator.ClearOfRoad.</summary>
        bool ClearOfRoad(Vector3 p, float margin)
        {
            if (_wp == null) return true;
            float m2 = margin * margin;
            var pts = _wp.Points;
            for (int i = 0; i < pts.Count; i++)
            {
                float dx = p.x - pts[i].x;
                float dz = p.z - pts[i].z;
                if (dx * dx + dz * dz < m2) return false;
            }
            return true;
        }

        public void BuildFor(BuiltTrack track)
        {
            Clear();
            if (track == null || track.Waypoints == null) return;

            _root = Build.Empty("Obstacles", transform).transform;
            var wp = track.Waypoints;
            _wp = wp;
            var def = track.Definition;
            float half = wp.Width * 0.5f;

            for (int i = 0; i < track.ObstacleWaypoints.Count; i++)
            {
                int index = track.ObstacleWaypoints[i];
                Vector3 center = wp.Point(index);
                Vector3 right = wp.Right(index);
                Vector3 forward = wp.Forward(index);

                string label = "!";

                if (def.Vehicle == VehicleType.Plane)
                {
                    // Airborne hazards only — ground clutter is irrelevant at flight height.
                    switch (i % 3)
                    {
                        case 0: Balloon(center, right, half); break;
                        case 1: BoostRing(center, right, forward); break;
                        default: BalloonCluster(center, right, half); break;
                    }
                    continue;   // signs live at ground level; pilots cannot read them
                }

                if (def.Vehicle.IsWater())
                {
                    switch (i % 4)
                    {
                        case 0: Buoys(center, right, half); label = "BUOYS"; break;
                        case 1: FloatingLog(center, right, forward, half); label = "LOG"; break;
                        case 2: Whirlpool(center, right, half); label = "SWIRL"; break;
                        default: SpeedRamp(center, right, forward, def); label = "BOOST"; break;
                    }
                    WarningSign(wp, index - 7, half, label, i % 4 == 3);
                    continue;
                }

                if (def.Vehicle == VehicleType.Bike)
                {
                    // Street-furniture hazards only — the heavy crushers would flatten a
                    // featherweight two-wheeler in one hit.
                    switch (i % 6)
                    {
                        case 0: Cones(center, right, forward, half, def); label = "CONES"; break;
                        case 1: Puddle(center, right, half, def); label = "SLIP"; break;
                        case 2: Ramp(center, right, forward, def); label = "JUMP"; break;
                        case 3: Boulder(center, right, half, def); label = "ROCKS"; break;
                        case 4: Barrier(center, right, forward, half, def); label = "SMASH"; break;
                        default: SpeedRamp(center, right, forward, def); label = "BOOST"; break;
                    }
                    WarningSign(wp, index - 7, half, label, i % 6 == 5);
                    continue;
                }

                int kind = i % 10;
                switch (kind)
                {
                    case 0: Boulder(center, right, half, def); label = "ROCKS"; break;
                    case 1: Hammer(center, right, forward, half, def); label = "SMASH"; break;
                    case 2: MovingWall(center, right, forward, half, def); label = "WALL"; break;
                    case 3: Puddle(center, right, half, def); label = "SLIP"; break;
                    case 4: Ramp(center, right, forward, def); label = "JUMP"; break;
                    case 5: FallingCrate(center, right, def); label = "FALL"; break;
                    case 6: Cones(center, right, forward, half, def); label = "CONES"; break;
                    case 7: Barrier(center, right, forward, half, def); label = "SMASH"; break;
                    case 8: SpeedRamp(center, right, forward, def); label = "BOOST"; break;
                    default: Fan(center, right, forward, half, def); label = "WIND"; break;
                }

                WarningSign(wp, index - 7, half, label, kind == 8);
            }

            // The resident monster: naps beside the halfway point, lunges across the road.
            // Sky levels skip it — it cannot reach the planes.
            if (def.Vehicle != VehicleType.Plane)
                MonsterBuilder.Create(_root, wp, wp.Wrap(wp.Count / 2));
        }

        // ---- airborne hazards -------------------------------------------------------------
        const float FlightHeight = 4.6f;

        void Balloon(Vector3 center, Vector3 right, float half)
        {
            var go = Root("Balloon", center + right * Random.Range(-half * 0.4f, half * 0.4f)
                                    + Vector3.up * FlightHeight);
            Color c = Random.value > 0.5f ? new Color(1f, 0.45f, 0.55f) : new Color(0.45f, 0.75f, 1f);
            Build.Part("Body", PrimitiveType.Sphere, go.transform, Vector3.zero,
                new Vector3(2.4f, 2.8f, 2.4f), MatFactory.Glow(c, 0.9f));
            Build.Part("Knot", PrimitiveType.Sphere, go.transform, new Vector3(0f, -1.55f, 0f),
                new Vector3(0.35f, 0.35f, 0.35f), MatFactory.Solid(Palette.Darker(c, 0.3f), 0.4f));

            var col = go.AddComponent<SphereCollider>();
            col.radius = 1.5f;
            col.isTrigger = true;
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;

            var bob = go.AddComponent<MovingObstacle>();
            bob.PointA = go.transform.position + Vector3.up * 0.9f;
            bob.PointB = go.transform.position - Vector3.up * 0.9f;
            bob.Speed = Random.Range(2f, 3.5f);
            bob.Phase = Random.value;

            var knock = go.AddComponent<HazardImpulse>();
            knock.Force = 10f;
            knock.SlowSeconds = 0.9f;
        }

        void BalloonCluster(Vector3 center, Vector3 right, float half)
        {
            Balloon(center - right * (half * 0.3f), right, half * 0.3f);
            Balloon(center + right * (half * 0.35f), right, half * 0.3f);
        }

        /// <summary>A glowing ring at flight height — fly through the middle for a free boost.</summary>
        void BoostRing(Vector3 center, Vector3 right, Vector3 forward)
        {
            var go = Root("BoostRing", center + Vector3.up * FlightHeight);
            go.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);

            const int segments = 10;
            const float radius = 2.5f;
            for (int s = 0; s < segments; s++)
            {
                float a = s / (float)segments * Mathf.PI * 2f;
                Build.Part("Seg" + s, PrimitiveType.Cube, go.transform,
                    new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f),
                    new Vector3(0.5f, 0.5f, 0.3f), MatFactory.Glow(Palette.Boost, 1.8f),
                    new Vector3(0f, 0f, a * Mathf.Rad2Deg));
            }

            var col = go.AddComponent<SphereCollider>();
            col.radius = radius * 0.75f;
            col.isTrigger = true;
            var pad = go.AddComponent<BoostPad>();
            pad.BoostSeconds = 1.4f;
        }

        // ---- water hazards ----------------------------------------------------------------
        void Buoys(Vector3 center, Vector3 right, float half)
        {
            for (int i = -1; i <= 1; i++)
            {
                var go = Root("Buoy", center + right * (i * half * 0.4f) + Vector3.up * 0.9f);
                Build.Part("Float", PrimitiveType.Sphere, go.transform, Vector3.zero,
                    new Vector3(1.2f, 1.0f, 1.2f), MatFactory.Solid(new Color(0.95f, 0.3f, 0.25f), 0.5f));
                Build.Part("Stripe", PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.1f, 0f),
                    new Vector3(1.25f, 0.12f, 1.25f), MatFactory.Solid(Color.white, 0.5f));
                Build.Part("Lamp", PrimitiveType.Sphere, go.transform, new Vector3(0f, 0.75f, 0f),
                    new Vector3(0.35f, 0.35f, 0.35f), MatFactory.Glow(Palette.Gold, 1.5f));

                var col = go.AddComponent<SphereCollider>();
                col.radius = 0.85f;
                col.isTrigger = true;
                var solidBuoy = go.AddComponent<SphereCollider>();
                solidBuoy.radius = 0.6f;
                var rb = go.AddComponent<Rigidbody>();
                rb.isKinematic = true;

                var bob = go.AddComponent<MovingObstacle>();
                bob.PointA = go.transform.position + Vector3.up * 0.25f;
                bob.PointB = go.transform.position - Vector3.up * 0.15f;
                bob.Speed = Random.Range(2.5f, 4f);
                bob.Phase = Random.value;

                go.AddComponent<HazardImpulse>().Force = 6f;
            }
        }

        void FloatingLog(Vector3 center, Vector3 right, Vector3 forward, float half)
        {
            var go = Root("FloatingLog", center + Vector3.up * 0.75f);
            go.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
            Build.Part("Log", PrimitiveType.Cylinder, go.transform, Vector3.zero,
                new Vector3(1.1f, half * 0.45f, 1.1f), MatFactory.Solid(new Color(0.5f, 0.35f, 0.2f), 0.2f),
                new Vector3(0f, 0f, 90f));
            Build.Part("Ring1", PrimitiveType.Cylinder, go.transform, new Vector3(half * 0.2f, 0f, 0f),
                new Vector3(1.2f, 0.1f, 1.2f), MatFactory.Solid(new Color(0.38f, 0.26f, 0.15f), 0.2f),
                new Vector3(0f, 0f, 90f));

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(half * 0.9f, 1.1f, 1.1f);
            col.isTrigger = true;
            var solidLog = go.AddComponent<BoxCollider>();
            solidLog.size = new Vector3(half * 0.78f, 0.9f, 0.9f);
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;

            var mover = go.AddComponent<MovingObstacle>();
            mover.PointA = center + Vector3.up * 0.75f - right * (half * 0.45f);
            mover.PointB = center + Vector3.up * 0.75f + right * (half * 0.45f);
            mover.Speed = Random.Range(2.2f, 3.4f);
            mover.Phase = Random.value;

            var knock = go.AddComponent<HazardImpulse>();
            knock.Force = 8f;
            knock.SlowSeconds = 1.0f;
        }

        void Whirlpool(Vector3 center, Vector3 right, float half)
        {
            var go = Root("Whirlpool", center + right * Random.Range(-half * 0.3f, half * 0.3f) + Vector3.up * 0.05f);
            Build.Part("Disc", PrimitiveType.Cylinder, go.transform, Vector3.zero,
                new Vector3(5.5f, 0.03f, 5.5f), MatFactory.Solid(new Color(0.12f, 0.25f, 0.45f), 0.8f));
            var spokes = Build.Empty("Spokes", go.transform);
            for (int s = 0; s < 3; s++)
                Build.Part("Spoke" + s, PrimitiveType.Cube, spokes.transform, Vector3.up * 0.03f,
                    new Vector3(4.6f, 0.03f, 0.5f), MatFactory.Solid(new Color(0.6f, 0.8f, 1f), 0.9f),
                    new Vector3(0f, s * 60f, 0f));
            var spin = spokes.AddComponent<RotatingObstacle>();
            spin.Axis = Vector3.up;
            spin.DegreesPerSecond = 160f;

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(5f, 2.5f, 5f);
            col.center = new Vector3(0f, 1.2f, 0f);
            col.isTrigger = true;

            var zone = go.AddComponent<SlowZone>();
            zone.Multiplier = 0.55f;
            zone.Duration = 1.1f;
        }

        public void Clear()
        {
            _spawned.Clear();
            if (_root != null) Build.SafeDestroy(_root.gameObject);
            _root = null;
        }

        GameObject Root(string name, Vector3 position)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            go.transform.position = position;
            _spawned.Add(go);
            return go;
        }

        // ==============================================================================
        void Boulder(Vector3 center, Vector3 right, float half, TrackDefinition def)
        {
            // Craggy rock grey, not tan: a smooth warm dome mid-road read as a roundabout island.
            var go = Root("RollingBoulder", center + Vector3.up * 2.0f);
            Color rock = new Color(0.42f, 0.42f, 0.47f);
            Build.Part("Rock", PrimitiveType.Sphere, go.transform, Vector3.zero,
                new Vector3(4.0f, 4.0f, 4.0f), MatFactory.Solid(rock, 0.1f));
            Build.Part("Speckle", PrimitiveType.Sphere, go.transform, new Vector3(0.9f, 0.9f, 0.6f),
                new Vector3(1.2f, 1.2f, 1.2f), MatFactory.Solid(Palette.Lighter(rock, 0.25f), 0.1f));
            Build.Part("Speckle2", PrimitiveType.Sphere, go.transform, new Vector3(-0.8f, -0.4f, 1.0f),
                new Vector3(1.5f, 1.5f, 1.5f), MatFactory.Solid(Palette.Darker(rock, 0.25f), 0.1f));
            Build.Part("Speckle3", PrimitiveType.Sphere, go.transform, new Vector3(0.2f, -1.1f, -1.0f),
                new Vector3(1.0f, 1.0f, 1.0f), MatFactory.Solid(Palette.Lighter(rock, 0.15f), 0.1f));

            var col = go.AddComponent<SphereCollider>();
            col.radius = 2.0f;
            col.isTrigger = true;
            // Solid core inside the shove-trigger: the knock hits first, but a car that keeps
            // pushing meets real rock instead of sliding through the mesh.
            var solid = go.AddComponent<SphereCollider>();
            solid.radius = 1.7f;
            go.AddComponent<Rigidbody>();

            var mover = go.AddComponent<MovingObstacle>();
            mover.PointA = center + Vector3.up * 2.0f - right * (half * 0.62f);
            mover.PointB = center + Vector3.up * 2.0f + right * (half * 0.62f);
            mover.Speed = Random.Range(3.5f, 5.5f);
            mover.Phase = Random.value;
            mover.SpinAxis = right;
            mover.SpinSpeed = 160f;

            go.AddComponent<HazardImpulse>().Force = 15f;
        }

        void Hammer(Vector3 center, Vector3 right, Vector3 forward, float half, TrackDefinition def)
        {
            var side = Random.value > 0.5f ? 1f : -1f;
            Vector3 pivotPos = center + right * (side * (half + 1.0f)) + Vector3.up * 3.4f;
            if (!ClearOfRoad(pivotPos, half + 0.6f)) side = -side;
            var pivot = Root("SpinningHammer", center + right * (side * (half + 1.0f)) + Vector3.up * 3.4f);

            Build.Part("Post", PrimitiveType.Cylinder, pivot.transform, new Vector3(0f, -1.7f, 0f),
                new Vector3(0.9f, 1.7f, 0.9f), MatFactory.Solid(def.Wall, 0.3f));

            var arm = Build.Part("Arm", PrimitiveType.Cube, pivot.transform, new Vector3(0f, 0f, 0f),
                new Vector3(half * 1.25f, 0.5f, 0.5f), MatFactory.Solid(Palette.Chrome, 0.7f, 0.5f));
            arm.transform.localPosition = new Vector3(-side * half * 0.6f, 0f, 0f);

            var head = Build.Part("Head", PrimitiveType.Cube, pivot.transform,
                new Vector3(-side * half * 1.15f, 0f, 0f), new Vector3(2.2f, 2.4f, 2.4f),
                MatFactory.Solid(def.DecorB, 0.4f), Vector3.zero, true);
            var headCol = head.GetComponent<BoxCollider>();
            headCol.isTrigger = true;
            headCol.size = new Vector3(1.4f, 1.6f, 1.4f);
            var solidHead = head.AddComponent<BoxCollider>();
            solidHead.size = new Vector3(1.1f, 1.3f, 1.1f);
            head.AddComponent<HazardImpulse>().Force = 15f;

            pivot.AddComponent<Rigidbody>();
            var rot = pivot.AddComponent<RotatingObstacle>();
            rot.Axis = Vector3.up;
            rot.DegreesPerSecond = Random.Range(55f, 90f) * (Random.value > 0.5f ? 1f : -1f);
        }

        void MovingWall(Vector3 center, Vector3 right, Vector3 forward, float half, TrackDefinition def)
        {
            // Deliberately narrow: there is always a comfortable gap to thread through.
            float width = half * 0.5f;
            var go = Root("MovingWall", center + Vector3.up * 1.15f);
            Build.Part("Slab", PrimitiveType.Cube, go.transform, Vector3.zero,
                new Vector3(width, 2.2f, 1.0f), MatFactory.Solid(def.DecorA, 0.4f));
            Build.Part("Stripe", PrimitiveType.Cube, go.transform, new Vector3(0f, 0.75f, 0f),
                new Vector3(width * 1.02f, 0.4f, 1.05f), MatFactory.Glow(def.DecorB, 1.5f));
            go.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(width, 2.2f, 1.0f);
            col.isTrigger = true;
            var solidWall = go.AddComponent<BoxCollider>();
            solidWall.size = new Vector3(width * 0.92f, 2.0f, 0.8f);
            go.AddComponent<Rigidbody>();

            var mover = go.AddComponent<MovingObstacle>();
            mover.PointA = center + Vector3.up * 1.15f - right * (half * 0.4f);
            mover.PointB = center + Vector3.up * 1.15f + right * (half * 0.4f);
            mover.Speed = Random.Range(2.5f, 3.8f);
            mover.Phase = Random.value;

            var knock = go.AddComponent<HazardImpulse>();
            knock.Force = 10f;
            knock.SlowSeconds = 1.1f;
            knock.SlowMultiplier = 0.45f;
        }

        void Puddle(Vector3 center, Vector3 right, float half, TrackDefinition def)
        {
            // Opaque cartoon puddle: bright blue oval with a white rim and splash droplets.
            // Deliberately not a translucent disc — on device that read as a painted roundabout.
            var go = Root("SlipperyPuddle", center + right * Random.Range(-half * 0.35f, half * 0.35f) + Vector3.up * 0.04f);

            Color water = new Color(0.30f, 0.62f, 0.95f);
            Build.Part("Rim", PrimitiveType.Cylinder, go.transform, Vector3.zero,
                new Vector3(6.2f, 0.025f, 4.9f), MatFactory.Solid(new Color(0.85f, 0.94f, 1f), 0.5f));
            Build.Part("Water", PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.025f, 0f),
                new Vector3(5.5f, 0.03f, 4.2f), MatFactory.Solid(water, 0.9f));
            Build.Part("Sheen", PrimitiveType.Cylinder, go.transform, new Vector3(1.1f, 0.05f, 0.7f),
                new Vector3(1.8f, 0.03f, 1.1f), MatFactory.Solid(new Color(0.75f, 0.9f, 1f), 0.95f));

            // Little splash droplets sell "wet" at a glance.
            for (int i = 0; i < 3; i++)
            {
                float a = i * 2.1f + 0.7f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 3.4f, 0.12f, Mathf.Sin(a) * 2.8f);
                Build.Part("Drop" + i, PrimitiveType.Sphere, go.transform, p,
                    new Vector3(0.4f, 0.25f, 0.4f), MatFactory.Solid(water, 0.85f));
            }

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(6f, 2.5f, 4.8f);
            col.center = new Vector3(0f, 1.2f, 0f);
            col.isTrigger = true;

            var zone = go.AddComponent<SlowZone>();
            zone.Multiplier = 0.6f;
            zone.Duration = 1.0f;
        }

        void Ramp(Vector3 center, Vector3 right, Vector3 forward, TrackDefinition def)
        {
            var go = Root("Ramp", center);
            go.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);

            // A tilted slab sunk into the road: the approach edge sits below the surface so cars
            // ride on smoothly, and the far lip kicks them into the air.
            // Sized off the road, not fixed at 10 m: on the narrow bike courses a fixed slab
            // spanned the full width, so there was no way past and no way over it on two wheels.
            float rampWidth = Mathf.Clamp(def.Width * 0.45f, 4.5f, 10f);
            var slab = Build.Part("Slab", PrimitiveType.Cube, go.transform, new Vector3(0f, 0.25f, 0f),
                new Vector3(rampWidth, 1.2f, 7f), MatFactory.Solid(def.Curb, 0.35f), new Vector3(-16f, 0f, 0f), true);
            slab.isStatic = true;

            Build.Part("Chevron", PrimitiveType.Cube, go.transform, new Vector3(0f, 1.05f, 1.4f),
                new Vector3(rampWidth * 0.84f, 0.1f, 1.0f), MatFactory.Glow(Color.white, 1.4f), new Vector3(-16f, 0f, 0f));
        }

        void FallingCrate(Vector3 center, Vector3 right, TrackDefinition def)
        {
            var go = Root("FallingCrate", center + right * Random.Range(-3f, 3f) + Vector3.up * 1.4f);
            Build.Part("Crate", PrimitiveType.Cube, go.transform, Vector3.zero,
                new Vector3(2.8f, 2.8f, 2.8f), MatFactory.Solid(new Color(0.75f, 0.55f, 0.30f), 0.2f));
            Build.Part("BandX", PrimitiveType.Cube, go.transform, Vector3.zero,
                new Vector3(3.0f, 0.4f, 3.0f), MatFactory.Solid(Palette.Darker(new Color(0.75f, 0.55f, 0.30f), 0.4f), 0.2f));

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(2.8f, 2.8f, 2.8f);
            col.isTrigger = true;
            var solidCrate = go.AddComponent<BoxCollider>();
            solidCrate.size = new Vector3(2.5f, 2.5f, 2.5f);
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            var fall = go.AddComponent<FallingObject>();
            fall.Interval = Random.Range(3.5f, 6f);
            fall.DropHeight = 13f;

            go.AddComponent<HazardImpulse>().Force = 15f;
        }

        void Cones(Vector3 center, Vector3 right, Vector3 forward, float half, TrackDefinition def)
        {
            for (int i = 0; i < 5; i++)
            {
                float lateral = Mathf.Lerp(-half * 0.55f, half * 0.55f, i / 4f);
                var go = Root("TrafficCone", center + right * lateral + forward * (i % 2 == 0 ? 1.5f : -1.5f) + Vector3.up * 0.55f);

                Build.Part("Cone", PrimitiveType.Cylinder, go.transform, Vector3.zero,
                    new Vector3(0.55f, 0.55f, 0.55f), MatFactory.Solid(new Color(1f, 0.45f, 0.12f), 0.4f));
                Build.Part("Tip", PrimitiveType.Sphere, go.transform, new Vector3(0f, 0.55f, 0f),
                    new Vector3(0.4f, 0.4f, 0.4f), MatFactory.Solid(new Color(1f, 0.45f, 0.12f), 0.4f));
                Build.Part("Band", PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.2f, 0f),
                    new Vector3(0.6f, 0.12f, 0.6f), MatFactory.Solid(Color.white, 0.5f));
                Build.Part("Base", PrimitiveType.Cube, go.transform, new Vector3(0f, -0.5f, 0f),
                    new Vector3(1.1f, 0.16f, 1.1f), MatFactory.Solid(new Color(0.2f, 0.2f, 0.24f), 0.3f));

                // Tight capsule: the old one was fatter than the cone and caused ghost hits.
                var col = go.AddComponent<CapsuleCollider>();
                col.height = 1.25f;
                col.radius = 0.32f;
                col.center = new Vector3(0f, 0.05f, 0f);

                var rb = go.AddComponent<Rigidbody>();
                rb.mass = 6f;
                rb.linearDamping = 0.4f;
                rb.angularDamping = 0.6f;
            }
        }

        void Barrier(Vector3 center, Vector3 right, Vector3 forward, float half, TrackDefinition def)
        {
            for (int i = -1; i <= 1; i += 2)
            {
                var go = Root("BreakableBarrier", center + right * (i * half * 0.62f) + Vector3.up * 1.0f);
                go.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);

                Color wood = new Color(0.86f, 0.63f, 0.34f);
                Build.Part("Plank", PrimitiveType.Cube, go.transform, Vector3.zero,
                    new Vector3(half * 0.55f, 1.6f, 0.4f), MatFactory.Solid(wood, 0.2f));
                Build.Part("StripeA", PrimitiveType.Cube, go.transform, new Vector3(0f, 0.45f, 0f),
                    new Vector3(half * 0.56f, 0.35f, 0.45f), MatFactory.Solid(new Color(0.9f, 0.25f, 0.2f), 0.3f));

                var col = go.AddComponent<BoxCollider>();
                col.size = new Vector3(half * 0.55f, 1.6f, 0.4f);

                var breakable = go.AddComponent<BreakableBarrier>();
                breakable.ChunkColor = wood;
            }
        }

        void SpeedRamp(Vector3 center, Vector3 right, Vector3 forward, TrackDefinition def)
        {
            var go = Root("SpeedRamp", center + Vector3.up * 0.07f);
            go.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);

            Build.Part("Pad", PrimitiveType.Cube, go.transform, Vector3.zero,
                new Vector3(7f, 0.10f, 5f), MatFactory.Glow(Palette.Boost, 1.6f));
            for (int i = 0; i < 3; i++)
            {
                Build.Part("Arrow" + i, PrimitiveType.Cube, go.transform,
                    new Vector3(0f, 0.09f, -1.4f + i * 1.4f), new Vector3(3.2f, 0.06f, 0.5f),
                    MatFactory.Glow(Color.white, 2.4f), new Vector3(0f, 45f, 0f));
            }

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(7f, 3f, 5f);
            col.center = new Vector3(0f, 1.4f, 0f);
            col.isTrigger = true;
            go.AddComponent<BoostPad>();
        }

        void Fan(Vector3 center, Vector3 right, Vector3 forward, float half, TrackDefinition def)
        {
            float side = Random.value > 0.5f ? 1f : -1f;
            if (!ClearOfRoad(center + right * (side * (half + 2.2f)), half + 1.0f)) side = -side;
            var housing = Root("Fan", center + right * (side * (half + 2.2f)) + Vector3.up * 2.2f);
            housing.transform.rotation = Quaternion.LookRotation(-right * side, Vector3.up);

            Build.Part("Housing", PrimitiveType.Cylinder, housing.transform, Vector3.zero,
                new Vector3(4.2f, 0.6f, 4.2f), MatFactory.Solid(def.Wall, 0.5f), new Vector3(90f, 0f, 0f));
            var blades = Build.Empty("Blades", housing.transform);
            for (int i = 0; i < 4; i++)
            {
                Build.Part("Blade" + i, PrimitiveType.Cube, blades.transform, Vector3.zero,
                    new Vector3(3.4f, 0.16f, 0.9f), MatFactory.Solid(Palette.Chrome, 0.8f, 0.5f),
                    new Vector3(0f, 0f, i * 45f));
            }
            var spin = blades.AddComponent<RotatingObstacle>();
            spin.Axis = Vector3.forward;
            spin.DegreesPerSecond = 420f;

            var zone = Root("FanZone", center + Vector3.up * 1.4f);
            var col = zone.AddComponent<BoxCollider>();
            col.size = new Vector3(half * 2f, 3f, 8f);
            col.isTrigger = true;
            var fan = zone.AddComponent<FanZone>();
            fan.PushDirection = -right * side;
            fan.Force = 17f;
        }

        void WarningSign(WaypointTrack wp, int index, float half, string label, bool friendly)
        {
            Vector3 forward = wp.Forward(index);
            Vector3 position = wp.Point(index) + wp.Right(index) * (half + 2.6f);

            // On tight corners the roadside offset can fold onto the asphalt — flip to the other
            // verge, and if both sides are bad just skip the sign.
            if (!ClearOfRoad(position, half + 1.2f))
            {
                position = wp.Point(index) - wp.Right(index) * (half + 2.6f);
                if (!ClearOfRoad(position, half + 1.2f)) return;
            }

            var go = Root("WarningSign", position);
            go.transform.rotation = Quaternion.LookRotation(-forward, Vector3.up);

            Color signColor = friendly ? new Color(0.35f, 0.85f, 1f) : new Color(1f, 0.82f, 0.15f);

            Build.Part("Post", PrimitiveType.Cylinder, go.transform, new Vector3(0f, 1.2f, 0f),
                new Vector3(0.22f, 1.2f, 0.22f), MatFactory.Solid(new Color(0.5f, 0.5f, 0.55f), 0.5f));
            Build.Part("Board", PrimitiveType.Cube, go.transform, new Vector3(0f, 2.6f, 0f),
                new Vector3(2.4f, 2.4f, 0.16f), MatFactory.Glow(signColor, 0.8f), new Vector3(0f, 0f, 45f));
            Build.Part("Bang", PrimitiveType.Cube, go.transform, new Vector3(0f, 2.8f, -0.12f),
                new Vector3(0.28f, 1.0f, 0.08f), MatFactory.Solid(new Color(0.12f, 0.1f, 0.1f), 0.3f));
            Build.Part("Dot", PrimitiveType.Cube, go.transform, new Vector3(0f, 2.0f, -0.12f),
                new Vector3(0.28f, 0.28f, 0.08f), MatFactory.Solid(new Color(0.12f, 0.1f, 0.1f), 0.3f));
        }
    }
}
