using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Sprung car body simulation (heave, pitch, roll) stepped at a fixed 1/120 s sub-step with zero
    /// allocations. Drives purely visual weight transfer, landing rebounds, hit tilt, idle engine shake
    /// and stone-paving road rumble while leaving vehicle physics untouched.
    /// </summary>
    public class BodyMotion
    {
        public const float FixedStep = 1f / 120f;
        public const float MaxDt = 0.05f;
        public const float RollCentreHeight = 0.35f;

        // Spring natural frequencies (Hz) and damping ratios
        public const float HeaveFreqHz = 1.7f;
        public const float HeaveDamping = 0.38f;
        public const float PitchFreqHz = 1.6f;
        public const float PitchDamping = 0.42f;
        public const float RollFreqHz = 1.5f;
        public const float RollDamping = 0.40f;

        // Steady-state calibration at 8 m/s^2 and hard bump-stop limits
        public const float RefAccelMs2 = 8.0f;
        public const float MaxAccelMs2 = 14.0f;
        public const float BrakeDiveAtRefDeg = 2.6f;
        public const float SquatAtRefDeg = 2.0f;
        public const float OutwardRollAtRefDeg = 3.4f;
        public const float MaxDiveDeg = 5.0f;
        public const float MaxSquatDeg = 4.0f;
        public const float MaxRollDeg = 6.5f;
        public const float MinHeaveM = -0.11f;
        public const float MaxHeaveM = 0.09f;

        // Wheel-arch clearance relative to sprung body (measured along body up at each wheel)
        public const float MaxWheelUpRelM = 0.055f;
        public const float MaxWheelDownRelM = 0.11f;
        public const float WheelSoftClampZoneM = 0.02f;

        // Fast bump-stop corner-lift spring (near-critically damped, lifts body when wheels reach arch limit)
        public const float BumpStopFreqHz = 18.0f;
        public const float BumpStopDamping = 0.90f;
        public const float MaxBumpLiftHeaveM = 0.45f;
        public const float MaxBumpLiftPitchDeg = 10.0f;
        public const float MaxBumpLiftRollDeg = 12.0f;

        // Idle shake (0.15 mm @ 11 Hz) & stone-paving rumble (up to 4 mm, ~9 & 17 Hz)
        const float TwoPi = 6.2831853f;
        const float IdleAmpM = 0.00015f;
        const float IdleFreqHz = 11.0f;
        const float RumbleMaxAmpM = 0.004f;
        const float RumbleFreq1Hz = 9.13f;
        const float RumbleFreq2Hz = 17.37f;
        const float RumbleMod1Hz = 1.67f;
        const float RumbleMod2Hz = 2.83f;

        // Precomputed angular frequencies (rad/s) and damping terms
        const float HeaveOmega = TwoPi * HeaveFreqHz;
        const float HeaveK = HeaveOmega * HeaveOmega;
        const float HeaveC = 2f * HeaveDamping * HeaveOmega;

        const float PitchOmega = TwoPi * PitchFreqHz;
        const float PitchK = PitchOmega * PitchOmega;
        const float PitchC = 2f * PitchDamping * PitchOmega;

        const float RollOmega = TwoPi * RollFreqHz;
        const float RollK = RollOmega * RollOmega;
        const float RollC = 2f * RollDamping * RollOmega;

        const float BumpStopOmega = TwoPi * BumpStopFreqHz;
        const float BumpStopK = BumpStopOmega * BumpStopOmega;
        const float BumpStopC = 2f * BumpStopDamping * BumpStopOmega;

        // Exact downward velocity giving peak -0.11 m compression at f = 1.7 Hz, zeta = 0.38
        // (naturally produces ~1.5 visible rebounds: +0.030 m up, -0.008 m down).
        const float LandingPeakVelMs = 1.909f;

        float _heave;
        float _heaveVel;
        float _pitchDeg;
        float _pitchVel;
        float _rollDeg;
        float _rollVel;

        float _prevHeave;
        float _prevPitch;
        float _prevRoll;
        float _accum;

        // Fast bump-stop corner-lift spring state
        float _bumpHeave;
        float _bumpHeaveVel;
        float _bumpPitchDeg;
        float _bumpPitchVel;
        float _bumpRollDeg;
        float _bumpRollVel;

        // Cached targets held across the fixed sub-steps of a frame
        float _targetHeave;
        float _targetPitchDeg;
        float _targetRollDeg;

        // High-pass wheel compression baselines (zero allocations)
        readonly float[] _compBase = new float[4];
        bool _compBaseInit;

        // Edge detection for discrete landing and hit impulses
        float _prevLandImpact;
        Vector3 _prevHitLocal;

        // Vibration phases (wrapped mod 2*pi so precision stays exact forever)
        float _idlePhase;
        float _rumblePhase1;
        float _rumblePhase2;
        float _rumbleMod1;
        float _rumbleMod2;
        float _pavingSmooth;

        /// <summary>Total vertical heave offset in metres (spring + idle shake + road rumble).</summary>
        public float Heave { get; private set; }

        /// <summary>Total body pitch in degrees (+X = nose down / brake dive, -X = nose up / squat).</summary>
        public float PitchDeg { get; private set; }

        /// <summary>Total body roll in degrees (+Z = roof left / outward roll in a right turn).</summary>
        public float RollDeg { get; private set; }

        /// <summary>Pure sprung heave before micro-vibrations (metres).</summary>
        public float SpringHeave { get; private set; }

        /// <summary>Pure sprung pitch before micro-vibrations (degrees).</summary>
        public float SpringPitchDeg { get; private set; }

        /// <summary>Pure sprung roll before micro-vibrations (degrees).</summary>
        public float SpringRollDeg { get; private set; }

        /// <summary>Base sprung + vibration heave before bump-stop corner lift (metres).</summary>
        public float BaseHeave { get; private set; }

        /// <summary>Base sprung + vibration pitch before bump-stop corner lift (degrees).</summary>
        public float BasePitchDeg { get; private set; }

        /// <summary>Base sprung + vibration roll before bump-stop corner lift (degrees).</summary>
        public float BaseRollDeg { get; private set; }

        /// <summary>Fast-spring bump-stop upward heave lift (metres).</summary>
        public float BumpHeave { get; private set; }

        /// <summary>Fast-spring bump-stop pitch lift delta (degrees).</summary>
        public float BumpPitchDeg { get; private set; }

        /// <summary>Fast-spring bump-stop roll lift delta (degrees).</summary>
        public float BumpRollDeg { get; private set; }

        /// <summary>Resets all spring states, velocities and filters to rest.</summary>
        internal void Strike(Vector3 normal, float force)
        {
            _heaveVel = Mathf.Clamp(_heaveVel - force * .64f, -1, 1);
            _rollVel = Mathf.Clamp(_rollVel - normal.x * force * 62, -80, 80);
            _pitchVel = Mathf.Clamp(_pitchVel + normal.z * force * 44, -60, 60);
        }

        public void Reset()
        {
            _heave = 0f;
            _heaveVel = 0f;
            _pitchDeg = 0f;
            _pitchVel = 0f;
            _rollDeg = 0f;
            _rollVel = 0f;
            _prevHeave = 0f;
            _prevPitch = 0f;
            _prevRoll = 0f;
            _accum = 0f;
            _bumpHeave = 0f;
            _bumpHeaveVel = 0f;
            _bumpPitchDeg = 0f;
            _bumpPitchVel = 0f;
            _bumpRollDeg = 0f;
            _bumpRollVel = 0f;
            _targetHeave = 0f;
            _targetPitchDeg = 0f;
            _targetRollDeg = 0f;
            for (int i = 0; i < 4; i++) _compBase[i] = 0f;
            _compBaseInit = false;
            _prevLandImpact = 0f;
            _prevHitLocal = Vector3.zero;
            _pavingSmooth = 0f;
            Heave = 0f;
            PitchDeg = 0f;
            RollDeg = 0f;
            SpringHeave = 0f;
            SpringPitchDeg = 0f;
            SpringRollDeg = 0f;
            BaseHeave = 0f;
            BasePitchDeg = 0f;
            BaseRollDeg = 0f;
            BumpHeave = 0f;
            BumpPitchDeg = 0f;
            BumpRollDeg = 0f;
        }

        /// <summary>
        /// Smoothly clamps <paramref name="value"/> to [<paramref name="minVal"/>, <paramref name="maxVal"/>],
        /// easing smoothly (C2 continuous, no hard stop) over the last <paramref name="kneeWidth"/> metres
        /// at each end.
        /// </summary>
        public static float SoftClamp(float value, float minVal, float maxVal, float kneeWidth)
        {
            if (kneeWidth <= 0f) return Mathf.Clamp(value, minVal, maxVal);
            float upperKnee = maxVal - kneeWidth;
            if (value > upperKnee)
                return upperKnee + SoftEase(value - upperKnee, kneeWidth);
            float lowerKnee = minVal + kneeWidth;
            if (value < lowerKnee)
                return lowerKnee - SoftEase(lowerKnee - value, kneeWidth);
            return value;
        }

        static float SoftEase(float excess, float headroom)
        {
            if (excess <= 0f || headroom <= 0f) return 0f;
            float em2 = Mathf.Exp(-2f * (excess / headroom));
            return headroom * ((1f - em2) / (1f + em2));
        }

        /// <summary>
        /// Advances the sprung car body by <paramref name="dt"/> seconds (clamped to 0.05 s, integrated
        /// with fixed 1/120 s sub-steps).
        /// </summary>
        /// <param name="dt">Frame delta time in seconds.</param>
        /// <param name="accelLocal">Low-passed vehicle-space acceleration (m/s^2, +X right, +Z forward).</param>
        /// <param name="wheelCompressions">Four wheel compressions 0..1 (0=FL, 1=FR, 2=RL, 3=RR); may be null.</param>
        /// <param name="grounded">True when at least one wheel is on the ground.</param>
        /// <param name="landingImpact">Landing shock 0..1 (fresh rise triggers heave drop + rebounds).</param>
        /// <param name="hitLocal">Collision/knock push in vehicle space (tilts body away from push).</param>
        /// <param name="speedFactor">Normalized ground speed 0..1.</param>
        /// <param name="onStonePaving">True when rolling on stone paving (enables 9/17 Hz rumble).</param>
        public void Step(
            float dt,
            Vector3 accelLocal,
            float[] wheelCompressions,
            bool grounded,
            float landingImpact,
            Vector3 hitLocal,
            float speedFactor,
            bool onStonePaving)
        {
            float stepDt = dt > 0f ? Mathf.Min(dt, MaxDt) : 0f;

            float ax = Mathf.Clamp(accelLocal.x, -MaxAccelMs2, MaxAccelMs2);
            float az = Mathf.Clamp(accelLocal.z, -MaxAccelMs2, MaxAccelMs2);
            float land = Mathf.Clamp01(landingImpact);
            float spd = Mathf.Clamp01(speedFactor);

            // 1. Discrete landing impulse on rising edge of landingImpact
            if (land > _prevLandImpact + 0.02f)
            {
                float targetDownVel = -land * LandingPeakVelMs;
                if (targetDownVel < _heaveVel)
                    _heaveVel = targetDownVel;
                // Subtle nose-down nod on landing (heavier front end)
                _pitchVel += land * 14f;
            }
            _prevLandImpact = land;

            // 2. Hit impulse: tilts the body away from the push (r x F about roll centre)
            Vector3 clampedHit = Vector3.ClampMagnitude(hitLocal, 1.5f);
            float hitSqr = clampedHit.sqrMagnitude;
            float prevHitSqr = _prevHitLocal.sqrMagnitude;
            if (hitSqr > prevHitSqr + 0.0025f)
            {
                _rollVel += -clampedHit.x * 55f;
                _pitchVel += clampedHit.z * 45f;
                _heaveVel -= Mathf.Sqrt(hitSqr) * 0.35f;
            }
            _prevHitLocal = clampedHit;

            // 3. High-pass four-wheel compression transients (kerbs & uneven road bumps without
            //    double-counting steady tyre-model cornering/braking roll).
            float bumpHeave = 0f;
            float bumpPitch = 0f;
            float bumpRoll = 0f;
            if (wheelCompressions != null && wheelCompressions.Length >= 4)
            {
                float c0 = grounded ? Mathf.Clamp01(wheelCompressions[0]) : 0f;
                float c1 = grounded ? Mathf.Clamp01(wheelCompressions[1]) : 0f;
                float c2 = grounded ? Mathf.Clamp01(wheelCompressions[2]) : 0f;
                float c3 = grounded ? Mathf.Clamp01(wheelCompressions[3]) : 0f;

                if (!_compBaseInit)
                {
                    _compBase[0] = c0;
                    _compBase[1] = c1;
                    _compBase[2] = c2;
                    _compBase[3] = c3;
                    _compBaseInit = true;
                }
                else if (stepDt > 0f)
                {
                    float baseAlpha = 1f - Mathf.Exp(-9.4248f * stepDt); // ~1.5 Hz baseline
                    _compBase[0] = Mathf.Lerp(_compBase[0], c0, baseAlpha);
                    _compBase[1] = Mathf.Lerp(_compBase[1], c1, baseAlpha);
                    _compBase[2] = Mathf.Lerp(_compBase[2], c2, baseAlpha);
                    _compBase[3] = Mathf.Lerp(_compBase[3], c3, baseAlpha);
                }

                if (grounded)
                {
                    float d0 = c0 - _compBase[0];
                    float d1 = c1 - _compBase[1];
                    float d2 = c2 - _compBase[2];
                    float d3 = c3 - _compBase[3];

                    float avgD = 0.25f * (d0 + d1 + d2 + d3);
                    float frontMinusRear = 0.5f * ((d0 + d1) - (d2 + d3));
                    float leftMinusRight = 0.5f * ((d0 + d2) - (d1 + d3));

                    bumpHeave = avgD * 0.085f;
                    bumpPitch = -frontMinusRear * 3.2f; // front bump lifts nose (-X)
                    bumpRoll = -leftMinusRight * 4.2f;  // left kerb lifts left side, tipping roof right (-Z)
                }
            }

            // 4. Steady-state acceleration targets (exact 2.6 deg dive, 2.0 deg squat, 3.4 deg roll at 8 m/s^2)
            float pitchAccelTarget = 0f;
            float rollAccelTarget = 0f;
            if (grounded)
            {
                pitchAccelTarget = az < 0f
                    ? (-az) * (BrakeDiveAtRefDeg / RefAccelMs2)
                    : (-az) * (SquatAtRefDeg / RefAccelMs2);
                rollAccelTarget = ax * (OutwardRollAtRefDeg / RefAccelMs2);
            }

            // Hit sustained push target (decays alongside hitLocal)
            float hitPitchTarget = clampedHit.z * 1.4f;
            float hitRollTarget = -clampedHit.x * 1.8f;

            _targetHeave = grounded ? bumpHeave : 0.025f;
            _targetPitchDeg = Mathf.Clamp(pitchAccelTarget + bumpPitch + hitPitchTarget, -MaxSquatDeg, MaxDiveDeg);
            _targetRollDeg = Mathf.Clamp(rollAccelTarget + bumpRoll + hitRollTarget, -MaxRollDeg, MaxRollDeg);

            // 5. Fixed 1/120 s sub-stepping with linear interpolation for jitter-free display
            _accum += stepDt;
            while (_accum >= FixedStep)
            {
                _prevHeave = _heave;
                _prevPitch = _pitchDeg;
                _prevRoll = _rollDeg;
                StepFixed(FixedStep);
                _accum -= FixedStep;
            }

            float alpha = _accum / FixedStep;
            SpringHeave = Mathf.Lerp(_prevHeave, _heave, alpha);
            SpringPitchDeg = Mathf.Lerp(_prevPitch, _pitchDeg, alpha);
            SpringRollDeg = Mathf.Lerp(_prevRoll, _rollDeg, alpha);

            // 6. Idle engine shake (0.15 mm @ 11 Hz) & stone-paving road rumble (up to 4 mm, ~9 & 17 Hz)
            if (stepDt > 0f)
            {
                _idlePhase = WrapPhase(_idlePhase + TwoPi * IdleFreqHz * stepDt);
                _rumblePhase1 = WrapPhase(_rumblePhase1 + TwoPi * RumbleFreq1Hz * stepDt);
                _rumblePhase2 = WrapPhase(_rumblePhase2 + TwoPi * RumbleFreq2Hz * stepDt);
                _rumbleMod1 = WrapPhase(_rumbleMod1 + TwoPi * RumbleMod1Hz * stepDt);
                _rumbleMod2 = WrapPhase(_rumbleMod2 + TwoPi * RumbleMod2Hz * stepDt);

                float pavingTarget = (grounded && onStonePaving) ? 1f : 0f;
                _pavingSmooth = Mathf.Lerp(_pavingSmooth, pavingTarget, 1f - Mathf.Exp(-14f * stepDt));
            }

            float idleWeight = Mathf.Clamp01(1f - spd * 6f);
            float idleHeave = Mathf.Sin(_idlePhase) * IdleAmpM * idleWeight;
            float idleRoll = Mathf.Sin(_idlePhase * 0.5f + 0.7f) * 0.035f * idleWeight;

            float rumbleScale = _pavingSmooth * spd;
            float mod1 = 0.65f + 0.35f * Mathf.Sin(_rumbleMod1);
            float mod2 = 0.60f + 0.40f * Mathf.Sin(_rumbleMod2);
            float rawRumble = 0.62f * mod1 * Mathf.Sin(_rumblePhase1)
                            + 0.38f * mod2 * Mathf.Sin(_rumblePhase2);
            float rumbleHeave = rawRumble * RumbleMaxAmpM * rumbleScale;
            float rumbleRoll = (0.60f * Mathf.Sin(_rumblePhase1 + 1.9f) + 0.40f * Mathf.Sin(_rumblePhase2 + 0.8f))
                             * 0.14f * rumbleScale;
            float rumblePitch = (0.60f * Mathf.Sin(_rumblePhase1 + 3.7f) + 0.40f * Mathf.Sin(_rumblePhase2 + 2.3f))
                              * 0.09f * rumbleScale;

            BaseHeave = Mathf.Clamp(SpringHeave + idleHeave + rumbleHeave, MinHeaveM, MaxHeaveM);
            BasePitchDeg = Mathf.Clamp(SpringPitchDeg + rumblePitch, -MaxSquatDeg, MaxDiveDeg);
            BaseRollDeg = Mathf.Clamp(SpringRollDeg + idleRoll + rumbleRoll, -MaxRollDeg, MaxRollDeg);
            CombineOutputs();
        }

        /// <summary>
        /// Advances the fast bump-stop corner-lift spring toward the upward heave/pitch/roll targets
        /// needed when one or more wheels would rise past their wheel-arch limit. Uses unconditionally
        /// stable implicit Euler sub-steps at 1/120 s.
        /// </summary>
        public void StepBumpStop(float dt, float targetHeaveLift, float targetPitchDeltaDeg, float targetRollDeltaDeg)
        {
            float stepDt = dt > 0f ? Mathf.Min(dt, MaxDt) : 0f;
            float tHeave = Mathf.Clamp(targetHeaveLift, 0f, MaxBumpLiftHeaveM);
            float tPitch = Mathf.Clamp(targetPitchDeltaDeg, -MaxBumpLiftPitchDeg, MaxBumpLiftPitchDeg);
            float tRoll = Mathf.Clamp(targetRollDeltaDeg, -MaxBumpLiftRollDeg, MaxBumpLiftRollDeg);

            if (stepDt > 0f)
            {
                int subSteps = Mathf.Max(1, Mathf.CeilToInt(stepDt / FixedStep));
                float h = stepDt / subSteps;
                float invDenom = 1f / (1f + h * BumpStopC + h * h * BumpStopK);
                float hk = h * BumpStopK;

                for (int s = 0; s < subSteps; s++)
                {
                    _bumpHeaveVel = (_bumpHeaveVel + hk * (tHeave - _bumpHeave)) * invDenom;
                    _bumpHeave += h * _bumpHeaveVel;
                    if (_bumpHeave < 0f)
                    {
                        _bumpHeave = 0f;
                        if (_bumpHeaveVel < 0f) _bumpHeaveVel = 0f;
                    }
                    else if (_bumpHeave > MaxBumpLiftHeaveM)
                    {
                        _bumpHeave = MaxBumpLiftHeaveM;
                        if (_bumpHeaveVel > 0f) _bumpHeaveVel = 0f;
                    }

                    _bumpPitchVel = (_bumpPitchVel + hk * (tPitch - _bumpPitchDeg)) * invDenom;
                    _bumpPitchDeg += h * _bumpPitchVel;
                    if (_bumpPitchDeg < -MaxBumpLiftPitchDeg)
                    {
                        _bumpPitchDeg = -MaxBumpLiftPitchDeg;
                        if (_bumpPitchVel < 0f) _bumpPitchVel = 0f;
                    }
                    else if (_bumpPitchDeg > MaxBumpLiftPitchDeg)
                    {
                        _bumpPitchDeg = MaxBumpLiftPitchDeg;
                        if (_bumpPitchVel > 0f) _bumpPitchVel = 0f;
                    }

                    _bumpRollVel = (_bumpRollVel + hk * (tRoll - _bumpRollDeg)) * invDenom;
                    _bumpRollDeg += h * _bumpRollVel;
                    if (_bumpRollDeg < -MaxBumpLiftRollDeg)
                    {
                        _bumpRollDeg = -MaxBumpLiftRollDeg;
                        if (_bumpRollVel < 0f) _bumpRollVel = 0f;
                    }
                    else if (_bumpRollDeg > MaxBumpLiftRollDeg)
                    {
                        _bumpRollDeg = MaxBumpLiftRollDeg;
                        if (_bumpRollVel > 0f) _bumpRollVel = 0f;
                    }
                }
            }
            else
            {
                _bumpHeave = tHeave;
                _bumpPitchDeg = tPitch;
                _bumpRollDeg = tRoll;
                _bumpHeaveVel = 0f;
                _bumpPitchVel = 0f;
                _bumpRollVel = 0f;
            }

            BumpHeave = _bumpHeave;
            BumpPitchDeg = _bumpPitchDeg;
            BumpRollDeg = _bumpRollDeg;
            CombineOutputs();
        }

        /// <summary>
        /// Engages the solid bump-stop contact floor on sudden impacts so a grounded tyre stays
        /// within 0.01 m of the road while staying inside its wheel arch, then rebounds smoothly
        /// on the fast spring.
        /// </summary>
        public void EnforceBumpStopFloor(float addHeaveLift, float addPitchDeltaDeg, float addRollDeltaDeg)
        {
            if (addHeaveLift > 0f)
            {
                _bumpHeave = Mathf.Min(MaxBumpLiftHeaveM, _bumpHeave + addHeaveLift);
                if (_bumpHeaveVel < 0f) _bumpHeaveVel = 0f;
            }
            if (Mathf.Abs(addPitchDeltaDeg) > 1e-5f)
            {
                _bumpPitchDeg = Mathf.Clamp(_bumpPitchDeg + addPitchDeltaDeg, -MaxBumpLiftPitchDeg, MaxBumpLiftPitchDeg);
                if (addPitchDeltaDeg * _bumpPitchVel < 0f) _bumpPitchVel = 0f;
            }
            if (Mathf.Abs(addRollDeltaDeg) > 1e-5f)
            {
                _bumpRollDeg = Mathf.Clamp(_bumpRollDeg + addRollDeltaDeg, -MaxBumpLiftRollDeg, MaxBumpLiftRollDeg);
                if (addRollDeltaDeg * _bumpRollVel < 0f) _bumpRollVel = 0f;
            }

            BumpHeave = _bumpHeave;
            BumpPitchDeg = _bumpPitchDeg;
            BumpRollDeg = _bumpRollDeg;
            CombineOutputs();
        }

        void CombineOutputs()
        {
            Heave = BaseHeave + BumpHeave;
            PitchDeg = BasePitchDeg + BumpPitchDeg;
            RollDeg = BaseRollDeg + BumpRollDeg;
        }

        void StepFixed(float h)
        {
            // Heave (1.7 Hz, zeta 0.38)
            float heaveAcc = HeaveK * (_targetHeave - _heave) - HeaveC * _heaveVel;
            _heaveVel += heaveAcc * h;
            _heave += _heaveVel * h;
            if (_heave < MinHeaveM)
            {
                _heave = MinHeaveM;
                if (_heaveVel < 0f) _heaveVel = 0f;
            }
            else if (_heave > MaxHeaveM)
            {
                _heave = MaxHeaveM;
                if (_heaveVel > 0f) _heaveVel = 0f;
            }

            // Pitch (1.6 Hz, zeta 0.42)
            float pitchAcc = PitchK * (_targetPitchDeg - _pitchDeg) - PitchC * _pitchVel;
            _pitchVel += pitchAcc * h;
            _pitchDeg += _pitchVel * h;
            if (_pitchDeg < -MaxSquatDeg)
            {
                _pitchDeg = -MaxSquatDeg;
                if (_pitchVel < 0f) _pitchVel = 0f;
            }
            else if (_pitchDeg > MaxDiveDeg)
            {
                _pitchDeg = MaxDiveDeg;
                if (_pitchVel > 0f) _pitchVel = 0f;
            }

            // Roll (1.5 Hz, zeta 0.40)
            float rollAcc = RollK * (_targetRollDeg - _rollDeg) - RollC * _rollVel;
            _rollVel += rollAcc * h;
            _rollDeg += _rollVel * h;
            if (_rollDeg < -MaxRollDeg)
            {
                _rollDeg = -MaxRollDeg;
                if (_rollVel < 0f) _rollVel = 0f;
            }
            else if (_rollDeg > MaxRollDeg)
            {
                _rollDeg = MaxRollDeg;
                if (_rollVel > 0f) _rollVel = 0f;
            }
        }

        static float WrapPhase(float p)
        {
            while (p >= TwoPi) p -= TwoPi;
            return p;
        }
    }
}
