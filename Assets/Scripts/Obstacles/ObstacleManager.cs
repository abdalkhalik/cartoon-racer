using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Populates a generated track with hazards. Each obstacle gets a warning sign a few car
    /// lengths earlier so nothing feels unfair, and every type is re-skinned per track theme.
    /// </summary>
    public class ObstacleManager : MonoBehaviour
    {
        Transform _root;
        Transform _staticBatchRoot;
        WaypointTrack _wp;
        TrackTheme _theme;
        VehicleType _vehicle = VehicleType.Car;
        float _swingSpeedScale = 1f;
        int _variantSeq;
        readonly List<GameObject> _spawned = new List<GameObject>();

        static bool UseCrafted { get { return LookSettings.Current != LookTier.Classic; } }
        static bool UseReal { get { return RealLook.Active; } }
        static Material SceneryMat { get { return MatFactory.Scenery(Color.white); } }
        static Material RealMat { get { return RealLook.Surface(); } }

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
            Physics.SyncTransforms();
            var def = track.Definition;
            _theme = def != null ? def.Theme : WorldLook.CurrentTheme;
            _vehicle = def != null ? def.Vehicle : VehicleType.Car;
            float roadGrip = def != null ? SurfaceProfile.For(def.Surface).Grip : 1f;
            // On ice (surface grip < 0.5), all swinging obstacles run at 60% speed for fairness & readability.
            _swingSpeedScale = roadGrip < 0.5f ? 0.60f : 1.0f;
            _variantSeq = 0;
            _staticBatchRoot = UseCrafted ? Build.Empty("StaticHazardVisuals", _root).transform : null;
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

            // Combine opaque static hazard visuals into minimal draw calls on Balanced & Best.
            if (_staticBatchRoot != null && _staticBatchRoot.childCount > 0)
                StaticBatchingUtility.Combine(_staticBatchRoot.gameObject);
        }

        // ---- airborne hazards -------------------------------------------------------------
        const float FlightHeight = 4.6f;

        void Balloon(Vector3 center, Vector3 right, float half)
        {
            var go = Root("Balloon", center + right * Random.Range(-half * 0.4f, half * 0.4f)
                                    + Vector3.up * FlightHeight);
            bool pink = Random.value > 0.5f;
            if (UseCrafted)
            {
                CraftedPart("Body", HazardMeshes.BalloonBody(pink), go.transform, Vector3.zero, SceneryMat);
            }
            else
            {
                Color c = pink ? new Color(1f, 0.45f, 0.55f) : new Color(0.45f, 0.75f, 1f);
                Build.Part("Body", PrimitiveType.Sphere, go.transform, Vector3.zero,
                    new Vector3(2.4f, 2.8f, 2.4f), MatFactory.Glow(c, 0.9f));
                Build.Part("Knot", PrimitiveType.Sphere, go.transform, new Vector3(0f, -1.55f, 0f),
                    new Vector3(0.35f, 0.35f, 0.35f), MatFactory.Solid(Palette.Darker(c, 0.3f), 0.4f));
            }

            var col = go.AddComponent<SphereCollider>();
            col.radius = 1.5f;
            col.isTrigger = true;
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;

            var bob = go.AddComponent<MovingObstacle>();
            bob.PointA = go.transform.position + Vector3.up * 0.9f;
            bob.PointB = go.transform.position - Vector3.up * 0.9f;
            bob.Speed = Random.Range(2f, 3.5f) * _swingSpeedScale;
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

            const float radius = 2.5f;
            if (UseCrafted)
            {
                var ringGlow = CraftedPart("RingGlow", HazardMeshes.BoostRingGlow(), go.transform, Vector3.zero,
                    MatFactory.Glow(Palette.Boost, 1.8f), false, false);
                CraftedPart("RingFrame", HazardMeshes.BoostRingFrame(), go.transform, Vector3.zero, SceneryMat);

                var pulse = go.AddComponent<BoostRampPulse>();
                pulse.AccentRenderers = new[] { ringGlow.GetComponent<Renderer>() };
                pulse.GlowColor = Palette.Boost;
                pulse.BaseIntensity = 1.35f;
                pulse.PeakIntensity = 2.50f;
                pulse.Speed = 3.2f;
            }
            else
            {
                const int segments = 10;
                for (int s = 0; s < segments; s++)
                {
                    float a = s / (float)segments * Mathf.PI * 2f;
                    Build.Part("Seg" + s, PrimitiveType.Cube, go.transform,
                        new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f),
                        new Vector3(0.5f, 0.5f, 0.3f), MatFactory.Glow(Palette.Boost, 1.8f),
                        new Vector3(0f, 0f, a * Mathf.Rad2Deg));
                }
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
                if (UseCrafted)
                {
                    CraftedPart("Body", HazardMeshes.BuoyBody(), go.transform, Vector3.zero, SceneryMat);
                    CraftedPart("Lamp", HazardMeshes.BuoyLamp(), go.transform, new Vector3(0f, 0.79f, 0f),
                        MatFactory.Glow(Palette.Gold, 1.7f), false, false);
                }
                else
                {
                    Build.Part("Float", PrimitiveType.Sphere, go.transform, Vector3.zero,
                        new Vector3(1.2f, 1.0f, 1.2f), MatFactory.Solid(new Color(0.95f, 0.3f, 0.25f), 0.5f));
                    Build.Part("Stripe", PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.1f, 0f),
                        new Vector3(1.25f, 0.12f, 1.25f), MatFactory.Solid(Color.white, 0.5f));
                    Build.Part("Lamp", PrimitiveType.Sphere, go.transform, new Vector3(0f, 0.75f, 0f),
                        new Vector3(0.35f, 0.35f, 0.35f), MatFactory.Glow(Palette.Gold, 1.5f));
                }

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
                bob.Speed = Random.Range(2.5f, 4f) * _swingSpeedScale;
                bob.Phase = Random.value;

                go.AddComponent<HazardImpulse>().Force = 6f;
            }
        }

        void FloatingLog(Vector3 center, Vector3 right, Vector3 forward, float half)
        {
            var go = Root("FloatingLog", center + Vector3.up * 0.75f);
            go.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
            if (UseCrafted)
            {
                CraftedPart("Log", HazardMeshes.FloatingLog(half * 0.9f), go.transform, Vector3.zero, SceneryMat);
            }
            else
            {
                Build.Part("Log", PrimitiveType.Cylinder, go.transform, Vector3.zero,
                    new Vector3(1.1f, half * 0.45f, 1.1f), MatFactory.Solid(new Color(0.5f, 0.35f, 0.2f), 0.2f),
                    new Vector3(0f, 0f, 90f));
                Build.Part("Ring1", PrimitiveType.Cylinder, go.transform, new Vector3(half * 0.2f, 0f, 0f),
                    new Vector3(1.2f, 0.1f, 1.2f), MatFactory.Solid(new Color(0.38f, 0.26f, 0.15f), 0.2f),
                    new Vector3(0f, 0f, 90f));
            }

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(half * 0.9f, 1.1f, 1.1f);
            col.isTrigger = true;
            var solidLog = go.AddComponent<BoxCollider>();
            solidLog.size = new Vector3(half * 0.78f, 0.9f, 0.9f);
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;

            var mover = go.AddComponent<MovingObstacle>();
            float logSwingL;
            float logSwingR;
            ComputeSafeSwingLimits(center + Vector3.up * 0.75f, right, half, half * 0.45f, half * 0.45f, out logSwingL, out logSwingR);
            mover.PointA = center + Vector3.up * 0.75f - right * logSwingL;
            mover.PointB = center + Vector3.up * 0.75f + right * logSwingR;
            mover.Speed = Random.Range(2.2f, 3.4f) * _swingSpeedScale;
            mover.Phase = Random.value;

            var knock = go.AddComponent<HazardImpulse>();
            knock.Force = 8f;
            knock.SlowSeconds = 1.0f;
        }

        void Whirlpool(Vector3 center, Vector3 right, float half)
        {
            var go = Root("Whirlpool", center + right * Random.Range(-half * 0.3f, half * 0.3f) + Vector3.up * 0.05f);
            var spokes = Build.Empty("Spokes", go.transform);
            if (UseCrafted)
            {
                Material alphaMat = MatFactory.SkidMark(HazardMeshes.WhiteTex);
                CraftedPart("Surface", HazardMeshes.WhirlpoolSurface(), go.transform, Vector3.zero, alphaMat, false, false);
                CraftedPart("Foam", HazardMeshes.WhirlpoolFoam(), spokes.transform, Vector3.up * 0.045f, alphaMat, false, false);
            }
            else
            {
                Build.Part("Disc", PrimitiveType.Cylinder, go.transform, Vector3.zero,
                    new Vector3(5.5f, 0.03f, 5.5f), MatFactory.Solid(new Color(0.12f, 0.25f, 0.45f), 0.8f));
                for (int s = 0; s < 3; s++)
                    Build.Part("Spoke" + s, PrimitiveType.Cube, spokes.transform, Vector3.up * 0.03f,
                        new Vector3(4.6f, 0.03f, 0.5f), MatFactory.Solid(new Color(0.6f, 0.8f, 1f), 0.9f),
                        new Vector3(0f, s * 60f, 0f));
            }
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
            HazardDebrisPool.Clear();
            if (_root != null) Build.SafeDestroy(_root.gameObject);
            _root = null;
            _staticBatchRoot = null;
        }

        GameObject Root(string name, Vector3 position)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            go.transform.position = position;
            _spawned.Add(go);
            return go;
        }

        static GameObject CraftedPart(string name, Mesh mesh, Transform parent, Vector3 localPos,
                                      Material mat, bool castShadows = true, bool receiveShadows = true,
                                      Vector3 localEuler = default(Vector3))
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            if (localEuler != Vector3.zero) go.transform.localEulerAngles = localEuler;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = receiveShadows;
            return go;
        }

        GameObject StaticBatchedPart(string name, Mesh mesh, Vector3 worldPos, Quaternion worldRot,
                                     Material mat, bool castShadows = true, bool receiveShadows = true)
        {
            Transform parent = _staticBatchRoot != null ? _staticBatchRoot : _root;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(worldPos, worldRot);
            go.isStatic = true;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = receiveShadows;
            return go;
        }

        /// <summary>
        /// Clamps swinging obstacle endpoints on both sides of the road so each endpoint leaves
        /// at least (vehicle width + 0.8 m) of clearance to the nearest guard wall / road edge,
        /// preventing wide vehicles like tanks from getting trapped and hit on every swing.
        /// </summary>
        void ComputeSafeSwingLimits(
            Vector3 origin,
            Vector3 right,
            float half,
            float desiredSwing,
            float obsHalfWidth,
            out float swingLeft,
            out float swingRight)
        {
            float vehWidth = AIPathPlanner.HalfWidthFor(_vehicle) * 2f;
            float requiredClear = vehWidth + 0.80f;

            float wallDistL = MeasureWallDistance(origin, -right, half + 2.0f);
            float wallDistR = MeasureWallDistance(origin, right, half + 2.0f);

            // Enforce vehicleWidth + 0.8 m against both the physical guard wall and the drivable road edge
            // so neither wall-clamped bends nor wide tank tracks can ever be pinned at an endpoint.
            float limitL = Mathf.Min(half, wallDistL - 1.2f) - obsHalfWidth - requiredClear;
            float limitR = Mathf.Min(half, wallDistR - 1.2f) - obsHalfWidth - requiredClear;

            swingLeft = Mathf.Clamp(desiredSwing, 0f, Mathf.Max(0f, limitL));
            swingRight = Mathf.Clamp(desiredSwing, 0f, Mathf.Max(0f, limitR));
        }

        static float MeasureWallDistance(Vector3 origin, Vector3 dir, float fallbackDist)
        {
            Vector3 flatDir = new Vector3(dir.x, 0f, dir.z);
            if (flatDir.sqrMagnitude < 1e-4f) return fallbackDist;
            flatDir.Normalize();

            Vector3 rayOrigin = new Vector3(origin.x, origin.y, origin.z);
            float maxDist = fallbackDist + 4.0f;
            RaycastHit[] hits = Physics.RaycastAll(rayOrigin, flatDir, maxDist, ~0, QueryTriggerInteraction.Ignore);
            float best = fallbackDist;
            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i].collider;
                if (col == null) continue;
                string n = col.name;
                if (n != "Wall_L" && n != "Wall_R") continue;
                if (hits[i].distance < best) best = hits[i].distance;
            }
            return best;
        }

        // ==============================================================================
        void Boulder(Vector3 center, Vector3 right, float half, TrackDefinition def)
        {
            // Craggy rock grey, not tan: a smooth warm dome mid-road read as a roundabout island.
            var go = Root("RollingBoulder", center + Vector3.up * 2.0f);
            if (UseCrafted)
            {
                int variant = _variantSeq++;
                if (UseReal)
                {
                    CraftedPart("Rock", RealHazardMeshes.Boulder(variant), go.transform, Vector3.zero, RealMat);
                }
                else if (_theme == TrackTheme.NeonCity)
                {
                    CraftedPart("ChromeBall", HazardMeshes.BoulderRock(_theme, variant), go.transform, Vector3.zero,
                        MatFactory.Solid(new Color(0.76f, 0.82f, 0.90f), 0.94f, 0.88f));
                    CraftedPart("NeonCyan", HazardMeshes.BoulderNeonBands(true), go.transform, Vector3.zero,
                        MatFactory.Glow(new Color(0.15f, 0.94f, 1.0f), 1.9f), false, false);
                    CraftedPart("NeonPink", HazardMeshes.BoulderNeonBands(false), go.transform, Vector3.zero,
                        MatFactory.Glow(new Color(1.0f, 0.22f, 0.76f), 1.8f), false, false);
                }
                else if (_theme == TrackTheme.CandyCanyon)
                {
                    CraftedPart("Gumball", HazardMeshes.BoulderRock(_theme, variant), go.transform, Vector3.zero, SceneryMat);
                    var glaze = CraftedPart("GumballGlaze", HazardMeshes.BoulderRock(TrackTheme.NeonCity, 0),
                        go.transform, Vector3.zero, MatFactory.Glass(Color.white, 0.16f), false, false);
                    glaze.transform.localScale = Vector3.one * 1.015f;
                }
                else
                {
                    CraftedPart("Rock", HazardMeshes.BoulderRock(_theme, variant), go.transform, Vector3.zero, SceneryMat);
                    if (_theme == TrackTheme.Volcano)
                    {
                        CraftedPart("LavaCore", HazardMeshes.BoulderVolcanoCore(), go.transform, Vector3.zero,
                            MatFactory.Glow(new Color(1.0f, 0.34f, 0.08f), 1.45f), false, false);
                    }
                    else if (_theme == TrackTheme.RobotFactory)
                    {
                        CraftedPart("Rivets", HazardMeshes.BoulderRobotRivets(), go.transform, Vector3.zero,
                            MatFactory.Solid(new Color(0.68f, 0.72f, 0.78f), 0.72f, 0.82f));
                    }
                    else if (_theme == TrackTheme.Mine)
                    {
                        CraftedPart("GeodeCrystals", HazardMeshes.BoulderGeodeCrystals(), go.transform, Vector3.zero,
                            MatFactory.Glow(new Color(0.58f, 0.88f, 1.0f), 1.65f), false, false);
                    }
                }
            }
            else
            {
                Color rock = new Color(0.42f, 0.42f, 0.47f);
                Build.Part("Rock", PrimitiveType.Sphere, go.transform, Vector3.zero,
                    new Vector3(4.0f, 4.0f, 4.0f), MatFactory.Solid(rock, 0.1f));
                Build.Part("Speckle", PrimitiveType.Sphere, go.transform, new Vector3(0.9f, 0.9f, 0.6f),
                    new Vector3(1.2f, 1.2f, 1.2f), MatFactory.Solid(Palette.Lighter(rock, 0.25f), 0.1f));
                Build.Part("Speckle2", PrimitiveType.Sphere, go.transform, new Vector3(-0.8f, -0.4f, 1.0f),
                    new Vector3(1.5f, 1.5f, 1.5f), MatFactory.Solid(Palette.Darker(rock, 0.25f), 0.1f));
                Build.Part("Speckle3", PrimitiveType.Sphere, go.transform, new Vector3(0.2f, -1.1f, -1.0f),
                    new Vector3(1.0f, 1.0f, 1.0f), MatFactory.Solid(Palette.Lighter(rock, 0.15f), 0.1f));
            }

            var col = go.AddComponent<SphereCollider>();
            col.radius = 2.0f;
            col.isTrigger = true;
            // Solid core inside the shove-trigger: the knock hits first, but a car that keeps
            // pushing meets real rock instead of sliding through the mesh.
            var solid = go.AddComponent<SphereCollider>();
            solid.radius = 1.7f;
            go.AddComponent<Rigidbody>();

            var mover = go.AddComponent<MovingObstacle>();
            float boulderSwingL;
            float boulderSwingR;
            ComputeSafeSwingLimits(center + Vector3.up * 1.2f, right, half, half * 0.62f, 2.0f, out boulderSwingL, out boulderSwingR);
            mover.PointA = center + Vector3.up * 2.0f - right * boulderSwingL;
            mover.PointB = center + Vector3.up * 2.0f + right * boulderSwingR;
            mover.Speed = Random.Range(3.5f, 5.5f) * _swingSpeedScale;
            mover.Phase = Random.value;
            mover.SpinAxis = right;
            mover.SpinSpeed = 160f * _swingSpeedScale;

            go.AddComponent<HazardImpulse>().Force = 15f;
        }

        void Hammer(Vector3 center, Vector3 right, Vector3 forward, float half, TrackDefinition def)
        {
            var side = Random.value > 0.5f ? 1f : -1f;
            Vector3 pivotPos = center + right * (side * (half + 1.0f)) + Vector3.up * 3.4f;
            if (!ClearOfRoad(pivotPos, half + 0.6f)) side = -side;
            var pivot = Root("SpinningHammer", center + right * (side * (half + 1.0f)) + Vector3.up * 3.4f);

            Vector3 headLocal = new Vector3(-side * half * 1.15f, 0f, 0f);
            var head = Build.Part("Head", PrimitiveType.Cube, pivot.transform,
                headLocal, new Vector3(2.2f, 2.4f, 2.4f),
                MatFactory.Solid(def.DecorB, 0.4f), Vector3.zero, true);

            if (UseCrafted)
            {
                // Keep head's exact BoxColliders, scale and HazardImpulse; hide only the old cube renderer.
                var oldHeadMr = head.GetComponent<MeshRenderer>();
                if (oldHeadMr != null) oldHeadMr.enabled = false;

                if (UseReal)
                {
                    CraftedPart("Post", RealHazardMeshes.HammerPost(), pivot.transform, Vector3.zero, RealMat);
                    CraftedPart("Arm", RealHazardMeshes.HammerArm(half * 1.15f, side), pivot.transform, Vector3.zero, RealMat);
                    CraftedPart("HeadVisual", RealHazardMeshes.HammerHead(), pivot.transform, headLocal, RealMat);
                }
                else
                {
                    CraftedPart("Post", HazardMeshes.HammerPost(_theme), pivot.transform, Vector3.zero, SceneryMat);
                    CraftedPart("Arm", HazardMeshes.HammerArm(_theme, half * 1.15f, side), pivot.transform, Vector3.zero, SceneryMat);
                    CraftedPart("HeadVisual", HazardMeshes.HammerHead(_theme), pivot.transform, headLocal, SceneryMat);

                    Mesh glowMesh = HazardMeshes.HammerHeadGlow(_theme);
                    if (glowMesh != null)
                    {
                        Color gCol = _theme == TrackTheme.Volcano
                            ? new Color(1.0f, 0.36f, 0.08f)
                            : (_theme == TrackTheme.Mine ? new Color(0.50f, 0.90f, 1.0f) : new Color(0.18f, 0.95f, 1.0f));
                        CraftedPart("HeadGlow", glowMesh, pivot.transform, headLocal, MatFactory.Glow(gCol, 1.75f), false, false);
                    }
                }
            }
            else
            {
                Build.Part("Post", PrimitiveType.Cylinder, pivot.transform, new Vector3(0f, -1.7f, 0f),
                    new Vector3(0.9f, 1.7f, 0.9f), MatFactory.Solid(def.Wall, 0.3f));

                var arm = Build.Part("Arm", PrimitiveType.Cube, pivot.transform, new Vector3(0f, 0f, 0f),
                    new Vector3(half * 1.25f, 0.5f, 0.5f), MatFactory.Solid(Palette.Chrome, 0.7f, 0.5f));
                arm.transform.localPosition = new Vector3(-side * half * 0.6f, 0f, 0f);
            }

            var headCol = head.GetComponent<BoxCollider>();
            headCol.isTrigger = true;
            headCol.size = new Vector3(1.4f, 1.6f, 1.4f);
            var solidHead = head.AddComponent<BoxCollider>();
            solidHead.size = new Vector3(1.1f, 1.3f, 1.1f);
            head.AddComponent<HazardImpulse>().Force = 15f;

            pivot.AddComponent<Rigidbody>();
            var rot = pivot.AddComponent<RotatingObstacle>();
            rot.Axis = Vector3.up;
            rot.DegreesPerSecond = Random.Range(55f, 90f) * (Random.value > 0.5f ? 1f : -1f) * _swingSpeedScale;
        }

        void MovingWall(Vector3 center, Vector3 right, Vector3 forward, float half, TrackDefinition def)
        {
            // Deliberately narrow: there is always a comfortable gap to thread through.
            float width = half * 0.5f;
            var go = Root("MovingWall", center + Vector3.up * 1.15f);
            if (UseCrafted)
            {
                if (UseReal)
                {
                    CraftedPart("WallBody", RealHazardMeshes.MovingWall(width), go.transform, Vector3.zero, RealMat);
                }
                else
                {
                    CraftedPart("WallBody", HazardMeshes.MovingWallBody(_theme, width), go.transform, Vector3.zero, SceneryMat);
                    Mesh wallGlow = HazardMeshes.MovingWallGlow(_theme, width);
                    if (wallGlow != null)
                    {
                        CraftedPart("WallGlow", wallGlow, go.transform, Vector3.zero,
                            MatFactory.Glow(new Color(0.15f, 0.94f, 1.0f), 1.85f), false, false);
                    }
                }
            }
            else
            {
                Build.Part("Slab", PrimitiveType.Cube, go.transform, Vector3.zero,
                    new Vector3(width, 2.2f, 1.0f), MatFactory.Solid(def.DecorA, 0.4f));
                Build.Part("Stripe", PrimitiveType.Cube, go.transform, new Vector3(0f, 0.75f, 0f),
                    new Vector3(width * 1.02f, 0.4f, 1.05f), MatFactory.Glow(def.DecorB, 1.5f));
            }
            go.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(width, 2.2f, 1.0f);
            col.isTrigger = true;
            var solidWall = go.AddComponent<BoxCollider>();
            solidWall.size = new Vector3(width * 0.92f, 2.0f, 0.8f);
            go.AddComponent<Rigidbody>();

            var mover = go.AddComponent<MovingObstacle>();
            float wallSwingL;
            float wallSwingR;
            ComputeSafeSwingLimits(center + Vector3.up * 1.15f, right, half, half * 0.4f, width * 0.5f, out wallSwingL, out wallSwingR);
            mover.PointA = center + Vector3.up * 1.15f - right * wallSwingL;
            mover.PointB = center + Vector3.up * 1.15f + right * wallSwingR;
            mover.Speed = Random.Range(2.5f, 3.8f) * _swingSpeedScale;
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
            float latOffset = Random.Range(-half * 0.35f, half * 0.35f);
            var go = Root("SlipperyPuddle", center + right * latOffset + Vector3.up * 0.04f);

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(6f, 2.5f, 4.8f);
            col.center = new Vector3(0f, 1.2f, 0f);
            col.isTrigger = true;

            var zone = go.AddComponent<SlowZone>();
            zone.Multiplier = 0.6f;
            zone.Duration = 1.0f;

            if (UseCrafted)
            {
                int variant = _variantSeq++;
                if (UseReal)
                {
                    Vector3 roadFwd = Vector3.Cross(right, Vector3.up);
                    roadFwd.y = 0f;
                    roadFwd = roadFwd.sqrMagnitude > 1e-4f ? roadFwd.normalized : Vector3.forward;
                    Vector3 roadEuler = Quaternion.LookRotation(roadFwd, Vector3.up).eulerAngles;

                    // Wet river-mud rim (Dirt photo, darkened, 0.4 m wide, raised 1..2 cm with tyre prints)
                    // + brown-grey standing water (smoothness 0.95, albedo 0.10/0.085/0.06), never blue.
                    CraftedPart("MudRim", RealHazardMeshes.PuddleMudRim(variant), go.transform,
                        Vector3.zero, RealMat, false, true, roadEuler);
                    CraftedPart("StandingWater", RealHazardMeshes.PuddleWater(variant), go.transform,
                        Vector3.zero, RealHazardMeshes.RealCraftedMat(), false, true, roadEuler);

                    // Visual-only hazard marker at the roadside edge: two short wooden stakes + faded red cloth.
                    float stakeSide = latOffset >= 0f ? 1f : -1f;
                    Vector3 stakePos = center + right * (stakeSide * (half + 0.18f));
                    if (!ClearOfRoad(stakePos, half - 0.15f))
                    {
                        stakeSide = -stakeSide;
                        stakePos = center + right * (stakeSide * (half + 0.18f));
                    }
                    Quaternion stakeRot = Quaternion.LookRotation(stakeSide >= 0f ? roadFwd : -roadFwd, Vector3.up);
                    StaticBatchedPart("PuddleMarkerStakes", RealHazardMeshes.PuddleMarkerStakes(),
                        stakePos, stakeRot, RealMat, true, true);

                    zone.IsPuddle = true;
                    zone.PuddleSplashColor = new Color(0.32f, 0.25f, 0.18f, 0.88f);
                    zone.PuddleTrackColor = new Color32(42, 33, 24, 185);
                    zone.PuddleIsIce = false;
                    return;
                }
                Color wetRimCol;
                Material coreMat;
                Material lipMat;
                Color splashCol;
                Color32 trackCol;
                bool isIce = false;

                if (_theme == TrackTheme.RobotFactory || _theme == TrackTheme.NeonCity)
                {
                    // Dark glossy oil slick with iridescent sheen
                    wetRimCol = new Color(0.05f, 0.06f, 0.08f, 0.72f);
                    coreMat = MatFactory.Solid(new Color(0.05f, 0.06f, 0.09f), 0.96f, 0.38f);
                    lipMat = MatFactory.Glass(new Color(0.08f, 0.10f, 0.16f), 0.64f);
                    splashCol = new Color(0.18f, 0.24f, 0.32f, 0.92f);
                    trackCol = new Color32(14, 16, 22, 195);
                }
                else if (_theme == TrackTheme.CandyCanyon)
                {
                    // Glossy melted chocolate puddle
                    wetRimCol = new Color(0.18f, 0.09f, 0.04f, 0.68f);
                    coreMat = MatFactory.Solid(new Color(0.28f, 0.14f, 0.06f), 0.90f, 0.05f);
                    lipMat = MatFactory.Glass(new Color(0.35f, 0.18f, 0.08f), 0.72f);
                    splashCol = new Color(0.42f, 0.22f, 0.10f, 0.94f);
                    trackCol = new Color32(62, 30, 14, 195);
                }
                else if (_theme == TrackTheme.Glacier)
                {
                    // Glossy thin ice sheet with faint white fracture lines
                    wetRimCol = new Color(0.34f, 0.54f, 0.74f, 0.56f);
                    coreMat = MatFactory.Glass(new Color(0.66f, 0.88f, 1.00f), 0.64f);
                    lipMat = MatFactory.Glass(new Color(0.84f, 0.95f, 1.00f), 0.38f);
                    splashCol = new Color(0.86f, 0.96f, 1.00f, 0.92f);
                    trackCol = new Color32(196, 230, 248, 145);
                    isIce = true;
                }
                else
                {
                    // Clear glossy water puddle with darker wet rim
                    bool murky = _theme == TrackTheme.Swamp;
                    bool tropical = _theme == TrackTheme.Beach;
                    wetRimCol = murky ? new Color(0.10f, 0.12f, 0.07f, 0.66f) : new Color(0.06f, 0.10f, 0.16f, 0.64f);
                    Color coreCol = murky ? new Color(0.15f, 0.28f, 0.20f)
                                  : (tropical ? new Color(0.12f, 0.54f, 0.74f) : new Color(0.14f, 0.44f, 0.76f));
                    Color lipCol = murky ? new Color(0.22f, 0.36f, 0.26f)
                                 : (tropical ? new Color(0.24f, 0.72f, 0.88f) : new Color(0.26f, 0.60f, 0.90f));
                    coreMat = MatFactory.Solid(coreCol, 0.95f, 0.10f);
                    lipMat = MatFactory.Glass(lipCol, 0.56f);
                    splashCol = murky ? new Color(0.54f, 0.66f, 0.48f, 0.88f) : new Color(0.76f, 0.93f, 1.00f, 0.88f);
                    trackCol = murky ? new Color32(34, 38, 22, 180) : new Color32(18, 26, 36, 175);
                }

                Material alphaMat = MatFactory.SkidMark(HazardMeshes.WhiteTex);
                CraftedPart("WetRim", HazardMeshes.PuddleWetRim(variant, wetRimCol), go.transform,
                    new Vector3(0f, -0.024f, 0f), alphaMat, false, false);
                CraftedPart("LiquidLip", HazardMeshes.PuddleLiquid(variant, 1.02f), go.transform,
                    new Vector3(0f, -0.018f, 0f), lipMat, false, true);
                CraftedPart("LiquidCore", HazardMeshes.PuddleLiquid(variant, 0.84f), go.transform,
                    new Vector3(0f, -0.012f, 0f), coreMat, false, true);
                CraftedPart("SurfaceDetail", HazardMeshes.PuddleDetail(variant, _theme), go.transform,
                    new Vector3(0f, 0.009f, 0f), alphaMat, false, false);

                zone.IsPuddle = true;
                zone.PuddleSplashColor = splashCol;
                zone.PuddleTrackColor = trackCol;
                zone.PuddleIsIce = isIce;
                return;
            }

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

            if (UseCrafted)
            {
                var oldMr = slab.GetComponent<MeshRenderer>();
                if (oldMr != null) oldMr.enabled = false;

                if (UseReal)
                {
                    StaticBatchedPart("RampReal", RealHazardMeshes.JumpRamp(rampWidth),
                        go.transform.position, go.transform.rotation, RealMat);
                }
                else
                {
                    Vector3 slabPos = slab.transform.position;
                    Quaternion slabRot = slab.transform.rotation;
                    StaticBatchedPart("RampDeck", HazardMeshes.JumpRampDeck(_theme, rampWidth), slabPos, slabRot, SceneryMat);
                    StaticBatchedPart("RampChevrons", HazardMeshes.JumpRampChevrons(rampWidth), slabPos, slabRot,
                        MatFactory.Glow(new Color(1.0f, 0.96f, 0.80f), 1.35f), false, false);
                }
            }
            else
            {
                Build.Part("Chevron", PrimitiveType.Cube, go.transform, new Vector3(0f, 1.05f, 1.4f),
                    new Vector3(rampWidth * 0.84f, 0.1f, 1.0f), MatFactory.Glow(Color.white, 1.4f), new Vector3(-16f, 0f, 0f));
            }
        }

        void FallingCrate(Vector3 center, Vector3 right, TrackDefinition def)
        {
            var go = Root("FallingCrate", center + right * Random.Range(-3f, 3f) + Vector3.up * 1.4f);
            if (UseCrafted)
            {
                if (UseReal)
                {
                    CraftedPart("CrateReal", RealHazardMeshes.FallingCrate(), go.transform, Vector3.zero, RealMat);
                }
                else
                {
                    CraftedPart("CrateWood", HazardMeshes.CrateWood(_theme), go.transform, Vector3.zero, SceneryMat);
                    CraftedPart("CrateTrim", HazardMeshes.CrateMetalTrim(), go.transform, Vector3.zero,
                        MatFactory.Solid(new Color(0.28f, 0.31f, 0.36f), 0.65f, 0.78f));
                }
            }
            else
            {
                Build.Part("Crate", PrimitiveType.Cube, go.transform, Vector3.zero,
                    new Vector3(2.8f, 2.8f, 2.8f), MatFactory.Solid(new Color(0.75f, 0.55f, 0.30f), 0.2f));
                Build.Part("BandX", PrimitiveType.Cube, go.transform, Vector3.zero,
                    new Vector3(3.0f, 0.4f, 3.0f), MatFactory.Solid(Palette.Darker(new Color(0.75f, 0.55f, 0.30f), 0.4f), 0.2f));
            }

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
            if (UseCrafted)
            {
                fall.WoodColor = UseReal ? new Color(0.50f, 0.39f, 0.27f) : HazardMeshes.CrateWoodColor(_theme);
                fall.UseCraftedFX = true;
            }

            go.AddComponent<HazardImpulse>().Force = 15f;
        }

        void Cones(Vector3 center, Vector3 right, Vector3 forward, float half, TrackDefinition def)
        {
            Color conePuff = UseReal ? new Color(0.76f, 0.66f, 0.50f, 0.52f)
                           : (_theme == TrackTheme.Glacier ? new Color(0.90f, 0.95f, 1.00f, 0.72f)
                           : (_theme == TrackTheme.Dunes || _theme == TrackTheme.Beach ? new Color(0.90f, 0.78f, 0.52f, 0.72f)
                           : new Color(0.76f, 0.74f, 0.68f, 0.68f)));

            for (int i = 0; i < 5; i++)
            {
                float lateral = Mathf.Lerp(-half * 0.55f, half * 0.55f, i / 4f);
                var go = Root("TrafficCone", center + right * lateral + forward * (i % 2 == 0 ? 1.5f : -1.5f) + Vector3.up * 0.55f);

                if (UseCrafted)
                {
                    if (UseReal)
                        CraftedPart("ConeBody", RealHazardMeshes.TrafficCone(), go.transform, Vector3.zero, RealMat);
                    else
                        CraftedPart("ConeBody", HazardMeshes.TrafficCone(_theme), go.transform, Vector3.zero, SceneryMat);
                    var shadowGo = CraftedPart("SoftShadow", HazardMeshes.ConeShadowQuad(), go.transform,
                        new Vector3(0f, -0.532f, 0f), MatFactory.SkidMark(FXTextures.SoftPuff), false, false);
                    var impactFx = go.AddComponent<ConeImpactFX>();
                    impactFx.ShadowObject = shadowGo;
                    impactFx.PuffColor = conePuff;
                }
                else
                {
                    Build.Part("Cone", PrimitiveType.Cylinder, go.transform, Vector3.zero,
                        new Vector3(0.55f, 0.55f, 0.55f), MatFactory.Solid(new Color(1f, 0.45f, 0.12f), 0.4f));
                    Build.Part("Tip", PrimitiveType.Sphere, go.transform, new Vector3(0f, 0.55f, 0f),
                        new Vector3(0.4f, 0.4f, 0.4f), MatFactory.Solid(new Color(1f, 0.45f, 0.12f), 0.4f));
                    Build.Part("Band", PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.2f, 0f),
                        new Vector3(0.6f, 0.12f, 0.6f), MatFactory.Solid(Color.white, 0.5f));
                    Build.Part("Base", PrimitiveType.Cube, go.transform, new Vector3(0f, -0.5f, 0f),
                        new Vector3(1.1f, 0.16f, 1.1f), MatFactory.Solid(new Color(0.2f, 0.2f, 0.24f), 0.3f));
                }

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
            float barWidth = half * 0.55f;
            for (int i = -1; i <= 1; i += 2)
            {
                var go = Root("BreakableBarrier", center + right * (i * half * 0.62f) + Vector3.up * 1.0f);
                go.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);

                var col = go.AddComponent<BoxCollider>();
                col.size = new Vector3(barWidth, 1.6f, 0.4f);

                var breakable = go.AddComponent<BreakableBarrier>();
                if (UseCrafted)
                {
                    if (UseReal)
                    {
                        CraftedPart("Fence", RealHazardMeshes.BarrierFence(barWidth), go.transform, Vector3.zero, RealMat);
                        breakable.ChunkColor = new Color(0.50f, 0.39f, 0.26f);
                        breakable.AccentColor = new Color(0.55f, 0.24f, 0.21f);
                        breakable.BarrierWidth = barWidth;
                        breakable.UseCraftedFX = true;
                    }
                    else
                    {
                        CraftedPart("Fence", HazardMeshes.BarrierFence(_theme, barWidth), go.transform, Vector3.zero, SceneryMat);
                        Mesh glowM = HazardMeshes.BarrierGlow(_theme, barWidth);
                        if (glowM != null)
                        {
                            CraftedPart("FenceGlow", glowM, go.transform, Vector3.zero,
                                MatFactory.Glow(new Color(1.0f, 0.22f, 0.72f), 1.85f), false, false);
                        }
                        Color primaryCol;
                        Color accentCol;
                        HazardMeshes.BarrierColors(_theme, out primaryCol, out accentCol);
                        breakable.ChunkColor = primaryCol;
                        breakable.AccentColor = accentCol;
                        breakable.BarrierWidth = barWidth;
                        breakable.UseCraftedFX = true;
                    }
                }
                else
                {
                    Color wood = new Color(0.86f, 0.63f, 0.34f);
                    Build.Part("Plank", PrimitiveType.Cube, go.transform, Vector3.zero,
                        new Vector3(barWidth, 1.6f, 0.4f), MatFactory.Solid(wood, 0.2f));
                    Build.Part("StripeA", PrimitiveType.Cube, go.transform, new Vector3(0f, 0.45f, 0f),
                        new Vector3(half * 0.56f, 0.35f, 0.45f), MatFactory.Solid(new Color(0.9f, 0.25f, 0.2f), 0.3f));
                    breakable.ChunkColor = wood;
                }
            }
        }

        void SpeedRamp(Vector3 center, Vector3 right, Vector3 forward, TrackDefinition def)
        {
            var go = Root("SpeedRamp", center + Vector3.up * 0.07f);
            go.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);

            if (UseCrafted)
            {
                if (UseReal)
                {
                    StaticBatchedPart("BoostFrame", RealHazardMeshes.BoostFrame(),
                        go.transform.position, go.transform.rotation, RealMat);

                    Color boostCol = new Color(0.42f, 0.68f, 0.70f);
                    Material glowMat = MatFactory.Glow(boostCol, 0.80f);
                    Mesh chevronMesh = HazardMeshes.BoostChevron();
                    var waveRends = new Renderer[3];
                    for (int c = 0; c < 3; c++)
                    {
                        var chevGo = CraftedPart("Chevron" + c, chevronMesh, go.transform,
                            new Vector3(0f, 0.056f, -1.42f + c * 1.42f), glowMat, false, false);
                        waveRends[c] = chevGo.GetComponent<Renderer>();
                    }
                    var sideGlowGo = CraftedPart("SideGlow", HazardMeshes.BoostSideGlow(), go.transform,
                        Vector3.zero, glowMat, false, false);

                    var pulse = go.AddComponent<BoostRampPulse>();
                    pulse.WaveRenderers = waveRends;
                    pulse.AccentRenderers = new[] { sideGlowGo.GetComponent<Renderer>() };
                    pulse.GlowColor = boostCol;
                    pulse.BaseIntensity = 0.45f;
                    pulse.PeakIntensity = 1.15f;
                    pulse.Speed = 4.2f;
                }
                else
                {
                    StaticBatchedPart("BoostFrame", HazardMeshes.BoostRampFrame(_theme),
                        go.transform.position, go.transform.rotation, SceneryMat);

                    Material glowMat = MatFactory.Glow(Palette.Boost, 1.8f);
                    Mesh chevronMesh = HazardMeshes.BoostChevron();
                    var waveRends = new Renderer[3];
                    for (int c = 0; c < 3; c++)
                    {
                        var chevGo = CraftedPart("Chevron" + c, chevronMesh, go.transform,
                            new Vector3(0f, 0.062f, -1.42f + c * 1.42f), glowMat, false, false);
                        waveRends[c] = chevGo.GetComponent<Renderer>();
                    }
                    var sideGlowGo = CraftedPart("SideGlow", HazardMeshes.BoostSideGlow(), go.transform,
                        Vector3.zero, glowMat, false, false);

                    var pulse = go.AddComponent<BoostRampPulse>();
                    pulse.WaveRenderers = waveRends;
                    pulse.AccentRenderers = new[] { sideGlowGo.GetComponent<Renderer>() };
                    pulse.GlowColor = Palette.Boost;
                    pulse.BaseIntensity = 1.15f;
                    pulse.PeakIntensity = 2.90f;
                    pulse.Speed = 4.6f;
                }
            }
            else
            {
                Build.Part("Pad", PrimitiveType.Cube, go.transform, Vector3.zero,
                    new Vector3(7f, 0.10f, 5f), MatFactory.Glow(Palette.Boost, 1.6f));
                for (int i = 0; i < 3; i++)
                {
                    Build.Part("Arrow" + i, PrimitiveType.Cube, go.transform,
                        new Vector3(0f, 0.09f, -1.4f + i * 1.4f), new Vector3(3.2f, 0.06f, 0.5f),
                        MatFactory.Glow(Color.white, 2.4f), new Vector3(0f, 45f, 0f));
                }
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

            var blades = Build.Empty("Blades", housing.transform);
            if (UseCrafted)
            {
                if (UseReal)
                {
                    StaticBatchedPart("FanHousing", RealHazardMeshes.FanHousing(),
                        housing.transform.position, housing.transform.rotation, RealMat);
                    CraftedPart("Propeller", RealHazardMeshes.FanBlades(), blades.transform, Vector3.zero, RealMat);
                }
                else
                {
                    StaticBatchedPart("FanHousing", HazardMeshes.FanHousing(_theme),
                        housing.transform.position, housing.transform.rotation, SceneryMat);
                    CraftedPart("Propeller", HazardMeshes.FanBlades(), blades.transform, Vector3.zero,
                        MatFactory.Solid(Palette.Chrome, 0.85f, 0.65f));
                }
            }
            else
            {
                Build.Part("Housing", PrimitiveType.Cylinder, housing.transform, Vector3.zero,
                    new Vector3(4.2f, 0.6f, 4.2f), MatFactory.Solid(def.Wall, 0.5f), new Vector3(90f, 0f, 0f));
                for (int i = 0; i < 4; i++)
                {
                    Build.Part("Blade" + i, PrimitiveType.Cube, blades.transform, Vector3.zero,
                        new Vector3(3.4f, 0.16f, 0.9f), MatFactory.Solid(Palette.Chrome, 0.8f, 0.5f),
                        new Vector3(0f, 0f, i * 45f));
                }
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

            if (UseReal)
            {
                CraftedPart("Sign", RealHazardMeshes.WarningSign(friendly), go.transform, Vector3.zero, RealMat);
                return;
            }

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
