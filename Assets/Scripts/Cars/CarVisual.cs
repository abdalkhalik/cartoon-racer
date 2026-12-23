using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Holds the references the controller needs to animate the car body: spinning wheels,
    /// steering front wheels, squash-and-stretch root, brake lights and so on.
    /// </summary>
    public class CarVisual : MonoBehaviour
    {
        public Transform Root;                 // squash-and-stretch target
        public Transform[] Wheels = new Transform[0];
        public Transform[] FrontWheels = new Transform[0];
        public Transform Spoiler;
        public Transform Antenna;
        public Transform Propeller;
        public MeshRenderer[] BodyRenderers = new MeshRenderer[0];
        public MeshRenderer[] TailLights = new MeshRenderer[0];
        public Vector3 BaseScale = Vector3.one;
        public float PaintSmoothness = 0.45f;
        public float PaintMetallic = 0f;

        // Crafted machine rendering & articulation (used when built via MachineKit).
        public bool CraftedBody;
        public MachineInstance CraftedMachine;
        public string CraftedMachineName;
        public bool CraftedHi;
        public Color CurrentPaintColor = Color.white;
        public MeshRenderer[] CraftedGlassRenderers = new MeshRenderer[0];
        public MeshRenderer[] CraftedGlowBrakeRenderers = new MeshRenderer[0];
        public bool CraftedWheels;
        public float CraftedWheelRadius = 0.62f;
        public float[] CraftedWheelRadii;
        public float CraftedFrontSteerMaxDeg = 28f;
        public int[] WheelSpringIndices;
        public float WheelSuspensionTravel = 0.14f;
        public Transform SteerFork;
        public Vector3 SteerAxis = new Vector3(0f, 0.8867f, -0.4623f);
        public float SteerMaxDeg = 26f;
        public float SteerMinDeg = 5f;
        public float SteerWalkSpeed = 2f;
        public float ForkCompressionTravel = 0.10f;
        public Transform RearSwing;
        public float SwingCompressionMaxDeg = 7f;
        public float SteerSmoothRate = 12f;
        public float SuspensionCompressRate = 22f;
        public float SuspensionReboundRate = 9f;
        public float CraftedBrakeGlowOff = 1.5f;
        public float CraftedBrakeGlowOn = 5.5f;

        // Crafted tilted steering wheels, outboard motor, aero surfaces & tank barrel recoil.
        public bool CraftedSteeringWheel;
        public Vector3 SteeringWheelAxis = Vector3.forward;
        public float SteeringWheelMaxDeg = 110f;
        public Transform OutboardMotor;
        public float OutboardMaxYawDeg = 28f;
        public GameObject PropBlurDisc;
        public MeshRenderer[] PropSolidRenderers = new MeshRenderer[0];
        public float PropDiscSwapSpeed = 14f;
        public Transform AileronLeft;
        public Transform AileronRight;
        public float AileronMaxDeg = 18f;
        public Transform Rudder;
        public float RudderMaxDeg = 24f;
        public Transform Elevator;
        public float ElevatorMaxDeg = 20f;
        public Transform ControlStick;
        public float StickRollMaxDeg = 16f;
        public float StickPitchMaxDeg = 14f;
        public Transform RecoilBarrel;
        public float BarrelRecoilDist = 0.28f;
        public float BarrelRecoilReturnRate = 7f;

        // The character at the controls. Kept out of BodyRenderers on purpose: repainting or
        // ghosting the vehicle must never recolour the driver's face.
        public Transform Driver;
        public Transform DriverHead;
        public Transform[] DriverArms = new Transform[0];
        public RiderRig Rider;
        public Transform SteeringWheel;
        public Transform Turret;      // tanks: swivels onto the target
        public Transform Barrel;      // tanks: muzzle transform, used as the shell spawn

        static readonly int PropGlowStrength = Shader.PropertyToID("_GlowStrength");
        static MaterialPropertyBlock _brakeMpb;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _brakeMpb = null;
        }

        CarController _controller;
        bool _controllerChecked;
        bool _craftedRestCached;
        Vector3 _forkRestPos;
        Quaternion _forkRestRot = Quaternion.identity;
        Quaternion _swingRestRot = Quaternion.identity;
        Quaternion _outboardRestRot = Quaternion.identity;
        Quaternion _ailLRestRot = Quaternion.identity;
        Quaternion _ailRRestRot = Quaternion.identity;
        Quaternion _rudderRestRot = Quaternion.identity;
        Quaternion _elevatorRestRot = Quaternion.identity;
        Quaternion _stickRestRot = Quaternion.identity;
        Vector3 _barrelRestPos;
        Quaternion _barrelRestRot = Quaternion.identity;
        float _frontComp;
        float _rearComp;
        float _barrelRecoil;
        float _barrelPitchDeg;
        float _aeroBank;
        float _aeroPitch;
        bool _propDiscActive;
        bool _propDiscInit;
        bool _brakeStateInit;
        bool _brakeOn;

        // Per-wheel rest pose, suspension smoothing & multi-radius spin buffers (allocated once).
        bool _wheelCachesReady;
        Vector3[] _wheelRestPos;
        float[] _wheelComp;
        float[] _wheelSpins;
        bool[] _wheelIsFront;

        // Base vs active upgrade renderer tracking so UpgradeParts.Apply can replace parts cleanly.
        MeshRenderer[] _baseBodyRenderers;
        MeshRenderer[] _baseGlassRenderers;
        GameObject[] _upgradeRoots;
        bool _isGhosted;
        Color _ghostColor = Color.white;

        Quaternion _headBase = Quaternion.identity;
        Quaternion[] _armBase;
        Quaternion _wheelBase = Quaternion.identity;
        bool _driverBaseCached;
        float _driverSteer;

        float _wheelSpin;
        float _steerAngle;
        float _antennaPhase;

        void Awake()
        {
            if (Root == null) Root = transform;
            BaseScale = Root.localScale;
        }

        float _bankRoll;
        float _bankPitch;

        /// <summary>Leans the body into turns — planes bank hard, boats heel gently.</summary>
        public void ApplyBank(float steer, float verticalVel, float rollDegrees, float dt)
        {
            if (Root == null) return;
            _bankRoll = Mathf.Lerp(_bankRoll, -steer * rollDegrees, 5f * dt);
            _bankPitch = Mathf.Lerp(_bankPitch, Mathf.Clamp(-verticalVel * 3f, -12f, 12f), 4f * dt);
            Root.localRotation = Quaternion.Euler(_bankPitch, 0f, _bankRoll);
        }

        /// <summary>Snapshots rest transforms of crafted suspension, steering, aero and turret nodes.</summary>
        public void CacheCraftedRestPose()
        {
            if (SteerFork != null)
            {
                _forkRestPos = SteerFork.localPosition;
                _forkRestRot = SteerFork.localRotation;
            }
            if (RearSwing != null)
                _swingRestRot = RearSwing.localRotation;
            if (OutboardMotor != null)
                _outboardRestRot = OutboardMotor.localRotation;
            if (AileronLeft != null)
                _ailLRestRot = AileronLeft.localRotation;
            if (AileronRight != null)
                _ailRRestRot = AileronRight.localRotation;
            if (Rudder != null)
                _rudderRestRot = Rudder.localRotation;
            if (Elevator != null)
                _elevatorRestRot = Elevator.localRotation;
            if (ControlStick != null)
                _stickRestRot = ControlStick.localRotation;
            if (RecoilBarrel != null)
            {
                _barrelRestPos = RecoilBarrel.localPosition;
                _barrelRestRot = RecoilBarrel.localRotation;
            }
            CacheWheelBuffers();
            _craftedRestCached = true;
        }

        void CacheWheelBuffers()
        {
            int count = Wheels != null ? Wheels.Length : 0;
            _wheelRestPos = new Vector3[count];
            _wheelComp = new float[count];
            _wheelSpins = new float[count];
            _wheelIsFront = new bool[count];
            for (int i = 0; i < count; i++)
            {
                Transform w = Wheels[i];
                _wheelRestPos[i] = w != null ? w.localPosition : Vector3.zero;
                _wheelIsFront[i] = w != null && FrontWheels != null && System.Array.IndexOf(FrontWheels, w) >= 0;
            }
            _wheelCachesReady = true;
        }

        void EnsureController()
        {
            if (_controllerChecked) return;
            _controller = GetComponentInParent<CarController>();
            _controllerChecked = true;
        }

        /// <summary>Records the base crafted renderer arrays so upgrades can be swapped cleanly.</summary>
        public void SetCraftedBaseRenderers(MeshRenderer[] body, MeshRenderer[] glass,
                                            MeshRenderer[] tailLights, MeshRenderer[] glowBrakes)
        {
            _baseBodyRenderers = body ?? System.Array.Empty<MeshRenderer>();
            _baseGlassRenderers = glass ?? System.Array.Empty<MeshRenderer>();
            BodyRenderers = _baseBodyRenderers;
            CraftedGlassRenderers = _baseGlassRenderers;
            TailLights = tailLights ?? System.Array.Empty<MeshRenderer>();
            CraftedGlowBrakeRenderers = glowBrakes ?? System.Array.Empty<MeshRenderer>();
        }

        /// <summary>Replaces any mounted crafted upgrade objects and merges their renderers.</summary>
        public void SetUpgradeParts(GameObject[] roots, MeshRenderer[] opaqueRenderers,
                                    MeshRenderer[] glassRenderers)
        {
            if (_upgradeRoots != null)
            {
                for (int i = 0; i < _upgradeRoots.Length; i++)
                    if (_upgradeRoots[i] != null) Build.SafeDestroy(_upgradeRoots[i]);
            }
            _upgradeRoots = roots;

            if (_baseBodyRenderers == null)
                _baseBodyRenderers = BodyRenderers ?? System.Array.Empty<MeshRenderer>();
            if (_baseGlassRenderers == null)
                _baseGlassRenderers = CraftedGlassRenderers ?? System.Array.Empty<MeshRenderer>();

            BodyRenderers = CombineRenderers(_baseBodyRenderers, opaqueRenderers);
            CraftedGlassRenderers = CombineRenderers(_baseGlassRenderers, glassRenderers);

            if (_isGhosted)
                SetGhosted(true, _ghostColor);
        }

        /// <summary>Removes all mounted crafted upgrade parts and restores base renderer arrays.</summary>
        public void ClearUpgradeParts()
        {
            SetUpgradeParts(null, null, null);
        }

        static MeshRenderer[] CombineRenderers(MeshRenderer[] a, MeshRenderer[] b)
        {
            int lenA = a != null ? a.Length : 0;
            int lenB = b != null ? b.Length : 0;
            if (lenB == 0) return a ?? System.Array.Empty<MeshRenderer>();
            if (lenA == 0) return b;
            var merged = new MeshRenderer[lenA + lenB];
            System.Array.Copy(a, 0, merged, 0, lenA);
            System.Array.Copy(b, 0, merged, lenA, lenB);
            return merged;
        }

        /// <summary>Kicks the crafted tank barrel backwards along its bore on firing.</summary>
        public void TriggerBarrelRecoil()
        {
            if (RecoilBarrel == null) return;
            if (!_craftedRestCached) CacheCraftedRestPose();
            _barrelRecoil = 1f;
            ApplyBarrelTransform();
        }

        /// <summary>Smoothly pitches the crafted tank barrel (positive degrees elevates muzzle).</summary>
        public void SetBarrelPitch(float pitchDeg, float dt)
        {
            if (RecoilBarrel == null) return;
            if (!_craftedRestCached) CacheCraftedRestPose();
            float clamped = Mathf.Clamp(pitchDeg, -8f, 14f);
            float safeDt = dt > 0f ? Mathf.Min(dt, 0.1f) : 0f;
            _barrelPitchDeg = safeDt > 0f
                ? Mathf.MoveTowards(_barrelPitchDeg, clamped, 45f * safeDt)
                : clamped;
            ApplyBarrelTransform();
        }

        void ApplyBarrelTransform()
        {
            if (RecoilBarrel == null) return;
            // Negative X rotation tilts +Z barrel upward toward +Y.
            Quaternion rot = _barrelRestRot * Quaternion.Euler(-_barrelPitchDeg, 0f, 0f);
            RecoilBarrel.localRotation = rot;
            Vector3 recoilBack = rot * Vector3.back;
            RecoilBarrel.localPosition = _barrelRestPos + recoilBack * (_barrelRecoil * BarrelRecoilDist);
        }

        /// <summary>Spins the wheels by ground speed and turns the front pair by the steer input.</summary>
        public void UpdateWheels(float forwardSpeed, float steer, float dt)
        {
            float safeDt = dt > 0f ? Mathf.Min(dt, 0.1f) : 0f;

            if (Propeller != null)
            {
                Propeller.Rotate(0f, 0f, safeDt * (700f + Mathf.Abs(forwardSpeed) * 90f), Space.Self);
                UpdatePropBlurDisc(forwardSpeed);
            }

            if (RecoilBarrel != null && _barrelRecoil > 0f)
            {
                if (!_craftedRestCached) CacheCraftedRestPose();
                if (safeDt > 0f)
                {
                    _barrelRecoil = Mathf.Lerp(_barrelRecoil, 0f, 1f - Mathf.Exp(-BarrelRecoilReturnRate * safeDt));
                    if (_barrelRecoil < 0.001f) _barrelRecoil = 0f;
                }
                ApplyBarrelTransform();
            }

            if (CraftedWheels)
            {
                UpdateCraftedWheels(forwardSpeed, steer, safeDt);
                return;
            }

            _wheelSpin += forwardSpeed * 1.6f * Mathf.Rad2Deg * safeDt / 60f;
            _steerAngle = Mathf.Lerp(_steerAngle, steer * 26f, 12f * safeDt);

            if (WheelSpringIndices != null && WheelSpringIndices.Length > 0)
                UpdatePerWheelSuspension(safeDt);

            for (int i = 0; i < Wheels.Length; i++)
            {
                var w = Wheels[i];
                if (w == null) continue;
                bool isFront = _wheelCachesReady && i < _wheelIsFront.Length
                    ? _wheelIsFront[i]
                    : System.Array.IndexOf(FrontWheels, w) >= 0;
                float yaw = isFront ? _steerAngle : 0f;
                w.localRotation = Quaternion.Euler(0f, yaw, 90f) * Quaternion.Euler(0f, _wheelSpin, 0f);
            }
        }

        void UpdatePropBlurDisc(float forwardSpeed)
        {
            if (PropBlurDisc == null) return;
            float absSpeed = Mathf.Abs(forwardSpeed);
            bool wantDisc = _propDiscInit
                ? (_propDiscActive ? absSpeed > (PropDiscSwapSpeed - 2f) : absSpeed >= PropDiscSwapSpeed)
                : absSpeed >= PropDiscSwapSpeed;

            if (!_propDiscInit || wantDisc != _propDiscActive)
            {
                _propDiscInit = true;
                _propDiscActive = wantDisc;
                PropBlurDisc.SetActive(wantDisc);
                if (PropSolidRenderers != null)
                {
                    for (int i = 0; i < PropSolidRenderers.Length; i++)
                        if (PropSolidRenderers[i] != null)
                            PropSolidRenderers[i].enabled = !wantDisc;
                }
            }
        }

        void UpdatePerWheelSuspension(float safeDt)
        {
            if (Wheels == null || Wheels.Length == 0 || WheelSpringIndices == null || WheelSpringIndices.Length == 0)
                return;

            EnsureController();
            if (!_wheelCachesReady || _wheelRestPos == null || _wheelRestPos.Length != Wheels.Length)
                CacheWheelBuffers();

            float[] comps = _controller != null ? _controller.WheelCompression : null;
            int count = Mathf.Min(Wheels.Length, WheelSpringIndices.Length);

            for (int i = 0; i < count; i++)
            {
                Transform w = Wheels[i];
                if (w == null) continue;

                int springIdx = WheelSpringIndices[i];
                float target = (comps != null && springIdx >= 0 && springIdx < comps.Length)
                    ? Mathf.Clamp01(comps[springIdx])
                    : 0f;

                if (safeDt > 0f)
                {
                    float rate = target > _wheelComp[i] ? SuspensionCompressRate : SuspensionReboundRate;
                    _wheelComp[i] = Mathf.Lerp(_wheelComp[i], target, 1f - Mathf.Exp(-rate * safeDt));
                }
                else
                {
                    _wheelComp[i] = target;
                }

                Vector3 rest = _wheelRestPos[i];
                w.localPosition = new Vector3(rest.x, rest.y + _wheelComp[i] * WheelSuspensionTravel, rest.z);
            }
        }

        void UpdateCraftedWheels(float forwardSpeed, float steer, float safeDt)
        {
            EnsureController();
            if (!_craftedRestCached)
                CacheCraftedRestPose();
            else if (!_wheelCachesReady || _wheelRestPos == null || _wheelRestPos.Length != Wheels.Length)
                CacheWheelBuffers();

            bool steerFrontNodes = SteerFork == null && FrontWheels != null && FrontWheels.Length > 0;
            if (steerFrontNodes)
            {
                float targetFrontYaw = Mathf.Clamp(steer, -1f, 1f) * CraftedFrontSteerMaxDeg;
                _steerAngle = safeDt > 0f
                    ? Mathf.Lerp(_steerAngle, targetFrontYaw, 1f - Mathf.Exp(-SteerSmoothRate * safeDt))
                    : targetFrontYaw;
            }

            float defaultRadius = Mathf.Max(0.05f, CraftedWheelRadius);
            bool hasPerWheelRadii = CraftedWheelRadii != null && CraftedWheelRadii.Length > 0;

            // Crafted wheels spin about local X only (positive X rolls top forward along +Z).
            if (!hasPerWheelRadii)
                _wheelSpin = Mathf.Repeat(_wheelSpin + (forwardSpeed / defaultRadius) * Mathf.Rad2Deg * safeDt, 360f);

            for (int i = 0; i < Wheels.Length; i++)
            {
                Transform w = Wheels[i];
                if (w == null) continue;

                float spin;
                if (hasPerWheelRadii)
                {
                    float r = i < CraftedWheelRadii.Length ? Mathf.Max(0.05f, CraftedWheelRadii[i]) : defaultRadius;
                    _wheelSpins[i] = Mathf.Repeat(_wheelSpins[i] + (forwardSpeed / r) * Mathf.Rad2Deg * safeDt, 360f);
                    spin = _wheelSpins[i];
                }
                else
                {
                    spin = _wheelSpin;
                }

                if (steerFrontNodes && _wheelIsFront[i])
                    w.localRotation = Quaternion.Euler(0f, _steerAngle, 0f) * Quaternion.Euler(spin, 0f, 0f);
                else
                    w.localRotation = Quaternion.Euler(spin, 0f, 0f);
            }

            // Per-wheel independent suspension (cars / buggy).
            if (WheelSpringIndices != null && WheelSpringIndices.Length > 0)
                UpdatePerWheelSuspension(safeDt);

            // Fork + swingarm suspension & steering (motorbikes).
            if (SteerFork != null || RearSwing != null)
            {
                float targetFront = _controller != null ? Mathf.Clamp01(_controller.FrontCompression) : 0f;
                float targetRear = _controller != null ? Mathf.Clamp01(_controller.RearCompression) : 0f;

                if (safeDt > 0f)
                {
                    float frontRate = targetFront > _frontComp ? SuspensionCompressRate : SuspensionReboundRate;
                    float rearRate = targetRear > _rearComp ? SuspensionCompressRate : SuspensionReboundRate;
                    _frontComp = Mathf.Lerp(_frontComp, targetFront, 1f - Mathf.Exp(-frontRate * safeDt));
                    _rearComp = Mathf.Lerp(_rearComp, targetRear, 1f - Mathf.Exp(-rearRate * safeDt));
                }
                else
                {
                    _frontComp = targetFront;
                    _rearComp = targetRear;
                }

                if (SteerFork != null)
                {
                    Vector3 axis = SteerAxis.sqrMagnitude > 1e-6f
                        ? SteerAxis.normalized
                        : new Vector3(0f, 0.8867f, -0.4623f).normalized;
                    float topSpeed = _controller != null ? Mathf.Max(SteerWalkSpeed + 1f, _controller.TopSpeed) : 30f;
                    float speedT = Mathf.InverseLerp(SteerWalkSpeed, topSpeed, Mathf.Abs(forwardSpeed));
                    float maxDeg = Mathf.Lerp(SteerMaxDeg, SteerMinDeg, speedT);
                    float targetSteer = Mathf.Clamp(steer, -1f, 1f) * maxDeg;
                    _steerAngle = safeDt > 0f
                        ? Mathf.Lerp(_steerAngle, targetSteer, 1f - Mathf.Exp(-SteerSmoothRate * safeDt))
                        : targetSteer;

                    SteerFork.localRotation = _forkRestRot * Quaternion.AngleAxis(_steerAngle, axis);
                    SteerFork.localPosition = _forkRestPos + axis * (_frontComp * ForkCompressionTravel);
                }

                if (RearSwing != null)
                {
                    // Positive X rotation pitches -Z rear wheel upward on compression.
                    RearSwing.localRotation = _swingRestRot * Quaternion.Euler(_rearComp * SwingCompressionMaxDeg, 0f, 0f);
                }
            }
        }

        /// <summary>Cartoon squash and stretch: stretch when accelerating, squash when landing.</summary>
        public void ApplySquash(float stretch, float squash, float dt)
        {
            if (Root == null) return;
            var target = new Vector3(
                BaseScale.x * (1f - stretch * 0.10f + squash * 0.16f),
                BaseScale.y * (1f + stretch * 0.06f - squash * 0.24f),
                BaseScale.z * (1f + stretch * 0.16f + squash * 0.06f));
            Root.localScale = Vector3.Lerp(Root.localScale, target, 12f * dt);
        }

        public void WobbleAntenna(float speedFactor, float dt)
        {
            if (Antenna == null) return;
            _antennaPhase += dt * (4f + speedFactor * 14f);
            float tilt = Mathf.Sin(_antennaPhase) * (3f + speedFactor * 22f);
            Antenna.localRotation = Quaternion.Euler(tilt, 0f, Mathf.Cos(_antennaPhase * 0.7f) * tilt * 0.4f);
        }

        public void SetBrakeLights(bool on)
        {
            if (_brakeStateInit && _brakeOn == on) return;
            _brakeStateInit = true;
            _brakeOn = on;

            if (TailLights != null && TailLights.Length > 0)
            {
                var mat = on ? MatFactory.Glow(Palette.Taillight, 4f) : MatFactory.Glow(Palette.Taillight, 0.6f);
                for (int i = 0; i < TailLights.Length; i++)
                    if (TailLights[i] != null) TailLights[i].sharedMaterial = mat;
            }

            if (CraftedGlowBrakeRenderers != null && CraftedGlowBrakeRenderers.Length > 0)
            {
                if (_brakeMpb == null) _brakeMpb = new MaterialPropertyBlock();
                float strength = on ? CraftedBrakeGlowOn : CraftedBrakeGlowOff;
                for (int i = 0; i < CraftedGlowBrakeRenderers.Length; i++)
                {
                    var mr = CraftedGlowBrakeRenderers[i];
                    if (mr == null) continue;
                    mr.GetPropertyBlock(_brakeMpb);
                    _brakeMpb.SetFloat(PropGlowStrength, strength);
                    mr.SetPropertyBlock(_brakeMpb);
                }
            }
        }

        public void SetBodyColor(Color color)
        {
            CurrentPaintColor = color;
            var mat = CraftedBody
                ? MatFactory.Crafted(color)
                : MatFactory.Solid(color, PaintSmoothness, PaintMetallic);
            for (int i = 0; i < BodyRenderers.Length; i++)
                if (BodyRenderers[i] != null) BodyRenderers[i].sharedMaterial = mat;
        }

        /// <summary>
        /// Brings the character to life: drives the crafted <see cref="RiderRig"/> when present,
        /// or falls back to animating the primitive cartoon driver. Turns the steering wheel either way.
        /// </summary>
        public void UpdateDriver(in RiderState s, float dt)
        {
            if (!_driverBaseCached)
            {
                if (Rider == null && Driver != null)
                    Rider = Driver.GetComponent<RiderRig>();
                _headBase = DriverHead != null ? DriverHead.localRotation : Quaternion.identity;
                _armBase = new Quaternion[DriverArms.Length];
                for (int i = 0; i < DriverArms.Length; i++)
                    _armBase[i] = DriverArms[i] != null ? DriverArms[i].localRotation : Quaternion.identity;
                _wheelBase = SteeringWheel != null ? SteeringWheel.localRotation : Quaternion.identity;
                if (Rider != null && SteeringWheel != null && !CraftedSteeringWheel)
                    Rider.BindSteeringWheel(SteeringWheel);
                _driverBaseCached = true;
            }

            float safeDt = dt > 0f ? Mathf.Min(dt, 0.1f) : 0f;
            _driverSteer = safeDt > 0f ? Mathf.Lerp(_driverSteer, s.Steer, 8f * safeDt) : s.Steer;

            if (SteeringWheel != null)
            {
                if (CraftedSteeringWheel)
                {
                    Vector3 axis = SteeringWheelAxis.sqrMagnitude > 1e-6f ? SteeringWheelAxis : Vector3.forward;
                    SteeringWheel.localRotation = _wheelBase * Quaternion.AngleAxis(-_driverSteer * SteeringWheelMaxDeg, axis);
                }
                else
                {
                    SteeringWheel.localRotation = _wheelBase * Quaternion.Euler(0f, 0f, -_driverSteer * 62f);
                }
            }

            // Riverboat outboard motor swings the opposite way around Y when steering.
            if (OutboardMotor != null)
            {
                if (!_craftedRestCached) CacheCraftedRestPose();
                OutboardMotor.localRotation = _outboardRestRot * Quaternion.Euler(0f, -_driverSteer * OutboardMaxYawDeg, 0f);
            }

            // Stuntplane control surfaces & cockpit stick (updated before RiderRig.LateUpdate).
            if (AileronLeft != null || AileronRight != null || Rudder != null || Elevator != null || ControlStick != null)
            {
                if (!_craftedRestCached) CacheCraftedRestPose();
                float bankFromLean = Mathf.Abs(s.LeanDeg) > 0.5f ? Mathf.Clamp(s.LeanDeg / 45f, -1f, 1f) : 0f;
                float targetBank = Mathf.Clamp(bankFromLean + s.Steer * 0.45f, -1f, 1f);
                float targetPitch = Mathf.Clamp(s.Throttle * 0.85f + s.PitchDeg / 35f, -1f, 1f);
                float aeroBlend = safeDt > 0f ? (1f - Mathf.Exp(-10f * safeDt)) : 1f;
                _aeroBank = Mathf.Lerp(_aeroBank, targetBank, aeroBlend);
                _aeroPitch = Mathf.Lerp(_aeroPitch, targetPitch, aeroBlend);

                if (AileronLeft != null)
                    AileronLeft.localRotation = _ailLRestRot * Quaternion.Euler(-_aeroBank * AileronMaxDeg, 0f, 0f);
                if (AileronRight != null)
                    AileronRight.localRotation = _ailRRestRot * Quaternion.Euler(_aeroBank * AileronMaxDeg, 0f, 0f);
                if (Rudder != null)
                    Rudder.localRotation = _rudderRestRot * Quaternion.Euler(0f, -_driverSteer * RudderMaxDeg, 0f);
                if (Elevator != null)
                    Elevator.localRotation = _elevatorRestRot * Quaternion.Euler(_aeroPitch * ElevatorMaxDeg, 0f, 0f);
                if (ControlStick != null)
                    ControlStick.localRotation = _stickRestRot * Quaternion.Euler(-_aeroPitch * StickPitchMaxDeg, 0f, -_aeroBank * StickRollMaxDeg);
            }

            if (Rider != null)
            {
                Rider.SetState(in s);
                return;
            }

            if (Driver == null) return;

            float lean = _driverSteer * 9f * Mathf.Clamp01(0.35f + s.SpeedFactor);

            // Body braces against the turn, head looks where it is going.
            Driver.localRotation = Quaternion.Euler(0f, _driverSteer * 5f, -lean);
            if (DriverHead != null)
                DriverHead.localRotation = _headBase * Quaternion.Euler(0f, _driverSteer * 16f, 0f);

            for (int i = 0; i < DriverArms.Length; i++)
            {
                if (DriverArms[i] == null || _armBase == null || i >= _armBase.Length) continue;
                float side = i == 0 ? 1f : -1f;
                DriverArms[i].localRotation = _armBase[i] * Quaternion.Euler(_driverSteer * 7f * side, 0f, 0f);
            }
        }

        /// <summary>Compatibility overload forwarding to <see cref="UpdateDriver(in RiderState, float)"/>.</summary>
        public void UpdateDriver(float steer, float speedFactor, float dt)
        {
            var s = new RiderState
            {
                Vehicle = VehicleType.Car,
                Steer = steer,
                SpeedFactor = speedFactor
            };
            UpdateDriver(in s, dt);
        }

        /// <summary>Ghost power: body goes see-through, restored to the solid paint after.</summary>
        public void SetGhosted(bool on, Color bodyColor)
        {
            _isGhosted = on;
            _ghostColor = bodyColor;
            CurrentPaintColor = bodyColor;

            if (on)
            {
                var mat = LookSettings.Current == LookTier.Classic
                    ? MatFactory.Glass(new Color(bodyColor.r, bodyColor.g, bodyColor.b, 1f), 0.4f)
                    : MatFactory.GhostBody(bodyColor);
                for (int i = 0; i < BodyRenderers.Length; i++)
                    if (BodyRenderers[i] != null) BodyRenderers[i].sharedMaterial = mat;
                if (CraftedBody && CraftedGlassRenderers != null)
                {
                    for (int i = 0; i < CraftedGlassRenderers.Length; i++)
                        if (CraftedGlassRenderers[i] != null) CraftedGlassRenderers[i].sharedMaterial = mat;
                }
            }
            else
            {
                SetBodyColor(bodyColor);
                if (CraftedBody && CraftedGlassRenderers != null && CraftedGlassRenderers.Length > 0)
                {
                    var glassMat = MatFactory.CraftedGlass();
                    for (int i = 0; i < CraftedGlassRenderers.Length; i++)
                        if (CraftedGlassRenderers[i] != null) CraftedGlassRenderers[i].sharedMaterial = glassMat;
                }
            }
        }
    }

    /// <summary>
    /// Builds the cartoon car out of primitives. This is the code version of the hand placed
    /// "CartoonCar" that was in the scene: same silhouette, but rounder, with oversized wheels and
    /// headlights, a spoiler, exhausts and a wobbly antenna, and oriented so forward is +Z.
    /// </summary>
    public static class CarVisualBuilder
    {
        public const float WheelRadius = 0.62f;

        public static CarVisual Create(Transform parent, Color bodyColor, string name = "Visual")
        {
            var root = Build.Empty(name, parent);
            var visual = root.AddComponent<CarVisual>();
            visual.Root = root.transform;

            Material body = MatFactory.Solid(bodyColor, 0.5f);
            Material trim = MatFactory.Solid(Palette.Darker(bodyColor, 0.4f), 0.35f);
            Material chrome = MatFactory.Solid(Palette.Chrome, 0.85f, 0.7f);
            Material tyre = MatFactory.Solid(Palette.Tyre, 0.12f);
            Material rim = MatFactory.Solid(Palette.Rim, 0.7f, 0.4f);
            Material glass = MatFactory.Glass(Palette.Glass, 0.5f);
            Material lamp = MatFactory.Glow(Palette.Headlight, 3f);
            Material tail = MatFactory.Glow(Palette.Taillight, 1.2f);

            var bodyRenderers = new List<MeshRenderer>();
            var t = root.transform;

            // --- chassis -------------------------------------------------------------------
            bodyRenderers.Add(Build.Part("Body", PrimitiveType.Cube, t,
                new Vector3(0f, 0.95f, 0f), new Vector3(1.75f, 0.75f, 3.90f), body).GetComponent<MeshRenderer>());
            Build.Part("Skirt", PrimitiveType.Cube, t,
                new Vector3(0f, 0.60f, 0f), new Vector3(1.58f, 0.34f, 3.55f), trim);
            bodyRenderers.Add(Build.Part("Hood", PrimitiveType.Cube, t,
                new Vector3(0f, 1.30f, 1.28f), new Vector3(1.56f, 0.30f, 1.18f), body).GetComponent<MeshRenderer>());
            // Open-top cockpit tub: the roof came off so the driver is actually visible from the
            // chase camera, and a chrome roll hoop keeps the silhouette reading as a race car.
            bodyRenderers.Add(Build.Part("Cabin", PrimitiveType.Cube, t,
                new Vector3(0f, 1.42f, -0.35f), new Vector3(1.50f, 0.62f, 1.85f), body).GetComponent<MeshRenderer>());
            Build.Part("Tub", PrimitiveType.Cube, t,
                new Vector3(0f, 1.62f, -0.30f), new Vector3(1.18f, 0.30f, 1.45f), trim);
            Build.Part("SeatBack", PrimitiveType.Cube, t,
                new Vector3(0f, 1.86f, -1.06f), new Vector3(0.82f, 0.62f, 0.20f), trim);
            Build.Part("Hoop", PrimitiveType.Cylinder, t,
                new Vector3(0f, 2.02f, -1.22f), new Vector3(0.14f, 0.42f, 0.14f), chrome);
            Build.Part("Hoop_L", PrimitiveType.Cylinder, t,
                new Vector3(-0.52f, 1.92f, -1.22f), new Vector3(0.12f, 0.34f, 0.12f), chrome, new Vector3(0f, 0f, 16f));
            Build.Part("Hoop_R", PrimitiveType.Cylinder, t,
                new Vector3(0.52f, 1.92f, -1.22f), new Vector3(0.12f, 0.34f, 0.12f), chrome, new Vector3(0f, 0f, -16f));
            Build.Part("Dash", PrimitiveType.Cube, t,
                new Vector3(0f, 1.66f, 0.36f), new Vector3(1.16f, 0.22f, 0.30f), trim);

            // Rounded nose and tail caps give the silhouette its cartoon softness.
            bodyRenderers.Add(Build.Part("NoseCap", PrimitiveType.Sphere, t,
                new Vector3(0f, 1.00f, 1.88f), new Vector3(1.70f, 0.72f, 0.75f), body).GetComponent<MeshRenderer>());
            bodyRenderers.Add(Build.Part("TailCap", PrimitiveType.Sphere, t,
                new Vector3(0f, 1.00f, -1.90f), new Vector3(1.70f, 0.72f, 0.70f), body).GetComponent<MeshRenderer>());

            // --- glass ---------------------------------------------------------------------
            // Just a low racing screen now — the side and rear glass went with the roof, which
            // also frees three of the four transparent renderers a mobile GPU can afford.
            Build.Part("Windshield", PrimitiveType.Cube, t,
                new Vector3(0f, 1.76f, 0.52f), new Vector3(1.16f, 0.34f, 0.07f), glass, new Vector3(-24f, 0f, 0f));

            // --- bumpers, grille, lights ---------------------------------------------------
            Build.Part("Bumper_F", PrimitiveType.Cube, t,
                new Vector3(0f, 0.74f, 2.02f), new Vector3(1.86f, 0.32f, 0.26f), chrome);
            Build.Part("Bumper_R", PrimitiveType.Cube, t,
                new Vector3(0f, 0.74f, -2.04f), new Vector3(1.86f, 0.32f, 0.26f), chrome);
            Build.Part("Grille", PrimitiveType.Cube, t,
                new Vector3(0f, 1.04f, 2.02f), new Vector3(1.05f, 0.24f, 0.10f), trim);

            // Oversized headlights — the most "cartoon" detail on the car.
            Build.Part("Headlight_L", PrimitiveType.Sphere, t,
                new Vector3(-0.60f, 1.20f, 1.94f), new Vector3(0.40f, 0.40f, 0.26f), lamp);
            Build.Part("Headlight_R", PrimitiveType.Sphere, t,
                new Vector3(0.60f, 1.20f, 1.94f), new Vector3(0.40f, 0.40f, 0.26f), lamp);

            var tailL = Build.Part("Taillight_L", PrimitiveType.Cube, t,
                new Vector3(-0.62f, 1.12f, -2.06f), new Vector3(0.34f, 0.22f, 0.12f), tail).GetComponent<MeshRenderer>();
            var tailR = Build.Part("Taillight_R", PrimitiveType.Cube, t,
                new Vector3(0.62f, 1.12f, -2.06f), new Vector3(0.34f, 0.22f, 0.12f), tail).GetComponent<MeshRenderer>();

            // --- spoiler, exhausts, antenna -------------------------------------------------
            var spoiler = Build.Empty("Spoiler", t, new Vector3(0f, 0f, 0f));
            Build.Part("Post_L", PrimitiveType.Cube, spoiler.transform,
                new Vector3(-0.58f, 1.62f, -1.88f), new Vector3(0.12f, 0.46f, 0.12f), trim);
            Build.Part("Post_R", PrimitiveType.Cube, spoiler.transform,
                new Vector3(0.58f, 1.62f, -1.88f), new Vector3(0.12f, 0.46f, 0.12f), trim);
            Build.Part("Wing", PrimitiveType.Cube, spoiler.transform,
                new Vector3(0f, 1.88f, -1.94f), new Vector3(1.70f, 0.11f, 0.50f), body, new Vector3(-10f, 0f, 0f));

            Build.Part("Exhaust_L", PrimitiveType.Cylinder, t,
                new Vector3(-0.48f, 0.58f, -2.14f), new Vector3(0.17f, 0.13f, 0.17f), chrome, new Vector3(90f, 0f, 0f));
            Build.Part("Exhaust_R", PrimitiveType.Cylinder, t,
                new Vector3(0.48f, 0.58f, -2.14f), new Vector3(0.17f, 0.13f, 0.17f), chrome, new Vector3(90f, 0f, 0f));

            var antenna = Build.Empty("Antenna", t, new Vector3(-0.62f, 1.90f, -1.05f));
            Build.Part("Rod", PrimitiveType.Cylinder, antenna.transform,
                new Vector3(0f, 0.30f, 0f), new Vector3(0.05f, 0.32f, 0.05f), trim);
            Build.Part("Ball", PrimitiveType.Sphere, antenna.transform,
                new Vector3(0f, 0.64f, 0f), new Vector3(0.18f, 0.18f, 0.18f), MatFactory.Glow(Palette.Gold, 1.5f));

            // --- wheels ---------------------------------------------------------------------
            var wheels = new List<Transform>();
            var front = new List<Transform>();
            wheels.Add(MakeWheel(t, new Vector3(-0.88f, WheelRadius, 1.30f), tyre, rim, "Wheel_FL"));
            wheels.Add(MakeWheel(t, new Vector3(0.88f, WheelRadius, 1.30f), tyre, rim, "Wheel_FR"));
            front.Add(wheels[0]);
            front.Add(wheels[1]);
            wheels.Add(MakeWheel(t, new Vector3(-0.92f, WheelRadius, -1.34f), tyre, rim, "Wheel_RL"));
            wheels.Add(MakeWheel(t, new Vector3(0.92f, WheelRadius, -1.34f), tyre, rim, "Wheel_RR"));

            visual.Wheels = wheels.ToArray();
            visual.FrontWheels = front.ToArray();
            visual.Spoiler = spoiler.transform;
            visual.Antenna = antenna.transform;
            visual.BodyRenderers = bodyRenderers.ToArray();
            visual.TailLights = new[] { tailL, tailR };
            visual.BaseScale = Vector3.one;

            // Steering wheel, then the character to hold it.
            var wheelPivot = Build.Empty("SteeringWheel", t, new Vector3(0f, 1.60f, 0.20f)).transform;
            wheelPivot.localRotation = Quaternion.Euler(-22f, 0f, 0f);
            Build.Part("Rim", PrimitiveType.Cylinder, wheelPivot, Vector3.zero,
                new Vector3(0.44f, 0.03f, 0.44f), MatFactory.Solid(new Color(0.15f, 0.15f, 0.18f), 0.4f),
                new Vector3(90f, 0f, 0f));
            Build.Part("Spoke", PrimitiveType.Cube, wheelPivot, Vector3.zero,
                new Vector3(0.38f, 0.05f, 0.05f), MatFactory.Solid(Palette.Chrome, 0.8f, 0.6f),
                new Vector3(90f, 0f, 0f));
            visual.SteeringWheel = wheelPivot;

            Transform head, driverRoot;
            Transform[] arms;
            driverRoot = DriverVisualBuilder.Create(t, new Vector3(0f, 1.30f, -0.32f),
                DriverStyle.For(bodyColor), DriverPose.Wheel, 1f, out head, out arms);
            visual.Driver = driverRoot;
            visual.DriverHead = head;
            visual.DriverArms = arms;
            visual.Rider = driverRoot != null ? driverRoot.GetComponent<RiderRig>() : null;
            if (visual.Rider != null && visual.SteeringWheel != null)
                visual.Rider.BindSteeringWheel(visual.SteeringWheel);

            return visual;
        }

        static Transform MakeWheel(Transform parent, Vector3 pos, Material tyre, Material rim, string name)
        {
            // The pivot carries the steering yaw + rolling spin; the meshes hang underneath it.
            var pivot = Build.Empty(name, parent, pos);
            pivot.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            float d = WheelRadius * 2f;
            Build.Part("Tyre", PrimitiveType.Cylinder, pivot.transform,
                Vector3.zero, new Vector3(d, 0.18f, d), tyre);
            Build.Part("Hub", PrimitiveType.Cylinder, pivot.transform,
                new Vector3(0f, 0.02f, 0f), new Vector3(d * 0.55f, 0.20f, d * 0.55f), rim);
            Build.Part("Nut", PrimitiveType.Cube, pivot.transform,
                new Vector3(0f, 0.21f, 0f), new Vector3(0.10f, 0.04f, d * 0.42f), rim);
            return pivot.transform;
        }
    }
}
