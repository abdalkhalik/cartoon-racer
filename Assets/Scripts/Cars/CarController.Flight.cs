using UnityEngine;

namespace CartoonRacer
{
    public partial class CarController
    {
        static readonly bool FlightOwnsDynamics = true;

        bool FlightOwnsSuspension()
        {
            return true;
        }

        bool FlightOwnsUprighting()
        {
            return true;
        }

        // ---- Flight constants (grouped with unit and one-line reason) ------------------

        // Aerodynamics & wing geometry (chosen with 700 kg mass so cruise matches 32 m/s TopSpeed)
        const float FlightAirDensityKgM3 = 1.225f;          // kg/m^3; sea-level air density for dynamic pressure q
        const float FlightWingAreaM2 = 24.0f;               // m^2; gives ~2.7 deg cruise AoA and ~17.5 m/s stall speed
        const float FlightAspectRatio = 5.5f;               // dimensionless; stubby cartoon racer wing span^2 / area
        const float FlightOswaldEfficiency = 0.80f;         // dimensionless; elliptical lift efficiency for induced drag
        const float FlightCl0 = 0.24f;                      // dimensionless; cambered airfoil lift at zero AoA
        const float FlightClSlopePerRad = 4.6f;             // 1/rad; linear lift-curve slope up to stall angle
        const float FlightStallAlphaDeg = 16.0f;            // deg; angle of attack where wing lift peaks and stalls
        const float FlightDeepStallAlphaDeg = 32.0f;        // deg; AoA where post-stall lift settles to separated flow
        const float FlightPostStallCl = 0.65f;              // dimensionless; residual lift after wing separates
        const float FlightCd0 = 0.068f;                     // dimensionless; parasite drag of fuselage, cowl and spats
        const float FlightAirbrakeCd = 0.145f;              // dimensionless; extra drag when SLOW / air brake is held
        const float FlightFreezeCd = 0.12f;                 // dimensionless; extra drag while frozen so plane slows down
        const float FlightStallCd = 0.18f;                  // dimensionless; separated-flow drag added during stall
        const float FlightSideForceCoeff = 0.95f;           // dimensionless; fuselage and fin side-force damping of sideslip
        static readonly float FlightMaxLiftCl = FlightCl0 + FlightClSlopePerRad * (FlightStallAlphaDeg * Mathf.Deg2Rad); // dimensionless; peak CL at 16 deg
        static readonly float FlightInducedDragK = 1f / (Mathf.PI * FlightAspectRatio * FlightOswaldEfficiency);         // dimensionless; CDi = CL^2 * K

        // Propeller curve & integration safety clamps
        const float FlightPropZeroThrustRatio = 1.16f;      // ratio of cruise speed; advance speed where prop thrust reaches zero
        const float FlightPropStaticBonusN = 6500f;         // N; extra low-speed prop disk thrust for brisk grid takeoff
        const float FlightPropStaticDecayMs = 9.0f;         // m/s; airspeed scale over which static takeoff bonus fades
        const float FlightAirbrakeThrustFrac = 0.42f;       // 0..1; throttle cut when SLOW air brake is held
        const float FlightPostFinishThrustFrac = 0.72f;     // 0..1; gentle cruise power after crossing finish line
        const float FlightBoostSpeedMultCap = 1.50f;        // ratio; keeps boosted flight controllable inside sky corners
        const float FlightSlowDragGainPerSec = 1.8f;        // 1/s; extra deceleration when speed exceeds slow-debuff cap
        const float FlightMaxLinearAccelMs2 = 65.0f;        // m/s^2; semi-implicit acceleration clamp prevents explosions
        const float FlightMaxAirspeedMs = 65.0f;            // m/s; hard airspeed ceiling for numerical stability
        const float FlightMaxStepDtSec = 0.05f;             // s; upper dt guard so hitches never destabilise integration
        const float FlightDragStepStabilityFrac = 0.50f;    // fraction; max speed fraction drag can remove in one step
        const float FlightSideStepStabilityFrac = 0.55f;    // fraction; max sideslip fraction fin force can remove per step

        // Controls, attitude limits & angular rates
        const float FlightMaxBankDeg = 62.0f;               // deg; full-stick bank angle during normal flight
        const float FlightMaxBankAirbrakeDeg = 75.0f;       // deg; deeper bank unlocked while holding SLOW / air brake
        const float FlightMaxCorridorBankDeg = 70.0f;       // deg; max corridor bank stays above audit 0.30 up.y flip line
        const float FlightMaxPathAngleDeg = 28.0f;          // deg; climb/dive flight-path angle commanded by UP/DOWN
        const float FlightRollRateDegPerSec = 150.0f;       // deg/s; roll authority around forward axis
        const float FlightPitchRateDegPerSec = 70.0f;       // deg/s; pitch authority around wing axis
        const float FlightMaxYawRateDegPerSec = 95.0f;      // deg/s; upper bound on coordinated rudder yaw rate
        const float FlightRollGainPerSec = 7.5f;            // 1/s; proportional roll-angle tracking gain
        const float FlightAlphaGainPerSec = 6.5f;           // 1/s; inner AoA tracking gain (faster than outer gamma loop)
        const float FlightGammaGainPerSec = 2.6f;           // 1/s; outer flight-path angle tracking gain
        const float FlightBetaGainPerSec = 5.5f;            // 1/s; weathercock / coordinated rudder sideslip gain
        const float FlightRudderTapLeadDegPerSec = 11.0f;   // deg/s; brief rudder-aileron interconnect for crisp 0.25 s tap feel
        const float FlightAngularAccelRatePerSec = 18.0f;   // 1/s; exponential smoothing rate for body angular velocity
        const float FlightMaxAngularVelRadPerSec = 18.0f;   // rad/s; safety clamp on world angular velocity
        const float FlightBodyMaxAngularVelRadPerSec = 20.0f; // rad/s; Rigidbody limit raised above default 7 for barrel rolls
        const float FlightMinCosBankNormal = 0.38f;         // dimensionless; floor on cos(bank) in normal lift-compensation
        const float FlightMinCosBankAirbrake = 0.26f;       // dimensionless; floor on cos(bank) during 75 deg airbrake turn
        const float FlightSafeAlphaPosDeg = 14.5f;          // deg; anti-stall alpha ceiling at assist >= 0.7
        const float FlightSafeAlphaNegDeg = -11.0f;         // deg; negative alpha floor at assist >= 0.7
        const float FlightManualAlphaPosDeg = 25.0f;        // deg; wide alpha range at assist 0 so player can pull into stall
        const float FlightManualAlphaNegDeg = -18.0f;       // deg; wide negative alpha range at assist 0
        const float FlightMinControlQPa = 120.0f;           // Pa; prop-wash dynamic pressure floor keeps tail controls smooth
        const float FlightAirflowBlendMinMs = 2.0f;         // m/s; speed below which AoA/sideslip fade to zero
        const float FlightAirflowBlendSpanMs = 6.0f;        // m/s; speed span over which aero angles blend in
        const float FlightManualPitchStickDeg = 42.0f;      // deg; pitch authority cap when flying at low assist

        // Energy, stall, buffeting & takeoff deck support
        const float FlightNoStallAssist = 0.70f;            // 0..1; assist at or above this never stalls
        const float FlightStallSpeedMs = 17.5f;             // m/s; 1g stall airspeed matching 700 kg, 24 m^2, CLmax 1.52
        const float FlightStallSpeedSpanMs = 5.0f;          // m/s; speed drop below stall speed for full stall severity
        const float FlightStallAlphaSpanDeg = 10.0f;        // deg; AoA past 16 deg for full stall severity
        const float FlightStallAirborneFloorM = 2.2f;       // m; minimum AGL before low-speed stall can trigger
        const float FlightStallBuildupPerSec = 2.6f;        // 1/s; rate StallAmount climbs once wing stalls
        const float FlightStallDecayPerSec = 1.8f;          // 1/s; rate StallAmount clears during recovery
        const float FlightStallRecoverSec = 1.05f;          // s; automatic stall-drop recovery duration
        const float FlightStallTriggerThreshold = 0.35f;    // 0..1; StallAmount level that commits the nose-drop recovery
        const float FlightStallLiftLossFrac = 0.38f;        // fraction; extra lift loss while stalled at low speed
        const float FlightStallNoseDropDegPerSec = 44.0f;   // deg/s; nose-down pitch rate during stall break
        const float FlightStallDiveFloorDeg = -18.0f;       // deg; pitch floor where stall nose-drop tapers off into recovery
        const float FlightStallBuffetRollDegPerSec = 38.0f; // deg/s; deterministic wing-rock amplitude in stall
        const float FlightStallBuffetPitchDegPerSec = 14.0f;// deg/s; deterministic pitch-shudder amplitude in stall
        const float FlightStallBuffetFreqA = 29.0f;         // rad/s; primary deterministic buffet harmonic
        const float FlightStallBuffetFreqB = 47.0f;         // rad/s; secondary deterministic buffet harmonic
        const float FlightAssistLowSpeedMarginMs = 2.5f;    // m/s; margin above stall where assist eases climb to keep speed
        const float FlightTakeoffGraceSec = 2.5f;           // s; startup grace window so standing launch never stalls
        const float FlightTakeoffDeckHeightM = 0.40f;       // m; undercarriage deck clearance matching spawn grid height
        const float FlightTakeoffGearSpringPerSec2 = 18.0f; // 1/s^2; critically damped runway support while rolling up to speed
        const float FlightTakeoffGearDamperPerSec = 8.0f;   // 1/s; runway vertical damping paired with gear spring
        const float FlightRespawnLaunchFrac = 0.70f;        // ratio of TopSpeed; safe flying speed after respawn or teleport
        const float FlightRespawnMinSpeedMs = 18.0f;        // m/s; lower bound on respawn launch airspeed

        // Flight-lane corridor, ground look-ahead (2 rays, 1.2 s) & ground effect
        const float FlightCruiseAltM = 3.55f;               // m; places fuselage center (pos.y + 1.05) at 4.60 m FlightHeight
        const float FlightMinSkimAltM = 1.60f;              // m; lowest allowed skim altitude above ground/water
        const float FlightGroundEffectHeightM = 5.0f;       // m; altitude below which ground effect reduces drag
        const float FlightGroundEffectInducedCut = 0.35f;   // fraction; up to 35% induced-drag reduction when skimming at 1.6 m
        const float FlightGroundEffectParasiteCut = 0.08f;  // fraction; mild parasite-drag cushion in ground effect
        const float FlightLookAheadSec = 1.20f;             // s; look-ahead horizon for both ground/cliff avoidance rays
        const float FlightLookAheadMinM = 12.0f;            // m; minimum ray reach at low speed
        const float FlightLookAheadMaxM = 55.0f;            // m; maximum ray reach at boost speed
        const float FlightRayOriginHeightM = 0.60f;         // m; belly offset for the two look-ahead ray origins
        const float FlightDownRaySlope = 0.42f;             // dimensionless; downward tilt of ray 2 (~23 deg below horizon)
        const float FlightGroundNormalMinY = 0.45f;         // dimensionless; normal.y separating ground/water from cliffs/walls
        const float FlightPullUpLeadSec = 0.65f;            // s; vertical descent projection time for smooth pull-up cushion
        const float FlightPullUpCushionM = 1.10f;           // m; height band above 1.6 m where pull-up begins gently
        const float FlightPullUpMinGammaDeg = 12.0f;        // deg; gentle pull-up path angle at edge of floor
        const float FlightPullUpMaxGammaDeg = 28.0f;        // deg; full pull-up path angle when urgent near ground/cliff
        const float FlightCorridorEdgeInsetM = 3.2f;        // m; free half-lane margin inside track half-width before soft bank-back
        const float FlightCorridorBankPerM = 14.0f;         // deg/m; soft bank-back per metre outside corridor edge
        const float FlightCorridorVelLeadSec = 0.55f;       // s; outward lateral velocity lead for corridor bank-back
        const float FlightCorridorAltGainDegPerM = 7.5f;    // deg/m; soft pitch nudge back inside vertical corridor
        const float FlightCorridorLevelReturnDegPerM = 2.2f;// deg/m; gentle hands-off drift back toward cruise band
        const float FlightAiAltBandHalfM = 1.15f;           // m; keeps AI planes squarely through checkpoints and boost rings
        const float FlightArenaCeilingY = 25.5f;            // m; soft ceiling below the 30 m sky-battle cage lid
        const float FlightWpGlobalReacquireDistM = 45.0f;   // m; distance at which waypoint hint falls back to full scan
        const float FlightCliffBankDeg = 42.0f;             // deg; bank away from steep walls/cliffs ahead

        // Aerobatic manoeuvres (barrel roll & stretched loop)
        const float FlightManoeuvreMinSpeedMs = 10.0f;      // m/s; minimum airspeed required to start a roll or loop
        const float FlightBarrelRollDurationSec = 0.75f;    // s; full 360 deg barrel roll duration
        const float FlightBarrelRollShiftM = 5.0f;          // m; sideways helical shift distance of a barrel roll
        const float FlightBarrelRollHelixLiftM = 1.8f;      // m; upward arch so barrel roll never clips the ground
        const float FlightBarrelRollEdgeMarginM = 1.8f;     // m; track half-width clearance reserved against side walls
        const float FlightBarrelRollMinShiftM = 1.0f;       // m; minimum tight corkscrew shift when already near a wall
        const float FlightBarrelRollEaseCoeff = 0.12f;      // dimensionless; mild ease-in/out on 360 deg roll angle
        const float FlightLoopHeightM = 17.2f;              // m; peak loop height inside 14..18 m giving ~2.2 s duration
        const float FlightLoopMinHeightM = 14.2f;           // m; reduced loop height when entered slowly
        const float FlightLoopLowEntryRefMs = 24.0f;        // m/s; entry speed below which loop height scales down smoothly
        const float FlightLoopEccentricity = 0.75f;         // dimensionless; stretches bottom arc forward, tightens top flip
        const float FlightLoopMinEntrySpeedMs = 19.0f;      // m/s; speed floor used for loop curvature sizing
        const float FlightLoopMinApexSpeedMs = 13.0f;       // m/s; minimum airspeed over top so Slow debuff cannot stall a loop
        const float FlightLoopMinOmegaBaseRadPerSec = 3.7f; // rad/s; keeps slow-entry loops crisp around ~2.5 s
        const float FlightLoopMaxOmegaBaseRadPerSec = 6.2f; // rad/s; caps high-speed boost loop angular rate
        const float FlightLoopTrackCurveRate = 1.6f;        // 1/s; gentle heading alignment with course curves on bottom arc
        const float FlightManoeuvreVelGainPerSec = 14.0f;   // 1/s; velocity tracking stiffness during barrel roll and loop

        // Knocks, collisions & wing-tip trails
        const float FlightKnockDetectDeltaMs = 3.0f;        // m/s; external velocity jump threshold (rockets, balloons, shockwaves)
        const float FlightKnockRecoveryDecayPerSec = 2.8f;  // 1/s; exponential recovery rate (~94% recovered in 1.0 s)
        const float FlightKnockMinRecoverSec = 0.50f;       // s; minimum recovery window after a knock or collision
        const float FlightKnockMaxRecoverSec = 1.15f;       // s; upper recovery window for heavy hits
        const float FlightKnockRollPerMs = 0.24f;           // rad/(s * m/s); sideways knock-to-roll rate conversion
        const float FlightKnockPitchPerMs = 0.10f;          // rad/(s * m/s); vertical knock-to-pitch rate conversion
        const float FlightKnockMaxRateRadPerSec = 4.2f;     // rad/s; cap on knock/collision angular disturbance
        const float FlightCollisionMinImpactMs = 1.5f;      // m/s; ignores tiny grazing contacts
        const float FlightCollisionPeelRateRadPerSec = 1.6f;// rad/s; yaw peel away from wall after side impact
        const float FlightSpinRollAmpRadPerSec = 2.6f;      // rad/s; roll-rock amplitude under SpinTimer hazard
        const float FlightSpinYawAmpRadPerSec = 1.8f;       // rad/s; yaw-wobble amplitude under SpinTimer hazard
        const float FlightSlipperyRollAmpRadPerSec = 0.85f; // rad/s; mild turbulence wobble under SlipperyTimer
        const float FlightTipLoadMinG = 1.15f;              // g; load factor where wing-tip trails begin appearing
        const float FlightTipLoadMaxG = 2.60f;              // g; load factor where TipLoad reaches 1.0
        const float FlightTipLoadMinSpeedMs = 18.0f;        // m/s; speed scaling for tip-vortex visibility
        const float FlightTipLoadSmoothPerSec = 10.0f;      // 1/s; smoothing rate for TipLoad output

        static readonly Vector3 FlightCenterOfMass = new Vector3(0f, 0.95f, 0.05f); // m; aligned with fuselage/wing axis

        enum FlightManoeuvre
        {
            None,
            RollLeft,
            RollRight,
            Loop
        }

        [Header("Flight")]
        public float FlightClimbRate = 3.5f;
        public float FlightMaxClimb = 3.2f;

        /// <summary>How far a plane is rolled into its turn, -1..1.</summary>
        public float BankFraction { get { return _bankFraction; } }

        /// <summary>True while performing a barrel roll or loop; homing and thrown power-ups miss.</summary>
        public bool IsInManoeuvre { get { return _manoeuvre != FlightManoeuvre.None; } }

        /// <summary>Wing-tip vortex load, 0..1, for wing-tip trail effects.</summary>
        public float TipLoad { get; private set; }

        // Preallocated raycast buffer (zero per-frame allocations)
        readonly RaycastHit[] _flightRayHits = new RaycastHit[8];

        // Legacy fields kept for non-OwnsDynamics compatibility helpers
        float _flightOffset;
        float _climbRate;
        float _airEnergy;
        float _bankFraction;
        float _minHoverDist = 99f;

        // Real-flight runtime state
        bool _flightBodyConfigured;
        bool _flightHasLaunched;
        float _flightSimTime;
        float _takeoffGraceTimer;
        float _stallRecoverTimer;
        float _knockRecoveryTimer;
        float _knockRecoveryDuration = 1f;
        Vector3 _localOmega;
        Vector3 _knockAngularVel;
        Vector3 _lastCommandedWorldOmega;
        Vector3 _expectedVelocity;
        bool _hasExpectedVelocity;
        Vector3 _holdPosition;
        Quaternion _holdRotation;
        bool _hasHoldPose;

        // Manoeuvre runtime state
        FlightManoeuvre _manoeuvre = FlightManoeuvre.None;
        float _manTime;
        float _manStartY;
        float _manEntrySpeed;
        float _manShiftM;
        float _manLoopAngle;
        float _manLoopOmegaBase;
        float _manLoopSpeed;
        Vector3 _manFwd;
        Vector3 _manRight;

        void ConfigureFlight()
        {
            // Keep baseline speeds and ride height aligned with campaign goals and level audits.
            RideHeight = 4.6f;
            SuspensionTravel = 2.6f;
            SpringStrength = 55f;
            SpringDamper = 9f;
            DownForce = 0f;
            Grip = 2.8f;
            DriftGrip = 1.8f;
            TurnSpeed = 72f;
            TopSpeed = 32f;
            EnginePower = 24f;
            RollingDrag = 0.7f;

            _flightBodyConfigured = false;
            _flightHasLaunched = false;
            _hasHoldPose = false;
            _hasExpectedVelocity = false;
            _takeoffGraceTimer = FlightTakeoffGraceSec;
            _manoeuvre = FlightManoeuvre.None;
            _localOmega = Vector3.zero;
            _knockAngularVel = Vector3.zero;
            _lastCommandedWorldOmega = Vector3.zero;
            _knockRecoveryTimer = 0f;
            _stallRecoverTimer = 0f;
            StallAmount = 0f;
            TipLoad = 0f;
            LeanDeg = 0f;
            PitchDeg = 0f;
            _bankFraction = 0f;

            if (Body != null) EnsureFlightBodyConfigured();
        }

        void EnsureFlightBodyConfigured()
        {
            if (_flightBodyConfigured || Body == null) return;
            _flightBodyConfigured = true;
            Body.useGravity = false;
            Body.linearDamping = 0f;
            Body.angularDamping = 0f;
            Body.maxAngularVelocity = FlightBodyMaxAngularVelRadPerSec;
            Body.centerOfMass = FlightCenterOfMass;
        }

        // ---- Legacy non-OwnsDynamics hooks (preserved for CarController.cs compilation) ----
        void ResetFlightHoverDist()
        {
            _minHoverDist = 99f;
        }

        void RecordFlightHoverDist(float dist)
        {
            if (dist < _minHoverDist) _minHoverDist = dist;
        }

        float FlightRideHeightOffset()
        {
            return _flightOffset;
        }

        float StepFlightClimbAndEnergy(float throttle, float dt)
        {
            float wantClimb = Mathf.Abs(throttle) > 0.05f ? throttle * FlightClimbRate : 0f;
            _climbRate = Mathf.MoveTowards(_climbRate, wantClimb, FlightClimbRate * 2.2f * dt);
            if (Mathf.Abs(wantClimb) < 0.001f)
                _climbRate = Mathf.MoveTowards(_climbRate, -_flightOffset * 1.4f, FlightClimbRate * 1.6f * dt);

            _flightOffset = Mathf.Clamp(_flightOffset + _climbRate * dt, -1.6f, FlightMaxClimb);
            if ((_flightOffset <= -1.6f && _climbRate < 0f) ||
                (_flightOffset >= FlightMaxClimb && _climbRate > 0f)) _climbRate = 0f;

            _airEnergy = Mathf.Clamp(-_climbRate / Mathf.Max(0.01f, FlightClimbRate), -1f, 1f);
            return ControlsEnabled && !Frozen ? (Input.Handbrake ? 0.25f : 0.9f) : 0f;
        }

        void ApplyFlightGlide()
        {
            Body.AddForce(Vector3.up * 7.5f, ForceMode.Acceleration);
        }

        void UpdateFlightBank(float steer, float dt)
        {
            _bankFraction = Mathf.MoveTowards(_bankFraction, steer, 1.9f * dt);
        }

        void GetFlightSteeringAuthority(out float authority, out float response)
        {
            authority = 0.55f + 0.65f * Mathf.Abs(_bankFraction) * (0.5f + 0.5f * SpeedFactor);
            response = 2.4f;
        }

        float FlightSelfLevelStrength()
        {
            return 7f;
        }

        float ApplyFlightSpeedMultiplier(float m)
        {
            // Real aerodynamics and gravity own climb/dive energy and ground effect now.
            if (FlightOwnsDynamics) return m;

            m *= 1f + _airEnergy * 0.22f;
            if (_minHoverDist < 2.1f) m *= 0.55f;
            return m;
        }

        void GetFlightBank(out float steer, out float vertVel, out float rollDeg)
        {
            // The Rigidbody itself banks and pitches; return zeros so CarVisual.ApplyBank adds none.
            steer = 0f;
            vertVel = 0f;
            rollDeg = 0f;
        }

        /// <summary>Per-step flight physics hook (unused when <see cref="FlightOwnsDynamics"/> is true).</summary>
        void StepFlight(float dt)
        {
            ApplyFlightCentering();
        }

        // ---- Real aerodynamic flight dynamics ------------------------------------------
        /// <summary>Custom flight dynamics hook when <see cref="FlightOwnsDynamics"/> is true.</summary>
        void StepFlightDynamics(float dt)
        {
            if (Body == null || dt <= 0f) return;
            dt = Mathf.Min(dt, FlightMaxStepDtSec);

            EnsureFlightBodyConfigured();
            _flightSimTime += dt;

            // Flying planes are airborne and never take ground off-road penalties or wheel sparks.
            SetGroundContact(false, dt);
            GroundedWheels = 0;
            IsDrifting = false;

            // Pre-race countdown: hold grid/arena spawn pose cleanly without dropping under gravity.
            if (!ControlsEnabled && !_flightHasLaunched)
            {
                StepCountdownHold(dt);
                return;
            }

            if (ControlsEnabled && !_flightHasLaunched)
            {
                _flightHasLaunched = true;
                _hasHoldPose = false;
                _takeoffGraceTimer = FlightTakeoffGraceSec;
            }

            if (Machine == MachineId.Helicopter && ControlsEnabled && !Frozen && Input.Handbrake && !IsInManoeuvre)
            {
                Vector3 level = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
                if (level.sqrMagnitude < .5f) level = Vector3.forward;
                Vector3 side = Vector3.Cross(Vector3.up, level);
                Body.linearVelocity = Vector3.MoveTowards(Body.linearVelocity, side * (12 * ImpactSteer(Input.Steer)), 32 * dt);
                Body.angularVelocity *= Mathf.Exp(-10 * dt);
                float tilt = -Input.Steer * 9f;
                Body.MoveRotation(Quaternion.Slerp(Body.rotation, Quaternion.LookRotation(level) *
                    Quaternion.AngleAxis(tilt,Vector3.forward), 5 * dt));
                return;
            }
            if (_takeoffGraceTimer > 0f) _takeoffGraceTimer = Mathf.Max(0f, _takeoffGraceTimer - dt);

            Vector3 pos = transform.position;
            Quaternion rot = transform.rotation;
            Vector3 vel = Body.linearVelocity;

            DetectExternalDisturbances(rot, vel, dt);

            if (Frozen && IsInManoeuvre)
                CancelManoeuvre();

            float speed = vel.magnitude;

            // Manoeuvre requests (ignored if already in a move, frozen, or too slow).
            if (ControlsEnabled && !Frozen && !IsInManoeuvre && speed >= FlightManoeuvreMinSpeedMs)
            {
                if (Input.Loop)
                    StartLoop(pos, rot, vel, speed);
                else if (Input.RollLeft)
                    StartBarrelRoll(pos, rot, vel, speed, -1f);
                else if (Input.RollRight)
                    StartBarrelRoll(pos, rot, vel, speed, 1f);
            }

            if (IsInManoeuvre)
            {
                StepManoeuvre(pos, rot, vel, dt);
                return;
            }

            StepAerodynamicFlight(pos, rot, vel, dt);
        }

        void StepCountdownHold(float dt)
        {
            if (!_hasHoldPose)
            {
                _holdPosition = transform.position;
                Vector3 flatFwd = new Vector3(transform.forward.x, 0f, transform.forward.z);
                if (flatFwd.sqrMagnitude < 1e-4f) flatFwd = Vector3.forward;
                _holdRotation = Quaternion.LookRotation(flatFwd.normalized, Vector3.up);
                _hasHoldPose = true;
            }

            Vector3 vel = Body.linearVelocity;
            Vector3 corrVel = (_holdPosition - transform.position) * 6f;
            Vector3 deltaV = Vector3.ClampMagnitude(corrVel - vel, FlightMaxLinearAccelMs2 * dt);
            Body.AddForce(deltaV, ForceMode.VelocityChange);

            Vector3 omega = ShortestArcAngularVelocity(transform.rotation, _holdRotation, dt);
            omega = Vector3.ClampMagnitude(omega, FlightMaxAngularVelRadPerSec);
            Body.angularVelocity = omega;

            _expectedVelocity = vel + deltaV;
            _hasExpectedVelocity = true;
            _lastCommandedWorldOmega = omega;
            _localOmega = Vector3.zero;
            LeanDeg = 0f;
            PitchDeg = 0f;
            StallAmount = 0f;
            TipLoad = 0f;
            _bankFraction = 0f;
        }

        void DetectExternalDisturbances(Quaternion rot, Vector3 vel, float dt)
        {
            if (_hasExpectedVelocity)
            {
                Vector3 dv = vel - _expectedVelocity;
                float dvMag = dv.magnitude;
                if (dvMag > FlightKnockDetectDeltaMs)
                {
                    Vector3 localDv = Quaternion.Inverse(rot) * dv;
                    // Sideways push rolls the plane in the push direction; vertical push nudges pitch.
                    float rollKick = Mathf.Clamp(-localDv.x * FlightKnockRollPerMs,
                        -FlightKnockMaxRateRadPerSec, FlightKnockMaxRateRadPerSec);
                    float pitchKick = Mathf.Clamp(-localDv.y * FlightKnockPitchPerMs,
                        -FlightKnockMaxRateRadPerSec * 0.6f, FlightKnockMaxRateRadPerSec * 0.6f);
                    float yawKick = Mathf.Clamp(localDv.x * FlightKnockPitchPerMs,
                        -FlightKnockMaxRateRadPerSec * 0.5f, FlightKnockMaxRateRadPerSec * 0.5f);

                    _knockAngularVel += new Vector3(pitchKick, yawKick, rollKick);
                    _knockAngularVel = Vector3.ClampMagnitude(_knockAngularVel, FlightKnockMaxRateRadPerSec);

                    float recoverTime = Mathf.Clamp(
                        FlightKnockMinRecoverSec + dvMag * 0.045f,
                        FlightKnockMinRecoverSec, FlightKnockMaxRecoverSec);
                    _knockRecoveryTimer = Mathf.Max(_knockRecoveryTimer, recoverTime);
                    _knockRecoveryDuration = Mathf.Max(_knockRecoveryDuration, _knockRecoveryTimer);
                }

                // Absorb unexpected angular impulse from PhysX contacts into our decaying disturbance.
                Vector3 extWorldOmega = Body.angularVelocity - _lastCommandedWorldOmega;
                if (extWorldOmega.sqrMagnitude > 0.25f)
                {
                    Vector3 extLocal = Quaternion.Inverse(rot) * extWorldOmega;
                    _knockAngularVel = Vector3.ClampMagnitude(_knockAngularVel + extLocal * 0.65f,
                        FlightKnockMaxRateRadPerSec);
                    _knockRecoveryTimer = Mathf.Max(_knockRecoveryTimer, FlightKnockMinRecoverSec);
                    _knockRecoveryDuration = Mathf.Max(_knockRecoveryDuration, _knockRecoveryTimer);
                }
            }

            if (_knockRecoveryTimer > 0f)
                _knockRecoveryTimer = Mathf.Max(0f, _knockRecoveryTimer - dt);

            float knockDecay = Mathf.Exp(-FlightKnockRecoveryDecayPerSec * dt);
            _knockAngularVel *= knockDecay;
            if (_knockAngularVel.sqrMagnitude < 1e-5f) _knockAngularVel = Vector3.zero;
        }

        void StepAerodynamicFlight(Vector3 pos, Quaternion rot, Vector3 vel, float dt)
        {
            float mass = Mathf.Max(100f, Body.mass);
            float gravity = Mathf.Max(1f, -Physics.gravity.y);
            float weight = mass * gravity;
            float assist = Mathf.Clamp01(AssistStrength);
            bool canFly = ControlsEnabled && !Frozen;

            float steer = canFly ? ImpactSteer(Mathf.Clamp(Input.Steer, -1f, 1f)) : 0f;
            float climbInput = canFly ? Mathf.Clamp(Input.Throttle, -1f, 1f) : 0f;
            bool airbrake = canFly && Input.Handbrake;

            Vector3 fwd = rot * Vector3.forward;
            Vector3 right = rot * Vector3.right;
            Vector3 up = rot * Vector3.up;

            float speed = vel.magnitude;
            Vector3 vHat = speed > 0.5f ? (vel / speed) : fwd;
            Vector3 velLocal = Quaternion.Inverse(rot) * vel;

            // Real aerodynamic angles (blended out near standstill to prevent noise on launch).
            float airBlend = Mathf.Clamp01((speed - FlightAirflowBlendMinMs) / FlightAirflowBlendSpanMs);
            float forwardFlow = Mathf.Max(velLocal.z, 1.0f);
            float alphaRad = Mathf.Atan2(-velLocal.y, forwardFlow) * airBlend;
            float betaRad = Mathf.Atan2(velLocal.x, forwardFlow) * airBlend;
            float alphaDeg = alphaRad * Mathf.Rad2Deg;

            // Current flight-path angle (gamma, deg, climb positive) and world bank (deg, right positive).
            float currentGammaDeg = speed > 1.0f
                ? Mathf.Asin(Mathf.Clamp(vel.y / speed, -1f, 1f)) * Mathf.Rad2Deg
                : Mathf.Asin(Mathf.Clamp(fwd.y, -1f, 1f)) * Mathf.Rad2Deg;

            float currentBankDeg = ComputeBankDeg(right, up);
            float currentBankRad = currentBankDeg * Mathf.Deg2Rad;

            // 1. Soft invisible flight-lane corridor (sideways & height).
            float corridorBankDeg;
            float corridorGammaDeg;
            float trackGroundY;
            bool hasTrack = EvaluateFlightCorridor(pos, vel, assist, climbInput,
                out corridorBankDeg, out corridorGammaDeg, out trackGroundY);

            // 2. Ground/water/cliff look-ahead (2 rays, 1.2 s ahead) & ground effect.
            float estimatedGroundY;
            float pullUpUrgency;
            float cliffBankDeg;
            EvaluateLookAheadRays(pos, vel, speed, vHat, fwd, right, hasTrack, trackGroundY,
                out estimatedGroundY, out pullUpUrgency, out cliffBankDeg);

            float agl = pos.y - estimatedGroundY;
            float groundEffect = 1f - Mathf.Clamp01(
                (agl - FlightMinSkimAltM) / Mathf.Max(0.1f, FlightGroundEffectHeightM - FlightMinSkimAltM));

            // 3. Stall state (assist >= 0.7 never stalls; below 0.7 stalls above 16 deg or below stall speed).
            UpdateStallState(alphaDeg, speed, agl, assist, dt);

            // 4. Target bank angle (62 deg normal, 75 deg with SLOW/airbrake).
            float maxPilotBank = airbrake ? FlightMaxBankAirbrakeDeg : FlightMaxBankDeg;
            if (Machine == MachineId.SportJet) maxPilotBank *= .89f;
            float targetBankDeg = steer * maxPilotBank + corridorBankDeg + cliffBankDeg;
            // Shed the disturbance near the deck. Existing cliff, stall and
            // corridor limits always get the final say on bank and pitch.
            float hitBank = Mathf.InverseLerp(.7f, 5, agl) * airBlend;
            if (_impactLeft > 0)
            {
                float side = _impactSide;
                if (_impactKind == PowerUpType.Thundercloud && Mathf.Abs(side) < .4f)
                    side = Vector3.Dot(right, Vector3.up) > 0 ? -1 : 1;
                targetBankDeg -= side * hitBank * ImpactLoad * 24;
            }
            float bankCap = airbrake
                ? FlightMaxBankAirbrakeDeg
                : Mathf.Max(FlightMaxBankDeg, Mathf.Abs(corridorBankDeg) > 0.1f ? FlightMaxCorridorBankDeg : FlightMaxBankDeg);
            targetBankDeg = Mathf.Clamp(targetBankDeg, -bankCap, bankCap);

            if (Frozen) targetBankDeg = 0f;
            else if (!ControlsEnabled) targetBankDeg = corridorBankDeg;

            // Urgent ground pull-up levels the wings so full lift points upward.
            if (pullUpUrgency > 0.01f)
                targetBankDeg = Mathf.Lerp(targetBankDeg, cliffBankDeg * 0.5f, pullUpUrgency * 0.85f);

            // 5. Target flight-path angle (up to +/-28 deg; assist levels out when released).
            float targetGammaDeg;
            if (Frozen)
            {
                targetGammaDeg = -4f;
            }
            else if (!ControlsEnabled)
            {
                targetGammaDeg = corridorGammaDeg;
            }
            else
            {
                bool stickNeutral = Mathf.Abs(climbInput) < 0.05f;
                if (stickNeutral)
                {
                    // With assist, level smoothly to 0 deg (plus soft corridor return); at low assist, hold flight path softly.
                    float levelTarget = corridorGammaDeg;
                    targetGammaDeg = Mathf.Lerp(currentGammaDeg * 0.85f, levelTarget, assist);
                }
                else
                {
                    targetGammaDeg = climbInput * FlightMaxPathAngleDeg + corridorGammaDeg;
                }

                // Assist >= 0.7 eases climb down near stall speed so the plane stays cleanly above stall.
                if (assist >= FlightNoStallAssist && speed < FlightStallSpeedMs + FlightAssistLowSpeedMarginMs &&
                    _takeoffGraceTimer <= 0f && agl > FlightMinSkimAltM + 0.6f)
                {
                    float speedSafety = Mathf.Clamp01((speed - FlightStallSpeedMs) / FlightAssistLowSpeedMarginMs);
                    float maxSafeClimb = Mathf.Lerp(-4f, FlightMaxPathAngleDeg, speedSafety);
                    targetGammaDeg = Mathf.Min(targetGammaDeg, maxSafeClimb);
                }
            }

            targetGammaDeg = Mathf.Clamp(targetGammaDeg, -FlightMaxPathAngleDeg, FlightMaxPathAngleDeg);

            // Automatic ground/cliff pull-up wins over player dive near the ground.
            if (pullUpUrgency > 0.01f)
            {
                float takeoffBlend = _takeoffGraceTimer > 0f && agl < FlightMinSkimAltM
                    ? Mathf.Clamp01((speed - 4f) / 8f)
                    : 1f;
                float pullGamma = Mathf.Lerp(FlightPullUpMinGammaDeg, FlightPullUpMaxGammaDeg, pullUpUrgency) * takeoffBlend;
                float overrideGamma = Mathf.Max(targetGammaDeg, pullGamma);
                targetGammaDeg = Mathf.Lerp(targetGammaDeg, overrideGamma, pullUpUrgency);
            }

            // 6. Desired AoA from required lift (real banked back pressure + flight-path control).
            float q = 0.5f * FlightAirDensityKgM3 * speed * speed;
            float qEff = Mathf.Max(q, FlightMinControlQPa);

            float minCos = airbrake ? FlightMinCosBankAirbrake : FlightMinCosBankNormal;
            float invCosBank = 1f / Mathf.Max(minCos, Mathf.Abs(Mathf.Cos(currentBankRad)));
            float heightHoldAssist = Mathf.Clamp01(assist / FlightNoStallAssist);
            float bankHoldFactor = Mathf.Lerp(1f, invCosBank, heightHoldAssist);
            // Pull-up overrides always pull full vertical lift even at low assist.
            if (pullUpUrgency > 0.01f)
                bankHoldFactor = Mathf.Max(bankHoldFactor, invCosBank * pullUpUrgency);

            float gammaErrRad = (targetGammaDeg - currentGammaDeg) * Mathf.Deg2Rad;
            float verticalCmd = Mathf.Max(speed, 12f) * FlightGammaGainPerSec * gammaErrRad;
            float wantAccelUp = gravity * bankHoldFactor + verticalCmd * Mathf.Lerp(1f, invCosBank, 0.5f);
            float wantCl = (mass * wantAccelUp) / (qEff * FlightWingAreaM2);
            float alphaWantDeg = ((wantCl - FlightCl0) / FlightClSlopePerRad) * Mathf.Rad2Deg;

            // Assist >= 0.7 strictly bounds alpha below the 16 deg stall limit; lower assist unlocks full manual AoA.
            float manualBlend = 1f - Mathf.Clamp01(assist / FlightNoStallAssist);
            float maxAlphaPos = Mathf.Lerp(FlightSafeAlphaPosDeg, FlightManualAlphaPosDeg, manualBlend);
            float minAlphaNeg = Mathf.Lerp(FlightSafeAlphaNegDeg, FlightManualAlphaNegDeg, manualBlend);
            if (pullUpUrgency > 0.3f) maxAlphaPos = Mathf.Min(maxAlphaPos, FlightSafeAlphaPosDeg);

            // At very low assist, direct UP/DOWN pitch-stick pressure lets the pilot actively pull past 16 deg.
            if (canFly && manualBlend > 0.05f && Mathf.Abs(climbInput) > 0.25f)
            {
                float directAlpha = climbInput * FlightManualAlphaPosDeg * 0.88f;
                alphaWantDeg = Mathf.Lerp(alphaWantDeg, directAlpha, manualBlend * 0.45f);
            }

            alphaWantDeg = Mathf.Clamp(alphaWantDeg, minAlphaNeg, maxAlphaPos);

            // During active stall recovery, unload the wing so the nose drops and speed builds back.
            if (StallAmount > 0.05f)
            {
                float unloadAlpha = Mathf.Lerp(alphaWantDeg, 3.0f, StallAmount);
                alphaWantDeg = Mathf.Min(alphaWantDeg, unloadAlpha);
            }

            // 7. Aerodynamic forces: lift along wing up, drag = parasite + induced, fin side force, prop thrust, weight.
            float cl = ComputeLiftCoefficient(alphaRad);
            float liftForce = q * FlightWingAreaM2 * cl;

            if (StallAmount > 0.01f)
                liftForce *= 1f - FlightStallLiftLossFrac * StallAmount;

            // Assist >= 0.7 provides gentle blown-wing lift floor only under Slow/Freeze debuffs or takeoff climb
            // so status effects slow the plane without dropping it through the floor.
            bool needsLowSpeedSupport = (assist >= FlightNoStallAssist && (SlowTimer > 0f || Frozen))
                                     || (_takeoffGraceTimer > 0f && agl < FlightCruiseAltM);
            if (needsLowSpeedSupport && speed > 4f && liftForce < weight * 0.92f)
            {
                float supportBlend = Mathf.Clamp01((FlightStallSpeedMs - speed) / 8f);
                liftForce = Mathf.Lerp(liftForce, weight * 1.02f, supportBlend * 0.85f);
            }

            Vector3 liftDir = Vector3.ProjectOnPlane(up, vHat);
            liftDir = liftDir.sqrMagnitude > 1e-5f ? liftDir.normalized : up;
            Vector3 fLift = liftDir * liftForce;

            // Drag = parasite + induced (both slightly reduced in ground effect) + airbrake + stall + freeze.
            float cd0Eff = FlightCd0 * (1f - FlightGroundEffectParasiteCut * groundEffect);
            float cdi = cl * cl * FlightInducedDragK * (1f - FlightGroundEffectInducedCut * groundEffect);
            float cdTotal = cd0Eff + cdi
                          + (airbrake ? FlightAirbrakeCd * (Machine == MachineId.SportJet ? .82f : 1f) : 0f)
                          + (Frozen ? FlightFreezeCd : 0f)
                          + FlightStallCd * StallAmount;

            float dragForce = q * FlightWingAreaM2 * cdTotal;
            float dragAccel = Mathf.Min(dragForce / mass, speed * FlightDragStepStabilityFrac / dt);
            Vector3 fDrag = -vHat * (dragAccel * mass);

            // Fuselage & vertical tail side force scrubs sideslip cleanly without overshooting in one step.
            Vector3 sideDir = Vector3.ProjectOnPlane(right, vHat);
            sideDir = sideDir.sqrMagnitude > 1e-5f ? sideDir.normalized : right;
            float rawSideAccel = (q * FlightWingAreaM2 * FlightSideForceCoeff * Mathf.Sin(betaRad)) / mass;
            float maxSideAccel = Mathf.Abs(velLocal.x) * FlightSideStepStabilityFrac / dt;
            float clampedSideAccel = Mathf.Clamp(rawSideAccel, -maxSideAccel, maxSideAccel);
            Vector3 fSide = -sideDir * (clampedSideAccel * mass);

            // Propeller thrust sized dynamically so level cruise equals TopSpeed * speedMult.
            float rawSpeedMult = SpeedMultiplier();
            float effSpeedMult = BoostTimer > 0f ? Mathf.Min(rawSpeedMult, FlightBoostSpeedMultCap) : rawSpeedMult;
            float targetCruiseSpeed = Mathf.Max(8f, TopSpeed * effSpeedMult);
            float powerMult = PowerMultiplier();

            float thrustForce = ComputePropThrust(speed, targetCruiseSpeed, weight, airbrake, powerMult);
            Vector3 fThrust = fwd * thrustForce;

            // Extra gentle aerodynamic speed governor only while a Slow debuff is active and plane is above slow cap.
            if (SlowTimer > 0f && speed > targetCruiseSpeed)
            {
                float over = speed - targetCruiseSpeed;
                float slowBrake = Mathf.Min(over * FlightSlowDragGainPerSec, speed * 0.35f / dt);
                fDrag -= vHat * (slowBrake * mass);
            }

            Vector3 fGravity = Vector3.down * weight;

            // Soft landing-gear support while rolling on the start deck below flying speed (prevents wheel clipping).
            Vector3 fGear = Vector3.zero;
            if (agl < FlightTakeoffDeckHeightM && vel.y <= 1.5f)
            {
                float pen = FlightTakeoffDeckHeightM - agl;
                float gearAccel = gravity + pen * FlightTakeoffGearSpringPerSec2 - vel.y * FlightTakeoffGearDamperPerSec;
                if (gearAccel > 0f) fGear = Vector3.up * (mass * gearAccel);
            }

            Vector3 totalAccel = (fLift + fDrag + fSide + fThrust + fGravity + fGear) / mass;
            // Downhill S-bends can require more bank than a ground pull-up allows.
            // Add a limited return force only when projected drift leaves the cloud
            // lane. Never steer a frozen plane, override a stunt or change lap progress.
            if (hasTrack && TrackRef != null && (TrackRef.FlightGrades || !IsPlayer) && canFly && assist > 0f)
            {
                Vector3 across = TrackRef.Right(_wpHint);
                float side = Vector3.Dot(pos - TrackRef.Point(_wpHint), across);
                float lateralSpeed = Vector3.Dot(vel, across);
                float projected = side + lateralSpeed * .85f;
                float margin = TrackRef.Width * .5f - 1.5f;
                float excess = projected - Mathf.Clamp(projected, -margin, margin);
                if (TrackRef.FlightGrades || Mathf.Abs(side) > margin - 1f)
                    totalAccel -= across * (Mathf.Clamp(excess * 2.8f, -16f, 16f) * assist);

                // Above the fence an AI pilot can cross it, then land against its
                // outside face. Bleed outward velocity while there is room to bank.
                if (!IsPlayer && Mathf.Abs(side) > margin - 2f)
                {
                    float high = Mathf.InverseLerp(FlightCruiseAltM + 2f, FlightCruiseAltM + 5f, pos.y - trackGroundY);
                    float outward = Mathf.Sign(side) * lateralSpeed;
                    float allowed = (margin - Mathf.Abs(side)) * 2f;
                    float brake = Mathf.Clamp((outward - allowed) * 4f, 0f, 26f);
                    totalAccel -= across * (Mathf.Sign(side) * brake * high);
                }

                // A wing catching the lip of a wall can leave an AI pilot at zero
                // airspeed. Level off and use recovery thrust to clear the wing.
                if (!IsPlayer && Mathf.Abs(side) > margin && speed < 8f)
                {
                    float pull = Mathf.Clamp01((8f - speed) / 5f);
                    totalAccel += (TrackRef.Forward(_wpHint) * 7f -
                        across * Mathf.Sign(side) * 12f + Vector3.up * 9f) * pull;
                }
            }
            if (totalAccel.sqrMagnitude > FlightMaxLinearAccelMs2 * FlightMaxLinearAccelMs2)
                totalAccel = totalAccel.normalized * FlightMaxLinearAccelMs2;

            // 8. Semi-implicit linear velocity update via VelocityChange (preserves external AddForce impulses).
            Vector3 nextVel = vel + totalAccel * dt;
            if (nextVel.sqrMagnitude > FlightMaxAirspeedMs * FlightMaxAirspeedMs)
                nextVel = nextVel.normalized * FlightMaxAirspeedMs;

            Body.AddForce(nextVel - vel, ForceMode.VelocityChange);
            _expectedVelocity = nextVel;
            _hasExpectedVelocity = true;

            // 9. Body angular rates (real pitch, coordinated rudder yaw, bank roll + stall/knock disturbances).
            float effSpeedForTurn = Mathf.Max(speed, 10f);
            float liftTurnRate = Vector3.Dot(totalAccel, up) / effSpeedForTurn;
            float sideTurnRate = Vector3.Dot(totalAccel, right) / effSpeedForTurn;

            float alphaErrRad = (alphaWantDeg * Mathf.Deg2Rad) - alphaRad;
            float pitchRateLimitRad = FlightPitchRateDegPerSec * Mathf.Deg2Rad;
            float wantOmegaX = Mathf.Clamp(-liftTurnRate - FlightAlphaGainPerSec * alphaErrRad,
                -pitchRateLimitRad, pitchRateLimitRad);

            // Prevent extreme vertical nose-up/down outside manoeuvres.
            float currentPitchDeg = Mathf.Asin(Mathf.Clamp(fwd.y, -1f, 1f)) * Mathf.Rad2Deg;
            float pitchHardLimit = assist >= FlightNoStallAssist ? 38f : FlightManualPitchStickDeg;
            if (currentPitchDeg > pitchHardLimit && wantOmegaX < 0f) wantOmegaX = 0f;
            else if (currentPitchDeg < -pitchHardLimit && wantOmegaX > 0f) wantOmegaX = 0f;

            // Coordinated rudder tracks curved flight path and eliminates sideslip; subtle lead gives instant tap feel.
            float bankProgress = Mathf.Clamp01(Mathf.Abs(currentBankDeg) / FlightMaxBankDeg);
            float rudderLeadRad = steer * FlightRudderTapLeadDegPerSec * Mathf.Deg2Rad * (1f - 0.65f * bankProgress);
            if (!canFly) rudderLeadRad = 0f;
            // The helicopter's tail rotor supplies yaw even at low airspeed.
            if (Machine == MachineId.Helicopter && canFly)
                rudderLeadRad += Mathf.Clamp(targetBankDeg/55f,-1,1)*Mathf.Lerp(.27f,.07f,SpeedFactor);
            rudderLeadRad *= UpgradeEffects.Grip;
            float yawRateLimitRad = FlightMaxYawRateDegPerSec * Mathf.Deg2Rad;
            float wantOmegaY = Mathf.Clamp(sideTurnRate + FlightBetaGainPerSec * betaRad + rudderLeadRad,
                -yawRateLimitRad, yawRateLimitRad);

            // Roll rate tracks target bank (right bank positive -> negative Z angular velocity in Unity).
            float bankErrDeg = Mathf.DeltaAngle(currentBankDeg, targetBankDeg);
            float wantOmegaZ = -Mathf.Clamp(bankErrDeg * FlightRollGainPerSec,
                -FlightRollRateDegPerSec, FlightRollRateDegPerSec) * Mathf.Deg2Rad;

            // Stall nose-drop and deterministic buffeting.
            if (StallAmount > 0.01f)
            {
                float buffet = Mathf.Sin(_flightSimTime * FlightStallBuffetFreqA) * 0.60f
                             + Mathf.Sin(_flightSimTime * FlightStallBuffetFreqB + 1.3f) * 0.40f;
                float buffetPitch = Mathf.Cos(_flightSimTime * FlightStallBuffetFreqA * 0.85f);

                // Positive omegaX drops the nose gently to a ~-18 deg recovery dive so airspeed rebuilds in ~1 s.
                float noseDropScale = Mathf.InverseLerp(FlightStallDiveFloorDeg, 4f, currentPitchDeg);
                wantOmegaX += FlightStallNoseDropDegPerSec * Mathf.Deg2Rad * StallAmount * noseDropScale
                            + buffetPitch * FlightStallBuffetPitchDegPerSec * Mathf.Deg2Rad * StallAmount;
                wantOmegaZ += buffet * FlightStallBuffetRollDegPerSec * Mathf.Deg2Rad * StallAmount;
            }

            // Knock recovery, SpinTimer wobble, and SlipperyTimer turbulence.
            float knockFrac = _knockRecoveryDuration > 0.01f
                ? Mathf.Clamp01(_knockRecoveryTimer / _knockRecoveryDuration)
                : 0f;
            float controlAuthority = Mathf.Lerp(1f, 0.35f, knockFrac);

            Vector3 targetLocalOmega = new Vector3(wantOmegaX, wantOmegaY, wantOmegaZ) * controlAuthority
                                     + _knockAngularVel;

            if (SpinTimer > 0f)
            {
                float spinEnv = Mathf.Clamp01(SpinTimer / 0.8f);
                float spinWave = Mathf.Sin(_flightSimTime * 11f);
                targetLocalOmega.y += _spinDirection * FlightSpinYawAmpRadPerSec * spinEnv;
                targetLocalOmega.z += _spinDirection * spinWave * FlightSpinRollAmpRadPerSec * spinEnv;
            }

            if (SlipperyTimer > 0f)
            {
                float slipWave = Mathf.Sin(_flightSimTime * 9.5f) * 0.6f + Mathf.Cos(_flightSimTime * 15.3f) * 0.4f;
                targetLocalOmega.z += slipWave * FlightSlipperyRollAmpRadPerSec;
            }

            float omegaBlend = 1f - Mathf.Exp(-FlightAngularAccelRatePerSec * dt);
            _localOmega = Vector3.Lerp(_localOmega, targetLocalOmega, omegaBlend);

            Vector3 worldOmega = rot * _localOmega;
            if (worldOmega.sqrMagnitude > FlightMaxAngularVelRadPerSec * FlightMaxAngularVelRadPerSec)
                worldOmega = worldOmega.normalized * FlightMaxAngularVelRadPerSec;

            Body.angularVelocity = worldOmega;
            _lastCommandedWorldOmega = worldOmega;

            // 10. Public telemetry (LeanDeg right positive, PitchDeg nose-up positive, TipLoad 0..1).
            LeanDeg = currentBankDeg;
            PitchDeg = currentPitchDeg;
            _bankFraction = Mathf.Clamp(currentBankDeg / FlightMaxBankDeg, -1f, 1f);

            float loadG = Mathf.Abs(liftForce) / Mathf.Max(1f, weight);
            float rawTipLoad = Mathf.InverseLerp(FlightTipLoadMinG, FlightTipLoadMaxG, loadG)
                             * Mathf.Clamp01(speed / FlightTipLoadMinSpeedMs);
            if (Frozen || !ControlsEnabled) rawTipLoad = 0f;
            TipLoad = Mathf.Lerp(TipLoad, rawTipLoad, 1f - Mathf.Exp(-FlightTipLoadSmoothPerSec * dt));
        }

        // ---- Aerodynamic curves --------------------------------------------------------
        static float ComputeLiftCoefficient(float alphaRad)
        {
            float alphaDeg = alphaRad * Mathf.Rad2Deg;
            float absDeg = Mathf.Abs(alphaDeg);

            if (absDeg <= FlightStallAlphaDeg)
                return FlightCl0 + FlightClSlopePerRad * alphaRad;

            // Smooth drop from CLmax at 16 deg down to separated-flow plateau at 32 deg.
            float sign = alphaDeg >= 0f ? 1f : -1f;
            float peakCl = sign > 0f
                ? FlightMaxLiftCl
                : (FlightCl0 - FlightClSlopePerRad * (FlightStallAlphaDeg * Mathf.Deg2Rad));
            float postCl = sign * FlightPostStallCl;

            if (absDeg <= FlightDeepStallAlphaDeg)
            {
                float t = (absDeg - FlightStallAlphaDeg) / (FlightDeepStallAlphaDeg - FlightStallAlphaDeg);
                float smooth = t * t * (3f - 2f * t);
                return Mathf.Lerp(peakCl, postCl, smooth);
            }

            // Deep post-stall tapers to zero toward 90 deg.
            float tail = Mathf.Clamp01(1f - (absDeg - FlightDeepStallAlphaDeg) / (90f - FlightDeepStallAlphaDeg));
            return postCl * tail;
        }

        float ComputePropThrust(float speed, float targetCruiseSpeed, float weight, bool airbrake, float powerMult)
        {
            if (Frozen) return 0f;

            // Exact cruise drag at targetCruiseSpeed guarantees level equilibrium == targetCruiseSpeed.
            float qCruise = 0.5f * FlightAirDensityKgM3 * targetCruiseSpeed * targetCruiseSpeed;
            float clCruise = Mathf.Clamp(weight / Mathf.Max(1f, qCruise * FlightWingAreaM2), 0.10f, FlightMaxLiftCl);
            float cdCruise = FlightCd0 + clCruise * clCruise * FlightInducedDragK;
            float dragCruise = qCruise * FlightWingAreaM2 * cdCruise;

            float vPitch = targetCruiseSpeed * FlightPropZeroThrustRatio;
            float invRatio = 1f / FlightPropZeroThrustRatio;
            float normDenom = Mathf.Max(0.05f, 1f - invRatio * invRatio);

            float vRatio = speed / Mathf.Max(1f, vPitch);
            float propAdvance = Mathf.Max(0f, 1f - vRatio * vRatio);
            float cruiseThrust = dragCruise * (propAdvance / normDenom);

            // Low-speed static disk thrust bonus fades smoothly before stall speed (keeps climb stall intact).
            float staticArg = speed / FlightPropStaticDecayMs;
            float staticBonus = FlightPropStaticBonusN * Mathf.Exp(-staticArg * staticArg);

            float throttleScale = 1f;
            if (!ControlsEnabled) throttleScale = FlightPostFinishThrustFrac;
            else if (airbrake) throttleScale = FlightAirbrakeThrustFrac;

            // Boost pushes extra prop power for a snappy turbo surge; Slow reduces engine authority.
            float boostPowerScale = BoostTimer > 0f ? Mathf.Min(powerMult, 2.4f) : Mathf.Clamp(powerMult, 0.5f, 1.25f);

            float totalThrust = (cruiseThrust + staticBonus) * throttleScale;
            if (BoostTimer > 0f && speed < targetCruiseSpeed)
                totalThrust *= Mathf.Lerp(1f, boostPowerScale, Mathf.Clamp01((targetCruiseSpeed - speed) / 14f));
            else if (SlowTimer > 0f)
                totalThrust *= Mathf.Min(1f, boostPowerScale);

            return Mathf.Max(0f, totalThrust);
        }

        void UpdateStallState(float alphaDeg, float speed, float agl, float assist, float dt)
        {
            if (assist >= FlightNoStallAssist || _takeoffGraceTimer > 0f || Frozen || !ControlsEnabled)
            {
                _stallRecoverTimer = 0f;
                StallAmount = Mathf.MoveTowards(StallAmount, 0f, FlightStallDecayPerSec * 2f * dt);
                return;
            }

            float aoaSeverity = Mathf.InverseLerp(FlightStallAlphaDeg,
                FlightStallAlphaDeg + FlightStallAlphaSpanDeg, Mathf.Abs(alphaDeg));
            float speedSeverity = agl > FlightStallAirborneFloorM
                ? Mathf.InverseLerp(FlightStallSpeedMs, FlightStallSpeedMs - FlightStallSpeedSpanMs, speed)
                : 0f;
            float rawTrigger = Mathf.Max(aoaSeverity, speedSeverity);

            if (_stallRecoverTimer > 0f)
            {
                _stallRecoverTimer = Mathf.Max(0f, _stallRecoverTimer - dt);
                bool recoveredAirflow = Mathf.Abs(alphaDeg) < FlightStallAlphaDeg - 3f
                                     && speed > FlightStallSpeedMs + 1.5f;
                if (recoveredAirflow && _stallRecoverTimer < FlightStallRecoverSec * 0.55f)
                    _stallRecoverTimer = 0f;

                float targetStall = _stallRecoverTimer > 0f
                    ? Mathf.Clamp01(_stallRecoverTimer / FlightStallRecoverSec)
                    : 0f;
                StallAmount = Mathf.MoveTowards(StallAmount, targetStall, FlightStallDecayPerSec * dt);
            }
            else if (rawTrigger > 0.05f)
            {
                StallAmount = Mathf.MoveTowards(StallAmount, Mathf.Clamp01(rawTrigger), FlightStallBuildupPerSec * dt);
                if (StallAmount >= FlightStallTriggerThreshold)
                    _stallRecoverTimer = FlightStallRecoverSec;
            }
            else
            {
                StallAmount = Mathf.MoveTowards(StallAmount, 0f, FlightStallDecayPerSec * dt);
            }
        }

        // ---- Soft corridor & 2-ray 1.2 s look-ahead ------------------------------------
        bool EvaluateFlightCorridor(Vector3 pos, Vector3 vel, float assist, float climbInput,
                                    out float corridorBankDeg, out float corridorGammaDeg, out float trackGroundY)
        {
            corridorBankDeg = 0f;
            corridorGammaDeg = 0f;
            trackGroundY = 0f;

            if (TrackRef == null || TrackRef.Count == 0)
            {
                // Sky battle arena: no lateral track lane, only a soft ceiling under the 30 m glass lid.
                if (pos.y > FlightArenaCeilingY)
                    corridorGammaDeg = -Mathf.Clamp((pos.y - FlightArenaCeilingY) * FlightCorridorAltGainDegPerM,
                        0f, FlightMaxPathAngleDeg);
                return false;
            }

            _wpHint = TrackRef.NearestIndex(pos, _wpHint, 20);
            Vector3 center = TrackRef.Point(_wpHint);
            if ((center - pos).sqrMagnitude > FlightWpGlobalReacquireDistM * FlightWpGlobalReacquireDistM)
            {
                _wpHint = TrackRef.NearestIndex(pos);
                center = TrackRef.Point(_wpHint);
            }

            trackGroundY = center.y;
            Vector3 trackRight = TrackRef.Right(_wpHint);
            Vector3 trackFwd = TrackRef.Forward(_wpHint);

            // Sideways soft corridor: free inside inner lane, gently banks back outside it.
            float lateral = Vector3.Dot(pos - center, trackRight);
            float latVel = Vector3.Dot(vel, trackRight);
            float freeHalf = Mathf.Max(2.5f, TrackRef.Width * 0.5f - FlightCorridorEdgeInsetM);
            float projectedLat = lateral + latVel * FlightCorridorVelLeadSec;
            float excess = Mathf.Abs(projectedLat) - freeHalf;

            if (excess > 0f && assist > 0.01f)
            {
                // Bank sign depends on whether the plane is facing along or against the track.
                float headingAlign = Vector3.Dot(transform.forward, trackFwd) >= 0f ? 1f : -1f;
                float pushSign = -Mathf.Sign(projectedLat) * headingAlign;
                corridorBankDeg = pushSign * Mathf.Clamp(
                    excess * FlightCorridorBankPerM * assist, 0f, FlightMaxCorridorBankDeg);
            }

            // Vertical soft corridor: keeps rivals through checkpoints and gently caps player climb.
            float cruiseY = center.y + FlightCruiseAltM;
            bool aiBand = !IsPlayer && assist >= 0.95f;
            float ceilingY = aiBand
                ? (cruiseY + FlightAiAltBandHalfM)
                : (cruiseY + Mathf.Max(1.5f, FlightMaxClimb));
            float floorBandY = aiBand
                ? (cruiseY - FlightAiAltBandHalfM)
                : (center.y + FlightMinSkimAltM);

            if (pos.y > ceilingY)
            {
                float over = pos.y - ceilingY;
                corridorGammaDeg = -Mathf.Clamp(over * FlightCorridorAltGainDegPerM * Mathf.Max(0.45f, assist),
                    0f, FlightMaxPathAngleDeg);
            }
            else if (aiBand && pos.y < floorBandY)
            {
                float under = floorBandY - pos.y;
                corridorGammaDeg = Mathf.Clamp(under * FlightCorridorAltGainDegPerM, 0f, FlightMaxPathAngleDeg);
            }
            else if (Mathf.Abs(climbInput) < 0.05f && assist > 0.05f)
            {
                // Hands-off gentle return toward cruise band when drifting high or very low.
                float altErr = cruiseY - pos.y;
                if (Mathf.Abs(altErr) > 1.4f)
                {
                    float trimmed = Mathf.Sign(altErr) * (Mathf.Abs(altErr) - 1.4f);
                    corridorGammaDeg = Mathf.Clamp(trimmed * FlightCorridorLevelReturnDegPerM * assist, -10f, 10f);
                }
            }

            return true;
        }

        void EvaluateLookAheadRays(Vector3 pos, Vector3 vel, float speed, Vector3 vHat, Vector3 fwd, Vector3 right,
                                   bool hasTrack, float trackGroundY,
                                   out float estimatedGroundY, out float pullUpUrgency, out float cliffBankDeg)
        {
            estimatedGroundY = hasTrack ? trackGroundY : 0f;
            pullUpUrgency = 0f;
            cliffBankDeg = 0f;

            float lookDist = Mathf.Clamp(speed * FlightLookAheadSec, FlightLookAheadMinM, FlightLookAheadMaxM);
            Vector3 origin = pos + Vector3.up * FlightRayOriginHeightM;

            // Ray 1: 1.2 s ahead along flight path (catches cliffs, hills, walls, diving ground impact).
            RaycastHit hit1;
            bool hasHit1 = FlightRaycast(origin, vHat, lookDist, out hit1);

            // Ray 2: 1.2 s ahead angled downward (catches ground, water and rising terrain ahead).
            Vector3 horizDir = new Vector3(vHat.x, Mathf.Min(vHat.y, 0f), vHat.z);
            if (horizDir.sqrMagnitude < 1e-4f) horizDir = new Vector3(fwd.x, 0f, fwd.z);
            if (horizDir.sqrMagnitude < 1e-4f) horizDir = Vector3.forward;
            Vector3 ray2Dir = (horizDir.normalized + Vector3.down * FlightDownRaySlope).normalized;

            RaycastHit hit2;
            bool hasHit2 = FlightRaycast(origin, ray2Dir, lookDist, out hit2);

            float effSpeed = Mathf.Max(speed, 8f);
            bool foundGround = hasTrack;

            if (hasHit1)
            {
                if (hit1.normal.y >= FlightGroundNormalMinY)
                {
                    estimatedGroundY = foundGround ? Mathf.Max(estimatedGroundY, hit1.point.y) : hit1.point.y;
                    foundGround = true;
                    float tti = hit1.distance / effSpeed;
                    float rayUrgency = Mathf.Clamp01(1f - tti / FlightLookAheadSec);
                    if (rayUrgency > pullUpUrgency) pullUpUrgency = rayUrgency;
                }
                else
                {
                    // Vertical wall or cliff ahead: bank away from normal, and pull up over non-lane cliffs.
                    float tti = hit1.distance / effSpeed;
                    float wallUrgency = Mathf.Clamp01(1f - tti / FlightLookAheadSec);
                    float sideDot = Vector3.Dot(hit1.normal, new Vector3(right.x, 0f, right.z));
                    float awaySign = sideDot >= 0f ? 1f : -1f;
                    cliffBankDeg = awaySign * FlightCliffBankDeg * wallUrgency;

                    string colName = hit1.collider != null ? hit1.collider.name : "";
                    bool isLaneWall = colName == "Wall_L" || colName == "Wall_R";
                    if (!isLaneWall && wallUrgency > pullUpUrgency)
                        pullUpUrgency = wallUrgency;
                }
            }

            if (hasHit2 && hit2.normal.y >= FlightGroundNormalMinY)
            {
                estimatedGroundY = foundGround ? Mathf.Max(estimatedGroundY, hit2.point.y) : hit2.point.y;
                foundGround = true;
                // Only treat downward ray as imminent impact when projected height at hit point breaches skim floor.
                float tti2 = hit2.distance / effSpeed;
                float predictedYAtHit = pos.y + vel.y * Mathf.Min(tti2, FlightLookAheadSec);
                float clearanceAtHit = predictedYAtHit - hit2.point.y;
                if (clearanceAtHit < FlightMinSkimAltM + FlightPullUpCushionM)
                {
                    float u2 = Mathf.InverseLerp(FlightMinSkimAltM + FlightPullUpCushionM,
                        FlightMinSkimAltM - 0.35f, clearanceAtHit);
                    if (u2 > pullUpUrgency) pullUpUrgency = u2;
                }
            }

            // Direct clearance & descent projection above estimated ground/water floor.
            if (foundGround)
            {
                float agl = pos.y - estimatedGroundY;
                float predAgl = agl + Mathf.Min(0f, vel.y) * FlightPullUpLeadSec;
                float worstAgl = Mathf.Min(agl, predAgl);

                if (worstAgl < FlightMinSkimAltM + FlightPullUpCushionM)
                {
                    float floorUrgency = Mathf.InverseLerp(FlightMinSkimAltM + FlightPullUpCushionM,
                        FlightMinSkimAltM - 0.25f, worstAgl);
                    if (floorUrgency > pullUpUrgency) pullUpUrgency = floorUrgency;
                }
            }

            pullUpUrgency = Mathf.Clamp01(pullUpUrgency);
        }

        bool FlightRaycast(Vector3 origin, Vector3 dir, float distance, out RaycastHit bestHit)
        {
            bestHit = default(RaycastHit);
            int count = Physics.RaycastNonAlloc(origin, dir, _flightRayHits, distance, GroundMask,
                QueryTriggerInteraction.Ignore);
            float bestDist = float.MaxValue;
            bool found = false;

            for (int i = 0; i < count; i++)
            {
                RaycastHit h = _flightRayHits[i];
                if (h.collider == null) continue;
                if (h.rigidbody == Body) continue;
                if (h.transform == transform || h.transform.IsChildOf(transform)) continue;
                if (h.rigidbody != null && h.rigidbody.GetComponent<CarController>() != null) continue;

                if (h.distance < bestDist)
                {
                    bestDist = h.distance;
                    bestHit = h;
                    found = true;
                }
            }

            return found;
        }

        // ---- Aerobatic manoeuvres: Barrel Roll & Loop ----------------------------------
        void StartBarrelRoll(Vector3 pos, Quaternion rot, Vector3 vel, float speed, float sign)
        {
            _manoeuvre = sign < 0f ? FlightManoeuvre.RollLeft : FlightManoeuvre.RollRight;
            _manTime = 0f;
            _manStartY = pos.y;
            _manEntrySpeed = Mathf.Max(speed, TopSpeed * 0.75f * SpeedMultiplier());

            Vector3 flatFwd = new Vector3(vel.x, 0f, vel.z);
            if (flatFwd.sqrMagnitude < 1f) flatFwd = new Vector3(transform.forward.x, 0f, transform.forward.z);
            if (flatFwd.sqrMagnitude < 1e-4f) flatFwd = Vector3.forward;
            _manFwd = flatFwd.normalized;
            _manRight = Vector3.Cross(Vector3.up, _manFwd).normalized;

            // Keep the 5 m sideways shift inside the sky lane if rolling toward an edge.
            float shift = FlightBarrelRollShiftM;
            if (TrackRef != null && TrackRef.Count > 0)
            {
                _wpHint = TrackRef.NearestIndex(pos, _wpHint, 20);
                Vector3 trackRight = TrackRef.Right(_wpHint);
                float lateral = Vector3.Dot(pos - TrackRef.Point(_wpHint), trackRight);
                float align = Vector3.Dot(_manRight, trackRight) >= 0f ? 1f : -1f;
                float edgeLimit = Mathf.Max(2.5f, TrackRef.Width * 0.5f - FlightBarrelRollEdgeMarginM);
                float room = edgeLimit - lateral * (sign * align);
                shift = Mathf.Clamp(room, FlightBarrelRollMinShiftM, FlightBarrelRollShiftM);
            }

            _manShiftM = shift * sign;
            StallAmount = 0f;
            _stallRecoverTimer = 0f;
        }

        void StartLoop(Vector3 pos, Quaternion rot, Vector3 vel, float speed)
        {
            _manoeuvre = FlightManoeuvre.Loop;
            _manTime = 0f;
            _manStartY = pos.y;
            _manLoopAngle = 0f;
            _manLoopSpeed = Mathf.Max(speed, FlightLoopMinEntrySpeedMs);
            _manEntrySpeed = _manLoopSpeed;

            Vector3 flatFwd = new Vector3(vel.x, 0f, vel.z);
            if (flatFwd.sqrMagnitude < 1f) flatFwd = new Vector3(transform.forward.x, 0f, transform.forward.z);
            if (flatFwd.sqrMagnitude < 1e-4f) flatFwd = Vector3.forward;
            _manFwd = flatFwd.normalized;
            _manRight = Vector3.Cross(Vector3.up, _manFwd).normalized;

            float gravity = Mathf.Max(1f, -Physics.gravity.y);
            float speedT = Mathf.Clamp01((_manLoopSpeed - FlightManoeuvreMinSpeedMs)
                / Mathf.Max(1f, FlightLoopLowEntryRefMs - FlightManoeuvreMinSpeedMs));
            float height = Mathf.Lerp(FlightLoopMinHeightM, FlightLoopHeightM, speedT);
            if (TrackRef == null || TrackRef.Count == 0)
                height = Mathf.Min(height, Mathf.Max(8f, FlightArenaCeilingY - pos.y));

            float e = FlightLoopEccentricity;
            float hIntegral = (1f / e) * Mathf.Log((1f + e) / (1f - e));
            float meanSpeed = Mathf.Sqrt(Mathf.Max(160f, _manLoopSpeed * _manLoopSpeed - gravity * height));
            _manLoopOmegaBase = Mathf.Clamp(
                meanSpeed * hIntegral / Mathf.Max(8f, height),
                FlightLoopMinOmegaBaseRadPerSec,
                FlightLoopMaxOmegaBaseRadPerSec);

            StallAmount = 0f;
            _stallRecoverTimer = 0f;
        }

        void StepManoeuvre(Vector3 pos, Quaternion rot, Vector3 vel, float dt)
        {
            if (_manoeuvre == FlightManoeuvre.Loop)
                StepLoop(pos, rot, vel, dt);
            else
                StepBarrelRoll(pos, rot, vel, dt);
        }

        void StepBarrelRoll(Vector3 pos, Quaternion rot, Vector3 vel, float dt)
        {
            float duration = FlightBarrelRollDurationSec;
            float tPrev = _manTime;
            _manTime += dt;
            float u = Mathf.Clamp01(_manTime / duration);
            float uMid = Mathf.Clamp01((tPrev + 0.5f * dt) / duration);
            float sign = _manoeuvre == FlightManoeuvre.RollRight ? 1f : -1f;

            // Gently bend forward heading with the track so a mid-corner roll follows the lane.
            if (TrackRef != null && TrackRef.Count > 0)
            {
                _wpHint = TrackRef.NearestIndex(pos, _wpHint, 20);
                Vector3 trackFwd = TrackRef.Forward(_wpHint);
                trackFwd.y = 0f;
                if (trackFwd.sqrMagnitude > 1e-4f && Vector3.Dot(trackFwd, _manFwd) > 0.25f)
                {
                    _manFwd = Vector3.RotateTowards(_manFwd, trackFwd.normalized, FlightLoopTrackCurveRate * dt, 0f).normalized;
                    _manRight = Vector3.Cross(Vector3.up, _manFwd).normalized;
                }
            }

            // Helical velocity: smooth C1 lateral shift (~5 m) + upward helical arch (+1.8 m, never hits floor).
            float twoPi = Mathf.PI * 2f;
            float sideSpeed = (_manShiftM / duration) * (1f - Mathf.Cos(twoPi * uMid));
            float vertSpeed = (FlightBarrelRollHelixLiftM * Mathf.PI / duration) * Mathf.Sin(twoPi * uMid);

            // Real energy trade along the small vertical arch plus cruise thrust/drag.
            float mass = Mathf.Max(100f, Body.mass);
            float gravity = Mathf.Max(1f, -Physics.gravity.y);
            float rawMult = SpeedMultiplier();
            float effMult = BoostTimer > 0f ? Mathf.Min(rawMult, FlightBoostSpeedMultCap) : rawMult;
            float targetCruise = Mathf.Max(8f, TopSpeed * effMult);
            float curFwdSpeed = Mathf.Max(12f, Vector3.Dot(vel, _manFwd));
            float q = 0.5f * FlightAirDensityKgM3 * curFwdSpeed * curFwdSpeed;
            float drag = q * FlightWingAreaM2 * (FlightCd0 + 0.03f);
            float thrust = ComputePropThrust(curFwdSpeed, targetCruise, mass * gravity, false, PowerMultiplier());
            float fwdAccel = (thrust - drag) / mass - gravity * (vertSpeed / Mathf.Max(curFwdSpeed, 14f));
            float nextFwdSpeed = Mathf.Clamp(_manEntrySpeed + fwdAccel * dt, 14f, FlightMaxAirspeedMs);
            _manEntrySpeed = nextFwdSpeed;

            Vector3 desiredVel = _manFwd * nextFwdSpeed + _manRight * sideSpeed + Vector3.up * vertSpeed;
            Vector3 dv = (desiredVel - vel) * Mathf.Clamp01(FlightManoeuvreVelGainPerSec * dt);
            dv = Vector3.ClampMagnitude(dv, FlightMaxLinearAccelMs2 * dt);
            Body.AddForce(dv, ForceMode.VelocityChange);
            _expectedVelocity = vel + dv;
            _hasExpectedVelocity = true;

            // Smooth 360 deg roll around forward axis, nose tracking the helical vertical arc.
            float rollProgress = u - (FlightBarrelRollEaseCoeff / twoPi) * Mathf.Sin(twoPi * u);
            float rollDeg = sign * 360f * rollProgress;
            float helixPitchDeg = Mathf.Atan2(vertSpeed, Mathf.Max(nextFwdSpeed, 12f)) * Mathf.Rad2Deg;
            Quaternion targetRot = Quaternion.LookRotation(_manFwd, Vector3.up)
                                 * Quaternion.Euler(-helixPitchDeg, 0f, -rollDeg);

            Vector3 omega = ShortestArcAngularVelocity(rot, targetRot, dt);
            if (omega.sqrMagnitude > FlightMaxAngularVelRadPerSec * FlightMaxAngularVelRadPerSec)
                omega = omega.normalized * FlightMaxAngularVelRadPerSec;
            Body.angularVelocity = omega;
            _lastCommandedWorldOmega = omega;
            _localOmega = Quaternion.Inverse(rot) * omega;

            LeanDeg = Mathf.DeltaAngle(0f, rollDeg);
            PitchDeg = helixPitchDeg;
            _bankFraction = Mathf.Clamp(LeanDeg / FlightMaxBankDeg, -1f, 1f);
            StallAmount = 0f;
            TipLoad = Mathf.Clamp01(0.82f + 0.18f * Mathf.Sin(Mathf.PI * u));

            if (_manTime >= duration)
            {
                _manoeuvre = FlightManoeuvre.None;
                _localOmega = Vector3.zero;
            }
        }

        void StepLoop(Vector3 pos, Quaternion rot, Vector3 vel, float dt)
        {
            float twoPi = Mathf.PI * 2f;
            float e = FlightLoopEccentricity;
            float mass = Mathf.Max(100f, Body.mass);
            float gravity = Mathf.Max(1f, -Physics.gravity.y);

            float theta = _manLoopAngle;
            float omegaAngle = _manLoopOmegaBase * (1f - e * Mathf.Cos(theta));
            float nextAngle = theta + omegaAngle * dt;
            bool finished = nextAngle >= twoPi;
            if (finished) nextAngle = twoPi;

            float midTheta = 0.5f * (theta + nextAngle);
            float cosMid = Mathf.Cos(midTheta);
            float sinMid = Mathf.Sin(midTheta);

            // Follow course curvature gently during forward-moving parts of the loop.
            if (cosMid > 0.2f && TrackRef != null && TrackRef.Count > 0)
            {
                _wpHint = TrackRef.NearestIndex(pos, _wpHint, 20);
                Vector3 trackFwd = TrackRef.Forward(_wpHint);
                trackFwd.y = 0f;
                if (trackFwd.sqrMagnitude > 1e-4f && Vector3.Dot(trackFwd, _manFwd) > 0.25f)
                {
                    _manFwd = Vector3.RotateTowards(_manFwd, trackFwd.normalized, FlightLoopTrackCurveRate * dt, 0f).normalized;
                    _manRight = Vector3.Cross(Vector3.up, _manFwd).normalized;
                }
            }

            // Physical speed trade with height: climbing loses speed via -g*sin(theta), diving gains it back.
            float rawMult = SpeedMultiplier();
            float effMult = BoostTimer > 0f ? Mathf.Min(rawMult, FlightBoostSpeedMultCap) : rawMult;
            float targetCruise = Mathf.Max(8f, TopSpeed * effMult);
            float q = 0.5f * FlightAirDensityKgM3 * _manLoopSpeed * _manLoopSpeed;
            float loopDrag = q * FlightWingAreaM2 * (FlightCd0 + 0.035f);
            float loopThrust = ComputePropThrust(_manLoopSpeed, targetCruise, mass * gravity, false, PowerMultiplier());
            float speedAccel = (loopThrust - loopDrag) / mass - gravity * sinMid;
            _manLoopSpeed = Mathf.Clamp(_manLoopSpeed + speedAccel * dt, FlightLoopMinApexSpeedMs, FlightMaxAirspeedMs);

            Vector3 tangent = _manFwd * cosMid + Vector3.up * sinMid;
            Vector3 desiredVel = tangent * _manLoopSpeed;

            // Safety floor on descent so exit never dips below entry or skim height.
            if (midTheta > Mathf.PI)
            {
                float floorY = (TrackRef != null && TrackRef.Count > 0)
                    ? (TrackRef.Point(_wpHint).y + FlightMinSkimAltM)
                    : FlightMinSkimAltM;
                float safeY = Mathf.Max(_manStartY - 0.5f, floorY);
                if (pos.y + desiredVel.y * dt < safeY)
                    desiredVel.y = Mathf.Max(desiredVel.y, (safeY - pos.y) / dt);
            }

            Vector3 dv = (desiredVel - vel) * Mathf.Clamp01(FlightManoeuvreVelGainPerSec * dt);
            dv = Vector3.ClampMagnitude(dv, FlightMaxLinearAccelMs2 * dt);
            Body.AddForce(dv, ForceMode.VelocityChange);
            _expectedVelocity = vel + dv;
            _hasExpectedVelocity = true;

            // Pitch through a full 360 deg vertical loop while keeping wings level in the loop plane.
            float cosNext = Mathf.Cos(nextAngle);
            float sinNext = Mathf.Sin(nextAngle);
            Vector3 nextFwd = _manFwd * cosNext + Vector3.up * sinNext;
            Vector3 nextUp = -_manFwd * sinNext + Vector3.up * cosNext;
            Quaternion targetRot = Quaternion.LookRotation(nextFwd, nextUp);

            Vector3 omega = ShortestArcAngularVelocity(rot, targetRot, dt);
            if (omega.sqrMagnitude > FlightMaxAngularVelRadPerSec * FlightMaxAngularVelRadPerSec)
                omega = omega.normalized * FlightMaxAngularVelRadPerSec;
            Body.angularVelocity = omega;
            _lastCommandedWorldOmega = omega;
            _localOmega = Quaternion.Inverse(rot) * omega;

            _manLoopAngle = nextAngle;
            _manTime += dt;

            // Pure vertical pitch loop: keep LeanDeg at 0 so RiderRig and StuntTracker read pure pitch.
            LeanDeg = 0f;
            PitchDeg = Mathf.Asin(Mathf.Clamp((rot * Vector3.forward).y, -1f, 1f)) * Mathf.Rad2Deg;
            _bankFraction = 0f;
            StallAmount = 0f;
            TipLoad = Mathf.Clamp01(0.45f + 0.55f * ((1f - e * cosMid) / (1f + e)));

            if (finished)
            {
                _manoeuvre = FlightManoeuvre.None;
                _localOmega = Vector3.zero;
            }
        }

        void CancelManoeuvre()
        {
            _manoeuvre = FlightManoeuvre.None;
            _manTime = 0f;
            _manLoopAngle = 0f;
        }

        // ---- Respawn, Teleport & Collision hooks ---------------------------------------
        void ResetFlightState()
        {
            CancelManoeuvre();
            _localOmega = Vector3.zero;
            _knockAngularVel = Vector3.zero;
            _lastCommandedWorldOmega = Vector3.zero;
            _knockRecoveryTimer = 0f;
            _stallRecoverTimer = 0f;
            _hasHoldPose = false;
            StallAmount = 0f;
            TipLoad = 0f;
            LeanDeg = 0f;
            PitchDeg = 0f;
            _bankFraction = 0f;
            _takeoffGraceTimer = FlightTakeoffGraceSec;

            if (Body != null)
            {
                EnsureFlightBodyConfigured();
                if (ControlsEnabled)
                {
                    // Resume flying cleanly instead of dropping from standstill after respawn or warp.
                    float launchSpeed = Mathf.Max(FlightRespawnMinSpeedMs, TopSpeed * FlightRespawnLaunchFrac);
                    Vector3 launchVel = transform.forward * launchSpeed;
                    Body.linearVelocity = launchVel;
                    Body.angularVelocity = Vector3.zero;
                    _expectedVelocity = launchVel;
                    _hasExpectedVelocity = true;
                    _flightHasLaunched = true;
                }
                else
                {
                    _expectedVelocity = Vector3.zero;
                    _hasExpectedVelocity = false;
                }
            }
            else
            {
                _hasExpectedVelocity = false;
            }
        }

        void OnFlightCollision(Collision collision)
        {
            if (collision == null || Body == null) return;
            float impact = collision.relativeVelocity.magnitude;
            if (impact < FlightCollisionMinImpactMs) return;

            Vector3 localNormal = Vector3.up;
            Vector3 localPoint = Vector3.zero;
            if (collision.contactCount > 0)
            {
                ContactPoint cp = collision.GetContact(0);
                localNormal = transform.InverseTransformDirection(cp.normal);
                localPoint = transform.InverseTransformPoint(cp.point);
            }

            // Wing or side hit rolls the plane away from the impact and peels the nose clear.
            // sideSign = -1 for right-side hit -> yaw left (-Y) and roll left (+Z).
            float sideSign = Mathf.Abs(localPoint.x) > 0.25f
                ? -Mathf.Sign(localPoint.x)
                : (Mathf.Abs(localNormal.x) > 0.1f ? Mathf.Sign(localNormal.x) : 1f);
            float strength = Mathf.Clamp01(impact / 16f);

            float rollKick = -sideSign * Mathf.Lerp(1.4f, FlightKnockMaxRateRadPerSec, strength);
            float yawKick = sideSign * FlightCollisionPeelRateRadPerSec * strength;
            float pitchKick = Mathf.Clamp(-localNormal.y * 1.1f * strength, -1.5f, 1.5f);

            _knockAngularVel = Vector3.ClampMagnitude(
                _knockAngularVel + new Vector3(pitchKick, yawKick, rollKick),
                FlightKnockMaxRateRadPerSec);

            float recover = Mathf.Clamp(
                FlightKnockMinRecoverSec + strength * (FlightKnockMaxRecoverSec - FlightKnockMinRecoverSec),
                FlightKnockMinRecoverSec, FlightKnockMaxRecoverSec);
            _knockRecoveryTimer = Mathf.Max(_knockRecoveryTimer, recover);
            _knockRecoveryDuration = Mathf.Max(_knockRecoveryDuration, _knockRecoveryTimer);
        }

        // ---- Math helpers --------------------------------------------------------------
        static float ComputeBankDeg(Vector3 right, Vector3 up)
        {
            if (right.y * right.y + up.y * up.y < 1e-4f) return 0f;
            return Mathf.Atan2(-right.y, up.y) * Mathf.Rad2Deg;
        }

        static Vector3 ShortestArcAngularVelocity(Quaternion from, Quaternion to, float dt)
        {
            Quaternion q = to * Quaternion.Inverse(from);
            if (q.w < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);

            float sinHalf = Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z);
            if (sinHalf < 1e-5f) return Vector3.zero;

            float angleRad = 2f * Mathf.Atan2(sinHalf, q.w);
            Vector3 axis = new Vector3(q.x, q.y, q.z) / sinHalf;
            return axis * (angleRad / Mathf.Max(1e-4f, dt));
        }

        /// <summary>Legacy lateral centering helper (unused while <see cref="FlightOwnsDynamics"/> is true).</summary>
        void ApplyFlightCentering()
        {
            if (TrackRef == null || TrackRef.Count == 0) return;

            _wpHint = TrackRef.NearestIndex(transform.position, _wpHint, 16);
            Vector3 c = TrackRef.Point(_wpHint);
            Vector3 right = TrackRef.Right(_wpHint);
            float lateral = Vector3.Dot(transform.position - c, right);
            float edge = TrackRef.Width * 0.5f - 1.5f;

            float excess = Mathf.Abs(lateral) - edge;
            if (excess <= 0f) return;

            Body.AddForce(-right * Mathf.Sign(lateral) * Mathf.Min(excess + 1f, 6f) * 3.5f,
                ForceMode.Acceleration);
        }
    }
}
