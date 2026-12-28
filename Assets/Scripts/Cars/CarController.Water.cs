using UnityEngine;

namespace CartoonRacer
{
    public partial class CarController
    {
        float _currentUntil;
        internal void CatchCurrent() => _currentUntil = Time.time + 1.05f;

        static readonly bool WaterOwnsDynamics = true;

        // =================================================================================
        //  NAMED WATER HULL CONSTANTS (grouped with units and one-line reasons)
        // =================================================================================

        // ---- Hull geometry (8 float points: bow, 2 fwd, 2 mid, 2 aft, stern) ------------
        const int WaterFloatPointCount = 8;             // points: hull buoyancy sampling probes
        const float BoatHullLength = 4.60f;             // m: displacement hull length (Boat)
        const float BoatHullWidth = 1.80f;              // m: displacement hull beam (Boat)
        const float SpeedboatHullLength = 5.00f;        // m: planing hull length (Speedboat)
        const float SpeedboatHullWidth = 1.60f;         // m: planing hull beam (Speedboat)
        const float BoatKeelY = 0.32f;                  // m: Boat midship keel local Y matching visual hull
        const float SpeedboatKeelY = 0.26f;             // m: Speedboat midship keel local Y matching visual hull
        const float BowRakeY = 0.10f;                   // m: upward bow-tip rake above midship keel
        const float FwdRakeY = 0.04f;                   // m: mild upward chine rise at forward station
        const float SternRakeY = 0.02f;                 // m: subtle transom rise at stern station
        const float BoatComY = 0.65f;                   // m: Boat CoM aligned near impact height to curb bump roll
        const float SpeedboatComY = 0.58f;              // m: Speedboat CoM aligned near impact height to curb bump roll
        const float BoatComZ = -0.10f;                  // m: slight aft CoM bias on Boat
        const float SpeedboatComZ = -0.18f;             // m: aft racing CoM bias on Speedboat

        // ---- Buoyancy & vertical damping (semi-implicit safe at dt = 0.02 s) ------------
        const float WaterBuoyancyStiffness = 42.0f;     // (m/s^2)/m: total buoyancy stiffness (~1.03 Hz heave)
        const float WaterBuoyancySatDepth = 1.15f;      // m: smooth saturation depth preventing catapult impulses
        const float WaterDampDown = 9.5f;               // 1/s: vertical compression damping on wave entry
        const float WaterDampUp = 5.4f;                 // 1/s: lighter rebound damping preserving crest jumps
        const float WaterMaxPointUpAccel = 7.5f;        // m/s^2: per-point upward buoyancy accel clamp (dt-safe)
        const float WaterMaxPointDownAccel = 3.2f;      // m/s^2: per-point downward suction/damping clamp
        const float WaterBodyLinearDamping = 0.04f;     // 1/s: light airborne drag (water drag applied explicitly)
        const float WaterBodyAngularDamping = 0.35f;    // 1/s: baseline angular damping (hydro damping explicit)

        // ---- Planing lift & hump transition (v^2 lift -> bow rises then settles) --------
        const float BoatPlaningLiftMax = 3.60f;         // m/s^2: max hydrodynamic planing lift on Boat
        const float SpeedboatPlaningLiftMax = 4.65f;    // m/s^2: max hydrodynamic planing lift on Speedboat
        const float PlaningDepthFull = 0.18f;           // m: submersion depth where full planing lift acts
        const float BoatPlaningEnterRatio = 0.62f;      // unitless: SpeedFactor threshold to enter IsPlaning (Boat)
        const float BoatPlaningExitRatio = 0.52f;       // unitless: SpeedFactor hysteresis exit for IsPlaning (Boat)
        const float SpeedboatPlaningEnterRatio = 0.50f; // unitless: SpeedFactor threshold to enter IsPlaning (Speedboat)
        const float SpeedboatPlaningExitRatio = 0.42f;  // unitless: SpeedFactor hysteresis exit for IsPlaning (Speedboat)

        // ---- Wave-crest & wake-ramp launching (0.3 .. 0.9 s air time on open sea) -------
        const float WaveRampMinSpeed = 11.0f;           // m/s: minimum forward speed to launch off wave crests
        const float WaveRampMinSlope = 0.025f;          // unitless: minimum rising face slope before ramp lift kicks in
        const float BoatWaveRampGain = 3.1f;            // 1/s: hydrodynamic wave-face ramp lift gain (Boat)
        const float SpeedboatWaveRampGain = 4.3f;       // 1/s: hydrodynamic wave-face ramp lift gain (Speedboat)
        const float WaveRampMaxAccel = 22.0f;           // m/s^2: clamp on ramp-launch upward acceleration
        const float BoatMaxLaunchUpSpeed = 3.5f;        // m/s: vertical launch cap (~0.70 s max air, clears no walls)
        const float SpeedboatMaxLaunchUpSpeed = 4.5f;   // m/s: vertical launch cap (~0.90 s max air, clears no walls)

        // ---- Stick wave-hop & lean launch constants (player UseLean only) ---------------
        const float BoatPullMaxLaunchScale = 0.45f;     // unitless: Boat max launch speed boost at full pull back
        const float SpeedboatPullMaxLaunchScale = 0.15f;// unitless: Speedboat max launch speed boost at full pull back
        const float WaterPushMaxLaunchScale = 0.45f;    // unitless: max launch speed reduction at full push forward
        const float WaterPullRampScale = 0.45f;         // unitless: wave ramp force boost at full pull back
        const float WaterPushRampScale = 0.75f;         // unitless: wave ramp force reduction at full push forward
        const float WaterHopRiseClamp = 4.0f;           // m/s: clamp on filtered wave vertical rise speed
        const float WaterHopRiseSmooth = 14.0f;         // 1/s: low-pass smoothing rate on hull wave rise speed
        const float WaterHopPeakResetRise = -0.1f;      // m/s: downward wave speed clearing tracked crest peak
        const float WaterHopMinPeak = 0.18f;            // m/s: minimum wave rise peak to count as a crest
        const float WaterHopCrestFrac = 0.4f;           // unitless: crest trigger fraction of recent peak rise
        const float WaterHopMinLean = 0.3f;             // unitless: minimum pull-back lean required to hop a crest
        const float WaterHopMinContact = 0.2f;          // unitless: minimum hull water contact required to push off
        const float WaterHopMinUpDot = 0.75f;           // unitless: minimum hull uprightness for a clean wave hop
        const float WaterHopMinSpeedFrac = 0.45f;       // unitless: minimum forward speed share of TopSpeed to hop
        const float BoatHopSpeed = 5.0f;                // m/s: Boat crest-hop upward speed at full pull back
        const float SpeedboatHopSpeed = 4.6f;           // m/s: Speedboat crest-hop upward speed at full pull back
        const float WaterHopPeakScaleMin = 0.65f;       // unitless: minimum hop scale on small waves
        const float WaterHopCooldown = 0.9f;            // s: minimum interval between wave crest hops

        // ---- Stern thrust, drag & top-speed governor (within 6% of classic lap times) ---
        const float SternWetFullDepth = 0.12f;          // m: aft/stern submersion giving 100% prop bite
        const float WaterLinearDrag = 0.08f;            // 1/s: linear wetted-hull skin drag
        const float WaterQuadDrag = 0.0021f;            // 1/m: quadratic displacement hull wave-making drag
        const float WaterPlaningDragScale = 0.62f;      // unitless: wetted-area drag drop while planing
        const float WaterOverspeedDrag = 3.5f;          // 1/s: soft governor matching classic top-speed cap
        const float WaterTurnSpeedDrag = 1.45f;         // m/s^2: mild speed scrub when carving hard
        const float WaterFreezeBrakeDrag = 14.0f;       // m/s^2: stopping deceleration while frozen
        const float WaterGridHoldDamp = 4.5f;           // 1/s: horizontal rest damping during start countdown
        const float WaterShallowOffRoadSpeed = 0.88f;   // unitless: mild shallow-edge speed factor near walls
        const float WaterShallowOffRoadDrag = 1.0f;     // m/s^2: mild shallow-edge drag near walls

        // ---- Rudder, keel side drag (carving) & real inward banking roll moment ---------
        const float BoatRudderFlowSpeed = 7.5f;         // m/s: speed where Boat rudder reaches full flow authority
        const float SpeedboatRudderFlowSpeed = 9.5f;    // m/s: speed where Speedboat rudder reaches full flow authority
        const float BoatRudderResponse = 5.4f;          // 1/s: Boat yaw-rate tracking gain
        const float SpeedboatRudderResponse = 6.4f;     // 1/s: Speedboat yaw-rate tracking gain
        const float BoatKeelGrip = 3.8f;                // 1/s: Boat lateral keel resistance for carving
        const float SpeedboatKeelGrip = 4.8f;           // 1/s: Speedboat lateral keel resistance for carving
        const float WaterDriftKeelGrip = 1.65f;         // 1/s: reduced lateral keel grip during handbrake drift
        const float WaterContactGripCap = 1.2f;         // 1/s: lateral grip cap during boat-on-boat separation
        const float WaterSlipperyGripScale = 0.38f;     // unitless: keel grip scale under slippery hazard
        const float WaterLateralClampRatio = 0.82f;     // unitless: max fraction of lateral velocity cancelled per step
        const float BoatBankTargetDeg = 16.0f;          // deg: Boat inward carve bank target (carves cleanly up to ~30 deg)
        const float SpeedboatBankTargetDeg = 20.0f;     // deg: Speedboat inward carve bank target (carves up to ~30 deg)
        const float BoatHydroBankMoment = 13.5f;        // rad/s^2: Boat hydrodynamic rudder/chine inward roll moment
        const float SpeedboatHydroBankMoment = 18.0f;   // rad/s^2: Speedboat hydrodynamic rudder/chine inward roll moment
        const float WaterBankRollGain = 18.0f;          // 1/s^2: bank-angle regulator gain balancing buoyancy roll stiffness
        const float WaterRollDampWet = 6.2f;            // 1/s: hydrodynamic roll angular damping while wet
        const float WaterPitchDampWet = 5.0f;           // 1/s: hydrodynamic pitch angular damping while wet

        // ---- Airborne trajectory alignment & player stunt allowance ---------------------
        const float AirWeathervaneGain = 4.6f;          // 1/s^2: gentle bow alignment toward airborne flight direction
        const float AirYawDamp = 2.6f;                  // 1/s: airborne yaw angular damping
        const float AirPitchPathFollow = 0.65f;         // unitless: share of trajectory slope followed in flight
        const float AirPitchMinDeg = -2.0f;             // deg: flat-landing lower pitch floor (prevents nose-diving)
        const float AirPitchMaxDeg = 14.0f;             // deg: upper pitch ceiling following crest climb
        const float AirPitchTrackGain = 9.5f;           // 1/s^2: smooth pitch alignment to flight arc
        const float AirRollLevelGain = 8.5f;            // 1/s^2: smooth airborne roll levelling
        const float WaterRollPitchDampAir = 3.2f;       // 1/s: airborne roll/pitch damping for flat landings
        const float AirStuntSpinRate = 6.2f;            // rad/s: player-requested aerial spin yaw rate (~355 deg/s)
        const float AirStuntFlipAccel = 18.0f;          // rad/s^2: player-requested aerial flip pitch acceleration

        // ---- Anti-stuffing (bow must not dig into following waves at speed) -------------
        const float BowStuffStartDeg = -2.0f;           // deg: nose-down threshold where anti-stuffing engages at speed
        const float BowStuffHardDeg = -7.5f;            // deg: nose-down angle where downward pitch rate caps to 0
        const float BowStuffMinSpeed = 7.0f;            // m/s: minimum forward speed for anti-stuffing protection
        const float BowAntiStuffGain = 34.0f;           // 1/s^2: progressive nose-up restoring stiffness against stuffing
        const float BowFlareLiftGain = 5.5f;            // m/s^2: dynamic upward flare lift on dipping bow/fwd stations
        const float SternPitchDownAttenMax = 0.42f;     // unitless: share of stern buoyancy shifted to CoM to curb pitch-down
        const float BowStuffFreeRateRad = 2.2f;         // rad/s: allowed nose-down rate when pitch is safely positive

        // ---- Roll envelope (30 carve / 45 rough / <=60 pack / <1 s capsize) & anti-sink -
        const float WaterRightingStartDeg = 30.0f;      // deg: submerged-side righting starts past normal 30 deg carve
        const float WaterRightingRoughDeg = 45.0f;      // deg: rough-water threshold where strong righting builds
        const float WaterRightingGain = 26.0f;          // 1/s^2: linear submerged-side buoyancy righting stiffness
        const float WaterRightingQuadGain = 95.0f;      // 1/s^2/rad: quadratic gunwale-submersion righting term
        const float WaterOutwardGuardStartDeg = 32.0f;  // deg: angle where outward roll-rate cap begins tapering
        const float WaterOutwardGuardHardDeg = 53.0f;   // deg: angle where outward roll rate reaches 0 (prevents >60 deg)
        const float WaterContactGuardStartDeg = 28.0f;  // deg: tighter outward roll-rate start during boat-on-boat contact
        const float WaterContactGuardHardDeg = 46.0f;   // deg: tighter outward roll-rate zero point during boat contact
        const float WaterOutwardMaxRate = 3.0f;         // rad/s: allowed outward roll rate at guard start
        const float WaterCapsizeRightingAccel = 46.0f;  // rad/s^2: strong capsize righting (rights 180 deg in <1.0 s)
        const float WaterCapsizeRollDamp = 6.2f;        // 1/s: heavy damping during capsize recovery (no overshoot)
        const float WaterCapsizeMaxAngAccel = 56.0f;    // rad/s^2: angular acceleration ceiling during capsize recovery
        const float WaterCapsizeKeepSpeedFrac = 0.52f;  // unitless: fraction of speed preserved after righting from inverted
        const float WaterCapsizeDragScale = 0.22f;      // unitless: reduced hull drag while inverted so speed survives roll-back
        const float WaterPitchLimitDeg = 28.0f;         // deg: protective pitch righting angle
        const float WaterPitchRightingGain = 26.0f;     // 1/s^2: protective pitch righting stiffness
        const float WaterMaxSinkDepth = 1.55f;          // m: emergency reserve buoyancy depth so boats never sink
        const float WaterAntiSinkAccel = 32.0f;         // m/s^2: emergency upward reserve buoyancy acceleration
        const float WaterMaxAngAccel = 48.0f;           // rad/s^2: hard clamp on normal roll/pitch angular acceleration

        // ---- Shore/canal walls & boat-on-boat fender protection -------------------------
        const float WallGlanceKeepFrac = 0.94f;         // unitless: speed kept along wall on glancing slide (~6% loss)
        const float WallFrontalKeepFrac = 0.36f;        // unitless: speed kept along wall direction on frontal hit (~35%)
        const float WallGlanceCosEnd = 0.35f;           // unitless: hit cosine below which contact is pure glance
        const float WallFrontalCosFull = 0.75f;         // unitless: hit cosine above which contact is full frontal
        const float WallMaxYawRateRad = 90f * Mathf.Deg2Rad; // rad/s: strict <= 90 deg/s spin ceiling on wall hits
        const float WallMaxRollPitchRate = 1.2f;        // rad/s: roll/pitch rate clamp during wall contact
        const float WallContactHoldSeconds = 0.25f;     // s: wall-spin guard duration after touching a shore/canal wall
        const float BoatFenderMarginLat = 0.28f;        // m: proactive lateral fender buffer before PhysX gunwale climb
        const float BoatFenderMarginLon = 0.24f;        // m: proactive longitudinal fender buffer between hulls
        const float BoatFenderSeparationAccel = 22.0f;  // m/s^2: CoM-level horizontal separation preventing pack welding
        const float BoatContactMaxRollRate = 1.6f;      // rad/s: roll-rate clamp during boat-on-boat contact
        const float CollisionRollPitchDamp = 0.45f;     // unitless: roll/pitch spike damping in OnWaterCollision
        const float CollisionMaxRollPitchRate = 2.0f;   // rad/s: post-impact roll/pitch spin clamp

        // ---- Touchdown nose-dive penalty (25%) & bow-slam impact ------------------------
        const float WaterJumpLandMinAir = 0.18f;        // s: minimum air time before landing attitude check triggers
        const float WaterNoseLandSafeDeg = -6.0f;       // deg: flat-landing pitch threshold (keeps 100% speed)
        const float WaterNoseLandFullDeg = -16.0f;      // deg: steep nose-dive pitch for full 25% speed loss
        const float WaterNoseLandMaxLoss = 0.25f;       // unitless: maximum forward speed fraction lost on nose landing
        const float BowSlamMinSpeed = 2.6f;             // m/s: downward bow entry speed required to trigger bow slam
        const float BowSlamFullSpeed = 7.0f;            // m/s: downward bow entry speed for maximum slam intensity
        const float BowSlamDecelDuration = 0.22f;       // s: short deceleration pulse duration after bow slam
        const float BowSlamDecelMax = 7.5f;             // m/s^2: peak short deceleration during bow slam
        const float BowSlamCooldown = 0.38f;            // s: minimum interval between consecutive bow slams

        // Static per-point buoyancy weights (sum = 8.0, longitudinally & laterally symmetric).
        static readonly float[] WaterPointWeight =
        {
            0.70f,          // 0: bow
            1.05f, 1.05f,   // 1,2: forward port/starboard
            1.20f, 1.20f,   // 3,4: midship port/starboard
            1.05f, 1.05f,   // 5,6: aft port/starboard
            0.70f           // 7: stern
        };

        // Planing hump bias (peaks mid-speed: lifts bow up onto the bow wave).
        static readonly float[] WaterHumpLiftBias =
        {
            1.45f,          // bow
            1.30f, 1.30f,   // fwd
            0.85f, 0.85f,   // mid
            0.40f, 0.40f,   // aft
            0.25f           // stern
        };

        // Planing pad bias (high speed: lifts mid/aft hull so bow settles flat on the plane).
        static readonly float[] WaterPlaneLiftBias =
        {
            0.35f,          // bow
            0.70f, 0.70f,   // fwd
            1.15f, 1.15f,   // mid
            1.35f, 1.35f,   // aft
            1.05f           // stern
        };

        // Preallocated zero-alloc query buffers shared across boats (single-threaded physics step).
        static readonly Collider[] _waterOverlapBuf = new Collider[16];
        static readonly RaycastHit[] _waterWallRayBuf = new RaycastHit[8];

        // ---- Per-boat runtime state (zero per-step allocations) -------------------------
        readonly Vector3[] _waterLocalPts = new Vector3[WaterFloatPointCount];
        readonly Vector3[] _waterWorldPts = new Vector3[WaterFloatPointCount];
        readonly float[] _waterPointY = new float[WaterFloatPointCount];
        readonly float[] _waterPointDepth = new float[WaterFloatPointCount];

        bool _waterPointsReady;
        VehicleType _waterPointsVehicle;
        int _waterFloorRev = -1;
        int _waterAuditEpoch;
        int _waterAuditStep = -1;
        bool _bowWasDry;
        float _bowSlamCooldownTimer;
        float _bowSlamDecelTimer;
        float _bowSlamDecelStrength;
        float _waterFallbackCourseY;
        bool _waterHasFallbackCourseY;
        float _waterTrackLateral;
        float _wallContactTimer;
        bool _wasCapsized;
        float _capsizeSavedSpeed;
        BoxCollider _waterBoxCollider;
        bool _waterHumanChecked;
        bool _waterIsHumanPlayer;
        float _hopLastH;
        float _hopRise;
        float _hopPeak;
        float _hopWait;
        bool _hopPrimed;

        bool WaterOwnsSuspension()
        {
            return true;
        }

        bool WaterOwnsUprighting()
        {
            return true;
        }

        Vector3[] BuildWaterSprings()
        {
            EnsureWaterFloatPoints();
            if (Vehicle == VehicleType.Speedboat)
            {
                return new[]
                {
                    new Vector3(-0.68f, RideHeight,  1.25f),
                    new Vector3( 0.68f, RideHeight,  1.25f),
                    new Vector3(-0.76f, RideHeight, -1.25f),
                    new Vector3( 0.76f, RideHeight, -1.25f)
                };
            }
            return new[]
            {
                new Vector3(-0.78f, RideHeight,  1.15f),
                new Vector3( 0.78f, RideHeight,  1.15f),
                new Vector3(-0.84f, RideHeight, -1.15f),
                new Vector3( 0.84f, RideHeight, -1.15f)
            };
        }

        void EnsureWaterFloatPoints()
        {
            if (_waterPointsReady && _waterPointsVehicle == Vehicle) return;
            _waterPointsReady = true;
            _waterPointsVehicle = Vehicle;

            bool isSpeedboat = Vehicle == VehicleType.Speedboat;
            float halfL = (isSpeedboat ? SpeedboatHullLength : BoatHullLength) * 0.5f;
            float halfW = (isSpeedboat ? SpeedboatHullWidth : BoatHullWidth) * 0.5f;
            float keelY = isSpeedboat ? SpeedboatKeelY : BoatKeelY;

            // The coracle's bow sits much closer to the centre than a planing hull.
            if (Machine == MachineId.Quffa) halfW = halfL = 1.14f;
            if (Machine == MachineId.Airboat) { halfW = 1.02f; halfL = 2.27f; }

            // 8 float points: bow, two forward, two mid, two aft, stern.
            _waterLocalPts[0] = new Vector3( 0f,             keelY + BowRakeY,   halfL);
            _waterLocalPts[1] = new Vector3(-halfW * 0.86f,  keelY + FwdRakeY,   halfL * 0.50f);
            _waterLocalPts[2] = new Vector3( halfW * 0.86f,  keelY + FwdRakeY,   halfL * 0.50f);
            _waterLocalPts[3] = new Vector3(-halfW,          keelY,              0f);
            _waterLocalPts[4] = new Vector3( halfW,          keelY,              0f);
            _waterLocalPts[5] = new Vector3(-halfW * 0.94f,  keelY,             -halfL * 0.50f);
            _waterLocalPts[6] = new Vector3( halfW * 0.94f,  keelY,             -halfL * 0.50f);
            _waterLocalPts[7] = new Vector3( 0f,             keelY + SternRakeY, -halfL);
        }

        void ConfigureWater(VehicleType vehicle)
        {
            if (vehicle == VehicleType.Boat)
            {
                // Heavy displacement hull: 4.6 m x 1.8 m, stable carve, climbs swell solidly.
                RideHeight = 1.15f;
                SuspensionTravel = 0.9f;
                SpringStrength = 85f;
                SpringDamper = 8f;
                DownForce = 5f;
                Grip = 2.6f;
                DriftGrip = 1.4f;
                TurnSpeed = 84f;
                TopSpeed = 26f;
                EnginePower = 18f;
                RollingDrag = 2.4f;
            }
            else if (vehicle == VehicleType.Speedboat)
            {
                // Planing race hull: 5.0 m x 1.6 m, rides high on the plane, catches big wave air.
                RideHeight = 1.05f;
                SuspensionTravel = 0.8f;
                SpringStrength = 105f;
                SpringDamper = 7.5f;
                DownForce = 7f;
                Grip = 3.4f;
                DriftGrip = 1.6f;
                TurnSpeed = 96f;
                TopSpeed = 38f;
                EnginePower = 30f;
                RollingDrag = 1.5f;
                BrakePower = 17f;
                ReversePower = 7f;
            }

            _waterPointsReady = false;
            EnsureWaterFloatPoints();

            if (Body != null)
            {
                Body.linearDamping = WaterBodyLinearDamping;
                Body.angularDamping = WaterBodyAngularDamping;
            }
        }

        float WaterRideHeightOffset()
        {
            return 0f;
        }

        void GetWaterSteeringAuthority(out float authority, out float response)
        {
            if (Vehicle == VehicleType.Boat)
            {
                authority = Mathf.Clamp01(Mathf.Abs(ForwardSpeed) / BoatRudderFlowSpeed)
                            * (0.45f + 0.55f * Mathf.Clamp01(Input.Throttle));
                response = BoatRudderResponse;
            }
            else
            {
                authority = Mathf.Clamp01(Mathf.Abs(ForwardSpeed) / SpeedboatRudderFlowSpeed);
                response = SpeedboatRudderResponse;
            }
        }

        void ApplyWaterTurnDrag(ref Vector3 local, float dt)
        {
            float bite = Mathf.Abs(Input.Steer) * Mathf.Clamp01(Mathf.Abs(ForwardSpeed) / 8f);
            if (bite > 0.05f)
                local.z = Mathf.MoveTowards(local.z, 0f, bite * WaterTurnSpeedDrag * dt);
        }

        float WaterSelfLevelStrength()
        {
            return Vehicle == VehicleType.Speedboat ? 4f : 2.5f;
        }

        void GetWaterBank(out float steer, out float rollDeg)
        {
            // Keep shader waves ticking even on camera orbits; hull banks physically via roll moment.
            WaterSurface.PushToShader();
            steer = 0f;
            rollDeg = 0f;
        }

        /// <summary>Per-step water physics hook (unused when <see cref="WaterOwnsDynamics"/> is true).</summary>
        void StepWater(float dt)
        {
        }

        /// <summary>
        /// Full 8-point buoyant hull simulation: shared wave surface + other boats' Kelvin wakes,
        /// saturating buoyancy, vertical damping, v^2 planing hump/plane transition, crest jumps,
        /// buoyant buoy/log interactions, soft wall slides/bounces, pack roll guard (&lt;= 60 deg),
        /// anti-stuffing bow protection, airborne trajectory alignment, and &lt; 1 s capsize recovery.
        /// </summary>
        void StepWaterDynamics(float dt)
        {
            if (Body == null || dt <= 1e-5f) return;

            // 1. Advance deterministic wave clock & edit-mode floating obstacles once per fixed step.
            WaterSurface.StepAuditClock(dt, ref _waterAuditEpoch, ref _waterAuditStep);
            WaterSurface.PushToShader();

            EnsureWaterFloatPoints();
            if (_waterBoxCollider == null) _waterBoxCollider = GetComponent<BoxCollider>();
            if (!_waterHumanChecked)
            {
                _waterHumanChecked = true;
                _waterIsHumanPlayer = IsPlayer && GetComponent<PlayerCarController>() != null;
            }

            if (Body.linearDamping != WaterBodyLinearDamping)
                Body.linearDamping = WaterBodyLinearDamping;
            if (Body.angularDamping != WaterBodyAngularDamping)
                Body.angularDamping = WaterBodyAngularDamping;

            if (_waterFloorRev != WaterSurface.TrackFieldRevision)
                SyncWaterFloorCollisionIgnore();

            MovingObstacle.StepFloatingForAudit(dt, _waterAuditEpoch, _waterAuditStep);

            // Override ApplyWeightTransfer's outward car CoM shift with a mid-hull CoM near impact height.
            bool isSpeedboat = Vehicle == VehicleType.Speedboat;
            float hullLen = isSpeedboat ? SpeedboatHullLength : BoatHullLength;
            float hullHalfL = hullLen * 0.5f;
            float hullHalfW = (isSpeedboat ? SpeedboatHullWidth : BoatHullWidth) * 0.5f;
            Body.centerOfMass = new Vector3(0f,
                isSpeedboat ? SpeedboatComY : BoatComY,
                isSpeedboat ? SpeedboatComZ : BoatComZ);

            if (_bowSlamCooldownTimer > 0f) _bowSlamCooldownTimer -= dt;
            if (_bowSlamDecelTimer > 0f) _bowSlamDecelTimer -= dt;
            if (_wallContactTimer > 0f) _wallContactTimer -= dt;

            // 2. Gather hull orientation, horizontal basis, and cached course elevation fallback.
            Vector3 pos = transform.position;
            Vector3 fwd = transform.forward;
            Vector3 right = transform.right;
            Vector3 up = transform.up;

            Vector3 flatFwd = new Vector3(fwd.x, 0f, fwd.z);
            float flatFwdLen = flatFwd.magnitude;
            flatFwd = flatFwdLen > 0.001f ? (flatFwd / flatFwdLen) : Vector3.forward;
            Vector3 flatRight = new Vector3(flatFwd.z, 0f, -flatFwd.x);

            float upDot = Vector3.Dot(up, Vector3.up);
            float rightDot = Vector3.Dot(right, Vector3.up);
            float leanRad = Mathf.Atan2(-rightDot, upDot);
            if (upDot < -0.99f && Mathf.Abs(rightDot) < 0.005f)
                leanRad = Mathf.PI; // break exact 180-deg symmetry deterministically
            LeanDeg = leanRad * Mathf.Rad2Deg;
            PitchDeg = Mathf.Asin(Mathf.Clamp(fwd.y, -1f, 1f)) * Mathf.Rad2Deg;

            // Track upside-down capsize state so inverted boats right within < 1 s and keep half speed.
            Vector3 startVel = Body.linearVelocity;
            float startHorizSpd = Mathf.Sqrt(startVel.x * startVel.x + startVel.z * startVel.z);
            if (upDot < 0.25f)
            {
                if (!_wasCapsized)
                    _capsizeSavedSpeed = startHorizSpd;
                else if (startHorizSpd > _capsizeSavedSpeed)
                    _capsizeSavedSpeed = startHorizSpd;
                _wasCapsized = true;
            }
            else if (_wasCapsized && upDot >= 0.72f)
            {
                float minKept = _capsizeSavedSpeed * WaterCapsizeKeepSpeedFrac;
                float curFwd = Vector3.Dot(startVel, flatFwd);
                if (minKept > 1f && curFwd < minKept)
                {
                    Vector3 v = Body.linearVelocity;
                    v += flatFwd * (minKept - curFwd);
                    Body.linearVelocity = v;
                }
                _wasCapsized = false;
                _capsizeSavedSpeed = 0f;
            }

            float fallbackCourseY = SampleFallbackCourseY(pos);

            // 3. Evaluate all 8 float points against course height + shared waves + OTHER boats' wakes.
            float spd = Mathf.Max(0f, ForwardSpeed);
            float vNorm = Mathf.Clamp(spd / Mathf.Max(1f, TopSpeed), 0f, 1.35f);
            float vSq = vNorm * vNorm;
            float humpFactor = Mathf.Clamp01((vNorm - 0.16f) / 0.34f) * (1f - Mathf.Clamp01((vNorm - 0.56f) / 0.34f));
            float planeFactor = Mathf.Clamp01((vNorm - 0.40f) / 0.32f);
            float maxPlaningLift = isSpeedboat ? SpeedboatPlaningLiftMax : BoatPlaningLiftMax;

            // Following-wave anti-stuffing parameters: limit stern pitch-down moment & boost bow flare lift.
            float stuffSpeedScale = Mathf.Clamp01((spd - BowStuffMinSpeed) / Mathf.Max(4f, TopSpeed * 0.45f));
            float noseDipT = Mathf.Clamp01((BowStuffStartDeg - PitchDeg) / Mathf.Max(1f, BowStuffStartDeg - BowStuffHardDeg));
            float sternAtten = noseDipT * stuffSpeedScale * SternPitchDownAttenMax;

            int wetPoints = 0;
            float contactWeightSum = 0f;
            float waterYAvg = 0f;
            float waveTime = WaterSurface.Now;
            Vector3 normalSum = Vector3.zero;
            Vector3 bowPointVel = Vector3.zero;
            float bowWaterVelY = 0f;
            float bowWaveWakeH = 0f;
            float sternWaveWakeH = 0f;
            float shiftedCenterBuoyAccel = 0f;

            for (int i = 0; i < WaterFloatPointCount; i++)
            {
                Vector3 wp = transform.TransformPoint(_waterLocalPts[i]);
                _waterWorldPts[i] = wp;

                float courseY = WaterSurface.HasTrackField
                    ? WaterSurface.BaseHeight(wp.x, wp.z)
                    : fallbackCourseY;
                float waveH = WaterSurface.Height(wp.x, wp.z, waveTime);
                float wakeH = WaterWakeMarks.SampleWakeHeight(wp.x, wp.z, this);
                float surfaceY = courseY + waveH + wakeH;

                if (i == 0) bowWaveWakeH = waveH + wakeH;
                else if (i == 7) sternWaveWakeH = waveH + wakeH;

                _waterPointY[i] = surfaceY;
                waterYAvg += surfaceY;

                float depth = surfaceY - wp.y;
                _waterPointDepth[i] = depth;

                if (depth > 0f)
                {
                    wetPoints++;
                    float pointWeight = WaterPointWeight[i];
                    float frac = pointWeight * (1f / WaterFloatPointCount);
                    contactWeightSum += pointWeight * Mathf.Clamp01(depth / 0.16f);

                    // Saturating buoyancy: grows smoothly with depth and saturates so plunges never explode.
                    float effDepth = depth / (1f + depth / WaterBuoyancySatDepth);
                    float buoyAccel = frac * WaterBuoyancyStiffness * effDepth;

                    // Vertical damping per point against live wave vertical speed (asymmetric entry vs rebound).
                    Vector3 ptVel = Body.GetPointVelocity(wp);
                    float waterVelY = WaterSurface.Velocity(wp.x, wp.z, waveTime);
                    float relVy = ptVel.y - waterVelY;
                    float dampRate = relVy < 0f ? WaterDampDown : WaterDampUp;
                    float dampAccel = -frac * relVy * dampRate;

                    if (i == 0)
                    {
                        bowPointVel = ptVel;
                        bowWaterVelY = waterVelY;
                    }

                    // Planing lift with speed^2: forward bias through the hump, shifting aft onto the plane.
                    float planingAccel = 0f;
                    if (spd > 2.5f)
                    {
                        float wetScale = Mathf.Clamp01(depth / PlaningDepthFull);
                        float liftBias = Mathf.Lerp(WaterHumpLiftBias[i], WaterPlaneLiftBias[i], planeFactor);
                        float phaseScale = Mathf.Clamp01(humpFactor * 0.85f + planeFactor);
                        planingAccel = frac * maxPlaningLift * vSq * phaseScale * liftBias * wetScale;

                        // Dynamic bow flare lift keeps the nose proud if dipping in following seas.
                        if (i <= 2 && noseDipT > 0.01f)
                            planingAccel += frac * BowFlareLiftGain * vSq * noseDipT * wetScale;
                    }

                    float totalUp = Mathf.Clamp(buoyAccel + dampAccel + planingAccel,
                        -WaterMaxPointDownAccel, WaterMaxPointUpAccel);

                    // Smoothly shift a share of extreme aft/stern upward force to CoM when nose is dipping
                    // at speed, preventing following-wave pitch-down stuffing without losing heave support.
                    if (i >= 5 && totalUp > 0f && sternAtten > 0.001f)
                    {
                        float shift = totalUp * sternAtten;
                        shiftedCenterBuoyAccel += shift;
                        totalUp -= shift;
                    }

                    Body.AddForceAtPosition(Vector3.up * totalUp, wp, ForceMode.Acceleration);
                    normalSum += WaterSurface.Normal(wp.x, wp.z, waveTime);
                }
            }

            if (shiftedCenterBuoyAccel > 0f)
                Body.AddForce(Vector3.up * shiftedCenterBuoyAccel, ForceMode.Acceleration);

            waterYAvg *= (1f / WaterFloatPointCount);
            WaterContact = Mathf.Clamp01(contactWeightSum * (1f / WaterFloatPointCount));

            // Inverted-hull reserve buoyancy keeps an upside-down hull floating high while it rights.
            if (upDot < 0.25f && pos.y < waterYAvg + 0.15f)
            {
                float invDepth = Mathf.Clamp((waterYAvg + 0.15f) - pos.y, 0f, 1.5f);
                Body.AddForce(Vector3.up * (10.5f + invDepth * 14f), ForceMode.Acceleration);
            }

            // Stern & aft wetness controls prop thrust and rudder bite.
            float wStern = Mathf.Clamp01(_waterPointDepth[7] / SternWetFullDepth);
            float wAftL = Mathf.Clamp01(_waterPointDepth[5] / SternWetFullDepth);
            float wAftR = Mathf.Clamp01(_waterPointDepth[6] / SternWetFullDepth);
            float sternWet = Mathf.Clamp01(0.50f * wStern + 0.25f * wAftL + 0.25f * wAftR);

            // 4. Planing state (with hysteresis) and shallow-edge off-road check.
            float planeEnter = isSpeedboat ? SpeedboatPlaningEnterRatio : BoatPlaningEnterRatio;
            float planeExit = isSpeedboat ? SpeedboatPlaningExitRatio : BoatPlaningExitRatio;
            if (!IsPlaning)
                IsPlaning = WaterContact > 0.15f && ForwardSpeed > TopSpeed * planeEnter;
            else if (WaterContact < 0.04f || ForwardSpeed < TopSpeed * planeExit)
                IsPlaning = false;

            UpdateWaterOffRoadState(pos);

            // 5. Hydrodynamic wave-crest & wake-crossing ramp lift for genuine open-sea jumps.
            // Uses wave+wake elevation only (excluding smooth course grade) so uphill tracks never spuriously jump.
            float maxUp = isSpeedboat ? SpeedboatMaxLaunchUpSpeed : BoatMaxLaunchUpSpeed;
            bool useWaterLean = _waterIsHumanPlayer && Input.UseLean && ControlsEnabled && !Frozen;
            float waterLean = useWaterLean ? Mathf.Clamp(Input.Lean, -1f, 1f) : 0f;
            if (useWaterLean)
            {
                float pullScale = isSpeedboat ? SpeedboatPullMaxLaunchScale : BoatPullMaxLaunchScale;
                float maxUpScale = waterLean >= 0f ? (1f + pullScale * waterLean) : (1f + WaterPushMaxLaunchScale * waterLean);
                maxUp *= maxUpScale;
            }
            else
            {
                _hopPrimed = false;
            }
            if (wetPoints > 0 && ForwardSpeed > WaveRampMinSpeed && upDot > 0.55f)
            {
                float hullSlopeFwd = (bowWaveWakeH - sternWaveWakeH) / hullLen;
                Vector3 centerWaveN = WaterSurface.Normal(pos.x, pos.z, waveTime);
                float waveUpslope = -Vector3.Dot(flatFwd, centerWaveN) / Mathf.Max(0.55f, centerWaveN.y);
                float upslope = Mathf.Max(hullSlopeFwd, waveUpslope);

                if (upslope > WaveRampMinSlope)
                {
                    float rampGain = isSpeedboat ? SpeedboatWaveRampGain : BoatWaveRampGain;
                    float wetRampScale = Mathf.Clamp01(WaterContact * 1.6f);
                    float rampAccel = Mathf.Min(WaveRampMaxAccel,
                        (upslope - WaveRampMinSlope) * ForwardSpeed * rampGain * wetRampScale);
                    if (useWaterLean)
                    {
                        float rampScale = waterLean >= 0f ? (1f + WaterPullRampScale * waterLean) : (1f + WaterPushRampScale * waterLean);
                        rampAccel = Mathf.Min(WaveRampMaxAccel, rampAccel * rampScale);
                    }

                    // Apply slightly ahead of CoM so the bow lifts cleanly off crests and wakes.
                    Vector3 rampPt = Body.worldCenterOfMass + flatFwd * (hullLen * 0.14f);
                    Body.AddForceAtPosition(Vector3.up * rampAccel, rampPt, ForceMode.Acceleration);
                }
            }

            if (useWaterLean)
            {
                float hopH = 0.5f * (bowWaveWakeH + sternWaveWakeH);
                float rise = _hopPrimed ? (hopH - _hopLastH) / dt : 0f;
                _hopLastH = hopH;
                _hopPrimed = true;
                _hopRise = Mathf.Lerp(_hopRise, Mathf.Clamp(rise, -WaterHopRiseClamp, WaterHopRiseClamp),
                    Mathf.Clamp01(WaterHopRiseSmooth * dt));
                if (_hopWait > 0f) _hopWait -= dt;
                if (_hopRise > _hopPeak) _hopPeak = _hopRise;
                else if (_hopRise < WaterHopPeakResetRise) _hopPeak = 0f;

                if (_hopPeak > WaterHopMinPeak && _hopRise < WaterHopCrestFrac * _hopPeak) // the top of a wave
                {
                    if (waterLean > WaterHopMinLean && _hopWait <= 0f && WaterContact > WaterHopMinContact
                        && upDot > WaterHopMinUpDot && ForwardSpeed > WaterHopMinSpeedFrac * TopSpeed)
                    {
                        float hop = waterLean * (isSpeedboat ? SpeedboatHopSpeed : BoatHopSpeed)
                                  * Mathf.Lerp(WaterHopPeakScaleMin, 1f, Mathf.Clamp01(_hopPeak));
                        Vector3 hopVel = Body.linearVelocity;
                        if (hopVel.y < hop)
                        {
                            hopVel.y = hop;
                            Body.linearVelocity = hopVel;
                        }
                        _hopWait = WaterHopCooldown;
                    }
                    _hopPeak = 0f;
                }
            }

            // Cap peak vertical launch speed so open-sea jumps stay 0.3..0.9 s and never clear walls.
            Vector3 curVel = Body.linearVelocity;
            if (curVel.y > maxUp)
            {
                curVel.y = maxUp;
                Body.linearVelocity = curVel;
            }

            // 6. Anti-sink safety floor: reserve hull buoyancy ensures a boat can never sink.
            if (pos.y < waterYAvg - WaterMaxSinkDepth)
            {
                float sinkExcess = (waterYAvg - WaterMaxSinkDepth) - pos.y;
                float emergencyUp = Mathf.Min(WaterAntiSinkAccel, 15f + sinkExcess * 24f);
                Body.AddForce(Vector3.up * emergencyUp, ForceMode.Acceleration);
                Vector3 sv = Body.linearVelocity;
                if (sv.y < -2f)
                {
                    sv.y = Mathf.Lerp(sv.y, 0f, Mathf.Clamp01(10f * dt));
                    Body.linearVelocity = sv;
                }
            }

            // 7. Touchdown landing check (flat keeps speed, nose-dive costs up to 25%) & bow slam.
            bool wasGrounded = IsGrounded;
            float prevAirTime = AirTime;
            bool nowGrounded = wetPoints > 0;

            if (!wasGrounded && nowGrounded && prevAirTime > WaterJumpLandMinAir)
            {
                HandleWaterJumpTouchdown(prevAirTime, flatFwd);
            }

            bool bowWet = _waterPointDepth[0] > 0.04f;
            if (bowWet && _bowWasDry && _bowSlamCooldownTimer <= 0f && ForwardSpeed > 8f)
            {
                float bowDownSpeed = -(bowPointVel.y - bowWaterVelY);
                if (bowDownSpeed > BowSlamMinSpeed)
                {
                    TriggerBowSlam(bowDownSpeed, _waterWorldPts[0], nowGrounded && wasGrounded);
                }
            }
            _bowWasDry = !bowWet;

            // Populate WheelGrounded/WheelPoint/WheelNormal for WheelFX spray & wake ribbons.
            UpdateWaterWheelTelemetry(waveTime, normalSum, wetPoints, dt);
            SetGroundContact(nowGrounded, dt);
            FrontCompression = 0f;
            RearCompression = 0f;

            // 8. Floating buoys & logs (deterministic buoyant impacts in both Play mode and Edit audits).
            MovingObstacle.ResolveBoatFloatingObstacles(this, flatFwd, flatRight, hullHalfL, hullHalfW, maxUp, dt);

            // 9. Proactive boat-on-boat fender cushion & shore/canal wall soft-slide / soft-bounce.
            bool inBoatContact = HandleWaterBoatProximity(pos, flatRight, fwd, right, dt);
            HandleWaterWallProximity(pos, flatFwd, flatRight, fwd, right, hullHalfL, hullHalfW, dt);

            // 10. Controls, stern-only thrust, forward drag & top-speed governor.
            bool canDrive = ControlsEnabled && !Frozen;
            float throttle = canDrive ? Mathf.Clamp(Input.Throttle, -1f, 1f) : 0f;
            float steer = canDrive ? ImpactSteer(Mathf.Clamp(Input.Steer, -1f, 1f)) : 0f;
            float assist = Mathf.Clamp01(AssistStrength);

            ApplyWaterThrustAndDrag(throttle, steer, flatFwd, sternWet, upDot, isSpeedboat, dt);

            // 11. Rudder yaw, keel side drag, real inward bank, roll guard (<=60 deg), & airborne path alignment.
            ApplyWaterRudderKeelAndBank(throttle, steer, flatFwd, flatRight, fwd, right, up,
                leanRad, upDot, sternWet, assist, isSpeedboat, inBoatContact, dt);

            // 12. Record stern wake sample into shared Kelvin height field for OTHER boats.
            WaterWakeMarks.RecordWake(this, _waterWorldPts[7], ForwardSpeed, WaterContact);
        }

        /// <summary>
        /// Proactive CoM-level boat-on-boat fender separation &amp; roll-rate clamp. Runs inside
        /// <see cref="StepWaterDynamics"/> so pack contacts behave identically in Play mode and
        /// headless Edit-mode audits (where OnCollisionEnter/Stay callbacks do not run).
        /// </summary>
        bool HandleWaterBoatProximity(Vector3 pos, Vector3 flatRight, Vector3 fwd, Vector3 right, float dt)
        {
            if (_waterBoxCollider == null) return false;

            Vector3 center = transform.TransformPoint(_waterBoxCollider.center);
            Vector3 halfExtents = Vector3.Scale(_waterBoxCollider.size, transform.lossyScale) * 0.5f
                                + new Vector3(BoatFenderMarginLat, 0.08f, BoatFenderMarginLon);

            int count = Physics.OverlapBoxNonAlloc(center, halfExtents, _waterOverlapBuf,
                transform.rotation, ~0, QueryTriggerInteraction.Ignore);

            bool touchingBoat = false;
            for (int i = 0; i < count; i++)
            {
                Collider col = _waterOverlapBuf[i];
                _waterOverlapBuf[i] = null;
                if (col == null || col.attachedRigidbody == null || col.attachedRigidbody == Body) continue;

                CarController other;
                if (!col.attachedRigidbody.TryGetComponent(out other) || other == this) continue;
                if (IsGhost || other.IsGhost) continue;

                touchingBoat = true;
                _carContactTimer = Mathf.Max(_carContactTimer, 0.35f);

                Vector3 away = pos - other.transform.position;
                away.y = 0f;
                if (away.sqrMagnitude < 0.001f) away = flatRight;
                else away.Normalize();

                Vector3 relVel = Body.linearVelocity - other.Body.linearVelocity;
                float closing = Vector3.Dot(relVel, -away);

                // Cushion horizontal closing speed cleanly at CoM height (zero roll torque) so hulls
                // separate smoothly instead of welding together or climbing onto each other's decks.
                if (closing > -0.6f)
                {
                    float pushAccel = BoatFenderSeparationAccel * Mathf.Clamp01((closing + 0.6f) / 4.5f);
                    Body.AddForce(away * pushAccel, ForceMode.Acceleration);
                }
            }

            if (touchingBoat)
            {
                Vector3 av = Body.angularVelocity;
                float rollRate = Vector3.Dot(av, fwd);
                float clampedRoll = Mathf.Clamp(rollRate * 0.55f, -BoatContactMaxRollRate, BoatContactMaxRollRate);
                float pitchRate = Vector3.Dot(av, right);
                float clampedPitch = Mathf.Clamp(pitchRate * 0.70f, -CollisionMaxRollPitchRate, CollisionMaxRollPitchRate);
                av += fwd * (clampedRoll - rollRate) + right * (clampedPitch - pitchRate);
                Body.angularVelocity = av;
            }

            return touchingBoat;
        }

        /// <summary>
        /// Proactive shore &amp; canal wall contact handler: glancing scrapes slide cleanly with a
        /// small speed loss, frontal impacts bounce softly while keeping ~35% speed along the wall
        /// direction and turning the bow away, and yaw spin never exceeds 90 deg/s.
        /// </summary>
        void HandleWaterWallProximity(Vector3 pos, Vector3 flatFwd, Vector3 flatRight,
                                      Vector3 fwd, Vector3 right, float hullHalfL, float hullHalfW, float dt)
        {
            if (TrackRef == null || TrackRef.Count == 0) return;
            if (_waterTrackLateral < TrackRef.Width * 0.5f - 1.2f) return;

            Vector3 vel = Body.linearVelocity;
            Vector3 horizVel = new Vector3(vel.x, 0f, vel.z);
            float speed = horizVel.magnitude;

            Vector3 probeOrigin = pos + Vector3.up * 0.75f;
            float fwdRayLen = hullHalfL + 0.45f + speed * dt * 1.6f;
            float sideRayLen = hullHalfW + 0.55f + speed * dt * 1.2f;

            Vector3 dirFwd = speed > 2f ? (horizVel / speed) : flatFwd;
            Vector3 dirPort = (flatFwd * 0.55f - flatRight * 0.835f).normalized;
            Vector3 dirStbd = (flatFwd * 0.55f + flatRight * 0.835f).normalized;

            bool hitWall = false;
            RaycastHit bestHit = default(RaycastHit);
            float bestMargin = float.MaxValue;

            ProbeWallRay(probeOrigin, dirFwd, fwdRayLen, hullHalfL + 0.30f, ref hitWall, ref bestHit, ref bestMargin);
            ProbeWallRay(probeOrigin, dirPort, sideRayLen + 0.6f, hullHalfW + 0.35f, ref hitWall, ref bestHit, ref bestMargin);
            ProbeWallRay(probeOrigin, dirStbd, sideRayLen + 0.6f, hullHalfW + 0.35f, ref hitWall, ref bestHit, ref bestMargin);
            ProbeWallRay(probeOrigin, -flatRight, sideRayLen, hullHalfW + 0.25f, ref hitWall, ref bestHit, ref bestMargin);
            ProbeWallRay(probeOrigin, flatRight, sideRayLen, hullHalfW + 0.25f, ref hitWall, ref bestHit, ref bestMargin);

            if (!hitWall) return;

            Vector3 wallN = new Vector3(bestHit.normal.x, 0f, bestHit.normal.z);
            if (wallN.sqrMagnitude < 0.001f) return;
            wallN.Normalize();

            // Guarantee wall normal points inward toward the channel centreline.
            Vector3 toCenter = TrackRef.Point(_wpHint) - pos;
            toCenter.y = 0f;
            if (toCenter.sqrMagnitude > 0.01f && Vector3.Dot(wallN, toCenter) < 0f)
                wallN = -wallN;

            float vIn = Vector3.Dot(horizVel, -wallN);
            float reachDist = Mathf.Max(0.18f, Mathf.Max(0f, vIn) * dt * 1.6f);
            if (bestMargin > reachDist) return;
            if (vIn <= 0.15f && bestMargin > 0.12f) return;

            _wallContactTimer = WallContactHoldSeconds;

            Vector3 trackFwd = TrackRef.Forward(_wpHint);
            trackFwd.y = 0f;
            if (trackFwd.sqrMagnitude > 0.001f) trackFwd.Normalize();
            else trackFwd = flatFwd;

            Vector3 wallTang = Vector3.ProjectOnPlane(horizVel, wallN);
            float alongSpeed = wallTang.magnitude;
            float hitCos = speed > 0.5f ? Mathf.Clamp01(Mathf.Max(0f, vIn) / speed) : 0f;
            float frontalT = Mathf.Clamp01((hitCos - WallGlanceCosEnd) / (WallFrontalCosFull - WallGlanceCosEnd));

            if (alongSpeed < 1.5f || (frontalT > 0.5f && Vector3.Dot(wallTang, trackFwd) < 0f))
            {
                wallTang = Vector3.ProjectOnPlane(trackFwd, wallN);
                if (wallTang.sqrMagnitude < 0.001f)
                    wallTang = new Vector3(-wallN.z, 0f, wallN.x);
                wallTang.Normalize();
                if (Vector3.Dot(wallTang, trackFwd) < 0f) wallTang = -wallTang;
                alongSpeed = Mathf.Max(0f, Vector3.Dot(horizVel, wallTang));
            }
            else
            {
                wallTang /= alongSpeed;
            }

            if (vIn > 0.15f)
            {
                // Glancing slide keeps ~94% tangential speed; frontal hit keeps ~36% along wall direction.
                float glanceAlong = alongSpeed * WallGlanceKeepFrac;
                float frontalAlong = Mathf.Max(alongSpeed * 0.85f, speed * WallFrontalKeepFrac);
                float newAlong = Mathf.Lerp(glanceAlong, frontalAlong, frontalT);

                float glanceRebound = Mathf.Clamp(vIn * 0.12f, 0.7f, 2.0f);
                float frontalRebound = Mathf.Clamp(vIn * 0.20f, 2.2f, 5.2f);
                float newOut = Mathf.Lerp(glanceRebound, frontalRebound, frontalT);

                Vector3 newHoriz = wallTang * newAlong + wallN * newOut;
                Body.linearVelocity = new Vector3(newHoriz.x, Mathf.Min(vel.y, 1.5f), newHoriz.z);
            }

            // Gently turn bow away from wall, strictly capped at <= 90 deg/s yaw spin.
            Vector3 awayHeading = (wallTang + wallN * (0.24f + 0.36f * frontalT)).normalized;
            float yawErr = Mathf.Atan2(
                Vector3.Dot(Vector3.Cross(flatFwd, awayHeading), Vector3.up),
                Vector3.Dot(flatFwd, awayHeading));

            Vector3 av = Body.angularVelocity;
            float desiredYaw = Mathf.Clamp(yawErr * 3.0f, -WallMaxYawRateRad, WallMaxYawRateRad);
            av.y = Mathf.Clamp(Mathf.Lerp(av.y, desiredYaw, Mathf.Clamp01(10f * dt)),
                -WallMaxYawRateRad, WallMaxYawRateRad);

            float rollRate = Vector3.Dot(av, fwd);
            float pitchRate = Vector3.Dot(av, right);
            float clampedRoll = Mathf.Clamp(rollRate * 0.5f, -WallMaxRollPitchRate, WallMaxRollPitchRate);
            float clampedPitch = Mathf.Clamp(pitchRate * 0.5f, -WallMaxRollPitchRate, WallMaxRollPitchRate);
            av += fwd * (clampedRoll - rollRate) + right * (clampedPitch - pitchRate);
            Body.angularVelocity = av;
        }

        void ProbeWallRay(Vector3 origin, Vector3 dir, float rayLen, float contactThresh,
                          ref bool hitWall, ref RaycastHit bestHit, ref float bestMargin)
        {
            int count = Physics.RaycastNonAlloc(origin, dir, _waterWallRayBuf, rayLen, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                RaycastHit h = _waterWallRayBuf[i];
                if (h.collider == null || h.rigidbody != null) continue;
                if (!h.collider.name.StartsWith("Wall_")) continue;

                float margin = h.distance - contactThresh;
                if (margin < bestMargin && h.distance <= rayLen)
                {
                    bestMargin = margin;
                    bestHit = h;
                    hitWall = true;
                }
            }
        }

        void HandleWaterJumpTouchdown(float airTime, Vector3 flatFwd)
        {
            // Flat or slightly nose-up landing keeps full speed; nose-down costs up to 25%.
            if (PitchDeg < WaterNoseLandSafeDeg)
            {
                float noseFrac = Mathf.Clamp01(
                    (WaterNoseLandSafeDeg - PitchDeg) / (WaterNoseLandSafeDeg - WaterNoseLandFullDeg));
                float loss = WaterNoseLandMaxLoss * noseFrac;
                Vector3 v = Body.linearVelocity;
                float fwdSpd = Vector3.Dot(v, flatFwd);
                if (fwdSpd > 2f)
                {
                    v -= flatFwd * (fwdSpd * loss);
                    Body.linearVelocity = v;
                }

                _bowSlamDecelTimer = Mathf.Max(_bowSlamDecelTimer, BowSlamDecelDuration * 0.7f);
                _bowSlamDecelStrength = Mathf.Max(_bowSlamDecelStrength, noseFrac);
                EmitBowSprayBurst(_waterWorldPts[0], 0.55f + 0.45f * noseFrac);
            }
            else if (airTime > 0.30f)
            {
                EmitBowSprayBurst(_waterWorldPts[3] * 0.5f + _waterWorldPts[4] * 0.5f, 0.45f);
            }
        }

        void TriggerBowSlam(float bowDownSpeed, Vector3 bowPos, bool partialSlam)
        {
            float strength = Mathf.Clamp01((bowDownSpeed - BowSlamMinSpeed) / (BowSlamFullSpeed - BowSlamMinSpeed));
            _bowSlamCooldownTimer = BowSlamCooldown;
            _bowSlamDecelTimer = BowSlamDecelDuration;
            _bowSlamDecelStrength = Mathf.Max(_bowSlamDecelStrength, strength);

            if (partialSlam)
            {
                // Full jumps populate _landImpact inside SetGroundContact; partial bow slams also
                // report a crisp impact pulse to rider animation and squash feedback.
                _landImpact = Mathf.Max(_landImpact, 0.25f + strength * 0.55f);
                _landSquash = Mathf.Max(_landSquash, 0.18f + strength * 0.40f);
            }

            EmitBowSprayBurst(bowPos, 0.40f + 0.60f * strength);
        }

        void EmitBowSprayBurst(Vector3 worldPos, float strength)
        {
            if (!Application.isPlaying || FXShutdown.Quitting) return;
            int count = Mathf.RoundToInt(Mathf.Lerp(6f, 16f, Mathf.Clamp01(strength)));
            Color sprayCol = new Color(0.90f, 0.97f, 1.00f);
            FX.Burst(worldPos + Vector3.up * (RealLook.Active ? 0.50f : 0.25f), sprayCol, count, 4.2f + strength * 4.5f, 0.36f, 0.34f);
        }

        void ApplyWaterThrustAndDrag(float throttle, float steer, Vector3 flatFwd,
                                     float sternWet, float upDot, bool isSpeedboat, float dt)
        {
            Vector3 vel = Body.linearVelocity;
            float fwdSpd = Vector3.Dot(vel, flatFwd);
            ForwardSpeed = fwdSpd;

            float speedCap = TopSpeed * SpeedMultiplier();
            float powerMult = PowerMultiplier();

            // Thrust acts at the stern ONLY while the stern/aft is wet and upright enough to propel.
            float hullHalfL = (isSpeedboat ? SpeedboatHullLength : BoatHullLength) * 0.5f;
            Vector3 sternApplyPt = Body.worldCenterOfMass - flatFwd * (hullHalfL * 0.65f) - Vector3.up * 0.04f;

            // Fan thrust persists even when the stern lifts out of the water.
            if (Machine == MachineId.Airboat && WaterContact > .04f)
                sternWet = Mathf.Max(sternWet, Mathf.Lerp(.62f,1f,WaterContact));
            if (sternWet > 0.01f && upDot > 0.20f)
            {
                if (throttle > 0.01f)
                {
                    if (fwdSpd < speedCap + 0.6f)
                    {
                        // Smooth taper right near speedCap prevents sawtooth oscillation around top speed.
                        float capBlend = Mathf.Clamp01((speedCap + 0.6f - fwdSpd) / 2.2f);
                        float thrustAccel = throttle * EnginePower * powerMult * sternWet * (0.28f + 0.72f * capBlend);
                        Body.AddForceAtPosition(flatFwd * thrustAccel, sternApplyPt, ForceMode.Acceleration);
                    }
                }
                else if (throttle < -0.01f)
                {
                    if (fwdSpd > 0.5f)
                    {
                        float brakeAccel = BrakePower * (-throttle) * sternWet;
                        Body.AddForce(-flatFwd * brakeAccel, ForceMode.Acceleration);
                    }
                    else if (fwdSpd > -speedCap * 0.45f)
                    {
                        float revWet = 0.35f + 0.65f * sternWet;
                        float revAccel = throttle * ReversePower * revWet;
                        Body.AddForce(flatFwd * revAccel, ForceMode.Acceleration);
                    }
                }
            }

            // Hydrodynamic forward hull drag (reduces cleanly when up on the plane or while righting).
            if (WaterContact > 0.01f)
            {
                float absFwd = Mathf.Abs(fwdSpd);
                float dragScale = IsPlaning ? WaterPlaningDragScale : 1.0f;
                if (upDot < 0.35f) dragScale *= WaterCapsizeDragScale;

                float hullDrag = (WaterLinearDrag * absFwd + WaterQuadDrag * absFwd * absFwd * dragScale)
                                 * WaterContact;

                // The stunt spins the bowl around its velocity vector. Keep impact,
                // landing and speed-cap losses, but no hull drag during the spin.
                if (_riverSpin > 0 && throttle > 0 && !Frozen) hullDrag = 0;
                // Coasting rolling drag + off-road shallow drag + bow-slam pulse + hard-carve scrub.
                bool coasting = Mathf.Abs(throttle) < 0.01f || Frozen;
                if (coasting && upDot >= 0.35f)
                    hullDrag += RollingDrag * Surface.Drag * WaterContact;
                if (_offRoadDrag > 0f)
                    hullDrag += _offRoadDrag * WaterContact;
                if (_bowSlamDecelTimer > 0f)
                    hullDrag += BowSlamDecelMax * _bowSlamDecelStrength * WaterContact;

                float carveBite = Mathf.Abs(steer) * Mathf.Clamp01(absFwd / 8f);
                if (_riverSpin <= 0 && carveBite > 0.05f && upDot >= 0.35f)
                    hullDrag += carveBite * WaterTurnSpeedDrag * WaterContact;

                if (Frozen)
                    hullDrag += WaterFreezeBrakeDrag;

                // Soft speed cap governor (matches classic top-speed envelope while allowing boost surges).
                if (fwdSpd > speedCap)
                    hullDrag += (fwdSpd - speedCap) * WaterOverspeedDrag;

                if (absFwd > 0.001f && hullDrag > 0f)
                {
                    float maxStopAccel = absFwd / dt * 0.90f;
                    float clampedDrag = Mathf.Min(hullDrag, maxStopAccel);
                    Body.AddForce(-flatFwd * (Mathf.Sign(fwdSpd) * clampedDrag), ForceMode.Acceleration);
                }
            }

            // Keep boats steady on the start grid during the 3-2-1 countdown (vertical bob stays live).
            if (!ControlsEnabled)
            {
                Vector3 v = Body.linearVelocity;
                float hold = Mathf.Clamp01(WaterGridHoldDamp * dt);
                v.x = Mathf.Lerp(v.x, 0f, hold);
                v.z = Mathf.Lerp(v.z, 0f, hold);
                Body.linearVelocity = v;
            }
        }

        void ApplyWaterRudderKeelAndBank(float throttle, float steer,
                                         Vector3 flatFwd, Vector3 flatRight,
                                         Vector3 fwd, Vector3 right, Vector3 up,
                                         float leanRad, float upDot, float sternWet,
                                         float assist, bool isSpeedboat, bool inBoatContact, float dt)
        {
            bool canSteer = ControlsEnabled && !Frozen;

            // Handbrake drift: relaxes keel bite so the stern swings out and charges drift boost.
            IsDrifting = canSteer && Input.Handbrake && WaterContact > 0.15f
                         && Mathf.Abs(ForwardSpeed) > 6f && Mathf.Abs(steer) > 0.15f;
            if (IsDrifting)
            {
                DriftCharge = Mathf.Clamp01(DriftCharge + DriftChargeRate * dt);
                if (OnDriftSparks != null) OnDriftSparks();
            }

            // ---- Keel side drag: carves cleanly instead of sliding sideways ----
            Vector3 vel = Body.linearVelocity;
            float latVel = Vector3.Dot(vel, flatRight);
            LateralSpeed = latVel;

            if (WaterContact > 0.01f && Mathf.Abs(latVel) > 0.001f)
            {
                float baseKeel = IsDrifting
                    ? WaterDriftKeelGrip
                    : (isSpeedboat ? SpeedboatKeelGrip : BoatKeelGrip);
                if (SlipperyTimer > 0f) baseKeel *= WaterSlipperyGripScale;
                baseKeel *= UpgradeEffects.Grip;
                if (Machine == MachineId.Airboat) baseKeel *= .9f;
                if (Machine == MachineId.Quffa) baseKeel *= 1.1f;
                if (SkimmingLand) baseKeel *= .48f;
                if (_carContactTimer > 0f) baseKeel = Mathf.Min(baseKeel, WaterContactGripCap);

                // Assist adds gentle extra carve bite so kids at 0.7 and AI at 1.0 stay planted.
                float keelRate = baseKeel * (0.28f + 0.72f * WaterContact) * (0.85f + 0.25f * assist);
                float maxLatAccel = (Mathf.Abs(latVel) / dt) * WaterLateralClampRatio;
                float latAccel = Mathf.Clamp(-latVel * keelRate, -maxLatAccel, maxLatAccel);
                Body.AddForce(flatRight * latAccel, ForceMode.Acceleration);
            }

            // ---- Angular velocity guards: outward roll-rate cap, wall yaw cap, anti-stuffing ----
            bool stuntSpinReq = _waterIsHumanPlayer && canSteer && Input.Handbrake
                                && WaterContact <= 0.04f && Mathf.Abs(steer) > 0.35f;
            float flipAxis = throttle;
            if (_waterIsHumanPlayer && Input.UseLean)
                flipAxis = Mathf.Clamp(Input.Lean, -1f, 1f);
            bool stuntFlipReq = _waterIsHumanPlayer && canSteer && WaterContact <= 0.04f
                                && ((Input.Handbrake && Mathf.Abs(flipAxis) > 0.35f) || Input.Loop);

            ApplyWaterAngularRateGuards(fwd, right, leanRad, upDot, inBoatContact, stuntFlipReq);

            Vector3 av = Body.angularVelocity;
            float yawRate = Vector3.Dot(av, Vector3.up);
            float rollRate = Vector3.Dot(av, fwd);
            float pitchRate = Vector3.Dot(av, right);
            float pitchRad = PitchDeg * Mathf.Deg2Rad;
            bool capsized = upDot < 0.45f || Mathf.Abs(leanRad) > 1.10f;
            float rollAngClamp = capsized ? WaterCapsizeMaxAngAccel : WaterMaxAngAccel;

            if (WaterContact > 0.04f)
            {
                float direction = ForwardSpeed < -0.35f ? -1f : 1f;
                float flowRef = isSpeedboat ? SpeedboatRudderFlowSpeed : BoatRudderFlowSpeed;
                float flowAuth = Mathf.Clamp01(Mathf.Abs(ForwardSpeed) / flowRef);
                float propWash = Mathf.Clamp01(Mathf.Abs(throttle)) * 0.38f;
                float rudderAuth;
                if (ForwardSpeed < -0.35f)
                {
                    // Reverse steering stays responsive so backing away from walls always works.
                    rudderAuth = Mathf.Clamp01(0.45f + Mathf.Abs(ForwardSpeed) / 6f) * (0.35f + 0.65f * sternWet);
                }
                else
                {
                    rudderAuth = Mathf.Clamp01(Mathf.Max(flowAuth, propWash)) * (0.18f + 0.82f * sternWet);
                }

                if (Machine == MachineId.Airboat) rudderAuth = Mathf.Max(rudderAuth,.72f*Mathf.Abs(throttle));
                float turnDeg = (TurnSpeed + (IsDrifting ? DriftTurnBonus : 0f)) * (1f - 0.24f * SpeedFactor);
                float targetYaw = steer * turnDeg * rudderAuth * direction * Mathf.Deg2Rad;

                float swirl = Mathf.SmoothStep(0,1,(_currentUntil - Time.time) / .8f);
                // A current catches the side nearest the centre. A fast hull
                // needs a smaller heading change to carry it across a lane.
                if (_impactLeft > 0 && _impactKind == PowerUpType.Whirlpool && Mathf.Abs(_impactSide) > .12f)
                    swirl *= -Mathf.Sign(_impactSide);
                targetYaw += swirl * (isSpeedboat ? 1.5f : 1.88f);
                if (_impactLeft > 0 && _impactKind != PowerUpType.Whirlpool)
                    targetYaw -= SideLoad * .85f;
                if (SpinTimer > 0f)
                    targetYaw += _spinDirection * SpinStrength * Mathf.Clamp01(SpinTimer / 0.8f);
                if (_wallContactTimer > 0f)
                    targetYaw = Mathf.Clamp(targetYaw, -WallMaxYawRateRad, WallMaxYawRateRad);

                float response = (isSpeedboat ? SpeedboatRudderResponse : BoatRudderResponse)
                                 * (0.88f + 0.24f * assist);
                float yawAccel = Mathf.Clamp((targetYaw - yawRate) * response, -WaterMaxAngAccel, WaterMaxAngAccel);
                Body.AddTorque(Vector3.up * yawAccel, ForceMode.Acceleration);

                // ---- Real inward roll moment (carves cleanly up to ~30 deg, rough up to 45 deg) ----
                float bankTargetDeg = isSpeedboat ? SpeedboatBankTargetDeg : BoatBankTargetDeg;
                float hydroMomentMag = isSpeedboat ? SpeedboatHydroBankMoment : BoatHydroBankMoment;
                float speedBankScale = Mathf.Clamp01(Mathf.Abs(ForwardSpeed) / (TopSpeed * 0.55f));
                float driftBankBoost = IsDrifting ? 1.10f : 1.0f;
                float turnAuthority = speedBankScale * (0.25f + 0.75f * sternWet);
                float bankSign = ForwardSpeed < -0.5f ? -0.4f : 1.0f;
                // Suppress bank-inward drive while rubbing another boat or tilted past 38 deg.
                float bankGate = (inBoatContact || _carContactTimer > 0f)
                    ? 0.25f
                    : (1f - Mathf.Clamp01((Mathf.Abs(LeanDeg) - 30f) / 14f));
                float targetLeanRad = Mathf.Clamp(steer + swirl * 1.5f, -1, 1) * bankSign * bankTargetDeg * turnAuthority * driftBankBoost
                                      * bankGate * Mathf.Deg2Rad;

                // Negative torque around +fwd banks RIGHT (LeanDeg > 0).
                float hydroRollMoment = -steer * bankSign * hydroMomentMag * turnAuthority * driftBankBoost
                                        * bankGate * WaterContact;
                float rollTorque = hydroRollMoment
                                   - (targetLeanRad - leanRad) * WaterBankRollGain * WaterContact
                                   - rollRate * WaterRollDampWet * (0.35f + 0.65f * WaterContact);
                float pitchTorque = -pitchRate * WaterPitchDampWet * (0.35f + 0.65f * WaterContact);

                // Anti-stuffing progressive nose-up restoring torque in following seas at speed.
                if (ForwardSpeed > BowStuffMinSpeed && PitchDeg < BowStuffStartDeg)
                {
                    float speedScale = Mathf.Clamp01((ForwardSpeed - BowStuffMinSpeed) / Mathf.Max(4f, TopSpeed * 0.45f));
                    float noseDownExcess = (BowStuffStartDeg - PitchDeg) * Mathf.Deg2Rad;
                    pitchTorque -= noseDownExcess * BowAntiStuffGain * speedScale;
                }

                rollTorque += ComputeSelfRightingRollAccel(leanRad, upDot, rollRate);
                pitchTorque += ComputeSelfRightingPitchAccel(pitchRad, pitchRate);
                if (_waterIsHumanPlayer && Input.UseLean && canSteer && ForwardSpeed > 5f)
                    pitchTorque += -Mathf.Clamp(Input.Lean, -1f, 1f) * 2.6f;

                Body.AddTorque(fwd * Mathf.Clamp(rollTorque, -rollAngClamp, rollAngClamp),
                    ForceMode.Acceleration);
                Body.AddTorque(right * Mathf.Clamp(pitchTorque, -WaterMaxAngAccel, WaterMaxAngAccel),
                    ForceMode.Acceleration);
            }
            else
            {
                // ---- Airborne: bow aligns gently toward flight path, pitch follows trajectory ----
                Vector3 horizVel = new Vector3(vel.x, 0f, vel.z);
                float horizSpeed = horizVel.magnitude;

                if (stuntSpinReq)
                {
                    // Player-requested aerial spin stunt stays responsive.
                    float targetYaw = steer * AirStuntSpinRate;
                    float yawAccel = Mathf.Clamp((targetYaw - yawRate) * 7.0f, -WaterMaxAngAccel, WaterMaxAngAccel);
                    Body.AddTorque(Vector3.up * yawAccel, ForceMode.Acceleration);
                }
                else
                {
                    float weathervaneAccel = 0f;
                    if (horizSpeed > 5.0f)
                    {
                        Vector3 flightDir = horizVel / horizSpeed;
                        float yawErr = Mathf.Atan2(
                            Vector3.Dot(Vector3.Cross(flatFwd, flightDir), Vector3.up),
                            Vector3.Dot(flatFwd, flightDir));
                        weathervaneAccel = yawErr * AirWeathervaneGain;
                    }
                    float steerBias = steer * 0.45f;
                    float yawAccel = Mathf.Clamp(weathervaneAccel + (steerBias - yawRate) * AirYawDamp,
                        -WaterMaxAngAccel, WaterMaxAngAccel);
                    Body.AddTorque(Vector3.up * yawAccel, ForceMode.Acceleration);
                }

                // Roll levels smoothly in flight and obeys the <= 60 deg guard.
                float rollTorque = leanRad * (AirRollLevelGain * (0.55f + 0.45f * assist))
                                   - rollRate * WaterRollPitchDampAir
                                   + ComputeSelfRightingRollAccel(leanRad, upDot, rollRate);

                float pitchTorque;
                if (stuntFlipReq)
                {
                    // Player-requested aerial flip stays possible.
                    float flipInput = Input.Loop ? 1f : flipAxis;
                    pitchTorque = -flipInput * AirStuntFlipAccel - pitchRate * 0.8f;
                }
                else
                {
                    // Pitch follows flight path clamped flat enough not to dive on touchdown.
                    float pathPitchRad = horizSpeed > 3.5f
                        ? Mathf.Atan2(vel.y, horizSpeed)
                        : 0f;
                    float minPitchRad = Mathf.Lerp(AirPitchMinDeg, 0.5f, assist * 0.5f) * Mathf.Deg2Rad;
                    float maxPitchRad = AirPitchMaxDeg * Mathf.Deg2Rad;
                    float wantedPitchRad = pathPitchRad * AirPitchPathFollow;
                    if (_waterIsHumanPlayer && Input.UseLean && canSteer)
                        wantedPitchRad += Mathf.Clamp(Input.Lean, -1f, 1f) * (7f * Mathf.Deg2Rad);
                    float targetPitchRad = Mathf.Clamp(wantedPitchRad, minPitchRad, maxPitchRad);

                    // Negative torque around +right pitches nose UP.
                    pitchTorque = -(targetPitchRad - pitchRad) * (AirPitchTrackGain * (0.60f + 0.40f * assist))
                                  - pitchRate * WaterRollPitchDampAir
                                  + ComputeSelfRightingPitchAccel(pitchRad, pitchRate);
                }

                Body.AddTorque(fwd * Mathf.Clamp(rollTorque, -rollAngClamp, rollAngClamp),
                    ForceMode.Acceleration);
                Body.AddTorque(right * Mathf.Clamp(pitchTorque, -WaterMaxAngAccel, WaterMaxAngAccel),
                    ForceMode.Acceleration);
            }
        }

        /// <summary>
        /// Smoothly bounds outward roll angular velocity (never impeding righting recovery), caps
        /// wall-contact yaw spin at &lt;= 90 deg/s, and limits downward bow pitch rate at speed so
        /// hulls cannot stuff into following waves or flip past 60 deg on pack contact.
        /// </summary>
        void ApplyWaterAngularRateGuards(Vector3 fwd, Vector3 right, float leanRad, float upDot,
                                         bool inBoatContact, bool stuntFlipReq)
        {
            Vector3 av = Body.angularVelocity;
            bool changed = false;

            // 1. Outward roll-rate guard (rolling further away from upright means leanRad * rollRate < 0).
            float absLeanDeg = Mathf.Abs(leanRad) * Mathf.Rad2Deg;
            bool contactGuard = inBoatContact || _carContactTimer > 0f;
            float guardStart = contactGuard ? WaterContactGuardStartDeg : WaterOutwardGuardStartDeg;
            float guardHard = contactGuard ? WaterContactGuardHardDeg : WaterOutwardGuardHardDeg;

            if (absLeanDeg > guardStart && upDot > 0.25f)
            {
                float rollRate = Vector3.Dot(av, fwd);
                if (leanRad * rollRate < 0f)
                {
                    float t = Mathf.Clamp01((absLeanDeg - guardStart) / Mathf.Max(1f, guardHard - guardStart));
                    float maxOutward = WaterOutwardMaxRate * (1f - t) * (1f - t);
                    if (Mathf.Abs(rollRate) > maxOutward)
                    {
                        float clamped = Mathf.Sign(rollRate) * maxOutward;
                        av += fwd * (clamped - rollRate);
                        changed = true;
                    }
                }
            }

            // 2. Smooth nose-down pitch-rate guard at speed (anti-stuffing; skipped during player flip).
            if (!stuntFlipReq && ForwardSpeed > BowStuffMinSpeed)
            {
                float pitchRate = Vector3.Dot(av, right); // positive = pitching nose DOWN
                if (pitchRate > 0f)
                {
                    float speedScale = Mathf.Clamp01((ForwardSpeed - BowStuffMinSpeed) / Mathf.Max(4f, TopSpeed * 0.45f));
                    float dipT = Mathf.Clamp01((4.0f - PitchDeg) / (4.0f - BowStuffHardDeg));
                    float maxDownRate = Mathf.Lerp(BowStuffFreeRateRad, 0f, dipT * dipT);
                    maxDownRate = Mathf.Lerp(BowStuffFreeRateRad, maxDownRate, speedScale);
                    if (pitchRate > maxDownRate)
                    {
                        av += right * (maxDownRate - pitchRate);
                        changed = true;
                    }
                }
            }

            // 3. Strict <= 90 deg/s yaw spin ceiling while in shore/canal wall contact.
            if (_wallContactTimer > 0f && Mathf.Abs(av.y) > WallMaxYawRateRad)
            {
                av.y = Mathf.Clamp(av.y, -WallMaxYawRateRad, WallMaxYawRateRad);
                changed = true;
            }

            if (changed)
                Body.angularVelocity = av;
        }

        static float ComputeSelfRightingRollAccel(float leanRad, float upDot, float rollRate)
        {
            float absLean = Mathf.Abs(leanRad);
            float startRad = WaterRightingStartDeg * Mathf.Deg2Rad;
            if (absLean <= startRad && upDot > 0.85f) return 0f;

            // Positive torque around +fwd restores from positive (right) lean back to 0.
            float sign = leanRad >= 0f ? 1f : -1f;
            float excess = Mathf.Max(0f, absLean - startRad);
            float accel = sign * (excess * WaterRightingGain + excess * excess * WaterRightingQuadGain);

            // Extra submerged-gunwale righting past 45 deg rough-water envelope.
            float roughRad = WaterRightingRoughDeg * Mathf.Deg2Rad;
            if (absLean > roughRad)
                accel += sign * (absLean - roughRad) * 45.0f;

            // Inverted / capsized: guaranteed recovery within < 1.0 s with heavy damping.
            if (upDot < 0.50f || absLean > 1.05f)
            {
                float capsizeBlend = Mathf.Clamp01((0.60f - upDot) / 1.05f);
                accel = Mathf.Lerp(accel, sign * WaterCapsizeRightingAccel, capsizeBlend)
                        - rollRate * (WaterCapsizeRollDamp * capsizeBlend);
            }
            return accel;
        }

        static float ComputeSelfRightingPitchAccel(float pitchRad, float pitchRate)
        {
            float absPitch = Mathf.Abs(pitchRad);
            float limitRad = WaterPitchLimitDeg * Mathf.Deg2Rad;
            if (absPitch <= limitRad) return 0f;

            // Positive torque around +right pitches nose DOWN (restores positive nose-up pitch).
            float sign = pitchRad >= 0f ? 1f : -1f;
            float excess = absPitch - limitRad;
            return sign * excess * WaterPitchRightingGain - pitchRate * 2.8f;
        }

        void UpdateWaterWheelTelemetry(float waveTime, Vector3 normalSum, int wetPoints, float dt)
        {
            // Map 8 hull float stations into the 4 wheel telemetry slots read by WheelFX.
            SetWaterWheelSlot(0, 1, 3, waveTime); // Front-Left  <- FwdLeft / MidLeft
            SetWaterWheelSlot(1, 2, 4, waveTime); // Front-Right <- FwdRight / MidRight
            SetWaterWheelSlot(2, 5, 7, waveTime); // Rear-Left   <- AftLeft / Stern
            SetWaterWheelSlot(3, 6, 7, waveTime); // Rear-Right  <- AftRight / Stern

            int groundedSlots = 0;
            for (int i = 0; i < 4; i++)
                if (_wheelGrounded[i]) groundedSlots++;
            GroundedWheels = groundedSlots;

            _groundNormal = wetPoints > 0 && normalSum.sqrMagnitude > 0.0001f
                ? Vector3.Slerp(_groundNormal, normalSum.normalized, Mathf.Clamp01(10f * dt))
                : Vector3.Slerp(_groundNormal, Vector3.up, Mathf.Clamp01(3f * dt));
        }

        void SetWaterWheelSlot(int slot, int primaryIdx, int secondaryIdx, float waveTime)
        {
            bool wet = _waterPointDepth[primaryIdx] > 0f || _waterPointDepth[secondaryIdx] > 0f;
            int pick = _waterPointDepth[primaryIdx] >= _waterPointDepth[secondaryIdx] ? primaryIdx : secondaryIdx;
            Vector3 wp = _waterWorldPts[pick];

            _wheelGrounded[slot] = wet;
            _wheelOffRoad[slot] = _offRoad;
            _wheelPoint[slot] = new Vector3(wp.x, _waterPointY[pick], wp.z);
            _wheelNormal[slot] = WaterSurface.Normal(wp.x, wp.z, waveTime);
            _wheelLoadN[slot] = wet ? Mathf.Clamp01(_waterPointDepth[pick] / 0.5f) * Body.mass * 2.5f : 0f;
            _wheelCompression[slot] = 0f;
            _wheelCompression01[slot] = 0f;
        }

        void UpdateWaterOffRoadState(Vector3 pos)
        {
            if (TrackRef == null || TrackRef.Count == 0)
            {
                _waterTrackLateral = 0f;
                _offRoad = false;
                _offRoadSpeed = 1f;
                _offRoadDrag = 0f;
                return;
            }

            _wpHint = TrackRef.NearestIndex(pos, _wpHint, 24);
            Vector3 toBoat = pos - TrackRef.Point(_wpHint);
            float lateral = Mathf.Abs(Vector3.Dot(toBoat, TrackRef.Right(_wpHint)));
            _waterTrackLateral = lateral;
            bool shallowEdge = lateral > TrackRef.Width * 0.5f + 0.65f;

            _offRoad = shallowEdge;
            _offRoadSpeed = shallowEdge ? WaterShallowOffRoadSpeed : 1f;
            _offRoadDrag = shallowEdge ? WaterShallowOffRoadDrag : 0f;
        }

        float SampleFallbackCourseY(Vector3 pos)
        {
            if (TrackRef != null && TrackRef.Count > 0)
            {
                _wpHint = TrackRef.NearestIndex(pos, _wpHint, 24);
                _waterFallbackCourseY = TrackRef.Point(_wpHint).y + 0.02f;
                _waterHasFallbackCourseY = true;
                return _waterFallbackCourseY;
            }
            return _waterHasFallbackCourseY ? _waterFallbackCourseY : 0f;
        }

        void SyncWaterFloorCollisionIgnore()
        {
            _waterFloorRev = WaterSurface.TrackFieldRevision;
            if (_ownColliders == null || _ownColliders.Length == 0)
                _ownColliders = GetComponentsInChildren<Collider>();
            if (_ownColliders == null || _ownColliders.Length == 0) return;

            // Discover floating buoys & logs and ignore their kinematic solid colliders so boats
            // never hit an immovable wall (solid colliders stay enabled for query/audit hit counts).
            Transform searchRoot = TrackRef != null ? TrackRef.transform.root : null;
            MovingObstacle.EnsureFloatingRegistry(searchRoot);
            MovingObstacle.IgnoreFloatingSolidColliders(_ownColliders);

            Collider[] floors = WaterSurface.FloorColliders;
            if (floors != null && floors.Length > 0)
            {
                IgnoreColliderList(floors);
                return;
            }

            // Fallback if a test track did not go through TrackBuilder's water field registration.
            if (TrackRef == null) return;
            Transform surfaces = TrackRef.transform.Find("Surfaces");
            if (surfaces == null) return;

            IgnoreNamedChildCollider(surfaces, "Road");
            IgnoreNamedChildCollider(surfaces, "Shoulder_L");
            IgnoreNamedChildCollider(surfaces, "Shoulder_R");
            IgnoreNamedChildCollider(surfaces, "Ground");
        }

        void IgnoreColliderList(Collider[] floors)
        {
            for (int a = 0; a < _ownColliders.Length; a++)
            {
                Collider own = _ownColliders[a];
                if (own == null || own.isTrigger) continue;
                for (int b = 0; b < floors.Length; b++)
                {
                    Collider fl = floors[b];
                    if (fl == null || fl.isTrigger || fl == own) continue;
                    Physics.IgnoreCollision(own, fl, true);
                }
            }
        }

        void IgnoreNamedChildCollider(Transform parent, string childName)
        {
            Transform ch = parent.Find(childName);
            if (ch == null) return;
            Collider fl = ch.GetComponent<Collider>();
            if (fl == null || fl.isTrigger) return;
            for (int a = 0; a < _ownColliders.Length; a++)
            {
                Collider own = _ownColliders[a];
                if (own == null || own.isTrigger || own == fl) continue;
                Physics.IgnoreCollision(own, fl, true);
            }
        }

        void ResetWaterState()
        {
            _bowWasDry = false;
            _currentUntil = 0;
            _bowSlamCooldownTimer = 0f;
            _bowSlamDecelTimer = 0f;
            _bowSlamDecelStrength = 0f;
            _wallContactTimer = 0f;
            _wasCapsized = false;
            _capsizeSavedSpeed = 0f;
            _waterFloorRev = -1;
            _hopLastH = 0f;
            _hopRise = 0f;
            _hopPeak = 0f;
            _hopWait = 0f;
            _hopPrimed = false;
            IsPlaning = false;
            WaterContact = 0f;
            LeanDeg = 0f;
            PitchDeg = 0f;
            WaterWakeMarks.ClearWakeFor(this);
        }

        void OnWaterCollision(Collision collision)
        {
            if (Body == null) return;

            // Damp sharp roll/pitch kicks from wall scrapes and rival bumps so hulls slide cleanly.
            Vector3 fwd = transform.forward;
            Vector3 right = transform.right;
            Vector3 av = Body.angularVelocity;

            bool isBoatBump = collision.rigidbody != null && collision.rigidbody.GetComponent<CarController>() != null;
            bool isWallHit = collision.rigidbody == null && collision.contactCount > 0
                             && Mathf.Abs(collision.GetContact(0).normal.y) < 0.55f;

            float maxRP = isWallHit ? WallMaxRollPitchRate
                        : (isBoatBump ? BoatContactMaxRollRate : CollisionMaxRollPitchRate);

            float roll = Vector3.Dot(av, fwd);
            float pitch = Vector3.Dot(av, right);
            float dampedRoll = Mathf.Clamp(roll * CollisionRollPitchDamp, -maxRP, maxRP);
            float dampedPitch = Mathf.Clamp(pitch * CollisionRollPitchDamp, -maxRP, maxRP);

            av += fwd * (dampedRoll - roll) + right * (dampedPitch - pitch);

            if (isWallHit)
            {
                _wallContactTimer = WallContactHoldSeconds;
                av.y = Mathf.Clamp(av.y, -WallMaxYawRateRad, WallMaxYawRateRad);
            }

            Body.angularVelocity = av;
        }
    }
}
