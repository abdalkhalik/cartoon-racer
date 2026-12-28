using UnityEngine;

namespace CartoonRacer
{
    public partial class CarController
    {
        static readonly bool BikeOwnsDynamics = true;

        // ---- Gravity, chassis and suspension constants ------------------------------------
        const float BikeGravity = 9.81f;                     // m/s^2: Earth gravity for lean-turn coupling and air kinematics
        const float BikeRideHeight = 0.85f;                  // m: spring rest length keeping tyre contact line at local y = 0
        const float BikeSuspensionTravel = 0.50f;            // m: fork and rear shock travel to soak up jump landings
        const float BikeSpringStrength = 115f;               // m/s^2 per unit compression: stable across 4 springs at dt = 0.02 s
        const float BikeSpringDamper = 11.5f;                // 1/s: near-critical damping (4 * 11.5 * 0.02 = 0.92 < 1, no bounce)
        const float BikeDownForce = 12.5f;                   // m/s^2: speed-scaled normal load so lean-limited turns clear tight curves
        const float BikeTopSpeed = 30f;                      // m/s: matches Classic top speed so lap times stay within 6%
        const float BikeEnginePower = 26f;                   // m/s^2: matches Classic acceleration off the line and out of corners
        const float BikeBrakePower = 30f;                    // m/s^2: strong braking for late corner entry and fork dive
        const float BikeReversePower = 10f;                  // m/s^2: paddling reverse speed for unsticking from walls
        const float BikeTurnSpeed = 128f;                    // deg/s: low-speed steering rate and target cornering authority
        const float BikeRollingDrag = 1.4f;                  // m/s^2: coasting drag matching Classic baseline
        const float BikeGrip = 9f;                           // 1/s: baseline lateral grip exposed on CarController fields
        const float BikeDriftGrip = 2.4f;                    // 1/s: baseline drift grip exposed on CarController fields
        const float BikeSurfaceGripBiasVal = 0.88f;          // unitless: two contact patches feel surface changes sooner
        const float BikeSoftLimiterGain = 3.0f;              // 1/s: smooth over-speed pull-back matching Classic feel
        const float BikeFrozenDrag = 14f;                    // m/s^2: hard stop deceleration while frozen
        const float BikeRestSpeedThreshold = 1.5f;           // m/s: below this with no throttle, settle sideways creep and yaw
        const float BikeRestDampRate = 6f;                   // 1/s: standstill settling rate on sloped roads
        const float BikeRearBoxCornerY = 0.325f;             // m: bottom-rear Y of Bike BoxCollider for wheelie tail clearance
        const float BikeRearBoxCornerZ = -1.625f;            // m: bottom-rear Z of Bike BoxCollider for wheelie tail clearance
        const float BikeWheelieClearanceTarget = 0.08f;      // m: minimum rear collider clearance above road during deep wheelies
        const float BikeWheelieClearanceSpring = 90f;        // 1/s^2: soft lift spring preventing tail scrape at 38 deg wheelie
        const float BikeWheelieClearanceDamper = 10f;        // 1/s: damping on wheelie clearance lift to prevent bounce
        const float BikeWheelieClearanceMaxAccel = 18f;      // m/s^2: clamp on wheelie tail-clearance vertical acceleration
        const float BikeMaxSuspTangentialFix = 25f;          // m/s^2: clamp cancelling bogus backward pull from tilted ray springs
        const float BikeLandingAbsorbTime = 0.18f;           // s: post-touchdown window suppressing upward rebound bounce
        const float BikeMaxLandingRebound = 0.35f;           // m/s: max upward speed along road normal right after landing
        const float BikeCrestLoadRefAccel = 12f;             // m/s^2: spring accel reference below which bike gets light over crests
        const float BikeLoadSmoothRate = 12f;                // 1/s: low-pass smoothing on suspension load ratio to filter ray noise

        // ---- Lean, roll-in and counter-steer constants ------------------------------------
        const float BikeBaseMu = 1.20f;                      // unitless: peak asphalt friction (atan(1.20) = 50.2 deg)
        const float BikeLooseLeanDragPenalty = 0.65f;        // unitless: loose-soil sinkage lowers dirt lean to ~39 deg, keeps ice ~22 deg
        const float BikeMinSurfaceMu = 0.22f;                // unitless: minimum grip floor so icy/oily surfaces stay finite
        const float BikeSlipperyGripScale = 0.48f;           // unitless: friction multiplier during oil-slick or puddle SlipperyTimer
        const float BikeNoAssistOverleanScale = 1.12f;       // unitless: lets assist 0 lean past grip limit to provoke rear step-out
        const float BikeFullAssistLeanMargin = 0.98f;        // unitless: keeps assist 1 safely inside the tyre grip limit
        const float BikeMaxPhysicalLeanDeg = 56f;            // deg: hard cap on grounded lean so tan(lean) stays well-behaved
        const float BikeRollInLowSpeedSec = 0.35f;           // s: low-speed 0-to-full roll-in duration (quick and flickable)
        const float BikeRollInTopSpeedSec = 0.60f;           // s: top-speed 0-to-full roll-in duration (gyroscopic inertia)
        const float BikeRollRiseOmegaFactor = 3.89f;         // unitless: critically damped 90% rise-time constant (omega = 3.89 / T)
        const float BikeRollDampingRatio = 1.0f;             // unitless: critical roll damping preventing AI or player weave
        const float BikeRollMaxAccelDeg = 1200f;             // deg/s^2: clamp on roll angular acceleration for step stability
        const float BikeRollRateScale = 0.62f;               // unitless: caps peak roll rate so quick left-right flicks cost time
        const float BikeLeanSpeedGateMin = 1.0f;             // m/s: speed below which the bike stands upright while parked/reversing
        const float BikeLeanSpeedGateSpan = 5.0f;            // m/s: speed span over which full lean angle unlocks from standstill
        const float BikeBankReferenceDeg = 50f;              // deg: reference angle for GetBikeBank so steer * rollDeg == _lean
        const float BikeCounterSteerDuration = 0.10f;        // s: initial tenth-second opposite handlebar push at turn-in
        const float BikeCounterSteerMaxDeg = 8.5f;           // deg: peak visual counter-steer bar angle during turn initiation
        const float BikeCounterSteerArmThreshold = 0.10f;    // unitless: steering deadzone re-arming counter-steer from straight
        const float BikeCounterSteerTriggerSteer = 0.18f;    // unitless: steering magnitude firing a fresh 0.10 s counter-steer pulse
        const float BikeLowSpeedBarMaxDeg = 28f;             // deg: direct handlebar steering angle at low speed
        const float BikeHighSpeedBarTrailDeg = 5f;           // deg: subtle steady-state handlebar angle into a clean fast corner
        const float BikeOppositeLockGain = 1.15f;            // unitless: opposite-lock handlebar multiplier from rear slip angle
        const float BikeBarAngleMaxDeg = 32f;                // deg: physical steering-stop clamp on visual BarAngleDeg
        const float BikeBarSmoothRate = 24f;                 // 1/s: responsive bar smoothing that preserves the 0.10 s counter-steer pulse

        // ---- Yaw, lateral grip, rear step-out and supermoto drift constants ---------------
        const float BikeYawBlendLowSpeed = 5.0f;             // m/s: below this speed yaw uses normal handlebar steering
        const float BikeYawBlendHighSpeed = 8.0f;            // m/s: above this speed yaw follows g_eff * tan(lean) / v
        const float BikeYawLowSpeedAuthSpan = 3.5f;          // m/s: ramp over which low-speed steering builds full authority
        const float BikeMaxYawRateRad = 3.2f;                // rad/s: safety clamp on commanded yaw rate
        const float BikeYawResponseGrounded = 12f;           // 1/s: yaw rate tracking stiffness on the ground
        const float BikeNormalLateralGrip = 11.5f;           // 1/s: lateral velocity scrub keeping the bike planted on its line
        const float BikeSlideLateralGrip = 3.2f;             // 1/s: relaxed lateral grip when rear steps out or supermoto drifting
        const float BikeContactLateralGripCap = 1.5f;        // 1/s: reduced grip during bike-to-bike bumps so racers separate cleanly
        const float BikeLateralStabilityCap = 0.45f;         // unitless: caps single-step lateral correction below half of |vLat|/dt
        const float BikeMaxLateralAccel = 60f;               // m/s^2: safety clamp on lateral tyre acceleration
        const float BikeDriveGripWeight = 0.46f;             // unitless: rear drive share in friction circle (gas + lean steps rear out)
        const float BikeSlideSpeedScrub = 6.5f;              // m/s^2: forward speed scrubbed by a sliding rear tyre
        const float BikeDriftYawBonusDeg = 34f;              // deg/s: supermoto backing-in yaw bonus when holding drift button
        const float BikeDriftLeanScale = 0.84f;              // unitless: supermoto posture keeps chassis slightly more upright while sliding
        const float BikeMaxSlipAngleNoAssistDeg = 34f;       // deg: generous slip ceiling at assist 0 before yaw stabilization steps in
        const float BikeMaxSlipAngleFullAssistDeg = 20f;     // deg: tight slip ceiling at assist 1 so rivals never spin out
        const float BikeSlipAssistGain = 4.5f;               // 1/s: yaw restoring gain when body slip exceeds assist ceiling
        const float BikeNaturalDriftEnterSlipDeg = 10.5f;    // deg: rear slip threshold entering natural step-out (IsDrifting = true)
        const float BikeNaturalDriftExitSlipDeg = 6.5f;      // deg: hysteresis threshold exiting natural rear step-out
        const float BikeMinDriftSpeed = 6.0f;                // m/s: minimum forward speed for drifting and skid marks
        const float BikeRollLevelGain = 18f;                 // 1/s: Rigidbody roll-zeroing gain (18 * 0.02 = 0.36 < 1, no overshoot)
        const float BikeMaxRollFixRateRad = 8.0f;            // rad/s: clamp on Rigidbody roll-leveling angular speed

        // ---- Pitch, wheelie, stoppie, air whip and backflip constants ---------------------
        const float BikeWheelieBalanceDeg = 38f;             // deg: physical gravity balance point of a wheelie above the road
        const float BikeMaxWheelieNoAssistDeg = 42f;         // deg: soft wheelie cap at assist 0 (reaches and balances past 38 deg)
        const float BikeMaxWheelieFullAssistDeg = 20.5f;     // deg: wheelie cap at assist 1 (strictly below 22 deg per spec)
        const float BikeWheelieSoftMarginDeg = 7f;           // deg: progressive rider-forward cushion below max wheelie ceiling
        const float BikeWheelieLimitSpring = 40f;            // 1/s^2: rider-forward pitch restoring spring inside wheelie cushion
        const float BikeGravityPitchAccel = 150f;            // deg/s^2: resting nose-down gravity pitch torque at 0 deg
        const float BikeBaseDrivePitchAccel = 190f;          // deg/s^2: front-lifting pitch torque under full throttle
        const float BikeBoostPitchAccel = 135f;              // deg/s^2: extra boost pitch torque (8-14 deg wheelie exiting corners)
        const float BikeAeroPitchStiffness = 13f;            // deg/s^2 per deg: aero nose-down gradient at top speed
        const float BikeWheelieLeanAtten = 0.32f;            // unitless: fraction of wheelie lift shed at 50 deg lean
        const float BikeBrakePitchAccel = 480f;              // deg/s^2: nose-dive torque under full braking for fork dive and stoppie
        const float BikeForkPitchSpring = 42f;               // 1/s^2: front fork angular spring resisting dive and tracking ramps
        const float BikeForkPitchDamping = 12.5f;            // 1/s: near-critical fork damping (2*sqrt(42) = 12.96) for ramp tracking
        const float BikeWheeliePitchDamping = 8.0f;          // 1/s: smooth pitch rate damping during wheelies
        const float BikeMaxStoppieNoAssistDeg = -17f;        // deg: deepest rear-wheel-lift stoppie under hard braking at assist 0
        const float BikeMaxStoppieFullAssistDeg = -10f;      // deg: gentle fork dive limit at full assist
        const float BikeLandForkDiveGain = 22f;              // deg/s per m/s: fork-compression nose dip on touchdown
        const float BikeMaxLandForkDiveRate = 160f;          // deg/s: cap on touchdown fork-dive impulse
        const float BikeAirPitchRateDeg = 125f;              // deg/s: manual air pitch rate from gas (nose up) or brake (nose down)
        const float BikeBackflipRateDeg = 330f;              // deg/s: full backflip spin rate holding gas + drift in air
        const float BikeAirPitchAccelDeg = 1100f;            // deg/s^2: crisp air pitch acceleration for ramps and flips
        const float BikeAirPitchMaxRateDeg = 400f;           // deg/s: clamp on pitch rate for integration safety
        const float BikeAirNormalPitchCapFull = 22f;         // deg: keeps full assist holding gas over jumps from accidentally flipping
        const float BikeAirNormalPitchCapMid = 36f;          // deg: playful air nose-up limit at assist 0.7 without accidental flips
        const float BikeAirWhipMaxDeg = 55f;                 // deg: maximum mid-air roll angle for style whips
        const float BikeAirWhipRateDeg = 200f;               // deg/s: responsiveness of rolling into a mid-air whip
        const float BikeWhipStraightenMaxRateDeg = 340f;     // deg/s: assist straightening rate pulling whip flat before touchdown
        const float BikeAirPlainSteerMaxDeg = 10f;           // deg: max yaw offset from flight direction for plain air steering
        const float BikeAirSpinRateRad = 5.5f;               // rad/s: manual player air spin rate holding handbrake + steer
        const float BikeTouchdownAbsorbDeg = 12f;            // deg: landing heading error absorbed cleanly without a slide
        const float BikeTouchdownAbsorbSec = 0.24f;          // s: post-touchdown slip-absorption window
        const float BikeTouchdownAbsorbRate = 18f;           // 1/s: lateral-to-forward velocity alignment rate on clean landing
        const float BikeAirForwardControl = 3.0f;            // m/s^2: light mid-air throttle nudge matching Classic jump feel
        const float BikeAirProbeMaxDist = 18f;               // m: downward ground probe distance for air landing assist
        const float BikeFlipFinishMinAccumDeg = 150f;        // deg: rotation past which assist finishes the flip forward to wheels-down
        const float BikeFlipSecondJumpMinTime = 1.05f;       // s: remaining air time required to allow starting a second backflip

        // ---- Landing crash, wall hit and tumble recovery constants ------------------------
        const float BikeCrashAngleNoAssistDeg = 55f;         // deg: landing off-angle throwing the rider at assist 0
        const float BikeCrashAngleFullAssistDeg = 80f;       // deg: widened landing off-angle tolerance at assist 1
        const float BikeCrashAngleMaxUpgradedDeg = 88f;      // deg: upper cap so genuinely inverted landings still tumble
        const float BikeCrashMinAirTime = 0.22f;             // s: minimum airborne time before touchdown can throw the rider
        const float BikeWallCrashSpeed = 13.0f;              // m/s: head-on static wall closing speed throwing the rider
        const float BikeWallHeadOnDot = 0.65f;               // unitless: forward-to-wall-normal alignment separating head-on hits from grazes
        const float BikeWallMaxNormalY = 0.45f;              // unitless: ignores road/ramp normals so only vertical walls trigger wall crashes
        const float BikeTumbleDuration = 1.6f;               // s: slide duration with no control after rider is thrown
        const float BikeTumbleDrag = 10.5f;                  // m/s^2: strong ground sliding drag during tumble
        const float BikeTumbleSideLeanDeg = 78f;             // deg: visual laid-down lean angle while bike slides on its side
        const float BikeTumbleRecoverSpeedFrac = 0.40f;      // unitless: recovery speed share (>= 35% of pre-crash speed per spec)
        const float BikeTumbleRecoverMinSpeed = 7.0f;        // m/s: minimum rolling speed after standing back up
        const float BikeTumbleGhostSeconds = 2.0f;           // s: post-recovery ghost protection duration
        const float BikeRivalTumbleCooldown = 20.0f;         // s: minimum interval between tumbles for AI rivals

        // ---- Stick wheelie ride & height hold constants (player UseLean only) -------------
        const float BikeWheelieRideStartDeg = 1.5f;          // deg: pitch where rear-tyre wheelie support begins blending in
        const float BikeWheelieRideFullDeg = 5.0f;           // deg: pitch where rear-tyre wheelie support replaces ray springs
        const float BikeRearTyreRadius = 0.62f;              // m: rear tyre radius for wheelie road-contact geometry
        const float BikeRearAxleOffsetZ = 1.18f;             // m: rear axle distance behind bike origin
        const float BikeWheelieRideContactBias = 0.03f;      // m: slight tyre squash keeping rear contact patch planted
        const float BikeWheelieRideSpring = 300f;            // 1/s^2: vertical position spring holding rear tyre on the road
        const float BikeWheelieRideDamper = 26f;             // 1/s: vertical velocity damping on wheelie rear-tyre support
        const float BikeWheelieRideMaxAccel = 70f;           // m/s^2: clamp on wheelie rear-tyre vertical acceleration
        const float BikeLeanPushPitchAccel = 300f;           // deg/s^2: nose-down weight added when pushing stick forward
        const float BikeLeanPushSpeedRef = 5f;               // m/s: speed where forward stick lean reaches full authority
        const float BikeLeanHoldMaxNoAssistDeg = 34f;        // deg: target wheelie angle at assist 0 when pulling full back
        const float BikeLeanHoldMaxFullAssistDeg = 18f;      // deg: target wheelie angle at assist 1 when pulling full back
        const float BikeLeanHoldTopSpeedScale = 0.85f;       // unitless: gentle wheelie angle taper at top speed
        const float BikeLeanHoldMinSpeed = 1.5f;             // m/s: minimum speed before stick pull lifts the front wheel
        const float BikeLeanHoldSpeedSpan = 6f;              // m/s: speed span over which stick wheelie height ramps in
        const float BikeLeanHoldSpring = 36f;                // 1/s^2: pitch-angle spring holding rider-selected wheelie height
        const float BikeLeanHoldDamper = 11f;                // 1/s: pitch-rate damping for smooth wheelie rise and hold
        const float BikeLeanHoldBlendSpan = 0.15f;           // unitless: stick pull span blending from natural pitch to height hold

        /// <summary>Visual handlebar steering angle in degrees (right positive), including counter-steer and opposite lock.</summary>
        public float BarAngleDeg { get; private set; }

        // ---- Per-instance bike physics state (deterministic, zero-alloc) ------------------
        float _lean;
        float _leanRate;
        float _pitchRateDeg;
        float _wheelieRide;
        float _wheelieSupport;   // m/s^2 with which the rear tyre carried the bike in the last step of a wheelie
        float _slopePitchSmoothDeg;
        float _steerTurnSide;
        float _counterSteerTimer;
        float _counterSteerDir;
        bool _rearSliding;
        bool _wasGroundedBike = true;
        float _bikeAirTime;
        float _preLandDownSpeed;
        float _landingAbsorbTimer;
        float _bikeTouchdownTimer;
        float _airPitchAccumDeg;
        bool _backflipActive;
        float _smoothedLoadRatio = 1f;
        float _tumbleSavedSpeed;
        float _tumbleSlideLeanSign = 1f;
        float _rivalTumbleCooldown;
        readonly RaycastHit[] _airGroundHits = new RaycastHit[4];

        bool BikeOwnsUprighting()
        {
            return true;
        }

        Vector3[] BuildBikeSprings()
        {
            // Two-wheelers ride on a narrow diamond: front (0) and rear (1) carry wheel FX and
            // pitch contact patches, while side outriggers (2, 3) keep the upright collider stable.
            return new[]
            {
                new Vector3( 0.00f, RideHeight,  1.20f),
                new Vector3( 0.00f, RideHeight, -1.10f),
                new Vector3(-0.42f, RideHeight,  0.05f),
                new Vector3( 0.42f, RideHeight,  0.05f)
            };
        }

        void ConfigureBike()
        {
            // Real motorbike baseline tuned to stay within 6% of Classic speed and lap times.
            RideHeight = BikeRideHeight;
            SuspensionTravel = BikeSuspensionTravel;
            SpringStrength = BikeSpringStrength;
            SpringDamper = BikeSpringDamper;
            DownForce = BikeDownForce;
            Grip = BikeGrip;
            DriftGrip = BikeDriftGrip;
            TurnSpeed = BikeTurnSpeed;
            TopSpeed = BikeTopSpeed;
            EnginePower = BikeEnginePower;
            BrakePower = BikeBrakePower;
            ReversePower = BikeReversePower;
            RollingDrag = BikeRollingDrag;
            ResetBikeState();
        }

        void GetBikeSteeringAuthority(out float authority, out float response)
        {
            authority = Mathf.Clamp01(Mathf.Abs(ForwardSpeed) / 4f);
            response = 14f;
        }

        float BikeSelfLevelStrength()
        {
            return 9f;
        }

        float BikeSurfaceGripBias()
        {
            return BikeSurfaceGripBiasVal;
        }

        void GetBikeBank(out float steer, out float rollDeg)
        {
            // Driven directly from physical lean state (_lean, right positive). Visual.Root sits
            // at local y = 0, so CarVisual.ApplyBank rolls the bike around the tyre contact line.
            rollDeg = BikeBankReferenceDeg;
            steer = _lean / BikeBankReferenceDeg;
        }

        /// <summary>Per-step bike physics hook (unused while <see cref="BikeOwnsDynamics"/> is true).</summary>
        void StepBike(float dt)
        {
        }

        /// <summary>Real motorbike dynamics: physical lean, grip-limited cornering, wheelies, whips, flips and tumbles.</summary>
        void StepBikeDynamics(float dt)
        {
            if (Body == null || dt <= 1e-6f) return;

            // Manage per-axis angular damping ourselves so air flips and wheelies never fight Rigidbody damping.
            if (Body.angularDamping != 0f)
                Body.angularDamping = 0f;

            if (_rivalTumbleCooldown > 0f)
                _rivalTumbleCooldown = Mathf.Max(0f, _rivalTumbleCooldown - dt);
            if (_landingAbsorbTimer > 0f)
                _landingAbsorbTimer = Mathf.Max(0f, _landingAbsorbTimer - dt);

            float assist = Mathf.Clamp01(AssistStrength);
            ComputeBikeBasis(out Vector3 rightFlat, out Vector3 horizFwd, out float worldPitchDeg);

            Vector3 instantNormal;
            float slopePitchDeg = ComputeBikeSlopePitch(horizFwd, out instantNormal);

            // Track smooth slope reference so PitchDeg reads 0 flat on hills yet stays continuous into air flips.
            float slopeBlend = IsGrounded ? Mathf.Clamp01(14f * dt) : Mathf.Clamp01(4f * dt);
            float targetSlopeRef = IsGrounded ? slopePitchDeg : 0f;
            _slopePitchSmoothDeg = Mathf.Lerp(_slopePitchSmoothDeg, targetSlopeRef, slopeBlend);

            float relPitchDeg = Mathf.DeltaAngle(slopePitchDeg, worldPitchDeg);

            // Cancel raw ApplySuspension roll/pitch torque and tilted-spring backward brake force;
            // we replace pitch torque with physical wheelie/fork dynamics and keep roll upright.
            float totalSpringAccel;
            CancelBikeSuspensionTorqueAndTangential(instantNormal, relPitchDeg, out totalSpringAccel);

            // ---- Active tumble state ---------------------------------------------------------
            if (IsTumbling)
            {
                StepBikeTumble(dt, rightFlat, worldPitchDeg, slopePitchDeg, instantNormal);
                _wasGroundedBike = IsGrounded;
                return;
            }

            // ---- Touchdown detection & landing crash check -----------------------------------
            if (IsGrounded)
            {
                if (!_wasGroundedBike)
                {
                    bool crashedOnLanding = false;
                    if (_bikeAirTime >= BikeCrashMinAirTime && !IsGhost && (IsPlayer || _rivalTumbleCooldown <= 0f))
                    {
                        float pitchErr = Mathf.Abs(Mathf.DeltaAngle(slopePitchDeg, worldPitchDeg));
                        float leanErr = Mathf.Abs(_lean);
                        float offAngle = Mathf.Max(pitchErr, leanErr);
                        float crashLimit = BikeLandingCrashLimitDeg(assist);
                        if (offAngle > crashLimit)
                        {
                            StartBikeTumble(Mathf.Max(_lastVelocity.magnitude, Body.linearVelocity.magnitude));
                            crashedOnLanding = true;
                        }
                    }

                    if (!crashedOnLanding)
                    {
                        if (_bikeAirTime > 0.08f)
                            _bikeTouchdownTimer = BikeTouchdownAbsorbSec;

                        if (_bikeAirTime > 0.14f)
                        {
                            _landingAbsorbTimer = BikeLandingAbsorbTime;
                            // Plush front fork dive proportional to vertical impact speed (softened by Springs/Forks upgrade).
                            float landScale = UpgradeEffects.Landing > 0f ? UpgradeEffects.Landing : 1f;
                            float diveRate = Mathf.Clamp(_preLandDownSpeed * BikeLandForkDiveGain * landScale, 0f, BikeMaxLandForkDiveRate);
                            _pitchRateDeg -= diveRate;
                        }
                    }

                    _bikeAirTime = 0f;
                    _preLandDownSpeed = 0f;
                    _airPitchAccumDeg = 0f;
                    _backflipActive = false;

                    if (crashedOnLanding)
                    {
                        StepBikeTumble(dt, rightFlat, worldPitchDeg, slopePitchDeg, instantNormal);
                        _wasGroundedBike = true;
                        return;
                    }
                }

                // If somehow flipped onto the lid while grounded (e.g. from an explosion), tumble or right cleanly.
                if (Vector3.Dot(transform.up, Vector3.up) < 0.35f)
                {
                    if (!IsGhost && (IsPlayer || _rivalTumbleCooldown <= 0f))
                    {
                        StartBikeTumble(Mathf.Max(_lastVelocity.magnitude, Body.linearVelocity.magnitude));
                        StepBikeTumble(dt, rightFlat, worldPitchDeg, slopePitchDeg, instantNormal);
                        _wasGroundedBike = true;
                        return;
                    }
                }
            }
            else
            {
                _bikeAirTime += dt;
                float downSpd = -Body.linearVelocity.y;
                if (downSpd > _preLandDownSpeed) _preLandDownSpeed = downSpd;
            }

            // ---- Inputs ----------------------------------------------------------------------
            bool canControl = ControlsEnabled && !Frozen;
            float rawThrottle = canControl ? Mathf.Clamp(Input.Throttle, -1f, 1f) : 0f;
            float rawSteer = canControl ? ImpactSteer(Mathf.Clamp(Input.Steer, -1f, 1f)) : 0f;
            bool handbrake = canControl && Input.Handbrake;

            float speedCap = TopSpeed * SpeedMultiplier();

            // ---- Grounded vs Airborne branch -------------------------------------------------
            if (IsGrounded)
            {
                StepBikeGrounded(
                    dt, assist, rawThrottle, rawSteer, handbrake, speedCap,
                    rightFlat, horizFwd, instantNormal, relPitchDeg, totalSpringAccel);
            }
            else
            {
                StepBikeAirborne(
                    dt, assist, rawThrottle, rawSteer, handbrake,
                    rightFlat, horizFwd, worldPitchDeg);
            }

            // Publish telemetry.
            LeanDeg = _lean;
            PitchDeg = Mathf.DeltaAngle(_slopePitchSmoothDeg, worldPitchDeg);
            _wasGroundedBike = IsGrounded;
        }

        void StepBikeGrounded(
            float dt, float assist, float throttle, float steer, bool handbrake,
            float speedCap,
            Vector3 rightFlat, Vector3 horizFwd, Vector3 instantNormal,
            float relPitchDeg, float totalSpringAccel)
        {
            // 1. Road-plane basis and true road speed (stays accurate even during a 38-deg wheelie).
            Vector3 driveDir = Vector3.ProjectOnPlane(horizFwd, instantNormal);
            if (driveDir.sqrMagnitude < 1e-4f) driveDir = horizFwd;
            else driveDir.Normalize();

            Vector3 sideDir = Vector3.Cross(instantNormal, driveDir);
            if (sideDir.sqrMagnitude < 1e-4f) sideDir = rightFlat;
            else sideDir.Normalize();

            float planarFwd = Vector3.Dot(Body.linearVelocity, driveDir);
            float planarLat = Vector3.Dot(Body.linearVelocity, sideDir);
            float absFwd = Mathf.Abs(planarFwd);

            // Absorb up to 12 deg of touchdown heading error cleanly into forward travel without sliding.
            float touchdownAbsorb = 0f;
            if (_bikeTouchdownTimer > 0f)
            {
                _bikeTouchdownTimer = Mathf.Max(0f, _bikeTouchdownTimer - dt);
                if (!handbrake && SpinTimer <= 0f && planarFwd > 2.5f)
                {
                    float touchSlipDeg = Mathf.Abs(Mathf.Atan2(planarLat, Mathf.Max(absFwd, 2.0f))) * Mathf.Rad2Deg;
                    if (touchSlipDeg <= BikeTouchdownAbsorbDeg + 3f)
                    {
                        touchdownAbsorb = Mathf.Clamp01((BikeTouchdownAbsorbDeg + 3f - touchSlipDeg) / 3f);
                        float planarSq = planarFwd * planarFwd + planarLat * planarLat;
                        if (planarSq > 4f && Mathf.Abs(planarLat) > 0.02f)
                        {
                            float keep = Mathf.Exp(-BikeTouchdownAbsorbRate * touchdownAbsorb * dt);
                            float newLat = planarLat * keep;
                            float newFwd = Mathf.Sign(planarFwd) * Mathf.Sqrt(Mathf.Max(0f, planarSq - newLat * newLat));
                            Vector3 velNow = Body.linearVelocity;
                            velNow += driveDir * (newFwd - planarFwd) + sideDir * (newLat - planarLat);
                            Body.linearVelocity = velNow;
                            planarFwd = newFwd;
                            planarLat = newLat;
                            absFwd = Mathf.Abs(planarFwd);
                        }
                    }
                }
            }

            float speedFactor = Mathf.Clamp01(absFwd / Mathf.Max(1f, TopSpeed));

            // 2. Crest lightness and speed-scaled downforce.
            float carried = _wheelieRide > 0f ? totalSpringAccel + _wheelieSupport : totalSpringAccel;
            float crestFactor = Mathf.Clamp01(carried / BikeCrestLoadRefAccel);
            if (!_wheelGrounded[0] && !_wheelGrounded[1]) crestFactor = 0f;
            float baseDownforce = DownForce * (0.55f + 0.85f * speedFactor);
            float appliedDownforce = baseDownforce * Mathf.Lerp(0.15f, 1.0f, crestFactor);

            if (appliedDownforce > 0.01f)
                Body.AddForce(-instantNormal * appliedDownforce, ForceMode.Acceleration);

            ApplyWheelieRide(relPitchDeg, instantNormal, appliedDownforce);

            // Prevent rebound bounce right after jump landing.
            if (_landingAbsorbTimer > 0f && instantNormal.y > 0.88f)
            {
                Vector3 velNow = Body.linearVelocity;
                float normVel = Vector3.Dot(velNow, instantNormal);
                if (normVel > BikeMaxLandingRebound)
                {
                    velNow -= instantNormal * (normVel - BikeMaxLandingRebound);
                    Body.linearVelocity = velNow;
                }
            }

            // Effective normal acceleration (g + downforce) couples lean to turn rate at game scale.
            float gEff = BikeGravity + baseDownforce;
            if (_wheelieRide > 0f) totalSpringAccel = Mathf.Lerp(totalSpringAccel, gEff, _wheelieRide);
            float instLoadRatio = Mathf.Clamp(totalSpringAccel / Mathf.Max(4f, gEff), 0.35f, 1.30f);
            _smoothedLoadRatio = Mathf.Lerp(_smoothedLoadRatio, instLoadRatio, Mathf.Clamp01(BikeLoadSmoothRate * dt));

            // 3. Surface grip and grip-limited lean angle: atan(mu * surfaceGrip).
            SampleBikeSurfaceGrip(out float muSurface, out float surfaceGrip);
            float gripLeanLimitDeg = Mathf.Atan(muSurface) * Mathf.Rad2Deg;

            bool supermotoDrift = handbrake && planarFwd > BikeMinDriftSpeed
                               && (Mathf.Abs(steer) > 0.15f || Mathf.Abs(_lean) > 10f);

            // 4. Lean target from steering: enough for the turn requested, limited by tyre grip.
            float leanSpeedGate = Mathf.Clamp01((planarFwd - BikeLeanSpeedGateMin) / BikeLeanSpeedGateSpan);
            float askYawRate = steer * (TurnSpeed * Mathf.Deg2Rad) * (1f - 0.32f * speedFactor);
            float wheelieTurnScale = 1f;
            if (IsPlayer && Input.UseLean && relPitchDeg > 6f)
            {
                wheelieTurnScale = Mathf.Lerp(1f, 0.62f, Mathf.InverseLerp(6f, 22f, relPitchDeg));
                askYawRate *= wheelieTurnScale;
            }
            float leanAskDeg = Mathf.Atan((askYawRate * Mathf.Max(planarFwd, 0f)) / Mathf.Max(4f, gEff)) * Mathf.Rad2Deg;

            float assistLeanFactor = Mathf.Lerp(BikeNoAssistOverleanScale, BikeFullAssistLeanMargin, assist);
            float maxCmdLeanDeg = Mathf.Min(BikeMaxPhysicalLeanDeg, gripLeanLimitDeg * assistLeanFactor);
            if (supermotoDrift) maxCmdLeanDeg *= BikeDriftLeanScale;

            float leanTarget = Mathf.Clamp(leanAskDeg, -maxCmdLeanDeg, maxCmdLeanDeg) * leanSpeedGate;
            // The chassis controller owns roll and yaw. Let a loaded rear tyre
            // step out, then let the rider steer the bike back underneath them.
            if (_impactLeft > 0)
                leanTarget = Mathf.Clamp(leanTarget - SideLoad * 15 * leanSpeedGate, -BikeMaxPhysicalLeanDeg, BikeMaxPhysicalLeanDeg);
            if (SpinTimer > 0f) leanTarget *= 0.35f;

            // Critically damped second-order roll-in: 0.35 s at low speed, 0.60 s at top speed.
            float rollTime = Mathf.Lerp(BikeRollInLowSpeedSec, BikeRollInTopSpeedSec, speedFactor);
            float rollOmega = BikeRollRiseOmegaFactor / Mathf.Max(0.10f, rollTime);
            float maxRollRate = Mathf.Max(65f, gripLeanLimitDeg / (rollTime * BikeRollRateScale));

            float rollAccel = rollOmega * rollOmega * (leanTarget - _lean)
                            - 2f * BikeRollDampingRatio * rollOmega * _leanRate;
            rollAccel = Mathf.Clamp(rollAccel, -BikeRollMaxAccelDeg, BikeRollMaxAccelDeg);

            _leanRate += rollAccel * dt;
            _leanRate = Mathf.Clamp(_leanRate, -maxRollRate, maxRollRate);
            _lean += _leanRate * dt;
            _lean = Mathf.Clamp(_lean, -BikeMaxPhysicalLeanDeg, BikeMaxPhysicalLeanDeg);

            // 5. Longitudinal acceleration (engine, brake, reverse, soft speed limiter).
            float appliedDriveAccel = 0f;
            float brakeDemand = 0f;

            if (Frozen)
            {
                float sign = Mathf.Clamp(planarFwd / 0.25f, -1f, 1f);
                Body.AddForce(-driveDir * (sign * BikeFrozenDrag), ForceMode.Acceleration);
            }
            else if (throttle > 0.01f)
            {
                if (planarFwd < speedCap)
                {
                    appliedDriveAccel = throttle * EnginePower * PowerMultiplier();
                    Body.AddForce(driveDir * appliedDriveAccel, ForceMode.Acceleration);
                }
            }
            else if (throttle < -0.01f)
            {
                if (planarFwd > 0.5f)
                {
                    brakeDemand = -throttle;
                    float brakeAccel = BrakePower * brakeDemand;
                    Body.AddForce(-driveDir * brakeAccel, ForceMode.Acceleration);
                }
                else if (planarFwd > -speedCap * 0.45f)
                {
                    Body.AddForce(driveDir * (throttle * ReversePower), ForceMode.Acceleration);
                }
            }

            // Soft speed limiter so boosts punch hard without running away.
            if (planarFwd > speedCap)
            {
                float over = planarFwd - speedCap;
                Body.AddForce(-driveDir * (over * BikeSoftLimiterGain), ForceMode.Acceleration);
            }

            // Rolling, loose-surface and off-road drag matching Classic baseline.
            bool coasting = Mathf.Abs(throttle) < 0.01f || Frozen;
            float dragDecel = 0f;
            if (coasting)
                dragDecel += RollingDrag * Surface.Drag;
            else if (Surface.Drag > 1f)
                dragDecel += (Surface.Drag - 1f) * 1.6f;
            if (_offRoadDrag > 0f)
                dragDecel += _offRoadDrag;

            if (dragDecel > 0f && absFwd > 0.02f)
            {
                float sign = Mathf.Clamp(planarFwd / 0.25f, -1f, 1f);
                float clampedDrag = Mathf.Min(dragDecel, absFwd / dt);
                Body.AddForce(-driveDir * (sign * clampedDrag), ForceMode.Acceleration);
            }

            // 6. Friction circle: throttle + lean + bump load check for rear step-out.
            float tanLean = Mathf.Tan(Mathf.Clamp(_lean, -BikeMaxPhysicalLeanDeg, BikeMaxPhysicalLeanDeg) * Mathf.Deg2Rad);
            float latDemand = Mathf.Abs(tanLean);
            float cornerFactor = Mathf.Clamp01(latDemand / Mathf.Max(0.25f, muSurface));

            // Traction control trims longitudinal slip demand in corners as assist increases.
            float tcScale = 1f - 0.72f * assist * cornerFactor;
            float lonDemand = (appliedDriveAccel / Mathf.Max(4f, gEff)) * BikeDriveGripWeight * tcScale;
            float bumpLoad = Mathf.Lerp(1f, _smoothedLoadRatio, 1f - 0.55f * assist);
            float muCapacity = Mathf.Max(BikeMinSurfaceMu, muSurface * bumpLoad);

            float totalDemand = Mathf.Sqrt(latDemand * latDemand + lonDemand * lonDemand);
            float gripUseRear = totalDemand / muCapacity;
            float gripUseFront = latDemand / muCapacity;

            GripUseRear = Mathf.Clamp01(gripUseRear);
            GripUseFront = Mathf.Clamp01(gripUseFront);

            float slipRad = Mathf.Atan2(planarLat, Mathf.Max(absFwd, 2.0f));
            float slipDeg = slipRad * Mathf.Rad2Deg;
            float absSlipDeg = Mathf.Abs(slipDeg);
            SlipRearDeg = slipDeg;
            SlipFrontDeg = slipDeg * 0.45f;

            // Natural rear step-out when grip demand exceeds capacity, recovering as throttle/lean eases.
            float excessGrip = Mathf.Max(0f, gripUseRear - 1.0f);
            bool canStepOut = planarFwd > BikeMinDriftSpeed && Mathf.Abs(_lean) > 10f && SpinTimer <= 0f && touchdownAbsorb <= 0.5f;
            if (!canStepOut)
            {
                _rearSliding = false;
            }
            else if (_rearSliding)
            {
                if (excessGrip <= 0.01f && absSlipDeg < BikeNaturalDriftExitSlipDeg)
                    _rearSliding = false;
            }
            else if (excessGrip > 0.04f || (absSlipDeg > BikeNaturalDriftEnterSlipDeg && gripUseRear > 0.94f))
            {
                _rearSliding = true;
            }

            bool sliding = supermotoDrift || _rearSliding;
            IsDrifting = sliding && planarFwd > BikeMinDriftSpeed;
            if (IsDrifting)
            {
                DriftCharge = Mathf.Clamp01(DriftCharge + DriftChargeRate * dt);
                if (OnDriftSparks != null) OnDriftSparks();
            }

            // 7. Yaw rate: g_eff * tan(lean) / v above 8 m/s, blending to normal steering below 5 m/s.
            float dirSign = planarFwd < -0.5f ? -1f : 1f;
            float lowAuth = Mathf.Clamp01(absFwd / BikeYawLowSpeedAuthSpan);
            float yawLow = steer * (TurnSpeed * Mathf.Deg2Rad) * lowAuth * dirSign;
            if (IsPlayer && Input.UseLean && relPitchDeg > 6f)
                yawLow *= wheelieTurnScale;

            float yawBike = (gEff * tanLean) / Mathf.Max(planarFwd, BikeYawBlendLowSpeed);
            float bikeBlend = Mathf.InverseLerp(BikeYawBlendLowSpeed, BikeYawBlendHighSpeed, planarFwd);
            float targetYaw = Mathf.Lerp(yawLow, yawBike, bikeBlend);
            if (Machine == MachineId.Snowmobile)
            {
                // Twin skis can carve before a bike could lean into the same turn.
                float skiYaw = yawLow * (1 - .47f*speedFactor);
                targetYaw = Mathf.Lerp(targetYaw,skiYaw,.26f*lowAuth);
            }

            // Supermoto drift backs the rear in cleanly; natural step-out adds mild oversteer kick.
            if (supermotoDrift)
            {
                float driftDir = Mathf.Abs(steer) > 0.1f ? Mathf.Sign(steer) : Mathf.Sign(_lean);
                float driftBonus = driftDir * (BikeDriftYawBonusDeg * Mathf.Deg2Rad) * (1f - 0.25f * speedFactor);
                targetYaw += driftBonus;
            }
            else if (_rearSliding && excessGrip > 0f)
            {
                float kick = Mathf.Sign(_lean) * Mathf.Clamp(excessGrip, 0f, 0.5f) * 0.45f * (1f - 0.65f * assist);
                targetYaw += kick;
            }

            // Slip-angle yaw stability so slides feel heroic without spinning uncontrollably.
            float maxSlipDeg = Mathf.Lerp(BikeMaxSlipAngleNoAssistDeg, BikeMaxSlipAngleFullAssistDeg, assist);
            if (absSlipDeg > maxSlipDeg && planarFwd > BikeYawBlendLowSpeed && SpinTimer <= 0f)
            {
                float overSlipRad = (absSlipDeg - maxSlipDeg) * Mathf.Deg2Rad;
                // Negative planarLat (tail swung left in a right turn) calls for negative yaw damping.
                targetYaw += Mathf.Sign(slipRad) * overSlipRad * BikeSlipAssistGain * (0.6f + 0.8f * assist);
            }

            if (_impactLeft > 0)
                targetYaw -= SideLoad * Mathf.Clamp01(planarFwd / 9) * .56f;
            targetYaw = Mathf.Clamp(targetYaw, -BikeMaxYawRateRad, BikeMaxYawRateRad);

            if (SpinTimer > 0f)
                targetYaw += _spinDirection * SpinStrength * Mathf.Clamp01(SpinTimer / 0.8f);

            float curYaw = Vector3.Dot(Body.angularVelocity, Vector3.up);
            float yawRateRad = Mathf.Lerp(curYaw, targetYaw, Mathf.Clamp01(BikeYawResponseGrounded * dt));

            // 8. Lateral tyre grip and speed scrub when sliding.
            float latGrip = BikeNormalLateralGrip * Mathf.Clamp(surfaceGrip, 0.35f, 1.15f);
            if (supermotoDrift)
            {
                latGrip = BikeSlideLateralGrip * Mathf.Clamp(Surface.DriftEase, 0.45f, 1.0f);
            }
            else if (_rearSliding)
            {
                float slideBlend = Mathf.Clamp01(excessGrip * 2.5f + Mathf.InverseLerp(8f, 22f, absSlipDeg) * 0.6f);
                latGrip = Mathf.Lerp(latGrip, BikeSlideLateralGrip, slideBlend);
            }
            if (SlipperyTimer > 0f) latGrip = Mathf.Min(latGrip, 3.2f);
            if (SpinTimer > 0f) latGrip = Mathf.Min(latGrip, 2.5f);
            if (_carContactTimer > 0f) latGrip = Mathf.Min(latGrip, BikeContactLateralGripCap);

            if (Machine == MachineId.Snowmobile && !sliding && SlipperyTimer <= 0 && SpinTimer <= 0)
                latGrip *= 1.12f;
            float rawLatAccel = -planarLat * latGrip;
            float stabCap = BikeLateralStabilityCap * Mathf.Abs(planarLat) / dt;
            float latAccel = Mathf.Clamp(rawLatAccel, -Mathf.Min(stabCap, BikeMaxLateralAccel), Mathf.Min(stabCap, BikeMaxLateralAccel));
            Body.AddForce(sideDir * latAccel, ForceMode.Acceleration);

            // Sliding tyres scrub forward speed; easing throttle or lean brings the rear back cleanly.
            if (sliding && absSlipDeg > 6f && planarFwd > 3f)
            {
                float scrub = BikeSlideSpeedScrub * Mathf.Sin(Mathf.Min(Mathf.Abs(slipRad), 0.7f));
                if (supermotoDrift) scrub *= 0.65f; // supermoto slides hold better corner exit momentum
                Body.AddForce(-driveDir * scrub, ForceMode.Acceleration);
            }

            // Settle standstill creep on slopes when parked.
            bool atRest = absFwd < BikeRestSpeedThreshold && Mathf.Abs(throttle) < 0.05f && SpinTimer <= 0f;
            if (atRest)
            {
                Vector3 localVel = transform.InverseTransformDirection(Body.linearVelocity);
                localVel.x = Mathf.Lerp(localVel.x, 0f, Mathf.Clamp01(BikeRestDampRate * dt));
                Body.linearVelocity = transform.TransformDirection(localVel);
                yawRateRad = Mathf.Lerp(yawRateRad, 0f, Mathf.Clamp01(BikeRestDampRate * dt));
            }

            // 9. Grounded pitch: wheelies (38 deg balance, < 22 full assist, 8-14 boost corner exit)
            //    and brake fork dive / mild stoppie.
            UpdateBikeGroundedPitch(
                dt, assist, throttle, brakeDemand, speedCap, planarFwd, speedFactor,
                relPitchDeg, instantNormal);

            // 10. Visual counter-steer and opposite lock handlebar angle.
            UpdateBikeCounterSteerAndBars(dt, steer, planarFwd, slipDeg, true, false);

            // 11. Apply upright roll-zeroed angular velocity (yaw around world up, pitch around right).
            ApplyBikeAngularVelocity(rightFlat, yawRateRad, _pitchRateDeg);
        }

        void ApplyWheelieRide(float relPitchDeg, Vector3 n, float downforce)
        {
            bool on = IsPlayer && Input.UseLean && _wheelGrounded[1];
            _wheelieRide = on ? Mathf.InverseLerp(BikeWheelieRideStartDeg, BikeWheelieRideFullDeg, relPitchDeg) : 0f;
            if (_wheelieRide <= 0f) return;

            // Height of the bike's origin over the road when the rear tyre just touches it.
            float r = relPitchDeg * Mathf.Deg2Rad;
            float c = Mathf.Cos(r);
            float s = Mathf.Sin(r);
            float size = transform.localScale.y;   // the Giant power-up grows the wheels too
            float want = (BikeRearTyreRadius * (1f - c) + BikeRearAxleOffsetZ * s - BikeWheelieRideContactBias) * size;
            float have = Vector3.Dot(transform.position - _wheelPoint[1], n);
            float wantRate = (BikeRearTyreRadius * s + BikeRearAxleOffsetZ * c) * size * _pitchRateDeg * Mathf.Deg2Rad;
            float rate = Vector3.Dot(Body.GetPointVelocity(transform.position), n);
            float a = (want - have) * BikeWheelieRideSpring
                    + (wantRate - rate) * BikeWheelieRideDamper
                    + BikeGravity * n.y
                    + downforce;
            _wheelieSupport = Mathf.Clamp(a, 0f, BikeWheelieRideMaxAccel) * _wheelieRide;
            Body.AddForce(n * _wheelieSupport, ForceMode.Acceleration);
        }

        void UpdateBikeGroundedPitch(
            float dt, float assist, float throttle, float brakeDemand,
            float speedCap, float planarFwd, float speedFactor,
            float relPitchDeg, Vector3 instantNormal)
        {
            // Keep rear collider corner clear during deep 30-38 deg wheelies so it never scrapes.
            if (!(IsPlayer && Input.UseLean))
                ApplyBikeWheelieClearance(relPitchDeg, instantNormal);

            float speedHeadroom = Mathf.Clamp01((speedCap - planarFwd) / 4.0f);
            float driveLoadFrac = throttle > 0.01f ? throttle * Mathf.Lerp(0.15f, 1.0f, speedHeadroom) : 0f;
            float speedTorqueCurve = Mathf.Lerp(1.05f, 0.72f, speedFactor);
            float leanAtten = 1f - BikeWheelieLeanAtten * Mathf.Clamp01(Mathf.Abs(_lean) / 50f);

            float boostActive = (BoostTimer > 0f && throttle > 0.1f) ? 1f : 0f;
            float driveTorque = (BikeBaseDrivePitchAccel + BikeBoostPitchAccel * boostActive)
                              * driveLoadFrac * speedTorqueCurve * leanAtten;

            float sinBal = Mathf.Sin(BikeWheelieBalanceDeg * Mathf.Deg2Rad);
            float clampedPitchForGrav = Mathf.Clamp(relPitchDeg, 0f, 75f);
            float staticWeightTorque = BikeGravityPitchAccel
                                     * (Mathf.Sin((BikeWheelieBalanceDeg - clampedPitchForGrav) * Mathf.Deg2Rad) / sinBal);

            float brakeScale = Mathf.Lerp(1.0f, 0.65f, assist) * Mathf.Clamp01(planarFwd / 6f);
            float brakeTorque = -brakeDemand * BikeBrakePitchAccel * brakeScale;

            if (IsPlayer && Input.UseLean && ControlsEnabled && !Frozen && Input.Lean < 0f)
            {
                float pushWeight = -Mathf.Clamp(Input.Lean, -1f, 0f) * BikeLeanPushPitchAccel * Mathf.Clamp01(planarFwd / BikeLeanPushSpeedRef);
                staticWeightTorque += pushWeight;
            }

            float pitchAccel;
            if (relPitchDeg <= 0f)
            {
                // Front wheel is on the road: fork spring tracks slopes/ramps and cushions braking dive.
                float liftOverWeight = Mathf.Max(0f, driveTorque - staticWeightTorque);
                float forkSpring = -relPitchDeg * BikeForkPitchSpring;
                float forkDamp = -_pitchRateDeg * BikeForkPitchDamping;
                pitchAccel = liftOverWeight + brakeTorque + forkSpring + forkDamp;
            }
            else
            {
                // Front wheel is lifted: gravity pulls toward 0 below 38 deg, balances at 38 deg,
                // while speed aero stabilizes corner-exit boost wheelies at 8-14 deg.
                float aeroDown = BikeAeroPitchStiffness * speedFactor * speedFactor * relPitchDeg;
                float damp = -_pitchRateDeg * BikeWheeliePitchDamping;
                pitchAccel = driveTorque - staticWeightTorque - aeroDown + brakeTorque + damp;
            }

            if (IsPlayer && Input.UseLean && ControlsEnabled && !Frozen && Input.Lean > 0f)
            {
                // Pulled back: the rider holds the front wheel at a height that follows the thumb.
                float lean = Mathf.Clamp01(Input.Lean);
                float top = Mathf.Lerp(BikeLeanHoldMaxNoAssistDeg, BikeLeanHoldMaxFullAssistDeg, assist)
                          * Mathf.Lerp(1f, BikeLeanHoldTopSpeedScale, speedFactor);
                float want = lean * top * Mathf.Clamp01((planarFwd - BikeLeanHoldMinSpeed) / BikeLeanHoldSpeedSpan);
                float hold = (want - relPitchDeg) * BikeLeanHoldSpring - _pitchRateDeg * BikeLeanHoldDamper;
                pitchAccel = Mathf.Lerp(pitchAccel, hold, Mathf.Clamp01(lean / BikeLeanHoldBlendSpan));
            }

            // Assist-scaled wheelie ceiling (below 22 deg at assist 1, reaches 38+ deg balance at assist 0).
            float maxWheelie = Mathf.Lerp(BikeMaxWheelieNoAssistDeg, BikeMaxWheelieFullAssistDeg, assist);
            float softStart = maxWheelie - BikeWheelieSoftMarginDeg;
            if (relPitchDeg > softStart)
            {
                float over = relPitchDeg - softStart;
                pitchAccel -= over * BikeWheelieLimitSpring;
                if (_pitchRateDeg > 0f) pitchAccel -= _pitchRateDeg * 8f;
            }

            // Stoppie floor under hard braking so the rear lifts a little without endo-ing.
            float minStoppie = Mathf.Lerp(BikeMaxStoppieNoAssistDeg, BikeMaxStoppieFullAssistDeg, assist);
            if (relPitchDeg < minStoppie + 3f)
            {
                float under = (minStoppie + 3f) - relPitchDeg;
                pitchAccel += under * 48f;
                if (_pitchRateDeg < 0f) pitchAccel -= _pitchRateDeg * 8f;
            }

            pitchAccel = Mathf.Clamp(pitchAccel, -BikeAirPitchAccelDeg, BikeAirPitchAccelDeg);
            _pitchRateDeg += pitchAccel * dt;

            if (relPitchDeg >= maxWheelie && _pitchRateDeg > 0f)
                _pitchRateDeg = 0f;
            if (relPitchDeg <= minStoppie && _pitchRateDeg < 0f)
                _pitchRateDeg = 0f;

            _pitchRateDeg = Mathf.Clamp(_pitchRateDeg, -BikeAirPitchMaxRateDeg, BikeAirPitchMaxRateDeg);
        }

        void StepBikeAirborne(
            float dt, float assist, float throttle, float steer, bool handbrake,
            Vector3 rightFlat, Vector3 horizFwd, float worldPitchDeg)
        {
            _wheelieRide = 0f;
            IsDrifting = false;
            _rearSliding = false;
            SlipFrontDeg = 0f;
            SlipRearDeg = 0f;
            GripUseFront = 0f;
            GripUseRear = 0f;

            // Light mid-air throttle nudge matching Classic jump feel.
            if (Mathf.Abs(throttle) > 0.01f)
                Body.AddForce(horizFwd * (throttle * BikeAirForwardControl), ForceMode.Acceleration);

            // Probe ground clearance below the bike (safe even while inverted during a backflip).
            bool hasGroundBelow = ProbeBikeGroundBelow(out float heightBelow, out Vector3 belowNormal);
            float vy = Body.linearVelocity.y;
            float timeToLand = 99f;
            if (hasGroundBelow)
            {
                float h = Mathf.Max(0f, heightBelow - 0.45f);
                float disc = vy * vy + 2f * BikeGravity * h;
                timeToLand = (vy + Mathf.Sqrt(Mathf.Max(0f, disc))) / BikeGravity;
            }

            // Catch upside-down ground impact where raycast springs along -transform.up point skyward.
            float belowSlope = hasGroundBelow
                ? Mathf.Asin(Mathf.Clamp(-Vector3.Dot(horizFwd, belowNormal), -0.85f, 0.85f)) * Mathf.Rad2Deg
                : 0f;

            if (hasGroundBelow && _bikeAirTime >= BikeCrashMinAirTime && heightBelow < 1.45f && vy <= 0.5f)
            {
                float pitchErr = Mathf.Abs(Mathf.DeltaAngle(belowSlope, worldPitchDeg));
                float offAngle = Mathf.Max(pitchErr, Mathf.Abs(_lean));
                float crashLimit = BikeLandingCrashLimitDeg(assist);
                if (offAngle > crashLimit)
                {
                    if (!IsGhost && (IsPlayer || _rivalTumbleCooldown <= 0f))
                    {
                        StartBikeTumble(Mathf.Max(_lastVelocity.magnitude, Body.linearVelocity.magnitude));
                        StepBikeTumble(dt, rightFlat, worldPitchDeg, belowSlope, belowNormal);
                        return;
                    }
                    // Ghosted or rival on 20 s tumble cooldown: right cleanly so it never stays inverted.
                    float rightErr = Mathf.DeltaAngle(worldPitchDeg, belowSlope);
                    _pitchRateDeg = Mathf.Clamp(rightErr * 6f, -320f, 320f);
                    _lean = Mathf.MoveTowards(_lean, 0f, BikeWhipStraightenMaxRateDeg * dt);
                    _leanRate = 0f;
                    ApplyBikeAngularVelocity(rightFlat, 0f, _pitchRateDeg);
                    return;
                }
            }

            // 1. Air pitch & full backflips (players only: gas + drift = up to 330 deg/s, or Lean when UseLean is set).
            float pitchInput = throttle;
            if (IsPlayer && Input.UseLean)
                pitchInput = ControlsEnabled && !Frozen ? Mathf.Clamp(Input.Lean, -1f, 1f) : 0f;
            bool wantsBackflip = IsPlayer && pitchInput > 0.35f && handbrake;
            bool wantsAirSpin = IsPlayer && handbrake && Mathf.Abs(steer) > 0.25f;
            if (wantsBackflip && _bikeAirTime > 0.03f)
                _backflipActive = true;

            float targetPitchRate = 0f;

            if (wantsBackflip)
            {
                // Full 330 deg/s backflip; assist finishes the turn cleanly onto wheels before landing.
                targetPitchRate = BikeBackflipRateDeg;

                if (assist > 0.05f && hasGroundBelow && _airPitchAccumDeg >= BikeFlipFinishMinAccumDeg)
                {
                    float remainingForward = Mathf.Repeat(belowSlope - worldPitchDeg, 360f);
                    bool nearFinish = remainingForward < 145f || remainingForward > 315f;
                    bool notEnoughForAnother = timeToLand < BikeFlipSecondJumpMinTime;

                    if (notEnoughForAnother && (timeToLand < 0.55f || nearFinish))
                    {
                        float finishErr = remainingForward > 300f ? (remainingForward - 360f) : remainingForward;
                        float holdRate = finishErr * 5.0f;
                        float timeRate = finishErr / Mathf.Max(0.10f, timeToLand - 0.05f);
                        float rawGuided = finishErr > 20f ? Mathf.Max(holdRate, timeRate) : holdRate;
                        float guidedRate = Mathf.Clamp(rawGuided, -200f, 360f);
                        float finishBlend = Mathf.Clamp01(assist / 0.65f);
                        targetPitchRate = Mathf.Lerp(targetPitchRate, guidedRate, finishBlend);
                    }
                }
            }
            else
            {
                // Normal air pitch: gas/UP pitches back, brake pitches forward (or Lean when UseLean is set).
                if (Mathf.Abs(pitchInput) > 0.05f)
                {
                    float desiredRate = pitchInput * BikeAirPitchRateDeg;

                    // With assist > 0, holding gas alone tilts stylishly without accidentally flipping
                    // a child onto their head; assist = 0 gives completely manual air pitch.
                    if (assist > 0.05f && !_backflipActive)
                    {
                        float maxTilt = assist >= 0.95f
                            ? BikeAirNormalPitchCapFull
                            : Mathf.Lerp(70f, BikeAirNormalPitchCapMid, Mathf.Clamp01(assist / 0.7f));
                        if (pitchInput > 0f && worldPitchDeg > maxTilt)
                            desiredRate = (maxTilt - worldPitchDeg) * 4f;
                        else if (pitchInput < 0f && worldPitchDeg < -maxTilt)
                            desiredRate = (-maxTilt - worldPitchDeg) * 4f;
                    }
                    targetPitchRate = desiredRate;
                }

                // Assist finishes an initiated backflip onto the wheels or levels the bike before landing.
                if (assist > 0.05f)
                {
                    float levelErr = Mathf.DeltaAngle(worldPitchDeg, belowSlope);
                    float absPitchFromLevel = Mathf.Abs(levelErr);

                    if (_backflipActive && _airPitchAccumDeg >= BikeFlipFinishMinAccumDeg)
                    {
                        // Continue forward rotation to finish the backflip wheels-down.
                        float remFwd = Mathf.Repeat(belowSlope - worldPitchDeg, 360f);
                        if (remFwd > 315f) remFwd -= 360f;
                        float finishWindow = hasGroundBelow ? Mathf.Clamp(timeToLand - 0.05f, 0.10f, 0.45f) : 0.35f;
                        float finishRate = Mathf.Clamp(Mathf.Max(remFwd / finishWindow, remFwd * 4.5f), -200f, 360f);
                        targetPitchRate = Mathf.Lerp(targetPitchRate, finishRate, Mathf.Clamp01(assist / 0.65f));
                        if (Mathf.Abs(remFwd) < 12f) _backflipActive = false;
                    }
                    else if (hasGroundBelow && timeToLand < Mathf.Lerp(0.22f, 0.60f, assist) && absPitchFromLevel > 6f)
                    {
                        float levelRate = Mathf.Clamp(levelErr / Mathf.Max(0.10f, timeToLand - 0.05f), -260f, 260f);
                        float urgency = Mathf.Clamp01(1f - timeToLand / Mathf.Max(0.25f, 0.60f * assist));
                        targetPitchRate = Mathf.Lerp(targetPitchRate, levelRate, assist * Mathf.Max(0.45f, urgency));
                    }
                }
            }

            _pitchRateDeg = Mathf.MoveTowards(_pitchRateDeg, targetPitchRate, BikeAirPitchAccelDeg * dt);
            _pitchRateDeg = Mathf.Clamp(_pitchRateDeg, -BikeAirPitchMaxRateDeg, BikeAirPitchMaxRateDeg);
            _airPitchAccumDeg += Mathf.Max(0f, _pitchRateDeg) * dt;

            // 2. Air whip: player steering rolls the bike for style (straightening before landing);
            //    rivals always return upright so they land straight and clean.
            float whipTarget = IsPlayer ? steer * BikeAirWhipMaxDeg : 0f;
            float whipRate = BikeAirWhipRateDeg;

            if (assist > 0.05f && hasGroundBelow)
            {
                float straightenWindow = Mathf.Lerp(0.18f, 0.55f, assist);
                if (timeToLand < straightenWindow && vy < 2.0f)
                {
                    float urgency = Mathf.Clamp01(1f - timeToLand / Mathf.Max(0.15f, straightenWindow));
                    whipTarget = Mathf.Lerp(whipTarget, 0f, assist * Mathf.Max(0.55f, urgency));
                    float needed = Mathf.Abs(_lean) / Mathf.Max(0.08f, timeToLand - 0.04f);
                    whipRate = Mathf.Max(whipRate, Mathf.Min(BikeWhipStraightenMaxRateDeg, needed * assist));
                }
            }

            float prevLean = _lean;
            _lean = Mathf.MoveTowards(_lean, whipTarget, whipRate * dt);
            _leanRate = (_lean - prevLean) / dt;

            // 3. Critically damped air yaw aligning the nose with the direction of flight before
            //    touchdown (plain steer capped to +/-10 deg; player handbrake + steer unlocks spins).
            float curYaw = Vector3.Dot(Body.angularVelocity, Vector3.up);
            float yawRateRad;
            if (wantsAirSpin)
            {
                yawRateRad = Mathf.Lerp(curYaw, steer * BikeAirSpinRateRad, Mathf.Clamp01(6f * dt));
            }
            else
            {
                Vector3 horizVel = new Vector3(Body.linearVelocity.x, 0f, Body.linearVelocity.z);
                float horizSpeed = horizVel.magnitude;
                if (horizSpeed > 3.5f && SpinTimer <= 0f)
                {
                    float errToFlight = Mathf.Atan2(Vector3.Dot(horizVel, rightFlat), Vector3.Dot(horizVel, horizFwd));
                    float plainOffsetRad = steer * (BikeAirPlainSteerMaxDeg * Mathf.Deg2Rad);
                    float targetErr = errToFlight + plainOffsetRad;
                    if (targetErr > Mathf.PI) targetErr -= 2f * Mathf.PI;
                    else if (targetErr < -Mathf.PI) targetErr += 2f * Mathf.PI;

                    float estLand = hasGroundBelow ? timeToLand : 0.75f;
                    float settleT = Mathf.Clamp(estLand * 0.72f, 0.14f, 0.90f);
                    float omega = Mathf.Clamp(4.2f / settleT, 4.5f, 14.0f);
                    float yawAccel = Mathf.Clamp(omega * omega * targetErr - 2f * omega * curYaw, -35f, 35f);
                    yawRateRad = Mathf.Clamp(curYaw + yawAccel * dt, -5.5f, 5.5f);
                }
                else
                {
                    yawRateRad = Mathf.Lerp(curYaw, 0f, Mathf.Clamp01(4f * dt));
                }
            }

            UpdateBikeCounterSteerAndBars(dt, steer, ForwardSpeed, 0f, false, false);
            ApplyBikeAngularVelocity(rightFlat, yawRateRad, _pitchRateDeg);
        }

        void StepBikeTumble(
            float dt, Vector3 rightFlat,
            float worldPitchDeg, float slopePitchDeg, Vector3 instantNormal)
        {
            _wheelieRide = 0f;
            TumbleTime += dt;
            IsDrifting = false;
            _rearSliding = false;
            SlipFrontDeg = 0f;
            SlipRearDeg = 0f;
            GripUseFront = 0f;
            GripUseRear = 0f;

            // Strong sliding drag on the ground, no player/AI control.
            if (IsGrounded)
            {
                Vector3 vel = Body.linearVelocity;
                Vector3 planar = Vector3.ProjectOnPlane(vel, instantNormal);
                float pMag = planar.magnitude;
                if (pMag > 0.05f)
                {
                    float decel = Mathf.Min(BikeTumbleDrag, pMag / dt);
                    Body.AddForce(-(planar / pMag) * decel, ForceMode.Acceleration);
                }
            }

            // Lay bike down visually onto its side while keeping the Rigidbody collider upright.
            float targetSideLean = _tumbleSlideLeanSign * BikeTumbleSideLeanDeg;
            float prevLean = _lean;
            _lean = Mathf.MoveTowards(_lean, targetSideLean, 260f * dt);
            _leanRate = (_lean - prevLean) / dt;

            // Settle Rigidbody pitch flat to the road and damp yaw.
            float pitchErr = Mathf.DeltaAngle(worldPitchDeg, slopePitchDeg);
            _pitchRateDeg = Mathf.Clamp(pitchErr * 6f, -220f, 220f);
            float curYaw = Vector3.Dot(Body.angularVelocity, Vector3.up);
            float yawRateRad = Mathf.Lerp(curYaw, 0f, Mathf.Clamp01(4f * dt));

            UpdateBikeCounterSteerAndBars(dt, 0f, ForwardSpeed, 0f, IsGrounded, true);
            ApplyBikeAngularVelocity(rightFlat, yawRateRad, _pitchRateDeg);

            LeanDeg = _lean;
            PitchDeg = Mathf.DeltaAngle(_slopePitchSmoothDeg, worldPitchDeg);

            if (TumbleTime >= BikeTumbleDuration)
                FinishBikeTumble();
        }

        void StartBikeTumble(float formerSpeed)
        {
            if (IsTumbling) return;

            IsTumbling = true;
            TumbleTime = 0f;
            IsDrifting = false;
            _rearSliding = false;
            _backflipActive = false;
            _airPitchAccumDeg = 0f;
            _bikeAirTime = 0f;

            _tumbleSavedSpeed = Mathf.Clamp(formerSpeed, BikeTumbleRecoverMinSpeed, TopSpeed * 1.4f);
            if (Mathf.Abs(_lean) > 5f)
                _tumbleSlideLeanSign = Mathf.Sign(_lean);
            else
                _tumbleSlideLeanSign = LateralSpeed >= 0f ? 1f : -1f;

            if (!IsPlayer)
                _rivalTumbleCooldown = BikeRivalTumbleCooldown;

            if (OnCrash != null) OnCrash(0.85f);
            RecordHitLocal(-transform.forward + Vector3.up * 0.25f, 0.85f);
        }

        void FinishBikeTumble()
        {
            WaypointTrack wp = TrackRef;
            if (wp == null && RaceManager.Instance != null && RaceManager.Instance.Track != null)
                wp = RaceManager.Instance.Track.Waypoints;

            Vector3 standPos = transform.position;
            Vector3 courseFwd = transform.forward;
            courseFwd.y = 0f;
            if (courseFwd.sqrMagnitude < 1e-4f) courseFwd = Vector3.forward;
            courseFwd.Normalize();

            if (wp != null && wp.Count > 0)
            {
                int idx = PlaceOn(wp);

                Vector3 center = wp.Point(idx);
                Vector3 right = wp.Right(idx);
                Vector3 wpFwd = wp.Forward(idx);
                wpFwd.y = 0f;
                if (wpFwd.sqrMagnitude > 1e-4f) courseFwd = wpFwd.normalized;

                float lateral = Vector3.Dot(transform.position - center, right);
                float maxLat = Mathf.Max(0.5f, wp.Width * 0.5f - 2.2f);
                standPos = center + right * Mathf.Clamp(lateral, -maxLat, maxLat);

                // Snap cleanly onto the road surface at the recovery point.
                float groundY = center.y;
                int hits = Physics.RaycastNonAlloc(
                    standPos + Vector3.up * 3.0f, Vector3.down, _airGroundHits, 8.0f,
                    GroundMask, QueryTriggerInteraction.Ignore);
                float bestDist = float.MaxValue;
                for (int i = 0; i < hits; i++)
                {
                    RaycastHit h = _airGroundHits[i];
                    if (h.collider == null || h.rigidbody == Body) continue;
                    if (h.distance < bestDist)
                    {
                        bestDist = h.distance;
                        groundY = h.point.y;
                    }
                }
                standPos.y = groundY + 0.15f;
            }
            else
            {
                standPos.y += 0.25f;
            }

            Quaternion standRot = Quaternion.LookRotation(courseFwd, Vector3.up);
            transform.SetPositionAndRotation(standPos, standRot);
            Body.position = standPos;
            Body.rotation = standRot;
            Body.angularVelocity = Vector3.zero;

            // Keep at least 35% of former speed (40% target) pointing along the course.
            float currentPlanar = new Vector3(Body.linearVelocity.x, 0f, Body.linearVelocity.z).magnitude;
            float minRecover = Mathf.Max(_tumbleSavedSpeed * BikeTumbleRecoverSpeedFrac, BikeTumbleRecoverMinSpeed);
            float recoverSpeed = Mathf.Clamp(Mathf.Max(currentPlanar, minRecover), BikeTumbleRecoverMinSpeed, Mathf.Max(TopSpeed, _tumbleSavedSpeed));
            Body.linearVelocity = courseFwd * recoverSpeed;

            IsTumbling = false;
            TumbleTime = 0f;
            _lean = 0f;
            _leanRate = 0f;
            _pitchRateDeg = 0f;
            _slopePitchSmoothDeg = 0f;
            _counterSteerTimer = 0f;
            _rearSliding = false;
            _wasGroundedBike = true;
            _bikeAirTime = 0f;
            _landingAbsorbTimer = BikeLandingAbsorbTime;
            _bikeTouchdownTimer = 0f;
            LeanDeg = 0f;
            PitchDeg = 0f;
            BarAngleDeg = 0f;

            // 2 s of protection via the existing ghost mechanism (phases through rivals/traps).
            ApplyGhost(Mathf.Max(GhostTimer, BikeTumbleGhostSeconds));
        }

        // ---- Geometry, suspension and handlebar helpers -----------------------------------

        void ComputeBikeBasis(out Vector3 rightFlat, out Vector3 horizFwd, out float worldPitchDeg)
        {
            Vector3 right = transform.right;
            rightFlat = new Vector3(right.x, 0f, right.z);
            if (rightFlat.sqrMagnitude > 1e-4f)
            {
                rightFlat.Normalize();
            }
            else
            {
                Vector3 fwdFlat = new Vector3(transform.forward.x, 0f, transform.forward.z);
                if (fwdFlat.sqrMagnitude < 1e-4f) fwdFlat = Vector3.forward;
                rightFlat = Vector3.Cross(Vector3.up, fwdFlat.normalized).normalized;
            }

            horizFwd = Vector3.Cross(rightFlat, Vector3.up).normalized;

            // Unambiguous 360-deg world pitch (nose-up positive) that survives full backflips.
            float fwdHoriz = Vector3.Dot(transform.forward, horizFwd);
            float fwdUp = Vector3.Dot(transform.forward, Vector3.up);
            worldPitchDeg = Mathf.Atan2(fwdUp, fwdHoriz) * Mathf.Rad2Deg;
        }

        float ComputeBikeSlopePitch(Vector3 horizFwd, out Vector3 instantNormal)
        {
            Vector3 nSum = Vector3.zero;
            int nCount = 0;
            for (int i = 0; i < 4; i++)
            {
                if (!_wheelGrounded[i]) continue;
                nSum += _wheelNormal[i];
                nCount++;
            }

            instantNormal = nCount > 0 && nSum.sqrMagnitude > 1e-4f ? nSum.normalized : _groundNormal;
            if (instantNormal.sqrMagnitude < 1e-4f) instantNormal = Vector3.up;

            // When both front (0) and rear (1) wheels are on the ground, use exact contact span
            // so the bike pitches smoothly up ramps without waiting for _groundNormal slerp.
            if (_wheelGrounded[0] && _wheelGrounded[1])
            {
                Vector3 span = _wheelPoint[0] - _wheelPoint[1];
                float hDist = Mathf.Sqrt(span.x * span.x + span.z * span.z);
                if (hDist > 0.25f)
                    return Mathf.Clamp(Mathf.Atan2(span.y, hDist) * Mathf.Rad2Deg, -45f, 45f);
            }

            float sinSlope = Mathf.Clamp(-Vector3.Dot(horizFwd, instantNormal), -0.71f, 0.71f);
            return Mathf.Asin(sinSlope) * Mathf.Rad2Deg;
        }

        void CancelBikeSuspensionTorqueAndTangential(
            Vector3 instantNormal, float relPitchDeg, out float totalSpringAccel)
        {
            totalSpringAccel = 0f;
            if (_springPoints == null || Body.mass <= 1e-4f) return;

            Vector3 com = Body.worldCenterOfMass;
            Vector3 up = transform.up;
            Vector3 suspTorque = Vector3.zero;
            float totalLoadN = 0f;
            int count = Mathf.Min(_springPoints.Length, 4);

            for (int i = 0; i < count; i++)
            {
                if (!_wheelGrounded[i]) continue;
                float loadN = _wheelLoadN[i];
                if (loadN <= 0f) continue;

                totalLoadN += loadN;
                Vector3 worldPt = transform.TransformPoint(_springPoints[i]);
                suspTorque += Vector3.Cross(worldPt - com, up * loadN);
            }

            totalSpringAccel = totalLoadN / Body.mass;

            if (suspTorque.sqrMagnitude > 1e-6f)
                Body.AddTorque(-suspTorque, ForceMode.Force);

            // Ray springs push along transform.up; during a wheelie/stoppie that creates a spurious
            // backward/forward force along the road plane. Cancel that tangential component.
            if (totalSpringAccel > 0.01f && Mathf.Abs(relPitchDeg) > 1.5f)
            {
                Vector3 tangential = Vector3.ProjectOnPlane(up, instantNormal) * totalSpringAccel;
                float mag = tangential.magnitude;
                if (mag > BikeMaxSuspTangentialFix)
                    tangential *= BikeMaxSuspTangentialFix / mag;
                Body.AddForce(-tangential, ForceMode.Acceleration);
            }
        }

        void ApplyBikeWheelieClearance(float relPitchDeg, Vector3 groundNormal)
        {
            if (relPitchDeg <= 18f || !_wheelGrounded[1]) return;

            Vector3 rearCornerWorld = transform.TransformPoint(new Vector3(0f, BikeRearBoxCornerY, BikeRearBoxCornerZ));
            float clearance = Vector3.Dot(rearCornerWorld - _wheelPoint[1], groundNormal);
            if (clearance >= BikeWheelieClearanceTarget) return;

            float err = BikeWheelieClearanceTarget - clearance;
            float normVel = Vector3.Dot(Body.linearVelocity, groundNormal);
            float liftAccel = Mathf.Clamp(
                err * BikeWheelieClearanceSpring - normVel * BikeWheelieClearanceDamper,
                0f, BikeWheelieClearanceMaxAccel);

            if (liftAccel > 0f)
                Body.AddForce(groundNormal * liftAccel, ForceMode.Acceleration);
        }

        void SampleBikeSurfaceGrip(out float muSurface, out float surfaceGrip)
        {
            // Derive effective surface grip including off-road patches from grounded wheels.
            float bias = Mathf.Max(0.01f, BikeSurfaceGripBias());
            float gripSum = 0f;
            int groundedCount = 0;
            for (int i = 0; i < 4; i++)
            {
                if (!_wheelGrounded[i]) continue;
                gripSum += _wheelGrip[i] / bias;
                groundedCount++;
            }

            surfaceGrip = groundedCount > 0 ? gripSum / groundedCount : Surface.Grip;
            if (SlipperyTimer > 0f)
                surfaceGrip *= BikeSlipperyGripScale;

            float loosePenalty = 1f + Mathf.Max(0f, Surface.Drag - 1f) * BikeLooseLeanDragPenalty;
            muSurface = Mathf.Max(BikeMinSurfaceMu, (BikeBaseMu * surfaceGrip) / loosePenalty);
        }

        bool ProbeBikeGroundBelow(out float heightAboveGround, out Vector3 groundNormal)
        {
            int hits = Physics.RaycastNonAlloc(
                transform.position, Vector3.down, _airGroundHits, BikeAirProbeMaxDist,
                GroundMask, QueryTriggerInteraction.Ignore);

            float bestDist = float.MaxValue;
            Vector3 bestNormal = Vector3.up;
            bool found = false;

            for (int i = 0; i < hits; i++)
            {
                RaycastHit h = _airGroundHits[i];
                if (h.collider == null || h.rigidbody == Body) continue;
                if (h.distance < bestDist)
                {
                    bestDist = h.distance;
                    bestNormal = h.normal;
                    found = true;
                }
            }

            heightAboveGround = found ? bestDist : BikeAirProbeMaxDist;
            groundNormal = found && bestNormal.sqrMagnitude > 1e-4f ? bestNormal.normalized : Vector3.up;
            return found;
        }

        void UpdateBikeCounterSteerAndBars(
            float dt, float steer, float forwardSpeed, float slipDeg, bool grounded, bool tumbling)
        {
            if (tumbling)
            {
                float flopTarget = -_tumbleSlideLeanSign * 22f;
                BarAngleDeg = Mathf.Lerp(BarAngleDeg, flopTarget, Mathf.Clamp01(10f * dt));
                _steerTurnSide = 0f;
                _counterSteerTimer = 0f;
                return;
            }

            bool atSpeed = grounded && forwardSpeed > BikeYawBlendLowSpeed;
            if (!atSpeed || Mathf.Abs(steer) < BikeCounterSteerArmThreshold)
            {
                _steerTurnSide = 0f;
            }
            else if (Mathf.Abs(steer) >= BikeCounterSteerTriggerSteer)
            {
                float newSide = Mathf.Sign(steer);
                if (newSide != _steerTurnSide)
                {
                    // Pushing the inside bar briefly steers the front wheel opposite to initiate the roll.
                    _steerTurnSide = newSide;
                    _counterSteerTimer = BikeCounterSteerDuration;
                    _counterSteerDir = -newSide;
                }
            }

            if (_counterSteerTimer > 0f)
                _counterSteerTimer = Mathf.Max(0f, _counterSteerTimer - dt);

            float highSpeedBlend = grounded
                ? Mathf.InverseLerp(BikeYawBlendLowSpeed, BikeYawBlendHighSpeed, forwardSpeed)
                : 0f;

            float lowSpeedBar = steer * BikeLowSpeedBarMaxDeg;
            float counterPulse = 0f;
            if (_counterSteerTimer > 0f && atSpeed)
            {
                float pulseEnv = Mathf.Sin((_counterSteerTimer / BikeCounterSteerDuration) * Mathf.PI);
                counterPulse = _counterSteerDir * BikeCounterSteerMaxDeg * pulseEnv;
            }

            // Opposite lock points the front tyre along velocity: slipDeg has the exact sign needed.
            float oppositeLock = grounded ? slipDeg * BikeOppositeLockGain : 0f;
            float highSpeedBar = steer * BikeHighSpeedBarTrailDeg + counterPulse + oppositeLock;

            float targetBar = grounded
                ? Mathf.Lerp(lowSpeedBar, highSpeedBar, highSpeedBlend)
                : steer * 16f;
            targetBar = Mathf.Clamp(targetBar, -BikeBarAngleMaxDeg, BikeBarAngleMaxDeg);

            BarAngleDeg = Mathf.Lerp(BarAngleDeg, targetBar, Mathf.Clamp01(BikeBarSmoothRate * dt));
        }

        void ApplyBikeAngularVelocity(Vector3 rightFlat, float yawRateRad, float pitchRateDeg)
        {
            // Keep Rigidbody roll strictly zeroed even when pitched or inverted during backflips.
            Vector3 rollFixVel = Vector3.zero;
            Vector3 right = transform.right;
            Vector3 axis = Vector3.Cross(right, rightFlat);
            float sinAngle = axis.magnitude;
            if (sinAngle > 1e-5f)
            {
                float angleRad = Mathf.Asin(Mathf.Clamp(sinAngle, 0f, 1f));
                float fixRate = Mathf.Clamp(angleRad * BikeRollLevelGain, 0f, BikeMaxRollFixRateRad);
                rollFixVel = (axis / sinAngle) * fixRate;
            }

            // Nose-up positive PitchDeg corresponds to negative rotation around transform.right.
            Vector3 desiredAv = Vector3.up * yawRateRad
                              + rightFlat * (-pitchRateDeg * Mathf.Deg2Rad)
                              + rollFixVel;

            Body.angularVelocity = desiredAv;
        }

        void ResetBikeState()
        {
            _lean = 0f;
            _leanRate = 0f;
            _pitchRateDeg = 0f;
            _wheelieRide = 0f;
            _slopePitchSmoothDeg = 0f;
            _steerTurnSide = 0f;
            _counterSteerTimer = 0f;
            _counterSteerDir = 0f;
            _rearSliding = false;
            _wasGroundedBike = true;
            _bikeAirTime = 0f;
            _preLandDownSpeed = 0f;
            _landingAbsorbTimer = 0f;
            _bikeTouchdownTimer = 0f;
            _airPitchAccumDeg = 0f;
            _backflipActive = false;
            _smoothedLoadRatio = 1f;
            _tumbleSavedSpeed = 0f;
            _tumbleSlideLeanSign = 1f;
            _rivalTumbleCooldown = 0f;

            LeanDeg = 0f;
            PitchDeg = 0f;
            BarAngleDeg = 0f;
            IsTumbling = false;
            TumbleTime = 0f;
            IsDrifting = false;
            SlipFrontDeg = 0f;
            SlipRearDeg = 0f;
            GripUseFront = 0f;
            GripUseRear = 0f;
        }

        float BikeLandingCrashLimitDeg(float assist)
        {
            float baseLimit = Mathf.Lerp(BikeCrashAngleNoAssistDeg, BikeCrashAngleFullAssistDeg, assist);
            float landScale = UpgradeEffects.Landing > 0f ? UpgradeEffects.Landing : 1f;
            float forgiveness = 2f - Mathf.Clamp(landScale, 0.5f, 1.5f);
            return Mathf.Min(BikeCrashAngleMaxUpgradedDeg, baseLimit * forgiveness);
        }

        void OnBikeCollision(Collision collision)
        {
            if (Body == null || collision == null || collision.contactCount <= 0) return;
            if (IsTumbling || IsGhost) return;
            if (!IsPlayer && _rivalTumbleCooldown > 0f) return;

            ContactPoint contact = collision.GetContact(0);
            Vector3 normal = contact.normal;
            float upDot = Vector3.Dot(normal, Vector3.up);

            // 1. Upside-down or steep off-angle touchdown hitting road/ground directly with bodywork.
            if (upDot > 0.50f && !IsGrounded && _bikeAirTime >= BikeCrashMinAirTime)
            {
                ComputeBikeBasis(out _, out Vector3 horizFwd, out float worldPitchDeg);
                float slopeDeg = Mathf.Asin(Mathf.Clamp(-Vector3.Dot(horizFwd, normal), -0.85f, 0.85f)) * Mathf.Rad2Deg;
                float pitchErr = Mathf.Abs(Mathf.DeltaAngle(slopeDeg, worldPitchDeg));
                float offAngle = Mathf.Max(pitchErr, Mathf.Abs(_lean));
                float crashLimit = BikeLandingCrashLimitDeg(Mathf.Clamp01(AssistStrength));
                if (offAngle > crashLimit)
                {
                    StartBikeTumble(Mathf.Max(_lastVelocity.magnitude, Body != null ? Body.linearVelocity.magnitude : 0f));
                }
                return;
            }

            // 2. Head-on static wall impact above 13 m/s throws the rider.
            if (GiantTimer > 0f) return;
            if (collision.rigidbody != null) return; // ignore rivals, cones, rolling boulders (handled elsewhere)
            if (collision.collider != null && collision.collider.GetComponent<BreakableBarrier>() != null) return;
            if (Mathf.Abs(upDot) > BikeWallMaxNormalY) return;

            float headOnDot = Vector3.Dot(transform.forward, -normal);
            if (headOnDot < BikeWallHeadOnDot) return;

            float closingLast = Vector3.Dot(_lastVelocity, -normal);
            float closingRel = Mathf.Abs(Vector3.Dot(collision.relativeVelocity, normal));
            float impactIntoWall = Mathf.Max(closingLast, closingRel);
            if (impactIntoWall <= BikeWallCrashSpeed) return;

            if (ConsumeShield()) return;

            StartBikeTumble(Mathf.Max(_lastVelocity.magnitude, impactIntoWall));
        }
    }
}
