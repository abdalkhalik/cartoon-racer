using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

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
        static Material _blobShadowMat;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _brakeMpb = null;
            _blobShadowMat = null;
        }

        Transform _blobShadow;
        Vector3 _blobShadowBaseScale = Vector3.one;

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

        /// <summary>
        /// Attaches a single shared-material soft blob shadow quad underneath the vehicle on Light tier
        /// so vehicles remain firmly grounded without paying for a full shadow map pass.
        /// </summary>
        public void AttachLightBlobShadow(VehicleType vehicle)
        {
            if (_blobShadow != null) return;
            Transform parent = transform.parent != null ? transform.parent : transform;

            float width, length, zOffset;
            switch (vehicle)
            {
                case VehicleType.Bike:
                    width = 1.35f; length = 3.60f; zOffset = 0.02f;
                    break;
                case VehicleType.Tank:
                    width = 3.20f; length = 5.10f; zOffset = -0.05f;
                    break;
                case VehicleType.Boat:
                    width = 2.40f; length = 5.00f; zOffset = -0.10f;
                    break;
                case VehicleType.Speedboat:
                    width = 1.95f; length = 5.40f; zOffset = -0.05f;
                    break;
                default:
                    width = 2.55f; length = 4.65f; zOffset = -0.02f;
                    break;
            }

            if (_blobShadowMat == null)
                _blobShadowMat = MatFactory.ParticleAlpha(FXTextures.SoftPuff, new Color(0.05f, 0.07f, 0.12f, 0.50f), 0);

            var go = new GameObject("LightBlobShadow");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.05f, zOffset);
            go.transform.localRotation = Quaternion.identity;
            _blobShadowBaseScale = new Vector3(width, 1f, length);
            go.transform.localScale = _blobShadowBaseScale;

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = FX.HorizontalQuadMesh();

            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _blobShadowMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;

            _blobShadow = go.transform;
        }

        void LateUpdate()
        {
            if (_blobShadow == null) return;
            EnsureController();
            if (_controller == null) return;

            bool grounded = _controller.IsGrounded;
            if (_blobShadow.gameObject.activeSelf != grounded)
                _blobShadow.gameObject.SetActive(grounded);
        }

        /// <summary>Ghost power: body goes see-through, restored to the solid paint after.</summary>
        public void SetGhosted(bool on, Color bodyColor)
        {
            _isGhosted = on;
            _ghostColor = bodyColor;
            CurrentPaintColor = bodyColor;

            if (on)
            {
                var mat = MatFactory.GhostBody(bodyColor);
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
    /// Backwards-compatible entry point kept for callers expecting <see cref="CarVisualBuilder"/>
    /// and <see cref="WheelRadius"/>. Delegates directly to the sculpted crafted car builder.
    /// </summary>
    public static class CarVisualBuilder
    {
        public const float WheelRadius = 0.62f;

        public static CarVisual Create(Transform parent, Color bodyColor, string name = "Visual")
        {
            return CarKitBuilder.Create(parent, bodyColor, CarArchetype.ClassicGT, name);
        }
    }
}
