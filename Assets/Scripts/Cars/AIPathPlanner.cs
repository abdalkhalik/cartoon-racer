using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Output of one <see cref="AIPathPlanner"/> evaluation: chosen lateral offset across the safe
    /// road corridor plus a speed cap if needed for corners, rivals, or timing a moving hazard.
    /// </summary>
    public struct AIPathPlan
    {
        public float TargetLateral;
        public float SpeedCap;
        public bool AllBlocked;
        public bool UrgentDodge;
        public float SafeHalfWidth;
    }

    /// <summary>Cached launch geometry and safe ballistic landing speed for one jump ramp.</summary>
    public struct RampZone
    {
        public int WaypointIndex;
        public Vector3 Center;
        public Vector3 Forward;
        public Vector3 Right;
        public float HalfWidth;
        public float SafeLandingSpeed;
    }

    /// <summary>
    /// Staggered, zero-allocation lane planner owned by each AI rival.
    /// Runs at 5 Hz (staggered across grid slots so rivals never run in the same physics step),
    /// scoring 9 lanes across the safe road width over a 2.4 s look-ahead horizon along the curve
    /// of the road. Sweeps non-alloc spheres along 4 curved segments per lane (36 casts max),
    /// predicts moving/rotating obstacles at their future arrival positions, and treats other
    /// racers as moving boxes with side-by-side lane discipline.
    /// </summary>
    public class AIPathPlanner
    {
        // ---- Planner tuning constants ---------------------------------------------------
        public const int LaneCount = 9;                    // candidate lanes across safe road width
        public const int SegmentCount = 4;                 // 4 curved segments (5 points) => <= 36 casts
        public const float PlanIntervalSec = 0.20f;        // 5 Hz per rival (staggered across 5 slots)
        public const float HorizonSec = 2.40f;             // look-ahead travel horizon on normal surfaces (>= 2.0 s)
        public const float IceHorizonSec = 3.60f;          // extended look-ahead horizon on ice (>= 3.5 s)
        public const float SphereMarginM = 0.35f;          // extra sphere radius beyond vehicle half-width
        public const float MinSideClearanceM = 0.60f;      // strict minimum gap between side-by-side racers
        public const float BlockedObstacleCost = 850f;     // cost scale / (t + 0.25) for static/moving obstacle hit
        public const float BlockedRivalCost = 240f;        // cost scale / (t + 0.30) for future rival overlap
        public const float SideBySideCrossCost = 650f;     // heavy penalty for cutting across a side-by-side rival
        public const float MovingAheadSidePenalty = 55f;   // prefer passing behind moving hazards rather than in front
        public const float SwingFreeLaneBonus = 48f;       // bonus for lanes completely outside a moving obstacle's swing
        public const float IceSwingFreeLaneBonus = 145f;   // strong bonus on ice so swing-free bypass lanes come first
        public const float MovingMarginSec = 0.20f;        // arrival +/- time margin on normal surfaces
        public const float IceMovingMarginSec = 0.35f;     // arrival +/- time margin on ice
        public const float FullSpeedClearanceM = 0.60f;    // prefer full speed whenever arrival clearance >= 0.6 m
        public const float MinMovingSpeedFrac = 0.75f;     // swinging/rotating hazards never drop target below 75%
        public const float IceMinMovingSpeedFrac = 0.85f;  // on ice, swinging/rotating hazards never drop below 85%
        public const float StandstillIgnoreDistM = 12.0f;  // from standstill, ignore swinging hazards nearer than 12 m
        public const float RacingLineCostPerM = 4.2f;      // cost per metre away from desired racing line
        public const float HysteresisCostPerM = 5.5f;      // cost per metre change vs previous lane choice
        public const float MovingCommitHysteresis = 1.85f; // extra lane commitment while passing a moving hazard
        public const float WallClosenessCost = 20f;        // cubic edge penalty near corridor boundary
        public const float TankSideWallMarginM = 1.20f;    // required clearance from wall when two tanks are side by side
        public const float TankSideWallPenalty = 420f;     // heavy cost for squeezing a side-by-side tank near a wall
        public const float RivalBesideCost = 18f;          // gentle buffer cost next to a side-by-side rival
        public const float AllBlockedThreshold = 180f;     // lane block-cost threshold treated as blocked

        // Front-weighted sample times summing to HorizonSec (2.40 s) for crisp near-field accuracy.
        static readonly float[] SampleTimes = { 0.00f, 0.50f, 1.05f, 1.70f, 2.40f };

        // ---- Shared per-track obstacle cache (refreshed once when track changes, 0 per-tick allocs)
        struct MovingEntry
        {
            public MovingObstacle Obstacle;
            public float HalfX;
            public float HalfZ;
            public float Radius;
            public bool IsBox;
        }

        struct RotatingEntry
        {
            public RotatingObstacle Obstacle;
            public Vector3 HeadLocalOffset;
            public float HeadRadius;
        }

        struct FallingEntry
        {
            public FallingObject Obstacle;
            public float Radius;
        }

        static WaypointTrack _sharedTrack;
        static MovingEntry[] _sharedMoving = new MovingEntry[0];
        static RotatingEntry[] _sharedRotating = new RotatingEntry[0];
        static FallingEntry[] _sharedFalling = new FallingEntry[0];
        static float[] _sharedRampAirZone = new float[0];
        static RampZone[] _sharedRampZones = new RampZone[0];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _sharedTrack = null;
            _sharedMoving = new MovingEntry[0];
            _sharedRotating = new RotatingEntry[0];
            _sharedFalling = new FallingEntry[0];
            _sharedRampAirZone = new float[0];
            _sharedRampZones = new RampZone[0];
        }

        /// <summary>
        /// Returns per-waypoint jump-ramp airborne unloading weights (0..1) for <paramref name="track"/>,
        /// populated once per track alongside the obstacle cache with zero per-tick allocations.
        /// </summary>
        public static float[] RampAirZoneFor(WaypointTrack track)
        {
            if (track == null) return _sharedRampAirZone;
            EnsureTrackObstacles(track);
            return _sharedRampAirZone;
        }

        /// <summary>
        /// Returns precomputed jump-ramp launch geometry and safe ballistic landing speeds for
        /// <paramref name="track"/> (zero per-tick allocations).
        /// </summary>
        public static RampZone[] RampZonesFor(WaypointTrack track)
        {
            if (track == null) return _sharedRampZones;
            EnsureTrackObstacles(track);
            return _sharedRampZones;
        }

        /// <summary>Refreshes the shared moving/rotating/falling obstacle cache once per track.</summary>
        public static void EnsureTrackObstacles(WaypointTrack track)
        {
            if (track == null || _sharedTrack == track) return;
            _sharedTrack = track;

            var movers = Object.FindObjectsByType<MovingObstacle>(FindObjectsSortMode.None);
            var movingList = new List<MovingEntry>(movers.Length);
            for (int i = 0; i < movers.Length; i++)
            {
                var m = movers[i];
                if (m == null || !m.gameObject.activeInHierarchy) continue;

                float halfX = 1.2f;
                float halfZ = 1.2f;
                float radius = 1.2f;
                bool isBox = false;

                var box = m.GetComponent<BoxCollider>();
                if (box != null)
                {
                    Vector3 s = Vector3.Scale(box.size, m.transform.lossyScale) * 0.5f;
                    halfX = Mathf.Max(0.45f, s.x);
                    halfZ = Mathf.Max(0.45f, s.z);
                    radius = Mathf.Sqrt(halfX * halfX + halfZ * halfZ);
                    isBox = true;
                }
                else
                {
                    var sph = m.GetComponent<SphereCollider>();
                    if (sph != null)
                    {
                        float maxScale = Mathf.Max(m.transform.lossyScale.x, m.transform.lossyScale.z);
                        radius = Mathf.Max(0.6f, sph.radius * maxScale);
                        halfX = radius;
                        halfZ = radius;
                    }
                }

                movingList.Add(new MovingEntry
                {
                    Obstacle = m,
                    HalfX = halfX,
                    HalfZ = halfZ,
                    Radius = radius,
                    IsBox = isBox
                });
            }
            _sharedMoving = movingList.ToArray();

            var rotators = Object.FindObjectsByType<RotatingObstacle>(FindObjectsSortMode.None);
            var rotList = new List<RotatingEntry>(rotators.Length);
            for (int i = 0; i < rotators.Length; i++)
            {
                var r = rotators[i];
                if (r == null || !r.gameObject.activeInHierarchy) continue;
                // Only spinning hammers carry a swinging HazardImpulse head (ignore fan blades / whirlpool spokes).
                var head = r.GetComponentInChildren<HazardImpulse>();
                if (head == null) continue;

                Vector3 offset = r.transform.InverseTransformPoint(head.transform.position);
                float headR = 1.7f;
                var hb = head.GetComponent<BoxCollider>();
                if (hb != null)
                {
                    Vector3 hs = Vector3.Scale(hb.size, head.transform.lossyScale) * 0.5f;
                    headR = Mathf.Max(1.1f, Mathf.Max(hs.x, hs.z));
                }
                rotList.Add(new RotatingEntry
                {
                    Obstacle = r,
                    HeadLocalOffset = offset,
                    HeadRadius = headR
                });
            }
            _sharedRotating = rotList.ToArray();

            var fallers = Object.FindObjectsByType<FallingObject>(FindObjectsSortMode.None);
            var fallList = new List<FallingEntry>(fallers.Length);
            for (int i = 0; i < fallers.Length; i++)
            {
                var f = fallers[i];
                if (f == null || !f.gameObject.activeInHierarchy) continue;
                fallList.Add(new FallingEntry { Obstacle = f, Radius = 1.65f });
            }
            _sharedFalling = fallList.ToArray();

            // Cache jump ramp launch & airborne landing zones (no braking/cornering grip in air)
            // plus precomputed ballistic safe landing speeds so rivals line up straight and land on road.
            int wpCount = track.Count;
            _sharedRampAirZone = wpCount > 0 ? new float[wpCount] : new float[0];
            var rampList = new List<RampZone>(4);
            if (wpCount > 0)
            {
                var boxes = Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None);
                for (int i = 0; i < boxes.Length; i++)
                {
                    var b = boxes[i];
                    if (b == null || b.isTrigger || !b.gameObject.activeInHierarchy) continue;
                    if (b.name != "Slab" || b.transform.parent == null || b.transform.parent.name != "Ramp") continue;

                    Transform rampRoot = b.transform.parent;
                    int rWp = track.NearestIndex(rampRoot.position);
                    for (int k = 0; k <= 13; k++)
                    {
                        int idx = track.Wrap(rWp + k);
                        float w = k <= 10 ? 1.0f : 0.50f;
                        if (w > _sharedRampAirZone[idx]) _sharedRampAirZone[idx] = w;
                    }

                    Vector3 rampFwd = rampRoot.forward;
                    rampFwd.y = 0f;
                    if (rampFwd.sqrMagnitude > 1e-4f) rampFwd.Normalize();
                    else
                    {
                        rampFwd = track.Forward(rWp);
                        rampFwd.y = 0f;
                        rampFwd = rampFwd.sqrMagnitude > 1e-4f ? rampFwd.normalized : Vector3.forward;
                    }
                    Vector3 rampRight = Vector3.Cross(Vector3.up, rampFwd).normalized;
                    float rampHalfW = Mathf.Max(2.0f, b.size.x * 0.5f * Mathf.Abs(b.transform.lossyScale.x));

                    // Precompute highest launch speed (16 deg lip with real spring/downforce launch factor)
                    // whose straight ballistic landing stays cleanly on the road.
                    float safeSpeed = 18f;
                    Vector3 lipPos = rampRoot.position + rampFwd * 3.5f;
                    float lipY = rampRoot.position.y + 0.9f;
                    float maxLandLat = Mathf.Max(2.2f, track.Width * 0.5f - 1.6f);

                    for (float vTest = 34f; vTest >= 18f; vTest -= 1.0f)
                    {
                        float vy = vTest * 0.175f; // real vertical launch after spring compression & downforce
                        float vh = vTest * 0.97f;
                        float tAir = (vy + Mathf.Sqrt(vy * vy + 2f * 9.81f * 0.9f)) / 9.81f;
                        Vector3 pLand = lipPos + rampFwd * (vh * tAir);
                        int landWp = track.NearestIndex(pLand, rWp, 40);

                        float dh = Mathf.Max(0f, lipY - track.Point(landWp).y);
                        tAir = (vy + Mathf.Sqrt(vy * vy + 2f * 9.81f * dh)) / 9.81f;
                        pLand = lipPos + rampFwd * (vh * tAir);
                        landWp = track.NearestIndex(pLand, rWp, 40);

                        float landLat = Mathf.Abs(Vector3.Dot(pLand - track.Point(landWp), track.Right(landWp)));
                        Vector3 landFwd = track.Forward(landWp);
                        landFwd.y = 0f;
                        float landAngleDeg = landFwd.sqrMagnitude > 1e-4f
                            ? Vector3.Angle(rampFwd, landFwd.normalized)
                            : 0f;

                        if (landLat <= maxLandLat && landAngleDeg <= 32f)
                        {
                            safeSpeed = vTest;
                            break;
                        }
                    }

                    rampList.Add(new RampZone
                    {
                        WaypointIndex = rWp,
                        Center = rampRoot.position,
                        Forward = rampFwd,
                        Right = rampRight,
                        HalfWidth = rampHalfW,
                        SafeLandingSpeed = safeSpeed
                    });
                }
            }
            _sharedRampZones = rampList.ToArray();
        }

        // ---- Per-rival preallocated scratch buffers (zero per-tick allocations) ---------
        readonly RaycastHit[] _castHits = new RaycastHit[8];
        readonly Vector3[] _sampleCenters = new Vector3[SegmentCount + 1];
        readonly Vector3[] _sampleRights = new Vector3[SegmentCount + 1];
        readonly float[] _sampleTimes = new float[SegmentCount + 1];
        readonly float[] _sampleDists = new float[SegmentCount + 1];
        readonly Vector3[] _lanePts = new Vector3[SegmentCount + 1];
        readonly float[] _laneLatTable = new float[LaneCount];
        readonly float[] _staticHitDist = new float[LaneCount];

        // Nearby horizontal swinging obstacles for (lane, speedProfile) pair evaluation.
        const int MaxNearMoving = 4;
        struct NearMoving
        {
            public MovingEntry Entry;
            public Vector3 TrackCenter;
            public Vector3 TrackRight;
            public Vector3 ObsRight;
            public Vector3 ObsFwd;
            public float AlongGap;
            public float MinSwingLat;
            public float MaxSwingLat;
            public float PadExtentLat;
        }
        readonly NearMoving[] _nearMoving = new NearMoving[MaxNearMoving];
        int _nearMovingCount;

        // Cached active-racer projections for the current planning pass (at most 16 racers).
        const int MaxTrackedRacers = 16;
        struct RivalSnap
        {
            public float Lat;
            public float LongGap;
            public float Speed;
            public float HalfW;
            public float HalfL;
            public bool Alongside;
        }
        readonly RivalSnap[] _rivals = new RivalSnap[MaxTrackedRacers];
        int _rivalCount;

        bool _hasPlan;
        bool _hasComputedOnce;
        bool _wasAvoidingMovingHazard;
        float _lastChosenLat;
        float _timer;
        AIPathPlan _plan;

        // Committed (lane, speedProfile) pair for an approaching swinging obstacle until passed.
        bool _hasCommit;
        MovingObstacle _commitObstacle;
        float _commitLaneLat;
        float _commitSpeedCap;
        float _commitVGoal;
        float _commitAccel;
        float _commitDecel;
        float _commitSafeHalf;

        public AIPathPlan LastPlan { get { return _plan; } }
        public bool HasPlan { get { return _hasPlan; } }

        /// <summary>Clears any committed swinging-hazard plan so the next tick re-evaluates immediately.</summary>
        public void ClearCommit()
        {
            _hasCommit = false;
            _commitObstacle = null;
            _timer = 0f;
        }

        /// <summary>Resets planner state with a deterministic stagger offset by grid slot.</summary>
        public void Reset(int staggerSlot, float initialLateral)
        {
            // Keep initial safe lane until our staggered slot fires (0, 0.04, 0.08, 0.12, 0.16 s)
            // so rivals never execute their 5 Hz planner runs on the same physics step.
            _hasPlan = true;
            _hasComputedOnce = false;
            _wasAvoidingMovingHazard = false;
            _hasCommit = false;
            _commitObstacle = null;
            _lastChosenLat = initialLateral;
            _timer = (Mathf.Abs(staggerSlot) % 5) * (PlanIntervalSec * 0.20f);
            _plan = new AIPathPlan
            {
                TargetLateral = initialLateral,
                SpeedCap = float.MaxValue,
                AllBlocked = false,
                UrgentDodge = false,
                SafeHalfWidth = 4f
            };
        }

        /// <summary>Updates the remembered lane immediately after a wall-pivot or unstuck recovery.</summary>
        public void SnapLateral(float lateral)
        {
            _lastChosenLat = lateral;
            _wasAvoidingMovingHazard = false;
            _hasCommit = false;
            _commitObstacle = null;
            _plan.TargetLateral = lateral;
            _plan.SpeedCap = float.MaxValue;
            _plan.AllBlocked = false;
            _plan.UrgentDodge = false;
            _timer = 0f;
        }

        /// <summary>Returns half the vehicle's physical collider width in metres.</summary>
        public static float HalfWidthFor(VehicleType vehicle)
        {
            switch (vehicle)
            {
                case VehicleType.Bike: return 0.38f;
                case VehicleType.Speedboat: return 0.75f;
                case VehicleType.Boat: return 0.95f;
                case VehicleType.Tank: return 1.45f; // 2.9 m wide armour & tracks
                case VehicleType.Plane: return 2.45f;
                default: return 0.86f;
            }
        }

        /// <summary>Returns half the vehicle's physical collider length in metres.</summary>
        public static float HalfLengthFor(VehicleType vehicle)
        {
            switch (vehicle)
            {
                case VehicleType.Bike: return 1.68f;
                case VehicleType.Speedboat: return 2.55f;
                case VehicleType.Boat: return 2.25f;
                case VehicleType.Tank: return 2.18f;
                case VehicleType.Plane: return 2.20f;
                default: return 1.98f;
            }
        }

        /// <summary>Computes the usable lane half-width that keeps every wheel/hull cleanly off walls and shoulders.</summary>
        public static float SafeHalfWidthFor(WaypointTrack track, VehicleType vehicle)
        {
            float halfW = HalfWidthFor(vehicle);
            float pad;
            switch (vehicle)
            {
                case VehicleType.Bike: pad = 0.80f; break;
                case VehicleType.Tank: pad = 1.25f; break;
                case VehicleType.Plane: pad = 0.65f; break;
                case VehicleType.Boat:
                case VehicleType.Speedboat: pad = 0.85f; break;
                default: pad = 1.15f; break;
            }
            return Mathf.Max(0.8f, track.Width * 0.5f - (halfW + pad));
        }

        /// <summary>
        /// Advances the stagger timer and recomputes the lane plan at 5 Hz.
        /// Between evaluations returns the cached <see cref="AIPathPlan"/> with zero casts.
        /// </summary>
        public AIPathPlan Update(
            float dt,
            float simClock,
            CarController car,
            WaypointTrack track,
            int waypoint,
            float avgSpacing,
            float currentLateral,
            float preferredLateral,
            float targetSpeed,
            float brakeDecel,
            float sideMarginExtra,
            float maxYawRate = 1.4f,
            float maxLatRate = 5.5f,
            float lowGripT = 0f,
            bool ignoreCloseSwinging = false)
        {
            float safeHalf = SafeHalfWidthFor(track, car.Vehicle);
            if (!_hasPlan) _plan.SafeHalfWidth = safeHalf;

            _timer -= dt;
            if (_hasPlan && _timer > 1e-4f)
                return _plan;

            _timer = PlanIntervalSec;
            EnsureTrackObstacles(track);

            float ownHalfW = HalfWidthFor(car.Vehicle);
            float ownHalfL = HalfLengthFor(car.Vehicle);
            float sphereRadius = ownHalfW + SphereMarginM;
            float sideMargin = Mathf.Max(MinSideClearanceM, MinSideClearanceM + sideMarginExtra);
            float clampedLowGrip = Mathf.Clamp01(lowGripT);
            float horizon = Mathf.Lerp(HorizonSec, IceHorizonSec, clampedLowGrip);
            float horizonScale = horizon / HorizonSec;
            float curSpeed = Mathf.Max(0f, car.ForwardSpeed);
            float planSpeed = Mathf.Max(8f, Mathf.Max(curSpeed, targetSpeed * 0.78f));
            float realAccel = RealStartAccelFor(car.Vehicle, clampedLowGrip);
            float softBrakeDecel = Mathf.Min(Mathf.Max(3.0f, brakeDecel), clampedLowGrip > 0.5f ? 3.2f : 5.5f);
            float roadHalfW = track.Width * 0.5f;
            bool skipNearSwinging = ignoreCloseSwinging || curSpeed < 3.5f;

            // 1. Sample 5 track centre/right frames across the surface-aware horizon (3.6 s on ice,
            //    2.4 s elsewhere), integrating realistic speed ramp from actual speed.
            for (int k = 0; k <= SegmentCount; k++)
                _sampleTimes[k] = SampleTimes[k] * horizonScale;

            _sampleDists[0] = 0f;
            if (clampedLowGrip > 0.01f || curSpeed < 5.0f)
            {
                float vEst = curSpeed < 5.0f ? Mathf.Max(0.4f, curSpeed) : Mathf.Max(6f, curSpeed);
                float vGoal = Mathf.Max(6f, Mathf.Min(targetSpeed, car.TopSpeed * 1.15f));
                float estDecel = Mathf.Max(3.0f, brakeDecel);
                for (int k = 1; k <= SegmentCount; k++)
                {
                    float segDt = _sampleTimes[k] - _sampleTimes[k - 1];
                    float vNext = vGoal >= vEst
                        ? Mathf.Min(vGoal, vEst + realAccel * segDt)
                        : Mathf.Max(vGoal, vEst - estDecel * segDt);
                    _sampleDists[k] = _sampleDists[k - 1] + 0.5f * (vEst + vNext) * segDt;
                    vEst = vNext;
                }
            }
            else
            {
                for (int k = 1; k <= SegmentCount; k++)
                    _sampleDists[k] = _sampleTimes[k] * planSpeed;
            }

            float invSpacing = 1f / Mathf.Max(0.5f, avgSpacing);
            for (int k = 0; k <= SegmentCount; k++)
            {
                float d = _sampleDists[k];
                float steps = d * invSpacing;
                int lo = Mathf.FloorToInt(steps);
                float frac = steps - lo;
                int idxA = waypoint + lo;
                int idxB = idxA + 1;
                _sampleCenters[k] = Vector3.Lerp(track.Point(idxA), track.Point(idxB), frac);
                Vector3 rA = track.Right(idxA);
                Vector3 rB = track.Right(idxB);
                Vector3 rMix = Vector3.Lerp(rA, rB, frac);
                _sampleRights[k] = rMix.sqrMagnitude > 1e-4f ? rMix.normalized : rA;
            }

            // 2. Snapshot nearby active racers and nearby swinging hazards once per planner tick.
            SnapshotRacers(car, track, waypoint, ownHalfW, ownHalfL, sideMargin, planSpeed, horizon);

            float maxScanDist = Mathf.Max(_sampleDists[SegmentCount], planSpeed * horizon) + 10f;
            bool isWater = car.Vehicle.IsWater();
            bool isPlane = car.Vehicle == VehicleType.Plane;
            bool isTank = car.Vehicle == VehicleType.Tank;
            if (!isPlane)
                CollectNearMovingHazards(car, track, waypoint, maxScanDist, ownHalfL, sphereRadius, skipNearSwinging);
            else
                _nearMovingCount = 0;

            bool anyAlongside = false;
            for (int i = 0; i < _rivalCount; i++)
            {
                if (_rivals[i].Alongside) { anyAlongside = true; break; }
            }

            float yOffset = SweepHeightOffset(car);
            float curPosY = car.transform.position.y;
            float clampedPreferred = Mathf.Clamp(preferredLateral, -safeHalf, safeHalf);
            float startLat = Mathf.Clamp(currentLateral, -(roadHalfW + 1.5f), roadHalfW + 1.5f);
            float maxTurnAccel = Mathf.Max(4.2f, Mathf.Max(curSpeed, 8f) * Mathf.Max(0.35f, maxYawRate) * 0.72f);
            float effLatRate = Mathf.Max(2.5f, maxLatRate);
            float movingMargin = Mathf.Lerp(MovingMarginSec, IceMovingMarginSec, clampedLowGrip);

            // Allow outermost candidate lanes on wide car roads (e.g. Frost Peak 18 m) to use the
            // tarmac margin (still 0.55 m inside the edge line) to pass completely outside swing ranges.
            float bypassHalf = (car.Vehicle == VehicleType.Car && _nearMovingCount > 0)
                ? Mathf.Max(safeHalf, roadHalfW - (ownHalfW + 0.55f))
                : safeHalf;

            for (int l = 0; l < LaneCount; l++)
            {
                if (bypassHalf > safeHalf + 0.15f && LaneCount >= 5)
                {
                    if (l == 0) _laneLatTable[l] = -bypassHalf;
                    else if (l == LaneCount - 1) _laneLatTable[l] = bypassHalf;
                    else
                    {
                        float innerU = ((l - 1) / (float)(LaneCount - 3)) * 2f - 1f;
                        _laneLatTable[l] = innerU * safeHalf;
                    }
                }
                else
                {
                    float u = LaneCount > 1 ? (l / (float)(LaneCount - 1)) * 2f - 1f : 0f;
                    _laneLatTable[l] = u * safeHalf;
                }
            }

            // 2b. Verify committed (lane, speedProfile) pair for an approaching swinging obstacle:
            //     stay committed until passed; only re-plan if the committed pair actually fails.
            if (_hasCommit)
            {
                int commitIdx = FindNearMovingIndex(_commitObstacle);
                if (commitIdx < 0)
                {
                    _hasCommit = false;
                    _commitObstacle = null;
                }
                else
                {
                    NearMoving cm = _nearMoving[commitIdx];
                    if (cm.AlongGap < -(ownHalfL + cm.Entry.Radius + 1.2f))
                    {
                        _hasCommit = false;
                        _commitObstacle = null;
                    }
                    else
                    {
                        bool commitSafe = VerifyCommittedPair(
                            simClock, car, clampedLowGrip, curSpeed, targetSpeed, startLat, ownHalfW, ownHalfL,
                            sphereRadius, sideMargin, effLatRate, maxTurnAccel, movingMargin,
                            yOffset, isWater, isPlane, curPosY);
                        if (commitSafe)
                        {
                            float minMovingSpeed = targetSpeed * Mathf.Lerp(MinMovingSpeedFrac, IceMinMovingSpeedFrac, clampedLowGrip);
                            float commitCap = _commitSpeedCap < float.MaxValue * 0.5f
                                ? Mathf.Max(_commitSpeedCap, minMovingSpeed)
                                : float.MaxValue;
                            ApplySqueezeYield(currentLateral, _commitLaneLat, _commitSafeHalf, roadHalfW, ownHalfW, sideMargin, isTank, ref commitCap);
                            _hasPlan = true;
                            _hasComputedOnce = true;
                            _wasAvoidingMovingHazard = true;
                            _lastChosenLat = _commitLaneLat;
                            _plan = new AIPathPlan
                            {
                                TargetLateral = _commitLaneLat,
                                SpeedCap = commitCap,
                                AllBlocked = false,
                                UrgentDodge = false,
                                SafeHalfWidth = _commitSafeHalf
                            };
                            return _plan;
                        }
                        _hasCommit = false;
                    }
                }
            }

            // 3. Static sphere sweeps once per lane (<= 36 casts total, reused across all speed profiles).
            for (int l = 0; l < LaneCount; l++)
            {
                float laneLat = _laneLatTable[l];
                BuildLanePoints(startLat, laneLat, effLatRate, maxTurnAccel, yOffset, isWater, isPlane, curPosY);

                float staticDist = float.MaxValue;
                for (int s = 0; s < SegmentCount; s++)
                {
                    Vector3 a = _lanePts[s];
                    Vector3 b = _lanePts[s + 1];
                    Vector3 seg = b - a;
                    float segLen = seg.magnitude;
                    if (segLen < 0.05f) continue;

                    float hitFrac;
                    if (SweepSegmentBlocked(car, s, a, seg / segLen, segLen, sphereRadius, out hitFrac))
                    {
                        staticDist = Mathf.Lerp(_sampleDists[s], _sampleDists[s + 1], hitFrac);
                        break;
                    }
                }
                _staticHitDist[l] = staticDist;
            }

            // 4. When a horizontal swinging hazard is within horizon ahead, evaluate (lane, profile)
            //    pairs across full speed / 88% / 75% (never below 85% on ice, never waiting, never 0).
            if (_nearMovingCount > 0)
            {
                AIPathPlan pairPlan = PlanSwingingHazardPairs(
                    simClock, car, track, clampedLowGrip, horizon, movingMargin,
                    curSpeed, targetSpeed, realAccel, softBrakeDecel,
                    currentLateral, startLat, clampedPreferred, safeHalf, bypassHalf, roadHalfW,
                    ownHalfW, ownHalfL, sphereRadius, sideMargin, effLatRate, maxTurnAccel,
                    yOffset, isWater, isPlane, isTank, curPosY, anyAlongside, skipNearSwinging);
                _hasPlan = true;
                _hasComputedOnce = true;
                _wasAvoidingMovingHazard = true;
                _lastChosenLat = pairPlan.TargetLateral;
                _plan = pairPlan;
                return _plan;
            }

            // 5. Standard path (no horizontal swinging obstacle ahead): score 9 lanes once.
            float bestCost = float.MaxValue;
            float bestLat = clampedPreferred;
            float bestBlockCost = float.MaxValue;
            float bestClearDist = 0f;
            float bestHitTime = horizon;
            float bestClearRivalSpeed = float.MaxValue;
            bool bestHitByDynamic = false;
            bool anyUnblocked = false;
            bool bestUrgent = false;
            bool sawMovingHazard = false;

            float clampedCurrent = Mathf.Clamp(currentLateral, -safeHalf, safeHalf);
            float hysteresisRate = _wasAvoidingMovingHazard
                ? HysteresisCostPerM * MovingCommitHysteresis
                : HysteresisCostPerM;

            for (int l = 0; l < LaneCount; l++)
            {
                float laneLat = _laneLatTable[l];
                float u = safeHalf > 0.1f ? Mathf.Clamp(laneLat / safeHalf, -1f, 1f) : 0f;
                BuildLanePoints(startLat, laneLat, effLatRate, maxTurnAccel, yOffset, isWater, isPlane, curPosY);

                float earliestHitTime = float.MaxValue;
                float earliestHitDist = _sampleDists[SegmentCount];
                float blockerSpeed = 0f;
                bool hitByRival = false;
                bool hitByDynamic = false;
                float dynamicFrontPenalty = 0f;

                if (_staticHitDist[l] < float.MaxValue * 0.5f)
                {
                    earliestHitDist = _staticHitDist[l];
                    earliestHitTime = DistanceToTime(_staticHitDist[l], _sampleDists, _sampleTimes);
                }

                // 5a. Predictive check against rotating/falling/vertical-bobbing obstacles.
                EvaluateDynamicObstacles(
                    simClock, laneLat, sphereRadius, isWater, isPlane, clampedLowGrip, skipNearSwinging,
                    ref earliestHitTime, ref earliestHitDist, ref blockerSpeed, ref hitByRival,
                    ref hitByDynamic, ref dynamicFrontPenalty, ref sawMovingHazard);

                // 5b. Analytical moving-box check against other racers (future overlap + side-by-side).
                float sideBySidePenalty = 0f;
                float besideProximity = 0f;
                EvaluateRivalsForLane(
                    laneLat, clampedCurrent, ownHalfW, ownHalfL, sideMargin, planSpeed,
                    ref earliestHitTime, ref earliestHitDist, ref blockerSpeed, ref hitByRival,
                    ref hitByDynamic, ref sideBySidePenalty, ref besideProximity);

                // Side-by-side tanks must keep at least 1.2 m clear of walls/edges instead of squeezing out.
                if (isTank && anyAlongside)
                {
                    float wallEdgeClear = roadHalfW - (Mathf.Abs(laneLat) + ownHalfW);
                    if (wallEdgeClear < TankSideWallMarginM + 0.55f)
                    {
                        float squeeze = Mathf.Clamp01((TankSideWallMarginM + 0.55f - wallEdgeClear) / 0.80f);
                        sideBySidePenalty += TankSideWallPenalty * squeeze;
                    }
                }

                float blockCost = 0f;
                if (earliestHitTime < horizon + 0.01f)
                {
                    blockCost = hitByRival
                        ? BlockedRivalCost / (earliestHitTime + 0.30f)
                        : BlockedObstacleCost / (earliestHitTime + 0.25f);
                }
                blockCost += sideBySidePenalty;

                bool laneClear = blockCost < AllBlockedThreshold;
                if (laneClear) anyUnblocked = true;

                float distFromLine = Mathf.Abs(laneLat - clampedPreferred);
                float changeFromLast = _hasComputedOnce ? Mathf.Abs(laneLat - _lastChosenLat) : 0f;
                float edgeNorm = Mathf.Abs(u);
                float wallPenalty = edgeNorm * edgeNorm * edgeNorm * WallClosenessCost;

                float totalCost = blockCost + RaceField.LaneCost(car, track, waypoint, laneLat)
                                + dynamicFrontPenalty
                                + distFromLine * RacingLineCostPerM
                                + changeFromLast * hysteresisRate
                                + wallPenalty
                                + besideProximity * RivalBesideCost;

                if (totalCost < bestCost)
                {
                    bestCost = totalCost;
                    bestLat = laneLat;
                    bestBlockCost = blockCost;
                    bestClearDist = earliestHitDist;
                    bestHitTime = earliestHitTime;
                    bestClearRivalSpeed = hitByRival ? blockerSpeed : 0f;
                    bestHitByDynamic = hitByDynamic;
                    bestUrgent = !laneClear || earliestHitTime < 1.0f;
                }
            }

            // 6. Compute safe speed cap if every lane is blocked OR if squeezed behind a side-by-side rival.
            //    Swinging/rotating hazards NEVER lower target speed below 75% (85% on ice).
            float speedCap = float.MaxValue;
            if (!anyUnblocked)
            {
                float safeBrake = Mathf.Max(3.5f, brakeDecel);
                if (bestClearRivalSpeed > 0.5f)
                {
                    float gap = Mathf.Max(0f, bestClearDist - 3.0f);
                    float vMatch = Mathf.Sqrt(bestClearRivalSpeed * bestClearRivalSpeed + 2f * safeBrake * gap);
                    speedCap = Mathf.Min(speedCap, Mathf.Max(4f, Mathf.Min(vMatch, bestClearRivalSpeed + 1.0f)));
                }
                else if (bestHitByDynamic)
                {
                    float minMovingSpeed = targetSpeed * Mathf.Lerp(MinMovingSpeedFrac, IceMinMovingSpeedFrac, clampedLowGrip);
                    speedCap = Mathf.Min(speedCap, minMovingSpeed);
                }
                else
                {
                    float stopDist = Mathf.Max(0f, bestClearDist - (ownHalfL + 2.5f));
                    float minStaticSpeed = clampedLowGrip > 0f ? 8.5f : 3f;
                    speedCap = Mathf.Min(speedCap, Mathf.Max(minStaticSpeed, Mathf.Sqrt(2f * safeBrake * stopDist)));
                }
            }

            ApplySqueezeYield(currentLateral, bestLat, safeHalf, roadHalfW, ownHalfW, sideMargin, isTank, ref speedCap);

            _hasPlan = true;
            _hasComputedOnce = true;
            _wasAvoidingMovingHazard = sawMovingHazard;
            _lastChosenLat = bestLat;
            _plan = new AIPathPlan
            {
                TargetLateral = bestLat,
                SpeedCap = speedCap,
                AllBlocked = !anyUnblocked,
                UrgentDodge = bestUrgent || bestBlockCost > 80f,
                SafeHalfWidth = safeHalf
            };
            return _plan;
        }

        void BuildLanePoints(
            float startLat,
            float laneLat,
            float effLatRate,
            float maxTurnAccel,
            float yOffset,
            bool isWater,
            bool isPlane,
            float curPosY)
        {
            for (int k = 0; k <= SegmentCount; k++)
            {
                float latK;
                if (k == 0)
                {
                    latK = startLat;
                }
                else
                {
                    float tK = _sampleTimes[k];
                    float maxShiftK = Mathf.Min(effLatRate * tK, 0.5f * maxTurnAccel * tK * tK);
                    latK = Mathf.MoveTowards(startLat, laneLat, maxShiftK);
                }

                Vector3 p = _sampleCenters[k] + _sampleRights[k] * latK;
                if (isPlane)
                    p.y = Mathf.Max(_sampleCenters[k].y + 4.6f, curPosY);
                else if (isWater && WaterSurface.HasTrackField)
                    p.y = WaterSurface.BaseHeight(p.x, p.z) + yOffset;
                else
                    p.y = _sampleCenters[k].y + yOffset;
                _lanePts[k] = p;
            }
        }

        static float RealStartAccelFor(VehicleType vehicle, float lowGripT)
        {
            switch (vehicle)
            {
                case VehicleType.Bike: return Mathf.Lerp(13.5f, 8.5f, lowGripT);
                case VehicleType.Tank: return Mathf.Lerp(7.5f, 5.5f, lowGripT);
                case VehicleType.Boat:
                case VehicleType.Speedboat: return 10.0f;
                case VehicleType.Plane: return 12.0f;
                default: return Mathf.Lerp(16.5f, 9.5f, lowGripT);
            }
        }

        static float ComputeArrivalTime(float dist, float v0, float vGoal, float accel, float decel)
        {
            if (dist <= 0.05f) return 0f;
            float vStart = Mathf.Max(0.2f, v0);
            float vEnd = Mathf.Max(2.0f, vGoal);

            if (vEnd > vStart + 0.05f)
            {
                float a = Mathf.Max(2.0f, accel);
                float dRamp = (vEnd * vEnd - vStart * vStart) / (2f * a);
                if (dist <= dRamp)
                    return (-vStart + Mathf.Sqrt(vStart * vStart + 2f * a * dist)) / a;
                return (vEnd - vStart) / a + (dist - dRamp) / vEnd;
            }
            if (vEnd < vStart - 0.05f)
            {
                float d = Mathf.Max(2.0f, decel);
                float dRamp = (vStart * vStart - vEnd * vEnd) / (2f * d);
                if (dist <= dRamp)
                {
                    float disc = Mathf.Max(0f, vStart * vStart - 2f * d * dist);
                    return (vStart - Mathf.Sqrt(disc)) / d;
                }
                return (vStart - vEnd) / d + (dist - dRamp) / vEnd;
            }
            return dist / vStart;
        }

        static float DistanceToTime(float dist, float[] sampleDists, float[] sampleTimes)
        {
            if (dist <= 0f) return 0f;
            for (int k = 1; k <= SegmentCount; k++)
            {
                if (dist <= sampleDists[k])
                {
                    float span = Mathf.Max(0.05f, sampleDists[k] - sampleDists[k - 1]);
                    float frac = Mathf.Clamp01((dist - sampleDists[k - 1]) / span);
                    return Mathf.Lerp(sampleTimes[k - 1], sampleTimes[k], frac);
                }
            }
            return sampleTimes[SegmentCount];
        }

        void CollectNearMovingHazards(
            CarController car,
            WaypointTrack track,
            int ownWp,
            float maxDist,
            float ownHalfL,
            float sphereRadius,
            bool skipNearSwinging)
        {
            _nearMovingCount = 0;
            if (_sharedMoving.Length == 0 || track == null || track.Count == 0) return;

            float totalLen = Mathf.Max(1f, track.TotalLength);
            Vector3 ownPos = car.transform.position;
            float ownAlong = track.DistanceAlong(ownWp)
                           + Vector3.Dot(ownPos - track.Point(ownWp), track.Forward(ownWp));
            float ownY = ownPos.y;
            bool isWater = car.Vehicle.IsWater();

            for (int i = 0; i < _sharedMoving.Length; i++)
            {
                MovingEntry entry = _sharedMoving[i];
                MovingObstacle m = entry.Obstacle;
                if (m == null || !m.gameObject.activeInHierarchy) continue;

                Vector3 travel = m.PointB - m.PointA;
                float moveHalfXZ = 0.5f * Mathf.Sqrt(travel.x * travel.x + travel.z * travel.z);
                if (moveHalfXZ <= 0.05f) continue;

                Vector3 midObs = 0.5f * (m.PointA + m.PointB);
                if (!isWater && !m.RideWaterSurface && Mathf.Abs(midObs.y - ownY) > 4.5f) continue;

                int obsWp = track.NearestIndex(midObs, ownWp, 45);
                Vector3 wpCenter = track.Point(obsWp);
                Vector3 wpFwd = track.Forward(obsWp);
                Vector3 wpRight = track.Right(obsWp);
                float obsAlong = track.DistanceAlong(obsWp) + Vector3.Dot(midObs - wpCenter, wpFwd);

                float alongGap = obsAlong - ownAlong;
                if (alongGap > totalLen * 0.5f) alongGap -= totalLen;
                else if (alongGap < -totalLen * 0.5f) alongGap += totalLen;

                // From standstill or immediately after a knock, ignore swinging hazards nearer than 12 m.
                if (skipNearSwinging && alongGap < StandstillIgnoreDistM) continue;
                if (alongGap < -(ownHalfL + entry.Radius + 1.5f) || alongGap > maxDist) continue;

                Transform mTr = m.transform;
                Vector3 obsRight = mTr.right; obsRight.y = 0f;
                if (obsRight.sqrMagnitude > 1e-4f) obsRight.Normalize();
                else obsRight = wpRight;
                Vector3 obsFwd = new Vector3(-obsRight.z, 0f, obsRight.x);

                float latA = Vector3.Dot(m.PointA - wpCenter, wpRight);
                float latB = Vector3.Dot(m.PointB - wpCenter, wpRight);
                float obsLatHalf = entry.IsBox
                    ? Mathf.Abs(Vector3.Dot(obsRight, wpRight)) * entry.HalfX
                      + Mathf.Abs(Vector3.Dot(obsFwd, wpRight)) * entry.HalfZ
                    : entry.Radius;

                var nm = new NearMoving
                {
                    Entry = entry,
                    TrackCenter = wpCenter + wpFwd * Vector3.Dot(midObs - wpCenter, wpFwd),
                    TrackRight = wpRight,
                    ObsRight = obsRight,
                    ObsFwd = obsFwd,
                    AlongGap = alongGap,
                    MinSwingLat = Mathf.Min(latA, latB) - obsLatHalf,
                    MaxSwingLat = Mathf.Max(latA, latB) + obsLatHalf,
                    PadExtentLat = obsLatHalf + sphereRadius
                };

                // Insert sorted by AlongGap (nearest swinging obstacle first, max 4 slots).
                int insertAt = _nearMovingCount < MaxNearMoving ? _nearMovingCount++ : MaxNearMoving - 1;
                if (insertAt == MaxNearMoving - 1 && _nearMovingCount == MaxNearMoving
                    && _nearMoving[insertAt].AlongGap <= alongGap)
                    continue;

                while (insertAt > 0 && _nearMoving[insertAt - 1].AlongGap > alongGap)
                {
                    _nearMoving[insertAt] = _nearMoving[insertAt - 1];
                    insertAt--;
                }
                _nearMoving[insertAt] = nm;
            }
        }

        int FindNearMovingIndex(MovingObstacle obs)
        {
            if (obs == null) return -1;
            for (int i = 0; i < _nearMovingCount; i++)
                if (_nearMoving[i].Entry.Obstacle == obs) return i;
            return -1;
        }

        /// <summary>
        /// Computes minimum signed edge-to-edge clearance (metres, positive = clear air, negative = overlap)
        /// between the car's hull and a swinging obstacle across [tArr - margin, tArr + margin].
        /// </summary>
        float ComputeNearMovingClearanceM(
            in NearMoving nm,
            float simClock,
            float latAtObs,
            float tArr,
            float margin,
            float ownHalfW,
            bool isIce,
            out bool outsideWholeSwing,
            out bool behindObstacle)
        {
            float clearLeft = nm.MinSwingLat - (latAtObs + ownHalfW);
            float clearRight = (latAtObs - ownHalfW) - nm.MaxSwingLat;
            float swingEdgeClear = Mathf.Max(clearLeft, clearRight);
            outsideWholeSwing = swingEdgeClear >= 0.30f;

            MovingObstacle m = nm.Entry.Obstacle;
            float baseClock = (m.RideWaterSurface && Application.isPlaying) ? WaterSurface.Now : simClock;
            Vector3 carPtAtObs = nm.TrackCenter + nm.TrackRight * latAtObs;

            // Determine if this lane lies on the side the obstacle has just passed (moving away).
            Vector3 posAtArr = EvalMovingPos(m, baseClock + Mathf.Max(0f, tArr));
            Vector3 obsVel = EvalMovingPos(m, baseClock + Mathf.Max(0f, tArr + 0.15f))
                           - EvalMovingPos(m, baseClock + Mathf.Max(0f, tArr - 0.15f));
            obsVel.y = 0f;
            Vector3 toCar = carPtAtObs - posAtArr;
            toCar.y = 0f;
            behindObstacle = obsVel.sqrMagnitude > 0.04f && Vector3.Dot(toCar, obsVel) < -0.05f;

            if (outsideWholeSwing)
                return Mathf.Max(swingEdgeClear, 1.5f);

            float padR = nm.Entry.Radius + ownHalfW;
            float padHx = nm.Entry.HalfX + ownHalfW;
            float padHz = nm.Entry.HalfZ + ownHalfW;

            float minClear = float.MaxValue;
            int samples = isIce ? 5 : 3;
            for (int s = 0; s < samples; s++)
            {
                float frac = samples > 1 ? (s / (float)(samples - 1)) * 2f - 1f : 0f;
                float tSample = Mathf.Max(0f, tArr + frac * margin);
                Vector3 obsPos = EvalMovingPos(m, baseClock + tSample);
                float c = PointClearanceMovingObstacleXZ(carPtAtObs, obsPos, nm.Entry.IsBox, nm.ObsRight, nm.ObsFwd, padR, padHx, padHz);
                if (c < minClear) minClear = c;
            }
            return minClear;
        }

        static float PointClearanceMovingObstacleXZ(
            Vector3 pt,
            Vector3 obsPos,
            bool isBox,
            Vector3 obsRight,
            Vector3 obsFwd,
            float padR,
            float padHx,
            float padHz)
        {
            float dx = pt.x - obsPos.x;
            float dz = pt.z - obsPos.z;
            if (!isBox)
                return Mathf.Sqrt(dx * dx + dz * dz) - padR;

            float lx = Mathf.Abs(dx * obsRight.x + dz * obsRight.z) - padHx;
            float lz = Mathf.Abs(dx * obsFwd.x + dz * obsFwd.z) - padHz;
            if (lx > 0f && lz > 0f)
                return Mathf.Sqrt(lx * lx + lz * lz);
            return Mathf.Max(lx, lz);
        }

        bool VerifyCommittedPair(
            float simClock,
            CarController car,
            float lowGripT,
            float curSpeed,
            float targetSpeed,
            float startLat,
            float ownHalfW,
            float ownHalfL,
            float sphereRadius,
            float sideMargin,
            float effLatRate,
            float maxTurnAccel,
            float movingMargin,
            float yOffset,
            bool isWater,
            bool isPlane,
            float curPosY)
        {
            bool isIce = lowGripT > 0.5f;
            float checkMargin = movingMargin * 0.78f;
            float effVGoal = Mathf.Min(_commitVGoal, Mathf.Max(6f, targetSpeed));

            // 1. Verify committed pair still clears every nearby swinging hazard.
            for (int i = 0; i < _nearMovingCount; i++)
            {
                NearMoving nm = _nearMoving[i];
                if (nm.AlongGap < -(ownHalfL + 0.8f)) continue;
                float dist = Mathf.Max(0f, nm.AlongGap);
                float tArr = ComputeArrivalTime(dist, curSpeed, effVGoal, _commitAccel, _commitDecel);
                float maxShift = Mathf.Min(effLatRate * tArr, 0.5f * maxTurnAccel * tArr * tArr);
                float latAtObs = Mathf.MoveTowards(startLat, _commitLaneLat, maxShift);

                bool outside;
                bool behind;
                float clearM = ComputeNearMovingClearanceM(nm, simClock, latAtObs, tArr, checkMargin, ownHalfW, isIce, out outside, out behind);
                if (clearM < 0.15f) return false;
            }

            // 2. Verify no immediate static blocker or rival collision on the committed lane.
            BuildLanePoints(startLat, _commitLaneLat, effLatRate, maxTurnAccel, yOffset, isWater, isPlane, curPosY);
            for (int s = 0; s < 2 && s < SegmentCount; s++)
            {
                Vector3 a = _lanePts[s];
                Vector3 b = _lanePts[s + 1];
                Vector3 seg = b - a;
                float segLen = seg.magnitude;
                if (segLen < 0.05f) continue;
                float hitFrac;
                if (SweepSegmentBlocked(car, s, a, seg / segLen, segLen, sphereRadius, out hitFrac))
                {
                    float tHit = Mathf.Lerp(_sampleTimes[s], _sampleTimes[s + 1], hitFrac);
                    if (tHit < 1.1f) return false;
                }
            }

            for (int r = 0; r < _rivalCount; r++)
            {
                RivalSnap rv = _rivals[r];
                float minLatSep = ownHalfW + rv.HalfW + sideMargin;
                if (rv.Alongside)
                {
                    bool crosses = (startLat - rv.Lat) * (_commitLaneLat - rv.Lat) <= 0f
                                && Mathf.Abs(startLat - rv.Lat) > 0.25f;
                    if (crosses || Mathf.Abs(_commitLaneLat - rv.Lat) < minLatSep * 0.85f)
                        return false;
                }
                else if (rv.LongGap > 0f && rv.LongGap < 16f && Mathf.Abs(_commitLaneLat - rv.Lat) < minLatSep)
                {
                    if (effVGoal > rv.Speed + 3f) return false;
                }
            }

            return true;
        }

        AIPathPlan PlanSwingingHazardPairs(
            float simClock,
            CarController car,
            WaypointTrack track,
            float lowGripT,
            float horizon,
            float movingMargin,
            float curSpeed,
            float targetSpeed,
            float realAccel,
            float softBrakeDecel,
            float currentLateral,
            float startLat,
            float clampedPreferred,
            float safeHalf,
            float bypassHalf,
            float roadHalfW,
            float ownHalfW,
            float ownHalfL,
            float sphereRadius,
            float sideMargin,
            float effLatRate,
            float maxTurnAccel,
            float yOffset,
            bool isWater,
            bool isPlane,
            bool isTank,
            float curPosY,
            bool anyAlongside,
            bool skipNearSwinging)
        {
            bool isIce = lowGripT > 0.5f;
            float clampedCurrent = Mathf.Clamp(currentLateral, -bypassHalf, bypassHalf);

            // Speed profiles to compare: 100%, 88%, 75% (on ice: 100%, 92%, 85% — never below 85% on ice, never 0).
            float floorFrac = Mathf.Lerp(MinMovingSpeedFrac, IceMinMovingSpeedFrac, lowGripT);
            float midFrac = Mathf.Lerp(0.88f, 0.92f, lowGripT);
            float vTarget = Mathf.Max(6f, targetSpeed);

            // Three tiers:
            //   Tier 1: full speed (p == 0) with clearance >= 0.60 m (preferred over slowing down)
            //   Tier 2: any profile (100/88/75%) with positive clearance > 0 m (pick largest clearance)
            //   Tier 3: nothing free — take the lane behind the obstacle at full speed and accept a knock
            bool foundFullClear = false;
            float bestFullScore = float.NegativeInfinity;
            float fullLat = clampedPreferred;

            bool foundAnyClear = false;
            float bestAnyScore = float.NegativeInfinity;
            float anyLat = clampedPreferred;
            float anySpeedCap = float.MaxValue;
            float anyVGoal = vTarget;

            float bestFallbackScore = float.NegativeInfinity;
            float fallbackLat = clampedPreferred;

            for (int p = 0; p < 3; p++)
            {
                float profVGoal;
                float profSpeedCap;
                if (p == 0)
                {
                    profVGoal = vTarget;
                    profSpeedCap = float.MaxValue;
                }
                else if (p == 1)
                {
                    profVGoal = vTarget * midFrac;
                    profSpeedCap = profVGoal;
                }
                else
                {
                    profVGoal = vTarget * floorFrac;
                    profSpeedCap = profVGoal;
                }

                float profEvalSpeed = Mathf.Max(6f, 0.5f * (Mathf.Max(curSpeed, 4f) + profVGoal));

                for (int l = 0; l < LaneCount; l++)
                {
                    float laneLat = _laneLatTable[l];

                    float earliestNonMovingT = float.MaxValue;
                    float earliestNonMovingDist = _sampleDists[SegmentCount];
                    float blockerSpeed = 0f;
                    bool hitByRival = false;
                    bool unusedDyn = false;
                    bool unusedSaw = false;
                    float unusedPen = 0f;

                    // a) Static hit reused from single-pass sphere casts (no extra casts).
                    if (_staticHitDist[l] < float.MaxValue * 0.5f)
                    {
                        earliestNonMovingDist = _staticHitDist[l];
                        earliestNonMovingT = ComputeArrivalTime(earliestNonMovingDist, curSpeed, profVGoal, realAccel, softBrakeDecel);
                    }

                    // b) Rotating / falling hazards along this lane.
                    BuildLanePoints(startLat, laneLat, effLatRate, maxTurnAccel, yOffset, isWater, isPlane, curPosY);
                    EvaluateNonHorizontalDynamic(
                        laneLat, sphereRadius, isWater, isPlane, skipNearSwinging,
                        ref earliestNonMovingT, ref earliestNonMovingDist, ref blockerSpeed, ref hitByRival,
                        ref unusedDyn, ref unusedPen, ref unusedSaw);

                    // c) Other racers (moving boxes + side-by-side clearance).
                    float sideBySidePenalty = 0f;
                    float besideProximity = 0f;
                    EvaluateRivalsForLane(
                        laneLat, clampedCurrent, ownHalfW, ownHalfL, sideMargin, profEvalSpeed,
                        ref earliestNonMovingT, ref earliestNonMovingDist, ref blockerSpeed, ref hitByRival,
                        ref unusedDyn, ref sideBySidePenalty, ref besideProximity);

                    if (isTank && anyAlongside)
                    {
                        float wallEdgeClear = roadHalfW - (Mathf.Abs(laneLat) + ownHalfW);
                        if (wallEdgeClear < TankSideWallMarginM + 0.55f)
                        {
                            float squeeze = Mathf.Clamp01((TankSideWallMarginM + 0.55f - wallEdgeClear) / 0.80f);
                            sideBySidePenalty += TankSideWallPenalty * squeeze;
                        }
                    }

                    bool nonMovingBlocked = sideBySidePenalty >= AllBlockedThreshold
                                         || (!hitByRival && earliestNonMovingT < 1.35f)
                                         || (hitByRival && earliestNonMovingT < 0.90f);

                    // d) Compute exact minimum edge clearance across all nearby swinging hazards at THIS profile's arrival time.
                    float minMovingClear = float.MaxValue;
                    bool allOutsideSwing = true;
                    bool behindNearest = false;

                    for (int mIdx = 0; mIdx < _nearMovingCount; mIdx++)
                    {
                        NearMoving nm = _nearMoving[mIdx];
                        if (nm.AlongGap < -(ownHalfL + 0.8f)) continue;

                        float dist = Mathf.Max(0f, nm.AlongGap);
                        float tArr = ComputeArrivalTime(dist, curSpeed, profVGoal, realAccel, softBrakeDecel);
                        float maxShift = Mathf.Min(effLatRate * tArr, 0.5f * maxTurnAccel * tArr * tArr);
                        float latAtObs = Mathf.MoveTowards(startLat, laneLat, maxShift);

                        bool outside;
                        bool behind;
                        float clearM = ComputeNearMovingClearanceM(nm, simClock, latAtObs, tArr, movingMargin, ownHalfW, isIce, out outside, out behind);
                        if (!outside) allOutsideSwing = false;
                        if (mIdx == 0) behindNearest = behind;
                        if (clearM < minMovingClear) minMovingClear = clearM;
                    }

                    float distFromLine = Mathf.Abs(laneLat - clampedPreferred);
                    float changeFromLast = _hasComputedOnce ? Mathf.Abs(laneLat - _lastChosenLat) : 0f;
                    float swingBonusM = allOutsideSwing ? (isIce ? 1.8f : 0.65f) : 0f;
                    float behindBonusM = behindNearest ? 0.35f : 0f;
                    float rivalBufPenalty = besideProximity * 0.30f;

                    if (!nonMovingBlocked && p == 0 && minMovingClear >= FullSpeedClearanceM)
                    {
                        // Tier 1: full speed with >= 0.6 m clearance — prefer largest clearance, bypass bonus, clean line.
                        float cappedClear = Mathf.Min(minMovingClear, 3.2f);
                        float score = cappedClear + swingBonusM + behindBonusM
                                    - distFromLine * 0.08f
                                    - changeFromLast * 0.10f
                                    - rivalBufPenalty;
                        if (score > bestFullScore)
                        {
                            bestFullScore = score;
                            fullLat = laneLat;
                            foundFullClear = true;
                        }
                    }

                    if (!nonMovingBlocked && minMovingClear > 0.0f)
                    {
                        // Tier 2: positive clearance on any profile — choose largest clearance at arrival.
                        float profBias = p == 0 ? 0.25f : (p == 1 ? 0.10f : 0f);
                        float score = minMovingClear + swingBonusM + behindBonusM + profBias
                                    - distFromLine * 0.05f
                                    - changeFromLast * 0.06f
                                    - rivalBufPenalty;
                        if (score > bestAnyScore)
                        {
                            bestAnyScore = score;
                            anyLat = laneLat;
                            anySpeedCap = profSpeedCap;
                            anyVGoal = profVGoal;
                            foundAnyClear = true;
                        }
                    }

                    if (p == 0)
                    {
                        // Tier 3 fallback: take the lane behind the obstacle at full speed and accept a knock.
                        float fbScore = (behindNearest ? 4.0f : 0f)
                                      + minMovingClear
                                      - (nonMovingBlocked ? 6.0f : 0f)
                                      - distFromLine * 0.12f
                                      - rivalBufPenalty;
                        if (fbScore > bestFallbackScore)
                        {
                            bestFallbackScore = fbScore;
                            fallbackLat = laneLat;
                        }
                    }
                }
            }

            float bestLat;
            float bestSpeedCap;
            float bestVGoal;
            bool clearChosen;

            if (foundFullClear)
            {
                bestLat = fullLat;
                bestSpeedCap = float.MaxValue;
                bestVGoal = vTarget;
                clearChosen = true;
            }
            else if (foundAnyClear)
            {
                bestLat = anyLat;
                bestSpeedCap = anySpeedCap;
                bestVGoal = anyVGoal;
                clearChosen = true;
            }
            else
            {
                // Nothing is free: take the lane where the obstacle has just passed at full speed and accept a knock.
                bestLat = fallbackLat;
                bestSpeedCap = float.MaxValue;
                bestVGoal = vTarget;
                clearChosen = false;
            }

            float chosenSafeHalf = Mathf.Abs(bestLat) > safeHalf + 0.05f ? bypassHalf : safeHalf;
            ApplySqueezeYield(currentLateral, bestLat, chosenSafeHalf, roadHalfW, ownHalfW, sideMargin, isTank, ref bestSpeedCap);

            if (clearChosen)
            {
                _hasCommit = true;
                _commitObstacle = _nearMoving[0].Entry.Obstacle;
                _commitLaneLat = bestLat;
                _commitSpeedCap = bestSpeedCap;
                _commitVGoal = bestVGoal;
                _commitAccel = realAccel;
                _commitDecel = softBrakeDecel;
                _commitSafeHalf = chosenSafeHalf;
            }
            else
            {
                _hasCommit = false;
                _commitObstacle = null;
            }

            return new AIPathPlan
            {
                TargetLateral = bestLat,
                SpeedCap = bestSpeedCap,
                AllBlocked = !clearChosen,
                UrgentDodge = !clearChosen,
                SafeHalfWidth = chosenSafeHalf
            };
        }

        void EvaluateNonHorizontalDynamic(
            float laneLat,
            float sphereRadius,
            bool isWater,
            bool isPlane,
            bool skipNearSwinging,
            ref float earliestHitTime,
            ref float earliestHitDist,
            ref float blockerSpeed,
            ref bool hitByRival,
            ref bool hitByDynamic,
            ref float dynamicFrontPenalty,
            ref bool sawMovingHazard)
        {
            if (isWater || isPlane) return;
            Vector3 spanMid = _lanePts[SegmentCount / 2];
            float spanHalfBase = 0.55f * _sampleDists[SegmentCount] + sphereRadius + 12f;

            for (int rIdx = 0; rIdx < _sharedRotating.Length; rIdx++)
            {
                RotatingEntry entry = _sharedRotating[rIdx];
                RotatingObstacle r = entry.Obstacle;
                if (r == null || !r.gameObject.activeInHierarchy) continue;

                Vector3 pivot = r.transform.position;
                if (skipNearSwinging && DistSqXZ(pivot, _lanePts[0]) < StandstillIgnoreDistM * StandstillIgnoreDistM)
                    continue;
                float reach = entry.HeadLocalOffset.magnitude + entry.HeadRadius + sphereRadius;
                float broad = 0.55f * _sampleDists[SegmentCount] + reach + 6f;
                if (DistSqXZ(pivot, spanMid) > broad * broad) continue;

                Vector3 axis = r.Axis.sqrMagnitude > 1e-4f ? r.Axis.normalized : Vector3.up;
                Quaternion curRot = r.transform.rotation;
                float padR = entry.HeadRadius + sphereRadius;

                for (int k = 1; k <= SegmentCount; k++)
                {
                    float tA = _sampleTimes[k - 1];
                    float tB = _sampleTimes[k];
                    if (tA >= earliestHitTime) break;

                    Vector3 a = _lanePts[k - 1];
                    Vector3 b = _lanePts[k];
                    float frac = ClosestFracOnSegmentXZ(a, b, pivot);
                    float tEst = Mathf.Lerp(tA, tB, frac);

                    bool hammerHit = false;
                    float bestHammerT = float.MaxValue;
                    float bestHammerFrac = 1f;
                    for (int hSample = -1; hSample <= 1; hSample++)
                    {
                        float tCheck = Mathf.Clamp(tEst + hSample * 0.14f, tA, tB);
                        Quaternion futRot = Quaternion.AngleAxis(r.DegreesPerSecond * tCheck, axis) * curRot;
                        Vector3 headWorld = pivot + futRot * entry.HeadLocalOffset;
                        float hitSegT;
                        if (SegmentHitsCircleXZ(a, b, headWorld, padR, out hitSegT))
                        {
                            float tHit = Mathf.Lerp(tA, tB, hitSegT);
                            if (tHit < bestHammerT)
                            {
                                bestHammerT = tHit;
                                bestHammerFrac = hitSegT;
                                hammerHit = true;
                            }
                        }
                    }

                    if (hammerHit)
                    {
                        sawMovingHazard = true;
                        if (bestHammerT < earliestHitTime)
                        {
                            earliestHitTime = bestHammerT;
                            earliestHitDist = Mathf.Lerp(_sampleDists[k - 1], _sampleDists[k], bestHammerFrac);
                            blockerSpeed = 0f;
                            hitByRival = false;
                            hitByDynamic = true;
                        }
                        break;
                    }
                }
            }

            for (int fIdx = 0; fIdx < _sharedFalling.Length; fIdx++)
            {
                FallingEntry entry = _sharedFalling[fIdx];
                FallingObject f = entry.Obstacle;
                if (f == null || !f.gameObject.activeInHierarchy) continue;

                Vector3 fPos = f.transform.position;
                float padR = entry.Radius + sphereRadius;
                float broad = spanHalfBase + padR;
                if (DistSqXZ(fPos, spanMid) > broad * broad) continue;

                for (int k = 1; k <= SegmentCount; k++)
                {
                    float tA = _sampleTimes[k - 1];
                    float tB = _sampleTimes[k];
                    if (tA >= earliestHitTime) break;

                    Vector3 a = _lanePts[k - 1];
                    Vector3 b = _lanePts[k];
                    float hitSegT;
                    if (SegmentHitsCircleXZ(a, b, fPos, padR, out hitSegT))
                    {
                        float roadY = Mathf.Lerp(_sampleCenters[k - 1].y, _sampleCenters[k].y, hitSegT);
                        if (fPos.y - roadY < 8.5f)
                        {
                            float tHit = Mathf.Lerp(tA, tB, hitSegT);
                            if (tHit < earliestHitTime)
                            {
                                earliestHitTime = tHit;
                                earliestHitDist = Mathf.Lerp(_sampleDists[k - 1], _sampleDists[k], hitSegT);
                                blockerSpeed = 0f;
                                hitByRival = false;
                                hitByDynamic = true;
                            }
                            break;
                        }
                    }
                }
            }
        }

        static float SweepHeightOffset(CarController car)
        {
            switch (car.Vehicle)
            {
                case VehicleType.Boat:
                case VehicleType.Speedboat: return 0.85f;
                case VehicleType.Bike: return 0.95f;
                case VehicleType.Tank: return 1.25f;
                case VehicleType.Plane: return 4.60f;
                default: return 1.10f;
            }
        }

        bool SweepSegmentBlocked(
            CarController car, int segIndex, Vector3 origin, Vector3 dir, float dist, float radius, out float hitFrac)
        {
            hitFrac = 1f;
            int count = Physics.SphereCastNonAlloc(
                origin, radius, dir, _castHits, dist, ~0, QueryTriggerInteraction.Ignore);

            float bestDist = float.MaxValue;
            bool blocked = false;
            Transform ownTr = car.transform;
            Rigidbody ownBody = car.Body;

            for (int i = 0; i < count; i++)
            {
                RaycastHit h = _castHits[i];
                Collider col = h.collider;
                if (col == null) continue;
                if (h.rigidbody == ownBody) continue;
                if (col.transform == ownTr || col.transform.IsChildOf(ownTr)) continue;

                // Ignore drivable surfaces facing up (road, shoulders, hills, jump ramps).
                if (h.normal.y > 0.60f) continue;

                // Ignore road/shoulder/ramp/light-cone colliders by component or name.
                if (col.TryGetComponent(out OffRoadSurface _)) continue;
                string n = col.name;
                if (n == "Road" || n == "Floor" || n == "Slab" || n == "DirtPath" || n == "TrafficCone")
                    continue;
                // On curved future segments the lane points themselves stay strictly inside
                // [-safeHalf, +safeHalf]; skip straight-chord false positives against track guardrails
                // (keep s <= 1 active for slow-turning tanks so they see walls ~22 m ahead).
                int wallSkipSeg = car.Vehicle == VehicleType.Tank ? 2 : 1;
                if (segIndex >= wallSkipSeg && (n == "Wall_L" || n == "Wall_R"))
                    continue;

                // Ignore friendly triggers/boosts if any non-trigger child exists, and ignore vehicles
                // or moving/rotating/falling obstacles (all evaluated analytically at future time).
                if (h.rigidbody != null)
                {
                    if (h.rigidbody.TryGetComponent(out CarController _)) continue;
                    if (h.rigidbody.TryGetComponent(out MovingObstacle _)) continue;
                    if (h.rigidbody.TryGetComponent(out RotatingObstacle _)) continue;
                    if (h.rigidbody.TryGetComponent(out FallingObject _)) continue;
                }
                else
                {
                    if (col.TryGetComponent(out MovingObstacle _)) continue;
                    if (col.TryGetComponent(out RotatingObstacle _)) continue;
                    if (col.TryGetComponent(out FallingObject _)) continue;
                }

                // Distance 0 means already overlapping at segment start — still treat as immediate block.
                float d = h.distance;
                if (d < bestDist)
                {
                    bestDist = d;
                    blocked = true;
                }
            }

            if (blocked)
                hitFrac = Mathf.Clamp01(bestDist / Mathf.Max(0.05f, dist));
            return blocked;
        }

        void EvaluateDynamicObstacles(
            float simClock,
            float laneLat,
            float sphereRadius,
            bool isWater,
            bool isPlane,
            float lowGripT,
            bool skipNearSwinging,
            ref float earliestHitTime,
            ref float earliestHitDist,
            ref float blockerSpeed,
            ref bool hitByRival,
            ref bool hitByDynamic,
            ref float dynamicFrontPenalty,
            ref bool sawMovingHazard)
        {
            Vector3 spanMid = _lanePts[SegmentCount / 2];
            float spanHalfBase = 0.55f * _sampleDists[SegmentCount] + sphereRadius + 12f;
            float leadWindow = Mathf.Lerp(0.12f, 0.18f, Mathf.Clamp01(lowGripT));

            // 1. Moving obstacles (Buoy, FloatingLog, RollingBoulder/snowball, MovingWall, Balloon).
            for (int mIdx = 0; mIdx < _sharedMoving.Length; mIdx++)
            {
                MovingEntry entry = _sharedMoving[mIdx];
                MovingObstacle m = entry.Obstacle;
                if (m == null || !m.gameObject.activeInHierarchy) continue;

                // Broad-phase XZ distance against path span (allows obstacles anywhere along hills).
                Vector3 midObs = 0.5f * (m.PointA + m.PointB);
                Vector3 travelSpan = m.PointB - m.PointA;
                float moveHalfXZ = 0.5f * Mathf.Sqrt(travelSpan.x * travelSpan.x + travelSpan.z * travelSpan.z);
                if (skipNearSwinging && moveHalfXZ > 0.05f && DistSqXZ(midObs, _lanePts[0]) < StandstillIgnoreDistM * StandstillIgnoreDistM)
                    continue;
                float broad = spanHalfBase + entry.Radius + moveHalfXZ;
                if (DistSqXZ(midObs, spanMid) > broad * broad) continue;

                Transform mTr = m.transform;
                Vector3 obsRight = mTr.right; obsRight.y = 0f;
                if (obsRight.sqrMagnitude > 1e-4f) obsRight.Normalize();
                else obsRight = Vector3.right;
                Vector3 obsFwd = new Vector3(-obsRight.z, 0f, obsRight.x);

                float padR = entry.Radius + sphereRadius;
                float padHx = entry.HalfX + sphereRadius;
                float padHz = entry.HalfZ + sphereRadius;
                bool movesXZ = moveHalfXZ > 0.05f;
                float baseClock = (m.RideWaterSurface && Application.isPlaying) ? WaterSurface.Now : simClock;

                for (int k = 1; k <= SegmentCount; k++)
                {
                    float tA = _sampleTimes[k - 1];
                    float tB = _sampleTimes[k];
                    if (tA >= earliestHitTime) break;

                    Vector3 a = _lanePts[k - 1];
                    Vector3 b = _lanePts[k];

                    // Project obstacle onto segment to find exact arrival time (no tunnelling at 38 m/s).
                    float frac = ClosestFracOnSegmentXZ(a, b, midObs);
                    float tEst = Mathf.Lerp(tA, tB, frac);
                    Vector3 futurePos = EvalMovingPos(m, baseClock + tEst);

                    if (movesXZ)
                    {
                        frac = ClosestFracOnSegmentXZ(a, b, futurePos);
                        tEst = Mathf.Lerp(tA, tB, frac);
                        futurePos = EvalMovingPos(m, baseClock + tEst);
                    }

                    if (!isWater && !m.RideWaterSurface)
                    {
                        float segY = Mathf.Lerp(a.y, b.y, frac);
                        if (Mathf.Abs(futurePos.y - segY) > (isPlane ? 4.0f : 3.5f))
                            continue;
                    }

                    bool hit = false;
                    float bestSegT = 1f;
                    if (movesXZ)
                    {
                        // Sweep a tight forward-biased arrival window [-0.04 s, 0, +lead] using
                        // MovingObstacle's real PingPong+SmoothStep motion so lanes right in front
                        // of an oncoming snowball/wall are rejected while the opening lane behind
                        // it remains wide open (never turning a fast ball into a full-width wall).
                        for (int sw = 0; sw < 3; sw++)
                        {
                            float dtOff = sw == 0 ? -0.04f
                                        : sw == 1 ? 0f
                                        : leadWindow;
                            Vector3 pSw = sw == 1 ? futurePos : EvalMovingPos(m, baseClock + Mathf.Max(0f, tEst + dtOff));
                            float segT;
                            bool hitSw = entry.IsBox
                                ? SegmentHitsOrientedBoxXZ(a, b, pSw, obsRight, obsFwd, padHx, padHz, out segT)
                                : SegmentHitsCircleXZ(a, b, pSw, padR, out segT);
                            if (hitSw)
                            {
                                hit = true;
                                if (segT < bestSegT) bestSegT = segT;
                            }
                        }
                    }
                    else
                    {
                        hit = entry.IsBox
                            ? SegmentHitsOrientedBoxXZ(a, b, futurePos, obsRight, obsFwd, padHx, padHz, out bestSegT)
                            : SegmentHitsCircleXZ(a, b, futurePos, padR, out bestSegT);
                    }

                    if (hit)
                    {
                        sawMovingHazard = true;
                        float tHit = Mathf.Lerp(tA, tB, bestSegT);
                        if (tHit < earliestHitTime)
                        {
                            earliestHitTime = tHit;
                            earliestHitDist = Mathf.Lerp(_sampleDists[k - 1], _sampleDists[k], bestSegT);
                            blockerSpeed = 0f;
                            hitByRival = false;
                            hitByDynamic = true;
                        }
                        break;
                    }
                    else if (movesXZ && frac > 0.02f && frac < 0.98f)
                    {
                        // Passing clear on this segment: bias toward passing BEHIND the moving hazard
                        // rather than squeezing across in front of its direction of travel.
                        Vector3 obsVel = EvalMovingPos(m, baseClock + tEst + 0.16f)
                                       - EvalMovingPos(m, baseClock + Mathf.Max(0f, tEst - 0.16f));
                        obsVel.y = 0f;
                        float velSq = obsVel.sqrMagnitude;
                        if (velSq > 0.04f)
                        {
                            Vector3 laneAtPass = Vector3.Lerp(a, b, frac);
                            Vector3 toLane = laneAtPass - futurePos;
                            toLane.y = 0f;
                            float distToLane = toLane.magnitude;
                            float warnSpan = padR + 2.4f;
                            if (distToLane < warnSpan)
                            {
                                float dirDot = Vector3.Dot(toLane, obsVel) / (Mathf.Max(0.01f, distToLane) * Mathf.Sqrt(velSq));
                                if (dirDot > 0.25f)
                                {
                                    float prox = 1f - Mathf.Clamp01((distToLane - padR) / 2.4f);
                                    dynamicFrontPenalty += MovingAheadSidePenalty * dirDot * prox;
                                    sawMovingHazard = true;
                                }
                            }
                        }
                    }
                }
            }

            if (isWater || isPlane) return;

            // 2. Spinning hammers (predict head position along rotation arc at arrival time).
            for (int rIdx = 0; rIdx < _sharedRotating.Length; rIdx++)
            {
                RotatingEntry entry = _sharedRotating[rIdx];
                RotatingObstacle r = entry.Obstacle;
                if (r == null || !r.gameObject.activeInHierarchy) continue;

                Vector3 pivot = r.transform.position;
                if (skipNearSwinging && DistSqXZ(pivot, _lanePts[0]) < StandstillIgnoreDistM * StandstillIgnoreDistM)
                    continue;
                float reach = entry.HeadLocalOffset.magnitude + entry.HeadRadius + sphereRadius;
                float broad = 0.55f * _sampleDists[SegmentCount] + reach + 6f;
                if (DistSqXZ(pivot, spanMid) > broad * broad) continue;

                Vector3 axis = r.Axis.sqrMagnitude > 1e-4f ? r.Axis.normalized : Vector3.up;
                Quaternion curRot = r.transform.rotation;
                float padR = entry.HeadRadius + sphereRadius;

                for (int k = 1; k <= SegmentCount; k++)
                {
                    float tA = _sampleTimes[k - 1];
                    float tB = _sampleTimes[k];
                    if (tA >= earliestHitTime) break;

                    Vector3 a = _lanePts[k - 1];
                    Vector3 b = _lanePts[k];
                    float frac = ClosestFracOnSegmentXZ(a, b, pivot);
                    float tEst = Mathf.Lerp(tA, tB, frac);

                    // Test 3 times across the pass window so fast-swinging hammer heads cannot slip past.
                    bool hammerHit = false;
                    float bestHammerT = float.MaxValue;
                    float bestHammerFrac = 1f;
                    for (int hSample = -1; hSample <= 1; hSample++)
                    {
                        float tCheck = Mathf.Clamp(tEst + hSample * 0.14f, tA, tB);
                        Quaternion futRot = Quaternion.AngleAxis(r.DegreesPerSecond * tCheck, axis) * curRot;
                        Vector3 headWorld = pivot + futRot * entry.HeadLocalOffset;
                        float hitSegT;
                        if (SegmentHitsCircleXZ(a, b, headWorld, padR, out hitSegT))
                        {
                            float tHit = Mathf.Lerp(tA, tB, hitSegT);
                            if (tHit < bestHammerT)
                            {
                                bestHammerT = tHit;
                                bestHammerFrac = hitSegT;
                                hammerHit = true;
                            }
                        }
                    }

                    if (hammerHit)
                    {
                        sawMovingHazard = true;
                        if (bestHammerT < earliestHitTime)
                        {
                            earliestHitTime = bestHammerT;
                            earliestHitDist = Mathf.Lerp(_sampleDists[k - 1], _sampleDists[k], bestHammerFrac);
                            blockerSpeed = 0f;
                            hitByRival = false;
                            hitByDynamic = true;
                        }
                        break;
                    }
                }
            }

            // 3. Falling crates (avoid shadow zone while crate is descending or close to road).
            for (int fIdx = 0; fIdx < _sharedFalling.Length; fIdx++)
            {
                FallingEntry entry = _sharedFalling[fIdx];
                FallingObject f = entry.Obstacle;
                if (f == null || !f.gameObject.activeInHierarchy) continue;

                Vector3 fPos = f.transform.position;
                float padR = entry.Radius + sphereRadius;
                float broad = spanHalfBase + padR;
                if (DistSqXZ(fPos, spanMid) > broad * broad) continue;

                for (int k = 1; k <= SegmentCount; k++)
                {
                    float tA = _sampleTimes[k - 1];
                    float tB = _sampleTimes[k];
                    if (tA >= earliestHitTime) break;

                    Vector3 a = _lanePts[k - 1];
                    Vector3 b = _lanePts[k];
                    float hitSegT;
                    if (SegmentHitsCircleXZ(a, b, fPos, padR, out hitSegT))
                    {
                        float roadY = Mathf.Lerp(_sampleCenters[k - 1].y, _sampleCenters[k].y, hitSegT);
                        if (fPos.y - roadY < 8.5f)
                        {
                            float tHit = Mathf.Lerp(tA, tB, hitSegT);
                            if (tHit < earliestHitTime)
                            {
                                earliestHitTime = tHit;
                                earliestHitDist = Mathf.Lerp(_sampleDists[k - 1], _sampleDists[k], hitSegT);
                                blockerSpeed = 0f;
                                hitByRival = false;
                                hitByDynamic = true;
                            }
                            break;
                        }
                    }
                }
            }
        }

        static Vector3 EvalMovingPos(MovingObstacle m, float clock)
        {
            float ping = Mathf.PingPong(clock * m.Speed * 0.2f + m.Phase, 1f);
            return Vector3.Lerp(m.PointA, m.PointB, Mathf.SmoothStep(0f, 1f, ping));
        }

        void SnapshotRacers(
            CarController ownCar,
            WaypointTrack track,
            int ownWp,
            float ownHalfW,
            float ownHalfL,
            float sideMargin,
            float planSpeed,
            float horizon)
        {
            _rivalCount = 0;
            if (ownCar.IsGhost) return;

            var racers = PowerUpUser.ActiveRacers();
            if (racers == null) return;

            Vector3 ownPos = ownCar.transform.position;
            float ownProjAlong = track.DistanceAlong(ownWp)
                               + Vector3.Dot(ownPos - track.Point(ownWp), track.Forward(ownWp));
            float totalLen = Mathf.Max(1f, track.TotalLength);
            float maxCheckDist = planSpeed * horizon + 18f;
            float maxCheckSq = maxCheckDist * maxCheckDist;

            for (int i = 0; i < racers.Count && _rivalCount < MaxTrackedRacers; i++)
            {
                var r = racers[i];
                if (r == null || r.Car == null || r.Car == ownCar) continue;
                // Patrols still avoid each other but must be able to close on their target.
                if (r.Car.IsGhost || (ownCar.Patrol!=null && r.IsPlayer)) continue;

                Vector3 otherPos = r.transform.position;
                if ((otherPos - ownPos).sqrMagnitude > maxCheckSq) continue;

                int otherWp = track.NearestIndex(otherPos, ownWp, 30);
                Vector3 wpCenter = track.Point(otherWp);
                Vector3 wpRight = track.Right(otherWp);
                Vector3 wpFwd = track.Forward(otherWp);

                float otherLat = Vector3.Dot(otherPos - wpCenter, wpRight);
                float otherAlong = track.DistanceAlong(otherWp) + Vector3.Dot(otherPos - wpCenter, wpFwd);

                float longGap = otherAlong - ownProjAlong;
                if (longGap > totalLen * 0.5f) longGap -= totalLen;
                else if (longGap < -totalLen * 0.5f) longGap += totalLen;

                // Ignore rivals far behind us.
                float otherHalfW = HalfWidthFor(r.Car.Vehicle);
                float otherHalfL = HalfLengthFor(r.Car.Vehicle);
                if (longGap < -(ownHalfL + otherHalfL + 3.0f)) continue;
                if (longGap > maxCheckDist) continue;

                float otherSpeed = r.Car.Body != null
                    ? Mathf.Max(0f, Vector3.Dot(r.Car.Body.linearVelocity, wpFwd))
                    : Mathf.Max(0f, r.Car.ForwardSpeed);

                bool alongside = longGap >= -(ownHalfL + otherHalfL + 1.0f)
                              && longGap <= (ownHalfL + otherHalfL + 1.8f);

                _rivals[_rivalCount++] = new RivalSnap
                {
                    Lat = otherLat,
                    LongGap = longGap,
                    Speed = otherSpeed,
                    HalfW = otherHalfW,
                    HalfL = otherHalfL,
                    Alongside = alongside
                };
            }
        }

        void EvaluateRivalsForLane(
            float laneLat,
            float currentLat,
            float ownHalfW,
            float ownHalfL,
            float sideMargin,
            float planSpeed,
            ref float earliestHitTime,
            ref float earliestHitDist,
            ref float blockerSpeed,
            ref bool hitByRival,
            ref bool hitByDynamic,
            ref float sideBySidePenalty,
            ref float besideProximity)
        {
            for (int i = 0; i < _rivalCount; i++)
            {
                RivalSnap rv = _rivals[i];
                float minLatSep = ownHalfW + rv.HalfW + sideMargin;
                float longOverlapDist = ownHalfL + rv.HalfL + 1.5f;

                if (rv.Alongside)
                {
                    float sepNow = Mathf.Abs(laneLat - rv.Lat);
                    // Never pick a lane that crosses through or squeezes a side-by-side rival.
                    bool crossesRival = (currentLat - rv.Lat) * (laneLat - rv.Lat) <= 0f
                                     && Mathf.Abs(currentLat - rv.Lat) > 0.25f;
                    if (crossesRival || sepNow < minLatSep)
                    {
                        float deficit = Mathf.Clamp01(1f - sepNow / Mathf.Max(0.5f, minLatSep));
                        sideBySidePenalty += SideBySideCrossCost * (crossesRival ? 1.0f : (0.45f + 0.55f * deficit));
                    }
                    else if (sepNow < minLatSep + 1.4f)
                    {
                        besideProximity += 1f - (sepNow - minLatSep) / 1.4f;
                    }
                    continue;
                }

                // Moving-box trajectory overlap along the look-ahead horizon.
                if (rv.LongGap <= 0f) continue;

                float latGap = Mathf.Abs(laneLat - rv.Lat);
                if (latGap >= minLatSep) continue;

                float relClosing = planSpeed - rv.Speed;
                for (int k = 1; k <= SegmentCount; k++)
                {
                    float tK = _sampleTimes[k];
                    if (tK >= earliestHitTime) break;

                    float gapAtT = rv.LongGap - relClosing * tK;
                    // Also check segment midpoint so fast closing speeds never step over a rival.
                    float tMid = 0.5f * (_sampleTimes[k - 1] + tK);
                    float gapAtMid = rv.LongGap - relClosing * tMid;

                    if (gapAtMid <= longOverlapDist && gapAtMid >= -longOverlapDist && tMid < earliestHitTime)
                    {
                        earliestHitTime = tMid;
                        earliestHitDist = Mathf.Max(0f, rv.LongGap);
                        blockerSpeed = rv.Speed;
                        hitByRival = true;
                        hitByDynamic = false;
                        break;
                    }

                    if (gapAtT <= longOverlapDist && gapAtT >= -longOverlapDist)
                    {
                        earliestHitTime = tK;
                        earliestHitDist = Mathf.Max(0f, rv.LongGap);
                        blockerSpeed = rv.Speed;
                        hitByRival = true;
                        hitByDynamic = false;
                        break;
                    }
                }
            }
        }

        void ApplySqueezeYield(
            float currentLat,
            float chosenLat,
            float safeHalf,
            float roadHalfW,
            float ownHalfW,
            float sideMargin,
            bool isTank,
            ref float speedCap)
        {
            for (int i = 0; i < _rivalCount; i++)
            {
                RivalSnap rv = _rivals[i];
                if (!rv.Alongside) continue;

                // Only the vehicle that is slightly BEHIND yields when squeezed against a wall;
                // never slow down for a nearly-stopped rival we are cleanly passing.
                if (rv.LongGap <= 0.15f || rv.Speed < 5f) continue;

                float minLatSep = ownHalfW + rv.HalfW + sideMargin;
                float sep = Mathf.Abs(chosenLat - rv.Lat);
                bool pinnedNearWall = isTank
                    ? (roadHalfW - (Mathf.Abs(currentLat) + ownHalfW) < TankSideWallMarginM + 0.35f)
                    : (Mathf.Abs(currentLat) > safeHalf * 0.78f);

                if (sep < minLatSep || (pinnedNearWall && Mathf.Abs(currentLat - rv.Lat) < minLatSep + 0.50f))
                {
                    speedCap = Mathf.Min(speedCap, Mathf.Max(4f, rv.Speed - 1.5f));
                }
            }
        }

        static float ClosestFracOnSegmentXZ(Vector3 a, Vector3 b, Vector3 p)
        {
            float abx = b.x - a.x;
            float abz = b.z - a.z;
            float lenSq = abx * abx + abz * abz;
            if (lenSq < 1e-6f) return 0f;
            float t = ((p.x - a.x) * abx + (p.z - a.z) * abz) / lenSq;
            return Mathf.Clamp01(t);
        }

        static bool SegmentHitsCircleXZ(Vector3 a, Vector3 b, Vector3 center, float radius, out float hitT)
        {
            float t = ClosestFracOnSegmentXZ(a, b, center);
            float cx = a.x + (b.x - a.x) * t - center.x;
            float cz = a.z + (b.z - a.z) * t - center.z;
            if (cx * cx + cz * cz <= radius * radius)
            {
                hitT = t;
                return true;
            }
            hitT = 1f;
            return false;
        }

        static bool SegmentHitsOrientedBoxXZ(
            Vector3 a, Vector3 b, Vector3 boxCenter, Vector3 rightAxis, Vector3 fwdAxis,
            float halfX, float halfZ, out float hitT)
        {
            float dax = a.x - boxCenter.x;
            float daz = a.z - boxCenter.z;
            float dbx = b.x - boxCenter.x;
            float dbz = b.z - boxCenter.z;

            float ax = dax * rightAxis.x + daz * rightAxis.z;
            float az = dax * fwdAxis.x + daz * fwdAxis.z;
            float bx = dbx * rightAxis.x + dbz * rightAxis.z;
            float bz = dbx * fwdAxis.x + dbz * fwdAxis.z;

            float dx = bx - ax;
            float dz = bz - az;

            float tMin = 0f;
            float tMax = 1f;

            if (Mathf.Abs(dx) < 1e-6f)
            {
                if (ax < -halfX || ax > halfX) { hitT = 1f; return false; }
            }
            else
            {
                float inv = 1f / dx;
                float t1 = (-halfX - ax) * inv;
                float t2 = (halfX - ax) * inv;
                if (t1 > t2) { float tmp = t1; t1 = t2; t2 = tmp; }
                if (t1 > tMin) tMin = t1;
                if (t2 < tMax) tMax = t2;
                if (tMin > tMax) { hitT = 1f; return false; }
            }

            if (Mathf.Abs(dz) < 1e-6f)
            {
                if (az < -halfZ || az > halfZ) { hitT = 1f; return false; }
            }
            else
            {
                float inv = 1f / dz;
                float t1 = (-halfZ - az) * inv;
                float t2 = (halfZ - az) * inv;
                if (t1 > t2) { float tmp = t1; t1 = t2; t2 = tmp; }
                if (t1 > tMin) tMin = t1;
                if (t2 < tMax) tMax = t2;
                if (tMin > tMax) { hitT = 1f; return false; }
            }

            hitT = tMin;
            return true;
        }

        static float DistSqXZ(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return dx * dx + dz * dz;
        }
    }
}
