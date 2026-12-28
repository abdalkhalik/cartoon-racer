using System;
using UnityEngine;

namespace CartoonRacer
{
    public enum StuntKind
    {
        LongDrift,
        BigAir,
        Flip,
        Spin,
        Wheelie,
        NearMiss,
        WaveJump,
        BarrelRoll,
        Loop,
        CleanLanding
    }

    public struct StuntEvent
    {
        public StuntKind Kind;
        public string Name;
        public int BasePoints;
        public int Points;
        public int Multiplier;
        public float BoostGain;
        public int ChainTotal;
        public int BankedScore;
        public int TotalScore;
    }

    /// <summary>
    /// Attached to the player vehicle only. Detects arcade stunts, manages the 2.5 s stunt
    /// chain multiplier (up to x5), banks or loses unbanked points on crashes/tumbles, and
    /// maintains the 0..1 boost bar filled by drifts and stunts.
    /// Zero per-frame allocations; near-miss detection runs at 10 Hz with a non-alloc overlap.
    /// </summary>
    [RequireComponent(typeof(CarController))]
    public class StuntTracker : MonoBehaviour
    {
        public const float ChainWindow = 2.5f;
        public const int MaxMultiplier = 5;
        public const float MinBoostToFire = 0.30f;

        const float DriftBoostFillRate = 0.24f;
        const float LongDriftSeconds = 1.40f;
        const float BigAirSeconds = 0.85f;
        const float CleanLandingMinAir = 0.45f;
        const float CleanLandingDelay = 0.14f;
        const float WheeliePitchThreshold = 12f;
        const float WheelieSeconds = 1.00f;
        const float FlipDegrees = 285f;
        const float SpinDegrees = 300f;
        const float WaveJumpMinAir = 0.35f;
        const float NearMissMaxGap = 1.10f;
        const float NearMissMinSpeedFactor = 0.60f;
        const float NearMissInterval = 0.10f; // 10 Hz
        const float NearMissScanRadius = 6.5f;
        const float NearMissTargetCooldown = 3.0f;

        const string NameLongDrift = "LONG DRIFT";
        const string NameBigAir = "BIG AIR";
        const string NameFlip = "FLIP";
        const string NameSpin = "SPIN";
        const string NameWheelie = "WHEELIE";
        const string NameNearMiss = "NEAR MISS";
        const string NameWaveJump = "WAVE JUMP";
        const string NameBarrelRoll = "BARREL ROLL";
        const string NameLoop = "LOOP";
        const string NameCleanLanding = "CLEAN LANDING";

        // ---- HUD events ----------------------------------------------------------------
        public event Action<StuntEvent> OnStunt;
        public event Action<int> OnChainBanked;
        public event Action<int> OnChainLost;
        public event Action<float> OnBoostFired;

        // ---- public read-only state ----------------------------------------------------
        internal void InheritRelay(StuntTracker previous)
        {
            previous.BankChain();
            BankedScore = previous.TotalScore;
            BoostBar = previous.BoostBar;
        }

        public float BoostBar { get; private set; }
        public int BankedScore { get; private set; }
        public int UnbankedPoints { get; private set; }
        public int TotalScore { get { return BankedScore + UnbankedPoints; } }
        public int ChainCount { get; private set; }
        public int Multiplier { get { return ChainCount > 0 ? Mathf.Clamp(ChainCount, 1, MaxMultiplier) : 1; } }
        public float ChainTimer { get; private set; }
        public float ChainFraction { get { return ChainTimer > 0f ? Mathf.Clamp01(ChainTimer / ChainWindow) : 0f; } }

        public bool BoostEnabled
        {
            get { return _car != null && _car.Vehicle != VehicleType.Tank; }
        }

        public bool CanFireBoost
        {
            get
            {
                return BoostEnabled
                    && BoostBar >= MinBoostToFire
                    && _car != null
                    && _car.ControlsEnabled
                    && !_car.Frozen
                    && !_car.IsTumbling;
            }
        }

        CarController _car;
        Collider[] _ownColliders;

        // Preallocated buffers for zero-alloc near-miss checks.
        readonly Collider[] _overlapBuf = new Collider[32];

        struct PendingMiss
        {
            public bool Active;
            public EntityId TargetId;
            public Vector3 LastPos;
            public float FirstSeen;
            public float LastSeen;
            public bool Touched;
        }

        struct MissCooldown
        {
            public EntityId TargetId;
            public float ReadyTime;
        }

        readonly PendingMiss[] _pendingMisses = new PendingMiss[12];
        readonly MissCooldown[] _missCooldowns = new MissCooldown[20];
        int _cooldownCursor;

        // Tracking state
        bool _hooked;
        bool _wasGrounded = true;
        bool _wasTumbling;
        bool _sawWaterContact;
        bool _wasInWaterAir;
        float _driftTime;
        float _driftGrace;
        float _airTimeTracked;
        float _waterAirTime;
        float _wheelieTime;
        bool _wheelieRepeat;
        float _airPitchSum;
        float _spinYawSum;
        float _spinGrace;
        float _prevPitchDeg;
        float _prevYawDeg;
        float _prevLeanDeg;
        bool _hasPrevAngles;

        float _cleanLandingTimer;
        bool _cleanLandingPending;

        float _planeRollSum;
        float _planePitchSum;
        float _pendingRollTimer;
        float _pendingLoopTimer;
        bool _prevRollInput;
        bool _prevLoopInput;

        float _flipCooldown;
        float _spinCooldown;
        float _waveJumpCooldown;
        float _barrelRollCooldown;
        float _loopCooldown;

        float _nearMissTimer;
        float _lastCrashTime = -10f;
        float _lastContactTime = -10f;
        float _lastHazardHitTime = -10f;
        float _prevSlowTimer;
        float _prevSpinTimer;
        float _prevFreezeTimer;

        void Awake()
        {
            _car = GetComponent<CarController>();
        }

        void Start()
        {
            _ownColliders = GetComponents<Collider>();
            HookCarEvents();
        }

        void OnEnable()
        {
            if (_car == null) _car = GetComponent<CarController>();
            HookCarEvents();
        }

        void OnDisable()
        {
            UnhookCarEvents();
        }

        void OnDestroy()
        {
            UnhookCarEvents();
        }

        void HookCarEvents()
        {
            if (_hooked || _car == null) return;
            _hooked = true;
            _car.OnLanded += HandleLanded;
            _car.OnCrash += HandleCrash;
            _car.OnRespawned += HandleRespawned;
        }

        void UnhookCarEvents()
        {
            if (!_hooked || _car == null) return;
            _hooked = false;
            _car.OnLanded -= HandleLanded;
            _car.OnCrash -= HandleCrash;
            _car.OnRespawned -= HandleRespawned;
        }

        public void ResetTracker()
        {
            BoostBar = 0f;
            BankedScore = 0;
            UnbankedPoints = 0;
            ChainCount = 0;
            ChainTimer = 0f;

            _driftTime = 0f;
            _driftGrace = 0f;
            _airTimeTracked = 0f;
            _waterAirTime = 0f;
            _wheelieTime = 0f;
            _wheelieRepeat = false;
            _airPitchSum = 0f;
            _spinYawSum = 0f;
            _spinGrace = 0f;
            _hasPrevAngles = false;
            _wasGrounded = true;
            _wasTumbling = false;
            _sawWaterContact = false;
            _wasInWaterAir = false;
            _cleanLandingPending = false;
            _cleanLandingTimer = 0f;
            _planeRollSum = 0f;
            _planePitchSum = 0f;
            _pendingRollTimer = 0f;
            _pendingLoopTimer = 0f;
            _prevRollInput = false;
            _prevLoopInput = false;
            _flipCooldown = 0f;
            _spinCooldown = 0f;
            _waveJumpCooldown = 0f;
            _barrelRollCooldown = 0f;
            _loopCooldown = 0f;
            _nearMissTimer = 0f;
            _lastCrashTime = -10f;
            _lastContactTime = -10f;
            _lastHazardHitTime = -10f;

            for (int i = 0; i < _pendingMisses.Length; i++)
                _pendingMisses[i].Active = false;
            for (int i = 0; i < _missCooldowns.Length; i++)
            {
                _missCooldowns[i].TargetId = default;
                _missCooldowns[i].ReadyTime = 0f;
            }
        }

        /// <summary>Fires the boost bar when at least 30% full. Duration scales with bar level.</summary>
        public bool TryFireBoost()
        {
            if (!CanFireBoost) return false;

            float frac = Mathf.InverseLerp(MinBoostToFire, 1f, BoostBar);
            float duration = Mathf.Lerp(0.95f, 2.55f, frac);
            BoostBar = 0f;

            _car.AddBoost(duration);
            PowerUpEffects.SpawnBoostFlames(_car);
            AudioManager.Play(SfxId.Boost, transform.position);

            if (OnBoostFired != null) OnBoostFired(duration);
            return true;
        }

        /// <summary>Banks any active unbanked stunt chain immediately (e.g. on finish).</summary>
        public void BankChain()
        {
            if (UnbankedPoints <= 0)
            {
                ChainCount = 0;
                ChainTimer = 0f;
                return;
            }

            int banked = UnbankedPoints;
            BankedScore += banked;
            UnbankedPoints = 0;
            ChainCount = 0;
            ChainTimer = 0f;

            if (OnChainBanked != null) OnChainBanked(banked);
        }

        /// <summary>Drops the unbanked chain after a crash, tumble, or respawn.</summary>
        public void LoseChain()
        {
            if (UnbankedPoints <= 0 && ChainCount <= 0) return;

            int lost = UnbankedPoints;
            UnbankedPoints = 0;
            ChainCount = 0;
            ChainTimer = 0f;

            if (lost > 0 && OnChainLost != null) OnChainLost(lost);
        }

        /// <summary>Optional direct notification from PlayerCarController when a plane stunt input fires.</summary>
        public void NotifyPlaneManeuver(bool loop, bool rollLeft, bool rollRight)
        {
            if (_car == null || _car.Vehicle != VehicleType.Plane || !_car.ControlsEnabled) return;
            if (loop && _loopCooldown <= 0f && _pendingLoopTimer <= 0f)
                _pendingLoopTimer = 0.85f;
            if ((rollLeft || rollRight) && _barrelRollCooldown <= 0f && _pendingRollTimer <= 0f)
                _pendingRollTimer = 0.55f;
        }

        void Update()
        {
            if (_car == null || !_car.IsPlayer) return;
            if (_ownColliders == null || _ownColliders.Length == 0)
                _ownColliders = GetComponents<Collider>();

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            TickCooldowns(dt);
            TrackHazardStatusHits();

            // Tumble cancels any unbanked chain and pending stunts.
            bool tumbling = _car.IsTumbling;
            if (tumbling && !_wasTumbling)
            {
                _lastCrashTime = Time.time;
                _cleanLandingPending = false;
                _pendingRollTimer = 0f;
                _pendingLoopTimer = 0f;
                LoseChain();
            }
            _wasTumbling = tumbling;

            // Chain countdown -> bank when the 2.5 s window expires.
            if (ChainTimer > 0f)
            {
                ChainTimer -= dt;
                if (ChainTimer <= 0f)
                    BankChain();
            }

            if (!IsActivePlay())
            {
                _hasPrevAngles = false;
                return;
            }

            float yawNow = transform.eulerAngles.y;
            float pitchNow = _car.PitchDeg;
            float leanNow = _car.LeanDeg;
            if (!_hasPrevAngles)
            {
                _prevYawDeg = yawNow;
                _prevPitchDeg = pitchNow;
                _prevLeanDeg = leanNow;
                _hasPrevAngles = true;
            }

            if (!tumbling)
            {
                UpdateDrift(dt);
                UpdateAirFlipSpinLanding(dt, yawNow, pitchNow);
                UpdateWheelie(dt);
                UpdateWaterJump(dt);
                UpdatePlaneStunts(dt, pitchNow, leanNow);

                _nearMissTimer += dt;
                if (_nearMissTimer >= NearMissInterval)
                {
                    _nearMissTimer -= NearMissInterval;
                    if (_nearMissTimer >= NearMissInterval) _nearMissTimer = 0f;
                    CheckNearMisses();
                }
            }
            else
            {
                _driftTime = 0f;
                _wheelieTime = 0f;
                _wheelieRepeat = false;
                _airPitchSum = 0f;
                _spinYawSum = 0f;
            }

            _prevYawDeg = yawNow;
            _prevPitchDeg = pitchNow;
            _prevLeanDeg = leanNow;
        }

        bool IsActivePlay()
        {
            if (_car == null || !_car.ControlsEnabled) return false;
            var race = RaceManager.Instance;
            if (race != null && race.State == RaceState.Racing) return true;
            var battle = BattleManager.Instance;
            if (battle != null && battle.Fighting) return true;
            return race == null && battle == null;
        }

        void TickCooldowns(float dt)
        {
            if (_flipCooldown > 0f) _flipCooldown -= dt;
            if (_spinCooldown > 0f) _spinCooldown -= dt;
            if (_waveJumpCooldown > 0f) _waveJumpCooldown -= dt;
            if (_barrelRollCooldown > 0f) _barrelRollCooldown -= dt;
            if (_loopCooldown > 0f) _loopCooldown -= dt;
        }

        void TrackHazardStatusHits()
        {
            if (_car.SlowTimer > _prevSlowTimer + 0.05f ||
                _car.SpinTimer > _prevSpinTimer + 0.05f ||
                _car.FreezeTimer > _prevFreezeTimer + 0.05f)
            {
                _lastHazardHitTime = Time.time;
                MarkAllPendingTouched();
            }
            _prevSlowTimer = _car.SlowTimer;
            _prevSpinTimer = _car.SpinTimer;
            _prevFreezeTimer = _car.FreezeTimer;
        }

        // ---- 1. Long drift + boost bar fill from drifting ------------------------------
        void UpdateDrift(float dt)
        {
            VehicleType v = _car.Vehicle;
            if (v == VehicleType.Plane || v == VehicleType.Tank)
            {
                _driftTime = 0f;
                return;
            }

            if (_car.IsDrifting && _car.IsGrounded && _car.ForwardSpeed > 5f)
            {
                _driftGrace = 0.16f;
                _driftTime += dt;
                AddBoostCharge(DriftBoostFillRate * dt);

                if (_driftTime >= LongDriftSeconds)
                {
                    AwardStunt(StuntKind.LongDrift, NameLongDrift, 250, 0.16f);
                    // Slight offset so sustained marathon drifts can award again every ~1.8 s.
                    _driftTime = -0.40f;
                }
            }
            else
            {
                if (_driftGrace > 0f)
                {
                    _driftGrace -= dt;
                }
                else
                {
                    _driftTime = 0f;
                }
            }
        }

        // ---- 2, 3, 4, 10. Big air, flip, spin, clean landing ---------------------------
        void UpdateAirFlipSpinLanding(float dt, float yawNow, float pitchNow)
        {
            VehicleType v = _car.Vehicle;
            bool plane = v == VehicleType.Plane;
            bool water = v.IsWater();
            bool grounded = _car.IsGrounded;

            if (!plane && !water)
            {
                if (!grounded)
                {
                    _airTimeTracked = Mathf.Max(_airTimeTracked + dt, _car.AirTime);

                    // Pitch turn summed in the air (reads physics angular velocity or PitchDeg).
                    float bodyPitchStep = _car.Body != null
                        ? Vector3.Dot(_car.Body.angularVelocity, transform.right) * Mathf.Rad2Deg * dt
                        : 0f;
                    float propPitchStep = Mathf.DeltaAngle(_prevPitchDeg, pitchNow);
                    float pitchStep = Mathf.Abs(bodyPitchStep) >= Mathf.Abs(propPitchStep)
                        ? bodyPitchStep
                        : propPitchStep;
                    _airPitchSum += pitchStep;

                    if (Mathf.Abs(_airPitchSum) >= FlipDegrees && _flipCooldown <= 0f)
                    {
                        AwardStunt(StuntKind.Flip, NameFlip, 500, 0.32f);
                        _airPitchSum -= FlipDegrees * Mathf.Sign(_airPitchSum);
                        _flipCooldown = 0.65f;
                    }
                }
                else
                {
                    if (!_wasGrounded && _airTimeTracked >= CleanLandingMinAir)
                    {
                        OnTouchdown(_airTimeTracked);
                    }
                    _airTimeTracked = 0f;
                    _airPitchSum = 0f;
                }
            }

            // Delayed clean-landing confirmation (verifies no crash/tumble right on impact).
            if (_cleanLandingPending)
            {
                _cleanLandingTimer -= dt;
                if (_cleanLandingTimer <= 0f)
                {
                    _cleanLandingPending = false;
                    if (_car.IsGrounded && !_car.IsTumbling && (Time.time - _lastCrashTime) > 0.30f && IsCleanAlignment())
                    {
                        AwardStunt(StuntKind.CleanLanding, NameCleanLanding, 150, 0.15f);
                    }
                }
            }

            // Spin: 300+ deg continuous yaw rotation while airborne or drifting (never from hazard spin-out).
            if (!plane && _car.SpinTimer <= 0f && (!grounded || _car.IsDrifting))
            {
                _spinGrace = 0.20f;
                float yawDelta = Mathf.DeltaAngle(_prevYawDeg, yawNow);
                if (Mathf.Abs(yawDelta) > 0.1f)
                {
                    if (_spinYawSum != 0f && Mathf.Sign(yawDelta) != Mathf.Sign(_spinYawSum) && Mathf.Abs(yawDelta) > 3f)
                        _spinYawSum = 0f;
                    _spinYawSum += yawDelta;
                }

                if (Mathf.Abs(_spinYawSum) >= SpinDegrees && _spinCooldown <= 0f)
                {
                    AwardStunt(StuntKind.Spin, NameSpin, 400, 0.25f);
                    _spinYawSum -= SpinDegrees * Mathf.Sign(_spinYawSum);
                    _spinCooldown = 1.0f;
                }
            }
            else
            {
                if (_spinGrace > 0f) _spinGrace -= dt;
                else _spinYawSum = 0f;
            }

            _wasGrounded = grounded;
        }

        void OnTouchdown(float airTime)
        {
            if (airTime >= BigAirSeconds)
                AwardStunt(StuntKind.BigAir, NameBigAir, 300, 0.22f);

            if (airTime >= CleanLandingMinAir && IsCleanAlignment())
            {
                _cleanLandingPending = true;
                _cleanLandingTimer = CleanLandingDelay;
            }
        }

        bool IsCleanAlignment()
        {
            if (Vector3.Dot(transform.up, Vector3.up) < 0.84f) return false;
            if (Mathf.Abs(_car.LeanDeg) > 30f || Mathf.Abs(_car.PitchDeg) > 28f) return false;

            if (_car.Body != null)
            {
                Vector3 vel = _car.Body.linearVelocity;
                vel.y = 0f;
                Vector3 fwd = transform.forward;
                fwd.y = 0f;
                if (vel.sqrMagnitude > 25f && fwd.sqrMagnitude > 0.01f)
                {
                    if (Vector3.Dot(vel.normalized, fwd.normalized) < 0.72f)
                        return false;
                }
            }
            return true;
        }

        // ---- 5. Wheelie (PitchDeg above 12 for a second) -------------------------------
        void UpdateWheelie(float dt)
        {
            VehicleType v = _car.Vehicle;
            if (v == VehicleType.Plane || v.IsWater())
            {
                _wheelieTime = 0f;
                _wheelieRepeat = false;
                return;
            }

            if (_car.IsGrounded && _car.ForwardSpeed > 4f && _car.PitchDeg > WheeliePitchThreshold)
            {
                _wheelieTime += dt;
                if (_wheelieTime >= WheelieSeconds)
                {
                    if (_car.Input.UseLean)
                    {
                        if (_wheelieRepeat)
                            AwardStunt(StuntKind.Wheelie, NameWheelie, 200, 0.10f);
                        else
                            AwardStunt(StuntKind.Wheelie, NameWheelie, 300, 0.20f);
                        _wheelieRepeat = true;
                        _wheelieTime = -1.50f;
                    }
                    else
                    {
                        AwardStunt(StuntKind.Wheelie, NameWheelie, 300, 0.20f);
                        _wheelieTime = -0.50f;
                    }
                }
            }
            else
            {
                _wheelieTime = 0f;
                _wheelieRepeat = false;
            }
        }

        // ---- 7. Wave jump (water vehicles) ---------------------------------------------
        void UpdateWaterJump(float dt)
        {
            if (!_car.Vehicle.IsWater()) return;

            float contact = _car.WaterContact;
            if (contact > 0.1f) _sawWaterContact = true;

            bool outOfWater = _sawWaterContact ? (contact <= 0.05f) : !_car.IsGrounded;
            if (outOfWater)
            {
                _waterAirTime += dt;
                _wasInWaterAir = true;
            }
            else
            {
                if (_wasInWaterAir && _waterAirTime >= WaveJumpMinAir && _car.SpeedFactor > 0.35f &&
                    _waveJumpCooldown <= 0f && (Time.time - _lastCrashTime) > 0.25f)
                {
                    if (_car.Input.UseLean)
                    {
                        AwardStunt(StuntKind.WaveJump, NameWaveJump, 250, 0.14f);
                        _waveJumpCooldown = 2.0f;
                    }
                    else
                    {
                        AwardStunt(StuntKind.WaveJump, NameWaveJump, 250, 0.20f);
                        _waveJumpCooldown = 1.0f;
                    }
                }
                _waterAirTime = 0f;
                _wasInWaterAir = false;
            }
        }

        // ---- 8, 9. Barrel roll and loop (planes) ---------------------------------------
        void UpdatePlaneStunts(float dt, float pitchNow, float leanNow)
        {
            if (_car.Vehicle != VehicleType.Plane) return;

            bool rollIn = _car.Input.RollLeft || _car.Input.RollRight;
            bool loopIn = _car.Input.Loop;

            if (rollIn && !_prevRollInput && _barrelRollCooldown <= 0f && _pendingRollTimer <= 0f)
                _pendingRollTimer = 0.55f;
            if (loopIn && !_prevLoopInput && _loopCooldown <= 0f && _pendingLoopTimer <= 0f)
                _pendingLoopTimer = 0.85f;

            _prevRollInput = rollIn;
            _prevLoopInput = loopIn;

            // Also integrate physical/visual roll & pitch for organic rolls and loops.
            float bodyRollStep = _car.Body != null
                ? Vector3.Dot(_car.Body.angularVelocity, transform.forward) * Mathf.Rad2Deg * dt
                : 0f;
            float propRollStep = Mathf.DeltaAngle(_prevLeanDeg, leanNow);
            float rollStep = Mathf.Abs(bodyRollStep) >= Mathf.Abs(propRollStep) ? bodyRollStep : propRollStep;

            if (Mathf.Abs(rollStep) > 1.5f)
            {
                if (_planeRollSum != 0f && Mathf.Sign(rollStep) != Mathf.Sign(_planeRollSum))
                    _planeRollSum = 0f;
                _planeRollSum += rollStep;
            }
            else
            {
                _planeRollSum = Mathf.MoveTowards(_planeRollSum, 0f, 180f * dt);
            }

            float bodyPitchStep = _car.Body != null
                ? Vector3.Dot(_car.Body.angularVelocity, transform.right) * Mathf.Rad2Deg * dt
                : 0f;
            float propPitchStep = Mathf.DeltaAngle(_prevPitchDeg, pitchNow);
            float pitchStep = Mathf.Abs(bodyPitchStep) >= Mathf.Abs(propPitchStep) ? bodyPitchStep : propPitchStep;

            if (Mathf.Abs(pitchStep) > 1.5f)
            {
                if (_planePitchSum != 0f && Mathf.Sign(pitchStep) != Mathf.Sign(_planePitchSum))
                    _planePitchSum = 0f;
                _planePitchSum += pitchStep;
            }
            else
            {
                _planePitchSum = Mathf.MoveTowards(_planePitchSum, 0f, 160f * dt);
            }

            if (_pendingRollTimer > 0f)
            {
                _pendingRollTimer -= dt;
                if (_pendingRollTimer <= 0f && _barrelRollCooldown <= 0f && (Time.time - _lastCrashTime) > 0.30f)
                {
                    AwardStunt(StuntKind.BarrelRoll, NameBarrelRoll, 350, 0.26f);
                    _barrelRollCooldown = 1.5f;
                    _planeRollSum = 0f;
                }
            }
            else if (Mathf.Abs(_planeRollSum) >= 290f && _barrelRollCooldown <= 0f)
            {
                AwardStunt(StuntKind.BarrelRoll, NameBarrelRoll, 350, 0.26f);
                _barrelRollCooldown = 1.5f;
                _planeRollSum = 0f;
            }

            if (_pendingLoopTimer > 0f)
            {
                _pendingLoopTimer -= dt;
                if (_pendingLoopTimer <= 0f && _loopCooldown <= 0f && (Time.time - _lastCrashTime) > 0.30f)
                {
                    AwardStunt(StuntKind.Loop, NameLoop, 500, 0.35f);
                    _loopCooldown = 2.0f;
                    _planePitchSum = 0f;
                }
            }
            else if (Mathf.Abs(_planePitchSum) >= 290f && _loopCooldown <= 0f)
            {
                AwardStunt(StuntKind.Loop, NameLoop, 500, 0.35f);
                _loopCooldown = 2.0f;
                _planePitchSum = 0f;
            }
        }

        // ---- 6. Near miss (10 Hz non-alloc overlap) ------------------------------------
        void CheckNearMisses()
        {
            float now = Time.time;
            bool fastEnough = !_car.IsGhost
                           && _car.SpeedFactor > NearMissMinSpeedFactor
                           && _car.ForwardSpeed > 1f;

            if (fastEnough)
            {
                Vector3 center = transform.position + transform.up * 0.9f;
                int hits = Physics.OverlapSphereNonAlloc(
                    center, NearMissScanRadius, _overlapBuf, ~0, QueryTriggerInteraction.Collide);

                for (int i = 0; i < hits; i++)
                {
                    Collider col = _overlapBuf[i];
                    _overlapBuf[i] = null;
                    if (col == null || !col.enabled) continue;
                    if (col.transform == transform || col.transform.IsChildOf(transform)) continue;

                    EntityId targetId;
                    Vector3 targetPos;
                    if (!TryIdentifyNearMissTarget(col, out targetId, out targetPos))
                        continue;

                    if (IsOnMissCooldown(targetId, now)) continue;

                    Vector3 otherPt = ClosestPointSafe(col, center);
                    Vector3 myPt = ClosestPointOnSelf(otherPt);
                    float gap = Vector3.Distance(myPt, otherPt);

                    if (gap <= 0.02f)
                    {
                        // Actually touching/inside it: disqualify this target.
                        MarkTargetTouched(targetId, now);
                        continue;
                    }

                    if (gap < NearMissMaxGap)
                    {
                        TrackPendingMiss(targetId, targetPos, now);
                    }
                }
            }

            // Resolve pending near misses once passed or exited without touching.
            Vector3 myPos = transform.position;
            Vector3 myFwd = transform.forward;
            bool cleanWindow = (now - _lastCrashTime) > 0.30f
                            && (now - _lastContactTime) > 0.25f
                            && (now - _lastHazardHitTime) > 0.25f;

            for (int i = 0; i < _pendingMisses.Length; i++)
            {
                if (!_pendingMisses[i].Active) continue;

                bool stillNear = _pendingMisses[i].LastSeen >= now - 0.01f;
                bool passedBehind = Vector3.Dot(_pendingMisses[i].LastPos - myPos, myFwd) < -0.35f
                                 && (now - _pendingMisses[i].FirstSeen) >= 0.08f;

                if (stillNear && !passedBehind) continue;

                if (!_pendingMisses[i].Touched && cleanWindow && fastEnough)
                {
                    AwardStunt(StuntKind.NearMiss, NameNearMiss, 200, 0.18f);
                    PutOnMissCooldown(_pendingMisses[i].TargetId, now + NearMissTargetCooldown);
                }
                _pendingMisses[i].Active = false;
            }
        }

        bool TryIdentifyNearMissTarget(Collider col, out EntityId targetId, out Vector3 targetPos)
        {
            targetId = default;
            targetPos = Vector3.zero;

            // Rival racer?
            Rigidbody rb = col.attachedRigidbody;
            if (rb != null)
            {
                CarController otherCar;
                if (rb.TryGetComponent(out otherCar))
                {
                    if (otherCar == _car) return false;
                    VehicleHealth vh;
                    if (otherCar.TryGetComponent(out vh) && vh.Dead) return false;
                    targetId = otherCar.gameObject.GetEntityId();
                    targetPos = otherCar.transform.position;
                    return true;
                }
            }

            // Friendly triggers never count as hazards.
            BoostPad boostPad;
            if (col.TryGetComponent(out boostPad)) return false;
            PowerUpBox box;
            if (col.TryGetComponent(out box)) return false;
            Checkpoint cp;
            if (col.TryGetComponent(out cp)) return false;

            // Hazard components on collider object or its rigidbody root.
            GameObject go = col.gameObject;
            if (HasHazardComponent(go))
            {
                targetId = go.GetEntityId();
                targetPos = go.transform.position;
                return true;
            }

            if (rb != null && rb.gameObject != go && HasHazardComponent(rb.gameObject))
            {
                targetId = rb.gameObject.GetEntityId();
                targetPos = rb.transform.position;
                return true;
            }

            // Traffic cones (light dynamic capsule rigidbodies, Classic and Crafted tiers).
            if (col is CapsuleCollider && rb != null && !rb.isKinematic && rb.mass <= 10f)
            {
                targetId = rb.gameObject.GetEntityId();
                targetPos = rb.transform.position;
                return true;
            }

            return false;
        }

        static bool HasHazardComponent(GameObject go)
        {
            HazardImpulse hi;
            if (go.TryGetComponent(out hi)) return true;
            MovingObstacle mo;
            if (go.TryGetComponent(out mo)) return true;
            BreakableBarrier bb;
            if (go.TryGetComponent(out bb)) return true;
            SlowZone sz;
            if (go.TryGetComponent(out sz)) return true;
            FallingObject fo;
            if (go.TryGetComponent(out fo)) return true;
            TrapObject tr;
            if (go.TryGetComponent(out tr)) return true;
            MineObject mn;
            if (go.TryGetComponent(out mn)) return true;
            RocketProjectile rp;
            if (go.TryGetComponent(out rp)) return true;
            TornadoProjectile tp;
            if (go.TryGetComponent(out tp)) return true;
            return false;
        }

        Vector3 ClosestPointOnSelf(Vector3 point)
        {
            if (_ownColliders == null || _ownColliders.Length == 0)
                return transform.position;

            Vector3 best = transform.position;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < _ownColliders.Length; i++)
            {
                Collider c = _ownColliders[i];
                if (c == null || !c.enabled || c.isTrigger) continue;
                Vector3 pt = ClosestPointSafe(c, point);
                float sqr = (pt - point).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = pt;
                }
            }
            return best;
        }

        static Vector3 ClosestPointSafe(Collider col, Vector3 point)
        {
            if (col == null || !col.enabled) return point;
            if (col is BoxCollider || col is SphereCollider || col is CapsuleCollider)
                return col.ClosestPoint(point);
            MeshCollider mc = col as MeshCollider;
            if (mc != null && mc.convex)
                return col.ClosestPoint(point);
            return col.bounds.ClosestPoint(point);
        }

        void TrackPendingMiss(EntityId targetId, Vector3 targetPos, float now)
        {
            int freeSlot = -1;
            for (int i = 0; i < _pendingMisses.Length; i++)
            {
                if (_pendingMisses[i].Active)
                {
                    if (_pendingMisses[i].TargetId == targetId)
                    {
                        _pendingMisses[i].LastPos = targetPos;
                        _pendingMisses[i].LastSeen = now;
                        return;
                    }
                }
                else if (freeSlot < 0)
                {
                    freeSlot = i;
                }
            }

            if (freeSlot >= 0)
            {
                _pendingMisses[freeSlot] = new PendingMiss
                {
                    Active = true,
                    TargetId = targetId,
                    LastPos = targetPos,
                    FirstSeen = now,
                    LastSeen = now,
                    Touched = false
                };
            }
        }

        void MarkTargetTouched(EntityId targetId, float now)
        {
            for (int i = 0; i < _pendingMisses.Length; i++)
            {
                if (_pendingMisses[i].Active && _pendingMisses[i].TargetId == targetId)
                    _pendingMisses[i].Touched = true;
            }
            PutOnMissCooldown(targetId, now + 1.2f);
        }

        void MarkAllPendingTouched()
        {
            for (int i = 0; i < _pendingMisses.Length; i++)
                if (_pendingMisses[i].Active) _pendingMisses[i].Touched = true;
        }

        bool IsOnMissCooldown(EntityId targetId, float now)
        {
            for (int i = 0; i < _missCooldowns.Length; i++)
            {
                if (_missCooldowns[i].TargetId == targetId && now < _missCooldowns[i].ReadyTime)
                    return true;
            }
            return false;
        }

        void PutOnMissCooldown(EntityId targetId, float readyTime)
        {
            for (int i = 0; i < _missCooldowns.Length; i++)
            {
                if (_missCooldowns[i].TargetId == targetId)
                {
                    if (readyTime > _missCooldowns[i].ReadyTime)
                        _missCooldowns[i].ReadyTime = readyTime;
                    return;
                }
            }

            _missCooldowns[_cooldownCursor] = new MissCooldown
            {
                TargetId = targetId,
                ReadyTime = readyTime
            };
            _cooldownCursor = (_cooldownCursor + 1) % _missCooldowns.Length;
        }

        // ---- collision & car event callbacks -------------------------------------------
        void OnCollisionEnter(Collision collision)
        {
            if (collision == null || collision.collider == null) return;

            // Ignore benign road/ramp contact underneath the vehicle.
            if (collision.rigidbody == null && collision.contactCount > 0 &&
                Vector3.Dot(collision.GetContact(0).normal, Vector3.up) > 0.72f)
                return;

            float now = Time.time;
            _lastContactTime = now;

            GameObject hitGo = collision.rigidbody != null
                ? collision.rigidbody.gameObject
                : collision.collider.gameObject;
            MarkTargetTouched(hitGo.GetEntityId(), now);
        }

        void HandleLanded()
        {
            // Touchdown is also detected in UpdateAirFlipSpinLanding; catch very brief landings
            // where CarController fired OnLanded on a FixedUpdate boundary.
            if (!IsActivePlay()) return;
            if (_car == null || _car.Vehicle == VehicleType.Plane || _car.Vehicle.IsWater()) return;
            float air = Mathf.Max(_airTimeTracked, _car.AirTime);
            if (air >= CleanLandingMinAir && !_cleanLandingPending && _wasGrounded == false)
            {
                OnTouchdown(air);
                _airTimeTracked = 0f;
                _airPitchSum = 0f;
                _wasGrounded = true;
            }
        }

        void HandleCrash(float strength)
        {
            _lastCrashTime = Time.time;
            MarkAllPendingTouched();
            _cleanLandingPending = false;
            _pendingRollTimer = 0f;
            _pendingLoopTimer = 0f;

            if (strength >= 0.35f)
                LoseChain();
        }

        void HandleRespawned()
        {
            _lastCrashTime = Time.time;
            _cleanLandingPending = false;
            _pendingRollTimer = 0f;
            _pendingLoopTimer = 0f;
            _airTimeTracked = 0f;
            _airPitchSum = 0f;
            _spinYawSum = 0f;
            LoseChain();
        }

        // ---- scoring & boost charge ----------------------------------------------------
        void AddBoostCharge(float amount)
        {
            if (!BoostEnabled || amount <= 0f) return;
            float mult = _car != null && _car.UpgradeEffects.BoostGain > 0f
                ? _car.UpgradeEffects.BoostGain
                : 1f;
            BoostBar = Mathf.Clamp01(BoostBar + amount * mult);
        }

        internal void RiverSpin() => AwardStunt(StuntKind.Spin, NameSpin, 400, .25f);

        void AwardStunt(StuntKind kind, string stuntName, int basePoints, float boostGain)
        {
            ChainCount++;
            int mult = Mathf.Clamp(ChainCount, 1, MaxMultiplier);
            int pts = basePoints * mult;
            UnbankedPoints += pts;
            ChainTimer = ChainWindow;

            AddBoostCharge(boostGain);

            var ev = new StuntEvent
            {
                Kind = kind,
                Name = stuntName,
                BasePoints = basePoints,
                Points = pts,
                Multiplier = mult,
                BoostGain = BoostEnabled ? boostGain : 0f,
                ChainTotal = UnbankedPoints,
                BankedScore = BankedScore,
                TotalScore = BankedScore + UnbankedPoints
            };

            if (OnStunt != null) OnStunt(ev);
        }
    }
}
