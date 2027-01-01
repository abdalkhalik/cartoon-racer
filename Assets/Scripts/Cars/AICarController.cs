using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Drives an AI competitor. It follows the waypoint racing line, brakes for corners, dodges
    /// obstacles, occasionally goes for the player, uses its power-ups — and makes small mistakes
    /// on purpose so it feels like a rival rather than a robot.
    /// </summary>
    [RequireComponent(typeof(CarController))]
    public class AICarController : MonoBehaviour
    {
        public WaypointTrack Track;
        public AIPersonality Personality = AIPersonality.Beginner;

        [Header("Driving")]
        public float SteerGain = 2.1f;
        public float LookAheadBase = 4f;
        public float LookAheadSpeed = 0.42f;
        public float AvoidDistance = 9f;

        [Header("Grip cornering")]
        public float CarLateralLimitG = 1.90f;
        public float BikeLateralLimitG = 0.95f;
        public float BoatLateralLimitG = 0.80f;
        public float PlaneLateralLimitG = 1.40f;
        public float TankLateralLimitG = 1.15f;
        public float BrakeDecelMargin = 0.78f;
        public float CornerLookAheadScale = 0.72f;
        public float SlideCountersteerGain = 1.45f;
        public float EdgeKeepInStart = 0.70f;
        public float RivalSideClearance = 3.4f;
        public float RivalAheadRange = 14f;

        [Header("Model steering & lane planner")]
        public float CarLookAheadSec = 0.55f;
        public float BikeLookAheadSec = 0.95f;
        public float BoatLookAheadSec = 1.00f;
        public float PlaneLookAheadSec = 1.10f;
        public float TankLookAheadSec = 0.72f;
        public float CarYawRateTd = 0.16f;
        public float BikeYawRateTd = 0.25f;
        public float BoatYawRateTd = 0.26f;
        public float PlaneYawRateTd = 0.22f;
        public float TankYawRateTd = 0.32f;
        public float BikeLeanLeadSec = 0.22f;
        public float BikeLeanFeedbackGain = 0.45f;
        public float PlaneBankLeadSec = 0.18f;
        public float PlaneBankFeedbackGain = 0.35f;
        public float CarLaneChangeSpeed = 5.5f;
        public float BikeLaneChangeSpeed = 4.2f;
        public float BoatLaneChangeSpeed = 5.2f;
        public float PlaneLaneChangeSpeed = 6.5f;
        public float TankLaneChangeSpeed = 3.5f;
        public float CornerSpeedLookAheadSec = 3.5f;
        public float TankWallRubHeadingDeg = 12f;
        public float TankWallRubTriggerSec = 0.40f;
        public float TankPivotInwardDeg = 14f;
        public float MaxMistakeOverEdgeM = 0.60f;
        public float IceCarLookAheadSec = 0.78f;
        public float IceCarYawRateTd = 0.24f;
        public float IceCornerSpeedLookAheadSec = 4.2f;
        public float IceBrakePlanScale = 0.72f;
        public float IceMaxMistakeSec = 0.50f;
        public float WallReverseHeadingTriggerDeg = 45f;
        public float WallReverseHeadingExitDeg = 35f;
        public float WallReverseSpeedThreshold = 1.5f;
        public float WallReverseProximityM = 1.2f;
        public float WallReverseTriggerSec = 0.25f;
        public float WallReverseMaxDistM = 4.0f;

        [Header("Personality (filled in by ApplyPersonality)")]
        public float SpeedScale = 1f;
        public float Aggression = 0.3f;
        public float MistakeChance = 0.1f;
        public float DriftSkill = 0.5f;
        public float PowerEagerness = 0.5f;

        CarController _car;
        PowerUpUser _power;
        RacerProgress _progress;
        Transform _playerTransform;
        internal void Retarget(Transform target) => _playerTransform = target;

        int _waypoint;
        float _lateralBias;
        float _biasTimer;
        float _mistakeTimer;
        float _mistakeWideOffset;
        float _stuckTimer;
        float _reverseTimer;
        float _powerTimer;
        float _rubberBand = 1f;
        float _rubberTimer;
        float _driftTimer;
        float _dodgeCooldown;

        bool _hasProfile;
        RivalProfile _profile;
        bool _sawCountdown;
        float _goElapsed;

        public bool HasProfile { get { return _hasProfile; } }
        public RivalProfile Profile { get { return _profile; } }

        WaypointTrack _cachedTrack;
        float[] _cornerRadius;
        float[] _crestCurvature;
        float[] _trackSlope;
        float[] _rampAirZone;
        RampZone[] _rampZones;
        float _avgSpacing = 3f;

        readonly AIPathPlanner _planner = new AIPathPlanner();
        bool _plannerBound;
        float _plannedLateral;
        float _prevLeanDeg;
        float _leanRateEst;
        bool _hasPrevLean;
        float _prevSteerCmd;

        // Tank wall-rubbing brake-and-pivot recovery state (works in play mode and headless audits).
        float _wallContactTimer;
        float _wallContactSide;
        float _tankWallRubTimer;
        bool _tankPivotActive;
        internal int TankTurnsCompleted { get; private set; }
        internal int TankTurnsTimedOut { get; private set; }
        float _tankPivotWallSide;
        float _tankPivotTimer;
        float _tankPivotCooldown;

        // Nose-against-wall quick reverse recovery for AI-driven cars & bikes (never runs for human players).
        float _wallNoseTimer;
        bool _wallRevActive;
        float _wallRevWallSide;
        float _wallRevTimer;
        float _wallRevCooldown;
        Vector3 _wallRevStartPos;
        float _wallDriveOffTimer;
        float _wallDriveOffSide;
        float _postKnockTimer;

        float _altSeed;
        bool _initialized;
        float _elapsedTime;

        static int _nextStaggerSlot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStaggerStatics()
        {
            _nextStaggerSlot = 0;
        }

        const float Gravity = 9.81f;

        public float TargetSpeed { get; private set; }

        float Clock { get { return Application.isPlaying ? Time.time : _elapsedTime; } }

        void Awake()
        {
            Init();
        }

        /// <summary>Caches component references and random phase. Safe to call in edit mode.</summary>
        public void Init()
        {
            if (_initialized) return;
            _initialized = true;
            _car = GetComponent<CarController>();
            _power = GetComponent<PowerUpUser>();
            _progress = GetComponent<RacerProgress>();
            _altSeed = Random.value * 6f;
        }

        /// <summary>Seeds Unity's RNG and refreshes the AI's random phase for deterministic audits.</summary>
        public void Init(int seed)
        {
            Random.InitState(seed);
            _initialized = false;
            Init();
        }

        public void ApplyPersonality(AIPersonality personality)
        {
            if (!_initialized) Init();
            Personality = personality;
            if (_progress != null) _progress.Personality = personality;

            switch (personality)
            {
                case AIPersonality.Speedy:
                    SpeedScale = 1.06f; Aggression = 0.30f; MistakeChance = 0.06f;
                    DriftSkill = 0.85f; PowerEagerness = 0.8f; LookAheadBase = 5f;
                    break;
                case AIPersonality.Aggressive:
                    SpeedScale = 1.01f; Aggression = 1.00f; MistakeChance = 0.14f;
                    DriftSkill = 0.6f; PowerEagerness = 0.95f; LookAheadBase = 4f;
                    break;
                case AIPersonality.Defensive:
                    SpeedScale = 0.97f; Aggression = 0.12f; MistakeChance = 0.08f;
                    DriftSkill = 0.5f; PowerEagerness = 0.35f; LookAheadBase = 4.5f;
                    break;
                default: // Beginner
                    SpeedScale = 0.88f; Aggression = 0.10f; MistakeChance = 0.30f;
                    DriftSkill = 0.25f; PowerEagerness = 0.25f; LookAheadBase = 3.5f;
                    break;
            }
        }

        /// <summary>
        /// Configures this AI from a fixed <see cref="RivalProfile"/>. Each trait produces a
        /// visible driving habit while keeping the average pace of any four rivals aligned with
        /// the baseline campaign pace.
        /// </summary>
        public void ApplyRivalProfile(RivalProfile profile)
        {
            if (!_initialized) Init();
            _hasProfile = true;
            _profile = profile;

            SpeedScale = 0.980f
                       + (profile.Consistency - 0.74f) * 0.04f
                       + (profile.CornerMargin - 0.54f) * 0.04f;
            Aggression = profile.Aggression;
            MistakeChance = Mathf.Lerp(0.22f, 0.01f, profile.Consistency);
            DriftSkill = profile.DriftLove;
            PowerEagerness = 1f - profile.PowerUpPatience;
            LookAheadBase = Mathf.Lerp(3.8f, 5.2f, profile.CornerMargin);

            if (profile.Aggression >= 0.75f) Personality = AIPersonality.Aggressive;
            else if (profile.CornerMargin >= 0.75f) Personality = AIPersonality.Defensive;
            else if (profile.Consistency >= 0.65f) Personality = AIPersonality.Speedy;
            else Personality = AIPersonality.Beginner;
            if (_progress != null) _progress.Personality = Personality;
        }

        public void Bind(WaypointTrack track, Transform player)
        {
            Track = track;
            _playerTransform = player;
            _sawCountdown = false;
            _goElapsed = 0f;
            _plannerBound = false;
            _hasPrevLean = false;
            _leanRateEst = 0f;
            _prevSteerCmd = 0f;
            _wallContactTimer = 0f;
            _wallContactSide = 0f;
            _tankWallRubTimer = 0f;
            _tankPivotActive = false;
            _tankPivotTimer = 0f;
            _tankPivotCooldown = 0f;
            _wallNoseTimer = 0f;
            _wallRevActive = false;
            _wallRevTimer = 0f;
            _wallRevCooldown = 0f;
            _wallDriveOffTimer = 0f;
            _postKnockTimer = 0f;
            _stuckTimer = _reverseTimer = 0f;
            _stuckAttempts = 0;
            if (track != null)
            {
                EnsureTrackCache();
                _waypoint = track.NearestIndex(transform.position);
            }
        }

        /// <summary>Called by HazardImpulse right after a knock so the AI drives on immediately.</summary>
        public void NotifyHazardKnock()
        {
            _postKnockTimer = 0.85f;
            _stuckAttempts=0;
            _stuckTimer = 0f;
            _reverseTimer = 0f;
            _wallNoseTimer = 0f;
            _wallRevActive = false;
            _driftTimer = 0f;
            _planner.ClearCommit();
        }

        public bool BattleMode;
        RacerProgress _battleTarget;
        float _retargetTimer;

        void Update()
        {
            Tick(Time.deltaTime);
        }

        /// <summary>Advances AI decision-making by one step. Exposed for headless editor audits.</summary>
        public void Tick(float dt)
        {
            if (!_initialized) Init();
            if (_car == null) return;
            if (!Application.isPlaying) _elapsedTime += dt;

            if (BattleMode)
            {
                BattleUpdate(dt);
                return;
            }

            if (Track == null || Track.Count == 0) return;
            if (!_car.ControlsEnabled)
            {
                _sawCountdown = true;
                _goElapsed = 0f;
                _prevSteerCmd = 0f;
                _wallNoseTimer = 0f;
                _wallRevActive = false;
                _wallDriveOffTimer = 0f;
                _postKnockTimer = 0f;
                _car.Input.Clear();
                return;
            }
            if (_sawCountdown) _goElapsed += dt;

            EnsureTrackCache();
            _waypoint = Track.NearestIndex(transform.position, _waypoint, 20);

            bool multiLap;
            bool isFinalLap = IsFinalLap(out multiLap);

            bool usesSurface = _car.Vehicle != VehicleType.Plane && !_car.Vehicle.IsWater();
            float surfaceGrip = usesSurface ? Mathf.Max(0.20f, _car.Surface.Grip) : 1f;
            float weatherGrip = Mathf.Max(0.15f, Weather.GripFor(_car.Surface.Type, _car.Vehicle));
            float lowGripT = usesSurface ? LowGripFactor(surfaceGrip, weatherGrip) : 0f;

            UpdateBias(dt);
            UpdateRubberBand(dt);
            UpdateMistakes(dt, lowGripT);

            // Track smoothed lean/bank rate for bike rollout and plane bank-lead damping.
            if (dt > 1e-4f)
            {
                if (_hasPrevLean)
                {
                    float rawLeanRate = Mathf.Clamp((_car.LeanDeg - _prevLeanDeg) / dt, -180f, 180f);
                    _leanRateEst = Mathf.Lerp(_leanRateEst, rawLeanRate, 1f - Mathf.Exp(-18f * dt));
                }
                else
                {
                    _leanRateEst = 0f;
                    _hasPrevLean = true;
                }
                _prevLeanDeg = _car.LeanDeg;
            }

            Vector3 wpPos = Track.Point(_waypoint);
            Vector3 wpRight = Track.Right(_waypoint);
            float lateralPos = Vector3.Dot(transform.position - wpPos, wpRight);
            float vLatRoad = _car.Body != null
                ? Vector3.Dot(new Vector3(_car.Body.linearVelocity.x, 0f, _car.Body.linearVelocity.z), wpRight)
                : 0f;
            float safeHalf = AIPathPlanner.SafeHalfWidthFor(Track, _car.Vehicle);

            if (!_plannerBound)
            {
                int slot = _progress != null ? _progress.GridSlot : (_nextStaggerSlot++);
                float initLat = Mathf.Clamp(lateralPos, -safeHalf, safeHalf);
                _planner.Reset(slot, initLat);
                _plannedLateral = initLat;
                _plannerBound = true;
            }

            // 1. Corner speed from the same per-vehicle authority function (v = sqrt(mu * g * r),
            //    with an 8..15% personality margin), v^2 braking distance, and present sideways drift.
            float minRadiusAhead;
            float aBrake;
            float desired = ComputeTargetSpeed(
                surfaceGrip, weatherGrip, isFinalLap, multiLap, lateralPos, vLatRoad,
                out minRadiusAhead, out aBrake);

            // StartReaction: fast starters launch hard off the grid; patient starters ease away.
            float startThrottleCap = 1f;
            float startThrottleFloor = -1f;
            if (_hasProfile && _sawCountdown && _goElapsed < 2.6f)
            {
                float reactionDelay = Mathf.Lerp(0.42f, 0.0f, _profile.StartReaction);
                if (_goElapsed < reactionDelay)
                {
                    startThrottleCap = 0.28f;
                }
                else if (_profile.StartReaction > 0.65f)
                {
                    float surgeT = 1f - Mathf.Clamp01((_goElapsed - reactionDelay) / 2.2f);
                    float surge = 1f + 0.14f * Mathf.Clamp01((_profile.StartReaction - 0.65f) / 0.35f) * surgeT;
                    desired *= surge;
                    if (minRadiusAhead > 45f) startThrottleFloor = 0.92f;
                }
            }

            // 2. Airborne driver behavior: steer gently toward the direction of flight and lift nothing.
            bool airborneJump = (_car.Vehicle != VehicleType.Plane && !_car.Vehicle.IsWater() && !_car.IsGrounded)
                             || (_car.Vehicle.IsWater() && _car.WaterContact <= 0.04f);
            if (airborneJump)
            {
                TargetSpeed = desired;
                _driftTimer = 0f;
                _prevSteerCmd = 0f;
                _wallNoseTimer = 0f;
                _wallRevActive = false;
                _wallDriveOffTimer = 0f;

                float airSteer = 0f;
                if (_car.Body != null)
                {
                    Vector3 horizVel = new Vector3(_car.Body.linearVelocity.x, 0f, _car.Body.linearVelocity.z);
                    if (horizVel.sqrMagnitude > 4f)
                    {
                        Vector3 flatFwd = FlatForward();
                        Vector3 flatRight = Vector3.Cross(Vector3.up, flatFwd);
                        float flightErr = Mathf.Atan2(Vector3.Dot(horizVel, flatRight), Vector3.Dot(horizVel, flatFwd));
                        airSteer = Mathf.Clamp(flightErr / (25f * Mathf.Deg2Rad), -1f, 1f);
                    }
                }

                float airThrottle = startThrottleCap < 1f ? startThrottleCap : 1f;
                _car.Input = new CarInput
                {
                    Throttle = airThrottle,
                    Steer = airSteer,
                    Handbrake = false,
                    UsePower = false,
                    Fire = WantsToShoot(),
                    RollLeft = false,
                    RollRight = false
                };
                UpdatePowerUse(dt);
                return;
            }

            float fwdSpeed = Mathf.Max(0f, _car.ForwardSpeed);
            float cornerT = Mathf.InverseLerp(20f, 65f, minRadiusAhead);

            // 2b. Wall recoveries:
            //     - Nose-against-wall quick reverse (> 45 deg, < 1.5 m/s within 1.2 m of wall for 0.25 s)
            //       for AI-driven cars & bikes (never affects real human players).
            //     - Tank wall-rubbing brake-and-pivot (> 12 deg for 0.4 s).
            if (_wallContactTimer > 0f) _wallContactTimer = Mathf.Max(0f, _wallContactTimer - dt);
            if (_tankPivotCooldown > 0f) _tankPivotCooldown = Mathf.Max(0f, _tankPivotCooldown - dt);
            if (_wallRevCooldown > 0f) _wallRevCooldown = Mathf.Max(0f, _wallRevCooldown - dt);
            if (_wallDriveOffTimer > 0f) _wallDriveOffTimer = Mathf.Max(0f, _wallDriveOffTimer - dt);
            if (_postKnockTimer > 0f) _postKnockTimer = Mathf.Max(0f, _postKnockTimer - dt);

            if (_progress != null && _progress.StalledTime >= 4.5f && _car.Vehicle == VehicleType.Car &&
                _car.IsGrounded && !_car.Body.isKinematic && !_car.Frozen && _postKnockTimer <= 0f &&
                _car.SpinTimer <= 0f && _car.SlipperyTimer <= 0f && _car.SpeedKmh < 15f &&
                !_wallRevActive && _reverseTimer <= 0f && Mathf.Abs(lateralPos) > Track.Width * .35f &&
                Vector3.Dot(transform.forward, wpRight) * Mathf.Sign(lateralPos) >= -.15f)
            {
                // A car can keep rolling along the rail just fast enough to miss the
                // low-speed detector. Unload the side facing the rail while it turns.
                // The normal watchdog still requires actual progress down the course.
                Vector3 inward = Vector3.ProjectOnPlane(-Mathf.Sign(lateralPos) * wpRight, Vector3.up).normalized;
                float away = Vector3.Dot(_car.Body.linearVelocity, inward);
                float acceleration = Mathf.Clamp((3f - away) * 3f, 0f, 9f);
                _car.Body.AddForce(inward * acceleration, ForceMode.Acceleration);
            }

            if (usesSurface && _car.Vehicle != VehicleType.Tank && _car.IsGrounded)
            {
                float revThrottle;
                float revSteer;
                if (StepWallNoseReverse(dt, lateralPos, wpRight, safeHalf, lowGripT, out revThrottle, out revSteer))
                {
                    TargetSpeed = 0f;
                    _driftTimer = 0f;
                    _prevSteerCmd = revSteer;
                    _car.Input = new CarInput
                    {
                        Throttle = revThrottle,
                        Steer = revSteer,
                        Handbrake = false,
                        UsePower = false,
                        Fire = WantsToShoot(),
                        RollLeft = false,
                        RollRight = false
                    };
                    UpdatePowerUse(dt);
                    return;
                }
            }
            else
            {
                _wallNoseTimer = 0f;
                _wallRevActive = false;
            }

            if (_car.Vehicle == VehicleType.Tank && _car.IsGrounded)
            {
                float pivotThrottle;
                float pivotSteer;
                if (StepTankWallPivot(dt, lateralPos, safeHalf, out pivotThrottle, out pivotSteer))
                {
                    // Pivoting deliberately stops forward motion. Never resume a stale
                    // backup manoeuvre after the tracks have finished turning.
                    _reverseTimer=_stuckTimer=0;
                    _stuckAttempts=0;
                    TargetSpeed = 0f;
                    _car.Input = new CarInput
                    {
                        Throttle = pivotThrottle,
                        Steer = pivotSteer,
                        TankPivot = true,
                        TankTurnAround = Vector3.Dot(FlatForward(), Track.Forward(_waypoint)) < 0f,
                        Handbrake = false,
                        UsePower = false,
                        Fire = WantsToShoot(),
                        RollLeft = false,
                        RollRight = false
                    };
                    UpdatePowerUse(dt);
                    return;
                }
            }
            else
            {
                _tankWallRubTimer = 0f;
                _tankPivotActive = false;
            }

            // Compute current steering authority up front so the planner traces physically reachable
            // curves for this vehicle's real turning rate (critical for slow-turning tanks).
            float fullSteerYawRate;
            float currentLatG;
            float bikeGripYaw;
            float bikeGEff;
            ComputeVehicleAuthority(
                fwdSpeed, surfaceGrip, weatherGrip,
                out fullSteerYawRate, out currentLatG, out bikeGripYaw, out bikeGEff);

            // 3. Preferred racing line (personality-shaped apex & gentle wide-line mistakes; never a crash).
            float gripLineScale = (surfaceGrip < 0.55f) ? 0.25f
                                : (surfaceGrip < 0.85f || weatherGrip < 0.90f) ? 0.42f : 1f;
            float cornerLineScale = Mathf.Lerp(0.55f, 1f, cornerT);
            float preferredLateral = Mathf.Clamp(_lateralBias * gripLineScale * cornerLineScale, -safeHalf * 0.78f, safeHalf * 0.78f);

            // Aggressive rivals take the inside apex of upcoming corners.
            float aggTrait = _hasProfile ? _profile.Aggression : Aggression;
            if (aggTrait > 0.35f && minRadiusAhead < 55f)
            {
                float turnDot = Vector3.Dot(Track.Forward(_waypoint + 5), wpRight);
                if (Mathf.Abs(turnDot) > 0.08f)
                {
                    float aggFactor = Mathf.Clamp01((aggTrait - 0.35f) / 0.65f);
                    float cornerTight = 1f - Mathf.InverseLerp(18f, 55f, minRadiusAhead);
                    float insideTarget = Mathf.Sign(turnDot) * safeHalf * 0.68f;
                    preferredLateral = Mathf.Lerp(preferredLateral, insideTarget, aggFactor * cornerTight * 0.62f);
                }
            }

            // Aggressive rivals gently pressure the player's line at medium range; the planner enforces clearance.
            preferredLateral = ApplyChaseLateral(preferredLateral, safeHalf);

            // Small character mistakes: visible wide line capped so outer wheels stay at most 0.6 m over edge line.
            float ownHalfW = AIPathPlanner.HalfWidthFor(_car.Vehicle);
            float edgeLineCenter = Mathf.Max(0.8f, Track.Width * 0.5f - ownHalfW);
            // 3b. Detect approaching jump ramp (0..28 m ahead) so we line up straight with the
            //     landing direction and never drift or snap steering on the ramp lip (L13/L15).
            bool approachingRamp = false;
            float rampDistToLip = 999f;
            RampZone activeRamp = default(RampZone);
            if (usesSurface && _rampZones != null && _rampZones.Length > 0)
            {
                for (int r = 0; r < _rampZones.Length; r++)
                {
                    RampZone rz = _rampZones[r];
                    Vector3 lipPos = rz.Center + rz.Forward * 3.5f;
                    Vector3 toLip = lipPos - transform.position;
                    toLip.y = 0f;
                    if (toLip.sqrMagnitude > 36f * 36f) continue;

                    float distToLip = Vector3.Dot(toLip, rz.Forward);
                    if (distToLip < -1.5f || distToLip > 28f) continue;

                    float latToRamp = Mathf.Abs(Vector3.Dot(transform.position - rz.Center, rz.Right));
                    if (latToRamp > rz.HalfWidth + 2.6f && Mathf.Abs(lateralPos) > rz.HalfWidth + 2.2f)
                        continue;

                    if (distToLip < rampDistToLip)
                    {
                        rampDistToLip = distToLip;
                        activeRamp = rz;
                        approachingRamp = true;
                    }
                }
            }

            if (approachingRamp)
            {
                float rampAlignT = Mathf.InverseLerp(28f, 8f, rampDistToLip);
                preferredLateral = Mathf.Lerp(preferredLateral, 0f, rampAlignT);
            }
            else if (Mathf.Abs(_mistakeWideOffset) > 0.01f)
            {
                float wideScale = surfaceGrip < 0.60f ? surfaceGrip * 0.55f : Mathf.Clamp01(surfaceGrip);
                float safeMistakeCap = lowGripT > 0f ? safeHalf * Mathf.Lerp(0.92f, 0.72f, lowGripT) : safeHalf * 0.92f;
                float maxMistakeLat = Mathf.Min(safeMistakeCap, edgeLineCenter + MaxMistakeOverEdgeM - 0.85f);
                maxMistakeLat = Mathf.Max(safeHalf * 0.50f, maxMistakeLat);
                preferredLateral = Mathf.Clamp(preferredLateral + _mistakeWideOffset * wideScale,
                    -maxMistakeLat, maxMistakeLat);
            }

            // 4. Staggered 5 Hz lane planner (pair evaluation around swinging hazards + bypass lanes).
            float sideMarginExtra = SideMarginExtraForPersonality();
            float baseLaneRate = LaneChangeSpeedFor(_car.Vehicle);
            if (_car.Vehicle == VehicleType.Car && lowGripT > 0f)
                baseLaneRate *= Mathf.Lerp(1f, 0.70f, lowGripT);
            AIPathPlan plan = _planner.Update(
                dt, Clock, _car, Track, _waypoint, _avgSpacing,
                lateralPos, preferredLateral, desired, aBrake, sideMarginExtra,
                fullSteerYawRate, baseLaneRate, lowGripT, _postKnockTimer > 0f);

            // Right after a hazard knock, ignore planner caps and drive straight on through the
            // 1.5 s collision-ignored obstacle toward the road direction.
            if (_postKnockTimer <= 0f)
                desired = Mathf.Min(desired, plan.SpeedCap);
            TargetSpeed = desired;

            // Smoothly rate-limit lane changes to what this vehicle can cleanly execute, honoring
            // any wider tarmac bypass lane chosen outside a swinging obstacle's reach.
            float activeHalf = Mathf.Max(safeHalf, plan.SafeHalfWidth);
            float laneRate = baseLaneRate * (plan.UrgentDodge ? 1.55f : 1f);
            _plannedLateral = Mathf.MoveTowards(_plannedLateral, plan.TargetLateral, laneRate * dt);
            _plannedLateral = Mathf.Clamp(_plannedLateral, -activeHalf, activeHalf);

            float targetLateral = _plannedLateral;
            if (_postKnockTimer > 0f)
            {
                targetLateral = Mathf.Lerp(targetLateral, 0f, 0.75f);
            }
            else if (approachingRamp && !plan.UrgentDodge)
            {
                float rampAlignT = Mathf.InverseLerp(24f, 6f, rampDistToLip);
                targetLateral = Mathf.Lerp(targetLateral, 0f, rampAlignT * 0.85f);
            }
            if (_wallDriveOffTimer > 0f)
            {
                float roadReturn = Mathf.Clamp(-_wallDriveOffSide * Mathf.Min(safeHalf * 0.35f, 2.5f), -safeHalf, safeHalf);
                targetLateral = Mathf.Lerp(targetLateral, roadReturn, 0.75f);
            }

            // Pull firmly back inside the road as soon as wheels approach or cross the edge line
            // (without fighting an intentional tarmac bypass lane that stays cleanly inside the edge).
            float absLat = Mathf.Abs(lateralPos);
            float keepInStart = safeHalf * Mathf.Max(0.85f, EdgeKeepInStart);
            float pullTrigger = Mathf.Max(safeHalf * 0.96f, Mathf.Min(activeHalf, edgeLineCenter - 0.15f));
            if (absLat > pullTrigger)
            {
                float overSpan = Mathf.Max(0.55f, (edgeLineCenter + MaxMistakeOverEdgeM) - pullTrigger);
                float pull = Mathf.Clamp01((absLat - pullTrigger) / overSpan);
                float safeReturn = -Mathf.Sign(lateralPos) * Mathf.Min(safeHalf * 0.30f, 1.6f);
                targetLateral = Mathf.Lerp(targetLateral, safeReturn, pull * 0.90f);
            }

            // 5. Per-vehicle look-ahead time (shorter in tight bends and during urgent obstacle dodges).
            float lookDist = ComputeLookAheadDistance(fwdSpeed, cornerT, plan.UrgentDodge, lowGripT);
            // A floating log yields on contact. Maintain rudder authority
            // instead of waiting for the entire channel to clear.
            if (_car.Vehicle.IsWater() && !_car.Frozen && _car.SlowTimer <= 0)
                desired = Mathf.Max(desired, 10f);
            // The halfway monster reaches across the centre and left lane.
            // Approach on the right so the lane stays open after the lunge.
            if (_car.Vehicle != VehicleType.Plane && !plan.UrgentDodge)
            {
                float toMonster = Mathf.Repeat(Track.DistanceAlong(Track.Count / 2)
                    - Track.DistanceAlong(_waypoint), Track.TotalLength);
                if (toMonster < 66)
                    targetLateral = Mathf.Lerp(targetLateral, safeHalf * 0.78f, Mathf.InverseLerp(66, 32, toMonster));
            }
            var world = RaceManager.Instance?.Track?.World;
            if (world != null && !plan.UrgentDodge)
                targetLateral = world.Guide(_waypoint,targetLateral,safeHalf,_car);
            if (_car.Patrol!=null && !plan.UrgentDodge && _postKnockTimer<=0)
            {
                _car.Patrol.Intercept(_car,Track,_waypoint,safeHalf,ref desired,ref targetLateral);
                TargetSpeed=desired;
            }
            Vector3 target = SampleTrackOffset(lookDist, targetLateral);

            // 6. Model-based steering for ALL vehicles:
            //    kappa = 2 * x / L^2, wantedYaw = v * kappa, divided by vehicle full-steer yaw rate,
            //    plus rate feedback (wanted - actual) * Td and bike lean-lead / plane bank-lead.
            Vector3 local = ToSteeringLocal(target);
            float horizDistSq = local.x * local.x + local.z * local.z;
            float wantedYaw;
            if (local.z >= 0.5f && horizDistSq > 1e-4f)
            {
                float kappa = (2f * local.x) / Mathf.Max(4f, horizDistSq);
                wantedYaw = Mathf.Max(2.5f, fwdSpeed) * kappa;
            }
            else
            {
                wantedYaw = (local.x >= 0f ? 1f : -1f) * fullSteerYawRate;
            }

            float actualYaw = _car.Body != null ? Vector3.Dot(_car.Body.angularVelocity, Vector3.up) : 0f;
            float steer = ComputeModelSteer(wantedYaw, actualYaw, fwdSpeed, fullSteerYawRate, bikeGripYaw, bikeGEff, lowGripT);

            // Final straight line-up onto a jump ramp lip so cars never launch sideways off-road.
            if (approachingRamp && rampDistToLip <= 14f)
            {
                Vector3 flatFwd = FlatForward();
                float rampHeadingErrRad = Vector3.SignedAngle(flatFwd, activeRamp.Forward, Vector3.up) * Mathf.Deg2Rad;
                float rampYawCmd = Mathf.Clamp(rampHeadingErrRad * 2.6f - actualYaw * 0.25f, -fullSteerYawRate, fullSteerYawRate);
                float rampSteer = Mathf.Clamp(rampYawCmd / Mathf.Max(0.25f, fullSteerYawRate), -1f, 1f);
                float straightBlend = Mathf.InverseLerp(14f, 4f, rampDistToLip);
                steer = Mathf.Lerp(steer, rampSteer, straightBlend * 0.85f);
                if (rampDistToLip <= 7f)
                {
                    float lipCap = Mathf.Abs(rampHeadingErrRad) > 10f * Mathf.Deg2Rad ? 0.55f : 0.28f;
                    steer = Mathf.Clamp(steer, -lipCap, lipCap);
                }
            }

            // Smooth proportional throttle/brake against real corner speed and planner yield cap.
            float speedErr = desired - _car.ForwardSpeed;
            float brakeSpan = Mathf.Lerp(4.5f, 6.5f, lowGripT);
            float throttle;
            if (_postKnockTimer > 0f && _car.ForwardSpeed < desired)
                throttle = 1.0f;
            else if (speedErr >= 0f)
                throttle = Mathf.Clamp01(0.45f + speedErr * 0.45f);
            else if (speedErr > -1.2f)
                throttle = Mathf.Lerp(0.45f, 0f, -speedErr / 1.2f);
            else
                throttle = -Mathf.Clamp01((-speedErr - 1.0f) / brakeSpan);

            // On ice (tyre model), brake softly so the front tyres never pass their longitudinal slip peak.
            if (throttle < 0f && lowGripT > 0f && _car.Vehicle == VehicleType.Car && PhysicsSettings.UseTyreModel)
            {
                float maxBrake = ComputeNonLockupBrakeThrottle(fwdSpeed, surfaceGrip, weatherGrip, steer);
                float brakeCap = Mathf.Lerp(1f, maxBrake, lowGripT);
                if (throttle < -brakeCap) throttle = -brakeCap;
            }

            if (startThrottleCap < 1f) throttle = Mathf.Min(throttle, startThrottleCap);
            if (startThrottleFloor > 0f) throttle = Mathf.Max(throttle, startThrottleFloor);

            // Catch our own slides with countersteer and a brief throttle lift without fighting clean arcs.
            if (usesSurface && _car.IsGrounded && _car.ForwardSpeed > 5f)
            {
                float beta = Mathf.Atan2(_car.LateralSpeed, Mathf.Max(_car.ForwardSpeed, 2f));
                float absBeta = Mathf.Abs(beta);
                float slipDeadzone = _car.Vehicle == VehicleType.Bike ? 0.14f : 0.12f;
                if (absBeta > slipDeadzone)
                {
                    float excess = absBeta - slipDeadzone;
                    float csScale = (_driftTimer > 0f && _car.Vehicle == VehicleType.Car) ? 0.65f : 1.0f;
                    float csGain = SlideCountersteerGain * Mathf.Lerp(1f, 1.15f, lowGripT);
                    steer += Mathf.Sign(beta) * Mathf.Clamp(excess * csGain * csScale, 0f, 0.75f);
                }
                float liftStart = Mathf.Lerp(0.28f, 0.18f, lowGripT);
                float liftTarget = Mathf.Lerp(0.35f, 0.25f, lowGripT);
                if (absBeta > liftStart && throttle > 0.40f)
                    throttle = Mathf.Lerp(throttle, liftTarget, Mathf.Clamp01((absBeta - liftStart) / 0.25f));
            }

            steer = Mathf.Clamp(steer, -1f, 1f);

            // On ice (tyre model), do not add steering when the front tyres are already sliding;
            // ease the wheel back toward peak slip until they bite again.
            if (lowGripT > 0f && _car.Vehicle == VehicleType.Car && PhysicsSettings.UseTyreModel
                && _car.IsGrounded && _car.ForwardSpeed > 6f)
            {
                steer = EaseFrontUndersteerOnLowGrip(steer, fwdSpeed, actualYaw, lowGripT);
            }
            _prevSteerCmd = steer;

            // Latched drift on corners — high DriftLove holds drifts through long bends without flickering on ice.
            if (_driftTimer > 0f) _driftTimer -= dt;
            if (_hasProfile)
            {
                float driftRadius = Mathf.Lerp(20f, 44f, _profile.DriftLove);
                float driftSteerMin = Mathf.Lerp(0.62f, 0.34f, _profile.DriftLove);
                float driftSpeedMin = Mathf.Lerp(60f, 42f, _profile.DriftLove);
                float minDriftGrip = _profile.DriftLove > 0.75f ? 0.72f : 0.85f;
                bool canDriftCorner = minRadiusAhead < driftRadius && surfaceGrip >= minDriftGrip && weatherGrip >= 0.85f
                                   && _profile.DriftLove > 0.35f && _car.SpeedKmh > driftSpeedMin
                                   && Mathf.Abs(steer) > driftSteerMin && absLat < keepInStart;
                if (canDriftCorner)
                {
                    if (_driftTimer <= 0f)
                        _driftTimer = Mathf.Lerp(0.45f, 1.35f, _profile.DriftLove);
                    else if (_profile.DriftLove > 0.70f && _driftTimer < 0.35f)
                        _driftTimer = 0.45f;
                }
                float releaseSteer = _profile.DriftLove > 0.70f ? 0.22f : 0.32f;
                if (Mathf.Abs(steer) < releaseSteer || _car.SpeedKmh < 32f || absLat > safeHalf * 0.88f)
                    _driftTimer = 0f;
            }
            else
            {
                bool canDriftCorner = minRadiusAhead < 24f && surfaceGrip >= 0.85f && weatherGrip >= 0.90f
                                   && DriftSkill > 0.50f && _car.SpeedKmh > 55f
                                   && Mathf.Abs(steer) > 0.55f && absLat < safeHalf * 0.70f;
                if (canDriftCorner && _driftTimer <= 0f)
                    _driftTimer = 0.65f;
                if (Mathf.Abs(steer) < 0.30f || _car.SpeedKmh < 35f || absLat > safeHalf * 0.88f)
                    _driftTimer = 0f;
            }
            if (approachingRamp || _car.LandAirboat) _driftTimer = 0f;
            bool drift = _driftTimer > 0f && _car.Vehicle == VehicleType.Car;

            // In soft shoulders, reversing when already facing into the lane wedges
            // the rear against the barrier. Let the driven wheels pull it away first.
            bool atRail = _car.Vehicle == VehicleType.Car && absLat > Track.Width * .5f - 1f;
            if (atRail && _car.IsGrounded && !_car.Frozen && _car.SpeedKmh < 18f &&
                _car.SpinTimer <= 0f && _car.SlipperyTimer <= 0f &&
                Vector3.Dot(transform.forward,wpRight) * Mathf.Sign(lateralPos) < -.15f)
            {
                throttle = 1f;
                drift = false;
                _reverseTimer = 0f;
                steer = Mathf.Clamp(steer,-.4f,.4f);
                Vector3 pull = (wpRight * -Mathf.Sign(lateralPos) + Track.Forward(_waypoint) * .4f).normalized;
                _car.Body.AddForce(pull * Mathf.Max(0f,5f - Vector3.Dot(_car.Body.linearVelocity,pull)) * 2f,
                    ForceMode.Acceleration);
            }
            else HandleStuck(dt, lateralPos, lowGripT, ref throttle, ref steer);

            // Plane throttle means climb/dive — AI planes drift gently around cruise height,
            // use the air brake only above target corner speed, and barrel-roll away from chasing rockets.
            bool rollLeft = false;
            bool rollRight = false;
            if (_dodgeCooldown > 0f) _dodgeCooldown -= dt;
            if (_car.Vehicle == VehicleType.Plane)
            {
                throttle = Mathf.Sin(Clock * 0.5f + _altSeed) * 0.3f;
                drift = _car.ForwardSpeed > desired + 2.5f;
                // Follow the grade of steep cloud routes before a climb or dive.
                // Brake ahead of the apex so the bank can turn within the lane.
                if (Track != null && Track.FlightGrades)
                {
                    float altitudeError = Track.Point(_waypoint + 8).y + 4.6f - transform.position.y;
                    throttle = Mathf.Clamp(altitudeError / 10f, -.8f, .9f);
                    if (minRadiusAhead < 65f && fwdSpeed > 19f) drift = true;
                }
                if (_dodgeCooldown <= 0f && !_car.IsInManoeuvre && RocketProjectile.IsThreatening(_car, 28f))
                {
                    _dodgeCooldown = 2.6f;
                    float lat = Track != null ? Vector3.Dot(transform.position - Track.Point(_waypoint), Track.Right(_waypoint)) : 0f;
                    rollLeft = lat > 0f;
                    rollRight = !rollLeft;
                }
            }

            _car.Input = new CarInput
            {
                Throttle = Mathf.Clamp(throttle, -1f, 1f),
                Steer = steer,
                Handbrake = drift,
                UsePower = false,
                Fire = WantsToShoot(),
                RollLeft = rollLeft,
                RollRight = rollRight
            };

            bool holdBoostForFinalLap = _hasProfile && _profile.BoostLate > 0.65f && multiLap && !isFinalLap;
            if (!drift && _car.DriftCharge > 0.5f && !holdBoostForFinalLap)
                _car.ReleaseDriftBoost();
            else if (isFinalLap && !drift && _hasProfile && _profile.BoostLate > 0.65f && _car.DriftCharge >= 0.35f)
                _car.ReleaseDriftBoost();

            UpdatePowerUse(dt);
        }

        /// <summary>Arena brain: hunt the nearest living enemy and use whatever weapon arrives.</summary>
        void BattleUpdate(float dt)
        {
            if (!_car.ControlsEnabled)
            {
                _car.Input.Clear();
                return;
            }

            _retargetTimer -= dt;
            if (_retargetTimer <= 0f || _battleTarget == null || IsDead(_battleTarget))
            {
                _retargetTimer = 1f;
                _battleTarget = NearestEnemy();
            }

            float steer = 0f;
            float throttle = 1f;

            // Unarmed fighters race for the nearest weapon box; armed ones hunt.
            Vector3? goal = null;
            if (_power != null && !_power.HasPower)
            {
                var box = NearestAvailableBox();
                if (box != null) goal = box.transform.position;
            }
            if (goal == null && _battleTarget != null) goal = _battleTarget.transform.position;

            if (goal.HasValue)
            {
                Vector3 local = ToSteeringLocal(goal.Value);
                steer = Mathf.Clamp(local.x / Mathf.Max(3f, Mathf.Abs(local.z)) * SteerGain, -1f, 1f);
                if (local.z < 0f) steer = local.x >= 0f ? 1f : -1f;   // goal behind: swing round

                if (_car.Vehicle == VehicleType.Plane)
                    throttle = Mathf.Clamp((goal.Value.y - transform.position.y) * 0.6f, -1f, 1f);
                else if (_battleTarget != null && goal.Value == _battleTarget.transform.position
                         && local.magnitude < 7f)
                    throttle = 0.45f;   // don't ram past the target at full tilt
            }

            steer += Avoidance();
            steer = Mathf.Clamp(steer, -1f, 1f);
            if (_car.Vehicle != VehicleType.Plane) HandleStuck(dt, 0f, 0f, ref throttle, ref steer);

            bool rollLeft = false;
            bool rollRight = false;
            if (_dodgeCooldown > 0f) _dodgeCooldown -= dt;
            if (_car.Vehicle == VehicleType.Plane && _dodgeCooldown <= 0f && !_car.IsInManoeuvre
                && RocketProjectile.IsThreatening(_car, 28f))
            {
                _dodgeCooldown = 2.6f;
                rollLeft = _altSeed > 3f;
                rollRight = !rollLeft;
            }

            _car.Input = new CarInput
            {
                Throttle = Mathf.Clamp(throttle, -1f, 1f),
                Steer = steer,
                Handbrake = false,
                UsePower = false,
                Fire = WantsToShoot(),
                RollLeft = rollLeft,
                RollRight = rollRight
            };

            UpdatePowerUse(dt);
        }

        Vector3 FlatForward()
        {
            Vector3 flatFwd = new Vector3(transform.forward.x, 0f, transform.forward.z);
            if (flatFwd.sqrMagnitude > 1e-4f) return flatFwd.normalized;
            Vector3 flatRight = new Vector3(transform.right.x, 0f, transform.right.z);
            return flatRight.sqrMagnitude > 1e-4f
                ? Vector3.Cross(flatRight.normalized, Vector3.up)
                : Vector3.forward;
        }

        Vector3 ToSteeringLocal(Vector3 worldTarget)
        {
            // Horizontal heading basis keeps lean, boat roll and wheelie pitch out of steering error.
            Vector3 flatFwd = FlatForward();
            Vector3 flatRight = Vector3.Cross(Vector3.up, flatFwd);
            Vector3 delta = worldTarget - transform.position;
            return new Vector3(Vector3.Dot(delta, flatRight), delta.y, Vector3.Dot(delta, flatFwd));
        }

        bool IsFinalLap(out bool multiLap)
        {
            var rm = RaceManager.Instance;
            multiLap = rm != null && rm.TotalLaps > 1;
            return multiLap && _progress != null && _progress.Lap >= rm.TotalLaps;
        }

        /// <summary>Tank rivals hold the trigger whenever something is lined up in front.</summary>
        bool WantsToShoot()
        {
            if (_car.Vehicle != VehicleType.Tank) return false;
            var gun = GetComponent<TankGun>();
            if (gun == null || !gun.Ready) return false;
            return _power != null && _power.FindTargetAhead(gun.Range) != null;
        }

        PowerUpBox NearestAvailableBox()
        {
            if (BattleManager.Instance == null) return null;
            PowerUpBox best = null;
            float bestDist = float.MaxValue;
            var boxes = BattleManager.Instance.Boxes;
            for (int i = 0; i < boxes.Count; i++)
            {
                var box = boxes[i];
                if (box == null || !box.Available) continue;
                float d = (box.transform.position - transform.position).sqrMagnitude;
                if (d < bestDist) { bestDist = d; best = box; }
            }
            return best;
        }

        RacerProgress NearestEnemy()
        {
            RacerProgress best = null;
            float bestDist = float.MaxValue;
            var fighters = PowerUpUser.ActiveRacers();
            for (int i = 0; i < fighters.Count; i++)
            {
                var f = fighters[i];
                if (f == null || f.Car == _car || IsDead(f)) continue;
                float d = (f.transform.position - transform.position).sqrMagnitude;
                if (d < bestDist) { bestDist = d; best = f; }
            }
            return best;
        }

        static bool IsDead(RacerProgress f)
        {
            var health = f.GetComponent<VehicleHealth>();
            return health != null && health.Dead;
        }

        // -------------------------------------------------------------------------------
        void EnsureTrackCache()
        {
            if (Track == null || Track.Count == 0) return;
            if (_cachedTrack == Track && _cornerRadius != null && _cornerRadius.Length == Track.Count) return;

            _cachedTrack = Track;
            int n = Track.Count;
            if (Track.TotalLength <= 0f) Track.Rebuild();
            _avgSpacing = Track.TotalLength > 0f ? Track.TotalLength / n : 3f;

            _cornerRadius = new float[n];
            _crestCurvature = new float[n];
            _trackSlope = new float[n];
            var rawKappa = new float[n];
            var rawCrest = new float[n];
            var rawSlope = new float[n];
            int span = Mathf.Min(3, Mathf.Max(1, n / 8));

            for (int i = 0; i < n; i++)
            {
                Vector3 p0 = Track.Point(i - span);
                Vector3 p1 = Track.Point(i);
                Vector3 p2 = Track.Point(i + span);
                Vector3 a = p1 - p0; a.y = 0f;
                Vector3 b = p2 - p1; b.y = 0f;
                Vector3 c = p2 - p0; c.y = 0f;
                float aLen = a.magnitude;
                float bLen = b.magnitude;
                float area2 = Mathf.Abs(a.x * b.z - a.z * b.x);
                float denom = aLen * bLen * c.magnitude;
                rawKappa[i] = denom > 0.1f ? (2f * area2) / denom : 0f;

                float d01 = Mathf.Max(0.5f, aLen);
                float d12 = Mathf.Max(0.5f, bLen);
                float slopeIn = (p1.y - p0.y) / d01;
                float slopeOut = (p2.y - p1.y) / d12;
                rawSlope[i] = 0.5f * (slopeIn + slopeOut);
                // Positive vertical convex curvature (-d^2y/ds^2) identifies crests that unload tyres.
                rawCrest[i] = Mathf.Max(0f, (slopeIn - slopeOut) / (0.5f * (d01 + d12)));
            }

            for (int i = 0; i < n; i++)
            {
                int prev = Track.Wrap(i - 1);
                int next = Track.Wrap(i + 1);
                float k = 0.25f * rawKappa[prev] + 0.50f * rawKappa[i] + 0.25f * rawKappa[next];
                _cornerRadius[i] = k > 1e-4f ? Mathf.Clamp(1f / k, 8f, 10000f) : 10000f;
                _trackSlope[i] = 0.25f * rawSlope[prev] + 0.50f * rawSlope[i] + 0.25f * rawSlope[next];
                _crestCurvature[i] = 0.25f * rawCrest[prev] + 0.50f * rawCrest[i] + 0.25f * rawCrest[next];
            }

            _rampAirZone = AIPathPlanner.RampAirZoneFor(Track);
            _rampZones = AIPathPlanner.RampZonesFor(Track);
        }

        /// <summary>
        /// Single source of truth for per-vehicle steering and cornering authority derived from
        /// each vehicle's real physics constants. Shared by model-based steering and v = sqrt(mu g r).
        /// </summary>
        void ComputeVehicleAuthority(
            float speed,
            float surfaceGrip,
            float weatherGrip,
            out float fullSteerYawRate,
            out float maxLateralG,
            out float bikeGripYaw,
            out float bikeGEff)
        {
            float v = Mathf.Max(speed, 2.5f);
            float speedFactor = Mathf.Clamp01(speed / Mathf.Max(1f, _car.TopSpeed));
            float upgradeGrip = _car.UpgradeEffects.Grip > 0f ? _car.UpgradeEffects.Grip : 1f;
            bikeGripYaw = 0f;
            bikeGEff = Gravity;

            switch (_car.Vehicle)
            {
                case VehicleType.Bike:
                {
                    float gEff = Gravity + _car.DownForce * (0.55f + 0.85f * speedFactor);
                    float bikeSurf = surfaceGrip * weatherGrip * upgradeGrip * (_car.SlipperyTimer > 0f ? 0.48f : 1f);
                    float loosePenalty = 1f + Mathf.Max(0f, _car.Surface.Drag - 1f) * 0.65f;
                    float muSurface = Mathf.Max(0.22f, (1.20f * bikeSurf) / loosePenalty);
                    float maxLeanRad = Mathf.Min(56f * Mathf.Deg2Rad, Mathf.Atan(muSurface) * 0.98f);
                    float tanMaxLean = Mathf.Tan(maxLeanRad);

                    bikeGEff = gEff;
                    bikeGripYaw = (gEff * tanMaxLean) / Mathf.Max(v, 5f);

                    float askYawFull = (_car.TurnSpeed * Mathf.Deg2Rad) * (1f - 0.32f * speedFactor);
                    float lowYawFull = (_car.TurnSpeed * Mathf.Deg2Rad) * Mathf.Clamp01(Mathf.Max(speed, 1.5f) / 3.5f);
                    float highBlend = Mathf.InverseLerp(5f, 8f, speed);
                    fullSteerYawRate = Mathf.Max(0.35f, Mathf.Lerp(lowYawFull, askYawFull, highBlend));

                    // Roll-in lag (0.35..0.60 s) + drive friction circle leaves ~62% of peak lean-G sustainable cleanly.
                    maxLateralG = Mathf.Clamp((gEff * tanMaxLean / Gravity) * 0.62f, 0.25f, 2.00f);
                    return;
                }

                case VehicleType.Boat:
                case VehicleType.Speedboat:
                {
                    bool isSpeedboat = _car.Vehicle == VehicleType.Speedboat;
                    float flowRef = isSpeedboat ? 9.5f : 7.5f;
                    float flowAuth = Mathf.Clamp01(Mathf.Max(speed / flowRef, 0.38f));
                    float turnDeg = _car.TurnSpeed * (1f - 0.24f * speedFactor);
                    fullSteerYawRate = Mathf.Max(0.35f, turnDeg * flowAuth * Mathf.Deg2Rad);

                    float keel = isSpeedboat ? 4.8f : 3.8f;
                    float aKeel = keel * 0.78f * (v * 0.24f) * weatherGrip * upgradeGrip;
                    float aRudder = fullSteerYawRate * v * 0.65f;
                    float boatCapG = isSpeedboat ? 1.15f : 0.90f;
                    maxLateralG = Mathf.Clamp(Mathf.Min(aKeel, aRudder) / Gravity, 0.40f, boatCapG);
                    return;
                }

                case VehicleType.Plane:
                {
                    float maxBankRad = 62f * Mathf.Deg2Rad;
                    fullSteerYawRate = Mathf.Max(0.25f, (Gravity * Mathf.Tan(maxBankRad)) / Mathf.Max(v, 10f));
                    maxLateralG = Mathf.Clamp(Mathf.Tan(55f * Mathf.Deg2Rad) * weatherGrip, 0.70f, 1.45f);
                    return;
                }

                case VehicleType.Tank:
                {
                    float auth = Mathf.Clamp01(0.45f + speed / 6f);
                    fullSteerYawRate = Mathf.Max(0.35f, _car.TurnSpeed * (1f - 0.28f * speedFactor) * auth * Mathf.Deg2Rad);
                    float aTurn = fullSteerYawRate * v * 0.85f;
                    float aSurf = surfaceGrip * weatherGrip * upgradeGrip * 1.25f * Gravity;
                    maxLateralG = Mathf.Clamp(Mathf.Min(aTurn, aSurf) / Gravity, 0.35f, 1.25f);
                    return;
                }

                default: // Car
                {
                    if (_car.LandAirboat)
                    {
                        // A fan steers the hull even at low speed. Budget room for the
                        // sideways slide while the rudder and hull catch up to the turn.
                        float authority = Mathf.Clamp01(speed * .16f + .35f);
                        fullSteerYawRate = _car.TurnSpeed * Mathf.Deg2Rad * authority * (1f - .22f * speedFactor);
                        maxLateralG = Mathf.Clamp(Mathf.Lerp(.95f,1.32f,_car.WaterContact) * upgradeGrip, .4f,1.45f);
                        return;
                    }
                    if (PhysicsSettings.UseTyreModel)
                    {
                        float gEff = Gravity + _car.DownForce * (0.55f + 0.85f * speedFactor);
                        float loadRatio = Mathf.Clamp(gEff / 18.61f, 0.20f, 3.50f);
                        float loadSens = Mathf.Pow(loadRatio, -_car.TyreLoadSensitivity);
                        float effMu = surfaceGrip * weatherGrip * upgradeGrip * _car.TyreGripScale * loadSens
                                    * (_car.SlipperyTimer > 0f ? 0.35f : 1f);
                        float lowGripT = LowGripFactor(surfaceGrip, weatherGrip);
                        float latFraction = Mathf.Lerp(0.78f, 0.90f, lowGripT);
                        float aLat = effMu * gEff * latFraction;
                        maxLateralG = Mathf.Clamp(aLat / Gravity, 0.25f, 2.35f);

                        float maxSteerRad = _car.TyreMaxSteerDeg * Mathf.Deg2Rad;
                        float falloff = Mathf.Max(1f, _car.TyreSteerFalloff);
                        float sr = speed / falloff;
                        float fullDelta = maxSteerRad / (1f + sr * sr);
                        float yawKin = (v * Mathf.Tan(fullDelta)) / 2.64f;
                        float yawGrip = aLat / v;
                        fullSteerYawRate = Mathf.Max(0.32f, Mathf.Min(yawKin * 0.78f, yawGrip * 1.35f));
                    }
                    else
                    {
                        float auth = Mathf.Clamp01(Mathf.Max(speed, 1.5f) / 5f);
                        fullSteerYawRate = Mathf.Max(0.35f, _car.TurnSpeed * (1f - 0.28f * speedFactor) * auth * Mathf.Deg2Rad);
                        maxLateralG = Mathf.Clamp(CarLateralLimitG * surfaceGrip * weatherGrip * upgradeGrip, 0.25f, 2.20f);
                    }
                    return;
                }
            }
        }

        static float LowGripFactor(float surfaceGrip, float weatherGrip)
        {
            return Mathf.Clamp01((0.60f - surfaceGrip * weatherGrip) / 0.25f);
        }

        float ComputeNonLockupBrakeThrottle(float fwdSpeed, float surfaceGrip, float weatherGrip, float steer)
        {
            float speedFactor = Mathf.Clamp01(fwdSpeed / Mathf.Max(1f, _car.TopSpeed));
            float upgradeGrip = _car.UpgradeEffects.Grip > 0f ? _car.UpgradeEffects.Grip : 1f;
            float gEff = Gravity + _car.DownForce * (0.55f + 0.85f * speedFactor);
            float loadRatio = Mathf.Clamp(gEff / 18.61f, 0.20f, 3.50f);
            float loadSens = Mathf.Pow(loadRatio, -_car.TyreLoadSensitivity);
            float effMu = surfaceGrip * weatherGrip * upgradeGrip * _car.TyreGripScale * loadSens
                        * (_car.SlipperyTimer > 0f ? 0.35f : 1f);

            // Front brake share is 30% per wheel (60% front axle); peak longitudinal slip occurs at
            // 0.30 * BrakePower * (-throttle) = 0.25 * effMu * TyreLongGripRatio * gEff.
            float peakThrottle = (0.833f * effMu * _car.TyreLongGripRatio * gEff) / Mathf.Max(1f, _car.BrakePower);
            float turnLoad = Mathf.Max(Mathf.Abs(steer), Mathf.Clamp01(Mathf.Abs(_car.SlipFrontDeg) / 9f));
            float reserve = Mathf.Lerp(0.78f, 0.45f, Mathf.Clamp01(turnLoad));
            return Mathf.Clamp(peakThrottle * reserve, 0.12f, 1.0f);
        }

        float EaseFrontUndersteerOnLowGrip(float steer, float fwdSpeed, float actualYaw, float lowGripT)
        {
            float slipFrontDeg = _car.SlipFrontDeg;
            // Understeer produces SlipFrontDeg with the opposite sign of steer;
            // countersteering has matching sign and must never be restricted.
            if (steer * slipFrontDeg >= 0f) return steer;

            float absFrontSlip = Mathf.Abs(slipFrontDeg);
            float peakDeg = Mathf.Lerp(_car.TyrePeakSlipAsphaltDeg, _car.TyrePeakSlipLooseDeg, 0.4f);
            float startEaseDeg = peakDeg - 1.5f;
            if (absFrontSlip <= startEaseDeg) return steer;

            float maxSteerRad = _car.TyreMaxSteerDeg * Mathf.Deg2Rad;
            float falloff = Mathf.Max(1f, _car.TyreSteerFalloff);
            float sr = fwdSpeed / falloff;
            float turnCapRad = Mathf.Max(0.05f, maxSteerRad / (1f + sr * sr));

            float frontVelAngle = Mathf.Atan2(_car.LateralSpeed + actualYaw * 1.30f, Mathf.Max(fwdSpeed, 2f));
            float turnSign = Mathf.Sign(steer);
            float targetSlipRad = (peakDeg - 0.6f) * Mathf.Deg2Rad;
            float optDelta = frontVelAngle + turnSign * targetSlipRad;
            float rawOptSteer = optDelta / turnCapRad;
            float optSteer = turnSign > 0f
                ? Mathf.Clamp(rawOptSteer, 0f, 1f)
                : Mathf.Clamp(rawOptSteer, -1f, 0f);

            // Never add more steering lock while the front tyres are already past peak slip.
            if (absFrontSlip > peakDeg && _car.GripUseFront > 0.88f && turnSign * _prevSteerCmd > 0f)
            {
                float prevCap = Mathf.Abs(_prevSteerCmd);
                if (Mathf.Abs(steer) > prevCap)
                    steer = turnSign * prevCap;
            }

            if ((steer - optSteer) * turnSign > 0f)
            {
                float overT = Mathf.Clamp01((absFrontSlip - startEaseDeg) / 3.0f);
                if (_car.GripUseFront > 0.90f) overT = Mathf.Max(overT, 0.85f);
                steer = Mathf.Lerp(steer, optSteer, overT * lowGripT);
            }

            return Mathf.Clamp(steer, -1f, 1f);
        }

        float ComputeModelSteer(
            float wantedYaw,
            float actualYaw,
            float fwdSpeed,
            float fullSteerYawRate,
            float bikeGripYaw,
            float bikeGEff,
            float lowGripT)
        {
            if (_car.Vehicle == VehicleType.Plane)
            {
                float planeYawCmd = wantedYaw + (wantedYaw - actualYaw) * PlaneYawRateTd;
                float wantedBankDeg = Mathf.Clamp(
                    Mathf.Atan(planeYawCmd * Mathf.Max(fwdSpeed, 10f) / Gravity) * Mathf.Rad2Deg,
                    -58f, 58f);
                float predBankDeg = Mathf.Clamp(_car.LeanDeg + _leanRateEst * PlaneBankLeadSec, -62f, 62f);
                float bankCmd = wantedBankDeg + (wantedBankDeg - predBankDeg) * PlaneBankFeedbackGain;
                return Mathf.Clamp(bankCmd / 62f, -1f, 1f);
            }

            if (_car.Vehicle == VehicleType.Bike && fwdSpeed > 5.5f)
            {
                // Clamp commanded yaw to what current grip & lean can physically achieve,
                // add yaw-rate damping AND lean-state/rate lead so the bike rolls out before the line.
                float targetYaw = Mathf.Clamp(wantedYaw, -bikeGripYaw * 1.08f, bikeGripYaw * 1.08f);
                float predLeanDeg = Mathf.Clamp(_car.LeanDeg + _leanRateEst * BikeLeanLeadSec, -52f, 52f);
                float predLeanYaw = (bikeGEff * Mathf.Tan(predLeanDeg * Mathf.Deg2Rad)) / Mathf.Max(fwdSpeed, 5f);
                float yawCmd = targetYaw
                             + (targetYaw - actualYaw) * BikeYawRateTd
                             + (targetYaw - predLeanYaw) * BikeLeanFeedbackGain;
                return Mathf.Clamp(yawCmd / Mathf.Max(0.30f, fullSteerYawRate), -1f, 1f);
            }

            float td = YawRateTdFor(_car.Vehicle);
            if (_car.Vehicle == VehicleType.Car && lowGripT > 0f)
                td = Mathf.Lerp(td, IceCarYawRateTd, lowGripT);
            float cmdYaw = wantedYaw + (wantedYaw - actualYaw) * td;
            return Mathf.Clamp(cmdYaw / Mathf.Max(0.25f, fullSteerYawRate), -1f, 1f);
        }

        float ComputeLookAheadDistance(float fwdSpeed, float cornerT, bool urgentDodge, float lowGripT)
        {
            float lookTime;
            float minLook;
            switch (_car.Vehicle)
            {
                case VehicleType.Bike:
                    lookTime = BikeLookAheadSec;
                    minLook = 6.5f;
                    break;
                case VehicleType.Boat:
                case VehicleType.Speedboat:
                    lookTime = BoatLookAheadSec;
                    minLook = 7.5f;
                    break;
                case VehicleType.Plane:
                    lookTime = PlaneLookAheadSec;
                    minLook = 14.0f;
                    break;
                case VehicleType.Tank:
                    lookTime = TankLookAheadSec;
                    minLook = 5.5f;
                    break;
                default:
                    lookTime = _car.LandAirboat ? .86f : Mathf.Lerp(CarLookAheadSec, IceCarLookAheadSec, lowGripT);
                    minLook = 4.5f;
                    break;
            }

            float cornerScale = Mathf.Lerp(CornerLookAheadScale, 1f, cornerT);
            float dist = Mathf.Max(minLook, fwdSpeed * lookTime * cornerScale);
            if (urgentDodge) dist = Mathf.Max(minLook, dist * 0.78f);
            return dist;
        }

        float YawRateTdFor(VehicleType vehicle)
        {
            switch (vehicle)
            {
                case VehicleType.Bike: return BikeYawRateTd;
                case VehicleType.Boat:
                case VehicleType.Speedboat: return BoatYawRateTd;
                case VehicleType.Plane: return PlaneYawRateTd;
                case VehicleType.Tank: return TankYawRateTd;
                default: return CarYawRateTd;
            }
        }

        float LaneChangeSpeedFor(VehicleType vehicle)
        {
            switch (vehicle)
            {
                case VehicleType.Bike: return BikeLaneChangeSpeed;
                case VehicleType.Boat:
                case VehicleType.Speedboat: return BoatLaneChangeSpeed;
                case VehicleType.Plane: return PlaneLaneChangeSpeed;
                case VehicleType.Tank: return TankLaneChangeSpeed;
                default: return CarLaneChangeSpeed;
            }
        }

        float SideMarginExtraForPersonality()
        {
            if (_hasProfile)
                return Mathf.Lerp(0.65f, 0.05f, _profile.Aggression);

            switch (Personality)
            {
                case AIPersonality.Aggressive: return 0.05f;
                case AIPersonality.Speedy: return 0.25f;
                case AIPersonality.Defensive: return 0.65f;
                default: return 0.50f;
            }
        }

        float PersonalityGripMargin()
        {
            // Margin of 8 to 15% below the vehicle's real lateral authority by personality.
            if (_hasProfile)
                return Mathf.Lerp(0.92f, 0.85f, _profile.CornerMargin);

            switch (Personality)
            {
                case AIPersonality.Speedy: return 0.92f;      // 8% margin
                case AIPersonality.Aggressive: return 0.91f;  // 9% margin
                case AIPersonality.Defensive: return 0.88f;   // 12% margin
                default: return 0.85f;                        // 15% margin
            }
        }

        float ComputeTargetSpeed(
            float surfaceGrip,
            float weatherGrip,
            bool isFinalLap,
            bool multiLap,
            float lateralPos,
            float vLatRoad,
            out float minRadiusAhead,
            out float aBrake)
        {
            // Evaluate authority at corner-apex reference speed so straight-line or boost downforce
            // does not overestimate tyre grip inside upcoming corners.
            bool usesSurface = _car.Vehicle != VehicleType.Plane && !_car.Vehicle.IsWater();
            float lowGripT = usesSurface ? LowGripFactor(surfaceGrip, weatherGrip) : 0f;
            float authTopFrac = Mathf.Lerp(0.68f, 0.80f, lowGripT);
            float authCurFrac = Mathf.Lerp(0.75f, 0.85f, lowGripT);
            float authSpeed = usesSurface
                ? Mathf.Min(_car.TopSpeed * authTopFrac, Mathf.Max(14f, _car.ForwardSpeed * authCurFrac))
                : Mathf.Max(_car.ForwardSpeed, _car.TopSpeed * 0.60f);
            float unusedYaw;
            float baseLatG;
            float unusedBikeYaw;
            float unusedBikeG;
            ComputeVehicleAuthority(
                authSpeed, surfaceGrip, weatherGrip,
                out unusedYaw, out baseLatG, out unusedBikeYaw, out unusedBikeG);

            float mu = baseLatG * PersonalityGripMargin();
            if (_car.IsOffRoad) mu *= 0.85f;
            mu = Mathf.Max(0.18f, mu);

            // Reserve lateral grip when already drifting outward with limited room to the edge line
            // (full protection on ice; on high-grip tracks only when genuinely sliding deep outside).
            float driftReserveG = 0f;
            if (usesSurface && _car.IsGrounded && _car.ForwardSpeed > 6f)
            {
                float ownHalfW = AIPathPlanner.HalfWidthFor(_car.Vehicle);
                float edgeCenter = Mathf.Max(1.0f, Track.Width * 0.5f - ownHalfW);
                float outSide = Mathf.Abs(vLatRoad) > 0.25f
                    ? Mathf.Sign(vLatRoad)
                    : (lateralPos >= 0f ? 1f : -1f);
                float vOut = Mathf.Max(0f, vLatRoad * outSide);
                float latOnSide = lateralPos * outSide;
                float roomLeft = Mathf.Max(0.45f, edgeCenter - latOnSide);
                float edgeUsed = Mathf.Clamp01(latOnSide / edgeCenter);

                float aMax = mu * Gravity;
                float aReserve = 0f;
                float minVOut = Mathf.Lerp(1.10f, 0.35f, lowGripT);
                float roomThresh = edgeCenter * Mathf.Lerp(0.42f, 0.68f, lowGripT);

                if (vOut > minVOut && roomLeft < roomThresh)
                {
                    float lagSec = Mathf.Lerp(0.14f, 0.35f, lowGripT);
                    float effRoom = Mathf.Max(0.45f, roomLeft - vOut * lagSec);
                    float aArrest = (vOut * vOut) / (2f * effRoom);
                    float roomTight = Mathf.Clamp01(1f - roomLeft / roomThresh);
                    float aDamp = vOut * Mathf.Lerp(0.35f, 0.85f, lowGripT) * roomTight;
                    aReserve += aArrest + aDamp;
                }

                float edgeTrig = Mathf.Lerp(0.80f, 0.62f, lowGripT);
                if (edgeUsed > edgeTrig)
                {
                    Vector3 wpRight = Track.Right(_waypoint);
                    float bendTurn = Vector3.Dot(Track.Forward(_waypoint + 6), wpRight);
                    if (bendTurn * outSide < -0.04f)
                    {
                        float outT = Mathf.InverseLerp(edgeTrig, 0.98f, edgeUsed);
                        aReserve += aMax * Mathf.Lerp(0.14f, 0.28f, lowGripT) * outT;
                    }
                }

                if (aReserve > 0f)
                    driftReserveG = Mathf.Min(aReserve, aMax * 0.52f) / Gravity;
            }

            float brakeMargin = _hasProfile
                ? BrakeDecelMargin * Mathf.Lerp(1.05f, 0.80f, _profile.CornerMargin)
                : BrakeDecelMargin;

            if (_car.Vehicle == VehicleType.Plane)
                aBrake = 8f;
            else if (_car.Vehicle.IsWater())
                aBrake = Mathf.Max(4f, _car.BrakePower * 0.50f);
            else
            {
                aBrake = Mathf.Min(_car.BrakePower * 0.72f, mu * Gravity * brakeMargin);
                if (lowGripT > 0f && _car.Vehicle == VehicleType.Car && PhysicsSettings.UseTyreModel)
                    aBrake *= Mathf.Lerp(1f, IceBrakePlanScale, lowGripT);
            }
            aBrake = Mathf.Max(3f, aBrake);

            float latePace = 1f;
            if (_hasProfile && _profile.BoostLate > 0.55f && multiLap)
                latePace = isFinalLap
                    ? 1f + 0.045f * _profile.BoostLate
                    : 1f - 0.025f * _profile.BoostLate;

            float topScale = _car.UpgradeEffects.TopSpeed > 0f ? _car.UpgradeEffects.TopSpeed : 1f;
            float desired = _car.TopSpeed * topScale * SpeedScale * _rubberBand * latePace;
            minRadiusAhead = 10000f;

            int n = _cornerRadius != null ? _cornerRadius.Length : 0;
            if (n == 0) return desired;

            // Look ahead 3.5 s of travel (4.2 s on ice) and integrate braking energy across slopes,
            // crests and jump ramps so rivals brake softly BEFORE crests/ramps/corners.
            float topRef = Mathf.Max(_car.ForwardSpeed, _car.TopSpeed * SpeedScale);
            float lookSec = Mathf.Lerp(CornerSpeedLookAheadSec, IceCornerSpeedLookAheadSec, lowGripT);
            float lookAheadHorizDist = Mathf.Max(85f, topRef * lookSec);
            int maxSteps = Mathf.Min(Mathf.CeilToInt(lookAheadHorizDist / Mathf.Max(0.5f, _avgSpacing)), Mathf.Max(4, n / 2));
            int nearWindow = Mathf.Min(12, maxSteps);

            float vCur = Mathf.Max(8f, _car.ForwardSpeed);
            float brakeEnergy = 0f;
            bool hasRampZones = _rampAirZone != null && _rampAirZone.Length == n;

            for (int step = 0; step <= maxSteps; step++)
            {
                int idx = Track.Wrap(_waypoint + step);
                float radius = _cornerRadius[idx];
                if (step <= nearWindow && radius < minRadiusAhead)
                    minRadiusAhead = radius;

                float crestUnload = 0f;
                if (usesSurface)
                {
                    float vCheck = Mathf.Min(desired, Mathf.Max(vCur, 14f));
                    crestUnload = Mathf.Clamp01((vCheck * vCheck * _crestCurvature[idx]) / (Gravity * 1.10f));
                    if (hasRampZones && _rampAirZone[idx] > crestUnload)
                        crestUnload = _rampAirZone[idx];
                }

                float muDrift = mu;
                if (driftReserveG > 0f)
                {
                    float stepDist = step * _avgSpacing;
                    if (stepDist < 48f)
                        muDrift = Mathf.Max(mu * 0.45f, mu - driftReserveG * (1f - stepDist / 48f));
                }

                float muHere = muDrift * Mathf.Clamp(1f - 0.65f * crestUnload, 0.30f, 1.0f);
                float vCorner = Mathf.Sqrt(muHere * Gravity * radius);
                float vAllowed = Mathf.Sqrt(vCorner * vCorner + brakeEnergy);
                if (vAllowed < desired) desired = vAllowed;

                float stepBrake = aBrake;
                if (usesSurface)
                {
                    float slopeBrake = aBrake + Gravity * _trackSlope[idx] * 0.85f;
                    stepBrake = Mathf.Max(2.2f, slopeBrake) * Mathf.Clamp01(1f - 0.90f * crestUnload);
                }
                brakeEnergy += 2f * stepBrake * _avgSpacing;
            }

            // Limit launch speed before any jump ramp whose ballistic landing would overshoot a curve.
            if (usesSurface && _rampZones != null && _rampZones.Length > 0)
            {
                for (int r = 0; r < _rampZones.Length; r++)
                {
                    RampZone rz = _rampZones[r];
                    if (rz.SafeLandingSpeed >= desired) continue;
                    int stepsToRamp = (rz.WaypointIndex - _waypoint + n) % n;
                    if (stepsToRamp > maxSteps) continue;
                    float distToRamp = stepsToRamp * _avgSpacing;
                    if (distToRamp < 14f && Mathf.Abs(lateralPos) > rz.HalfWidth + 2.6f) continue;

                    float brakeDist = Mathf.Max(0f, distToRamp - 3.5f);
                    float vRampAllowed = Mathf.Sqrt(rz.SafeLandingSpeed * rz.SafeLandingSpeed + 2f * aBrake * brakeDist);
                    if (vRampAllowed < desired) desired = vRampAllowed;
                }
            }

            return Mathf.Max(5f, desired);
        }

        Vector3 SampleTrackOffset(float distanceMetres, float lateral)
        {
            float steps = distanceMetres / Mathf.Max(0.5f, _avgSpacing);
            int lo = Mathf.FloorToInt(steps);
            float frac = steps - lo;
            Vector3 pA = Track.PointOffset(_waypoint + lo, lateral);
            Vector3 pB = Track.PointOffset(_waypoint + lo + 1, lateral);
            return Vector3.Lerp(pA, pB, frac);
        }

        void UpdateBias(float dt)
        {
            // Wander gently across the middle of the road so the pack does not drive in single file.
            _biasTimer -= dt;
            if (_biasTimer <= 0f)
            {
                _biasTimer = Random.Range(2.5f, 6f);
                float safeHalf = AIPathPlanner.SafeHalfWidthFor(Track, _car.Vehicle);
                float range = Mathf.Min(Track.Width * 0.16f, safeHalf * 0.50f);
                _lateralBias = Random.Range(-range, range);
            }
        }

        void UpdateRubberBand(float dt)
        {
            _rubberTimer -= dt;
            if (_rubberTimer > 0f || _playerTransform == null || RaceManager.Instance == null) return;
            _rubberTimer = 1f;
            if (RaceManager.Instance.Mode == RaceMode.Boss) { _rubberBand = 1f; return; }

            var player = RaceManager.Instance.PlayerProgress;
            if (player == null || _progress == null) { _rubberBand = 1f; return; }

            // Mild catch-up so the pack stays close without feeling scripted.
            float delta = player.SortKey - _progress.SortKey;
            if (delta > 220f) _rubberBand = 1.09f;
            else if (delta < -220f) _rubberBand = 0.94f;
            else _rubberBand = 1f;
        }

        void UpdateMistakes(float dt, float lowGripT)
        {
            if (_mistakeTimer > 0f)
            {
                _mistakeTimer -= dt;
                if (_mistakeTimer <= 0f) _mistakeWideOffset = 0f;
                return;
            }

            // Small character mistakes: drifting slightly wide off the ideal line (bounded well
            // inside the road / <= 0.6 m over the edge line, and <= 0.5 s duration on ice).
            float rate = _hasProfile ? MistakeChance * 0.35f : MistakeChance * 0.28f;
            if (Random.value < rate * dt)
            {
                float rawDuration = Random.Range(0.75f, 1.35f);
                _mistakeTimer = lowGripT > 0f
                    ? Mathf.Lerp(rawDuration, Mathf.Min(rawDuration, IceMaxMistakeSec), lowGripT)
                    : rawDuration;
                float turnDot = Track != null
                    ? Vector3.Dot(Track.Forward(_waypoint + 5), Track.Right(_waypoint))
                    : 0f;
                float wideSide = Mathf.Abs(turnDot) > 0.08f
                    ? -Mathf.Sign(turnDot)
                    : (Random.value > 0.5f ? 1f : -1f);
                float safeHalf = Track != null ? AIPathPlanner.SafeHalfWidthFor(Track, _car.Vehicle) : 4.5f;
                float mag = _hasProfile
                    ? Mathf.Min(1.55f, safeHalf * 0.36f)
                    : Mathf.Min(1.45f, safeHalf * Mathf.Lerp(0.22f, 0.34f, Mathf.Clamp01(MistakeChance * 3f)));
                _mistakeWideOffset = wideSide * mag;
            }
        }

        // ---- Nose-against-wall quick reverse recovery (AI-driven vehicles only) ----------
        bool StepWallNoseReverse(
            float dt,
            float lateralPos,
            Vector3 wpRight,
            float safeHalf,
            float lowGripT,
            out float throttle,
            out float steer)
        {
            throttle = 0f;
            steer = 0f;

            Vector3 roadFwd = Track.Forward(_waypoint);
            roadFwd.y = 0f;
            if (roadFwd.sqrMagnitude > 1e-4f) roadFwd.Normalize();
            else roadFwd = Vector3.forward;

            Vector3 flatFwd = FlatForward();
            float headingErrDeg = Vector3.SignedAngle(roadFwd, flatFwd, Vector3.up);
            float absHeadingDeg = Mathf.Abs(headingErrDeg);

            if (!_wallRevActive)
            {
                if (_wallRevCooldown > 0f)
                {
                    _wallNoseTimer = 0f;
                    return false;
                }

                float horizSpeed = _car.Body != null
                    ? new Vector3(_car.Body.linearVelocity.x, 0f, _car.Body.linearVelocity.z).magnitude
                    : Mathf.Abs(_car.ForwardSpeed);
                bool slow = Mathf.Abs(_car.ForwardSpeed) < WallReverseSpeedThreshold && horizSpeed < 2.2f;
                bool angled = absHeadingDeg > WallReverseHeadingTriggerDeg;

                bool nearWall = false;
                float wallSide = lateralPos >= 0f ? 1f : -1f;
                if (slow && angled)
                {
                    float wallOffset = Track.Width * 0.5f + 2.0f;
                    float ownHalfL = AIPathPlanner.HalfLengthFor(_car.Vehicle);
                    float ownHalfW = AIPathPlanner.HalfWidthFor(_car.Vehicle);
                    float sinH = Mathf.Abs(Vector3.Dot(flatFwd, wpRight));
                    float cosH = Mathf.Abs(Vector3.Dot(flatFwd, roadFwd));
                    float latExtent = ownHalfL * sinH + ownHalfW * cosH;
                    float distToWall = wallOffset - (Mathf.Abs(lateralPos) + latExtent);

                    if (distToWall <= WallReverseProximityM)
                    {
                        nearWall = true;
                        wallSide = lateralPos >= 0f ? 1f : -1f;
                    }
                    else
                    {
                        Vector3 noseOrigin = transform.position + Vector3.up * 0.8f + flatFwd * (ownHalfL - 0.15f);
                        if (Probe(noseOrigin, flatFwd, WallReverseProximityM + 0.15f, true) > 0f)
                        {
                            nearWall = true;
                            wallSide = headingErrDeg >= 0f ? 1f : -1f;
                        }
                    }
                }

                if (nearWall)
                {
                    _wallNoseTimer += dt;
                    if (_wallNoseTimer >= WallReverseTriggerSec)
                    {
                        _wallRevActive = true;
                        _wallRevWallSide = wallSide;
                        _wallRevTimer = 0f;
                        _wallRevStartPos = transform.position;
                        _stuckAttempts = 0;
                        _wallNoseTimer = 0f;
                        _stuckTimer = 0f;
                        _reverseTimer = 0f;
                    }
                }
                else
                {
                    _wallNoseTimer = Mathf.Max(0f, _wallNoseTimer - dt * 2f);
                }

                if (!_wallRevActive) return false;
            }

            _wallRevTimer += dt;
            Vector3 revDelta = transform.position - _wallRevStartPos;
            revDelta.y = 0f;
            float revDist = revDelta.magnitude;

            if (absHeadingDeg < WallReverseHeadingExitDeg || revDist >= WallReverseMaxDistM || _wallRevTimer >= 2.2f)
            {
                _wallRevActive = false;
                _wallRevTimer = 0f;
                _wallNoseTimer = 0f;
                _wallRevCooldown = 0.55f;
                _wallDriveOffTimer = 0.40f;
                _wallDriveOffSide = _wallRevWallSide;
                _stuckTimer = 0f;
                _reverseTimer = 0f;

                float returnLat = Mathf.Clamp(-_wallRevWallSide * Mathf.Min(safeHalf * 0.35f, 2.5f), -safeHalf, safeHalf);
                _plannedLateral = returnLat;
                _planner.SnapLateral(returnLat);
                return false;
            }

            // Reverse with steering set so the nose swings back toward roadFwd (identical sign in Classic & Tyre).
            throttle = -Mathf.Lerp(1.0f, 0.68f, lowGripT);
            // Unload the nose before steering. Full lock at rest can keep the
            // front tyres sliding sideways against the rail on loose ground.
            steer = _car.Vehicle == VehicleType.Car && revDist < 0.85f
                ? 0f : (headingErrDeg >= 0f ? 1f : -1f);
            if (_wallRevTimer > .55f && revDist < 1f)
                HelpBackOut(lateralPos, wpRight);
            return true;
        }

        // ---- Tank wall-rubbing brake-and-pivot recovery ----------------------------------
        void OnCollisionEnter(Collision collision)
        {
            RecordWallCollision(collision);
        }

        void OnCollisionStay(Collision collision)
        {
            RecordWallCollision(collision);
        }

        void RecordWallCollision(Collision collision)
        {
            if (_car == null || _car.Vehicle != VehicleType.Tank || collision == null || collision.contactCount <= 0)
                return;
            if (collision.rigidbody != null) return; // static walls/scenery only

            ContactPoint cp = collision.GetContact(0);
            if (Mathf.Abs(cp.normal.y) > 0.50f) return; // ignore road/ramps

            Vector3 flatRight = Vector3.Cross(Vector3.up, FlatForward());
            float side = Vector3.Dot(cp.point - transform.position, flatRight);
            _wallContactTimer = 0.18f;
            _wallContactSide = side >= 0f ? 1f : -1f;
        }

        bool DetectTankWallTouch(float lateralPos, out float wallSide)
        {
            wallSide = 0f;
            if (_wallContactTimer > 0f)
            {
                // Nose contacts can land on either hull corner. Use the road frame at the edge.
                wallSide = Mathf.Abs(lateralPos) > Track.Width * 0.35f
                    ? Mathf.Sign(lateralPos) : _wallContactSide;
                return true;
            }

            // Geometric + short-ray check so edit-mode Physics.Simulate audits detect wall rubbing
            // identically to Play Mode OnCollisionStay.
            float roadHalfW = Track.Width * 0.5f;
            if (Mathf.Abs(lateralPos) >= roadHalfW - 0.35f)
            {
                wallSide = lateralPos >= 0f ? 1f : -1f;
                return true;
            }

            Vector3 origin = transform.position + Vector3.up * 1.0f;
            Vector3 flatFwd = FlatForward();
            Vector3 flatRight = Vector3.Cross(Vector3.up, flatFwd);
            float rightHit = Probe(origin, flatRight * 0.72f + flatFwd * 0.69f, 2.75f, true);
            float leftHit = Probe(origin, -flatRight * 0.72f + flatFwd * 0.69f, 2.75f, true);
            if (rightHit > 0.05f || leftHit > 0.05f)
            {
                wallSide = rightHit >= leftHit ? 1f : -1f;
                return true;
            }

            return false;
        }

        bool StepTankWallPivot(float dt, float lateralPos, float safeHalf, out float throttle, out float steer)
        {
            throttle = 0f;
            steer = 0f;

            Vector3 roadFwd = Track.Forward(_waypoint);
            roadFwd.y = 0f;
            if (roadFwd.sqrMagnitude > 1e-4f) roadFwd.Normalize();
            else roadFwd = Vector3.forward;

            Vector3 flatFwd = FlatForward();
            float headingErrDeg = Vector3.SignedAngle(roadFwd, flatFwd, Vector3.up);

            if (!_tankPivotActive)
            {
                float wallSide = 0f;
                bool touching = _tankPivotCooldown <= 0f && DetectTankWallTouch(lateralPos, out wallSide);
                bool angledIntoWall = touching
                    && Mathf.Abs(headingErrDeg) > TankWallRubHeadingDeg
                    && (wallSide * headingErrDeg > 6f || Mathf.Abs(headingErrDeg) > 110f);

                if (angledIntoWall)
                {
                    _tankWallRubTimer += dt;
                    if (_tankWallRubTimer >= TankWallRubTriggerSec)
                    {
                        _tankPivotActive = true;
                        _tankPivotWallSide = wallSide;
                        _tankPivotTimer = 0f;
                        _tankWallRubTimer = 0f;
                    }
                }
                else
                {
                    _tankWallRubTimer = Mathf.Max(0f, _tankWallRubTimer - dt * 2f);
                }

                if (!_tankPivotActive) return false;
            }

            _tankPivotTimer += dt;

            // Aim back along the road angled slightly inward so the tank pulls cleanly off the wall.
            Vector3 targetDir = Quaternion.AngleAxis(-_tankPivotWallSide * TankPivotInwardDeg, Vector3.up) * roadFwd;
            float pivotErrDeg = Vector3.SignedAngle(flatFwd, targetDir, Vector3.up);

            // A hull pressed nose-first against a wall has no clearance to rotate.
            // Back off while the tracks rotate the hull independently of travel direction.
            float fwd = _car.ForwardSpeed;
            bool pinned = _tankPivotWallSide * headingErrDeg > 30f && Mathf.Abs(lateralPos) > safeHalf - 2.0f;
            if (pinned && _tankPivotTimer < 1.25f)
                throttle = fwd > -4f ? -1f : 0f;
            // Once nearly parallel, keep rolling so the rear corner slides along
            // the rail instead of braking the hull against it.
            else if (Mathf.Abs(headingErrDeg) < 24f)
                throttle = Mathf.Clamp((4f - fwd) * 0.25f, -1f, 0.6f);
            else if (fwd > 1.2f)
                throttle = -1.0f;
            else if (fwd < -0.3f)
                throttle = 0.25f;
            else
                throttle = 0f;

            steer = Mathf.Clamp(pivotErrDeg / 22f, -1f, 1f);

            bool aligned = _tankPivotTimer >= 0.20f && Mathf.Abs(pivotErrDeg) < 7f;
            if (aligned || _tankPivotTimer >= 2.35f)
            {
                if (aligned) TankTurnsCompleted++;
                else TankTurnsTimedOut++;
                _tankPivotActive = false;
                _tankPivotTimer = 0f;
                _tankWallRubTimer = 0f;
                _tankPivotCooldown = 0.45f;
                float returnLat = Mathf.Clamp(lateralPos - _tankPivotWallSide * 3.0f, -safeHalf, safeHalf);
                _plannedLateral = returnLat;
                _planner.SnapLateral(returnLat);
                return false;
            }

            return true;
        }

        float ApplyChaseLateral(float preferredLateral, float safeHalf)
        {
            if (_playerTransform == null || Aggression < 0.4f) return preferredLateral;

            Vector3 toPlayer = _playerTransform.position - transform.position;
            float dist = toPlayer.magnitude;
            // Pressure the player's lane at medium range while letting the lane planner keep clearance.
            if (dist < 8f || dist > 22f) return preferredLateral;

            float ahead = Vector3.Dot(toPlayer / dist, FlatForward());
            if (ahead < 0.40f) return preferredLateral;

            int playerWp = Track.NearestIndex(_playerTransform.position, _waypoint, 12);
            float playerLat = Vector3.Dot(_playerTransform.position - Track.Point(playerWp), Track.Right(playerWp));
            if (Mathf.Abs(playerLat) > safeHalf * 0.85f) return preferredLateral;

            float weight = Mathf.Clamp01((22f - dist) / 14f) * Aggression * 0.25f;
            return Mathf.Lerp(preferredLateral, playerLat, weight);
        }

        float Avoidance(float lateralPos = 0f, bool ignoreCars = false)
        {
            float dist = AvoidDistance + _car.SpeedKmh * 0.06f;
            Vector3 origin = transform.position + Vector3.up * 0.8f + transform.forward * 2.2f;
            float steer = 0f;

            float leftHit = Probe(origin, transform.forward - transform.right * 0.35f, dist, ignoreCars);
            float rightHit = Probe(origin, transform.forward + transform.right * 0.35f, dist, ignoreCars);
            steer += leftHit * 0.75f;
            steer -= rightHit * 0.75f;
            float centre = Probe(origin, transform.forward, dist * 0.8f, ignoreCars);
            if (centre > 0f)
            {
                // Deterministic dodge direction: prefer the clearer probe side, else back toward road centre.
                float dir = leftHit > rightHit + 0.05f ? 1f
                          : rightHit > leftHit + 0.05f ? -1f
                          : (lateralPos >= 0f ? -1f : 1f);
                steer += dir * centre * 0.65f;
            }

            return Mathf.Clamp(steer, -0.85f, 0.85f);
        }

        /// <summary>Returns 0..1 for how urgently something in that direction should be avoided.</summary>
        float Probe(Vector3 origin, Vector3 dir, float distance, bool ignoreCars = false)
        {
            RaycastHit hit;
            if (!Physics.Raycast(origin, dir.normalized, out hit, distance, ~0, QueryTriggerInteraction.Ignore))
                return 0f;
            if (hit.rigidbody != null)
            {
                if (hit.rigidbody == _car.Body) return 0f;
                if (ignoreCars && hit.rigidbody.TryGetComponent(out CarController _)) return 0f;
            }
            // Ignore the road itself — only near-vertical surfaces count as things to dodge.
            if (Vector3.Dot(hit.normal, Vector3.up) > 0.6f) return 0f;
            return 1f - Mathf.Clamp01(hit.distance / distance);
        }

        // A stationary tyre turned across the road can stay loaded against a rail.
        // Use the existing drive-off assist in reverse, only while pinned. Never
        // move the transform or move a vehicle that is still affected by a power.
        void HelpBackOut(float lateralPos, Vector3 right)
        {
            if (_car.Vehicle != VehicleType.Car || !_car.IsGrounded || _car.Frozen ||
                _car.Body.isKinematic || _car.SpinTimer > 0f || _postKnockTimer > 0f ||
                _car.SlipperyTimer > 0f || _car.SpeedKmh > 10f) return;

            Vector3 back = -FlatForward();
            float side = Mathf.Sign(lateralPos);
            if (Mathf.Abs(lateralPos) > Track.Width * .35f)
            {
                Vector3 inward = -side * right;
                back = (back + inward * (.8f + Mathf.Max(0f, -Vector3.Dot(back, inward)))).normalized;
            }
            float away = Vector3.Dot(_car.Body.linearVelocity, back);
            float pull = Mathf.Clamp((3.5f - away) * 2f, 0f, 7f);
            _car.Body.AddForce(back * pull, ForceMode.Acceleration);
        }

        void HandleStuck(float dt, float lateralPos, float lowGripT, ref float throttle, ref float steer)
        {
            // Ignore temporary loss of control. Restart detection at the current
            // position after a spin or power hit instead of counting it as a jam.
            if (_car.Frozen || _car.Body.isKinematic || _car.SpinTimer>0 || _postKnockTimer>0)
            {
                _stuckTimer=_reverseTimer=0;
                _stuckAttempts=0;
                return;
            }
            if (_stuckAttempts>0 && (transform.position-_escapeAnchor).sqrMagnitude>36f)
                _stuckAttempts=0;

            if (_reverseTimer > 0f)
            {
                _reverseTimer -= dt;
                throttle = -Mathf.Lerp(1f, 0.55f, lowGripT);
                steer = _escapeSteer;
                if (_car.Vehicle == VehicleType.Car)
                {
                    float travel = (transform.position - _reverseStart).sqrMagnitude;
                    if (travel < .64f) steer = 0f;
                    if (travel < 1f && _stuckAttempts >= 2 && Track != null)
                        HelpBackOut(lateralPos, Track.Right(_waypoint));
                }
                if (_reverseTimer <= 0f)
                {
                    _plannedLateral = 0f;
                    _planner.SnapLateral(0f);
                }
                return;
            }

            if (_car.SpeedKmh < 6f)
            {
                _stuckTimer += dt;
            }
            else
            {
                _stuckTimer = Mathf.Max(0f, _stuckTimer - dt * 1.5f);
                if (_car.SpeedKmh > 14f) _stuckAttempts = 0;
            }

            if (_stuckTimer > 0.90f)
            {
                _stuckTimer = 0f;
                if (_stuckAttempts==0) _escapeAnchor=transform.position;
                _stuckAttempts++;

                // Back up and swing the nose back toward the open road centreline.
                float rHit = Probe(transform.position + Vector3.up * 0.8f, transform.right, 6f, true);
                float lHit = Probe(transform.position + Vector3.up * 0.8f, -transform.right, 6f, true);
                if (Mathf.Abs(rHit - lHit) > 0.05f)
                    _escapeSteer = rHit > lHit ? 1f : -1f;
                else
                    _escapeSteer = lateralPos >= 0f ? 1f : -1f;

                _reverseStart = transform.position;
                _reverseTimer = 0.85f;
                _plannedLateral = 0f;
                _planner.SnapLateral(0f);

                // Try the other lock on the second attempt. Only two *completed*
                // reverses followed by another stop in the same spot count as stuck.
                if (_stuckAttempts==1) _firstLock=_escapeSteer;
                else if (_stuckAttempts==2)
                {
                    _escapeSteer=-_firstLock;
                    _reverseTimer=1.05f;
                }
                else
                {
                    _stuckAttempts = 0;
                    _reverseTimer = 0f;
                    _car.Rescue("jammed");
                }
            }
        }

        Vector3 _escapeAnchor, _reverseStart;
        float _firstLock;
        int _stuckAttempts;
        float _escapeSteer = 1f;

        float _trickDecision;

        void ConsiderTrick(float dt)
        {
            if (_car.TrickName == null || _car.TrickCooldown > 0 || _car.Frozen || _car.ForwardSpeed < 8 || BattleMode) return;
            _trickDecision -= dt;
            if (_trickDecision > 0) return;
            _trickDecision = .35f;
            var race = RaceManager.Instance;
            if (!race || race.State != RaceState.Racing || race.RaceTime < 4) return;
            if (_car.Machine == MachineId.Quffa)
            {
                if (Mathf.Abs(_car.Input.Steer) < .15f) _car.UseTrick();
                return;
            }
            bool ahead = _car.Machine == MachineId.TukTuk;
            Vector3 direction = ahead ? transform.forward : -transform.forward;
            foreach (var r in race.Racers)
            {
                if (!r || r == _progress || !r.Car || r.Finished || r.Car.IsGhost || r.Car.TrackRef != Track) continue;
                var diff = r.transform.position - transform.position;
                float gap = Vector3.Dot(diff, direction);
                if (gap < 4 || gap > (ahead ? 17 : 14) || (diff - direction * gap).sqrMagnitude > 4) continue;
                _car.UseTrick();
                return;
            }
        }

        void UpdatePowerUse(float dt)
        {
            ConsiderTrick(dt);
            if (_power == null || !_power.HasPower) return;
            _powerTimer -= dt;
            if (_powerTimer > 0f) return;
            _powerTimer = Mathf.Lerp(2.5f, 0.4f, PowerEagerness);

            bool multiLap;
            bool isFinalLap = IsFinalLap(out multiLap);
            PowerUpType cur = _power.Current;

            // BoostLate rivals save speed power-ups for the final lap unless both slots are full.
            if (_hasProfile && !BattleMode && _profile.BoostLate > 0.65f && multiLap && !isFinalLap)
            {
                bool isSpeedPower = cur == PowerUpType.Turbo
                                 || cur == PowerUpType.Giant
                                 || cur == PowerUpType.Teleport;
                if (isSpeedPower && !_power.IsFull)
                    return;
            }

            // Patient rivals wait for a cleaner straight or closer target lock before firing.
            if (_hasProfile && _profile.PowerUpPatience > 0.55f && !isFinalLap)
            {
                if ((cur == PowerUpType.Turbo || cur == PowerUpType.Giant) && Mathf.Abs(_car.Input.Steer) > 0.16f)
                    return;
                if ((cur == PowerUpType.Rocket || cur == PowerUpType.Freeze || cur == PowerUpType.Tornado)
                    && _power.FindTargetAhead(38f) == null)
                    return;
            }

            if (_car.Patrol==null && _power.ShouldAIUseNow(this)) _power.TryUse();
        }

        public Transform PlayerTransform { get { return _playerTransform; } }
        public CarController Car { get { return _car; } }
        public int CurrentWaypoint { get { return _waypoint; } }
    }
}
