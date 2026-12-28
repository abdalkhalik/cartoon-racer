using System;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Third-person chase camera with zero longitudinal speed-lag: anchors to the interpolated
    /// vehicle transform in a smoothly yawing level frame so the real distance to vehicle centre
    /// matches the per-vehicle table at standing and top speed across 30 / 60 / 120 fps.
    /// Also handles pre-race / results orbits, boost surges, landing dips, bend look-in,
    /// bike/plane roll, scenery collision avoidance and narrow-screen FOV widening.
    /// </summary>
    public class CameraFollow : MonoBehaviour
    {
        struct VehicleCamProfile
        {
            public float DistStand;         // m: real 3D distance from camera to vehicle centre at rest
            public float DistTop;           // m: real 3D distance from camera to vehicle centre at top speed
            public float Height;            // m: camera height above vehicle ground/base reference
            public float FovStand;          // deg: vertical FOV at rest (16:9+ screens)
            public float FovTop;            // deg: vertical FOV at top speed (16:9+ screens)
            public float CenterY;           // m: visual centre height above vehicle transform origin
            public float UpperHalfY;        // m: upper-half occlusion ray origin above vehicle origin
            public float FrameRefY;         // m: vertical point (centre or roof/turret top) framed to TargetRefScreenY
            public float FrameRefZ;         // m: longitudinal station of FrameRefY relative to vehicle origin
            public float TargetRefScreenY;  // fraction from top where FrameRefY lands on screen
            public float MaxHorizonScreenY; // upper bound on level horizon screen-Y from top
        }

        // ---- Per-vehicle distance, height and vertical FOV table -----------------------
        static readonly VehicleCamProfile BikeProfile = new VehicleCamProfile
        {
            DistStand = 5.0f, DistTop = 6.2f, Height = 2.95f, FovStand = 56f, FovTop = 66f,
            CenterY = 1.15f, UpperHalfY = 1.75f,
            FrameRefY = 1.15f, FrameRefZ = 0f, TargetRefScreenY = 0.61f, MaxHorizonScreenY = 0.42f
        };
        static readonly VehicleCamProfile CarProfile = new VehicleCamProfile
        {
            DistStand = 7.2f, DistTop = 8.6f, Height = 3.3f, FovStand = 56f, FovTop = 66f,
            CenterY = 1.05f, UpperHalfY = 1.55f,
            FrameRefY = 2.05f, FrameRefZ = -0.35f, TargetRefScreenY = 0.58f, MaxHorizonScreenY = 0.465f
        };
        static readonly VehicleCamProfile BoatProfile = new VehicleCamProfile
        {
            DistStand = 6.8f, DistTop = 8.0f, Height = 3.4f, FovStand = 56f, FovTop = 66f,
            CenterY = 1.05f, UpperHalfY = 1.60f,
            FrameRefY = 1.05f, FrameRefZ = 0f, TargetRefScreenY = 0.595f, MaxHorizonScreenY = 0.42f
        };
        static readonly VehicleCamProfile SpeedboatProfile = new VehicleCamProfile
        {
            DistStand = 6.8f, DistTop = 8.4f, Height = 3.2f, FovStand = 56f, FovTop = 68f,
            CenterY = 0.90f, UpperHalfY = 1.35f,
            FrameRefY = 0.90f, FrameRefZ = 0f, TargetRefScreenY = 0.595f, MaxHorizonScreenY = 0.42f
        };
        static readonly VehicleCamProfile PlaneProfile = new VehicleCamProfile
        {
            DistStand = 7.5f, DistTop = 9.0f, Height = 2.9f, FovStand = 56f, FovTop = 68f,
            CenterY = 1.05f, UpperHalfY = 1.50f,
            FrameRefY = 1.05f, FrameRefZ = 0f, TargetRefScreenY = 0.595f, MaxHorizonScreenY = 0.42f
        };
        static readonly VehicleCamProfile TankProfile = new VehicleCamProfile
        {
            DistStand = 7.8f, DistTop = 8.6f, Height = 3.9f, FovStand = 56f, FovTop = 60f,
            CenterY = 1.35f, UpperHalfY = 1.85f,
            FrameRefY = 2.32f, FrameRefZ = -0.15f, TargetRefScreenY = 0.58f, MaxHorizonScreenY = 0.45f
        };

        // ---- Framing, smoothing, boost, landing, bend & roll constants -----------------
        const float MinHorizonScreenY = 0.36f;        // fraction from top (horizon upper-screen bound)
        const float LookAheadDist = 12.0f;            // m: forward projection distance for look point
        const float MaxBendLookMeters = 1.2f;         // m: max sideways shift at look point into bends
        const float BendLookMoveSpeed = 6.0f;         // m/s: speed where full bend look-in unlocks
        const float MinCamClearanceY = 1.2f;          // m: minimum camera height above road/ground/water

        const float MinBlockerHeightAboveRoad = 1.2f; // m: scenery shorter than this above road never pulls camera in
        const float OcclusionDelaySeconds = 0.15f;    // s: continuous real blocking required before pull-in
        const float MinOcclusionFraction = 0.70f;     // fraction: never pull closer than 70% unless inside geometry
        const float OcclusionPullInRate = 18.0f;      // 1/s: brisk pull-in once blocking is confirmed
        const float MaxOcclusionEaseOutSec = 0.48f;   // s: guaranteed ease-back-out within 0.5 s once clear
        const float InsideCheckRadius = 0.22f;        // m: overlap radius testing if camera sits inside geometry
        const float GroundNormalFloorY = 0.60f;       // normal.y above which a hit is treated as ground/slope
        const float GroundProbeAbove = 4.0f;          // m: downward ground probe start offset above camera
        const float GroundProbeDistance = 10.0f;      // m: downward ground probe reach
        const float GroundProbeMaxStepUp = 2.5f;      // m: ignores overhead roofs above camera in ground probe

        const float BoostFovAdd = 6.0f;               // deg: vertical FOV punch during boost
        const float BoostDistAdd = 0.50f;             // m: camera fallback during boost
        const float BoostInRate = 14.0f;              // 1/s: fast boost punch-in (~0.16 s to 90%)
        const float BoostOutRate = 2.4f;              // 1/s: slow lingering boost fade-out (~0.95 s)

        const float MaxLandingDip = 0.25f;            // m: max short vertical dip on hard landing
        const float RealMaxLandingDip = 0.18f;        // m: damped vertical dip for real-look ground vehicles
        const float LandingDipPeakTime = 0.085f;      // s: time to peak downward dip (impulse response)
        const float LandingDipMaxDuration = 0.65f;    // s: cutoff where residual dip snaps cleanly to 0

        // Real-look heavy boom camera constants (active only when RealLook.Active on ground vehicles)
        const float RealBoomFreqHz = 2.2f;            // Hz: heavy boom spring natural frequency
        const float RealBoomDamping = 0.75f;          // ratio: weighty boom damping
        const float RealBrakeForwardM = 0.35f;        // m: camera swings closer under braking
        const float RealBrakeDipDeg = 0.8f;           // deg: subtle downward pitch dip under braking
        const float RealPowerBackM = 0.45f;           // m: camera falls back under power
        const float RealLatLagMaxM = 0.30f;           // m: lateral lag to outside of bend
        const float RealCarRollMaxDeg = 1.6f;         // deg: camera roll into the bend for cars
        const float RealTopHeightCutFrac = 0.12f;     // fraction: 12% lower at top speed
        const float RealTopLookLowerM = 0.45f;        // m: slightly lower look point so road rushes by
        const float RealTopFovAddDeg = 4.0f;          // deg: wider FOV at top speed
        const float RealNoiseStandDeg = 0.05f;        // deg: hand-held noise floor at standstill
        const float RealNoiseTopDeg = 0.18f;          // deg: hand-held noise ceiling at top speed
        const float RealRumbleStartSpeed = 0.70f;     // fraction: speed threshold for stone-paving rumble
        const float RealRumbleMaxDeg = 0.10f;         // deg: peak 9..14 Hz stone-paving rumble
        const float RealHitKickFreqHz = 5.5f;         // Hz: directional hit-kick spring frequency
        const float RealHitKickDamping = 0.45f;       // ratio: directional hit-kick spring damping
        const float RealHitKickVelFactor = 60.28f;    // 1/s: unit impulse velocity yielding exact peak 1.0
        const float RealTwoPi = 6.2831853f;

        struct BoomSpringFloat
        {
            public float Value;
            public float Velocity;

            public float Step(float target, float freqHz, float dampingRatio, float dt)
            {
                if (dt <= 0f) return Value;
                float omega = RealTwoPi * freqHz;
                float k = omega * omega;
                float c = 2f * dampingRatio * omega;
                int steps = dt > 0.0084f ? Mathf.Min(6, Mathf.CeilToInt(dt * 120f)) : 1;
                float h = dt / steps;
                for (int i = 0; i < steps; i++)
                {
                    float acc = k * (target - Value) - c * Velocity;
                    Velocity += acc * h;
                    Value += Velocity * h;
                }
                return Value;
            }

            public void Reset(float v = 0f)
            {
                Value = v;
                Velocity = 0f;
            }
        }

        struct BoomSpringVec3
        {
            public Vector3 Value;
            public Vector3 Velocity;

            public Vector3 Step(Vector3 target, float freqHz, float dampingRatio, float dt)
            {
                if (dt <= 0f) return Value;
                float omega = RealTwoPi * freqHz;
                float k = omega * omega;
                float c = 2f * dampingRatio * omega;
                int steps = dt > 0.0084f ? Mathf.Min(6, Mathf.CeilToInt(dt * 120f)) : 1;
                float h = dt / steps;
                for (int i = 0; i < steps; i++)
                {
                    Vector3 acc = k * (target - Value) - c * Velocity;
                    Velocity += acc * h;
                    Value += Velocity * h;
                }
                return Value;
            }

            public void Reset()
            {
                Value = Vector3.zero;
                Velocity = Vector3.zero;
            }
        }

        const float BikeRollFraction = 0.18f;         // unitless: bike camera roll share of LeanDeg
        const float BikeMaxRollDeg = 5.0f;            // deg: bike camera roll cap
        const float PlaneRollScale = 10.0f / 62.0f;   // unitless: plane camera roll share of LeanDeg
        const float PlaneMaxRollDeg = 12.0f;          // deg: plane camera roll cap

        const float NarrowAspectThreshold = 1.9f;     // aspect below which vFOV widens (<= +9 deg) & camera pulls back
        const float NarrowTabletRefAspect = 4f / 3f;  // 4:3 reference aspect where full +9 deg widening is reached
        const float MaxNarrowFovAdd = 9.0f;           // deg: hard cap on narrow-screen vertical FOV widening
        const float NarrowTargetEffAspect = 2.12f;    // effective horizontal aspect target at <= 4:3 (>= 88% of 16:9, car <= 16%)
        const float MaxNarrowDistScale = 1.85f;       // safety pull-back ceiling for extreme square/portrait split screen
        const float NarrowHeightScaleShare = 0.80f;   // height-above-centre share scaled with pull-back to preserve road view
        const float AspectSmoothRate = 8.0f;          // 1/s: smooth transition on rotation or split-screen resize
        const float MinSafeAspect = 0.5f;             // floor guarding extreme narrow viewports
        const float MaxWideFov = 115.0f;              // deg: upper safety clamp on widened vFOV

        const float HeadingRateLand = 7.5f;           // 1/s: soft horizontal yaw follow in turns
        const float HeadingRatePlane = 8.5f;          // 1/s: smooth level heading follow for planes
        const float HeadingCatchupDeg = 22.0f;        // deg: yaw lag above which follow tightens
        const float VerticalRateLand = 10.0f;         // 1/s: bump absorber vertical tracking (cars/bikes/tanks)
        const float VerticalRateWater = 7.5f;         // 1/s: wave-chop vertical cushion (boats)
        const float VerticalRatePlane = 18.0f;        // 1/s: tight altitude tracking for planes
        const float MaxBumpLagLand = 0.40f;           // m: max vertical lag on hills/ramps/waves
        const float MaxBumpLagPlane = 0.25f;          // m: max vertical lag on steep climbs/loops
        const float DriftLateralMax = 0.45f;          // m: subtle local-frame swing when drifting
        const float DriftLateralRate = 5.5f;          // 1/s: drift swing smoothing rate
        const float SpeedBlendRate = 6.0f;            // 1/s: speed-factor smoothing for dist & FOV
        const float BendLookRate = 6.5f;              // 1/s: bend look-in smoothing rate
        const float SlopeSmoothRate = 4.0f;           // 1/s: road-grade pitch smoothing rate
        const float RoadSlopePitchShare = 0.55f;      // unitless: fraction of road slope applied to gaze
        const float MaxRoadSlopeSin = 0.28f;          // sin(~16 deg): cap on road-grade gaze tilt
        const float RotPolishRate = 20.0f;            // 1/s: high-rate framerate-independent gaze polish
        const float BikeRollRate = 8.0f;              // 1/s: bike camera roll smoothing rate
        const float PlaneRollRate = 6.0f;             // 1/s: plane camera roll smoothing rate
        const float TeleportSnapDistSq = 25.0f;       // m^2: >5 m single-frame jump triggers instant snap
        const float MaxStepDt = 0.05f;                // s: frame hitch clamp for integration stability

        // ---- Public fields (preserved for Inspector & external callers) ----------------
        public Transform Target;
        public Vector3 Offset = new Vector3(0f, 3.4f, -8.2f);
        public float FollowLag = 6.5f;
        public float RotationLag = 7.5f;
        public float LookAheadHeight = 1.6f;
        public float BaseFov = 56f;
        public float SpeedFov = 10f;

        [Header("Scenery collision")]
        public float CollisionRadius = 0.3f;
        public float CollisionMargin = 0.15f;
        public float MinCollisionDistance = 0.35f;
        public float CollisionReturnSpeed = 5f;

        readonly RaycastHit[] _castHits = new RaycastHit[24];
        readonly RaycastHit[] _groundHits = new RaycastHit[12];
        readonly Collider[] _overlapCols = new Collider[16];

        CarController _car;
        CarController _hookedCar;
        Action _onCarLanded;
        Camera _cam;

        float _shake;
        float _shakeDecay = 2.4f;

        // Real-look boom, hand-held noise, stone-paving rumble & directional hit-kick state
        BoomSpringFloat _boomLonSpring;
        BoomSpringFloat _boomLatSpring;
        BoomSpringVec3 _hitKickPosSpring;
        BoomSpringVec3 _hitKickRotSpring;
        float _pendingKickAmount;
        float _pavingSmooth;
        Quaternion _baseRot = Quaternion.identity;
        bool _hasBaseRot;
        readonly float[] _handheldPhase = new float[9];
        readonly float[] _rumblePhase = new float[6];

        static readonly float[] HandheldFreqs =
        {
            0.73f, 1.31f, 2.17f, // pitch X (0.7..2.3 Hz)
            0.89f, 1.57f, 2.29f, // yaw   Y (0.7..2.3 Hz)
            0.79f, 1.43f, 1.97f  // roll  Z (0.7..2.3 Hz)
        };

        static readonly float[] RumbleFreqs =
        {
            9.4f, 13.7f,  // pitch X (9..14 Hz)
            10.3f, 12.9f, // yaw   Y (9..14 Hz)
            11.1f, 13.3f  // roll  Z (9..14 Hz)
        };

        Vector3 _headingFwd = Vector3.forward;
        Vector3 _lastTargetPos;
        float _smoothY;
        float _speedT;
        float _boostT;
        float _driftLateral;
        float _lookSide;
        float _slopeRad;
        float _camRollDeg;
        float _armFraction = 1f;
        float _blockTimer;
        float _unblockedTimer;
        float _easeOutStart = 1f;
        float _smoothAspect = 16f / 9f;
        bool _aspectInitialized;
        int _wpHint = -1;

        float _landDipPeak;
        float _landDipTimer = -1f;

        bool _followInitialized;
        bool _orbiting;
        float _orbitAngle;
        Vector3 _orbitCenter;
        float _orbitRadius = 16f;
        float _orbitHeight = 7f;

        void Awake()
        {
            _cam = GetComponent<Camera>();
            if (_cam == null) _cam = GetComponentInChildren<Camera>();
            _onCarLanded = HandleCarLanded;
        }

        void OnDestroy()
        {
            UnhookCar();
        }

        public void SetTarget(Transform target)
        {
            Target = target;
            _car = target != null ? target.GetComponentInParent<CarController>() : null;
            SyncCarHook();
            _orbiting = false;
            _camRollDeg = 0f;
            if (target != null) SnapBehindTarget();
        }

        /// <summary>Slow orbit used on the menus and while the results screen is up.</summary>
        public void StartOrbit(Vector3 center, float radius = 16f, float height = 7f)
        {
            _orbiting = true;
            _followInitialized = false;
            _camRollDeg = 0f;
            _landDipPeak = 0f;
            _landDipTimer = -1f;
            ResetRealCameraState();
            _orbitCenter = center;
            _orbitRadius = radius;
            _orbitHeight = height;
            if (!_aspectInitialized)
            {
                _smoothAspect = ResolveViewportAspect();
                _aspectInitialized = true;
            }
        }

        public void SnapBehindTarget()
        {
            if (Target == null) return;
            if (_cam == null)
            {
                _cam = GetComponent<Camera>();
                if (_cam == null) _cam = GetComponentInChildren<Camera>();
            }
            if (_car == null || _car.transform != Target)
            {
                _car = Target.GetComponentInParent<CarController>();
                SyncCarHook();
            }

            VehicleCamProfile profile = ProfileFor(_car);
            VehicleType vehicle = _car != null ? _car.Vehicle : VehicleType.Car;
            bool isPlane = vehicle == VehicleType.Plane;
            bool isWater = vehicle.IsWater();

            UpdateHeadingForward(0f, true, isPlane);

            Vector3 targetPos = Target.position;
            _lastTargetPos = targetPos;
            _smoothY = targetPos.y;
            _speedT = _car != null ? Mathf.Clamp01(_car.SpeedFactor) : 0f;
            _boostT = (!FinishReplay.ReducedEffects && _car != null && _car.BoostTimer > 0f) ? 1f : 0f;
            _driftLateral = 0f;
            _lookSide = 0f;
            _slopeRad = 0f;
            _camRollDeg = 0f;
            _landDipPeak = 0f;
            _landDipTimer = -1f;
            _blockTimer = 0f;
            _unblockedTimer = 0f;
            _easeOutStart = 1f;
            _smoothAspect = ResolveViewportAspect();
            _aspectInitialized = true;
            _wpHint = -1;
            _followInitialized = true;
            ResetRealCameraState();

            bool useRealGround = RealLook.Active && !isPlane && !isWater;

            float baseFov = Mathf.Lerp(profile.FovStand, profile.FovTop, _speedT) + _boostT * BoostFovAdd;
            if (useRealGround) baseFov += RealTopFovAddDeg * _speedT;
            float effectiveFov, distScale, heightScale;
            ComputeNarrowScreenAdaptation(baseFov, out effectiveFov, out distScale, out heightScale);
            if (_cam != null) _cam.fieldOfView = effectiveFov;

            float dist = (Mathf.Lerp(profile.DistStand, profile.DistTop, _speedT) + _boostT * BoostDistAdd) * distScale;
            float camHeight = profile.CenterY + (profile.Height - profile.CenterY) * heightScale;
            if (useRealGround) camHeight *= (1f - RealTopHeightCutFrac * _speedT);
            float nominalDy = Mathf.Max(0.1f, camHeight - profile.CenterY);
            float back = Mathf.Sqrt(Mathf.Max(0.25f, dist * dist - nominalDy * nominalDy));

            Vector3 desiredCamPos = new Vector3(
                targetPos.x - _headingFwd.x * back,
                _smoothY + camHeight,
                targetPos.z - _headingFwd.z * back);
            desiredCamPos.y = ApplyMinGroundHeight(desiredCamPos, targetPos.y, isPlane, isWater);

            Vector3 upperOrigin = targetPos + Vector3.up * profile.UpperHalfY;
            float trackWallHeight = ActiveTrackWallHeight();
            if (IsInsideSolidScenery(desiredCamPos, isPlane, trackWallHeight))
                _armFraction = ComputeInsideClearanceFraction(upperOrigin, desiredCamPos, isPlane, trackWallHeight);
            else
                _armFraction = 1f;

            Vector3 placedPos = Vector3.Lerp(upperOrigin, desiredCamPos, _armFraction);
            placedPos.y = ApplyMinGroundHeight(placedPos, targetPos.y, isPlane, isWater);
            transform.position = placedPos;

            Vector3 lookPoint = ComputeLookPoint(targetPos, desiredCamPos.y, camHeight, _headingFwd, profile, back, effectiveFov, 0f, 0f);
            if (useRealGround) lookPoint.y -= RealTopLookLowerM * _speedT;
            Vector3 lookDir = lookPoint - transform.position;
            if (lookDir.sqrMagnitude < 0.0001f) lookDir = _headingFwd;
            transform.rotation = Quaternion.LookRotation(lookDir, Vector3.up);
            _baseRot = transform.rotation;
            _hasBaseRot = true;
        }

        void ResetRealCameraState()
        {
            _boomLonSpring.Reset(0f);
            _boomLatSpring.Reset(0f);
            _hitKickPosSpring.Reset();
            _hitKickRotSpring.Reset();
            _pendingKickAmount = 0f;
            _pavingSmooth = 0f;
            _hasBaseRot = false;
        }

        public void Shake(float amount)
        {
            float clamped = Mathf.Clamp01(amount);
            if (RealLook.Active)
            {
                _pendingKickAmount = Mathf.Max(_pendingKickAmount, clamped);
                return;
            }
            _shake = Mathf.Clamp01(Mathf.Max(_shake, clamped));
        }

        void SyncCarHook()
        {
            if (_hookedCar == _car) return;
            UnhookCar();
            if (_car != null)
            {
                if (_onCarLanded == null) _onCarLanded = HandleCarLanded;
                _car.OnLanded += _onCarLanded;
                _hookedCar = _car;
            }
        }

        void UnhookCar()
        {
            if (_hookedCar != null && _onCarLanded != null)
                _hookedCar.OnLanded -= _onCarLanded;
            _hookedCar = null;
        }

        void HandleCarLanded()
        {
            if (FinishReplay.ReducedEffects || _car == null) return;
            float landScale = _car.UpgradeEffects.Landing > 0f ? _car.UpgradeEffects.Landing : 1f;
            float impact = Mathf.Clamp01(_car.AirTime * 0.9f * landScale);
            if (impact <= 0.01f) return;

            float currentDip = EvaluateLandingDip();
            float maxDip = (RealLook.Active && _car.Vehicle != VehicleType.Plane && !_car.Vehicle.IsWater())
                ? RealMaxLandingDip
                : MaxLandingDip;
            float newPeak = impact * maxDip;
            _landDipPeak = Mathf.Max(currentDip, newPeak);
            _landDipTimer = 0f;
        }

        float EvaluateLandingDip()
        {
            if (_landDipTimer < 0f || _landDipPeak <= 0.0001f) return 0f;
            float u = _landDipTimer / LandingDipPeakTime;
            // Critically damped impulse response: 0 at t=0, exact _landDipPeak at t=tPeak, smooth recovery.
            return _landDipPeak * 2.7182818f * u * Mathf.Exp(-u);
        }

        void LateUpdate()
        {
            float rawDt = Time.deltaTime;
            if (rawDt <= 0f) return;
            float dt = Mathf.Min(rawDt, MaxStepDt);

            if (_orbiting || Target == null)
            {
                OrbitUpdate(dt);
                return;
            }

            if (_car == null || _car.transform != Target)
            {
                _car = Target.GetComponentInParent<CarController>();
                SyncCarHook();
            }

            Vector3 targetPos = Target.position;
            if (!_followInitialized || (targetPos - _lastTargetPos).sqrMagnitude > TeleportSnapDistSq)
            {
                SnapBehindTarget();
                return;
            }
            _lastTargetPos = targetPos;

            VehicleCamProfile profile = ProfileFor(_car);
            VehicleType vehicle = _car != null ? _car.Vehicle : VehicleType.Car;
            bool isPlane = vehicle == VehicleType.Plane;
            bool isWater = vehicle.IsWater();
            bool isBike = vehicle == VehicleType.Bike;
            bool isCar = vehicle == VehicleType.Car;
            bool reduced = FinishReplay.ReducedEffects;
            bool useRealGround = RealLook.Active && !isPlane && !isWater;

            // 1. Smooth horizontal chase heading (turns feel soft while radius stays exact).
            UpdateHeadingForward(dt, false, isPlane);
            Vector3 headingRight = new Vector3(_headingFwd.z, 0f, -_headingFwd.x);

            // 2. Smooth speed factor & boost surge (fast in, slow out; disabled under ReducedEffects).
            float rawSpeed = _car != null ? Mathf.Clamp01(_car.SpeedFactor) : 0f;
            _speedT = Mathf.Lerp(_speedT, rawSpeed, ExpBlend(SpeedBlendRate, dt));

            float boostTarget = (!reduced && _car != null && _car.BoostTimer > 0f) ? 1f : 0f;
            float boostRate = boostTarget > _boostT ? BoostInRate : BoostOutRate;
            _boostT = Mathf.Lerp(_boostT, boostTarget, ExpBlend(boostRate, dt));
            if (_boostT < 0.0005f && boostTarget == 0f) _boostT = 0f;

            // 3. Landing dip impulse (0.18 m real look / 0.25 m classic; disabled under ReducedEffects).
            float landDip = 0f;
            if (reduced)
            {
                _landDipPeak = 0f;
                _landDipTimer = -1f;
            }
            else if (_landDipTimer >= 0f)
            {
                _landDipTimer += dt;
                if (_landDipTimer >= LandingDipMaxDuration)
                {
                    _landDipPeak = 0f;
                    _landDipTimer = -1f;
                }
                else
                {
                    landDip = EvaluateLandingDip();
                }
            }

            // 4. Vertical bump cushion (soft over ripples/kerbs, bounded so hills/jumps stay framed).
            float vertRate = isPlane ? VerticalRatePlane : (isWater ? VerticalRateWater : VerticalRateLand);
            float maxBumpLag = isPlane ? MaxBumpLagPlane : MaxBumpLagLand;
            _smoothY = Mathf.Lerp(_smoothY, targetPos.y, ExpBlend(vertRate, dt));
            _smoothY = Mathf.Clamp(_smoothY, targetPos.y - maxBumpLag, targetPos.y + maxBumpLag);

            // 5. Subtle outward drift lateral swing in vehicle frame while preserving exact 3D distance.
            float targetDriftLat = (!isPlane && _car != null && _car.IsDrifting)
                ? -Mathf.Clamp(_car.Input.Steer, -1f, 1f) * DriftLateralMax
                : 0f;
            _driftLateral = Mathf.Lerp(_driftLateral, targetDriftLat, ExpBlend(DriftLateralRate, dt));

            // 5b. Smooth viewport aspect tracking (handles device rotation and split-screen smoothly).
            UpdateSmoothAspect(dt);

            // 5c. Real-look heavy boom springs (longitudinal & lateral lag, halved under ReducedEffects).
            float boomLonOffset = 0f;
            float boomLatOffset = 0f;
            float brakeDipDeg = 0f;
            Vector3 carAccelLocal = (useRealGround && _car != null) ? _car.AccelLocal : Vector3.zero;
            if (useRealGround)
            {
                float lagScale = reduced ? 0.5f : 1f;
                float lonTarget = carAccelLocal.z < 0f
                    ? -Mathf.Clamp((-carAccelLocal.z / 10f) * RealBrakeForwardM, 0f, RealBrakeForwardM)
                    :  Mathf.Clamp(( carAccelLocal.z / 10f) * RealPowerBackM,    0f, RealPowerBackM);
                lonTarget *= lagScale;

                float latTarget = Mathf.Clamp((-carAccelLocal.x / 10f) * RealLatLagMaxM, -RealLatLagMaxM, RealLatLagMaxM) * lagScale;

                boomLonOffset = _boomLonSpring.Step(lonTarget, RealBoomFreqHz, RealBoomDamping, dt);
                boomLatOffset = _boomLatSpring.Step(latTarget, RealBoomFreqHz, RealBoomDamping, dt);

                if (boomLonOffset < 0f)
                    brakeDipDeg = Mathf.Clamp01(-boomLonOffset / RealBrakeForwardM) * RealBrakeDipDeg;
            }

            // 6. Exact camera position from the per-vehicle table (zero longitudinal speed-lag),
            //    with narrow-screen FOV widening (<= +9 deg) & distance pull-back below aspect 1.9.
            float baseFov = Mathf.Lerp(profile.FovStand, profile.FovTop, _speedT) + _boostT * BoostFovAdd;
            if (useRealGround) baseFov += RealTopFovAddDeg * _speedT;
            float effectiveFov, distScale, heightScale;
            ComputeNarrowScreenAdaptation(baseFov, out effectiveFov, out distScale, out heightScale);

            float dist = (Mathf.Lerp(profile.DistStand, profile.DistTop, _speedT) + _boostT * BoostDistAdd) * distScale;
            float camHeight = profile.CenterY + (profile.Height - profile.CenterY) * heightScale;
            if (useRealGround) camHeight *= (1f - RealTopHeightCutFrac * _speedT);
            float nominalDy = Mathf.Max(0.1f, camHeight - profile.CenterY);
            float horizDistSq = Mathf.Max(0.25f, dist * dist - nominalDy * nominalDy);
            float clampedLat = Mathf.Clamp(_driftLateral, -Mathf.Sqrt(horizDistSq) * 0.4f, Mathf.Sqrt(horizDistSq) * 0.4f);
            float back = Mathf.Sqrt(Mathf.Max(0.25f, horizDistSq - clampedLat * clampedLat));

            float placedBack = Mathf.Max(1.0f, back + boomLonOffset);
            float placedLat = clampedLat + boomLatOffset;

            Vector3 desiredCamPos = new Vector3(
                targetPos.x - _headingFwd.x * placedBack + headingRight.x * placedLat,
                _smoothY + camHeight - landDip,
                targetPos.z - _headingFwd.z * placedBack + headingRight.z * placedLat);
            desiredCamPos.y = ApplyMinGroundHeight(desiredCamPos, targetPos.y, isPlane, isWater);

            // 7. Scenery occlusion from vehicle upper half (0.15 s delay, 70% floor unless inside geometry, <=0.5 s ease-out).
            Vector3 upperOrigin = targetPos + Vector3.up * profile.UpperHalfY;
            UpdateOcclusionArm(upperOrigin, desiredCamPos, isPlane, dt);

            Vector3 placedPos = Vector3.Lerp(upperOrigin, desiredCamPos, _armFraction);
            placedPos.y = ApplyMinGroundHeight(placedPos, targetPos.y, isPlane, isWater);
            transform.position = placedPos;

            // 8. Effective vertical FOV (standing..top + boost, widened <= +9 deg below aspect 1.9).
            if (_cam != null) _cam.fieldOfView = effectiveFov;

            // 9. Bend look-in (up to 1.2 m sideways from Steer + LeanDeg) & smooth road slope.
            float targetLookSide = ComputeTargetBendLookSide(vehicle);
            _lookSide = Mathf.Lerp(_lookSide, targetLookSide, ExpBlend(BendLookRate, dt));

            float targetSlopeRad = 0f;
            if (!isPlane && !isWater && _car != null && _car.IsGrounded)
            {
                Vector3 roadFwd = Vector3.ProjectOnPlane(_headingFwd, _car.GroundNormal);
                if (roadFwd.sqrMagnitude > 0.01f)
                {
                    roadFwd.Normalize();
                    targetSlopeRad = Mathf.Asin(Mathf.Clamp(roadFwd.y, -MaxRoadSlopeSin, MaxRoadSlopeSin))
                                     * RoadSlopePitchShare;
                }
            }
            _slopeRad = Mathf.Lerp(_slopeRad, targetSlopeRad, ExpBlend(SlopeSmoothRate, dt));

            // 10. Framing gaze (per-vehicle roof/centre reference + horizon bounds) + camera roll.
            Vector3 lookPoint = ComputeLookPoint(
                targetPos, desiredCamPos.y, camHeight, _headingFwd, profile, back, effectiveFov, _lookSide, _slopeRad);
            if (useRealGround) lookPoint.y -= RealTopLookLowerM * _speedT;
            Vector3 lookDir = lookPoint - transform.position;
            if (lookDir.sqrMagnitude > 0.0001f)
            {
                Quaternion desiredRot = Quaternion.LookRotation(lookDir, Vector3.up);
                if (brakeDipDeg > 0.001f)
                    desiredRot = desiredRot * Quaternion.Euler(brakeDipDeg, 0f, 0f);

                float targetRoll = 0f;
                float rollRate = BikeRollRate;
                if (isBike && _car != null)
                {
                    targetRoll = (useRealGround && reduced) || _car.IsTumbling
                        ? 0f
                        : Mathf.Clamp(_car.LeanDeg * BikeRollFraction, -BikeMaxRollDeg, BikeMaxRollDeg);
                    rollRate = BikeRollRate;
                }
                else if (isPlane && _car != null)
                {
                    targetRoll = _car.IsInManoeuvre
                        ? 0f
                        : Mathf.Clamp(_car.LeanDeg * PlaneRollScale, -PlaneMaxRollDeg, PlaneMaxRollDeg);
                    rollRate = PlaneRollRate;
                }
                else if (useRealGround && isCar && !reduced)
                {
                    // Cars roll up to 1.6 deg into the bend under real look.
                    targetRoll = Mathf.Clamp((carAccelLocal.x / 10f) * RealCarRollMaxDeg, -RealCarRollMaxDeg, RealCarRollMaxDeg);
                    rollRate = 6.5f;
                }

                if (useRealGround && reduced)
                    _camRollDeg = 0f;
                else
                    _camRollDeg = Mathf.Lerp(_camRollDeg, targetRoll, ExpBlend(rollRate, dt));
                if (Mathf.Abs(_camRollDeg) > 0.001f)
                    desiredRot = desiredRot * Quaternion.Euler(0f, 0f, -_camRollDeg);

                if (RealLook.Active)
                {
                    if (!_hasBaseRot)
                    {
                        _baseRot = transform.rotation;
                        _hasBaseRot = true;
                    }
                    _baseRot = Quaternion.Slerp(_baseRot, desiredRot, ExpBlend(RotPolishRate, dt));
                    transform.rotation = _baseRot;
                }
                else
                {
                    _hasBaseRot = false;
                    transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, ExpBlend(RotPolishRate, dt));
                }
            }

            // 11. Hand-held noise, stone-paving rumble & directional spring hit kick (RealLook) or classic shake.
            if (RealLook.Active)
            {
                Vector3 extraEuler = Vector3.zero;

                if (useRealGround && !reduced)
                    extraEuler += EvaluateRealLifeEuler(dt);
                else if (useRealGround)
                    _pavingSmooth = 0f;

                Vector3 kickPos, kickEuler;
                StepRealHitKick(dt, out kickPos, out kickEuler);
                if (kickPos.sqrMagnitude > 1e-8f)
                {
                    Vector3 kicked = transform.position + kickPos;
                    kicked.y = ApplyMinGroundHeight(kicked, targetPos.y, isPlane, isWater);
                    transform.position = kicked;
                }
                extraEuler += kickEuler;

                if (extraEuler.sqrMagnitude > 1e-8f)
                    transform.rotation = transform.rotation * Quaternion.Euler(extraEuler);
            }
            else if (_shake > 0.001f)
            {
                transform.position += UnityEngine.Random.insideUnitSphere * (_shake * 0.35f);
                transform.rotation = transform.rotation * Quaternion.Euler(UnityEngine.Random.insideUnitSphere * (_shake * 2.2f));
                _shake = Mathf.MoveTowards(_shake, 0f, _shakeDecay * dt);
            }
        }

        Vector3 EvaluateRealLifeEuler(float dt)
        {
            for (int i = 0; i < 9; i++)
            {
                float p = _handheldPhase[i] + RealTwoPi * HandheldFreqs[i] * dt;
                if (p >= RealTwoPi) p -= RealTwoPi;
                _handheldPhase[i] = p;
            }
            for (int i = 0; i < 6; i++)
            {
                float p = _rumblePhase[i] + RealTwoPi * RumbleFreqs[i] * dt;
                if (p >= RealTwoPi) p -= RealTwoPi;
                _rumblePhase[i] = p;
            }

            float handheldAmp = Mathf.Lerp(RealNoiseStandDeg, RealNoiseTopDeg, _speedT);
            float nx = (0.50f * Mathf.Sin(_handheldPhase[0]) + 0.30f * Mathf.Sin(_handheldPhase[1]) + 0.20f * Mathf.Sin(_handheldPhase[2])) * handheldAmp;
            float ny = (0.50f * Mathf.Sin(_handheldPhase[3]) + 0.30f * Mathf.Sin(_handheldPhase[4]) + 0.20f * Mathf.Sin(_handheldPhase[5])) * handheldAmp;
            float nz = (0.50f * Mathf.Sin(_handheldPhase[6]) + 0.30f * Mathf.Sin(_handheldPhase[7]) + 0.20f * Mathf.Sin(_handheldPhase[8])) * handheldAmp;

            bool onPaving = _car != null && _car.IsGrounded && !_car.IsOffRoad;
            _pavingSmooth = Mathf.Lerp(_pavingSmooth, onPaving ? 1f : 0f, ExpBlend(12f, dt));
            float rumbleT = Mathf.InverseLerp(RealRumbleStartSpeed, 1.0f, _speedT);
            float rumbleAmp = RealRumbleMaxDeg * rumbleT * _pavingSmooth;

            if (rumbleAmp > 0.0001f)
            {
                nx += (0.60f * Mathf.Sin(_rumblePhase[0]) + 0.40f * Mathf.Sin(_rumblePhase[1])) * rumbleAmp;
                ny += (0.60f * Mathf.Sin(_rumblePhase[2]) + 0.40f * Mathf.Sin(_rumblePhase[3])) * rumbleAmp;
                nz += (0.60f * Mathf.Sin(_rumblePhase[4]) + 0.40f * Mathf.Sin(_rumblePhase[5])) * rumbleAmp;
            }

            return new Vector3(nx, ny, nz);
        }

        void StepRealHitKick(float dt, out Vector3 posOffset, out Vector3 eulerOffset)
        {
            if (_pendingKickAmount > 0.001f)
            {
                float amt = _pendingKickAmount;
                _pendingKickAmount = 0f;

                Vector3 hitLocal = _car != null ? _car.HitLocal : Vector3.zero;
                Vector3 kickWorldDir;
                Vector3 rotDir;

                if (hitLocal.sqrMagnitude > 0.0025f)
                {
                    Vector3 dirLocal = hitLocal.normalized;
                    kickWorldDir = Target != null ? Target.TransformDirection(dirLocal) : dirLocal;
                    // Directional rotation kick matching the hit push (pitch, yaw, roll).
                    rotDir = new Vector3(
                        dirLocal.z * 0.70f - dirLocal.y * 0.55f,
                        dirLocal.x * 0.45f,
                        -dirLocal.x * 0.85f);
                    if (rotDir.sqrMagnitude > 1e-4f) rotDir.Normalize();
                    else rotDir = Vector3.right;
                }
                else
                {
                    // Vertical impact (landing or giant stomp).
                    kickWorldDir = Vector3.down;
                    rotDir = Vector3.right; // slight downward pitch nod
                }

                // Calibrated to match today's 0.35 m position and 2.2 deg rotation peak amplitudes.
                _hitKickPosSpring.Velocity += kickWorldDir * (amt * 0.35f * RealHitKickVelFactor);
                _hitKickRotSpring.Velocity += rotDir * (amt * 2.2f * RealHitKickVelFactor);
            }

            posOffset = _hitKickPosSpring.Step(Vector3.zero, RealHitKickFreqHz, RealHitKickDamping, dt);
            eulerOffset = _hitKickRotSpring.Step(Vector3.zero, RealHitKickFreqHz, RealHitKickDamping, dt);

            if (posOffset.sqrMagnitude > 0.16f) // clamp <= 0.40 m
            {
                posOffset = posOffset.normalized * 0.40f;
                _hitKickPosSpring.Value = posOffset;
            }
            if (eulerOffset.sqrMagnitude > 9.0f) // clamp <= 3.0 deg
            {
                eulerOffset = eulerOffset.normalized * 3.0f;
                _hitKickRotSpring.Value = eulerOffset;
            }
        }

        void UpdateHeadingForward(float dt, bool snap, bool isPlane)
        {
            if (Target == null) return;
            if (isPlane && !snap && _car != null && _car.IsInManoeuvre) return;

            Vector3 flat = Vector3.zero;
            if (isPlane && _car != null && _car.Body != null)
            {
                Vector3 v = _car.Body.linearVelocity;
                flat = new Vector3(v.x, 0f, v.z);
            }
            if (flat.sqrMagnitude < 1f)
            {
                Vector3 f = Target.forward;
                flat = new Vector3(f.x, 0f, f.z);
            }
            if (flat.sqrMagnitude < 0.01f)
            {
                if (snap) _headingFwd = Vector3.forward;
                return;
            }

            Vector3 candidate = flat.normalized;
            if (snap || _headingFwd.sqrMagnitude < 0.01f)
            {
                _headingFwd = candidate;
                return;
            }

            float baseRate = isPlane ? HeadingRatePlane : HeadingRateLand;
            float angleDeg = Vector3.Angle(_headingFwd, candidate);
            if (!isPlane && angleDeg > HeadingCatchupDeg)
                baseRate += (angleDeg - HeadingCatchupDeg) * 0.25f;

            _headingFwd = Vector3.Slerp(_headingFwd, candidate, ExpBlend(baseRate, dt)).normalized;
        }

        float ComputeTargetBendLookSide(VehicleType vehicle)
        {
            if (_car == null) return 0f;
            if (vehicle == VehicleType.Plane && _car.IsInManoeuvre) return 0f;
            if (vehicle == VehicleType.Bike && _car.IsTumbling) return 0f;

            float moveGate = Mathf.Clamp01(Mathf.Abs(_car.ForwardSpeed) / BendLookMoveSpeed);
            if (moveGate <= 0.001f) return 0f;

            float steer = Mathf.Clamp(_car.Input.Steer, -1f, 1f);
            float bend;
            switch (vehicle)
            {
                case VehicleType.Bike:
                    bend = 0.65f * Mathf.Clamp(_car.LeanDeg / 38f, -1f, 1f) + 0.35f * steer;
                    break;
                case VehicleType.Boat:
                case VehicleType.Speedboat:
                    bend = 0.55f * Mathf.Clamp(_car.LeanDeg / 18f, -1f, 1f) + 0.45f * steer;
                    break;
                case VehicleType.Plane:
                    bend = 0.70f * Mathf.Clamp(_car.LeanDeg / 45f, -1f, 1f) + 0.30f * steer;
                    break;
                default:
                    // Cars (tyre model rolls outward) and tanks drive bend look-in from steering.
                    bend = steer;
                    break;
            }

            return Mathf.Clamp(bend, -1f, 1f) * MaxBendLookMeters * moveGate;
        }

        static Vector3 ComputeLookPoint(
            Vector3 targetPos,
            float camY,
            float camHeight,
            Vector3 headingFwd,
            VehicleCamProfile profile,
            float back,
            float effectiveFovDeg,
            float bendLookSide,
            float roadSlopeRad)
        {
            float tanHalf = Mathf.Tan(effectiveFovDeg * 0.5f * Mathf.Deg2Rad);
            float refDy = Mathf.Max(0.1f, camHeight - profile.FrameRefY);
            float refHoriz = Mathf.Max(0.5f, back + profile.FrameRefZ);
            float alphaRefRad = Mathf.Atan2(refDy, refHoriz);

            // Solve downward pitch so the profile's reference height (roof/turret top or vehicle centre)
            // sits at TargetRefScreenY while keeping the level horizon within [MinHorizonScreenY, MaxHorizonScreenY].
            float thetaRef = alphaRefRad - Mathf.Atan((2f * profile.TargetRefScreenY - 1f) * tanHalf);
            float thetaMinHor = Mathf.Atan((1f - 2f * profile.MaxHorizonScreenY) * tanHalf);
            float thetaMaxHor = Mathf.Atan((1f - 2f * MinHorizonScreenY) * tanHalf);
            float pitchDownRad = Mathf.Clamp(thetaRef, thetaMinHor, thetaMaxHor) - roadSlopeRad;
            pitchDownRad = Mathf.Clamp(pitchDownRad, -0.35f, 0.55f);

            float totalAhead = back + LookAheadDist;
            Vector3 right = new Vector3(headingFwd.z, 0f, -headingFwd.x);
            return new Vector3(
                targetPos.x + headingFwd.x * LookAheadDist + right.x * bendLookSide,
                camY - totalAhead * Mathf.Tan(pitchDownRad),
                targetPos.z + headingFwd.z * LookAheadDist + right.z * bendLookSide);
        }

        float ResolveViewportAspect()
        {
            float aspect = _cam != null && _cam.aspect > 0.01f
                ? _cam.aspect
                : (float)Screen.width / Mathf.Max(1, Screen.height);
            return Mathf.Clamp(aspect, MinSafeAspect, 3.5f);
        }

        void UpdateSmoothAspect(float dt)
        {
            float liveAspect = ResolveViewportAspect();
            if (!_aspectInitialized)
            {
                _smoothAspect = liveAspect;
                _aspectInitialized = true;
                return;
            }
            if (Mathf.Abs(liveAspect - _smoothAspect) < 0.0005f)
                _smoothAspect = liveAspect;
            else
                _smoothAspect = Mathf.Lerp(_smoothAspect, liveAspect, ExpBlend(AspectSmoothRate, dt));
        }

        void ComputeNarrowScreenAdaptation(
            float baseVFovDeg,
            out float effectiveFovDeg,
            out float distScale,
            out float heightScale)
        {
            float aspect = Mathf.Max(_smoothAspect, MinSafeAspect);
            if (aspect >= NarrowAspectThreshold)
            {
                effectiveFovDeg = baseVFovDeg;
                distScale = 1f;
                heightScale = 1f;
                return;
            }

            float t = Mathf.Clamp01((NarrowAspectThreshold - aspect) / (NarrowAspectThreshold - NarrowTabletRefAspect));
            float fovAdd = t * MaxNarrowFovAdd;
            effectiveFovDeg = Mathf.Min(baseVFovDeg + fovAdd, MaxWideFov);

            float baseTanHalf = Mathf.Tan(baseVFovDeg * 0.5f * Mathf.Deg2Rad);
            float effTanHalf = Mathf.Tan(effectiveFovDeg * 0.5f * Mathf.Deg2Rad);
            float tanRatio = baseTanHalf > 0.001f ? (effTanHalf / baseTanHalf) : 1f;

            float targetEffAspect = Mathf.Lerp(NarrowAspectThreshold, NarrowTargetEffAspect, t);
            distScale = Mathf.Clamp(targetEffAspect / Mathf.Max(0.2f, aspect * tanRatio), 1f, MaxNarrowDistScale);
            heightScale = Mathf.Lerp(1f, distScale, NarrowHeightScaleShare);
        }

        static VehicleCamProfile Scaled(VehicleCamProfile profile, float size)
        {
            profile.DistStand *= size;
            profile.DistTop *= size;
            profile.Height *= size;
            profile.UpperHalfY *= size;
            profile.CenterY *= size;
            profile.FrameRefY *= size;
            return profile;
        }

        static VehicleCamProfile ProfileFor(CarController car)
        {
            if (car == null) return CarProfile;
            switch (car.Machine)
            {
                case MachineId.TukTuk: return Scaled(CarProfile, 1.15f);
                case MachineId.MonsterTruck: return Scaled(CarProfile, 1.23f);
                case MachineId.Kart: return Scaled(CarProfile, 0.87f);
                case MachineId.IceVan: return Scaled(CarProfile, 1.66f);
                case MachineId.Snowmobile: return Scaled(BikeProfile, 1.18f);
                case MachineId.Airboat: return Scaled(BoatProfile, 1.17f);
                case MachineId.Quffa: return Scaled(BoatProfile, .85f);
                case MachineId.Helicopter: return Scaled(PlaneProfile, 1.22f);
            }
            switch (car.Vehicle)
            {
                case VehicleType.Bike: return BikeProfile;
                case VehicleType.Boat: return BoatProfile;
                case VehicleType.Speedboat: return SpeedboatProfile;
                case VehicleType.Plane: return PlaneProfile;
                case VehicleType.Tank: return TankProfile;
                default: return CarProfile;
            }
        }

        static float ExpBlend(float rate, float dt)
        {
            return 1f - Mathf.Exp(-rate * dt);
        }

        void UpdateOcclusionArm(Vector3 upperOrigin, Vector3 desiredCamPos, bool isPlane, float dt)
        {
            float trackWallHeight = ActiveTrackWallHeight();

            // 1. Inside-geometry safety check: pull immediately so the camera never sits inside solid scenery.
            if (IsInsideSolidScenery(desiredCamPos, isPlane, trackWallHeight))
            {
                float clearFrac = ComputeInsideClearanceFraction(upperOrigin, desiredCamPos, isPlane, trackWallHeight);
                _armFraction = Mathf.Min(_armFraction, clearFrac);
                _blockTimer = OcclusionDelaySeconds;
                _unblockedTimer = 0f;
                return;
            }

            // 2. Line-of-sight check from vehicle upper half to camera (tall solid scenery only).
            float sightFrac = ComputeSightlineFraction(upperOrigin, desiredCamPos, isPlane, trackWallHeight);
            if (sightFrac < 0.999f)
            {
                _blockTimer += dt;

                if (_blockTimer >= OcclusionDelaySeconds)
                {
                    _unblockedTimer = 0f;
                    if (sightFrac < _armFraction)
                    {
                        _armFraction = Mathf.Lerp(_armFraction, sightFrac, ExpBlend(OcclusionPullInRate, dt));
                        if (_armFraction < MinOcclusionFraction) _armFraction = MinOcclusionFraction;
                    }
                    else
                    {
                        _armFraction = Mathf.Lerp(_armFraction, sightFrac, ExpBlend(10f, dt));
                    }
                }
                else if (_armFraction < 1f)
                {
                    EaseArmOut(dt);
                }
            }
            else
            {
                _blockTimer = 0f;
                if (_armFraction < 1f)
                    EaseArmOut(dt);
            }

            // 3. Guard intermediate arm position in case easing passes into solid geometry.
            if (_armFraction < 1f)
            {
                Vector3 candidatePos = Vector3.Lerp(upperOrigin, desiredCamPos, _armFraction);
                if (IsInsideSolidScenery(candidatePos, isPlane, trackWallHeight))
                {
                    float clearFrac = ComputeInsideClearanceFraction(upperOrigin, desiredCamPos, isPlane, trackWallHeight);
                    _armFraction = Mathf.Min(_armFraction, clearFrac);
                    _unblockedTimer = 0f;
                }
            }
        }

        void EaseArmOut(float dt)
        {
            if (_unblockedTimer <= 0f)
                _easeOutStart = _armFraction;

            _unblockedTimer += dt;
            float easeDuration = Mathf.Clamp(2.25f / Mathf.Max(0.5f, CollisionReturnSpeed), 0.10f, MaxOcclusionEaseOutSec);
            float u = Mathf.Clamp01(_unblockedTimer / easeDuration);
            float inv = 1f - u;
            float smooth = 1f - inv * inv * inv;
            _armFraction = Mathf.Lerp(_easeOutStart, 1f, smooth);
            if (u >= 1f || 1f - _armFraction < 0.001f)
            {
                _armFraction = 1f;
                _unblockedTimer = 0f;
            }
        }

        float ComputeSightlineFraction(Vector3 upperOrigin, Vector3 desiredPos, bool isPlane, float trackWallHeight)
        {
            Vector3 toCam = desiredPos - upperOrigin;
            float desiredDist = toCam.magnitude;
            if (desiredDist <= 0.05f) return 1f;

            Vector3 dir = toCam / desiredDist;
            int hitCount = Physics.RaycastNonAlloc(
                upperOrigin, dir, _castHits, desiredDist, ~0, QueryTriggerInteraction.Ignore);

            float closestDist = desiredDist;
            bool blocked = false;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = _castHits[i];
                if (hit.distance <= 0.05f) continue;
                if (!IsRealSceneryBlocker(hit, desiredPos.y, isPlane, trackWallHeight)) continue;

                if (hit.distance < closestDist)
                {
                    closestDist = hit.distance;
                    blocked = true;
                }
            }

            if (!blocked) return 1f;

            float safeDist = Mathf.Max(closestDist - CollisionMargin, desiredDist * MinOcclusionFraction);
            return Mathf.Clamp(safeDist / desiredDist, MinOcclusionFraction, 1f);
        }

        float ComputeInsideClearanceFraction(Vector3 upperOrigin, Vector3 desiredPos, bool isPlane, float trackWallHeight)
        {
            Vector3 toCam = desiredPos - upperOrigin;
            float desiredDist = toCam.magnitude;
            if (desiredDist <= 0.05f) return 1f;

            Vector3 dir = toCam / desiredDist;
            int hitCount = Physics.SphereCastNonAlloc(
                upperOrigin, InsideCheckRadius, dir, _castHits, desiredDist, ~0, QueryTriggerInteraction.Ignore);

            float closestDist = desiredDist;
            bool hitSolid = false;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = _castHits[i];
                if (hit.distance <= 0.05f) continue;
                if (IsIgnoredNonScenery(hit.collider, hit.rigidbody, isPlane)) continue;
                if (hit.normal.y > GroundNormalFloorY) continue;

                float roadY = RoadHeightAt(hit.point);
                float topY = SceneryTopY(hit.collider, roadY, trackWallHeight);
                if (topY < roadY + MinBlockerHeightAboveRoad) continue;
                if (desiredPos.y >= topY + InsideCheckRadius * 0.5f) continue;

                if (hit.distance < closestDist)
                {
                    closestDist = hit.distance;
                    hitSolid = true;
                }
            }

            if (!hitSolid) return MinOcclusionFraction;

            float minDist = Mathf.Min(MinCollisionDistance, desiredDist);
            float safeDist = Mathf.Clamp(closestDist - CollisionMargin, minDist, desiredDist);
            return Mathf.Clamp01(safeDist / desiredDist);
        }

        bool IsInsideSolidScenery(Vector3 camPos, bool isPlane, float trackWallHeight)
        {
            int count = Physics.OverlapSphereNonAlloc(
                camPos, InsideCheckRadius, _overlapCols, ~0, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                Collider col = _overlapCols[i];
                if (IsIgnoredNonScenery(col, col != null ? col.attachedRigidbody : null, isPlane))
                    continue;

                float roadY = RoadHeightAt(camPos);
                float topY = SceneryTopY(col, roadY, trackWallHeight);
                if (topY < roadY + MinBlockerHeightAboveRoad) continue;
                if (camPos.y >= topY + InsideCheckRadius * 0.5f) continue;

                return true;
            }
            return false;
        }

        bool IsRealSceneryBlocker(RaycastHit hit, float desiredCamY, bool isPlane, float trackWallHeight)
        {
            Collider col = hit.collider;
            if (IsIgnoredNonScenery(col, hit.rigidbody, isPlane)) return false;

            // Upward-facing slopes/hills/ground are handled by minimum camera height, never pull-in.
            if (hit.normal.y > GroundNormalFloorY) return false;

            float roadY = RoadHeightAt(hit.point);
            float topY = SceneryTopY(col, roadY, trackWallHeight);

            // Ignore anything lower than 1.2 m above the road next to the camera's path.
            if (topY < roadY + MinBlockerHeightAboveRoad) return false;

            // When the camera sits above the wall's top edge, it sees over the wall with no blocking.
            if (desiredCamY >= topY) return false;

            return true;
        }

        bool IsIgnoredNonScenery(Collider col, Rigidbody rb, bool isPlane)
        {
            if (col == null || col.isTrigger) return true;

            Transform t = col.transform;
            if (Target != null && (t == Target || t.IsChildOf(Target))) return true;

            // Ignore all racers (player and AI rivals).
            if (rb != null)
            {
                if (rb.TryGetComponent(out CarController _) || rb.GetComponentInParent<CarController>() != null)
                    return true;
                // Dynamic props (traffic cones, flying breakable chunks, debris) are not solid scenery.
                if (!rb.isKinematic) return true;
                if (rb.TryGetComponent(out MovingObstacle _)
                    || rb.TryGetComponent(out RotatingObstacle _)
                    || rb.TryGetComponent(out FallingObject _)
                    || rb.TryGetComponent(out HazardImpulse _)
                    || rb.TryGetComponent(out BreakableBarrier _))
                    return true;
            }
            if (col.TryGetComponent(out CarController _) || col.GetComponentInParent<CarController>() != null)
                return true;

            // Ignore pickups, pads, zones and transient gameplay hazards.
            if (col.TryGetComponent(out PowerUpBox _)
                || col.TryGetComponent(out Coin _)
                || col.TryGetComponent(out BoostPad _)
                || col.TryGetComponent(out SlowZone _)
                || col.TryGetComponent(out BreakableBarrier _)
                || col.TryGetComponent(out MovingObstacle _)
                || col.TryGetComponent(out RotatingObstacle _)
                || col.TryGetComponent(out FallingObject _)
                || col.TryGetComponent(out HazardImpulse _))
                return true;

            // Ground, road, shoulders, shortcuts and ramps are handled by minimum height instead.
            if (IsGroundSurface(col)) return true;

            // Invisible physics-only track boundary walls (stylized tracks disable Wall_L/Wall_R renderers)
            // and translucent plane sky-lane / sky-cage walls never visually hide the vehicle.
            if (IsTrackBoundaryWall(col))
            {
                if (isPlane) return true;
                MeshRenderer wallMr;
                if (col.TryGetComponent(out wallMr) && !wallMr.enabled) return true;
            }
            if (isPlane)
            {
                string n = col.gameObject.name;
                if (n.StartsWith("Wall") || n == "Lid") return true;
            }

            return false;
        }

        float ApplyMinGroundHeight(Vector3 camPos, float targetY, bool isPlane, bool isWater)
        {
            float minY = targetY + MinCamClearanceY;
            if (!isPlane)
            {
                if (isWater && WaterSurface.HasTrackField)
                {
                    float waterY = WaterSurface.BaseHeight(camPos.x, camPos.z)
                                 + WaterSurface.Height(camPos.x, camPos.z);
                    minY = Mathf.Max(minY, waterY + MinCamClearanceY);
                }
                else
                {
                    float groundY;
                    if (TrySampleGroundHeightAt(camPos, out groundY))
                        minY = Mathf.Max(minY, groundY + MinCamClearanceY);
                }
            }
            return Mathf.Max(camPos.y, minY);
        }

        bool TrySampleGroundHeightAt(Vector3 camPos, out float groundY)
        {
            Vector3 probeOrigin = new Vector3(camPos.x, camPos.y + GroundProbeAbove, camPos.z);
            int hits = Physics.RaycastNonAlloc(
                probeOrigin, Vector3.down, _groundHits, GroundProbeDistance, ~0, QueryTriggerInteraction.Ignore);

            float bestY = float.MinValue;
            bool found = false;
            float maxAllowedY = camPos.y + GroundProbeMaxStepUp;

            for (int i = 0; i < hits; i++)
            {
                RaycastHit h = _groundHits[i];
                if (h.collider == null || h.normal.y <= 0.50f) continue;
                if (!IsGroundSurface(h.collider)) continue;
                if (h.point.y > maxAllowedY) continue;

                if (h.point.y > bestY)
                {
                    bestY = h.point.y;
                    found = true;
                }
            }

            groundY = found ? bestY : camPos.y;
            return found;
        }

        float RoadHeightAt(Vector3 worldPos)
        {
            WaypointTrack wp = null;
            if (_car != null && _car.TrackRef != null)
                wp = _car.TrackRef;
            else if (RaceManager.Instance != null && RaceManager.Instance.Track != null)
                wp = RaceManager.Instance.Track.Waypoints;

            if (wp != null && wp.Count > 0)
            {
                int idx = wp.NearestIndex(worldPos, _wpHint, 24);
                if (_wpHint >= 0 && (wp.Point(idx) - worldPos).sqrMagnitude > 900f)
                    idx = wp.NearestIndex(worldPos, -1, 0);
                _wpHint = idx;
                return wp.Point(idx).y;
            }

            if (BattleManager.Instance != null && BattleManager.Instance.Arena != null)
                return BattleManager.Instance.Arena.Center.y;

            return Target != null ? Target.position.y : worldPos.y;
        }

        static float ActiveTrackWallHeight()
        {
            if (RaceManager.Instance != null && RaceManager.Instance.Track != null
                && RaceManager.Instance.Track.Definition != null)
                return RaceManager.Instance.Track.Definition.WallHeight;
            if (BattleManager.Instance != null && BattleManager.Instance.Arena != null)
                return BattleManager.Instance.Arena.WallHeight;
            return 1.0f;
        }

        static float SceneryTopY(Collider col, float roadY, float trackWallHeight)
        {
            // Continuous track walls (Wall_L / Wall_R) span the whole loop's elevation in AABB bounds,
            // so compute their local top edge from the nearby road height + TrackDefinition.WallHeight.
            if (IsTrackBoundaryWall(col))
                return roadY + trackWallHeight;
            return col.bounds.max.y;
        }

        static bool IsTrackBoundaryWall(Collider col)
        {
            if (col == null) return false;
            string n = col.gameObject.name;
            if (n == "Wall_L" || n == "Wall_R") return true;
            Transform p = col.transform.parent;
            return p != null && p.name == "Walls";
        }

        static bool IsGroundSurface(Collider col)
        {
            if (col == null) return false;
            if (col.TryGetComponent(out OffRoadSurface _)) return true;

            string n = col.gameObject.name;
            if (n == "Road" || n == "Ground" || n == "Floor" || n == "DirtPath"
                || n == "Shoulder_L" || n == "Shoulder_R")
                return true;

            Transform p = col.transform.parent;
            if (p != null)
            {
                string pn = p.name;
                if (pn == "Surfaces" || pn == "Shortcut" || pn == "Ramp")
                    return true;
            }
            return false;
        }

        void OrbitUpdate(float dt)
        {
            UpdateSmoothAspect(dt);
            float orbitFov, orbitDistScale, orbitHeightScale;
            ComputeNarrowScreenAdaptation(BaseFov, out orbitFov, out orbitDistScale, out orbitHeightScale);

            _orbitAngle += dt * 9f;
            float rad = _orbitAngle * Mathf.Deg2Rad;
            Vector3 pos = _orbitCenter
                + new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad)) * (_orbitRadius * orbitDistScale)
                + Vector3.up * (_orbitHeight * orbitHeightScale);
            transform.position = Vector3.Lerp(transform.position, pos, ExpBlend(2.5f, dt));
            Quaternion rot = Quaternion.LookRotation(_orbitCenter + Vector3.up * 1.2f - transform.position, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, rot, ExpBlend(2.5f, dt));
            if (_cam != null)
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, orbitFov, ExpBlend(2f, dt));
        }
    }
}
