using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CartoonRacer
{
    /// <summary>
    /// 3D showcase stage placed far from the track at <see cref="StageOrigin"/> behind the main
    /// menu and the garage. Displays the chosen machine on a draggable turntable (with inertia and
    /// slow idle rotation after 4 s), a sculpted standing showcase rider beside it using
    /// <see cref="RiderCatalog.SectionsForShowcase"/> with blended procedural animations, crafted
    /// <c>Set_paddock</c> / <c>Set_garage</c> scenery with single-mesh vertex-coloured room
    /// extensions (also on <see cref="LookTier.Classic"/> Light with soft blob shadows and zero
    /// shadow maps / probes), stage-local lighting, exact wheel/stand grounding, and 360-degree
    /// aspect-aware lens-shifted camera framing across 4:3 to 21:9. Zero per-frame allocations
    /// while idle.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class GarageStage : MonoBehaviour
    {
        public static readonly Vector3 StageOrigin = new Vector3(2600f, 0f, 2400f);

        public enum Scene { Menu, Garage }

        const float StageCameraFov = 44f;
        const float MenuPitchDeg = 5.5f;
        const float GaragePitchDeg = 7.0f;
        const float DefaultMachineYawDeg = 125f; // 35 deg from side profile towards camera at -Z
        const float RiderFacingYawDeg = 160f;    // standing open towards camera (-Z) and machine (+X)

        const float AutoTurnDelaySec = 4.0f;
        const float AutoTurnDegPerSec = 10.0f;
        const float InertiaDampRate = 3.6f;
        const float MaxInertiaVel = 420f;

        const float BounceDurationSec = 0.52f;
        const float WaveDurationSec = 1.55f;
        const float FistDurationSec = 1.45f;
        const int MaxBounceTargets = 24;
        const int HullDirCount = 14;
        const int TurntableSweepSteps = 16;
        const float YawSecantScale = 1.02f; // 1 / cos(11.25 deg): encloses every intermediate yaw

        // Low-contrast studio garage tones matched to Set_garage (no dark navy void around the room).
        static readonly Color MenuSkyColor = new Color(0.26f, 0.71f, 0.96f);
        static readonly Color MenuMeadowColor = new Color(0.55f, 0.77f, 0.43f);

        static readonly Color GarageSkyColor = new Color(0.76f, 0.77f, 0.78f);
        static readonly Color GarageWallColor = new Color(0.84f, 0.82f, 0.77f);
        static readonly Color GarageCeilingColor = new Color(0.76f, 0.77f, 0.78f);
        static readonly Color GarageDadoColor = new Color(0.21f, 0.49f, 0.53f);
        static readonly Color GarageTimberColor = new Color(0.51f, 0.36f, 0.22f);
        static readonly Color GarageFloorColor = new Color(0.74f, 0.77f, 0.81f);

        static readonly int PropWet = Shader.PropertyToID("_CRWet");
        static readonly int PropPuddle = Shader.PropertyToID("_CRPuddle");
        static readonly int PropRain = Shader.PropertyToID("_CRRain");
        static readonly int PropSnowCover = Shader.PropertyToID("_CRSnowCover");
        static readonly int PropGlobalSkyTop = Shader.PropertyToID("_CRSkyTopColor");
        static readonly int PropGlobalSkyHorizon = Shader.PropertyToID("_CRSkyHorizonColor");
        static readonly int PropRealSky = Shader.PropertyToID("_CRRealSky");
        static readonly int PropRealSkyYaw = Shader.PropertyToID("_CRRealSkyYaw");
        static readonly int PropRealSkyGrade = Shader.PropertyToID("_CRSkyGrade");

        static readonly int PropTopColor = Shader.PropertyToID("_TopColor");
        static readonly int PropHorizonColor = Shader.PropertyToID("_HorizonColor");
        static readonly int PropBottomColor = Shader.PropertyToID("_BottomColor");
        static readonly int PropHorizonSharpness = Shader.PropertyToID("_HorizonSharpness");
        static readonly int PropSunDirection = Shader.PropertyToID("_SunDirection");
        static readonly int PropSunColor = Shader.PropertyToID("_SunColor");
        static readonly int PropSunSize = Shader.PropertyToID("_SunSize");
        static readonly int PropCloudColor = Shader.PropertyToID("_CloudColor");
        static readonly int PropCloudCover = Shader.PropertyToID("_CloudCover");
        static readonly int PropCloudScale = Shader.PropertyToID("_CloudScale");
        static readonly int PropCloudSpeed = Shader.PropertyToID("_CloudSpeed");
        static readonly int PropOvercast = Shader.PropertyToID("_Overcast");
        static readonly int PropLightningFlash = Shader.PropertyToID("_LightningFlash");
        static readonly int PropBelowDetail = Shader.PropertyToID("_BelowDetail");
        static readonly int PropBelowAccentColor = Shader.PropertyToID("_BelowAccentColor");
        static readonly int PropPhotoSky = Shader.PropertyToID("_PhotoSky");

        static readonly Color RealPaddockHorizon = new Color(0.760f, 0.824f, 0.878f);

        static readonly Vector3[] HullDirections =
        {
            Vector3.right,
            Vector3.left,
            Vector3.up,
            Vector3.down,
            Vector3.forward,
            Vector3.back,
            new Vector3( 1f,  1f,  1f).normalized,
            new Vector3(-1f,  1f,  1f).normalized,
            new Vector3( 1f, -1f,  1f).normalized,
            new Vector3(-1f, -1f,  1f).normalized,
            new Vector3( 1f,  1f, -1f).normalized,
            new Vector3(-1f,  1f, -1f).normalized,
            new Vector3( 1f, -1f, -1f).normalized,
            new Vector3(-1f, -1f, -1f).normalized
        };

        static readonly float[] SweepCos = BuildSweepTable(false);
        static readonly float[] SweepSin = BuildSweepTable(true);

        static float[] BuildSweepTable(bool useSin)
        {
            var table = new float[TurntableSweepSteps];
            for (int i = 0; i < TurntableSweepSteps; i++)
            {
                float rad = i * (2f * Mathf.PI / TurntableSweepSteps);
                table[i] = useSin ? Mathf.Sin(rad) : Mathf.Cos(rad);
            }
            return table;
        }

        static AnimationCurve _sparkSizeCurve;
        static Gradient _sparkColorGrad;
        static Material _lightBlobMat;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _sparkSizeCurve = null;
            _sparkColorGrad = null;
            _lightBlobMat = null;
        }

        static Material LightBlobMaterial()
        {
            if (_lightBlobMat == null)
            {
                _lightBlobMat = MatFactory.TransparentSurface(
                    FXTextures.SoftPuff,
                    new Color(0.04f, 0.06f, 0.12f, 0.58f),
                    additive: false,
                    doubleSided: false,
                    queueOffset: 0,
                    camNear: 0.10f,
                    camFar: 0.30f);
            }
            return _lightBlobMat;
        }

        // ---- public state --------------------------------------------------------------
        public bool IsVisible { get; private set; }

        /// <summary>World-space camera pose computed for the active scene, vehicle and aspect.</summary>
        public Pose CameraPose { get; private set; }

        /// <summary>Vertical FOV used when framing the stage.</summary>
        public float CameraFov { get { return StageCameraFov; } }

        // ---- displayed configuration (for incremental rebuilds) ------------------------
        bool _hasState;
        Scene _scene;
        VehicleType _vehicle;
        int _paintIndex;
        MachineId _machine;
        internal bool Refit;
        string _riderId;
        int _engine;
        int _tyres;
        int _springs;
        int _body;
        LookTier _builtTier;
        bool _builtReal;

        // ---- stage hierarchy -----------------------------------------------------------
        GameObject _stageRoot;
        GameObject _sceneryRoot;
        GameObject _lightsRoot;
        Transform _turntableRoot;
        GameObject _machineHolder;
        GameObject _standRoot;
        GameObject _machineBlobRoot;
        Transform _riderRoot;
        CarVisual _machineVisual;
        Mesh _extensionMesh;
        Mesh _standMesh;
        Mesh _machineBlobMesh;
        Mesh _riderBlobMesh;
        readonly List<Mesh> _realOwnedMeshes = new List<Mesh>(16);
        Material _realSkyMat;
        GameObject _realProbeGo;
        ReflectionProbe _realProbe;
        GameObject _realVolumeGo;
        Volume _realVolume;
        VolumeProfile _realVolumeProfile;
        ParticleSystem _upgradeSparks;

        // Stage lights (key either reuses WorldLook sun or is owned locally)
        Light _keyLight;
        bool _keyLightOwned;
        Light _rimLight;
        Light _fillLight;

        // ---- bounds, tight 14-point turntable-local surface hull & framing -------------
        Bounds _machineLocalBounds = new Bounds(new Vector3(0f, 0.75f, 0f), new Vector3(1.8f, 1.5f, 3.8f));
        float _machineSpinRadius = 2.05f;
        readonly Vector3[] _machineLocalHullPoints = new Vector3[HullDirCount];
        readonly float[] _hullMaxDot = new float[HullDirCount];
        bool _hasMachineHull;
        float _machineFloorContactRadius = 1.6f;
        float _planeMainWheelX = 0.85f;
        float _planeMainWheelZ = 0.65f;
        Vector3 _riderLocalPos = new Vector3(-2.10f, 0f, 0.65f);
        float _framedAspect = -1f;
        float _framedSafeBottom = -1f;
        Matrix4x4 _cameraProjection = Matrix4x4.identity;
        bool _hasProjection;
        readonly Vector3[] _riderFitPoints = new Vector3[8];

        // ---- turntable rotation & inertia ----------------------------------------------
        float _turntableYaw = DefaultMachineYawDeg;
        float _turntableVel;
        float _idleTurnTimer;
        float _autoTurnSpeed;
        bool _turnedThisFrame;

        // ---- upgrade pop-in bounce (preallocated, zero per-frame GC) -------------------
        readonly Transform[] _bounceTargets = new Transform[MaxBounceTargets];
        readonly Vector3[] _bounceBaseScales = new Vector3[MaxBounceTargets];
        int _bounceCount;
        bool _bounceActive;
        bool _bounceIsRootFallback;
        float _bounceTimer;

        // ---- standing rider pose & gesture state ---------------------------------------
        enum RiderGesture
        {
            None = 0,
            Wave = 1,
            FistPump = 2
        }

        struct LimbChain
        {
            public Transform Upper;
            public Transform Lower;
            public Transform End;
            public Vector3 UpperAxis;
            public Vector3 LowerAxis;
            public float UpperLen;
            public float LowerLen;
            public bool Valid;
        }

        struct RiderRigCache
        {
            public RiderRig Rig;
            public Transform Hips;
            public Transform Spine;
            public Transform Chest;
            public Transform Neck;
            public Transform Head;
            public Transform ClavL;
            public Transform ClavR;
            public LimbChain ArmL;
            public LimbChain ArmR;
            public LimbChain LegL;
            public LimbChain LegR;
            public Vector3 HipsBindLocal;
            public Vector3 FootLBindLocal;
            public Vector3 FootRBindLocal;
        }

        RiderRigCache _rider;
        float _animTime;
        float _lookAtMachineTimer;
        float _gazeCycleTimer;
        bool _gazeAtCamera = true;
        float _curHeadYaw;
        float _curHeadPitch;
        float _curHeadRoll;
        float _curChestYaw;
        float _curChestPitch;
        float _curChestRoll;

        RiderGesture _gesture;
        float _gestureTimer;
        float _waveBlend;
        float _fistBlend;

        // ---- saved camera state (restored in Hide) -------------------------------------
        Camera _boundCamera;
        CameraFollow _boundFollow;
        bool _cameraBound;
        bool _savedFollowEnabled;
        float _savedCameraFov = 62f;
        CameraClearFlags _savedClearFlags = CameraClearFlags.SolidColor;
        Color _savedBgColor = Color.black;
        Vector3 _savedCamPos;
        Quaternion _savedCamRot = Quaternion.identity;

        // ---- saved environment & lighting state (restored in Hide) ---------------------
        struct SavedLightState
        {
            public Light Light;
            public bool Enabled;
            public Quaternion Rotation;
            public Color Color;
            public float Intensity;
            public LightShadows Shadows;
            public float ShadowStrength;
            public float ShadowBias;
            public float ShadowNormalBias;
            public bool UseColorTemp;
        }

        bool _envCaptured;
        SavedLightState _savedSun;
        readonly List<SavedLightState> _savedExtraDirLights = new List<SavedLightState>(2);
        Light _savedRenderSun;
        bool _savedFog;
        FogMode _savedFogMode;
        Color _savedFogColor;
        float _savedFogStart;
        float _savedFogEnd;
        AmbientMode _savedAmbientMode;
        Color _savedAmbientSky;
        Color _savedAmbientEquator;
        Color _savedAmbientGround;
        Material _savedSkybox;
        DefaultReflectionMode _savedReflMode;
        float _savedWet;
        float _savedPuddle;
        float _savedRain;
        float _savedSnow;
        Color _savedSkyTop;
        Color _savedSkyHorizon;
        float _savedRealSkyYaw;
        Vector4 _savedRealSkyGrade;
        Texture _savedRealSkyTex;
        WeatherFX _suppressedWeatherFx;
        bool _savedWeatherFxActive;
        AmbientWorldFX _suppressedAmbientFx;
        bool _savedAmbientFxActive;

        void OnDisable()
        {
            Hide();
        }

        void OnDestroy()
        {
            Hide();
        }

        // ================================================================================
        //  PUBLIC API
        // ================================================================================

        /// <summary>
        /// Displays the stage behind the menu or garage. Calling again while visible only
        /// rebuilds the pieces that actually changed (scene, vehicle, paint, rider,
        /// upgrades or look tier).
        /// </summary>
        public void Show(Scene scene, VehicleType vehicle, MachineId machine, int paintIndex, string riderId,
                         int engine, int tyres, int springs, int body)
        {
            paintIndex = Livery.Paint(machine, paintIndex);
            RealLook.BeginMenu();

            string normRider = RiderCatalog.NormalizeId(riderId);
            int eng = Mathf.Clamp(engine, 0, 3);
            int tyr = Mathf.Clamp(tyres, 0, 3);
            int spr = Mathf.Clamp(springs, 0, 3);
            int bod = Mathf.Clamp(body, 0, 3);
            LookTier tier = LookSettings.Current;
            bool realActive = RealLook.Active;

            bool wasVisible = IsVisible && _hasState && _stageRoot != null;
            bool tierChanged = !wasVisible || tier != _builtTier || realActive != _builtReal;
            bool sceneChanged = !wasVisible || scene != _scene || tierChanged;
            bool vehicleChanged = !wasVisible || vehicle != _vehicle || tierChanged;
            bool machineNeedsRebuild = Refit || vehicleChanged || machine != _machine;
            Refit = false;
            bool paintChanged = !wasVisible || paintIndex != _paintIndex;
            bool upgradesChanged = !wasVisible || eng != _engine || tyr != _tyres || spr != _springs || bod != _body;
            bool riderChanged = !wasVisible || tierChanged || !string.Equals(normRider, _riderId, StringComparison.Ordinal);

            if (!wasVisible)
            {
                EnsureStageRoot();
                CaptureEnvironment();
                _animTime = 0f;
                _gazeCycleTimer = 2.8f;
                _gazeAtCamera = true;
                _lookAtMachineTimer = 0f;
                _gesture = RiderGesture.None;
                _gestureTimer = 0f;
                _waveBlend = 0f;
                _fistBlend = 0f;
                _curHeadYaw = 0f;
                _curHeadPitch = 0f;
                _curHeadRoll = 0f;
                _curChestYaw = 0f;
                _curChestPitch = 0f;
                _curChestRoll = 0f;
            }

            _scene = scene;
            _vehicle = vehicle;
            _paintIndex = paintIndex;
            _machine = machine;
            _riderId = normRider;
            _engine = eng;
            _tyres = tyr;
            _springs = spr;
            _body = bod;
            _builtTier = tier;
            _builtReal = realActive;
            _hasState = true;

            if (sceneChanged)
            {
                SuppressWorldWeatherFX();
                ApplyStageAtmosphereAndLights(scene, tier);
                RebuildScenery(scene, tier);
            }

            if (tierChanged)
                RebuildSparkEmitter(tier);

            bool boundsChanged = false;
            if (machineNeedsRebuild)
            {
                FinishBounceImmediately();
                RebuildMachine(vehicle, paintIndex, machine, eng, tyr, spr, bod, tier);
                ResetTurntablePose();
                boundsChanged = true;
            }
            else
            {
                if (paintChanged && _machineVisual != null)
                    _machineVisual.SetBodyColor(Palette.BodyColor(paintIndex));

                if (upgradesChanged && _machineVisual != null)
                {
                    FinishBounceImmediately();
                    ApplyUpgradesCleanly(eng, tyr, spr, bod);
                    GroundAndMeasureMachine(vehicle);
                    boundsChanged = true;
                }

                if (sceneChanged)
                {
                    ResetTurntablePose();
                    _riderLocalPos = ComputeRiderStagePosition(scene, vehicle, _machineSpinRadius);
                }
            }

            if (riderChanged)
            {
                bool triggerWave = wasVisible && !tierChanged;
                RebuildRider(normRider, tier, triggerWave);
            }
            else if ((boundsChanged || sceneChanged) && _riderRoot != null)
            {
                _riderRoot.localPosition = _riderLocalPos;
                _riderRoot.localRotation = Quaternion.Euler(0f, RiderFacingYawDeg, 0f);
            }

            if (sceneChanged && _builtReal)
                RenderRealStageReflectionProbe(scene, tier);

            IsVisible = true;

            if (sceneChanged || boundsChanged || riderChanged || !_hasProjection)
            {
                float aspect = ResolveCameraAspect(_boundCamera);
                ComputeFraming(aspect);
                if (_cameraBound)
                    ApplyCameraPoseToBound();
            }
        }

        /// <summary>
        /// Mounts the newly bought upgrade step and plays a short scale bounce on the new part(s),
        /// a small golden spark burst, and a happy fist pump from the standing rider.
        /// </summary>
        public void PreviewUpgrade(UpgradeKind kind, int step)
        {
            if (!IsVisible || _machineVisual == null) return;

            int clamped = Mathf.Clamp(step, 0, 3);
            bool levelChanged = false;
            switch (kind)
            {
                case UpgradeKind.Engine:
                    levelChanged = _engine != clamped;
                    _engine = clamped;
                    break;
                case UpgradeKind.Tyres:
                    levelChanged = _tyres != clamped;
                    _tyres = clamped;
                    break;
                case UpgradeKind.Springs:
                    levelChanged = _springs != clamped;
                    _springs = clamped;
                    break;
                case UpgradeKind.Body:
                    levelChanged = _body != clamped;
                    _body = clamped;
                    break;
            }

            FinishBounceImmediately();

            if (levelChanged)
            {
                ApplyUpgradesCleanly(_engine, _tyres, _springs, _body);
                GroundAndMeasureMachine(_vehicle);
                if (_riderRoot != null)
                    _riderRoot.localPosition = _riderLocalPos;
                ComputeFraming(ResolveCameraAspect(_boundCamera));
                if (_cameraBound)
                    ApplyCameraPoseToBound();
            }

            _bounceCount = 0;
            _bounceIsRootFallback = false;
            if (clamped > 0)
                CollectUpgradeBounceTargets(_machineVisual.transform, kind, clamped);

            Vector3 sparkPos;
            if (_bounceCount > 0)
            {
                sparkPos = ComputeBounceTargetsWorldCenter();
            }
            else
            {
                // Classic look or missing _up.bytes fallback: gentle pulse on the machine root.
                _bounceTargets[0] = _machineVisual.Root != null ? _machineVisual.Root : _machineVisual.transform;
                _bounceBaseScales[0] = _bounceTargets[0].localScale;
                _bounceCount = 1;
                _bounceIsRootFallback = true;
                sparkPos = EstimateFallbackSparkWorldPos(kind);
            }

            _bounceTimer = 0f;
            _bounceActive = true;
            if (!_bounceIsRootFallback)
            {
                for (int i = 0; i < _bounceCount; i++)
                {
                    if (_bounceTargets[i] != null)
                        _bounceTargets[i].localScale = _bounceBaseScales[i] * 0.15f;
                }
            }

            EmitUpgradeSparks(sparkPos);

            // Trigger happy fist celebration on the standing rider.
            _gesture = RiderGesture.FistPump;
            _gestureTimer = 0f;
        }

        /// <summary>
        /// Rotates the machine turntable by <paramref name="degrees"/> from a UI drag, imparts
        /// smooth inertia, makes the rider look at the machine, and resets the 4 s idle timer.
        /// </summary>
        public void Turn(float degrees)
        {
            if (!IsVisible) return;
            if (float.IsNaN(degrees) || float.IsInfinity(degrees)) return;

            _turntableYaw = Mathf.Repeat(_turntableYaw + degrees, 360f);
            float udt = Mathf.Clamp(Time.unscaledDeltaTime, 0.005f, 0.05f);
            float instVel = Mathf.Clamp(degrees / udt, -MaxInertiaVel, MaxInertiaVel);
            _turntableVel = Mathf.Lerp(_turntableVel, instVel, 0.55f);

            _idleTurnTimer = 0f;
            _autoTurnSpeed = 0f;
            _turnedThisFrame = true;
            _lookAtMachineTimer = 1.85f;

            if (_turntableRoot != null)
                _turntableRoot.localRotation = Quaternion.Euler(0f, _turntableYaw, 0f);
        }

        /// <summary>
        /// Moves <paramref name="camera"/> onto the stage with lens-shifted framing, disables
        /// <see cref="CameraFollow"/> while open, and restores everything cleanly in <see cref="Hide"/>.
        /// </summary>
        public void ApplyToCamera(Camera camera, CameraFollow follow = null)
        {
            RestoreBoundCamera();
            if (!IsVisible) return;

            Camera cam = camera != null ? camera : Camera.main;
            if (cam == null) return;

            CameraFollow cf = follow != null ? follow : cam.GetComponent<CameraFollow>();
            _boundCamera = cam;
            _boundFollow = cf;
            _savedCameraFov = cam.fieldOfView;
            _savedClearFlags = cam.clearFlags;
            _savedBgColor = cam.backgroundColor;
            _savedCamPos = cam.transform.position;
            _savedCamRot = cam.transform.rotation;
            _savedFollowEnabled = cf != null && cf.enabled;

            if (cf != null) cf.enabled = false;
            _cameraBound = true;

            // If LookTier changed or WorldLook.Apply ran while the stage was open, re-sync stage lighting.
            if (_hasState)
            {
                RealLook.BeginMenu();
                if (LookSettings.Current != _builtTier || RealLook.Active != _builtReal)
                {
                    Show(_scene, _vehicle, _machine, _paintIndex, _riderId, _engine, _tyres, _springs, _body);
                    return;
                }
                bool envDrifted = _builtReal && _scene == Scene.Menu
                    ? (RenderSettings.skybox != _realSkyMat)
                    : (RenderSettings.fog || RenderSettings.skybox != null);
                if (envDrifted)
                {
                    ApplyStageAtmosphereAndLights(_scene, _builtTier);
                    if (_builtReal)
                        RenderRealStageReflectionProbe(_scene, _builtTier);
                }
            }

            ComputeFraming(ResolveCameraAspect(cam));
            ApplyCameraPoseToBound();
        }

        /// <summary>
        /// Cleanly tears down the open stage, executes <paramref name="applyWorldLook"/> on the
        /// restored camera/environment, re-syncs <see cref="RealLook.BeginMenu"/>, and reopens the
        /// stage in the newly chosen look tier (both Classic -&gt; Balanced/Best and back).
        /// </summary>
        public void RebuildForLookChange(Camera camera, CameraFollow follow, Action applyWorldLook)
        {
            if (!IsVisible || !_hasState)
            {
                if (applyWorldLook != null) applyWorldLook();
                return;
            }

            Scene savedScene = _scene;
            VehicleType savedVehicle = _vehicle;
            MachineId savedMachine = _machine;
            int savedPaint = _paintIndex;
            string savedRider = _riderId;
            int savedEng = _engine;
            int savedTyr = _tyres;
            int savedSpr = _springs;
            int savedBod = _body;
            float savedYaw = _turntableYaw;

            Hide();
            if (applyWorldLook != null) applyWorldLook();
            RealLook.BeginMenu();

            Show(savedScene, savedVehicle, savedMachine, savedPaint, savedRider, savedEng, savedTyr, savedSpr, savedBod);
            _turntableYaw = savedYaw;
            if (_turntableRoot != null)
                _turntableRoot.localRotation = Quaternion.Euler(0f, _turntableYaw, 0f);
            ApplyToCamera(camera, follow);
        }

        /// <summary>
        /// Tears down the stage, destroys owned meshes and objects, and restores the camera,
        /// sun, fog, ambient, skybox, shader globals, and weather/ambient FX.
        /// </summary>
        public void Hide()
        {
            IsVisible = false;
            _hasState = false;
            _builtReal = false;
            _hasProjection = false;
            _hasMachineHull = false;
            _framedAspect = -1f;

            FinishBounceImmediately();
            _bounceCount = 0;
            for (int i = 0; i < _bounceTargets.Length; i++)
                _bounceTargets[i] = null;

            DestroyRealStageExtras();
            RestoreBoundCamera();
            RestoreEnvironment();

            _machineVisual = null;
            _rider = default(RiderRigCache);
            _sceneryRoot = null;
            _lightsRoot = null;
            _turntableRoot = null;
            _machineHolder = null;
            _standRoot = null;
            _machineBlobRoot = null;
            _riderRoot = null;
            _upgradeSparks = null;
            _keyLight = null;
            _keyLightOwned = false;
            _rimLight = null;
            _fillLight = null;

            if (_stageRoot != null)
            {
                DetachAndDestroy(_stageRoot);
                _stageRoot = null;
            }

            DestroyOwnedMesh(ref _extensionMesh);
            DestroyOwnedMesh(ref _standMesh);
            DestroyOwnedMesh(ref _machineBlobMesh);
            DestroyOwnedMesh(ref _riderBlobMesh);
            DestroyRealOwnedMeshes();
        }

        void DestroyRealOwnedMeshes()
        {
            for (int i = 0; i < _realOwnedMeshes.Count; i++)
            {
                if (_realOwnedMeshes[i] != null)
                    Build.SafeDestroy(_realOwnedMeshes[i]);
            }
            _realOwnedMeshes.Clear();
        }

        void DestroyRealStageExtras()
        {
            if (_realVolumeGo != null)
            {
                Build.SafeDestroy(_realVolumeGo);
                _realVolumeGo = null;
                _realVolume = null;
            }
            if (_realVolumeProfile != null)
            {
                if (_realVolumeProfile.components != null)
                {
                    for (int i = 0; i < _realVolumeProfile.components.Count; i++)
                    {
                        if (_realVolumeProfile.components[i] != null)
                            Build.SafeDestroy(_realVolumeProfile.components[i]);
                    }
                    _realVolumeProfile.components.Clear();
                }
                Build.SafeDestroy(_realVolumeProfile);
                _realVolumeProfile = null;
            }
            if (_realProbeGo != null)
            {
                Build.SafeDestroy(_realProbeGo);
                _realProbeGo = null;
                _realProbe = null;
            }
            if (_realSkyMat != null)
            {
                Build.SafeDestroy(_realSkyMat);
                _realSkyMat = null;
            }
        }

        static void DestroyOwnedMesh(ref Mesh mesh)
        {
            if (mesh != null)
            {
                Build.SafeDestroy(mesh);
                mesh = null;
            }
        }

        // ================================================================================
        //  STAGE ROOT & SCENERY (SET_PADDOCK / SET_GARAGE + SINGLE-MESH VERTEX EXTENSIONS)
        // ================================================================================

        void EnsureStageRoot()
        {
            if (_stageRoot != null) return;

            _stageRoot = new GameObject("GarageStage");
            _stageRoot.transform.SetParent(transform, false);
            _stageRoot.transform.position = StageOrigin;
            _stageRoot.transform.rotation = Quaternion.identity;

            _turntableRoot = Build.Empty("Turntable", _stageRoot.transform, Vector3.zero).transform;
            _turntableRoot.localRotation = Quaternion.Euler(0f, _turntableYaw, 0f);
        }

        void RebuildScenery(Scene scene, LookTier tier)
        {
            if (_sceneryRoot != null)
            {
                DetachAndDestroy(_sceneryRoot);
                _sceneryRoot = null;
            }
            DestroyOwnedMesh(ref _extensionMesh);
            DestroyRealOwnedMeshes();

            _sceneryRoot = Build.Empty("Scenery", _stageRoot.transform, Vector3.zero);
            Transform root = _sceneryRoot.transform;

            if (_builtReal)
            {
                if (scene == Scene.Garage)
                    RealStage.BuildGarage(root, tier, _realOwnedMeshes);
                else
                    RealStage.BuildPaddock(root, tier, _realOwnedMeshes);
                return;
            }

            string setName = scene == Scene.Menu ? "Set_paddock" : "Set_garage";
            bool hi = tier >= LookTier.Best;
            CraftedAsset setAsset = LoadSetAsset(setName, hi);
            MachineInstance built = null;
            Bounds setBounds = new Bounds(new Vector3(0f, 2f, 2f), new Vector3(11f, 4f, 6f));

            if (setAsset != null)
            {
                var craftedHost = Build.Empty(setName, root, Vector3.zero);
                built = MachineKit.Build(setAsset, craftedHost.transform, Color.white, hi);
                if (built != null)
                {
                    ConfigureRenderersForTier(craftedHost, tier, isScenery: true);
                    setBounds = ComputeGenericBoundsInSpace(craftedHost.transform, root);
                }
                else
                {
                    DetachAndDestroy(craftedHost);
                }
            }

            if (scene == Scene.Garage)
                BuildGarageRoomExtension(root, built, setBounds, tier);
            else
                BuildPaddockHorizonApron(root, setBounds, tier);
        }

        static CraftedAsset LoadSetAsset(string setName, bool hi)
        {
            CraftedAsset asset = CraftedAsset.Load(setName + (hi ? "_hi" : "_lo"));
            if (asset == null)
                asset = CraftedAsset.Load(setName + (hi ? "_lo" : "_hi"));
            return asset;
        }

        /// <summary>
        /// Extends <c>Set_garage</c> seamlessly in every direction as a single vertex-coloured
        /// crafted mesh sharing <see cref="MatFactory.Crafted"/> (0 extra SetPass calls on Light)
        /// so no box edge, floor cutoff, or empty void above the top beam ever appears between
        /// 4:3 and 21:9.
        /// </summary>
        void BuildGarageRoomExtension(Transform root, MachineInstance built, Bounds setBounds, LookTier tier)
        {
            float wallMinX, wallMaxX, wallMaxY, wallMaxZ, sideFrontZ;
            ComputeSetWallBounds(built, setBounds,
                out wallMinX, out wallMaxX, out wallMaxY, out wallMaxZ, out sideFrontZ);

            float wallH = Mathf.Clamp(wallMaxY, 3.3f, 5.2f);
            float backZ = Mathf.Clamp(wallMaxZ, 2.8f, 7.5f);
            float frontSideZ = Mathf.Clamp(sideFrontZ, -5.5f, 1.5f);
            float leftX = Mathf.Min(wallMinX, -4.5f);
            float rightX = Mathf.Max(wallMaxX, 4.5f);

            var mb = new CraftedMeshBuilder(512);

            // 1. Continuous floor to the horizon (1.4 cm under y = 0 to avoid coplanar overlap with Set_garage).
            mb.AddBox(new Vector3(0f, -0.114f, -4f), new Vector3(120f, 0.20f, 120f),
                Vector3.zero, GarageFloorColor, 0.20f, 0f, 1f);

            // 2. Wide back-wall extension behind Set_garage (runs seamlessly off-screen left, right and up).
            float backExtZ = backZ + 0.14f;
            const float backTotalH = 28f;
            mb.AddBox(new Vector3(0f, backTotalH * 0.5f - 0.1f, backExtZ),
                new Vector3(120f, backTotalH, 0.16f), Vector3.zero, GarageWallColor, 0.08f, 0f, 1f);

            // Matching dado stripe on left & right wings outside Set_garage's back wall.
            float dadoH = Mathf.Clamp(wallH * 0.34f, 1.15f, 1.48f);
            const float wingW = 54f;
            mb.AddBox(new Vector3(leftX - wingW * 0.5f + 0.12f, dadoH * 0.5f, backExtZ - 0.08f),
                new Vector3(wingW, dadoH, 0.08f), Vector3.zero, GarageDadoColor, 0.14f, 0f, 1f);
            mb.AddBox(new Vector3(rightX + wingW * 0.5f - 0.12f, dadoH * 0.5f, backExtZ - 0.08f),
                new Vector3(wingW, dadoH, 0.08f), Vector3.zero, GarageDadoColor, 0.14f, 0f, 1f);

            // Horizontal timber cornice beam running across the top of the back wall.
            mb.AddBox(new Vector3(0f, wallH - 0.05f, backExtZ - 0.08f),
                new Vector3(120f, 0.20f, 0.20f), Vector3.zero, GarageTimberColor, 0.16f, 0f, 1f);

            // 3. Low-contrast ceiling soffit & subtle rafters above wallH (always well above 4:3 camera Y).
            float ceilY = wallH + 0.18f;
            mb.AddBox(new Vector3(0f, ceilY + 0.10f, -12f),
                new Vector3(120f, 0.20f, 56f), Vector3.zero, GarageCeilingColor, 0.06f, 0f, 1f);

            for (int b = 0; b < 5; b++)
            {
                float bz = backZ - 2.6f - b * 3.6f;
                mb.AddBox(new Vector3(0f, ceilY - 0.03f, bz),
                    new Vector3(120f, 0.14f, 0.18f), Vector3.zero, GarageTimberColor, 0.16f, 0f, 1f);
            }

            // 4. Seamless forward extensions of Set_garage's side walls so no vertical wall edge floats.
            const float sideExtLen = 34f;
            float sideExtCenterZ = frontSideZ - sideExtLen * 0.5f + 0.10f;
            AddGarageSideWall(mb, leftX - 0.08f, sideExtCenterZ, sideExtLen, wallH, dadoH);
            AddGarageSideWall(mb, rightX + 0.08f, sideExtCenterZ, sideExtLen, wallH, dadoH);

            _extensionMesh = mb.Build("GarageRoomExtensionMesh", keepReadable: false);
            var extGo = Build.MeshObject("GarageRoomExtension", root, _extensionMesh, MatFactory.Crafted(Color.white), false);
            ConfigureRenderersForTier(extGo, tier, isScenery: true);
        }

        static void AddGarageSideWall(CraftedMeshBuilder mb, float x, float centerZ,
                                      float length, float wallH, float dadoH)
        {
            float innerOffset = x < 0f ? 0.07f : -0.07f;
            mb.AddBox(new Vector3(x, wallH * 0.5f + 0.08f, centerZ),
                new Vector3(0.16f, wallH + 0.24f, length), Vector3.zero, GarageWallColor, 0.08f, 0f, 1f);
            mb.AddBox(new Vector3(x + innerOffset, dadoH * 0.5f, centerZ),
                new Vector3(0.05f, dadoH, length), Vector3.zero, GarageDadoColor, 0.14f, 0f, 1f);
            mb.AddBox(new Vector3(x + innerOffset, wallH - 0.05f, centerZ),
                new Vector3(0.14f, 0.18f, length), Vector3.zero, GarageTimberColor, 0.16f, 0f, 1f);
        }

        static void ComputeSetWallBounds(MachineInstance built, Bounds fallbackBounds,
                                         out float minX, out float maxX, out float maxY,
                                         out float maxZ, out float sideFrontZ)
        {
            minX = float.MaxValue;
            maxX = float.MinValue;
            maxY = float.MinValue;
            maxZ = float.MinValue;
            bool found = false;

            if (built != null && built.Asset != null && built.Asset.Sections != null)
            {
                CraftedSection[] secs = built.Asset.Sections;
                for (int s = 0; s < secs.Length; s++)
                {
                    CraftedSection sec = secs[s];
                    if (sec == null || sec.Positions == null) continue;
                    Vector3[] pts = sec.Positions;
                    for (int i = 0; i < pts.Length; i++)
                    {
                        Vector3 p = pts[i];
                        if (p.y <= 0.50f) continue; // skip floor slab so overhanging floor doesn't widen wall bounds
                        if (p.x < minX) minX = p.x;
                        if (p.x > maxX) maxX = p.x;
                        if (p.y > maxY) maxY = p.y;
                        if (p.z > maxZ) maxZ = p.z;
                        found = true;
                    }
                }
            }

            if (!found)
            {
                minX = fallbackBounds.min.x;
                maxX = fallbackBounds.max.x;
                maxY = fallbackBounds.max.y;
                maxZ = fallbackBounds.max.z;
                sideFrontZ = fallbackBounds.min.z;
                return;
            }

            // Locate the frontmost Z of the left/right side walls (ignoring props in the middle).
            sideFrontZ = float.MaxValue;
            bool foundSide = false;
            CraftedSection[] sections = built.Asset.Sections;
            for (int s = 0; s < sections.Length; s++)
            {
                CraftedSection sec = sections[s];
                if (sec == null || sec.Positions == null) continue;
                Vector3[] pts = sec.Positions;
                for (int i = 0; i < pts.Length; i++)
                {
                    Vector3 p = pts[i];
                    if (p.y <= 0.50f) continue;
                    if (p.x <= minX + 0.45f || p.x >= maxX - 0.45f)
                    {
                        if (p.z < sideFrontZ)
                        {
                            sideFrontZ = p.z;
                            foundSide = true;
                        }
                    }
                }
            }

            if (!foundSide)
                sideFrontZ = fallbackBounds.min.z;
        }

        /// <summary>
        /// Extends the outer paddock grass apron to the horizon beneath <c>Set_paddock</c>
        /// using the shared <see cref="MatFactory.Crafted"/> material (0 extra SetPass calls).
        /// </summary>
        void BuildPaddockHorizonApron(Transform root, Bounds setBounds, LookTier tier)
        {
            float floorY = Mathf.Min(0f, setBounds.min.y) - 0.12f;
            var mb = new CraftedMeshBuilder(160);
            mb.AddCylinder(new Vector3(0f, floorY, 6f), 65f, 0.20f, Vector3.zero, 24, MenuMeadowColor, 0.08f, 0f, 1f);
            _extensionMesh = mb.Build("PaddockHorizonApronMesh", keepReadable: false);
            var apron = Build.MeshObject("PaddockHorizonApron", root, _extensionMesh, MatFactory.Crafted(Color.white), false);
            ConfigureRenderersForTier(apron, tier, isScenery: true);
        }

        static void ConfigureRenderersForTier(GameObject go, LookTier tier, bool isScenery = false)
        {
            if (go == null) return;
            bool isLight = tier == LookTier.Classic;
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;
                if (isLight)
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.receiveShadows = false;
                    r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    r.lightProbeUsage = LightProbeUsage.Off;
                }
                else if (isScenery)
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.receiveShadows = true;
                }
            }
        }

        static void DetachAndDestroy(GameObject go)
        {
            if (go == null) return;
            // Unity forbids reparenting while GameRoot is being disabled on exit.
            if (go.activeInHierarchy) go.transform.SetParent(null, false);
            go.SetActive(false);
            Build.SafeDestroy(go);
        }

        // ================================================================================
        //  STAGE LIGHTING, WEATHER SUPPRESSION & RESTORATION
        // ================================================================================

        void CaptureEnvironment()
        {
            if (_envCaptured) return;
            _envCaptured = true;

            _savedRenderSun = RenderSettings.sun;
            _savedSun = default(SavedLightState);
            _savedExtraDirLights.Clear();

            Light primarySun = RenderSettings.sun != null && RenderSettings.sun.type == LightType.Directional
                ? RenderSettings.sun
                : null;

            var allLights = FindObjectsByType<Light>(FindObjectsInactive.Exclude);
            for (int i = 0; i < allLights.Length; i++)
            {
                Light l = allLights[i];
                if (l == null || l.type != LightType.Directional) continue;
                if (primarySun == null)
                {
                    primarySun = l;
                }
                else if (l != primarySun)
                {
                    _savedExtraDirLights.Add(SnapshotLight(l));
                    l.enabled = false;
                }
            }

            if (primarySun != null)
                _savedSun = SnapshotLight(primarySun);

            _savedFog = RenderSettings.fog;
            _savedFogMode = RenderSettings.fogMode;
            _savedFogColor = RenderSettings.fogColor;
            _savedFogStart = RenderSettings.fogStartDistance;
            _savedFogEnd = RenderSettings.fogEndDistance;
            _savedAmbientMode = RenderSettings.ambientMode;
            _savedAmbientSky = RenderSettings.ambientSkyColor;
            _savedAmbientEquator = RenderSettings.ambientEquatorColor;
            _savedAmbientGround = RenderSettings.ambientGroundColor;
            _savedSkybox = RenderSettings.skybox;
            _savedReflMode = RenderSettings.defaultReflectionMode;

            _savedWet = Shader.GetGlobalFloat(PropWet);
            _savedPuddle = Shader.GetGlobalFloat(PropPuddle);
            _savedRain = Shader.GetGlobalFloat(PropRain);
            _savedSnow = Shader.GetGlobalFloat(PropSnowCover);
            _savedSkyTop = Shader.GetGlobalColor(PropGlobalSkyTop);
            _savedSkyHorizon = Shader.GetGlobalColor(PropGlobalSkyHorizon);
            _savedRealSkyYaw = Shader.GetGlobalFloat(PropRealSkyYaw);
            _savedRealSkyGrade = Shader.GetGlobalVector(PropRealSkyGrade);
            _savedRealSkyTex = Shader.GetGlobalTexture(PropRealSky);

            // Prevent active race weather or ambient particles from raining into the stage.
            _suppressedWeatherFx = null;
            _savedWeatherFxActive = false;
            _suppressedAmbientFx = null;
            _savedAmbientFxActive = false;
            SuppressWorldWeatherFX();
        }

        void SuppressWorldWeatherFX()
        {
            if (_suppressedWeatherFx == null)
            {
                var weatherFxs = FindObjectsByType<WeatherFX>(FindObjectsInactive.Exclude);
                if (weatherFxs.Length > 0 && weatherFxs[0] != null)
                {
                    _suppressedWeatherFx = weatherFxs[0];
                    _savedWeatherFxActive = _suppressedWeatherFx.gameObject.activeSelf;
                }
            }
            if (_suppressedWeatherFx != null && _suppressedWeatherFx.gameObject.activeSelf)
                _suppressedWeatherFx.gameObject.SetActive(false);

            if (_suppressedAmbientFx == null)
            {
                var ambientFxs = FindObjectsByType<AmbientWorldFX>(FindObjectsInactive.Exclude);
                if (ambientFxs.Length > 0 && ambientFxs[0] != null)
                {
                    _suppressedAmbientFx = ambientFxs[0];
                    _savedAmbientFxActive = _suppressedAmbientFx.gameObject.activeSelf;
                }
            }
            if (_suppressedAmbientFx != null && _suppressedAmbientFx.gameObject.activeSelf)
                _suppressedAmbientFx.gameObject.SetActive(false);
        }

        void ApplyStageAtmosphereAndLights(Scene scene, LookTier tier)
        {
            if (_builtReal && tier != LookTier.Classic)
            {
                ApplyRealStageAtmosphereAndLights(scene, tier);
                return;
            }

            DestroyRealStageExtras();
            bool isMenu = scene == Scene.Menu;
            bool isLight = tier == LookTier.Classic;

            // Keep fog, skybox and track weather off while viewing the stage.
            RenderSettings.fog = false;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            if (isMenu)
            {
                RenderSettings.ambientSkyColor = new Color(0.56f, 0.76f, 0.98f);
                RenderSettings.ambientEquatorColor = new Color(0.74f, 0.78f, 0.84f);
                RenderSettings.ambientGroundColor = new Color(0.46f, 0.42f, 0.34f);
            }
            else
            {
                // Soft low-contrast indoor workshop ambient so the hero machine & rider pop.
                RenderSettings.ambientSkyColor = new Color(0.58f, 0.62f, 0.70f);
                RenderSettings.ambientEquatorColor = new Color(0.62f, 0.64f, 0.68f);
                RenderSettings.ambientGroundColor = new Color(0.44f, 0.45f, 0.48f);
            }

            Shader.SetGlobalFloat(PropWet, 0f);
            Shader.SetGlobalFloat(PropPuddle, 0f);
            Shader.SetGlobalFloat(PropRain, 0f);
            Shader.SetGlobalFloat(PropSnowCover, 0f);
            Color skyRef = isMenu ? MenuSkyColor : GarageSkyColor;
            Shader.SetGlobalColor(PropGlobalSkyTop, skyRef);
            Shader.SetGlobalColor(PropGlobalSkyHorizon, Palette.Lighter(skyRef, 0.25f));

            if (_lightsRoot != null)
            {
                DetachAndDestroy(_lightsRoot);
                _lightsRoot = null;
                if (_keyLightOwned)
                {
                    _keyLight = null;
                    _keyLightOwned = false;
                }
                _rimLight = null;
                _fillLight = null;
            }
            _lightsRoot = Build.Empty("Lights", _stageRoot.transform, Vector3.zero);
            Transform lRoot = _lightsRoot.transform;

            // Warm key light from front-left (-X, +Y, -Z); shadow map disabled on Light tier.
            if (_savedSun.Light != null)
            {
                _keyLight = _savedSun.Light;
                _keyLightOwned = false;
            }
            else
            {
                var keyGo = Build.Empty("StageKeyLight", lRoot, Vector3.zero);
                _keyLight = keyGo.AddComponent<Light>();
                _keyLight.type = LightType.Directional;
                _keyLightOwned = true;
            }

            _keyLight.enabled = true;
            _keyLight.transform.rotation = Quaternion.LookRotation(
                new Vector3(0.56f, -0.72f, 0.41f).normalized, Vector3.up);
            _keyLight.color = isMenu
                ? new Color(1.00f, 0.94f, 0.82f)
                : new Color(1.00f, 0.93f, 0.82f);
            _keyLight.intensity = isLight
                ? (isMenu ? 1.58f : 1.44f)
                : (isMenu ? 1.52f : 1.38f);
            _keyLight.shadows = GraphicsQuality.SunShadows;
            _keyLight.shadowStrength = isMenu ? 0.72f : 0.66f;
            _keyLight.shadowBias = 0.015f;
            _keyLight.shadowNormalBias = 0.10f;
            _keyLight.useColorTemperature = false;
            RenderSettings.sun = _keyLight;

            if (isLight)
                return;

            // Cool rim light from back-right (+X, +Y, +Z), strictly stage-local and focused on hero.
            var rimGo = Build.Empty("RimLight", lRoot, new Vector3(4.2f, 3.0f, 3.8f));
            rimGo.transform.LookAt(_stageRoot.transform.TransformPoint(new Vector3(-0.3f, 0.95f, -0.2f)));
            _rimLight = rimGo.AddComponent<Light>();
            _rimLight.type = LightType.Spot;
            _rimLight.color = isMenu
                ? new Color(0.58f, 0.80f, 1.00f)
                : new Color(0.54f, 0.76f, 1.00f);
            _rimLight.intensity = isMenu ? 50f : 56f;
            _rimLight.range = 17f;
            _rimLight.spotAngle = 76f;
            _rimLight.innerSpotAngle = 38f;
            _rimLight.shadows = LightShadows.None;

            // Subtle shadow-side fill on Balanced/Best so dark tyres and undersides stay readable.
            if (tier >= LookTier.Balanced)
            {
                var fillGo = Build.Empty("FillLight", lRoot, new Vector3(3.6f, 2.0f, -4.2f));
                _fillLight = fillGo.AddComponent<Light>();
                _fillLight.type = LightType.Point;
                _fillLight.color = isMenu
                    ? new Color(0.84f, 0.92f, 1.00f)
                    : new Color(0.80f, 0.88f, 0.98f);
                _fillLight.intensity = isMenu ? 10f : 11f;
                _fillLight.range = 14f;
                _fillLight.shadows = LightShadows.None;
            }
        }

        void ApplyRealStageAtmosphereAndLights(Scene scene, LookTier tier)
        {
            bool isMenu = scene == Scene.Menu;

            Shader.SetGlobalFloat(PropWet, 0f);
            Shader.SetGlobalFloat(PropPuddle, 0f);
            Shader.SetGlobalFloat(PropRain, 0f);
            Shader.SetGlobalFloat(PropSnowCover, 0f);

            if (_lightsRoot != null)
            {
                DetachAndDestroy(_lightsRoot);
                _lightsRoot = null;
                if (_keyLightOwned)
                {
                    _keyLight = null;
                    _keyLightOwned = false;
                }
                _rimLight = null;
                _fillLight = null;
            }
            _lightsRoot = Build.Empty("Lights", _stageRoot.transform, Vector3.zero);
            Transform lRoot = _lightsRoot.transform;

            if (_savedSun.Light != null)
            {
                _keyLight = _savedSun.Light;
                _keyLightOwned = false;
            }
            else
            {
                var keyGo = Build.Empty("StageKeyLight", lRoot, Vector3.zero);
                _keyLight = keyGo.AddComponent<Light>();
                _keyLight.type = LightType.Directional;
                _keyLightOwned = true;
            }
            _keyLight.enabled = true;
            _keyLight.useColorTemperature = false;
            _keyLight.shadows = GraphicsQuality.SunShadows;
            _keyLight.shadowBias = 0.012f;
            _keyLight.shadowNormalBias = 0.06f;
            RenderSettings.sun = _keyLight;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;

            if (isMenu)
            {
                // Early-summer club-race meadow paddock: RealSky_Clear photo sky, soft morning sun from front-left,
                // cool sky shadows, gentle horizon haze blending the rolling hills seamlessly into the sky.
                Quaternion sunRot = Quaternion.Euler(43.0f, 38.0f, 0f);
                Vector3 toSun = -(sunRot * Vector3.forward);
                _keyLight.transform.rotation = sunRot;
                _keyLight.color = new Color(1.00f, 0.95f, 0.84f);
                _keyLight.intensity = 2.05f;
                _keyLight.shadowStrength = 0.80f;

                Color skyTop = new Color(0.24f, 0.56f, 0.88f);
                Color skyHor = RealPaddockHorizon;
                Color skyBot = new Color(0.32f, 0.42f, 0.24f);

                RenderSettings.ambientSkyColor = new Color(0.48f, 0.65f, 0.88f) * 0.78f;
                RenderSettings.ambientEquatorColor = new Color(0.64f, 0.68f, 0.62f) * 0.78f;
                RenderSettings.ambientGroundColor = new Color(0.38f, 0.42f, 0.28f) * 0.78f;

                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogColor = skyHor;
                RenderSettings.fogStartDistance = 58f;
                RenderSettings.fogEndDistance = 245f;

                EnsureRealSkyMaterial();
                if (_realSkyMat != null)
                {
                    _realSkyMat.SetColor(PropTopColor, skyTop);
                    _realSkyMat.SetColor(PropHorizonColor, skyHor);
                    _realSkyMat.SetColor(PropBottomColor, skyBot);
                    _realSkyMat.SetFloat(PropHorizonSharpness, 3.6f);
                    _realSkyMat.SetVector(PropSunDirection, new Vector4(toSun.x, toSun.y, toSun.z, 0f));
                    _realSkyMat.SetColor(PropSunColor, new Color(1.00f, 0.96f, 0.88f));
                    _realSkyMat.SetFloat(PropSunSize, 0.048f);
                    _realSkyMat.SetColor(PropCloudColor, new Color(0.98f, 0.98f, 0.98f));
                    _realSkyMat.SetFloat(PropCloudCover, 0.26f);
                    _realSkyMat.SetFloat(PropCloudScale, 2.5f);
                    _realSkyMat.SetFloat(PropCloudSpeed, 0.016f);
                    _realSkyMat.SetFloat(PropOvercast, 0f);
                    _realSkyMat.SetFloat(PropLightningFlash, 0f);
                    _realSkyMat.SetFloat(PropBelowDetail, 0f);
                    _realSkyMat.SetColor(PropBelowAccentColor, skyBot);
                    _realSkyMat.SetFloat(PropPhotoSky, 1f);
                    RenderSettings.skybox = _realSkyMat;
                }

                if (RealLook.Sky != null)
                    Shader.SetGlobalTexture(PropRealSky, RealLook.Sky);
                float sunAzU = Mathf.Atan2(toSun.x, toSun.z) / (2f * Mathf.PI);
                Shader.SetGlobalFloat(PropRealSkyYaw, Mathf.Repeat(0.600f - sunAzU, 1f));
                Shader.SetGlobalVector(PropRealSkyGrade, new Vector4(0.08f, 0.50f, 10f / 90f, 0f));
                Shader.SetGlobalColor(PropGlobalSkyTop, new Color(skyTop.r, skyTop.g, skyTop.b, 1f));
                Shader.SetGlobalColor(PropGlobalSkyHorizon, new Color(skyHor.r, skyHor.g, skyHor.b, 1f));
            }
            else
            {
                // Old brick workshop in morning light: one soft directional key from the left steel window
                // side with soft shadows, warm floor/brick bounce, cool sky fill, NO hard white rim.
                _keyLight.transform.rotation = Quaternion.LookRotation(
                    new Vector3(0.72f, -0.54f, 0.43f).normalized, Vector3.up);
                _keyLight.color = new Color(1.00f, 0.91f, 0.76f);
                _keyLight.intensity = 1.82f;
                _keyLight.shadowStrength = 0.78f;

                RenderSettings.ambientSkyColor = new Color(0.46f, 0.56f, 0.72f);
                RenderSettings.ambientEquatorColor = new Color(0.56f, 0.50f, 0.43f);
                RenderSettings.ambientGroundColor = new Color(0.42f, 0.36f, 0.29f);
                RenderSettings.fog = false;
                RenderSettings.skybox = null;

                // Subtle cool-sky shadow-side fill so black rubber tyres still show sidewall & tread detail.
                var fillGo = Build.Empty("WindowCoolFill", lRoot, new Vector3(4.6f, 2.3f, -3.8f));
                _fillLight = fillGo.AddComponent<Light>();
                _fillLight.type = LightType.Point;
                _fillLight.color = new Color(0.76f, 0.86f, 1.00f);
                _fillLight.intensity = 6.2f;
                _fillLight.range = 16f;
                _fillLight.shadows = LightShadows.None;

                // Bind black sky inside the enclosed brick workshop so Crafted.shader's SampleRealEnv
                // switches to 100% live ReflectionProbe (clear reflections of brick walls, sunlit windows & lamps).
                Shader.SetGlobalTexture(PropRealSky, Texture2D.blackTexture);
                Shader.SetGlobalVector(PropRealSkyGrade, Vector4.zero);
                Shader.SetGlobalColor(PropGlobalSkyTop, new Color(0.54f, 0.50f, 0.44f, 1f));
                Shader.SetGlobalColor(PropGlobalSkyHorizon, new Color(0.46f, 0.40f, 0.34f, 1f));
            }

            ApplyRealStageVolume(isMenu, tier);
        }

        void EnsureRealSkyMaterial()
        {
            if (_realSkyMat != null) return;
            var template = Resources.Load<Material>("CRMats/CR_Sky");
            if (template != null)
            {
                _realSkyMat = new Material(template) { name = "CR_StageSky_Runtime" };
                return;
            }
            Shader sh = Shader.Find("CartoonRacer/GradientSky");
            if (sh != null)
                _realSkyMat = new Material(sh) { name = "CR_StageSky_Runtime" };
        }

        void ApplyRealStageVolume(bool isMenu, LookTier tier)
        {
            if (_realVolumeGo == null || _realVolume == null)
            {
                _realVolumeGo = new GameObject("CR_StageLookVolume");
                _realVolumeGo.transform.SetParent(_stageRoot.transform, false);
                _realVolume = _realVolumeGo.AddComponent<Volume>();
                _realVolume.isGlobal = true;
                _realVolume.weight = 1f;
                _realVolume.priority = 20f; // overrides WorldLook's priority 10 while stage is visible
                VolumeManager.instance.Unregister(_realVolume);
                VolumeManager.instance.Register(_realVolume);
            }

            if (_realVolumeProfile == null)
            {
                _realVolumeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
                _realVolumeProfile.name = "CR_StageLookProfile_Runtime";
            }

            _realVolume.sharedProfile = _realVolumeProfile;
            _realVolume.enabled = true;

            bool highQuality = tier == LookTier.Best;

            Tonemapping tm = GetOrAddVolumeComp<Tonemapping>(_realVolumeProfile);
            tm.active = true;
            tm.mode.overrideState = true;
            tm.mode.value = TonemappingMode.ACES;

            // Natural exposure so white overalls never burn out and black tyres still show tread.
            ColorAdjustments ca = GetOrAddVolumeComp<ColorAdjustments>(_realVolumeProfile);
            ca.active = true;
            ca.postExposure.overrideState = true;
            ca.postExposure.value = isMenu ? 0.06f : 0.08f;
            ca.contrast.overrideState = true;
            ca.contrast.value = isMenu ? 6f : 5f;
            ca.saturation.overrideState = true;
            ca.saturation.value = -2f;
            ca.colorFilter.overrideState = true;
            ca.colorFilter.value = Color.white;

            WhiteBalance wb = GetOrAddVolumeComp<WhiteBalance>(_realVolumeProfile);
            wb.active = true;
            wb.temperature.overrideState = true;
            wb.temperature.value = isMenu ? 1f : 2f;
            wb.tint.overrideState = true;
            wb.tint.value = 0f;

            // High threshold + minimal scatter -> zero bloom haze over overalls, paint or windows.
            Bloom bl = GetOrAddVolumeComp<Bloom>(_realVolumeProfile);
            bl.active = true;
            bl.threshold.overrideState = true;
            bl.threshold.value = 1.48f;
            bl.intensity.overrideState = true;
            bl.intensity.value = 0.09f;
            bl.scatter.overrideState = true;
            bl.scatter.value = 0.52f;
            bl.tint.overrideState = true;
            bl.tint.value = Color.white;
            bl.highQualityFiltering.overrideState = true;
            bl.highQualityFiltering.value = highQuality;
            bl.downscale.overrideState = true;
            bl.downscale.value = highQuality ? BloomDownscaleMode.Half : BloomDownscaleMode.Quarter;

            Vignette vig = GetOrAddVolumeComp<Vignette>(_realVolumeProfile);
            vig.active = true;
            vig.color.overrideState = true;
            vig.color.value = isMenu ? new Color(0.06f, 0.09f, 0.10f) : new Color(0.08f, 0.07f, 0.06f);
            vig.intensity.overrideState = true;
            vig.intensity.value = isMenu ? 0.10f : 0.12f;
            vig.smoothness.overrideState = true;
            vig.smoothness.value = 0.50f;
            vig.rounded.overrideState = true;
            vig.rounded.value = false;
        }

        static T GetOrAddVolumeComp<T>(VolumeProfile profile) where T : VolumeComponent
        {
            T comp;
            if (!profile.TryGet(out comp) || comp == null)
                comp = profile.Add<T>(true);
            return comp;
        }

        void RenderRealStageReflectionProbe(Scene scene, LookTier tier)
        {
            if (!QualitySettings.realtimeReflectionProbes || _stageRoot == null)
            {
                if (_realProbeGo != null)
                {
                    Build.SafeDestroy(_realProbeGo);
                    _realProbeGo = null;
                    _realProbe = null;
                }
                return;
            }

            if (_realProbeGo == null || _realProbe == null)
            {
                _realProbeGo = new GameObject("CR_StageReflectionProbe");
                _realProbeGo.transform.SetParent(_stageRoot.transform, false);
                _realProbe = _realProbeGo.AddComponent<ReflectionProbe>();
            }

            bool isMenu = scene == Scene.Menu;
            _realProbeGo.transform.localPosition = new Vector3(0f, isMenu ? 1.85f : 1.35f, 0f);
            _realProbe.mode = ReflectionProbeMode.Realtime;
            _realProbe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            _realProbe.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
            _realProbe.resolution = tier >= LookTier.Best ? 256 : 128;
            _realProbe.clearFlags = isMenu ? ReflectionProbeClearFlags.Skybox : ReflectionProbeClearFlags.SolidColor;
            _realProbe.backgroundColor = isMenu ? RealPaddockHorizon : new Color(0.32f, 0.28f, 0.24f);
            _realProbe.cullingMask = ~0;
            _realProbe.boxProjection = !isMenu;
            _realProbe.center = Vector3.zero;
            _realProbe.size = isMenu ? new Vector3(44f, 20f, 44f) : new Vector3(22f, 12f, 34f);
            _realProbe.nearClipPlane = 0.25f;
            _realProbe.farClipPlane = isMenu ? 220f : 42f;
            _realProbe.importance = 20; // overrides WorldLook's probe at the stage
            _realProbe.intensity = 1f;

            // Hide hero machine & standing rider during synchronous probe bake so the car reflects
            // the actual brick workshop / sunlit windows / meadow sky, never itself.
            bool turnWasActive = _turntableRoot != null && _turntableRoot.gameObject.activeSelf;
            bool riderWasActive = _riderRoot != null && _riderRoot.gameObject.activeSelf;
            if (turnWasActive) _turntableRoot.gameObject.SetActive(false);
            if (riderWasActive) _riderRoot.gameObject.SetActive(false);
            try
            {
                _realProbe.RenderProbe();
            }
            finally
            {
                if (turnWasActive && _turntableRoot != null) _turntableRoot.gameObject.SetActive(true);
                if (riderWasActive && _riderRoot != null) _riderRoot.gameObject.SetActive(true);
            }
        }

        void RestoreEnvironment()
        {
            if (!_envCaptured) return;
            _envCaptured = false;

            if (_savedSun.Light != null)
                RestoreLight(_savedSun);
            for (int i = 0; i < _savedExtraDirLights.Count; i++)
            {
                if (_savedExtraDirLights[i].Light != null)
                    RestoreLight(_savedExtraDirLights[i]);
            }
            _savedExtraDirLights.Clear();
            RenderSettings.sun = _savedRenderSun;
            _savedSun = default(SavedLightState);
            _savedRenderSun = null;

            RenderSettings.fog = _savedFog;
            RenderSettings.fogMode = _savedFogMode;
            RenderSettings.fogColor = _savedFogColor;
            RenderSettings.fogStartDistance = _savedFogStart;
            RenderSettings.fogEndDistance = _savedFogEnd;
            RenderSettings.ambientMode = _savedAmbientMode;
            RenderSettings.ambientSkyColor = _savedAmbientSky;
            RenderSettings.ambientEquatorColor = _savedAmbientEquator;
            RenderSettings.ambientGroundColor = _savedAmbientGround;
            RenderSettings.skybox = _savedSkybox;
            RenderSettings.defaultReflectionMode = _savedReflMode;

            Shader.SetGlobalFloat(PropWet, _savedWet);
            Shader.SetGlobalFloat(PropPuddle, _savedPuddle);
            Shader.SetGlobalFloat(PropRain, _savedRain);
            Shader.SetGlobalFloat(PropSnowCover, _savedSnow);
            Shader.SetGlobalColor(PropGlobalSkyTop, _savedSkyTop);
            Shader.SetGlobalColor(PropGlobalSkyHorizon, _savedSkyHorizon);
            Shader.SetGlobalFloat(PropRealSkyYaw, _savedRealSkyYaw);
            Shader.SetGlobalVector(PropRealSkyGrade, _savedRealSkyGrade);
            if (RealLook.Sky != null)
                Shader.SetGlobalTexture(PropRealSky, RealLook.Sky);
            else if (_savedRealSkyTex != null)
                Shader.SetGlobalTexture(PropRealSky, _savedRealSkyTex);
            _savedRealSkyTex = null;

            if (_suppressedWeatherFx != null)
            {
                _suppressedWeatherFx.gameObject.SetActive(_savedWeatherFxActive);
                _suppressedWeatherFx = null;
            }
            if (_suppressedAmbientFx != null)
            {
                _suppressedAmbientFx.gameObject.SetActive(_savedAmbientFxActive);
                _suppressedAmbientFx = null;
            }
        }

        static SavedLightState SnapshotLight(Light l)
        {
            return new SavedLightState
            {
                Light = l,
                Enabled = l.enabled,
                Rotation = l.transform.rotation,
                Color = l.color,
                Intensity = l.intensity,
                Shadows = l.shadows,
                ShadowStrength = l.shadowStrength,
                ShadowBias = l.shadowBias,
                ShadowNormalBias = l.shadowNormalBias,
                UseColorTemp = l.useColorTemperature
            };
        }

        static void RestoreLight(SavedLightState s)
        {
            if (s.Light == null) return;
            s.Light.enabled = s.Enabled;
            s.Light.transform.rotation = s.Rotation;
            s.Light.color = s.Color;
            s.Light.intensity = s.Intensity;
            // The level can have been changed in the settings meanwhile.
            s.Light.shadows = s.Shadows == LightShadows.None ? LightShadows.None : GraphicsQuality.SunShadows;
            s.Light.shadowStrength = s.ShadowStrength;
            s.Light.shadowBias = s.ShadowBias;
            s.Light.shadowNormalBias = s.ShadowNormalBias;
            s.Light.useColorTemperature = s.UseColorTemp;
        }

        // ================================================================================
        //  MACHINE, EXACT WHEEL/STAND GROUNDING, TRAILER & UPGRADES
        // ================================================================================

        void RebuildMachine(VehicleType vehicle, int paintIndex, MachineId machine,
                            int engine, int tyres, int springs, int body, LookTier tier)
        {
            if (_machineHolder != null)
            {
                DetachAndDestroy(_machineHolder);
                _machineHolder = null;
            }
            if (_standRoot != null)
            {
                DetachAndDestroy(_standRoot);
                _standRoot = null;
            }
            DestroyOwnedMesh(ref _standMesh);
            if (_machineBlobRoot != null)
            {
                DetachAndDestroy(_machineBlobRoot);
                _machineBlobRoot = null;
            }
            DestroyOwnedMesh(ref _machineBlobMesh);
            _machineVisual = null;

            Quaternion savedTurntableRot = _turntableRoot.localRotation;
            _turntableRoot.localRotation = Quaternion.identity;

            _machineHolder = Build.Empty("MachineHolder", _turntableRoot, Vector3.zero);
            Color paint = Palette.BodyColor(paintIndex);

            string prevRiderId = DriverVisualBuilder.NextRiderId;
            bool prevRiderHi = DriverVisualBuilder.NextRiderHi;
            VehicleType? prevVehicle = DriverVisualBuilder.NextVehicleType;

            try
            {
                DriverVisualBuilder.NextRiderId = _riderId;
                DriverVisualBuilder.NextRiderHi = tier != LookTier.Classic;
                DriverVisualBuilder.NextVehicleType = vehicle;

                _machineVisual = MachineVisuals.Create(_machineHolder.transform, paint, vehicle, machine);
                if (_machineVisual != null) _machineVisual.ShowLandingGear(true);
            }
            finally
            {
                DriverVisualBuilder.NextRiderId = prevRiderId;
                DriverVisualBuilder.NextRiderHi = prevRiderHi;
                DriverVisualBuilder.NextVehicleType = prevVehicle;
            }

            // Detach & deactivate the seated driver BEFORE measuring bounds (Object.Destroy is deferred).
            if (_machineVisual != null && _machineVisual.Driver != null)
            {
                DetachAndDestroy(_machineVisual.Driver.gameObject);
                _machineVisual.Driver = null;
                _machineVisual.Rider = null;
            }

            var strayRigs = _machineHolder.GetComponentsInChildren<RiderRig>(true);
            for (int i = 0; i < strayRigs.Length; i++)
                if (strayRigs[i] != null) DetachAndDestroy(strayRigs[i].gameObject);

            Livery.Fit(_machineVisual, machine);
            // Strip colliders, audio and any stray FX renderers defensively.
            var cols = _machineHolder.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++) Build.SafeDestroy(cols[i]);
            var audio = _machineHolder.GetComponentsInChildren<AudioSource>(true);
            for (int i = 0; i < audio.Length; i++) Build.SafeDestroy(audio[i]);
            var particles = _machineHolder.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < particles.Length; i++)
                if (particles[i] != null) DetachAndDestroy(particles[i].gameObject);
            var trails = _machineHolder.GetComponentsInChildren<TrailRenderer>(true);
            for (int i = 0; i < trails.Length; i++)
                if (trails[i] != null) DetachAndDestroy(trails[i].gameObject);
            var lines = _machineHolder.GetComponentsInChildren<LineRenderer>(true);
            for (int i = 0; i < lines.Length; i++)
                if (lines[i] != null) DetachAndDestroy(lines[i].gameObject);

            // Angle parked plane propeller so no vertical blade pokes down below the main wheels.
            if (vehicle == VehicleType.Plane && _machineVisual != null && _machineVisual.Propeller != null)
                _machineVisual.Propeller.localRotation = Quaternion.Euler(0f, 0f, 30f);

            if (_machineVisual != null)
                ApplyUpgradesCleanly(engine, tyres, springs, body);

            GroundAndMeasureMachine(vehicle);
            _turntableRoot.localRotation = savedTurntableRot;
        }

        /// <summary>
        /// Detaches and deactivates any previously mounted upgrade part roots before calling
        /// <see cref="UpgradeParts.Apply"/> so Unity's deferred <c>Object.Destroy</c> inside
        /// <see cref="CarVisual.SetUpgradeParts"/> never leaves stale parts in immediate bounds scans.
        /// </summary>
        void ApplyUpgradesCleanly(int engine, int tyres, int springs, int body)
        {
            if (_machineVisual == null) return;
            DetachExistingUpgradeRoots(_machineVisual.transform);
            UpgradeParts.Apply(_machineVisual, engine, tyres, springs, body);
            if (_builtReal && _machineVisual.CraftedBody)
                _machineVisual.SetBodyColor(Palette.BodyColor(_paintIndex));
        }

        static void DetachExistingUpgradeRoots(Transform node)
        {
            if (node == null) return;
            for (int i = node.childCount - 1; i >= 0; i--)
            {
                Transform child = node.GetChild(i);
                string n = child.name;
                if (n.StartsWith("up_", StringComparison.OrdinalIgnoreCase)
                    || n.StartsWith("UpNode_", StringComparison.Ordinal))
                {
                    child.SetParent(null, false);
                    child.gameObject.SetActive(false);
                }
                else
                {
                    DetachExistingUpgradeRoots(child);
                }
            }
        }

        /// <summary>
        /// Grounds the machine accurately onto y = 0 (or its trailer/stand), builds any vehicle
        /// stand as a single vertex-coloured crafted mesh, measures the turntable-local 14-point
        /// surface hull and exact 360-degree spin radius, places the standing rider outside the
        /// spin envelope, and attaches the Light-tier floor blob shadow when active.
        /// </summary>
        void GroundAndMeasureMachine(VehicleType vehicle)
        {
            if (_machineHolder == null || _turntableRoot == null) return;

            if (_standRoot != null)
            {
                DetachAndDestroy(_standRoot);
                _standRoot = null;
            }
            DestroyOwnedMesh(ref _standMesh);
            if (_machineBlobRoot != null)
            {
                DetachAndDestroy(_machineBlobRoot);
                _machineBlobRoot = null;
            }
            DestroyOwnedMesh(ref _machineBlobMesh);

            Quaternion savedRot = _turntableRoot.localRotation;
            _turntableRoot.localRotation = Quaternion.identity;
            _machineHolder.transform.localPosition = Vector3.zero;

            ConfigureRenderersForTier(_machineHolder, _builtTier);

            Transform excludeProp = vehicle == VehicleType.Plane && _machineVisual != null
                ? _machineVisual.Propeller
                : null;

            Bounds rawBounds = ComputeOpaqueMachineBounds(_machineHolder.transform, _turntableRoot, excludeProp);
            float cx = rawBounds.center.x;
            float cz = rawBounds.center.z;

            bool foils = _machineVisual != null && _machineVisual.Foils;
            float yOffset;
            if (vehicle == VehicleType.Car || vehicle == VehicleType.Bike || vehicle == VehicleType.Tank)
            {
                float wheelFloorY;
                bool hasWheelY = TryComputeWheelFloorY(_machineVisual, _turntableRoot, out wheelFloorY);
                float floorY;
                if (vehicle == VehicleType.Tank)
                {
                    // Tank tracks wrap below the road wheels: take the lowest of wheels and opaque tracks.
                    floorY = hasWheelY ? Mathf.Min(wheelFloorY, rawBounds.min.y) : rawBounds.min.y;
                }
                else
                {
                    floorY = hasWheelY ? wheelFloorY : rawBounds.min.y;
                }
                yOffset = -floorY;
            }
            else if (vehicle == VehicleType.Plane)
            {
                // Landing gear wheels rest directly on y = 0 (excluding propeller blades).
                yOffset = -rawBounds.min.y;
            }
            else if (foils)
            {
                // The hydrofoil stands higher on its trailer: its wings hang free over the rails.
                yOffset = FoilGroundClearance - rawBounds.min.y;
            }
            else
            {
                // Boats & Speedboats rest cleanly on a wheeled trailer with padded V-cradle bunks.
                float hullKeelY = ComputeOpaqueMinYInZBand(
                    _machineHolder.transform, _turntableRoot,
                    rawBounds.min.z + rawBounds.size.z * 0.16f,
                    rawBounds.max.z - rawBounds.size.z * 0.16f,
                    rawBounds.min.y);
                const float targetKeelY = 0.36f;
                yOffset = targetKeelY - hullKeelY;
                // Keep outboard skeg / rudder safely above the floor (at least 5 cm clearance).
                float lowestAfter = rawBounds.min.y + yOffset;
                if (lowestAfter < 0.05f)
                    yOffset += (0.05f - lowestAfter);
            }

            _machineHolder.transform.localPosition = new Vector3(-cx, yOffset, -cz);

            Bounds centeredMachine = new Bounds(
                new Vector3(0f, rawBounds.center.y + yOffset, 0f),
                rawBounds.size);

            if (vehicle.IsWater())
                BuildBoatTrailerAndStands(centeredMachine, foils);
            else if (vehicle == VehicleType.Plane)
                BuildPlaneStandAndChocks(centeredMachine, StandsOnThreeWheels);
            else if (vehicle == VehicleType.Bike)
                BuildBikePaddockStand(centeredMachine);

            // Recompute final turntable-local bounds, 360-degree spin radius & local 14-point hull.
            _machineLocalBounds = ComputeOpaqueMachineBounds(_turntableRoot, _turntableRoot, null);
            if (_machineLocalBounds.size.sqrMagnitude < 0.01f)
                _machineLocalBounds = centeredMachine;
            _machineSpinRadius = ComputeExactMachineSpinRadius(_turntableRoot, _machineLocalBounds);
            BuildMachineLocalHull(_turntableRoot);
            _machineFloorContactRadius = ComputeMachineFloorContactRadius(_turntableRoot);

            // Place the standing rider outside the 360-degree spin envelope.
            _riderLocalPos = ComputeRiderStagePosition(_scene, vehicle, _machineSpinRadius);

            if (_builtTier == LookTier.Classic)
                RebuildMachineBlobShadow(vehicle, centeredMachine);

            _turntableRoot.localRotation = savedRot;
        }

        static Vector3 ComputeRiderStagePosition(Scene scene, VehicleType vehicle, float spinRadius)
        {
            float rDist = spinRadius + 0.14f;
            if (scene == Scene.Garage)
            {
                // Slightly behind-left of the turntable so the spinning machine is always 100%
                // unobstructed in front while the rider's head and torso stay completely free.
                return new Vector3(-rDist * 0.955f, 0f, rDist * 0.296f);
            }

            // Menu: stand cleanly beside the left flank on the same ground plane.
            if (vehicle == VehicleType.Bike)
                return new Vector3(-rDist * 0.960f, 0f, -rDist * 0.280f);
            return new Vector3(-rDist * 0.940f, 0f, -rDist * 0.341f);
        }

        /// <summary>
        /// Computes the exact lowest Y of the vehicle's wheels in <paramref name="refSpace"/>
        /// using readable mesh vertices, cached <see cref="CraftedSection.Positions"/>, or
        /// hub Y minus wheel radius as fallback.
        /// </summary>
        bool TryComputeWheelFloorY(CarVisual visual, Transform refSpace, out float minY)
        {
            minY = float.MaxValue;
            if (visual == null || visual.Wheels == null || visual.Wheels.Length == 0)
                return false;

            bool found = false;
            for (int i = 0; i < visual.Wheels.Length; i++)
            {
                Transform wheel = visual.Wheels[i];
                if (wheel == null || !wheel.gameObject.activeInHierarchy) continue;

                bool wheelHadMesh = false;
                var renderers = wheel.GetComponentsInChildren<Renderer>(false);
                for (int rIdx = 0; rIdx < renderers.Length; rIdx++)
                {
                    Renderer r = renderers[rIdx];
                    if (!ShouldIncludeMachineRenderer(r)) continue;

                    float partMinY;
                    if (TryComputeExactRendererMinY(r, refSpace, out partMinY))
                    {
                        if (partMinY < minY) minY = partMinY;
                        wheelHadMesh = true;
                        found = true;
                    }
                }

                if (!wheelHadMesh)
                {
                    float radius = visual.CraftedWheelRadius > 0.05f
                        ? visual.CraftedWheelRadius
                        : CarVisualBuilder.WheelRadius;
                    if (visual.CraftedWheelRadii != null && i < visual.CraftedWheelRadii.Length && visual.CraftedWheelRadii[i] > 0.05f)
                        radius = visual.CraftedWheelRadii[i];

                    float hubY = refSpace.InverseTransformPoint(wheel.position).y;
                    float y = hubY - radius;
                    if (y < minY) minY = y;
                    found = true;
                }
            }

            return found;
        }

        bool TryComputeExactRendererMinY(Renderer r, Transform refSpace, out float minY)
        {
            minY = float.MaxValue;
            MeshFilter mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return false;

            Mesh mesh = mf.sharedMesh;
            Transform t = r.transform;
            Matrix4x4 toRef = refSpace.worldToLocalMatrix * t.localToWorldMatrix;

            if (mesh.isReadable)
            {
                Vector3[] verts = mesh.vertices;
                if (verts != null && verts.Length > 0)
                {
                    for (int i = 0; i < verts.Length; i++)
                    {
                        float y = toRef.MultiplyPoint3x4(verts[i]).y;
                        if (y < minY) minY = y;
                    }
                    return true;
                }
            }

            Vector3[] craftedPos;
            Vector3 craftedOffset;
            if (TryGetCraftedSectionPositions(r, out craftedPos, out craftedOffset))
            {
                for (int i = 0; i < craftedPos.Length; i++)
                {
                    float y = toRef.MultiplyPoint3x4(craftedPos[i] - craftedOffset).y;
                    if (y < minY) minY = y;
                }
                return true;
            }

            // Fallback: transformed mesh bounds corners.
            Bounds b = mesh.bounds;
            Vector3 c = b.center;
            Vector3 e = b.extents;
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        float y = toRef.MultiplyPoint3x4(new Vector3(c.x + sx * e.x, c.y + sy * e.y, c.z + sz * e.z)).y;
                        if (y < minY) minY = y;
                    }
            return minY < float.MaxValue;
        }

        bool TryGetCraftedSectionPositions(Renderer r, out Vector3[] positions, out Vector3 nodeOffset)
        {
            positions = null;
            nodeOffset = Vector3.zero;
            if (_machineVisual == null || _machineVisual.CraftedMachine == null) return false;

            MachineInstance mi = _machineVisual.CraftedMachine;
            if (mi.Renderers == null || mi.RendererSections == null || mi.Asset == null) return false;

            int count = Mathf.Min(mi.Renderers.Length, mi.RendererSections.Length);
            for (int i = 0; i < count; i++)
            {
                if (mi.Renderers[i] != r) continue;
                CraftedSection sec = mi.RendererSections[i];
                if (sec == null || sec.Positions == null || sec.Positions.Length == 0) return false;
                positions = sec.Positions;
                if (!sec.Skinned && sec.NodeIndex >= 0 && sec.NodeIndex < mi.Asset.Nodes.Length)
                    nodeOffset = mi.Asset.Nodes[sec.NodeIndex].BindPos;
                return true;
            }
            return false;
        }

        float ComputeOpaqueMinYInZBand(Transform root, Transform refSpace, float zMin, float zMax, float fallbackY)
        {
            float bestY = float.MaxValue;
            Transform excludeProp = _machineVisual != null ? _machineVisual.Propeller : null;

            var renderers = root.GetComponentsInChildren<Renderer>(false);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (!ShouldIncludeMachineRenderer(r)) continue;
                if (IsDescendantOf(r.transform, excludeProp)) continue;

                MeshFilter mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;

                Matrix4x4 toRef = refSpace.worldToLocalMatrix * r.transform.localToWorldMatrix;
                Mesh mesh = mf.sharedMesh;

                if (mesh.isReadable)
                {
                    Vector3[] verts = mesh.vertices;
                    for (int k = 0; k < verts.Length; k++)
                    {
                        Vector3 p = toRef.MultiplyPoint3x4(verts[k]);
                        if (p.z >= zMin && p.z <= zMax && p.y < bestY)
                            bestY = p.y;
                    }
                    continue;
                }

                Vector3[] craftedPos;
                Vector3 craftedOffset;
                if (TryGetCraftedSectionPositions(r, out craftedPos, out craftedOffset))
                {
                    for (int k = 0; k < craftedPos.Length; k++)
                    {
                        Vector3 p = toRef.MultiplyPoint3x4(craftedPos[k] - craftedOffset);
                        if (p.z >= zMin && p.z <= zMax && p.y < bestY)
                            bestY = p.y;
                    }
                    continue;
                }

                Bounds b = mesh.bounds;
                Vector3 c = b.center;
                Vector3 e = b.extents;
                for (int sx = -1; sx <= 1; sx += 2)
                    for (int sy = -1; sy <= 1; sy += 2)
                        for (int sz = -1; sz <= 1; sz += 2)
                        {
                            Vector3 p = toRef.MultiplyPoint3x4(new Vector3(c.x + sx * e.x, c.y + sy * e.y, c.z + sz * e.z));
                            if (p.z >= zMin && p.z <= zMax && p.y < bestY)
                                bestY = p.y;
                        }
            }

            return bestY < float.MaxValue ? bestY : fallbackY;
        }

        const float FoilGroundClearance = 0.30f;   // m: under the wings of the hydrofoil
        const float FoilHullWidth = 1.60f;         // m: its hull, without the wings

        void BuildBikePaddockStand(Bounds bikeBounds)
        {
            // Locate rear wheel hub in turntable space so the rear paddock stand cradles the axle.
            Vector3 rearHub = new Vector3(0f, 0.36f, bikeBounds.min.z + 0.36f);
            if (_machineVisual != null && _machineVisual.Wheels != null)
            {
                float lowestZ = float.MaxValue;
                for (int i = 0; i < _machineVisual.Wheels.Length; i++)
                {
                    Transform w = _machineVisual.Wheels[i];
                    if (w == null) continue;
                    Vector3 lp = _turntableRoot.InverseTransformPoint(w.position);
                    if (lp.z < lowestZ)
                    {
                        lowestZ = lp.z;
                        rearHub = lp;
                    }
                }
            }

            float axleY = Mathf.Clamp(rearHub.y, 0.24f, 0.56f);
            float axleZ = rearHub.z;
            const float halfW = 0.25f;
            float backZ = axleZ - 0.52f;
            const float wheelR = 0.055f;

            Color standRed = new Color(0.84f, 0.20f, 0.20f);
            Color dark = new Color(0.16f, 0.17f, 0.21f);

            var mb = new CraftedMeshBuilder(280);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * halfW;
                mb.AddBox(new Vector3(x, wheelR, (axleZ + backZ) * 0.5f),
                    new Vector3(0.036f, 0.036f, Mathf.Abs(axleZ - backZ)), Vector3.zero, standRed, 0.48f, 0.25f, 1f);
                mb.AddBox(new Vector3(x, (axleY + wheelR) * 0.5f, axleZ - 0.02f),
                    new Vector3(0.034f, axleY - wheelR, 0.036f), new Vector3(6f, 0f, 0f), standRed, 0.48f, 0.25f, 1f);
                mb.AddBox(new Vector3(side * (halfW - 0.045f), axleY - 0.01f, axleZ),
                    new Vector3(0.09f, 0.035f, 0.06f), Vector3.zero, dark, 0.25f, 0.15f, 1f);
                mb.AddCylinder(new Vector3(side * (halfW + 0.03f), wheelR, axleZ - 0.16f),
                    wheelR, 0.044f, new Vector3(0f, 0f, 90f), 12, dark, 0.25f, 0.15f, 1f);
            }
            mb.AddBox(new Vector3(0f, wheelR, backZ),
                new Vector3(halfW * 2f + 0.04f, 0.036f, 0.036f), Vector3.zero, standRed, 0.48f, 0.25f, 1f);

            _standMesh = mb.Build("BikeStandMesh", keepReadable: true);
            _standRoot = Build.MeshObject("BikeStand", _turntableRoot, _standMesh, MatFactory.Crafted(Color.white), false);
            ConfigureRenderersForTier(_standRoot, _builtTier);
        }

        void BuildBoatTrailerAndStands(Bounds boatBounds, bool foils)
        {
            float length = Mathf.Clamp(boatBounds.size.z, 3.2f, 5.6f);
            float width = foils ? FoilHullWidth : Mathf.Clamp(boatBounds.size.x, 1.3f, 2.2f);

            const float frameY = 0.20f;
            float halfRailX = width * 0.36f;
            float railLen = length * 0.68f;
            float frontBunkZ = length * 0.22f;
            float rearBunkZ = -length * 0.24f;

            // Sample actual hull underside at both bunk Z stations so padded bunks touch with 0 cm gap.
            float frontKeelY = ComputeOpaqueMinYInZBand(
                _machineHolder.transform, _turntableRoot,
                frontBunkZ - 0.35f, frontBunkZ + 0.35f, 0.42f);
            float rearKeelY = ComputeOpaqueMinYInZBand(
                _machineHolder.transform, _turntableRoot,
                rearBunkZ - 0.35f, rearBunkZ + 0.35f, 0.36f);
            frontKeelY = Mathf.Clamp(frontKeelY, 0.30f, foils ? 1.40f : 0.68f);
            rearKeelY = Mathf.Clamp(rearKeelY, 0.28f, foils ? 1.40f : 0.62f);

            Color steel = new Color(0.24f, 0.28f, 0.36f);
            Color padCol = new Color(0.14f, 0.24f, 0.44f);
            Color tyreCol = Palette.Tyre;
            Color rimCol = Palette.Chrome;

            var mb = new CraftedMeshBuilder(640);

            // Twin longitudinal trailer rails + front/rear crossbeams.
            mb.AddBox(new Vector3(-halfRailX, frameY, -0.04f), new Vector3(0.09f, 0.08f, railLen), Vector3.zero, steel, 0.45f, 0.45f, 1f);
            mb.AddBox(new Vector3( halfRailX, frameY, -0.04f), new Vector3(0.09f, 0.08f, railLen), Vector3.zero, steel, 0.45f, 0.45f, 1f);
            mb.AddBox(new Vector3(0f, frameY, frontBunkZ), new Vector3(halfRailX * 2f + 0.14f, 0.08f, 0.10f), Vector3.zero, steel, 0.45f, 0.45f, 1f);
            mb.AddBox(new Vector3(0f, frameY, rearBunkZ), new Vector3(halfRailX * 2f + 0.14f, 0.08f, 0.10f), Vector3.zero, steel, 0.45f, 0.45f, 1f);

            // Two padded V-cradle stands reaching solidly into the measured lower V-hull.
            AddBoatCradleBunk(mb, frontBunkZ, width * 0.56f, frameY, frontKeelY + 0.04f, steel, padCol);
            AddBoatCradleBunk(mb, rearBunkZ, width * 0.66f, frameY, rearKeelY + 0.02f, steel, padCol);

            // Axle + two small rubber trailer wheels sitting flush on y = 0.
            const float wheelR = 0.20f;
            float axleZ = -length * (foils ? 0.14f : 0.05f);   // behind the front wing of the hydrofoil
            float wheelX = halfRailX + 0.18f;
            mb.AddCylinder(new Vector3(0f, wheelR, axleZ), 0.035f, wheelX * 2f, new Vector3(0f, 0f, 90f), 10, steel, 0.45f, 0.45f, 1f);

            for (int side = -1; side <= 1; side += 2)
            {
                mb.AddCylinder(new Vector3(side * wheelX, wheelR, axleZ), wheelR, 0.16f, new Vector3(0f, 0f, 90f), 14, tyreCol, 0.14f, 0f, 1f);
                mb.AddCylinder(new Vector3(side * (wheelX + 0.01f), wheelR, axleZ), wheelR * 0.525f, 0.17f, new Vector3(0f, 0f, 90f), 12, rimCol, 0.80f, 0.65f, 1f);
            }

            // Rear ground support pads + front tow tongue with jockey foot touching y = 0.
            mb.AddBox(new Vector3(-halfRailX, frameY * 0.5f, rearBunkZ), new Vector3(0.10f, frameY, 0.12f), Vector3.zero, steel, 0.45f, 0.45f, 1f);
            mb.AddBox(new Vector3( halfRailX, frameY * 0.5f, rearBunkZ), new Vector3(0.10f, frameY, 0.12f), Vector3.zero, steel, 0.45f, 0.45f, 1f);

            float tongueTipZ = railLen * 0.5f + 0.48f;
            mb.AddBox(new Vector3(0f, frameY, (frontBunkZ + tongueTipZ) * 0.5f),
                new Vector3(0.09f, 0.07f, tongueTipZ - frontBunkZ), Vector3.zero, steel, 0.45f, 0.45f, 1f);
            mb.AddCylinder(new Vector3(0f, frameY * 0.5f, tongueTipZ - 0.10f), 0.035f, frameY, Vector3.zero, 10, rimCol, 0.80f, 0.65f, 1f);
            mb.AddCylinder(new Vector3(0f, 0.02f, tongueTipZ - 0.10f), 0.09f, 0.04f, Vector3.zero, 12, steel, 0.45f, 0.45f, 1f);

            _standMesh = mb.Build("BoatTrailerMesh", keepReadable: true);
            _standRoot = Build.MeshObject("BoatTrailer", _turntableRoot, _standMesh, MatFactory.Crafted(Color.white), false);
            ConfigureRenderersForTier(_standRoot, _builtTier);
        }

        static void AddBoatCradleBunk(CraftedMeshBuilder mb, float z, float spanW,
                                      float baseY, float topY, Color steel, Color padCol)
        {
            float postH = Mathf.Max(0.10f, topY - baseY);
            float postX = spanW * 0.42f;
            mb.AddBox(new Vector3(-postX, baseY + postH * 0.5f, z), new Vector3(0.08f, postH, 0.10f), Vector3.zero, steel, 0.45f, 0.45f, 1f);
            mb.AddBox(new Vector3( postX, baseY + postH * 0.5f, z), new Vector3(0.08f, postH, 0.10f), Vector3.zero, steel, 0.45f, 0.45f, 1f);
            mb.AddBox(new Vector3(0f, topY - 0.02f, z), new Vector3(0.32f, 0.09f, 0.22f), Vector3.zero, padCol, 0.18f, 0f, 1f);

            float bunkW = spanW * 0.54f;
            mb.AddBox(new Vector3(-postX * 0.88f, topY + 0.05f, z), new Vector3(bunkW, 0.11f, 0.28f), new Vector3(0f, 0f, -22f), padCol, 0.18f, 0f, 1f);
            mb.AddBox(new Vector3( postX * 0.88f, topY + 0.05f, z), new Vector3(bunkW, 0.11f, 0.28f), new Vector3(0f, 0f,  22f), padCol, 0.18f, 0f, 1f);
        }

        /// <summary>The jet stands on its own three wheels; the stunt plane needs a jack under its tail.</summary>
        bool StandsOnThreeWheels { get { return _machineVisual != null && _machineVisual.LandingGear != null; } }

        void BuildPlaneStandAndChocks(Bounds planeBounds, bool threeWheels)
        {
            float length = Mathf.Clamp(planeBounds.size.z, 3.6f, 5.8f);
            float tailJackZ = -length * 0.34f;

            // Sample actual aft fuselage/tail underside height so the jack saddle touches cleanly.
            float measuredTailY = ComputeOpaqueMinYInZBand(
                _machineHolder.transform, _turntableRoot,
                tailJackZ - 0.50f, tailJackZ + 0.50f,
                planeBounds.size.y * 0.36f);
            float jackHeight = Mathf.Clamp(measuredTailY + 0.02f, 0.42f, 0.92f);

            Color steel = new Color(0.24f, 0.27f, 0.34f);
            Color safetyYellow = Palette.Gold;
            Color padCol = new Color(0.14f, 0.15f, 0.19f);
            Color chrome = Palette.Chrome;

            var mb = new CraftedMeshBuilder(460);

            if (!threeWheels)
            {
                mb.AddBox(new Vector3(0f, 0.035f, tailJackZ), new Vector3(0.76f, 0.07f, 0.12f), Vector3.zero, steel, 0.45f, 0.45f, 1f);
                mb.AddBox(new Vector3(0f, 0.035f, tailJackZ), new Vector3(0.12f, 0.07f, 0.68f), Vector3.zero, steel, 0.45f, 0.45f, 1f);

                float sleeveH = jackHeight * 0.60f;
                mb.AddCylinder(new Vector3(0f, sleeveH * 0.5f + 0.04f, tailJackZ), 0.07f, sleeveH, Vector3.zero, 12, safetyYellow, 0.42f, 0.10f, 1f);
                mb.AddCylinder(new Vector3(0f, jackHeight * 0.5f, tailJackZ), 0.0425f, jackHeight, Vector3.zero, 10, chrome, 0.82f, 0.72f, 1f);

                for (int side = -1; side <= 1; side += 2)
                {
                    mb.AddBox(new Vector3(side * 0.18f, sleeveH * 0.42f, tailJackZ),
                        new Vector3(0.06f, sleeveH * 0.88f, 0.06f), new Vector3(0f, 0f, side * 26f), steel, 0.45f, 0.45f, 1f);
                }

                mb.AddBox(new Vector3(0f, jackHeight, tailJackZ), new Vector3(0.32f, 0.07f, 0.24f), Vector3.zero, padCol, 0.16f, 0f, 1f);
                mb.AddBox(new Vector3(-0.16f, jackHeight + 0.06f, tailJackZ), new Vector3(0.20f, 0.07f, 0.24f), new Vector3(0f, 0f, -32f), padCol, 0.16f, 0f, 1f);
                mb.AddBox(new Vector3( 0.16f, jackHeight + 0.06f, tailJackZ), new Vector3(0.20f, 0.07f, 0.24f), new Vector3(0f, 0f,  32f), padCol, 0.16f, 0f, 1f);
            }

            // Yellow rubber wheel chocks flush on y = 0 hugging the measured main landing gear tyres.
            MeasurePlaneMainWheelXZ(_machineHolder.transform, _turntableRoot, planeBounds, out _planeMainWheelX, out _planeMainWheelZ);
            for (int side = -1; side <= 1; side += 2)
            {
                mb.AddBox(new Vector3(side * _planeMainWheelX, 0.055f, _planeMainWheelZ + 0.26f),
                    new Vector3(0.24f, 0.11f, 0.14f), new Vector3(18f, 0f, 0f), safetyYellow, 0.42f, 0.10f, 1f);
                mb.AddBox(new Vector3(side * _planeMainWheelX, 0.055f, _planeMainWheelZ - 0.26f),
                    new Vector3(0.24f, 0.11f, 0.14f), new Vector3(-18f, 0f, 0f), safetyYellow, 0.42f, 0.10f, 1f);
            }

            _standMesh = mb.Build("PlaneStandMesh", keepReadable: true);
            _standRoot = Build.MeshObject("PlaneStand", _turntableRoot, _standMesh, MatFactory.Crafted(Color.white), false);
            ConfigureRenderersForTier(_standRoot, _builtTier);
        }

        /// <summary>
        /// Builds one batched soft blob shadow mesh on Light tier under the machine and every
        /// floor-touching wheel, track, stand foot or landing gear tyre so all contact points look
        /// firmly planted on the floor without a shadow map pass.
        /// </summary>
        void RebuildMachineBlobShadow(VehicleType vehicle, Bounds centeredMachine)
        {
            if (_machineBlobRoot != null)
            {
                DetachAndDestroy(_machineBlobRoot);
                _machineBlobRoot = null;
            }
            DestroyOwnedMesh(ref _machineBlobMesh);

            var verts = new List<Vector3>(36);
            var norms = new List<Vector3>(36);
            var uvs = new List<Vector2>(36);
            var cols = new List<Color32>(36);
            var tris = new List<int>(54);

            Bounds b = _machineLocalBounds;
            const float bodyY = 0.007f;
            const float contactY = 0.010f;

            switch (vehicle)
            {
                case VehicleType.Bike:
                    AddBlobQuad(verts, norms, uvs, cols, tris, b.center.x, bodyY, b.center.z,
                        Mathf.Max(1.05f, b.size.x * 1.35f), b.size.z * 1.05f, 0.62f);
                    AddBlobQuad(verts, norms, uvs, cols, tris, 0f, contactY, b.min.z + 0.28f,
                        0.72f, 0.62f, 0.78f);
                    break;

                case VehicleType.Tank:
                    AddBlobQuad(verts, norms, uvs, cols, tris, b.center.x, bodyY, b.center.z,
                        b.size.x * 1.16f, b.size.z * 1.08f, 0.72f);
                    AddBlobQuad(verts, norms, uvs, cols, tris, -b.size.x * 0.36f, contactY, b.center.z,
                        b.size.x * 0.42f, b.size.z * 0.94f, 0.95f);
                    AddBlobQuad(verts, norms, uvs, cols, tris,  b.size.x * 0.36f, contactY, b.center.z,
                        b.size.x * 0.42f, b.size.z * 0.94f, 0.95f);
                    break;

                case VehicleType.Plane:
                {
                    float len = Mathf.Clamp(centeredMachine.size.z, 3.6f, 5.8f);
                    AddBlobQuad(verts, norms, uvs, cols, tris, 0f, bodyY, 0.25f,
                        b.size.x * 1.02f, Mathf.Max(1.65f, b.size.z * 0.34f), 0.42f);
                    AddBlobQuad(verts, norms, uvs, cols, tris, 0f, bodyY + 0.001f, -0.05f,
                        Mathf.Max(1.50f, b.size.x * 0.34f), b.size.z * 0.94f, 0.56f);
                    AddBlobQuad(verts, norms, uvs, cols, tris, -_planeMainWheelX, contactY, _planeMainWheelZ, 0.72f, 0.96f, 1.00f);
                    AddBlobQuad(verts, norms, uvs, cols, tris,  _planeMainWheelX, contactY, _planeMainWheelZ, 0.72f, 0.96f, 1.00f);
                    AddBlobQuad(verts, norms, uvs, cols, tris, 0f, contactY, StandsOnThreeWheels ? len * 0.26f : -len * 0.34f, 0.95f, 0.90f, 0.92f);
                    break;
                }

                case VehicleType.Boat:
                case VehicleType.Speedboat:
                {
                    float len = Mathf.Clamp(centeredMachine.size.z, 3.2f, 5.6f);
                    bool foils = _machineVisual != null && _machineVisual.Foils;
                    float w = foils ? FoilHullWidth : Mathf.Clamp(centeredMachine.size.x, 1.3f, 2.2f);
                    float halfRailX = w * 0.36f;
                    float railLen = len * 0.68f;
                    float rearBunkZ = -len * 0.24f;
                    float axleZ = -len * (foils ? 0.14f : 0.05f);
                    float wheelX = halfRailX + 0.18f;
                    float jockeyZ = railLen * 0.5f + 0.38f;
                    AddBlobQuad(verts, norms, uvs, cols, tris, b.center.x, bodyY, b.center.z,
                        b.size.x * 1.16f, b.size.z * 1.04f, 0.64f);
                    AddBlobQuad(verts, norms, uvs, cols, tris, -wheelX, contactY, axleZ, 0.58f, 0.80f, 1.00f);
                    AddBlobQuad(verts, norms, uvs, cols, tris,  wheelX, contactY, axleZ, 0.58f, 0.80f, 1.00f);
                    AddBlobQuad(verts, norms, uvs, cols, tris, -halfRailX, contactY, rearBunkZ, 0.42f, 0.46f, 0.90f);
                    AddBlobQuad(verts, norms, uvs, cols, tris,  halfRailX, contactY, rearBunkZ, 0.42f, 0.46f, 0.90f);
                    AddBlobQuad(verts, norms, uvs, cols, tris, 0f, contactY, jockeyZ, 0.45f, 0.45f, 0.90f);
                    break;
                }

                default: // Car
                    AddBlobQuad(verts, norms, uvs, cols, tris, b.center.x, bodyY, b.center.z,
                        b.size.x * 1.18f, b.size.z * 1.08f, 0.66f);
                    break;
            }

            // Crisp contact patches under every active wheel so all four car wheels (or both bike tyres) sit firmly on the floor.
            if (vehicle != VehicleType.Tank && vehicle != VehicleType.Plane && !vehicle.IsWater()
                && _machineVisual != null && _machineVisual.Wheels != null && _machineVisual.Wheels.Length > 0)
            {
                for (int i = 0; i < _machineVisual.Wheels.Length; i++)
                {
                    Transform w = _machineVisual.Wheels[i];
                    if (w == null || !w.gameObject.activeInHierarchy) continue;
                    Vector3 wp = _turntableRoot.InverseTransformPoint(w.position);
                    float radius = _machineVisual.CraftedWheelRadius > 0.05f ? _machineVisual.CraftedWheelRadius : 0.45f;
                    if (_machineVisual.CraftedWheelRadii != null && i < _machineVisual.CraftedWheelRadii.Length && _machineVisual.CraftedWheelRadii[i] > 0.05f)
                        radius = _machineVisual.CraftedWheelRadii[i];
                    float blobW = vehicle == VehicleType.Bike ? 0.44f : Mathf.Clamp(radius * 1.55f, 0.66f, 0.96f);
                    float blobL = Mathf.Clamp(radius * 2.25f, 0.84f, 1.38f);
                    AddBlobQuad(verts, norms, uvs, cols, tris, wp.x, contactY, wp.z, blobW, blobL, 1.00f);
                }
            }

            _machineBlobMesh = FinishBlobMesh("GarageMachineBlobShadow", verts, norms, uvs, cols, tris);
            _machineBlobRoot = Build.MeshObject("MachineBlobShadow", _turntableRoot, _machineBlobMesh, LightBlobMaterial(), false);
            ConfigureRenderersForTier(_machineBlobRoot, _builtTier);
        }

        void MeasurePlaneMainWheelXZ(Transform root, Transform refSpace, Bounds planeBounds,
                                     out float wheelX, out float wheelZ)
        {
            double sumAbsX = 0.0;
            double sumZ = 0.0;
            int count = 0;
            Transform excludeProp = _machineVisual != null ? _machineVisual.Propeller : null;

            var renderers = root.GetComponentsInChildren<Renderer>(false);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (!ShouldIncludeMachineRenderer(r)) continue;
                if (IsDescendantOf(r.transform, excludeProp)) continue;

                MeshFilter mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                Matrix4x4 toRef = refSpace.worldToLocalMatrix * r.transform.localToWorldMatrix;
                Mesh mesh = mf.sharedMesh;

                if (mesh.isReadable)
                {
                    Vector3[] verts = mesh.vertices;
                    for (int k = 0; k < verts.Length; k++)
                    {
                        Vector3 p = toRef.MultiplyPoint3x4(verts[k]);
                        if (p.y <= 0.14f && Mathf.Abs(p.x) > 0.25f)
                        {
                            sumAbsX += Mathf.Abs(p.x);
                            sumZ += p.z;
                            count++;
                        }
                    }
                    continue;
                }

                Vector3[] craftedPos;
                Vector3 craftedOffset;
                if (TryGetCraftedSectionPositions(r, out craftedPos, out craftedOffset))
                {
                    for (int k = 0; k < craftedPos.Length; k++)
                    {
                        Vector3 p = toRef.MultiplyPoint3x4(craftedPos[k] - craftedOffset);
                        if (p.y <= 0.14f && Mathf.Abs(p.x) > 0.25f)
                        {
                            sumAbsX += Mathf.Abs(p.x);
                            sumZ += p.z;
                            count++;
                        }
                    }
                }
            }

            if (count > 0)
            {
                wheelX = Mathf.Clamp((float)(sumAbsX / count), 0.55f, 1.35f);
                wheelZ = Mathf.Clamp((float)(sumZ / count), -0.40f, 1.35f);
            }
            else
            {
                wheelX = Mathf.Clamp(planeBounds.size.x * 0.18f, 0.72f, 0.96f);
                wheelZ = Mathf.Clamp(planeBounds.size.z, 3.6f, 5.8f) * 0.13f;
            }
        }

        // ---- Renderer filtering, exact vertex bounds & 14-point extremal hull ----------

        static bool ShouldIncludeMachineRenderer(Renderer r)
        {
            if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) return false;
            if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer || r is SpriteRenderer)
                return false;

            Material[] mats = r.sharedMaterials;
            if (mats == null || mats.Length == 0) return false;

            bool hasOpaque = false;
            for (int i = 0; i < mats.Length; i++)
            {
                Material m = mats[i];
                if (m != null && !IsTransparentOrAdditiveMaterial(m))
                {
                    hasOpaque = true;
                    break;
                }
            }
            return hasOpaque;
        }

        static bool IsTransparentOrAdditiveMaterial(Material m)
        {
            if (m == null) return true;
            if (m.renderQueue >= (int)RenderQueue.Transparent - 100) return true;

            string renderType = m.GetTag("RenderType", false);
            if (string.Equals(renderType, "Transparent", StringComparison.OrdinalIgnoreCase)) return true;

            if (m.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT") || m.IsKeywordEnabled("_CRAFTED_GLASS"))
                return true;

            if (m.HasProperty("_Surface") && m.GetFloat("_Surface") >= 0.5f) return true;
            if (m.HasProperty("_DstBlend") && m.GetFloat("_DstBlend") > 0.5f) return true;
            if (m.HasProperty("_ZWrite") && m.GetFloat("_ZWrite") < 0.5f) return true;

            return false;
        }

        static bool IsDescendantOf(Transform t, Transform ancestor)
        {
            if (t == null || ancestor == null) return false;
            Transform cur = t;
            while (cur != null)
            {
                if (cur == ancestor) return true;
                cur = cur.parent;
            }
            return false;
        }

        Bounds ComputeOpaqueMachineBounds(Transform targetRoot, Transform refSpace, Transform excludeSubtree)
        {
            bool hasBounds = false;
            Bounds result = default(Bounds);

            var renderers = targetRoot.GetComponentsInChildren<Renderer>(false);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (!ShouldIncludeMachineRenderer(r)) continue;
                if (IsDescendantOf(r.transform, excludeSubtree)) continue;

                MeshFilter mf = r.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    Matrix4x4 toRef = refSpace.worldToLocalMatrix * r.transform.localToWorldMatrix;
                    Mesh mesh = mf.sharedMesh;

                    if (mesh.isReadable)
                    {
                        Vector3[] verts = mesh.vertices;
                        for (int k = 0; k < verts.Length; k++)
                            EncapsulatePoint(ref result, ref hasBounds, toRef.MultiplyPoint3x4(verts[k]));
                        continue;
                    }

                    Vector3[] craftedPos;
                    Vector3 craftedOffset;
                    if (TryGetCraftedSectionPositions(r, out craftedPos, out craftedOffset))
                    {
                        for (int k = 0; k < craftedPos.Length; k++)
                            EncapsulatePoint(ref result, ref hasBounds, toRef.MultiplyPoint3x4(craftedPos[k] - craftedOffset));
                        continue;
                    }

                    EncapsulateTransformedBox(ref result, ref hasBounds, mesh.bounds, r.transform, refSpace);
                }
                else
                {
                    EncapsulateWorldBox(ref result, ref hasBounds, r.bounds, refSpace);
                }
            }

            if (!hasBounds)
                return new Bounds(new Vector3(0f, 0.75f, 0f), new Vector3(1.8f, 1.5f, 3.6f));
            return result;
        }

        static Bounds ComputeGenericBoundsInSpace(Transform targetRoot, Transform refSpace)
        {
            bool hasBounds = false;
            Bounds result = default(Bounds);

            var renderers = targetRoot.GetComponentsInChildren<Renderer>(false);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;

                MeshFilter mf = r.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                    EncapsulateTransformedBox(ref result, ref hasBounds, mf.sharedMesh.bounds, r.transform, refSpace);
                else
                    EncapsulateWorldBox(ref result, ref hasBounds, r.bounds, refSpace);
            }

            if (!hasBounds)
                return new Bounds(new Vector3(0f, 2f, 2f), new Vector3(11f, 4f, 6f));
            return result;
        }

        /// <summary>
        /// Scans real machine + stand + upgrade vertices once in turntable-local space (yaw = 0)
        /// and records the 14 directional extreme points on the actual surface so 360-degree
        /// turntable framing projects true silhouette points with zero empty-air AABB bloat.
        /// </summary>
        void BuildMachineLocalHull(Transform turntable)
        {
            for (int d = 0; d < HullDirCount; d++)
            {
                _hullMaxDot[d] = float.NegativeInfinity;
                _machineLocalHullPoints[d] = Vector3.zero;
            }
            _hasMachineHull = false;

            var renderers = turntable.GetComponentsInChildren<Renderer>(false);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (!ShouldIncludeMachineRenderer(r)) continue;

                MeshFilter mf = r.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    Matrix4x4 toTurn = turntable.worldToLocalMatrix * r.transform.localToWorldMatrix;
                    Mesh mesh = mf.sharedMesh;

                    if (mesh.isReadable)
                    {
                        Vector3[] verts = mesh.vertices;
                        for (int k = 0; k < verts.Length; k++)
                            FeedHullPoint(toTurn.MultiplyPoint3x4(verts[k]));
                        continue;
                    }

                    Vector3[] craftedPos;
                    Vector3 craftedOffset;
                    if (TryGetCraftedSectionPositions(r, out craftedPos, out craftedOffset))
                    {
                        for (int k = 0; k < craftedPos.Length; k++)
                            FeedHullPoint(toTurn.MultiplyPoint3x4(craftedPos[k] - craftedOffset));
                        continue;
                    }

                    Bounds b = mesh.bounds;
                    Vector3 c = b.center;
                    Vector3 e = b.extents;
                    for (int sx = -1; sx <= 1; sx += 2)
                        for (int sy = -1; sy <= 1; sy += 2)
                            for (int sz = -1; sz <= 1; sz += 2)
                                FeedHullPoint(toTurn.MultiplyPoint3x4(new Vector3(c.x + sx * e.x, c.y + sy * e.y, c.z + sz * e.z)));
                }
            }

            if (!_hasMachineHull)
            {
                Vector3 c = _machineLocalBounds.center;
                Vector3 e = _machineLocalBounds.extents;
                for (int sx = -1; sx <= 1; sx += 2)
                    for (int sy = -1; sy <= 1; sy += 2)
                        for (int sz = -1; sz <= 1; sz += 2)
                            FeedHullPoint(new Vector3(c.x + sx * e.x, c.y + sy * e.y, c.z + sz * e.z));
            }
        }

        void FeedHullPoint(Vector3 p)
        {
            _hasMachineHull = true;
            for (int d = 0; d < HullDirCount; d++)
            {
                float dot = Vector3.Dot(p, HullDirections[d]);
                if (dot > _hullMaxDot[d])
                {
                    _hullMaxDot[d] = dot;
                    _machineLocalHullPoints[d] = p;
                }
            }
        }

        /// <summary>
        /// Computes the maximum horizontal radius of floor-contacting wheels, tracks or stand
        /// feet in turntable-local space so vertical framing anchors the closest wheel line cleanly
        /// across all 360-degree turntable angles.
        /// </summary>
        float ComputeMachineFloorContactRadius(Transform turntable)
        {
            float maxSq = 0f;

            if (_machineVisual != null && _machineVisual.Wheels != null && _machineVisual.Wheels.Length > 0)
            {
                for (int i = 0; i < _machineVisual.Wheels.Length; i++)
                {
                    Transform w = _machineVisual.Wheels[i];
                    if (w == null || !w.gameObject.activeInHierarchy) continue;
                    Vector3 lp = turntable.InverseTransformPoint(w.position);
                    float sq = lp.x * lp.x + lp.z * lp.z;
                    if (sq > maxSq) maxSq = sq;
                }
            }

            if (maxSq < 0.04f)
            {
                var renderers = turntable.GetComponentsInChildren<Renderer>(false);
                for (int i = 0; i < renderers.Length; i++)
                {
                    Renderer r = renderers[i];
                    if (!ShouldIncludeMachineRenderer(r)) continue;
                    MeshFilter mf = r.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null) continue;

                    Matrix4x4 toTurn = turntable.worldToLocalMatrix * r.transform.localToWorldMatrix;
                    Bounds b = mf.sharedMesh.bounds;
                    Vector3 c = b.center;
                    Vector3 e = b.extents;
                    for (int sx = -1; sx <= 1; sx += 2)
                        for (int sy = -1; sy <= 1; sy += 2)
                            for (int sz = -1; sz <= 1; sz += 2)
                            {
                                Vector3 lp = toTurn.MultiplyPoint3x4(new Vector3(c.x + sx * e.x, c.y + sy * e.y, c.z + sz * e.z));
                                if (lp.y <= 0.18f)
                                {
                                    float sq = lp.x * lp.x + lp.z * lp.z;
                                    if (sq > maxSq) maxSq = sq;
                                }
                            }
                }
            }

            return maxSq > 0.04f ? Mathf.Sqrt(maxSq) : Mathf.Min(_machineSpinRadius, 1.6f);
        }

        static void EncapsulatePoint(ref Bounds acc, ref bool hasBounds, Vector3 pt)
        {
            if (!hasBounds)
            {
                acc = new Bounds(pt, Vector3.zero);
                hasBounds = true;
            }
            else
            {
                acc.Encapsulate(pt);
            }
        }

        static void EncapsulateTransformedBox(ref Bounds acc, ref bool hasBounds, Bounds localBox,
                                              Transform fromT, Transform refSpace)
        {
            Vector3 c = localBox.center;
            Vector3 e = localBox.extents;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        Vector3 lp = new Vector3(c.x + sx * e.x, c.y + sy * e.y, c.z + sz * e.z);
                        Vector3 wp = fromT.TransformPoint(lp);
                        EncapsulatePoint(ref acc, ref hasBounds, refSpace.InverseTransformPoint(wp));
                    }
                }
            }
        }

        static void EncapsulateWorldBox(ref Bounds acc, ref bool hasBounds, Bounds worldBox, Transform refSpace)
        {
            Vector3 c = worldBox.center;
            Vector3 e = worldBox.extents;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        Vector3 wp = new Vector3(c.x + sx * e.x, c.y + sy * e.y, c.z + sz * e.z);
                        EncapsulatePoint(ref acc, ref hasBounds, refSpace.InverseTransformPoint(wp));
                    }
                }
            }
        }

        /// <summary>
        /// Measures the true maximum horizontal sweep radius (XZ distance from turntable origin)
        /// across all opaque machine, stand, trailer and mounted upgrade vertices so the standing
        /// rider never clips during 360-degree drags.
        /// </summary>
        float ComputeExactMachineSpinRadius(Transform turntable, Bounds fallbackBounds)
        {
            float maxSq = 0f;
            var renderers = turntable.GetComponentsInChildren<Renderer>(false);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (!ShouldIncludeMachineRenderer(r)) continue;

                MeshFilter mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;

                Matrix4x4 toTurn = turntable.worldToLocalMatrix * r.transform.localToWorldMatrix;
                Mesh mesh = mf.sharedMesh;

                if (mesh.isReadable)
                {
                    Vector3[] verts = mesh.vertices;
                    for (int k = 0; k < verts.Length; k++)
                    {
                        Vector3 p = toTurn.MultiplyPoint3x4(verts[k]);
                        float sq = p.x * p.x + p.z * p.z;
                        if (sq > maxSq) maxSq = sq;
                    }
                    continue;
                }

                Vector3[] craftedPos;
                Vector3 craftedOffset;
                if (TryGetCraftedSectionPositions(r, out craftedPos, out craftedOffset))
                {
                    for (int k = 0; k < craftedPos.Length; k++)
                    {
                        Vector3 p = toTurn.MultiplyPoint3x4(craftedPos[k] - craftedOffset);
                        float sq = p.x * p.x + p.z * p.z;
                        if (sq > maxSq) maxSq = sq;
                    }
                    continue;
                }

                Bounds b = mesh.bounds;
                Vector3 c = b.center;
                Vector3 e = b.extents;
                for (int sx = -1; sx <= 1; sx += 2)
                    for (int sy = -1; sy <= 1; sy += 2)
                        for (int sz = -1; sz <= 1; sz += 2)
                        {
                            Vector3 p = toTurn.MultiplyPoint3x4(new Vector3(c.x + sx * e.x, c.y + sy * e.y, c.z + sz * e.z));
                            float sq = p.x * p.x + p.z * p.z;
                            if (sq > maxSq) maxSq = sq;
                        }
            }

            if (maxSq > 0.25f)
                return Mathf.Sqrt(maxSq);

            float halfX = Mathf.Max(Mathf.Abs(fallbackBounds.min.x), Mathf.Abs(fallbackBounds.max.x));
            float halfZ = Mathf.Max(Mathf.Abs(fallbackBounds.min.z), Mathf.Abs(fallbackBounds.max.z));
            return Mathf.Sqrt(halfX * halfX + halfZ * halfZ) * 0.90f;
        }

        void ResetTurntablePose()
        {
            _turntableYaw = DefaultMachineYawDeg;
            _turntableVel = 0f;
            _idleTurnTimer = 0f;
            _autoTurnSpeed = 0f;
            if (_turntableRoot != null)
                _turntableRoot.localRotation = Quaternion.Euler(0f, _turntableYaw, 0f);
        }

        // ================================================================================
        //  UPGRADE PREVIEW BOUNCE & SPARKS
        // ================================================================================

        void RebuildSparkEmitter(LookTier tier)
        {
            if (_upgradeSparks != null)
            {
                DetachAndDestroy(_upgradeSparks.gameObject);
                _upgradeSparks = null;
            }

            if (_sparkSizeCurve == null)
            {
                _sparkSizeCurve = new AnimationCurve(
                    new Keyframe(0f, 1.00f),
                    new Keyframe(0.55f, 0.72f),
                    new Keyframe(1f, 0.12f));
            }
            if (_sparkColorGrad == null)
            {
                _sparkColorGrad = new Gradient();
                _sparkColorGrad.SetKeys(
                    new[]
                    {
                        new GradientColorKey(new Color(1f, 0.98f, 0.85f), 0f),
                        new GradientColorKey(Palette.Gold, 0.45f),
                        new GradientColorKey(new Color(1f, 0.48f, 0.14f), 1f)
                    },
                    new[]
                    {
                        new GradientAlphaKey(1f, 0f),
                        new GradientAlphaKey(0.92f, 0.55f),
                        new GradientAlphaKey(0f, 1f)
                    });
            }

            var go = Build.Empty("UpgradeSparks", _stageRoot.transform, Vector3.zero);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = false;
            main.duration = 0.6f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.44f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 4.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.17f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.96f, 0.76f), Palette.Gold);
            main.gravityModifier = 2.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.useUnscaledTime = true;
            main.playOnAwake = false;
            main.maxParticles = 48;

            var em = ps.emission;
            em.enabled = false;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.24f;

            var sizeLife = ps.sizeOverLifetime;
            sizeLife.enabled = true;
            sizeLife.size = new ParticleSystem.MinMaxCurve(1f, _sparkSizeCurve);

            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            colLife.color = new ParticleSystem.MinMaxGradient(_sparkColorGrad);

            var rend = ps.GetComponent<ParticleSystemRenderer>();
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rend.receiveShadows = false;
            rend.reflectionProbeUsage = ReflectionProbeUsage.Off;
            rend.lightProbeUsage = LightProbeUsage.Off;
            if (tier == LookTier.Classic)
            {
                rend.sharedMaterial = MatFactory.Particle(Palette.Gold);
                rend.renderMode = ParticleSystemRenderMode.Billboard;
            }
            else
            {
                rend.sharedMaterial = MatFactory.ParticleAdditive(FXTextures.SparkStreak);
                rend.renderMode = ParticleSystemRenderMode.Stretch;
                rend.cameraVelocityScale = 0f;
                rend.velocityScale = 0.06f;
                rend.lengthScale = 2.1f;
                rend.maxParticleSize = 0.10f;
            }

            // Keep inactive when idle so Light submits zero transparent particle passes at rest.
            go.SetActive(false);
            _upgradeSparks = ps;
        }

        void EmitUpgradeSparks(Vector3 worldPos)
        {
            if (_upgradeSparks == null) return;
            if (!_upgradeSparks.gameObject.activeSelf)
                _upgradeSparks.gameObject.SetActive(true);
            _upgradeSparks.transform.position = worldPos;
            _upgradeSparks.Emit(_builtTier >= LookTier.Best ? 24 : 16);
        }

        void CollectUpgradeBounceTargets(Transform node, UpgradeKind kind, int step)
        {
            if (node == null || _bounceCount >= MaxBounceTargets) return;

            if (MatchesUpgradePrefix(node.name, kind, step))
            {
                _bounceTargets[_bounceCount] = node;
                _bounceBaseScales[_bounceCount] = node.localScale;
                _bounceCount++;
                return;
            }

            int childCount = node.childCount;
            for (int i = 0; i < childCount && _bounceCount < MaxBounceTargets; i++)
                CollectUpgradeBounceTargets(node.GetChild(i), kind, step);
        }

        static bool MatchesUpgradePrefix(string name, UpgradeKind kind, int step)
        {
            if (string.IsNullOrEmpty(name) || name.Length < 6) return false;
            if (!name.StartsWith("up_", StringComparison.OrdinalIgnoreCase)) return false;

            int secondUnderscore = name.IndexOf('_', 3);
            if (secondUnderscore <= 3 || secondUnderscore + 1 >= name.Length) return false;

            string kindStr = name.Substring(3, secondUnderscore - 3);
            bool kindMatch;
            switch (kind)
            {
                case UpgradeKind.Engine:
                    kindMatch = string.Equals(kindStr, "engine", StringComparison.OrdinalIgnoreCase);
                    break;
                case UpgradeKind.Tyres:
                    kindMatch = string.Equals(kindStr, "tyres", StringComparison.OrdinalIgnoreCase)
                             || string.Equals(kindStr, "tires", StringComparison.OrdinalIgnoreCase);
                    break;
                case UpgradeKind.Springs:
                    kindMatch = string.Equals(kindStr, "springs", StringComparison.OrdinalIgnoreCase);
                    break;
                case UpgradeKind.Body:
                    kindMatch = string.Equals(kindStr, "body", StringComparison.OrdinalIgnoreCase);
                    break;
                default:
                    kindMatch = false;
                    break;
            }
            if (!kindMatch) return false;

            int stepIndex = secondUnderscore + 1;
            int stepDigit = name[stepIndex] - '0';
            if (stepDigit != step) return false;

            int nextIdx = stepIndex + 1;
            return nextIdx == name.Length || name[nextIdx] == '_';
        }

        Vector3 ComputeBounceTargetsWorldCenter()
        {
            Vector3 sum = Vector3.zero;
            int count = 0;
            for (int i = 0; i < _bounceCount; i++)
            {
                Transform t = _bounceTargets[i];
                if (t == null) continue;
                var mr = t.GetComponentInChildren<Renderer>();
                sum += mr != null ? mr.bounds.center : t.position;
                count++;
            }
            if (count == 0)
                return _turntableRoot.TransformPoint(_machineLocalBounds.center);
            return sum / count;
        }

        Vector3 EstimateFallbackSparkWorldPos(UpgradeKind kind)
        {
            Vector3 c = _machineLocalBounds.center;
            Vector3 e = _machineLocalBounds.extents;
            Vector3 local;
            switch (kind)
            {
                case UpgradeKind.Engine:
                    local = new Vector3(c.x, c.y + e.y * 0.25f, c.z - e.z * 0.55f);
                    break;
                case UpgradeKind.Tyres:
                    local = new Vector3(c.x + e.x * 0.65f, _machineLocalBounds.min.y + 0.35f, c.z + e.z * 0.45f);
                    break;
                case UpgradeKind.Springs:
                    local = new Vector3(c.x + e.x * 0.55f, _machineLocalBounds.min.y + 0.52f, c.z - e.z * 0.20f);
                    break;
                default:
                    local = new Vector3(c.x, c.y + e.y * 0.30f, c.z + e.z * 0.30f);
                    break;
            }
            return _turntableRoot.TransformPoint(local);
        }

        /// <summary>A new vehicle was bought: sparks fly over it and the rider cheers.</summary>
        public void Cheer()
        {
            if (!IsVisible || _turntableRoot == null) return;
            Bounds b = _machineLocalBounds;
            EmitUpgradeSparks(_turntableRoot.TransformPoint(new Vector3(b.center.x, b.max.y, b.center.z)));
            _gesture = RiderGesture.FistPump;
            _gestureTimer = 0f;
        }

        void UpdateUpgradeBounce(float dt)
        {
            if (!_bounceActive) return;

            _bounceTimer += dt;
            float u = Mathf.Clamp01(_bounceTimer / BounceDurationSec);
            if (u >= 1f)
            {
                FinishBounceImmediately();
                return;
            }

            float scaleFactor;
            if (_bounceIsRootFallback)
            {
                scaleFactor = 1f + Mathf.Sin(u * Mathf.PI * 2f) * Mathf.Exp(-u * 4.5f) * 0.08f;
            }
            else if (u < 0.18f)
            {
                float k = u / 0.18f;
                float easeOut = 1f - (1f - k) * (1f - k);
                scaleFactor = Mathf.Lerp(0.15f, 1.26f, easeOut);
            }
            else
            {
                float rem = (u - 0.18f) / 0.82f;
                scaleFactor = 1f + Mathf.Cos(rem * Mathf.PI * 2.5f) * Mathf.Exp(-rem * 5.0f) * 0.26f;
            }

            for (int i = 0; i < _bounceCount; i++)
            {
                Transform target = _bounceTargets[i];
                if (target != null)
                    target.localScale = _bounceBaseScales[i] * scaleFactor;
            }
        }

        void FinishBounceImmediately()
        {
            if (!_bounceActive) return;
            _bounceActive = false;
            for (int i = 0; i < _bounceCount; i++)
            {
                Transform target = _bounceTargets[i];
                if (target != null)
                    target.localScale = _bounceBaseScales[i];
            }
            _bounceCount = 0;
        }

        // ================================================================================
        //  STANDING SHOWCASE RIDER (SCULPTED ON ALL TIERS, NO CAPSULE FALLBACK)
        // ================================================================================

        void RebuildRider(string riderId, LookTier tier, bool triggerWave)
        {
            if (_riderRoot != null)
            {
                DetachAndDestroy(_riderRoot.gameObject);
                _riderRoot = null;
            }
            DestroyOwnedMesh(ref _riderBlobMesh);
            _rider = default(RiderRigCache);

            var holder = Build.Empty("ShowcaseRider_" + riderId, _stageRoot.transform, _riderLocalPos).transform;
            holder.localRotation = Quaternion.Euler(0f, RiderFacingYawDeg, 0f);

            RiderRig rig = CreateStandingShowcaseRider(holder, riderId, tier);
            if (rig == null)
            {
                DetachAndDestroy(holder.gameObject);
                _gesture = RiderGesture.None;
                _gestureTimer = 0f;
                return;
            }

            _riderRoot = holder;
            var state = new RiderState { Vehicle = VehicleType.Car };
            rig.SetState(in state);
            CacheRiderBones(rig);
            ConfigureRenderersForTier(_riderRoot.gameObject, tier);

            if (tier == LookTier.Classic)
                RebuildRiderBlobShadow();

            _waveBlend = 0f;
            _fistBlend = 0f;
            _curHeadYaw = 0f;
            _curHeadPitch = 0f;
            _curHeadRoll = 0f;
            _curChestYaw = 0f;
            _curChestPitch = 0f;
            _curChestRoll = 0f;

            if (triggerWave)
            {
                _gesture = RiderGesture.Wave;
                _gestureTimer = 0f;
                _gazeAtCamera = true;
                _gazeCycleTimer = 3.2f;
            }
            else
            {
                _gesture = RiderGesture.None;
                _gestureTimer = 0f;
            }
        }

        /// <summary>
        /// Loads the sculpted standing rider from <see cref="RiderCatalog"/>. On Light tier,
        /// prefers <c>_lo</c> if it contains a valid standing skeleton and otherwise loads <c>_hi</c>.
        /// Returns null when assets are genuinely missing so no placeholder figure is ever shown.
        /// </summary>
        static RiderRig CreateStandingShowcaseRider(Transform parent, string riderId, LookTier tier)
        {
            bool isLight = tier == LookTier.Classic;
            if (isLight)
            {
                RiderRig lo = TryCreateStandingShowcaseRig(parent, riderId, hi: false, isLight: true);
                if (lo != null) return lo;
                return TryCreateStandingShowcaseRig(parent, riderId, hi: true, isLight: true);
            }

            bool preferHi = tier >= LookTier.Balanced;
            RiderRig primary = TryCreateStandingShowcaseRig(parent, riderId, hi: preferHi, isLight: false);
            if (primary != null) return primary;
            return TryCreateStandingShowcaseRig(parent, riderId, hi: !preferHi, isLight: false);
        }

        static RiderRig TryCreateStandingShowcaseRig(Transform parent, string riderId, bool hi, bool isLight)
        {
            CraftedAsset asset = isLight
                ? CraftedAsset.Load(RiderCatalog.AssetName(riderId, hi))
                : RiderCatalog.LoadAsset(riderId, hi);
            if (asset == null) return null;

            var rigGo = Build.Empty("RiderRig", parent, Vector3.zero);
            var rig = rigGo.AddComponent<RiderRig>();
            if (!rig.Init(asset, RiderCatalog.SectionsForShowcase(), Color.white, !isLight))
            {
                DetachAndDestroy(rigGo);
                return null;
            }

            if (rig.HipsBone == null
                || rig.GetBone("upArmL") == null || rig.GetBone("upArmR") == null
                || rig.GetBone("thighL") == null || rig.GetBone("shinL") == null || rig.GetBone("footL") == null
                || rig.GetBone("thighR") == null || rig.GetBone("shinR") == null || rig.GetBone("footR") == null)
            {
                DetachAndDestroy(rigGo);
                return null;
            }

            return rig;
        }

        void RebuildRiderBlobShadow()
        {
            DestroyOwnedMesh(ref _riderBlobMesh);
            if (_riderRoot == null) return;

            var verts = new List<Vector3>(12);
            var norms = new List<Vector3>(12);
            var uvs = new List<Vector2>(12);
            var cols = new List<Color32>(12);
            var tris = new List<int>(18);

            float footLX = _rider.FootLBindLocal.x - 0.042f;
            float footLZ = _rider.FootLBindLocal.z + 0.098f;
            float footRX = _rider.FootRBindLocal.x + 0.010f;
            float footRZ = _rider.FootRBindLocal.z - 0.010f;
            float midX = 0.5f * (footLX + footRX);
            float midZ = 0.5f * (footLZ + footRZ);

            AddBlobQuad(verts, norms, uvs, cols, tris, midX, 0.007f, midZ, 0.86f, 0.82f, 0.64f);
            AddBlobQuad(verts, norms, uvs, cols, tris, footLX, 0.010f, footLZ, 0.34f, 0.44f, 1.00f);
            AddBlobQuad(verts, norms, uvs, cols, tris, footRX, 0.010f, footRZ, 0.34f, 0.44f, 1.00f);

            _riderBlobMesh = FinishBlobMesh("GarageRiderBlobShadow", verts, norms, uvs, cols, tris);
            var blobGo = Build.MeshObject("RiderBlobShadow", _riderRoot, _riderBlobMesh, LightBlobMaterial(), false);
            ConfigureRenderersForTier(blobGo, _builtTier);
        }

        void CacheRiderBones(RiderRig rig)
        {
            _rider.Rig = rig;
            _rider.Hips = rig.HipsBone;
            _rider.Spine = rig.GetBone("spine");
            _rider.Chest = rig.GetBone("chest");
            _rider.Neck = rig.GetBone("neck");
            _rider.Head = rig.HeadBone;
            _rider.ClavL = rig.GetBone("clavL");
            _rider.ClavR = rig.GetBone("clavR");

            Transform upArmL = rig.GetBone("upArmL");
            Transform foreArmL = rig.GetBone("foreArmL");
            Transform handL = rig.GetBone("handL");
            Transform upArmR = rig.GetBone("upArmR");
            Transform foreArmR = rig.GetBone("foreArmR");
            Transform handR = rig.GetBone("handR");

            Transform thighL = rig.GetBone("thighL");
            Transform shinL = rig.GetBone("shinL");
            Transform footL = rig.GetBone("footL");
            Transform thighR = rig.GetBone("thighR");
            Transform shinR = rig.GetBone("shinR");
            Transform footR = rig.GetBone("footR");

            _rider.ArmL = CaptureLimb(upArmL, foreArmL, handL);
            _rider.ArmR = CaptureLimb(upArmR, foreArmR, handR);
            _rider.LegL = CaptureLimb(thighL, shinL, footL);
            _rider.LegR = CaptureLimb(thighR, shinR, footR);

            Transform rigSpace = rig.transform;
            _rider.HipsBindLocal = _rider.Hips != null ? _rider.Hips.localPosition : new Vector3(0f, 0.92f, 0f);
            _rider.FootLBindLocal = footL != null ? rigSpace.InverseTransformPoint(footL.position) : new Vector3(-0.13f, 0.09f, 0f);
            _rider.FootRBindLocal = footR != null ? rigSpace.InverseTransformPoint(footR.position) : new Vector3( 0.13f, 0.09f, 0f);
        }

        static LimbChain CaptureLimb(Transform upper, Transform lower, Transform end)
        {
            var chain = new LimbChain { Upper = upper, Lower = lower, End = end };
            if (upper == null || lower == null || end == null) return chain;

            Vector3 uVec = lower.localPosition;
            Vector3 lVec = end.localPosition;
            float uLen = uVec.magnitude;
            float lLen = lVec.magnitude;
            if (uLen < 0.04f || lLen < 0.04f) return chain;

            chain.UpperLen = uLen;
            chain.LowerLen = lLen;
            chain.UpperAxis = uVec / uLen;
            chain.LowerAxis = lVec / lLen;
            chain.Valid = true;
            return chain;
        }

        // ================================================================================
        //  RUNTIME ANIMATION (TURNTABLE, BOUNCE, BLENDED RIDER OVERLAY, ASPECT FIT)
        // ================================================================================

        void Update()
        {
            if (!IsVisible) return;

            float udt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
            _animTime += udt;

            UpdateTurntable(udt);
            UpdateUpgradeBounce(udt);
            UpdateRiderTimers(udt);

            if (_upgradeSparks != null && _upgradeSparks.gameObject.activeSelf && !_upgradeSparks.IsAlive(true))
                _upgradeSparks.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            if (!IsVisible) return;

            float udt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);

            // Re-fit projection cleanly if the Game View or screen orientation changes aspect ratio.
            if (_cameraBound && _boundCamera != null)
            {
                float curAspect = ResolveCameraAspect(_boundCamera);
                if (Mathf.Abs(curAspect - _framedAspect) > 0.004f || Mathf.Abs(SafeBottom() - _framedSafeBottom) > 0.002f)
                {
                    ComputeFraming(curAspect);
                    ApplyCameraPoseToBound();
                }
            }

            if (_riderRoot != null && _rider.Rig != null && _rider.Rig.IsInitialized)
                ApplyCraftedRiderPose(udt);
        }

        void UpdateTurntable(float dt)
        {
            if (_turnedThisFrame)
            {
                _turnedThisFrame = false;
                return;
            }

            _idleTurnTimer += dt;

            if (Mathf.Abs(_turntableVel) > 0.01f)
            {
                _turntableYaw = Mathf.Repeat(_turntableYaw + _turntableVel * dt, 360f);
                _turntableVel *= Mathf.Exp(-InertiaDampRate * dt);
                if (Mathf.Abs(_turntableVel) < 0.15f)
                    _turntableVel = 0f;
                else if (Mathf.Abs(_turntableVel) > 18f && _lookAtMachineTimer < 0.55f)
                    _lookAtMachineTimer = 0.55f;
            }

            float targetAuto = _idleTurnTimer >= AutoTurnDelaySec ? AutoTurnDegPerSec : 0f;
            _autoTurnSpeed = Mathf.MoveTowards(_autoTurnSpeed, targetAuto, 9.0f * dt);
            if (_autoTurnSpeed > 0.001f)
                _turntableYaw = Mathf.Repeat(_turntableYaw + _autoTurnSpeed * dt, 360f);

            if (_turntableRoot != null)
                _turntableRoot.localRotation = Quaternion.Euler(0f, _turntableYaw, 0f);
        }

        void UpdateRiderTimers(float dt)
        {
            if (_lookAtMachineTimer > 0f)
                _lookAtMachineTimer = Mathf.Max(0f, _lookAtMachineTimer - dt);

            _gazeCycleTimer -= dt;
            if (_gazeCycleTimer <= 0f)
            {
                _gazeAtCamera = !_gazeAtCamera;
                float vary = 0.5f + 0.5f * Mathf.Sin(_animTime * 0.73f);
                _gazeCycleTimer = _gazeAtCamera
                    ? Mathf.Lerp(2.4f, 3.6f, vary)
                    : Mathf.Lerp(3.0f, 4.6f, vary);
            }

            float targetWave = 0f;
            float targetFist = 0f;

            if (_gesture == RiderGesture.Wave)
            {
                _gestureTimer += dt;
                if (_gestureTimer >= WaveDurationSec)
                {
                    _gesture = RiderGesture.None;
                }
                else
                {
                    float fadeIn = Mathf.Clamp01(_gestureTimer / 0.24f);
                    float fadeOut = Mathf.Clamp01((WaveDurationSec - _gestureTimer) / 0.34f);
                    targetWave = SmoothStep01(Mathf.Min(fadeIn, fadeOut));
                }
            }
            else if (_gesture == RiderGesture.FistPump)
            {
                _gestureTimer += dt;
                if (_gestureTimer >= FistDurationSec)
                {
                    _gesture = RiderGesture.None;
                }
                else
                {
                    float fadeIn = Mathf.Clamp01(_gestureTimer / 0.16f);
                    float fadeOut = Mathf.Clamp01((FistDurationSec - _gestureTimer) / 0.34f);
                    targetFist = SmoothStep01(Mathf.Min(fadeIn, fadeOut));
                }
            }

            float waveRate = targetWave > _waveBlend ? 10f : 6.5f;
            float fistRate = targetFist > _fistBlend ? 12f : 6.5f;
            _waveBlend = Mathf.Lerp(_waveBlend, targetWave, 1f - Mathf.Exp(-waveRate * dt));
            _fistBlend = Mathf.Lerp(_fistBlend, targetFist, 1f - Mathf.Exp(-fistRate * dt));
            if (_waveBlend < 0.0005f) _waveBlend = 0f;
            if (_fistBlend < 0.0005f) _fistBlend = 0f;
        }

        void ComputeDesiredLookAngles(out float headYaw, out float headPitch, out float headRoll,
                                      out float chestYaw, out float chestPitch)
        {
            float t = _animTime;
            float breath = Mathf.Sin(t * 2.05f);

            float camYaw = -3f + Mathf.Sin(t * 0.55f) * 3.5f;
            float camPitch = -2f + Mathf.Sin(t * 0.38f) * 1.5f;

            float machYaw = -34f + Mathf.Sin(t * 0.9f) * 4f;
            float machPitch = 5f + Mathf.Sin(t * 0.6f) * 2f;

            if (_waveBlend > 0.15f)
            {
                float wave = Mathf.Sin(_gestureTimer * 9.6f);
                headYaw = camYaw;
                headPitch = -4f + Mathf.Sin(_gestureTimer * 4.8f) * 2.5f;
                headRoll = -wave * 5.5f * _waveBlend;
                chestYaw = 2f;
                chestPitch = -2.5f + breath * 1.2f;
            }
            else if (_fistBlend > 0.15f)
            {
                float pump = Mathf.Sin(_gestureTimer * 11.2f);
                headYaw = Mathf.Lerp(camYaw, -18f, 0.55f);
                headPitch = -6f + pump * 3.5f;
                headRoll = 4f * _fistBlend;
                chestYaw = -8f * _fistBlend;
                chestPitch = -4.5f + pump * 2.2f;
            }
            else if (_lookAtMachineTimer > 0f)
            {
                headYaw = machYaw;
                headPitch = machPitch;
                headRoll = -2.5f;
                chestYaw = -13f;
                chestPitch = 1.5f + breath * 1.2f;
            }
            else if (_gazeAtCamera)
            {
                headYaw = camYaw;
                headPitch = camPitch;
                headRoll = Mathf.Sin(t * 0.42f) * 2.0f;
                chestYaw = 0f;
                chestPitch = breath * 1.5f;
            }
            else
            {
                headYaw = -22f + Mathf.Sin(t * 0.65f) * 5f;
                headPitch = 2.5f + Mathf.Sin(t * 0.45f) * 1.8f;
                headRoll = -1.5f;
                chestYaw = -6f;
                chestPitch = breath * 1.5f;
            }
        }

        void ApplyCraftedRiderPose(float dt)
        {
            Transform rigSpace = _rider.Rig.transform;
            float scale = Mathf.Max(0.1f, Mathf.Abs(rigSpace.lossyScale.y));
            float t = _animTime;
            float breath = Mathf.Sin(t * 2.05f);
            float sway = Mathf.Sin(t * 0.85f);

            float targetHeadYaw, targetHeadPitch, targetHeadRoll, targetChestYaw, targetChestPitch;
            ComputeDesiredLookAngles(out targetHeadYaw, out targetHeadPitch, out targetHeadRoll,
                out targetChestYaw, out targetChestPitch);

            float lookSmooth = 1f - Mathf.Exp(-6.8f * dt);
            _curHeadYaw = Mathf.Lerp(_curHeadYaw, targetHeadYaw, lookSmooth);
            _curHeadPitch = Mathf.Lerp(_curHeadPitch, targetHeadPitch, lookSmooth);
            _curHeadRoll = Mathf.Lerp(_curHeadRoll, targetHeadRoll, lookSmooth);
            _curChestYaw = Mathf.Lerp(_curChestYaw, targetChestYaw, lookSmooth);
            _curChestPitch = Mathf.Lerp(_curChestPitch, targetChestPitch, lookSmooth);
            float targetChestRoll = _builtReal
                ? (-3.8f - sway * 0.6f + _fistBlend * 3.0f)
                : (-4.8f - sway * 0.9f + _fistBlend * 3.5f);
            _curChestRoll = Mathf.Lerp(_curChestRoll, targetChestRoll, lookSmooth);

            // 1. Contrapposto weight shift onto right leg (+X in rider space) + breathing.
            // Keep the classic cartoon stance untouched when real look is off.
            float legLen = _rider.LegR.Valid ? (_rider.LegR.UpperLen + _rider.LegR.LowerLen) : 0.78f;
            float baseHipDrop = -Mathf.Clamp(legLen * (_builtReal ? 0.032f : 0.038f), 0.020f, 0.044f);
            float hipShiftX = _builtReal ? (0.044f + sway * 0.006f) : (0.054f + sway * 0.008f);
            float hipDropY = baseHipDrop + breath * (_builtReal ? 0.004f : 0.006f) + _fistBlend * 0.012f;
            float hipShiftZ = 0.008f;
            float hipRoll = _builtReal ? (4.2f + sway * 0.6f) : (5.2f + sway * 0.8f);

            if (_rider.Hips != null)
            {
                _rider.Hips.localPosition = _rider.HipsBindLocal + new Vector3(hipShiftX, hipDropY, hipShiftZ);
                _rider.Hips.localRotation = Quaternion.Euler(1.5f, -4.0f, hipRoll);
            }

            // 2. Spine & chest counter-balance + breathing + gentle turn towards machine.
            if (_rider.Spine != null)
            {
                _rider.Spine.localRotation = Quaternion.Euler(
                    _curChestPitch * 0.45f,
                    _curChestYaw * 0.40f,
                    _curChestRoll * 0.45f);
            }
            if (_rider.Chest != null)
            {
                _rider.Chest.localRotation = Quaternion.Euler(
                    _curChestPitch * 0.55f,
                    _curChestYaw * 0.60f,
                    _curChestRoll * 0.55f);
            }

            if (_rider.ClavL != null)
                _rider.ClavL.localRotation = Quaternion.Euler(0f, 0f, breath * (_builtReal ? 0.9f : 1.4f) - (_builtReal ? 3.2f : 2.5f));
            if (_rider.ClavR != null)
            {
                float rLift = _waveBlend * 14f + _fistBlend * 12f;
                _rider.ClavR.localRotation = Quaternion.Euler(-_fistBlend * 6f, 0f, -breath * (_builtReal ? 0.9f : 1.4f) + 2.5f + rLift);
            }

            // 3. Neck & head gaze.
            Quaternion chestWorldRot = _rider.Chest != null
                ? _rider.Chest.rotation
                : (_rider.Hips != null ? _rider.Hips.rotation : rigSpace.rotation);
            Quaternion desiredHeadWorld = rigSpace.rotation * Quaternion.Euler(_curHeadPitch, _curHeadYaw, _curHeadRoll);
            if (_rider.Neck != null)
                _rider.Neck.rotation = Quaternion.Slerp(chestWorldRot, desiredHeadWorld, 0.45f);
            if (_rider.Head != null)
                _rider.Head.rotation = desiredHeadWorld;

            // 4. Two-bone Leg IK: both boots flat on y = 0, weight on right leg, left knee relaxed.
            if (_rider.LegR.Valid)
            {
                Vector3 footRTarget = rigSpace.TransformPoint(new Vector3(
                    _rider.FootRBindLocal.x + 0.01f,
                    _rider.FootRBindLocal.y,
                    _rider.FootRBindLocal.z - 0.01f));
                Vector3 kneeRPole = rigSpace.TransformDirection(new Vector3(0.14f, 0.05f, 1.00f).normalized);
                SolveTwoBoneLimb(in _rider.LegR, footRTarget, kneeRPole, scale);
                _rider.LegR.End.rotation = rigSpace.rotation * Quaternion.Euler(0f, 8f, 0f);
            }

            if (_rider.LegL.Valid)
            {
                Vector3 footLTarget = rigSpace.TransformPoint(new Vector3(
                    _rider.FootLBindLocal.x - (_builtReal ? 0.052f : 0.042f),
                    _rider.FootLBindLocal.y,
                    _rider.FootLBindLocal.z + (_builtReal ? 0.112f : 0.098f)));
                Vector3 kneeLPole = rigSpace.TransformDirection(new Vector3(-0.22f, 0.08f, 1.00f).normalized);
                SolveTwoBoneLimb(in _rider.LegL, footLTarget, kneeLPole, scale);
                _rider.LegL.End.rotation = rigSpace.rotation * Quaternion.Euler(0f, -16f, 0f);
            }

            // 5. Two-bone Arm IK: relaxed idle arms blended smoothly into Wave or Happy Fist.
            Vector3 right = rigSpace.right;
            Vector3 up = rigSpace.up;
            Vector3 fwd = rigSpace.forward;

            if (_rider.ArmL.Valid)
            {
                float reachL = (_rider.ArmL.UpperLen + _rider.ArmL.LowerLen) * scale;
                Vector3 shL = _rider.ArmL.Upper.position;
                Vector3 idleHandL = _builtReal
                    ? shL - right * (0.11f * reachL) - up * ((0.875f - breath * 0.010f) * reachL) + fwd * (0.11f * reachL)
                    : shL - right * (0.15f * reachL) - up * ((0.90f - breath * 0.015f) * reachL) + fwd * (0.14f * reachL);
                Vector3 fistHandL = shL
                    - right * (0.18f * reachL)
                    - up * (0.76f * reachL)
                    + fwd * (0.28f * reachL);
                Vector3 targetL = Vector3.Lerp(idleHandL, fistHandL, _fistBlend);
                Vector3 poleL = _builtReal
                    ? (-right * 0.44f - up * 0.34f - fwd * 0.83f).normalized
                    : (-right * 0.72f - up * 0.25f - fwd * 0.65f).normalized;
                SolveTwoBoneLimb(in _rider.ArmL, targetL, poleL, scale);
            }

            if (_rider.ArmR.Valid)
            {
                float reachR = (_rider.ArmR.UpperLen + _rider.ArmR.LowerLen) * scale;
                Vector3 shR = _rider.ArmR.Upper.position;

                Vector3 idleHandR = _builtReal
                    ? shR + right * (0.09f * reachR) - up * ((0.885f - breath * 0.010f) * reachR) + fwd * (0.10f * reachR)
                    : shR + right * (0.14f * reachR) - up * ((0.91f - breath * 0.015f) * reachR) + fwd * (0.13f * reachR);
                Vector3 idlePoleR = _builtReal
                    ? (right * 0.42f - up * 0.34f - fwd * 0.84f).normalized
                    : (right * 0.72f - up * 0.25f - fwd * 0.65f).normalized;

                float waveOsc = Mathf.Sin(_gestureTimer * 9.6f);
                Vector3 waveHandR = shR
                    + right * ((0.44f + 0.24f * waveOsc) * reachR)
                    + up * ((0.52f - 0.04f * waveOsc * waveOsc) * reachR)
                    + fwd * (0.28f * reachR);
                Vector3 wavePoleR = (right * 0.78f - up * 0.56f - fwd * 0.26f).normalized;

                float fistOsc = Mathf.Sin(_gestureTimer * 11.2f);
                Vector3 fistHandR = shR
                    + right * (0.16f * reachR)
                    + up * ((0.22f + 0.20f * fistOsc) * reachR)
                    + fwd * (0.56f * reachR);
                Vector3 fistPoleR = (right * 0.65f - up * 0.72f - fwd * 0.22f).normalized;

                Vector3 handR = idleHandR;
                Vector3 poleR = idlePoleR;
                if (_waveBlend > 0.001f)
                {
                    handR = Vector3.Lerp(handR, waveHandR, _waveBlend);
                    poleR = Vector3.Slerp(poleR, wavePoleR, _waveBlend);
                }
                if (_fistBlend > 0.001f)
                {
                    handR = Vector3.Lerp(handR, fistHandR, _fistBlend);
                    poleR = Vector3.Slerp(poleR, fistPoleR, _fistBlend);
                }

                SolveTwoBoneLimb(in _rider.ArmR, handR, poleR, scale);
            }
        }

        static void SolveTwoBoneLimb(in LimbChain limb, Vector3 targetWorldPos, Vector3 poleWorldDir, float scale)
        {
            if (!limb.Valid || limb.Upper == null || limb.Lower == null) return;

            float l1 = limb.UpperLen * scale;
            float l2 = limb.LowerLen * scale;
            if (l1 < 1e-4f || l2 < 1e-4f) return;

            Vector3 a = limb.Upper.position;
            Vector3 toTarget = targetWorldPos - a;
            float dist = toTarget.magnitude;

            float maxReach = (l1 + l2) * 0.992f;
            float minReach = Mathf.Max(Mathf.Abs(l1 - l2) * 1.04f, 0.03f * scale);

            Vector3 dir;
            if (dist < 1e-5f)
            {
                dir = poleWorldDir.sqrMagnitude > 1e-5f ? poleWorldDir.normalized : Vector3.down;
                dist = minReach;
            }
            else
            {
                dir = toTarget / dist;
                dist = Mathf.Clamp(dist, minReach, maxReach);
            }

            Vector3 bend = poleWorldDir - dir * Vector3.Dot(poleWorldDir, dir);
            if (bend.sqrMagnitude < 1e-6f)
            {
                Vector3 fb = Mathf.Abs(dir.y) < 0.9f ? Vector3.down : Vector3.right;
                bend = Vector3.Cross(dir, fb);
            }
            bend.Normalize();

            float cosA = Mathf.Clamp((l1 * l1 + dist * dist - l2 * l2) / (2f * l1 * dist), -1f, 1f);
            float sinA = Mathf.Sqrt(Mathf.Max(0f, 1f - cosA * cosA));

            Vector3 upperDir = (dir * cosA + bend * sinA).normalized;
            Vector3 midPos = a + upperDir * l1;
            Vector3 endPos = a + dir * dist;
            Vector3 lowerVec = endPos - midPos;
            Vector3 lowerDir = lowerVec.sqrMagnitude > 1e-8f ? lowerVec.normalized : upperDir;

            Vector3 curUpperDir = limb.Upper.TransformDirection(limb.UpperAxis);
            if (curUpperDir.sqrMagnitude > 1e-6f)
                limb.Upper.rotation = Quaternion.FromToRotation(curUpperDir.normalized, upperDir) * limb.Upper.rotation;

            Vector3 curLowerDir = limb.Lower.TransformDirection(limb.LowerAxis);
            if (curLowerDir.sqrMagnitude > 1e-6f)
                limb.Lower.rotation = Quaternion.FromToRotation(curLowerDir.normalized, lowerDir) * limb.Lower.rotation;
        }

        static float SmoothStep01(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        // ================================================================================
        //  360-DEGREE ASPECT-AWARE CAMERA FRAMING & LENS SHIFT (4:3 TO 21:9, ALL MACHINES)
        // ================================================================================

        static void ComputeUiSafeCorridorX(bool isMenu, float safeAspect, out float uMin, out float uMax)
        {
            // Mirrors UiKit.CreateCanvas (1280x720, ScreenMatchMode.Expand) + MenuScreens / MenuScreens.Garage.
            float canvasW = safeAspect >= (16f / 9f) ? (720f * safeAspect) : 1280f;
            float canvasH = safeAspect >= (16f / 9f) ? 720f : (1280f / safeAspect);
            bool wide = canvasW >= 1420f;

            if (isMenu)
            {
                float leftMargin = wide ? 44f : 32f;
                float stackW = wide ? 520f : Mathf.Clamp(canvasW * 0.37f, 436f, 480f);
                float leftStackRight = leftMargin + stackW;
                uMin = Mathf.Clamp((leftStackRight + 24f) / canvasW, 0.390f, 0.460f);
                uMax = 0.960f;
                return;
            }

            float margin = wide ? 32f : 24f;
            float upgW = wide ? 432f : Mathf.Clamp(canvasW * 0.315f, 386f, 408f);
            float riderSize = Mathf.Clamp(Mathf.Floor((canvasH - 144f - 48f) / 5f), 84f, 104f);
            float riderRightEdge = margin + riderSize;
            float cardsLeft = canvasW - margin - upgW;

            // Keep generous clearance from both the left rider column/name and the right upgrade cards.
            float leftPad = Mathf.Lerp(50f, 120f, Mathf.InverseLerp(1280f, 1600f, canvasW));
            uMin = Mathf.Clamp((riderRightEdge + leftPad) / canvasW, 0.135f, 0.175f);
            uMax = Mathf.Clamp((cardsLeft - 32f) / canvasW, 0.560f, 0.720f);
        }

        /// <summary>Height of the strip at the lower edge that belongs to the phone (home bar), as a part of the screen.</summary>
        static float SafeBottom()
        {
            float h = UnityEngine.Screen.height;
            return h > 0f ? Mathf.Clamp(UnityEngine.Screen.safeArea.yMin / h, 0f, 0.12f) : 0f;
        }

        void ComputeFraming(float aspect)
        {
            float safeAspect = Mathf.Clamp(aspect, 0.8f, 3.0f);
            _framedAspect = safeAspect;
            _framedSafeBottom = SafeBottom();

            bool isMenu = _scene == Scene.Menu;
            bool hasRider = _riderRoot != null;
            float pitchDeg = isMenu ? MenuPitchDeg : GaragePitchDeg;
            Quaternion camRot = Quaternion.Euler(pitchDeg, 0f, 0f);
            Vector3 camRight = camRot * Vector3.right;
            Vector3 camUp = camRot * Vector3.up;
            Vector3 camFwd = camRot * Vector3.forward;

            if (hasRider)
                BuildRiderFitCorners();

            Vector3 focusLocal = new Vector3(0f, Mathf.Clamp(_machineLocalBounds.center.y, 0.62f, 1.15f), 0f);
            Vector3 floorAnchorLocal = new Vector3(0f, 0f, -_machineFloorContactRadius);

            float uMin, uMax;
            ComputeUiSafeCorridorX(isMenu, safeAspect, out uMin, out uMax);
            float maxCombinedW = (uMax - uMin) * 2f;
            float maxMachineW = isMenu ? Mathf.Min(maxCombinedW, 0.455f * 2f) : maxCombinedW;

            // The garage stands above its paint bar and vehicle plate (same canvas as in ComputeUiSafeCorridorX).
            float canvasH = safeAspect >= (16f / 9f) ? 720f : (1280f / safeAspect);
            // The plates stand on the lower edge of the safe area (home bar of an iPhone).
            float plates = _framedSafeBottom + MenuScreens.GarageBottomUi / canvasH;
            float vWheelTarget = isMenu ? 0.340f : plates + 0.045f;
            float vRiderHeadMax = isMenu ? 0.940f : 0.880f;
            float vMachineTopMax = isMenu ? 0.885f : 0.875f;
            float vBottomMin = isMenu ? 0.275f : plates + 0.020f;

            float ndcMinX = 2f * uMin - 1f;
            float ndcMaxX = 2f * uMax - 1f;
            float ndcWheelY = 2f * vWheelTarget - 1f;
            float ndcRiderHeadMaxY = 2f * vRiderHeadMax - 1f;
            float ndcMachTopMaxY = 2f * vMachineTopMax - 1f;
            float ndcBottomMinY = 2f * vBottomMin - 1f;

            float allowRiderTotalH = Mathf.Max(0.20f, ndcRiderHeadMaxY - ndcBottomMinY);
            float allowMachTotalH = Mathf.Max(0.20f, ndcMachTopMaxY - ndcBottomMinY);
            float allowRiderAbove = Mathf.Max(0.20f, ndcRiderHeadMaxY - ndcWheelY);
            float allowMachAbove = Mathf.Max(0.20f, ndcMachTopMaxY - ndcWheelY);

            float tanHalfV = Mathf.Tan(StageCameraFov * 0.5f * Mathf.Deg2Rad);
            float tanHalfH = tanHalfV * safeAspect;

            float minSafeDist = Mathf.Max(2.9f, _machineSpinRadius * 1.35f);
            if (hasRider)
                minSafeDist = Mathf.Max(minSafeDist, -_riderLocalPos.z + 1.85f);

            float dist = Mathf.Max(5.4f, minSafeDist);
            float mPxMin = 0f, mPxMax = 0f, mPyMin = 0f, mPyMax = 0f;
            float rPxMin = 0f, rPxMax = 0f, rPyMin = 0f, rPyMax = 0f;
            float pyWheelAnchor = 0f;

            for (int iter = 0; iter < 8; iter++)
            {
                Vector3 camLocal = focusLocal - camFwd * dist;
                EvaluateProjectedBounds360(camLocal, camRight, camUp, camFwd, tanHalfH, tanHalfV,
                    floorAnchorLocal, hasRider,
                    out mPxMin, out mPxMax, out mPyMin, out mPyMax,
                    out rPxMin, out rPxMax, out rPyMin, out rPyMax,
                    out pyWheelAnchor);

                float cPxMin = hasRider ? Mathf.Min(mPxMin, rPxMin) : mPxMin;
                float cPxMax = hasRider ? Mathf.Max(mPxMax, rPxMax) : mPxMax;
                float cPyMin = hasRider ? Mathf.Min(mPyMin, rPyMin) : mPyMin;

                float ratioCombinedW = (cPxMax - cPxMin) / maxCombinedW;
                float ratioMachineW = (mPxMax - mPxMin) / maxMachineW;
                float ratioMachH = (mPyMax - cPyMin) / allowMachTotalH;
                float ratioMachAbove = (mPyMax - pyWheelAnchor) / allowMachAbove;

                float ratioH = Mathf.Max(ratioMachH, ratioMachAbove);
                if (hasRider)
                {
                    float ratioRiderH = (rPyMax - cPyMin) / allowRiderTotalH;
                    float ratioRiderAbove = (rPyMax - pyWheelAnchor) / allowRiderAbove;
                    ratioH = Mathf.Max(ratioH, Mathf.Max(ratioRiderH, ratioRiderAbove));
                }

                float ratio = Mathf.Max(Mathf.Max(ratioCombinedW, ratioMachineW), ratioH);
                dist = Mathf.Clamp(dist * Mathf.Clamp(ratio, 0.55f, 1.85f), minSafeDist, 24f);
            }

            Vector3 finalCamLocal = focusLocal - camFwd * dist;
            EvaluateProjectedBounds360(finalCamLocal, camRight, camUp, camFwd, tanHalfH, tanHalfV,
                floorAnchorLocal, hasRider,
                out mPxMin, out mPxMax, out mPyMin, out mPyMax,
                out rPxMin, out rPxMax, out rPyMin, out rPyMax,
                out pyWheelAnchor);

            float combPxMin = hasRider ? Mathf.Min(mPxMin, rPxMin) : mPxMin;
            float combPxMax = hasRider ? Mathf.Max(mPxMax, rPxMax) : mPxMax;
            float combPyMin = hasRider ? Mathf.Min(mPyMin, rPyMin) : mPyMin;

            // Horizontal lens shift:
            // - Menu: aim machine centre at x = 70% while keeping rider & 360-deg machine in [uMin..uMax].
            // - Garage: centre 360-deg machine + rider cleanly inside [uMin..uMax] between portraits & cards.
            float minShiftX = ndcMinX - combPxMin;
            float maxShiftX = ndcMaxX - combPxMax;
            float shiftX;
            if (isMenu)
            {
                float mCenterPx = 0.5f * (mPxMin + mPxMax);
                float desiredShiftX = (2f * 0.70f - 1f) - mCenterPx;
                shiftX = minShiftX <= maxShiftX
                    ? Mathf.Clamp(desiredShiftX, minShiftX, maxShiftX)
                    : 0.5f * (minShiftX + maxShiftX);
            }
            else
            {
                float targetCenterNdc = 0.5f * (ndcMinX + ndcMaxX);
                float desiredShiftX = targetCenterNdc - 0.5f * (combPxMin + combPxMax);
                shiftX = minShiftX <= maxShiftX
                    ? Mathf.Clamp(desiredShiftX, minShiftX, maxShiftX)
                    : 0.5f * (minShiftX + maxShiftX);
            }

            // Vertical lens shift: pin wheel floor contact just above the plates (Garage) or to 66% (Menu) from top,
            // clamped so head/roof never clips top UI and feet/wheels never drop behind bottom UI.
            float shiftY = ndcWheelY - pyWheelAnchor;
            float maxShiftY = hasRider
                ? Mathf.Min(ndcRiderHeadMaxY - rPyMax, ndcMachTopMaxY - mPyMax)
                : (ndcMachTopMaxY - mPyMax);
            float minShiftY = ndcBottomMinY - combPyMin;
            if (minShiftY <= maxShiftY)
                shiftY = Mathf.Clamp(shiftY, minShiftY, maxShiftY);
            else
                shiftY = 0.5f * (minShiftY + maxShiftY);

            CameraPose = new Pose(StageOrigin + finalCamLocal, camRot);

            float nearClip = _boundCamera != null ? Mathf.Max(0.05f, _boundCamera.nearClipPlane) : 0.2f;
            float farClip = _boundCamera != null ? Mathf.Max(nearClip + 10f, _boundCamera.farClipPlane) : 600f;
            Matrix4x4 proj = Matrix4x4.Perspective(StageCameraFov, safeAspect, nearClip, farClip);
            // OpenGL projection convention: ndc = m00*(x/d) - m02 -> m02 = -shiftX, m12 = -shiftY.
            proj.m02 = -shiftX;
            proj.m12 = -shiftY;
            _cameraProjection = proj;
            _hasProjection = true;
        }

        void BuildRiderFitCorners()
        {
            // Full standing rider envelope: feet at y = 0, top of hair/head at y = 1.76 m.
            Vector3 rc = _riderLocalPos + new Vector3(0f, 0.88f, 0f);
            Vector3 re = new Vector3(0.24f, 0.88f, 0.10f);
            int idx = 0;
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                        _riderFitPoints[idx++] = new Vector3(rc.x + sx * re.x, rc.y + sy * re.y, rc.z + sz * re.z);
        }

        void EvaluateProjectedBounds360(
            Vector3 camLocal, Vector3 camRight, Vector3 camUp, Vector3 camFwd,
            float tanHalfH, float tanHalfV,
            Vector3 floorAnchorLocal, bool hasRider,
            out float mPxMin, out float mPxMax, out float mPyMin, out float mPyMax,
            out float rPxMin, out float rPxMax, out float rPyMin, out float rPyMax,
            out float pyWheelAnchor)
        {
            mPxMin = float.MaxValue;
            mPxMax = float.MinValue;
            mPyMin = float.MaxValue;
            mPyMax = float.MinValue;

            if (_hasMachineHull)
            {
                // Project all 14 local surface hull points across 16 turntable yaws (with 1.02x XZ
                // secant envelope) so both bumpers / propeller & rudder clear UI at EVERY angle.
                for (int s = 0; s < TurntableSweepSteps; s++)
                {
                    float cs = SweepCos[s] * YawSecantScale;
                    float sn = SweepSin[s] * YawSecantScale;
                    for (int i = 0; i < HullDirCount; i++)
                    {
                        Vector3 p = _machineLocalHullPoints[i];
                        Vector3 rot = new Vector3(p.x * cs + p.z * sn, p.y, -p.x * sn + p.z * cs);
                        Vector3 rel = rot - camLocal;
                        float cz = Mathf.Max(0.4f, Vector3.Dot(rel, camFwd));
                        float px = Vector3.Dot(rel, camRight) / (cz * tanHalfH);
                        float py = Vector3.Dot(rel, camUp) / (cz * tanHalfV);
                        if (px < mPxMin) mPxMin = px;
                        if (px > mPxMax) mPxMax = px;
                        if (py < mPyMin) mPyMin = py;
                        if (py > mPyMax) mPyMax = py;
                    }
                }
            }
            else
            {
                mPxMin = -0.3f; mPxMax = 0.3f; mPyMin = -0.3f; mPyMax = 0.3f;
            }

            if (hasRider)
            {
                rPxMin = float.MaxValue;
                rPxMax = float.MinValue;
                rPyMin = float.MaxValue;
                rPyMax = float.MinValue;

                for (int i = 0; i < _riderFitPoints.Length; i++)
                {
                    Vector3 rel = _riderFitPoints[i] - camLocal;
                    float cz = Mathf.Max(0.4f, Vector3.Dot(rel, camFwd));
                    float px = Vector3.Dot(rel, camRight) / (cz * tanHalfH);
                    float py = Vector3.Dot(rel, camUp) / (cz * tanHalfV);
                    if (px < rPxMin) rPxMin = px;
                    if (px > rPxMax) rPxMax = px;
                    if (py < rPyMin) rPyMin = py;
                    if (py > rPyMax) rPyMax = py;
                }
            }
            else
            {
                rPxMin = mPxMin; rPxMax = mPxMax; rPyMin = mPyMin; rPyMax = mPyMax;
            }

            float pyFrontWheel = ProjectY(floorAnchorLocal - camLocal, camUp, camFwd, tanHalfV);
            pyWheelAnchor = Mathf.Min(pyFrontWheel, mPyMin);
        }

        static float ProjectY(Vector3 rel, Vector3 camUp, Vector3 camFwd, float tanHalfV)
        {
            float cz = Mathf.Max(0.4f, Vector3.Dot(rel, camFwd));
            return Vector3.Dot(rel, camUp) / (cz * tanHalfV);
        }

        static float ResolveCameraAspect(Camera cam)
        {
            if (cam != null && cam.aspect > 0.1f) return cam.aspect;
            if (UnityEngine.Screen.height > 0) return UnityEngine.Screen.width / (float)UnityEngine.Screen.height;
            return 16f / 9f;
        }

        void ApplyCameraPoseToBound()
        {
            if (!_cameraBound || _boundCamera == null) return;

            _boundCamera.transform.SetPositionAndRotation(CameraPose.position, CameraPose.rotation);
            _boundCamera.fieldOfView = StageCameraFov;
            _boundCamera.farClipPlane = WorldLook.FarthestView; // the last race may have left a shorter view
            bool usePhotoSky = _builtReal && _scene == Scene.Menu && _realSkyMat != null;
            _boundCamera.clearFlags = usePhotoSky ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            _boundCamera.backgroundColor = usePhotoSky
                ? RealPaddockHorizon
                : (_scene == Scene.Menu ? MenuSkyColor : GarageSkyColor);

            if (_hasProjection)
                _boundCamera.projectionMatrix = _cameraProjection;
        }

        void RestoreBoundCamera()
        {
            if (!_cameraBound) return;
            _cameraBound = false;

            if (_boundCamera != null)
            {
                _boundCamera.ResetProjectionMatrix();
                _boundCamera.fieldOfView = _savedCameraFov;
                WorldLook.LimitView();
                _boundCamera.clearFlags = _savedClearFlags;
                _boundCamera.backgroundColor = _savedBgColor;
                _boundCamera.transform.SetPositionAndRotation(_savedCamPos, _savedCamRot);
            }

            if (_boundFollow != null)
                _boundFollow.enabled = _savedFollowEnabled;

            _boundCamera = null;
            _boundFollow = null;
        }

        // ================================================================================
        //  SINGLE-MESH VERTEX-COLOURED CRAFTED GEOMETRY & BLOB SHADOW BUILDERS
        // ================================================================================

        static void AddBlobQuad(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs,
                                List<Color32> cols, List<int> tris,
                                float cx, float y, float cz, float width, float length, float alphaWeight)
        {
            float hw = width * 0.5f;
            float hl = length * 0.5f;
            byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(alphaWeight * 255f), 0, 255);
            var col = new Color32(255, 255, 255, a);
            int idx = verts.Count;

            verts.Add(new Vector3(cx - hw, y, cz - hl));
            verts.Add(new Vector3(cx - hw, y, cz + hl));
            verts.Add(new Vector3(cx + hw, y, cz + hl));
            verts.Add(new Vector3(cx + hw, y, cz - hl));

            norms.Add(Vector3.up); norms.Add(Vector3.up); norms.Add(Vector3.up); norms.Add(Vector3.up);
            uvs.Add(new Vector2(0f, 0f));
            uvs.Add(new Vector2(0f, 1f));
            uvs.Add(new Vector2(1f, 1f));
            uvs.Add(new Vector2(1f, 0f));
            cols.Add(col); cols.Add(col); cols.Add(col); cols.Add(col);

            tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
            tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 3);
        }

        static Mesh FinishBlobMesh(string meshName, List<Vector3> verts, List<Vector3> norms,
                                   List<Vector2> uvs, List<Color32> cols, List<int> tris)
        {
            var mesh = new Mesh { name = meshName };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Accumulates boxes and cylinders into one <c>CartoonRacer/Crafted</c>-compatible
        /// vertex-coloured mesh (COLOR = sRGB albedo + smoothness, UV0 = metallic / paintMask / AO / glow)
        /// so room extensions and vehicle stands share <see cref="MatFactory.Crafted"/> with zero
        /// extra SetPass calls on Light tier.
        /// </summary>
        sealed class CraftedMeshBuilder
        {
            readonly List<Vector3> _verts;
            readonly List<Vector3> _norms;
            readonly List<Color32> _cols;
            readonly List<Vector4> _extra;
            readonly List<int> _tris;

            public CraftedMeshBuilder(int vertexCapacity)
            {
                _verts = new List<Vector3>(vertexCapacity);
                _norms = new List<Vector3>(vertexCapacity);
                _cols = new List<Color32>(vertexCapacity);
                _extra = new List<Vector4>(vertexCapacity);
                _tris = new List<int>(vertexCapacity * 2);
            }

            public void AddBox(Vector3 center, Vector3 size, Vector3 euler,
                               Color srgbColor, float smoothness, float metallic, float ao)
            {
                Quaternion rot = euler.sqrMagnitude > 1e-6f ? Quaternion.Euler(euler) : Quaternion.identity;
                Color32 col = PackColor(srgbColor, smoothness);
                Vector4 ext = new Vector4(metallic, 0f, ao, 0f);
                float hx = size.x * 0.5f;
                float hy = size.y * 0.5f;
                float hz = size.z * 0.5f;

                // +Y top
                AddQuad(center, rot,
                    new Vector3(-hx,  hy, -hz), new Vector3(-hx,  hy,  hz),
                    new Vector3( hx,  hy,  hz), new Vector3( hx,  hy, -hz),
                    Vector3.up, col, ext);
                // -Y bottom
                AddQuad(center, rot,
                    new Vector3(-hx, -hy,  hz), new Vector3(-hx, -hy, -hz),
                    new Vector3( hx, -hy, -hz), new Vector3( hx, -hy,  hz),
                    Vector3.down, col, ext);
                // -Z front
                AddQuad(center, rot,
                    new Vector3(-hx, -hy, -hz), new Vector3(-hx,  hy, -hz),
                    new Vector3( hx,  hy, -hz), new Vector3( hx, -hy, -hz),
                    Vector3.back, col, ext);
                // +Z back
                AddQuad(center, rot,
                    new Vector3( hx, -hy,  hz), new Vector3( hx,  hy,  hz),
                    new Vector3(-hx,  hy,  hz), new Vector3(-hx, -hy,  hz),
                    Vector3.forward, col, ext);
                // +X right
                AddQuad(center, rot,
                    new Vector3( hx, -hy, -hz), new Vector3( hx,  hy, -hz),
                    new Vector3( hx,  hy,  hz), new Vector3( hx, -hy,  hz),
                    Vector3.right, col, ext);
                // -X left
                AddQuad(center, rot,
                    new Vector3(-hx, -hy,  hz), new Vector3(-hx,  hy,  hz),
                    new Vector3(-hx,  hy, -hz), new Vector3(-hx, -hy, -hz),
                    Vector3.left, col, ext);
            }

            public void AddCylinder(Vector3 center, float radius, float height, Vector3 euler,
                                    int segments, Color srgbColor, float smoothness, float metallic, float ao)
            {
                int segs = Mathf.Max(6, segments);
                Quaternion rot = euler.sqrMagnitude > 1e-6f ? Quaternion.Euler(euler) : Quaternion.identity;
                Color32 col = PackColor(srgbColor, smoothness);
                Vector4 ext = new Vector4(metallic, 0f, ao, 0f);
                float hh = height * 0.5f;
                float step = (2f * Mathf.PI) / segs;

                // Side shell (smooth radial normals)
                int sideStart = _verts.Count;
                for (int i = 0; i <= segs; i++)
                {
                    float a = i * step;
                    float ca = Mathf.Cos(a);
                    float sa = Mathf.Sin(a);
                    Vector3 n = rot * new Vector3(ca, 0f, sa);
                    AddVert(center + rot * new Vector3(ca * radius, -hh, sa * radius), n, col, ext);
                    AddVert(center + rot * new Vector3(ca * radius,  hh, sa * radius), n, col, ext);
                }
                for (int i = 0; i < segs; i++)
                {
                    int b0 = sideStart + i * 2;
                    int t0 = b0 + 1;
                    int b1 = b0 + 2;
                    int t1 = b0 + 3;
                    _tris.Add(b0); _tris.Add(t0); _tris.Add(t1);
                    _tris.Add(b0); _tris.Add(t1); _tris.Add(b1);
                }

                // +Y top cap
                Vector3 topN = rot * Vector3.up;
                int topCenter = AddVert(center + rot * new Vector3(0f, hh, 0f), topN, col, ext);
                int topRing = _verts.Count;
                for (int i = 0; i < segs; i++)
                {
                    float a = i * step;
                    AddVert(center + rot * new Vector3(Mathf.Cos(a) * radius, hh, Mathf.Sin(a) * radius), topN, col, ext);
                }
                for (int i = 0; i < segs; i++)
                {
                    int p0 = topRing + i;
                    int p1 = topRing + ((i + 1) % segs);
                    _tris.Add(topCenter); _tris.Add(p1); _tris.Add(p0);
                }

                // -Y bottom cap
                Vector3 botN = rot * Vector3.down;
                int botCenter = AddVert(center + rot * new Vector3(0f, -hh, 0f), botN, col, ext);
                int botRing = _verts.Count;
                for (int i = 0; i < segs; i++)
                {
                    float a = i * step;
                    AddVert(center + rot * new Vector3(Mathf.Cos(a) * radius, -hh, Mathf.Sin(a) * radius), botN, col, ext);
                }
                for (int i = 0; i < segs; i++)
                {
                    int p0 = botRing + i;
                    int p1 = botRing + ((i + 1) % segs);
                    _tris.Add(botCenter); _tris.Add(p0); _tris.Add(p1);
                }
            }

            public Mesh Build(string meshName, bool keepReadable)
            {
                var mesh = new Mesh { name = meshName };
                mesh.SetVertices(_verts);
                mesh.SetNormals(_norms);
                mesh.SetColors(_cols);
                mesh.SetUVs(0, _extra);
                mesh.SetTriangles(_tris, 0);
                mesh.RecalculateBounds();
                if (!keepReadable)
                    mesh.UploadMeshData(true);
                return mesh;
            }

            void AddQuad(Vector3 center, Quaternion rot,
                         Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3,
                         Vector3 localNormal, Color32 col, Vector4 ext)
            {
                Vector3 n = rot * localNormal;
                int i0 = AddVert(center + rot * p0, n, col, ext);
                int i1 = AddVert(center + rot * p1, n, col, ext);
                int i2 = AddVert(center + rot * p2, n, col, ext);
                int i3 = AddVert(center + rot * p3, n, col, ext);
                _tris.Add(i0); _tris.Add(i1); _tris.Add(i2);
                _tris.Add(i0); _tris.Add(i2); _tris.Add(i3);
            }

            int AddVert(Vector3 pos, Vector3 nrm, Color32 col, Vector4 ext)
            {
                int idx = _verts.Count;
                _verts.Add(pos);
                _norms.Add(nrm);
                _cols.Add(col);
                _extra.Add(ext);
                return idx;
            }

            static Color32 PackColor(Color srgb, float smoothness)
            {
                return new Color32(
                    (byte)Mathf.Clamp(Mathf.RoundToInt(srgb.r * 255f), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(srgb.g * 255f), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(srgb.b * 255f), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(smoothness * 255f), 0, 255));
            }
        }
    }
}
