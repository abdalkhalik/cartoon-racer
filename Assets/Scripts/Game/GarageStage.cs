using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// 3D showcase stage placed far from the track at <see cref="StageOrigin"/> behind the main
    /// menu and the garage. Displays the chosen machine on a draggable turntable (with inertia and
    /// slow idle rotation after 4 s), a standing showcase rider beside it using
    /// <see cref="RiderCatalog.SectionsForShowcase"/> with blended procedural animations, crafted
    /// <c>Set_paddock</c> / <c>Set_garage</c> scenery with seamless room extensions (falling back
    /// cleanly to <see cref="Build"/> helpers), stage-local warm key + cool rim lighting, exact
    /// wheel/stand grounding, and aspect-aware lens-shifted camera framing across 4:3 to 21:9.
    /// Zero per-frame allocations while idle.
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

        // Low-contrast studio garage tones matched to Set_garage (no dark navy void around the room).
        static readonly Color MenuSkyColor = new Color(0.26f, 0.71f, 0.96f);
        static readonly Color MenuMeadowColor = new Color(0.55f, 0.77f, 0.43f);
        static readonly Color MenuFloorColor = new Color(0.85f, 0.79f, 0.65f);
        static readonly Color MenuPadColor = new Color(0.75f, 0.70f, 0.58f);

        static readonly Color GarageSkyColor = new Color(0.76f, 0.77f, 0.78f);
        static readonly Color GarageWallColor = new Color(0.84f, 0.82f, 0.77f);
        static readonly Color GarageCeilingColor = new Color(0.76f, 0.77f, 0.78f);
        static readonly Color GarageDadoColor = new Color(0.21f, 0.49f, 0.53f);
        static readonly Color GarageTimberColor = new Color(0.51f, 0.36f, 0.22f);
        static readonly Color GarageFloorColor = new Color(0.74f, 0.77f, 0.81f);
        static readonly Color GaragePadColor = new Color(0.67f, 0.70f, 0.75f);

        static readonly int PropWet = Shader.PropertyToID("_CRWet");
        static readonly int PropPuddle = Shader.PropertyToID("_CRPuddle");
        static readonly int PropRain = Shader.PropertyToID("_CRRain");
        static readonly int PropSnowCover = Shader.PropertyToID("_CRSnowCover");
        static readonly int PropGlobalSkyTop = Shader.PropertyToID("_CRSkyTopColor");
        static readonly int PropGlobalSkyHorizon = Shader.PropertyToID("_CRSkyHorizonColor");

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

        static AnimationCurve _sparkSizeCurve;
        static Gradient _sparkColorGrad;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _sparkSizeCurve = null;
            _sparkColorGrad = null;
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
        CarArchetype _builtArchetype;
        string _riderId;
        int _engine;
        int _tyres;
        int _springs;
        int _body;
        LookTier _builtTier;

        // ---- stage hierarchy -----------------------------------------------------------
        GameObject _stageRoot;
        GameObject _sceneryRoot;
        GameObject _lightsRoot;
        Transform _turntableRoot;
        GameObject _machineHolder;
        GameObject _standRoot;
        Transform _riderRoot;
        CarVisual _machineVisual;
        Mesh _backdropMesh;
        ParticleSystem _upgradeSparks;

        // Stage lights (key either reuses WorldLook sun or is owned locally)
        Light _keyLight;
        bool _keyLightOwned;
        Light _rimLight;
        Light _fillLight;

        // ---- bounds, tight 14-point surface hull & framing -----------------------------
        Bounds _machineLocalBounds = new Bounds(new Vector3(0f, 0.75f, 0f), new Vector3(1.8f, 1.5f, 3.8f));
        float _machineSpinRadius = 2.05f;
        readonly Vector3[] _machineHullPoints = new Vector3[HullDirCount];
        readonly float[] _hullMaxDot = new float[HullDirCount];
        bool _hasMachineHull;
        Vector3 _machineFloorContactStage = Vector3.zero;
        Vector3 _riderLocalPos = new Vector3(-1.52f, 0f, -1.55f);
        float _framedAspect = -1f;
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
            // Fallback primitive pivots when LookTier.Classic or crafted rider asset is missing
            public Transform FallbackHips;
            public Transform FallbackTorso;
            public Transform FallbackHead;
            public Transform FallbackArmL;
            public Transform FallbackArmR;
            public Transform FallbackLegL;
            public Transform FallbackLegR;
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
        /// rebuilds the pieces that actually changed (scene, vehicle, paint/archetype, rider,
        /// upgrades or look tier).
        /// </summary>
        public void Show(Scene scene, VehicleType vehicle, int paintIndex, string riderId,
                         int engine, int tyres, int springs, int body)
        {
            string normRider = RiderCatalog.NormalizeId(riderId);
            int eng = Mathf.Clamp(engine, 0, 3);
            int tyr = Mathf.Clamp(tyres, 0, 3);
            int spr = Mathf.Clamp(springs, 0, 3);
            int bod = Mathf.Clamp(body, 0, 3);
            LookTier tier = LookSettings.Current;
            CarArchetype archetype = CarArchetypes.ForIndex(paintIndex);

            bool wasVisible = IsVisible && _hasState && _stageRoot != null;
            bool tierChanged = !wasVisible || tier != _builtTier;
            bool sceneChanged = !wasVisible || scene != _scene || tierChanged;
            bool vehicleChanged = !wasVisible || vehicle != _vehicle || tierChanged;
            bool archetypeChanged = !vehicleChanged
                                 && vehicle == VehicleType.Car
                                 && tier != LookTier.Classic
                                 && archetype != _builtArchetype;
            bool machineNeedsRebuild = vehicleChanged || archetypeChanged;
            bool paintChanged = !wasVisible || paintIndex != _paintIndex;
            bool upgradesChanged = !wasVisible || eng != _engine || tyr != _tyres || spr != _springs || bod != _body;
            bool riderChanged = !wasVisible || !string.Equals(normRider, _riderId, StringComparison.Ordinal);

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
            _builtArchetype = archetype;
            _riderId = normRider;
            _engine = eng;
            _tyres = tyr;
            _springs = spr;
            _body = bod;
            _builtTier = tier;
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
                RebuildMachine(vehicle, paintIndex, archetype, eng, tyr, spr, bod, tier);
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
                    ResetTurntablePose();
            }

            if (riderChanged)
            {
                bool triggerWave = wasVisible && !tierChanged;
                RebuildRider(normRider, tier, triggerWave);
            }
            else if (boundsChanged && _riderRoot != null)
            {
                _riderRoot.localPosition = _riderLocalPos;
                _riderRoot.localRotation = Quaternion.Euler(0f, RiderFacingYawDeg, 0f);
            }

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
                if (LookSettings.Current != _builtTier)
                {
                    Show(_scene, _vehicle, _paintIndex, _riderId, _engine, _tyres, _springs, _body);
                    return;
                }
                if (RenderSettings.fog || RenderSettings.skybox != null)
                    ApplyStageAtmosphereAndLights(_scene, _builtTier);
            }

            ComputeFraming(ResolveCameraAspect(cam));
            ApplyCameraPoseToBound();
        }

        /// <summary>
        /// Tears down the stage, destroys owned meshes and objects, and restores the camera,
        /// sun, fog, ambient, skybox, shader globals, and weather/ambient FX.
        /// </summary>
        public void Hide()
        {
            IsVisible = false;
            _hasState = false;
            _hasProjection = false;
            _hasMachineHull = false;
            _framedAspect = -1f;

            FinishBounceImmediately();
            _bounceCount = 0;
            for (int i = 0; i < _bounceTargets.Length; i++)
                _bounceTargets[i] = null;

            RestoreBoundCamera();
            RestoreEnvironment();

            _machineVisual = null;
            _rider = default(RiderRigCache);
            _sceneryRoot = null;
            _lightsRoot = null;
            _turntableRoot = null;
            _machineHolder = null;
            _standRoot = null;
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

            if (_backdropMesh != null)
            {
                Build.SafeDestroy(_backdropMesh);
                _backdropMesh = null;
            }
        }

        // ================================================================================
        //  STAGE ROOT & SCENERY (SET_PADDOCK / SET_GARAGE + SEAMLESS EXTENSIONS + FALLBACK)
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
            if (_backdropMesh != null)
            {
                Build.SafeDestroy(_backdropMesh);
                _backdropMesh = null;
            }

            _sceneryRoot = Build.Empty("Scenery", _stageRoot.transform, Vector3.zero);
            Transform root = _sceneryRoot.transform;

            if (tier != LookTier.Classic)
            {
                string setName = scene == Scene.Menu ? "Set_paddock" : "Set_garage";
                bool hi = tier >= LookTier.Best;
                CraftedAsset setAsset = LoadSetAsset(setName, hi);
                if (setAsset != null)
                {
                    var craftedHost = Build.Empty(setName, root, Vector3.zero);
                    MachineInstance built = MachineKit.Build(setAsset, craftedHost.transform, Color.white, hi);
                    if (built != null)
                    {
                        for (int i = 0; i < built.Renderers.Length; i++)
                        {
                            MeshRenderer mr = built.Renderers[i];
                            if (mr == null) continue;
                            mr.shadowCastingMode = ShadowCastingMode.Off;
                            mr.receiveShadows = true;
                        }

                        Bounds setBounds = ComputeGenericBoundsInSpace(craftedHost.transform, root);
                        if (scene == Scene.Garage)
                            BuildGarageRoomExtension(root, built, setBounds);
                        else
                            BuildPaddockHorizonApron(root, setBounds);
                        return;
                    }
                    DetachAndDestroy(craftedHost);
                }
            }

            if (scene == Scene.Garage)
                BuildFallbackGarage(root);
            else
                BuildFallbackPaddock(root);
        }

        static CraftedAsset LoadSetAsset(string setName, bool hi)
        {
            CraftedAsset asset = CraftedAsset.Load(setName + (hi ? "_hi" : "_lo"));
            if (asset == null)
                asset = CraftedAsset.Load(setName + (hi ? "_lo" : "_hi"));
            return asset;
        }

        /// <summary>
        /// Extends <c>Set_garage</c> seamlessly in every direction so no box edge, floor cutoff,
        /// or empty void above the top beam ever appears between 4:3 and 21:9, while keeping
        /// <c>Set_garage</c>'s shelves, window, lamps and posters at true 1:1 human scale.
        /// Measures wall coordinates from vertices above the floor slab so overhanging floor geometry
        /// never offsets the wall or dado extensions.
        /// </summary>
        void BuildGarageRoomExtension(Transform root, MachineInstance built, Bounds setBounds)
        {
            var ext = Build.Empty("GarageRoomExtension", root, Vector3.zero).transform;

            float wallMinX, wallMaxX, wallMaxY, wallMaxZ, sideFrontZ;
            ComputeSetWallBounds(built, setBounds,
                out wallMinX, out wallMaxX, out wallMaxY, out wallMaxZ, out sideFrontZ);

            float wallH = Mathf.Clamp(wallMaxY, 3.3f, 5.2f);
            float backZ = Mathf.Clamp(wallMaxZ, 2.8f, 7.5f);
            float frontSideZ = Mathf.Clamp(sideFrontZ, -5.5f, 1.5f);
            float leftX = Mathf.Min(wallMinX, -4.5f);
            float rightX = Mathf.Max(wallMaxX, 4.5f);

            Material floorMat = MatFactory.Solid(GarageFloorColor, 0.20f, 0f);
            Material wallMat = MatFactory.Solid(GarageWallColor, 0.08f, 0f);
            Material dadoMat = MatFactory.Solid(GarageDadoColor, 0.14f, 0f);
            Material beamMat = MatFactory.Solid(GarageTimberColor, 0.16f, 0f);
            Material ceilingMat = MatFactory.Solid(GarageCeilingColor, 0.06f, 0f);

            // 1. Floor running continuously past the camera and to the horizon (1.4 cm under y = 0).
            var floor = Build.Part("ExtFloor", PrimitiveType.Cube, ext,
                new Vector3(0f, -0.114f, -4f), new Vector3(120f, 0.20f, 120f), floorMat);
            SetShadowMode(floor, false, true);

            // 2. Wide back-wall extension behind Set_garage (runs seamlessly off-screen left, right and up).
            float backExtZ = backZ + 0.14f;
            float backTotalH = 28f;
            var backWall = Build.Part("ExtBackWall", PrimitiveType.Cube, ext,
                new Vector3(0f, backTotalH * 0.5f - 0.1f, backExtZ), new Vector3(120f, backTotalH, 0.16f), wallMat);
            SetShadowMode(backWall, false, false);

            // Matching dado stripe on left & right wings outside Set_garage's back wall.
            float dadoH = Mathf.Clamp(wallH * 0.34f, 1.15f, 1.48f);
            float wingW = 54f;
            var dadoL = Build.Part("ExtDado_L", PrimitiveType.Cube, ext,
                new Vector3(leftX - wingW * 0.5f + 0.12f, dadoH * 0.5f, backExtZ - 0.08f),
                new Vector3(wingW, dadoH, 0.08f), dadoMat);
            var dadoR = Build.Part("ExtDado_R", PrimitiveType.Cube, ext,
                new Vector3(rightX + wingW * 0.5f - 0.12f, dadoH * 0.5f, backExtZ - 0.08f),
                new Vector3(wingW, dadoH, 0.08f), dadoMat);
            SetShadowMode(dadoL, false, false);
            SetShadowMode(dadoR, false, false);

            // Horizontal timber cornice beam running across the top of the back wall.
            var topBeam = Build.Part("ExtTopBeam", PrimitiveType.Cube, ext,
                new Vector3(0f, wallH - 0.05f, backExtZ - 0.08f),
                new Vector3(120f, 0.20f, 0.20f), beamMat);
            SetShadowMode(topBeam, false, false);

            // 3. Low-contrast ceiling soffit & subtle rafters above wallH (always well above 4:3 camera Y).
            float ceilY = wallH + 0.18f;
            var ceiling = Build.Part("ExtCeiling", PrimitiveType.Cube, ext,
                new Vector3(0f, ceilY + 0.10f, -12f), new Vector3(120f, 0.20f, 56f), ceilingMat);
            SetShadowMode(ceiling, false, false);

            for (int b = 0; b < 5; b++)
            {
                float bz = backZ - 2.6f - b * 3.6f;
                var rafter = Build.Part("ExtRafter_" + b, PrimitiveType.Cube, ext,
                    new Vector3(0f, ceilY - 0.03f, bz), new Vector3(120f, 0.14f, 0.18f), beamMat);
                SetShadowMode(rafter, false, false);
            }

            // 4. Seamless forward extensions of Set_garage's side walls so no vertical wall edge floats.
            float sideExtLen = 34f;
            float sideExtCenterZ = frontSideZ - sideExtLen * 0.5f + 0.10f;
            BuildSideWallContinuation(ext, "ExtSide_L", leftX - 0.08f, sideExtCenterZ, sideExtLen, wallH, dadoH, wallMat, dadoMat, beamMat);
            BuildSideWallContinuation(ext, "ExtSide_R", rightX + 0.08f, sideExtCenterZ, sideExtLen, wallH, dadoH, wallMat, dadoMat, beamMat);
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

        static void BuildSideWallContinuation(Transform parent, string name, float x, float centerZ,
                                              float length, float wallH, float dadoH,
                                              Material wallMat, Material dadoMat, Material beamMat)
        {
            var side = Build.Empty(name, parent, new Vector3(x, 0f, centerZ)).transform;
            float innerOffset = x < 0f ? 0.07f : -0.07f;

            var upper = Build.Part("Wall", PrimitiveType.Cube, side,
                new Vector3(0f, wallH * 0.5f + 0.08f, 0f), new Vector3(0.16f, wallH + 0.24f, length), wallMat);
            var dado = Build.Part("Dado", PrimitiveType.Cube, side,
                new Vector3(innerOffset, dadoH * 0.5f, 0f), new Vector3(0.05f, dadoH, length), dadoMat);
            var beam = Build.Part("Beam", PrimitiveType.Cube, side,
                new Vector3(innerOffset, wallH - 0.05f, 0f), new Vector3(0.14f, 0.18f, length), beamMat);

            SetShadowMode(upper, false, false);
            SetShadowMode(dado, false, false);
            SetShadowMode(beam, false, false);
        }

        /// <summary>
        /// Extends the outer paddock grass apron to the horizon beneath <c>Set_paddock</c>
        /// so wide or tall aspects never expose an abrupt ground cutoff.
        /// </summary>
        static void BuildPaddockHorizonApron(Transform root, Bounds setBounds)
        {
            Material grassMat = MatFactory.Solid(MenuMeadowColor, 0.08f, 0f);
            float floorY = Mathf.Min(0f, setBounds.min.y) - 0.12f;
            var apron = Build.Part("PaddockHorizonApron", PrimitiveType.Cylinder, root,
                new Vector3(0f, floorY, 6f), new Vector3(130f, 0.10f, 130f), grassMat);
            SetShadowMode(apron, false, false);
        }

        /// <summary>
        /// Procedural fallback garage for <see cref="LookTier.Classic"/> or missing <c>Set_garage</c>:
        /// full-frame room with wide low-contrast walls, ceiling beam zone, floor to horizon, and
        /// believable human-scale shelves, tool board, window, lamps and posters.
        /// </summary>
        void BuildFallbackGarage(Transform root)
        {
            const float wallH = 4.1f;
            const float dadoH = 1.32f;
            const float backZ = 4.5f;

            Material floorMat = MatFactory.Solid(GarageFloorColor, 0.22f, 0f);
            Material padMat = MatFactory.Solid(GaragePadColor, 0.28f, 0.04f);
            Material wallMat = MatFactory.Solid(GarageWallColor, 0.08f, 0f);
            Material dadoMat = MatFactory.Solid(GarageDadoColor, 0.14f, 0f);
            Material beamMat = MatFactory.Solid(GarageTimberColor, 0.16f, 0f);
            Material ceilingMat = MatFactory.Solid(GarageCeilingColor, 0.06f, 0f);
            Material trimYellow = MatFactory.Solid(new Color(0.88f, 0.74f, 0.26f), 0.30f, 0.05f);
            Material mutedRed = MatFactory.Solid(new Color(0.76f, 0.28f, 0.26f), 0.35f, 0.10f);
            Material mutedSteel = MatFactory.Solid(new Color(0.46f, 0.49f, 0.54f), 0.45f, 0.35f);
            Material windowGlass = MatFactory.Solid(new Color(0.90f, 0.93f, 0.95f), 0.15f, 0f);
            Material posterPaper = MatFactory.Solid(new Color(0.86f, 0.85f, 0.81f), 0.08f, 0f);
            Material posterDotA = MatFactory.Solid(new Color(0.74f, 0.32f, 0.30f), 0.12f, 0f);
            Material posterDotB = MatFactory.Solid(new Color(0.32f, 0.56f, 0.74f), 0.12f, 0f);
            Material tyreMat = MatFactory.Solid(new Color(0.20f, 0.21f, 0.24f), 0.16f, 0f);
            Material tyreWhite = MatFactory.Solid(new Color(0.84f, 0.84f, 0.86f), 0.22f, 0f);

            // Floor to the horizon + subtle turntable ring flush on y = 0.
            var floor = Build.Part("Floor", PrimitiveType.Cube, root,
                new Vector3(0f, -0.10f, -4f), new Vector3(110f, 0.20f, 110f), floorMat);
            SetShadowMode(floor, false, true);

            var pad = Build.Part("TurntablePad", PrimitiveType.Cylinder, root,
                new Vector3(0f, -0.018f, 0f), new Vector3(5.2f, 0.020f, 5.2f), padMat);
            SetShadowMode(pad, false, true);

            var padRim = Build.Part("TurntableRim", PrimitiveType.Cylinder, root,
                new Vector3(0f, -0.022f, 0f), new Vector3(5.42f, 0.020f, 5.42f), trimYellow);
            SetShadowMode(padRim, false, true);

            // Wide back wall & ceiling beam zone (edges never visible from 4:3 to 21:9).
            var backWall = Build.Part("BackWall", PrimitiveType.Cube, root,
                new Vector3(0f, 12f, backZ), new Vector3(110f, 24f, 0.20f), wallMat);
            SetShadowMode(backWall, false, false);

            var dado = Build.Part("BackDado", PrimitiveType.Cube, root,
                new Vector3(0f, dadoH * 0.5f, backZ - 0.11f), new Vector3(110f, dadoH, 0.04f), dadoMat);
            SetShadowMode(dado, false, false);

            var topBeam = Build.Part("TopBeam", PrimitiveType.Cube, root,
                new Vector3(0f, wallH - 0.08f, backZ - 0.14f), new Vector3(110f, 0.20f, 0.20f), beamMat);
            SetShadowMode(topBeam, false, false);

            // Vertical timber bays spaced generously along the back wall.
            float[] postX = { -7.2f, -3.6f, 0f, 3.6f, 7.2f };
            for (int i = 0; i < postX.Length; i++)
            {
                var post = Build.Part("WallPost_" + i, PrimitiveType.Cube, root,
                    new Vector3(postX[i], wallH * 0.5f, backZ - 0.12f),
                    new Vector3(0.14f, wallH, 0.12f), beamMat);
                SetShadowMode(post, false, false);
            }

            // Ceiling soffit & rafters above wallH.
            var ceiling = Build.Part("Ceiling", PrimitiveType.Cube, root,
                new Vector3(0f, wallH + 0.26f, -10f), new Vector3(110f, 0.20f, 52f), ceilingMat);
            SetShadowMode(ceiling, false, false);

            for (int b = 0; b < 5; b++)
            {
                var rafter = Build.Part("Rafter_" + b, PrimitiveType.Cube, root,
                    new Vector3(0f, wallH + 0.10f, backZ - 2.4f - b * 3.4f),
                    new Vector3(110f, 0.16f, 0.18f), beamMat);
                SetShadowMode(rafter, false, false);
            }

            // Side walls far outside the picture (+/-16 m).
            BuildSideWallContinuation(root, "SideWall_L", -16f, -8f, 32f, wallH, dadoH, wallMat, dadoMat, beamMat);
            BuildSideWallContinuation(root, "SideWall_R",  16f, -8f, 32f, wallH, dadoH, wallMat, dadoMat, beamMat);

            // ---- Low-contrast human-scale workshop props along the back wall (z ~ 4.0) -----
            // Shelves with racing helmets (left bay, believable height ~1.9 - 2.6 m next to 1.75 m person).
            for (int s = 0; s < 2; s++)
            {
                float sy = 1.95f + s * 0.62f;
                var shelf = Build.Part("Shelf_" + s, PrimitiveType.Cube, root,
                    new Vector3(-2.3f, sy, backZ - 0.30f), new Vector3(2.1f, 0.06f, 0.36f), beamMat);
                SetShadowMode(shelf, false, false);
            }
            Build.Part("HelmetProp_0", PrimitiveType.Sphere, root,
                new Vector3(-2.8f, 2.74f, backZ - 0.30f), new Vector3(0.28f, 0.26f, 0.28f), trimYellow);
            Build.Part("HelmetProp_1", PrimitiveType.Sphere, root,
                new Vector3(-2.0f, 2.74f, backZ - 0.30f), new Vector3(0.28f, 0.26f, 0.28f), mutedRed);
            Build.Part("HelmetProp_2", PrimitiveType.Sphere, root,
                new Vector3(-2.4f, 2.12f, backZ - 0.30f), new Vector3(0.28f, 0.26f, 0.28f), posterDotB);

            // Workbench & pegboard tool board (centre bay, height ~0.92 m bench, ~1.5-2.3 m board).
            var bench = Build.Part("Workbench", PrimitiveType.Cube, root,
                new Vector3(0.0f, 0.90f, backZ - 0.50f), new Vector3(2.3f, 0.08f, 0.72f), beamMat);
            SetShadowMode(bench, false, false);
            Build.Part("BenchLeg_L", PrimitiveType.Cube, root,
                new Vector3(-1.02f, 0.45f, backZ - 0.50f), new Vector3(0.09f, 0.90f, 0.62f), mutedSteel);
            Build.Part("BenchLeg_R", PrimitiveType.Cube, root,
                new Vector3( 1.02f, 0.45f, backZ - 0.50f), new Vector3(0.09f, 0.90f, 0.62f), mutedSteel);
            var toolBoard = Build.Part("ToolBoard", PrimitiveType.Cube, root,
                new Vector3(0.0f, 1.82f, backZ - 0.14f), new Vector3(2.0f, 0.86f, 0.05f), mutedSteel);
            SetShadowMode(toolBoard, false, false);

            // Red rolling tool cabinet (left-centre).
            var chest = Build.Part("ToolChest", PrimitiveType.Cube, root,
                new Vector3(-1.9f, 0.52f, backZ - 0.52f), new Vector3(0.95f, 1.04f, 0.54f), mutedRed);
            SetShadowMode(chest, false, false);

            // Soft low-contrast workshop window (right bay).
            var winFrame = Build.Part("WindowFrame", PrimitiveType.Cube, root,
                new Vector3(2.35f, 2.38f, backZ - 0.13f), new Vector3(2.1f, 1.38f, 0.06f), beamMat);
            var winPane = Build.Part("WindowPane", PrimitiveType.Cube, root,
                new Vector3(2.35f, 2.38f, backZ - 0.15f), new Vector3(1.94f, 1.22f, 0.04f), windowGlass);
            var winBarH = Build.Part("WindowMullionH", PrimitiveType.Cube, root,
                new Vector3(2.35f, 2.38f, backZ - 0.17f), new Vector3(1.96f, 0.05f, 0.04f), beamMat);
            var winBarV = Build.Part("WindowMullionV", PrimitiveType.Cube, root,
                new Vector3(2.35f, 2.38f, backZ - 0.17f), new Vector3(0.05f, 1.24f, 0.04f), beamMat);
            SetShadowMode(winFrame, false, false);
            SetShadowMode(winPane, false, false);
            SetShadowMode(winBarH, false, false);
            SetShadowMode(winBarV, false, false);

            // Two muted hanging workshop lamps.
            float[] lampX = { -1.6f, 1.9f };
            for (int i = 0; i < lampX.Length; i++)
            {
                var cord = Build.Part("LampCord_" + i, PrimitiveType.Cylinder, root,
                    new Vector3(lampX[i], 3.55f, backZ - 1.15f), new Vector3(0.025f, 0.52f, 0.025f), mutedSteel);
                var shade = Build.Part("LampShade_" + i, PrimitiveType.Cylinder, root,
                    new Vector3(lampX[i], 3.02f, backZ - 1.15f), new Vector3(0.46f, 0.10f, 0.46f), mutedRed);
                SetShadowMode(cord, false, false);
                SetShadowMode(shade, false, false);
            }

            // Two low-contrast framed posters (outer bays).
            BuildPoster(root, "Poster_L", new Vector3(-4.6f, 2.45f, backZ - 0.13f), beamMat, posterPaper, posterDotA);
            BuildPoster(root, "Poster_R", new Vector3( 4.6f, 2.45f, backZ - 0.13f), beamMat, posterPaper, posterDotB);

            // Tidy tyre stacks along the rear corners.
            BuildTyreStack(root, "TyreStack_L", new Vector3(-4.2f, 0f, backZ - 0.70f), 3, tyreMat, mutedRed);
            BuildTyreStack(root, "TyreStack_R", new Vector3( 4.2f, 0f, backZ - 0.70f), 3, tyreMat, tyreWhite);
        }

        static void BuildPoster(Transform parent, string name, Vector3 pos, Material frameMat,
                                Material paperMat, Material dotMat)
        {
            var p = Build.Empty(name, parent, pos).transform;
            var frame = Build.Part("Frame", PrimitiveType.Cube, p, Vector3.zero, new Vector3(0.76f, 0.96f, 0.04f), frameMat);
            var paper = Build.Part("Paper", PrimitiveType.Cube, p, new Vector3(0f, 0f, -0.015f), new Vector3(0.66f, 0.86f, 0.03f), paperMat);
            var emblem = Build.Part("Emblem", PrimitiveType.Cylinder, p, new Vector3(0f, 0.04f, -0.028f),
                new Vector3(0.28f, 0.015f, 0.28f), dotMat, new Vector3(90f, 0f, 0f));
            SetShadowMode(frame, false, false);
            SetShadowMode(paper, false, false);
            SetShadowMode(emblem, false, false);
        }

        void BuildFallbackPaddock(Transform root)
        {
            Material floorMat = MatFactory.Solid(MenuFloorColor, 0.14f, 0f);
            Material padMat = MatFactory.Solid(MenuPadColor, 0.20f, 0f);
            Material rimMat = MatFactory.Solid(new Color(0.95f, 0.94f, 0.90f), 0.35f, 0.04f);

            var floor = Build.Part("Floor", PrimitiveType.Cylinder, root,
                new Vector3(0f, -0.10f, 1.5f), new Vector3(110f, 0.10f, 110f), floorMat);
            SetShadowMode(floor, false, true);

            var pad = Build.Part("TurntablePad", PrimitiveType.Cylinder, root,
                new Vector3(0f, -0.018f, 0f), new Vector3(6.6f, 0.020f, 6.6f), padMat);
            SetShadowMode(pad, false, true);

            var padRim = Build.Part("TurntableRim", PrimitiveType.Cylinder, root,
                new Vector3(0f, -0.022f, 0f), new Vector3(6.88f, 0.020f, 6.88f), rimMat);
            SetShadowMode(padRim, false, true);

            _backdropMesh = BuildCurvedBackdropMesh(24.0f, 22.0f, 210f, 32);
            Material backdropMat = MatFactory.Solid(MenuSkyColor, 0.05f, 0f);
            var backdropGo = Build.MeshObject("Backdrop", root, _backdropMesh, backdropMat, false);
            backdropGo.transform.localPosition = new Vector3(0f, -0.50f, -1.5f);
            SetShadowMode(backdropGo, false, false);

            Material tyreMat = MatFactory.Solid(Palette.Tyre, 0.16f, 0f);
            Material accentRed = MatFactory.Solid(new Color(0.90f, 0.24f, 0.24f), 0.30f, 0f);
            Material accentWhite = MatFactory.Solid(new Color(0.94f, 0.94f, 0.96f), 0.30f, 0f);

            // Keep left 38% calm: place paddock tyre stacks off to the rear-right.
            BuildTyreStack(root, "TyreStack_R1", new Vector3(4.3f, 0f, 3.6f), 3, tyreMat, accentRed);
            BuildTyreStack(root, "TyreStack_R2", new Vector3(5.3f, 0f, 3.1f), 2, tyreMat, accentWhite);
            BuildTyreStack(root, "TyreStack_R3", new Vector3(4.7f, 0f, 4.5f), 2, tyreMat, accentRed);
        }

        static void BuildTyreStack(Transform parent, string name, Vector3 pos, int count,
                                   Material rubberMat, Material bandMat)
        {
            var stack = Build.Empty(name, parent, pos).transform;
            const float tyreHeight = 0.28f;
            const float diam = 0.78f;

            for (int i = 0; i < count; i++)
            {
                float y = tyreHeight * 0.5f + i * tyreHeight;
                float jitterX = ((i & 1) == 0 ? -0.02f : 0.025f);
                float jitterZ = ((i % 3) - 1) * 0.015f;
                Material m = (i == count - 1) ? bandMat : rubberMat;
                var outer = Build.Part("Tyre_" + i, PrimitiveType.Cylinder, stack,
                    new Vector3(jitterX, y, jitterZ),
                    new Vector3(diam, tyreHeight * 0.48f, diam), m);
                var inner = Build.Part("Hollow_" + i, PrimitiveType.Cylinder, stack,
                    new Vector3(jitterX, y + 0.005f, jitterZ),
                    new Vector3(diam * 0.46f, tyreHeight * 0.49f, diam * 0.46f), rubberMat);
                SetShadowMode(outer, false, true);
                SetShadowMode(inner, false, false);
            }
        }

        static void SetShadowMode(GameObject go, bool cast, bool receive)
        {
            var mr = go.GetComponent<MeshRenderer>();
            if (mr == null) return;
            mr.shadowCastingMode = cast ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = receive;
        }

        static void DetachAndDestroy(GameObject go)
        {
            if (go == null) return;
            go.transform.SetParent(null, false);
            go.SetActive(false);
            Build.SafeDestroy(go);
        }

        /// <summary>
        /// Builds a smooth inward-facing cylindrical arc behind +Z with clockwise front faces
        /// facing the camera at -Z.
        /// </summary>
        static Mesh BuildCurvedBackdropMesh(float radius, float height, float arcDegrees, int segments)
        {
            int cols = segments + 1;
            var verts = new Vector3[cols * 2];
            var normals = new Vector3[cols * 2];
            var uvs = new Vector2[cols * 2];
            var tris = new int[segments * 6];

            float halfArc = arcDegrees * 0.5f * Mathf.Deg2Rad;
            for (int i = 0; i < cols; i++)
            {
                float u = i / (float)segments;
                float angle = -halfArc + u * (halfArc * 2f);
                float sx = Mathf.Sin(angle);
                float cz = Mathf.Cos(angle);

                Vector3 nrm = new Vector3(-sx, 0f, -cz);
                verts[i * 2] = new Vector3(sx * radius, 0f, cz * radius);
                verts[i * 2 + 1] = new Vector3(sx * radius, height, cz * radius);
                normals[i * 2] = nrm;
                normals[i * 2 + 1] = nrm;
                uvs[i * 2] = new Vector2(u, 0f);
                uvs[i * 2 + 1] = new Vector2(u, 1f);

                if (i < segments)
                {
                    int a = i * 2;
                    int b = i * 2 + 1;
                    int c = (i + 1) * 2;
                    int d = (i + 1) * 2 + 1;
                    int ti = i * 6;
                    // Clockwise when viewed from -Z looking towards +Z: cross(b-a, c-a) = -Z.
                    tris[ti] = a;
                    tris[ti + 1] = b;
                    tris[ti + 2] = c;
                    tris[ti + 3] = b;
                    tris[ti + 4] = d;
                    tris[ti + 5] = c;
                }
            }

            var mesh = new Mesh { name = "GarageStageBackdropArc" };
            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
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
            bool isMenu = scene == Scene.Menu;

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

            // Warm key light from front-left (-X, +Y, -Z) with tight bias for grounded tyre shadows.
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
            _keyLight.intensity = isMenu ? 1.52f : 1.38f;
            _keyLight.shadows = LightShadows.Soft;
            _keyLight.shadowStrength = isMenu ? 0.72f : 0.66f;
            _keyLight.shadowBias = 0.015f;
            _keyLight.shadowNormalBias = 0.10f;
            _keyLight.useColorTemperature = false;
            RenderSettings.sun = _keyLight;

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
            s.Light.shadows = s.Shadows;
            s.Light.shadowStrength = s.ShadowStrength;
            s.Light.shadowBias = s.ShadowBias;
            s.Light.shadowNormalBias = s.ShadowNormalBias;
            s.Light.useColorTemperature = s.UseColorTemp;
        }

        // ================================================================================
        //  MACHINE, EXACT WHEEL/STAND GROUNDING, TRAILER & UPGRADES
        // ================================================================================

        void RebuildMachine(VehicleType vehicle, int paintIndex, CarArchetype archetype,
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

                switch (vehicle)
                {
                    case VehicleType.Plane:
                        _machineVisual = PlaneVisualBuilder.Create(_machineHolder.transform, paint);
                        break;
                    case VehicleType.Boat:
                        _machineVisual = BoatVisualBuilder.Create(_machineHolder.transform, paint);
                        break;
                    case VehicleType.Bike:
                        _machineVisual = BikeVisualBuilder.Create(_machineHolder.transform, paint);
                        break;
                    case VehicleType.Speedboat:
                        _machineVisual = SpeedboatVisualBuilder.Create(_machineHolder.transform, paint);
                        break;
                    case VehicleType.Tank:
                        _machineVisual = TankVisualBuilder.Create(_machineHolder.transform, paint);
                        break;
                    default:
                        _machineVisual = tier == LookTier.Classic
                            ? CarVisualBuilder.Create(_machineHolder.transform, paint)
                            : CarKitBuilder.Create(_machineHolder.transform, paint, archetype);
                        break;
                }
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
        /// stand, measures the tight 14-point hero-yaw surface hull and exact wheel floor contact
        /// point, and places the standing rider outside the 360-degree spin envelope.
        /// </summary>
        void GroundAndMeasureMachine(VehicleType vehicle)
        {
            if (_machineHolder == null || _turntableRoot == null) return;

            if (_standRoot != null)
            {
                DetachAndDestroy(_standRoot);
                _standRoot = null;
            }

            Quaternion savedRot = _turntableRoot.localRotation;
            _turntableRoot.localRotation = Quaternion.identity;
            _machineHolder.transform.localPosition = Vector3.zero;

            Transform excludeProp = vehicle == VehicleType.Plane && _machineVisual != null
                ? _machineVisual.Propeller
                : null;

            Bounds rawBounds = ComputeOpaqueMachineBounds(_machineHolder.transform, _turntableRoot, excludeProp);
            float cx = rawBounds.center.x;
            float cz = rawBounds.center.z;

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
                BuildBoatTrailerAndStands(centeredMachine);
            else if (vehicle == VehicleType.Plane)
                BuildPlaneStandAndChocks(centeredMachine);
            else if (vehicle == VehicleType.Bike)
                BuildBikePaddockStand(centeredMachine);

            // Recompute final turntable-local bounds & exact 360-degree spin radius (with stand/upgrades).
            _machineLocalBounds = ComputeOpaqueMachineBounds(_turntableRoot, _turntableRoot, null);
            if (_machineLocalBounds.size.sqrMagnitude < 0.01f)
                _machineLocalBounds = centeredMachine;
            _machineSpinRadius = ComputeExactMachineSpinRadius(_turntableRoot, _machineLocalBounds);

            // Measure the tight 14-point surface hull & front wheel contact at the hero yaw (125 deg).
            _turntableRoot.localRotation = Quaternion.Euler(0f, DefaultMachineYawDeg, 0f);
            BuildMachineHeroHull(_turntableRoot, _stageRoot.transform);
            _machineFloorContactStage = ComputeMachineFrontFloorContact(_turntableRoot, _stageRoot.transform);

            // Place the standing rider on the spin-safe circle beside the left-rear flank.
            _riderLocalPos = ComputeRiderStagePosition(vehicle, _machineSpinRadius);

            _turntableRoot.localRotation = savedRot;
        }

        static Vector3 ComputeRiderStagePosition(VehicleType vehicle, float spinRadius)
        {
            float rDist = spinRadius + 0.10f;
            switch (vehicle)
            {
                case VehicleType.Bike:
                    return new Vector3(-rDist * 0.930f, 0f, -rDist * 0.368f);
                case VehicleType.Tank:
                    return new Vector3(-rDist * 0.720f, 0f, -rDist * 0.694f);
                case VehicleType.Boat:
                    return new Vector3(-rDist * 0.760f, 0f, -rDist * 0.650f);
                case VehicleType.Speedboat:
                    return new Vector3(-rDist * 0.770f, 0f, -rDist * 0.638f);
                case VehicleType.Plane:
                    return new Vector3(-rDist * 0.780f, 0f, -rDist * 0.626f);
                default: // Car
                    return new Vector3(-rDist * 0.660f, 0f, -rDist * 0.751f);
            }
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

        void BuildBikePaddockStand(Bounds bikeBounds)
        {
            _standRoot = Build.Empty("BikeStand", _turntableRoot, Vector3.zero);
            Transform t = _standRoot.transform;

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
            float halfW = 0.25f;
            float backZ = axleZ - 0.52f;
            float wheelR = 0.055f;

            Material standRed = MatFactory.Solid(new Color(0.84f, 0.20f, 0.20f), 0.48f, 0.25f);
            Material dark = MatFactory.Solid(new Color(0.16f, 0.17f, 0.21f), 0.25f, 0.15f);

            // Tubular paddock stand resting cleanly on y = 0 and holding both sides of the rear swingarm.
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                float x = side * halfW;

                // Ground runner bar touching y = wheelR (wheels touch y = 0).
                Build.Part("Runner_" + tag, PrimitiveType.Cube, t,
                    new Vector3(x, wheelR, (axleZ + backZ) * 0.5f),
                    new Vector3(0.036f, 0.036f, Mathf.Abs(axleZ - backZ)), standRed);

                // Upright arm rising from runner to the rear axle cradle.
                Build.Part("Arm_" + tag, PrimitiveType.Cube, t,
                    new Vector3(x, (axleY + wheelR) * 0.5f, axleZ - 0.02f),
                    new Vector3(0.034f, axleY - wheelR, 0.036f), standRed, new Vector3(6f, 0f, 0f));

                // Rubber swingarm cradle pad under the rear axle.
                Build.Part("Cradle_" + tag, PrimitiveType.Cube, t,
                    new Vector3(side * (halfW - 0.045f), axleY - 0.01f, axleZ),
                    new Vector3(0.09f, 0.035f, 0.06f), dark);

                // Small paddock caster wheel sitting flush on y = 0.
                Build.Part("Caster_" + tag, PrimitiveType.Cylinder, t,
                    new Vector3(side * (halfW + 0.03f), wheelR, axleZ - 0.16f),
                    new Vector3(wheelR * 2f, 0.022f, wheelR * 2f), dark, new Vector3(0f, 0f, 90f));
            }

            // Rear U-handle crossbar sitting near the ground behind the rear tyre.
            Build.Part("CrossBar", PrimitiveType.Cube, t,
                new Vector3(0f, wheelR, backZ),
                new Vector3(halfW * 2f + 0.04f, 0.036f, 0.036f), standRed);
        }

        void BuildBoatTrailerAndStands(Bounds boatBounds)
        {
            _standRoot = Build.Empty("BoatTrailer", _turntableRoot, Vector3.zero);
            Transform t = _standRoot.transform;

            float length = Mathf.Clamp(boatBounds.size.z, 3.2f, 5.6f);
            float width = Mathf.Clamp(boatBounds.size.x, 1.3f, 2.2f);

            float frameY = 0.20f;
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
            frontKeelY = Mathf.Clamp(frontKeelY, 0.30f, 0.68f);
            rearKeelY = Mathf.Clamp(rearKeelY, 0.28f, 0.62f);

            Material steel = MatFactory.Solid(new Color(0.24f, 0.28f, 0.36f), 0.45f, 0.45f);
            Material padMat = MatFactory.Solid(new Color(0.14f, 0.24f, 0.44f), 0.18f, 0f);
            Material tyreMat = MatFactory.Solid(Palette.Tyre, 0.14f, 0f);
            Material rimMat = MatFactory.Solid(Palette.Chrome, 0.80f, 0.65f);

            // Twin longitudinal trailer rails + front/rear crossbeams.
            Build.Part("Rail_L", PrimitiveType.Cube, t,
                new Vector3(-halfRailX, frameY, -0.04f), new Vector3(0.09f, 0.08f, railLen), steel);
            Build.Part("Rail_R", PrimitiveType.Cube, t,
                new Vector3( halfRailX, frameY, -0.04f), new Vector3(0.09f, 0.08f, railLen), steel);
            Build.Part("Cross_F", PrimitiveType.Cube, t,
                new Vector3(0f, frameY, frontBunkZ), new Vector3(halfRailX * 2f + 0.14f, 0.08f, 0.10f), steel);
            Build.Part("Cross_R", PrimitiveType.Cube, t,
                new Vector3(0f, frameY, rearBunkZ), new Vector3(halfRailX * 2f + 0.14f, 0.08f, 0.10f), steel);

            // Two padded V-cradle stands reaching solidly into the measured lower V-hull.
            BuildBoatCradleBunk(t, "Cradle_F", frontBunkZ, width * 0.56f, frameY, frontKeelY + 0.04f, steel, padMat);
            BuildBoatCradleBunk(t, "Cradle_R", rearBunkZ, width * 0.66f, frameY, rearKeelY + 0.02f, steel, padMat);

            // Axle + two small rubber trailer wheels sitting flush on y = 0.
            float wheelR = 0.20f;
            float axleZ = -length * 0.05f;
            float wheelX = halfRailX + 0.18f;
            Build.Part("Axle", PrimitiveType.Cylinder, t,
                new Vector3(0f, wheelR, axleZ), new Vector3(0.07f, wheelX, 0.07f), steel, new Vector3(0f, 0f, 90f));

            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                Build.Part("Wheel_" + tag, PrimitiveType.Cylinder, t,
                    new Vector3(side * wheelX, wheelR, axleZ),
                    new Vector3(wheelR * 2f, 0.08f, wheelR * 2f), tyreMat, new Vector3(0f, 0f, 90f));
                Build.Part("Hub_" + tag, PrimitiveType.Cylinder, t,
                    new Vector3(side * (wheelX + 0.01f), wheelR, axleZ),
                    new Vector3(wheelR * 1.05f, 0.085f, wheelR * 1.05f), rimMat, new Vector3(0f, 0f, 90f));
            }

            // Rear ground support pads + front tow tongue with jockey foot touching y = 0.
            Build.Part("RearFoot_L", PrimitiveType.Cube, t,
                new Vector3(-halfRailX, frameY * 0.5f, rearBunkZ), new Vector3(0.10f, frameY, 0.12f), steel);
            Build.Part("RearFoot_R", PrimitiveType.Cube, t,
                new Vector3( halfRailX, frameY * 0.5f, rearBunkZ), new Vector3(0.10f, frameY, 0.12f), steel);

            float tongueTipZ = railLen * 0.5f + 0.48f;
            Build.Part("Tongue", PrimitiveType.Cube, t,
                new Vector3(0f, frameY, (frontBunkZ + tongueTipZ) * 0.5f),
                new Vector3(0.09f, 0.07f, tongueTipZ - frontBunkZ), steel);
            Build.Part("JockeyPost", PrimitiveType.Cylinder, t,
                new Vector3(0f, frameY * 0.5f, tongueTipZ - 0.10f),
                new Vector3(0.07f, frameY * 0.5f, 0.07f), rimMat);
            Build.Part("JockeyFoot", PrimitiveType.Cylinder, t,
                new Vector3(0f, 0.02f, tongueTipZ - 0.10f),
                new Vector3(0.18f, 0.02f, 0.18f), steel);
        }

        static void BuildBoatCradleBunk(Transform parent, string name, float z, float spanW,
                                        float baseY, float topY, Material steel, Material padMat)
        {
            var bunk = Build.Empty(name, parent, new Vector3(0f, 0f, z)).transform;
            float postH = Mathf.Max(0.10f, topY - baseY);
            float postX = spanW * 0.42f;

            Build.Part("Post_L", PrimitiveType.Cube, bunk,
                new Vector3(-postX, baseY + postH * 0.5f, 0f), new Vector3(0.08f, postH, 0.10f), steel);
            Build.Part("Post_R", PrimitiveType.Cube, bunk,
                new Vector3( postX, baseY + postH * 0.5f, 0f), new Vector3(0.08f, postH, 0.10f), steel);
            Build.Part("KeelPad", PrimitiveType.Cube, bunk,
                new Vector3(0f, topY - 0.02f, 0f), new Vector3(0.32f, 0.09f, 0.22f), padMat);

            float bunkW = spanW * 0.54f;
            Build.Part("Pad_L", PrimitiveType.Cube, bunk,
                new Vector3(-postX * 0.88f, topY + 0.05f, 0f),
                new Vector3(bunkW, 0.11f, 0.28f), padMat, new Vector3(0f, 0f, -22f));
            Build.Part("Pad_R", PrimitiveType.Cube, bunk,
                new Vector3( postX * 0.88f, topY + 0.05f, 0f),
                new Vector3(bunkW, 0.11f, 0.28f), padMat, new Vector3(0f, 0f,  22f));
        }

        void BuildPlaneStandAndChocks(Bounds planeBounds)
        {
            _standRoot = Build.Empty("PlaneStand", _turntableRoot, Vector3.zero);
            Transform t = _standRoot.transform;

            float length = Mathf.Clamp(planeBounds.size.z, 3.6f, 5.8f);
            float tailJackZ = -length * 0.34f;

            // Sample actual aft fuselage/tail underside height so the jack saddle touches cleanly.
            float measuredTailY = ComputeOpaqueMinYInZBand(
                _machineHolder.transform, _turntableRoot,
                tailJackZ - 0.50f, tailJackZ + 0.50f,
                planeBounds.size.y * 0.36f);
            float jackHeight = Mathf.Clamp(measuredTailY + 0.02f, 0.42f, 0.92f);

            Material steel = MatFactory.Solid(new Color(0.24f, 0.27f, 0.34f), 0.45f, 0.45f);
            Material safetyYellow = MatFactory.Solid(Palette.Gold, 0.42f, 0.10f);
            Material padMat = MatFactory.Solid(new Color(0.14f, 0.15f, 0.19f), 0.16f, 0f);
            Material chrome = MatFactory.Solid(Palette.Chrome, 0.82f, 0.72f);

            var jack = Build.Empty("TailJack", t, new Vector3(0f, 0f, tailJackZ)).transform;
            Build.Part("BaseBar_X", PrimitiveType.Cube, jack,
                new Vector3(0f, 0.035f, 0f), new Vector3(0.76f, 0.07f, 0.12f), steel);
            Build.Part("BaseBar_Z", PrimitiveType.Cube, jack,
                new Vector3(0f, 0.035f, 0f), new Vector3(0.12f, 0.07f, 0.68f), steel);

            float sleeveH = jackHeight * 0.60f;
            Build.Part("OuterColumn", PrimitiveType.Cylinder, jack,
                new Vector3(0f, sleeveH * 0.5f + 0.04f, 0f),
                new Vector3(0.14f, sleeveH * 0.5f, 0.14f), safetyYellow);
            Build.Part("InnerScrew", PrimitiveType.Cylinder, jack,
                new Vector3(0f, jackHeight * 0.5f, 0f),
                new Vector3(0.085f, jackHeight * 0.5f, 0.085f), chrome);

            for (int side = -1; side <= 1; side += 2)
            {
                Build.Part("Brace_" + (side < 0 ? "L" : "R"), PrimitiveType.Cube, jack,
                    new Vector3(side * 0.18f, sleeveH * 0.42f, 0f),
                    new Vector3(0.06f, sleeveH * 0.88f, 0.06f), steel, new Vector3(0f, 0f, side * 26f));
            }

            Build.Part("SaddleBase", PrimitiveType.Cube, jack,
                new Vector3(0f, jackHeight, 0f), new Vector3(0.32f, 0.07f, 0.24f), padMat);
            Build.Part("SaddleWing_L", PrimitiveType.Cube, jack,
                new Vector3(-0.16f, jackHeight + 0.06f, 0f),
                new Vector3(0.20f, 0.07f, 0.24f), padMat, new Vector3(0f, 0f, -32f));
            Build.Part("SaddleWing_R", PrimitiveType.Cube, jack,
                new Vector3( 0.16f, jackHeight + 0.06f, 0f),
                new Vector3(0.20f, 0.07f, 0.24f), padMat, new Vector3(0f, 0f,  32f));

            // Yellow rubber wheel chocks flush on y = 0 hugging the measured main landing gear tyres.
            float chockX, chockZ;
            MeasurePlaneMainWheelXZ(_machineHolder.transform, _turntableRoot, planeBounds, out chockX, out chockZ);
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                Build.Part("ChockF_" + tag, PrimitiveType.Cube, t,
                    new Vector3(side * chockX, 0.055f, chockZ + 0.26f),
                    new Vector3(0.24f, 0.11f, 0.14f), safetyYellow, new Vector3(18f, 0f, 0f));
                Build.Part("ChockR_" + tag, PrimitiveType.Cube, t,
                    new Vector3(side * chockX, 0.055f, chockZ - 0.26f),
                    new Vector3(0.24f, 0.11f, 0.14f), safetyYellow, new Vector3(-18f, 0f, 0f));
            }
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
        /// Scans real machine + stand + upgrade vertices once in stage space at the hero yaw and
        /// records the 14 directional extreme points on the actual surface (no empty-air AABB bloat).
        /// </summary>
        void BuildMachineHeroHull(Transform targetRoot, Transform stageSpace)
        {
            for (int d = 0; d < HullDirCount; d++)
            {
                _hullMaxDot[d] = float.NegativeInfinity;
                _machineHullPoints[d] = Vector3.zero;
            }
            _hasMachineHull = false;

            var renderers = targetRoot.GetComponentsInChildren<Renderer>(false);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (!ShouldIncludeMachineRenderer(r)) continue;

                MeshFilter mf = r.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    Matrix4x4 toStage = stageSpace.worldToLocalMatrix * r.transform.localToWorldMatrix;
                    Mesh mesh = mf.sharedMesh;

                    if (mesh.isReadable)
                    {
                        Vector3[] verts = mesh.vertices;
                        for (int k = 0; k < verts.Length; k++)
                            FeedHullPoint(toStage.MultiplyPoint3x4(verts[k]));
                        continue;
                    }

                    Vector3[] craftedPos;
                    Vector3 craftedOffset;
                    if (TryGetCraftedSectionPositions(r, out craftedPos, out craftedOffset))
                    {
                        for (int k = 0; k < craftedPos.Length; k++)
                            FeedHullPoint(toStage.MultiplyPoint3x4(craftedPos[k] - craftedOffset));
                        continue;
                    }

                    Bounds b = mesh.bounds;
                    Vector3 c = b.center;
                    Vector3 e = b.extents;
                    for (int sx = -1; sx <= 1; sx += 2)
                        for (int sy = -1; sy <= 1; sy += 2)
                            for (int sz = -1; sz <= 1; sz += 2)
                                FeedHullPoint(toStage.MultiplyPoint3x4(new Vector3(c.x + sx * e.x, c.y + sy * e.y, c.z + sz * e.z)));
                }
            }

            if (!_hasMachineHull)
            {
                Quaternion heroYaw = Quaternion.Euler(0f, DefaultMachineYawDeg, 0f);
                Vector3 c = _machineLocalBounds.center;
                Vector3 e = _machineLocalBounds.extents;
                for (int sx = -1; sx <= 1; sx += 2)
                    for (int sy = -1; sy <= 1; sy += 2)
                        for (int sz = -1; sz <= 1; sz += 2)
                            FeedHullPoint(heroYaw * new Vector3(c.x + sx * e.x, c.y + sy * e.y, c.z + sz * e.z));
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
                    _machineHullPoints[d] = p;
                }
            }
        }

        /// <summary>
        /// Finds the camera-closest ground-contact point (y = 0) of the wheels / tracks / stand
        /// at the hero yaw so the front tyres sit cleanly on the target vertical screen line.
        /// </summary>
        Vector3 ComputeMachineFrontFloorContact(Transform turntable, Transform stageSpace)
        {
            float bestZ = float.MaxValue;
            Vector3 bestPt = Vector3.zero;
            bool found = false;

            if (_machineVisual != null && _machineVisual.Wheels != null && _machineVisual.Wheels.Length > 0)
            {
                for (int i = 0; i < _machineVisual.Wheels.Length; i++)
                {
                    Transform w = _machineVisual.Wheels[i];
                    if (w == null || !w.gameObject.activeInHierarchy) continue;
                    Vector3 sp = stageSpace.InverseTransformPoint(w.position);
                    if (sp.z < bestZ)
                    {
                        bestZ = sp.z;
                        bestPt = new Vector3(sp.x, 0f, sp.z);
                        found = true;
                    }
                }
            }

            if (!found)
            {
                // Scan lowest ground-contact vertices (y <= 0.18 m) on wheels, tracks, trailer or plane gear.
                var renderers = turntable.GetComponentsInChildren<Renderer>(false);
                for (int i = 0; i < renderers.Length; i++)
                {
                    Renderer r = renderers[i];
                    if (!ShouldIncludeMachineRenderer(r)) continue;
                    MeshFilter mf = r.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null) continue;

                    Matrix4x4 toStage = stageSpace.worldToLocalMatrix * r.transform.localToWorldMatrix;
                    Bounds b = mf.sharedMesh.bounds;
                    Vector3 c = b.center;
                    Vector3 e = b.extents;
                    for (int sx = -1; sx <= 1; sx += 2)
                        for (int sy = -1; sy <= 1; sy += 2)
                            for (int sz = -1; sz <= 1; sz += 2)
                            {
                                Vector3 sp = toStage.MultiplyPoint3x4(new Vector3(c.x + sx * e.x, c.y + sy * e.y, c.z + sz * e.z));
                                if (sp.y <= 0.18f && sp.z < bestZ)
                                {
                                    bestZ = sp.z;
                                    bestPt = new Vector3(sp.x, 0f, sp.z);
                                    found = true;
                                }
                            }
                }
            }

            return found ? bestPt : Vector3.zero;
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

            _upgradeSparks = ps;
        }

        void EmitUpgradeSparks(Vector3 worldPos)
        {
            if (_upgradeSparks == null) return;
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
        //  STANDING SHOWCASE RIDER (CRAFTED + CLASSIC FALLBACK)
        // ================================================================================

        void RebuildRider(string riderId, LookTier tier, bool triggerWave)
        {
            if (_riderRoot != null)
            {
                DetachAndDestroy(_riderRoot.gameObject);
                _riderRoot = null;
            }
            _rider = default(RiderRigCache);

            _riderRoot = Build.Empty("ShowcaseRider_" + riderId, _stageRoot.transform, _riderLocalPos).transform;
            _riderRoot.localRotation = Quaternion.Euler(0f, RiderFacingYawDeg, 0f);

            bool builtCrafted = false;
            if (tier != LookTier.Classic)
            {
                bool preferHi = tier >= LookTier.Balanced;
                CraftedAsset asset = RiderCatalog.LoadAsset(riderId, preferHi);
                if (asset == null && preferHi)
                    asset = RiderCatalog.LoadAsset(riderId, false);

                if (asset != null)
                {
                    var rigGo = Build.Empty("RiderRig", _riderRoot, Vector3.zero);
                    var rig = rigGo.AddComponent<RiderRig>();
                    if (rig.Init(asset, RiderCatalog.SectionsForShowcase(), Color.white, true))
                    {
                        var state = new RiderState { Vehicle = VehicleType.Car };
                        rig.SetState(in state);
                        CacheRiderBones(rig);
                        builtCrafted = true;
                    }
                    else
                    {
                        DetachAndDestroy(rigGo);
                    }
                }
            }

            if (!builtCrafted)
                BuildFallbackStandingRider(_riderRoot, riderId);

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

        void BuildFallbackStandingRider(Transform parent, string riderId)
        {
            int idx = Mathf.Max(0, RiderCatalog.IndexOf(riderId));
            Color suitCol = Palette.BodyColor(idx);
            Color skinCol = DriverStyle.SkinTones[idx % DriverStyle.SkinTones.Length];
            Color hairCol = idx == 4 ? new Color(0.86f, 0.86f, 0.90f)
                          : idx == 2 ? new Color(0.28f, 0.20f, 0.16f)
                          : new Color(0.16f, 0.12f, 0.10f);

            Material suit = MatFactory.Solid(suitCol, 0.36f);
            Material trim = MatFactory.Solid(Palette.Darker(suitCol, 0.35f), 0.30f);
            Material skin = MatFactory.Solid(skinCol, 0.24f);
            Material hair = MatFactory.Solid(hairCol, 0.22f);
            Material boot = MatFactory.Solid(new Color(0.18f, 0.18f, 0.24f), 0.30f);

            var hips = Build.Empty("Hips", parent, new Vector3(0f, 0.88f, 0f)).transform;
            var legL = Build.Empty("LegL", hips, new Vector3(-0.13f, 0f, 0f)).transform;
            Build.Part("Limb", PrimitiveType.Capsule, legL, new Vector3(0f, -0.44f, 0f), new Vector3(0.20f, 0.44f, 0.20f), boot);
            var legR = Build.Empty("LegR", hips, new Vector3( 0.13f, 0f, 0f)).transform;
            Build.Part("Limb", PrimitiveType.Capsule, legR, new Vector3(0f, -0.44f, 0f), new Vector3(0.20f, 0.44f, 0.20f), boot);

            var torso = Build.Empty("Torso", hips, new Vector3(0f, 0.08f, 0f)).transform;
            Build.Part("Chest", PrimitiveType.Capsule, torso, new Vector3(0f, 0.24f, 0f), new Vector3(0.46f, 0.36f, 0.32f), suit);
            Build.Part("Belt", PrimitiveType.Cylinder, torso, new Vector3(0f, 0.02f, 0f), new Vector3(0.44f, 0.05f, 0.32f), trim);

            var head = Build.Empty("Head", torso, new Vector3(0f, 0.66f, 0f)).transform;
            Build.Part("Skull", PrimitiveType.Sphere, head, Vector3.zero, new Vector3(0.34f, 0.36f, 0.34f), skin);
            Build.Part("Hair", PrimitiveType.Sphere, head, new Vector3(0f, 0.08f, -0.04f), new Vector3(0.37f, 0.30f, 0.36f), hair);

            var armL = Build.Empty("ArmL", torso, new Vector3(-0.28f, 0.44f, 0f)).transform;
            Build.Part("Limb", PrimitiveType.Capsule, armL, new Vector3(0f, -0.24f, 0f), new Vector3(0.14f, 0.26f, 0.14f), suit);
            var armR = Build.Empty("ArmR", torso, new Vector3( 0.28f, 0.44f, 0f)).transform;
            Build.Part("Limb", PrimitiveType.Capsule, armR, new Vector3(0f, -0.24f, 0f), new Vector3(0.14f, 0.26f, 0.14f), suit);

            _rider.FallbackHips = hips;
            _rider.FallbackTorso = torso;
            _rider.FallbackHead = head;
            _rider.FallbackArmL = armL;
            _rider.FallbackArmR = armR;
            _rider.FallbackLegL = legL;
            _rider.FallbackLegR = legR;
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
        }

        void LateUpdate()
        {
            if (!IsVisible) return;

            float udt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);

            // Re-fit projection cleanly if the Game View or screen orientation changes aspect ratio.
            if (_cameraBound && _boundCamera != null)
            {
                float curAspect = ResolveCameraAspect(_boundCamera);
                if (Mathf.Abs(curAspect - _framedAspect) > 0.004f)
                {
                    ComputeFraming(curAspect);
                    ApplyCameraPoseToBound();
                }
            }

            if (_riderRoot != null)
            {
                if (_rider.Rig != null && _rider.Rig.IsInitialized)
                    ApplyCraftedRiderPose(udt);
                else
                    ApplyFallbackRiderPose(udt);
            }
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
            float targetChestRoll = -4.8f - sway * 0.9f + _fistBlend * 3.5f;
            _curChestRoll = Mathf.Lerp(_curChestRoll, targetChestRoll, lookSmooth);

            // 1. Contrapposto weight shift onto right leg (+X in rider space) + breathing.
            float legLen = _rider.LegR.Valid ? (_rider.LegR.UpperLen + _rider.LegR.LowerLen) : 0.78f;
            float baseHipDrop = -Mathf.Clamp(legLen * 0.038f, 0.022f, 0.044f);
            float hipShiftX = 0.054f + sway * 0.008f;
            float hipDropY = baseHipDrop + breath * 0.006f + _fistBlend * 0.012f;
            float hipShiftZ = 0.008f;
            float hipRoll = 5.2f + sway * 0.8f;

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
                _rider.ClavL.localRotation = Quaternion.Euler(0f, 0f, breath * 1.4f - 2.5f);
            if (_rider.ClavR != null)
            {
                float rLift = _waveBlend * 14f + _fistBlend * 12f;
                _rider.ClavR.localRotation = Quaternion.Euler(-_fistBlend * 6f, 0f, -breath * 1.4f + 2.5f + rLift);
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
                    _rider.FootLBindLocal.x - 0.042f,
                    _rider.FootLBindLocal.y,
                    _rider.FootLBindLocal.z + 0.098f));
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
                Vector3 idleHandL = shL
                    - right * (0.15f * reachL)
                    - up * ((0.90f - breath * 0.015f) * reachL)
                    + fwd * (0.14f * reachL);
                Vector3 fistHandL = shL
                    - right * (0.18f * reachL)
                    - up * (0.76f * reachL)
                    + fwd * (0.28f * reachL);
                Vector3 targetL = Vector3.Lerp(idleHandL, fistHandL, _fistBlend);
                Vector3 poleL = (-right * 0.72f - up * 0.25f - fwd * 0.65f).normalized;
                SolveTwoBoneLimb(in _rider.ArmL, targetL, poleL, scale);
            }

            if (_rider.ArmR.Valid)
            {
                float reachR = (_rider.ArmR.UpperLen + _rider.ArmR.LowerLen) * scale;
                Vector3 shR = _rider.ArmR.Upper.position;

                Vector3 idleHandR = shR
                    + right * (0.14f * reachR)
                    - up * ((0.91f - breath * 0.015f) * reachR)
                    + fwd * (0.13f * reachR);
                Vector3 idlePoleR = (right * 0.72f - up * 0.25f - fwd * 0.65f).normalized;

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

        void ApplyFallbackRiderPose(float dt)
        {
            if (_rider.FallbackHips == null) return;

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

            _rider.FallbackHips.localPosition = new Vector3(0.04f + sway * 0.008f, 0.87f + breath * 0.008f, 0f);
            _rider.FallbackHips.localRotation = Quaternion.Euler(0f, -4f, 4.5f);

            if (_rider.FallbackLegL != null)
                _rider.FallbackLegL.localRotation = Quaternion.Euler(-9f, -12f, -6f);
            if (_rider.FallbackLegR != null)
                _rider.FallbackLegR.localRotation = Quaternion.Euler(2f, 6f, -3f);

            if (_rider.FallbackTorso != null)
                _rider.FallbackTorso.localRotation = Quaternion.Euler(_curChestPitch, _curChestYaw, -4.5f);

            if (_rider.FallbackHead != null)
                _rider.FallbackHead.localRotation = Quaternion.Euler(_curHeadPitch, _curHeadYaw, _curHeadRoll);

            if (_rider.FallbackArmL != null)
                _rider.FallbackArmL.localRotation = Quaternion.Euler(4f - _fistBlend * 18f, 0f, -12f - breath * 1.5f);

            if (_rider.FallbackArmR != null)
            {
                Quaternion idleRot = Quaternion.Euler(4f, 0f, 12f + breath * 1.5f);
                Quaternion waveRot = Quaternion.Euler(-16f, 0f, 144f + Mathf.Sin(_gestureTimer * 9.6f) * 24f);
                Quaternion fistRot = Quaternion.Euler(-95f - Mathf.Sin(_gestureTimer * 11.2f) * 22f, -12f, 18f);

                Quaternion r = idleRot;
                if (_waveBlend > 0.001f) r = Quaternion.Slerp(r, waveRot, _waveBlend);
                if (_fistBlend > 0.001f) r = Quaternion.Slerp(r, fistRot, _fistBlend);
                _rider.FallbackArmR.localRotation = r;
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
        //  ASPECT-AWARE CAMERA FRAMING & LENS SHIFT (4:3 TO 21:9, ALL 6 MACHINES + UPGRADES)
        // ================================================================================

        void ComputeFraming(float aspect)
        {
            float safeAspect = Mathf.Clamp(aspect, 0.8f, 3.0f);
            _framedAspect = safeAspect;

            bool isMenu = _scene == Scene.Menu;
            float pitchDeg = isMenu ? MenuPitchDeg : GaragePitchDeg;
            Quaternion camRot = Quaternion.Euler(pitchDeg, 0f, 0f);
            Vector3 camRight = camRot * Vector3.right;
            Vector3 camUp = camRot * Vector3.up;
            Vector3 camFwd = camRot * Vector3.forward;

            BuildRiderFitCorners();

            Vector3 focusLocal = new Vector3(0f, Mathf.Clamp(_machineLocalBounds.center.y, 0.62f, 1.15f), 0f);
            Vector3 floorAnchorLocal = _machineFloorContactStage;

            // Viewport target boxes (u = 0 left..1 right, v = 0 bottom..1 top; screen Y% = (1 - v) * 100):
            // - Garage: combined rider+machine in [20.8%..71.8%], machine up to 45.5% width, wheels at ~78% Y (v = 0.22),
            //           rider head >= 11% Y (v <= 0.89), machine top >= 12% Y (v <= 0.88), lowest foot/wheel <= 80% Y (v >= 0.20).
            // - Menu:   machine up to 42.5% width centred near x = 70%, wheels at ~66% Y (v = 0.34, above Today's Race),
            //           combined rider+machine in [39.5%..96.0%] (calm left 38% clear), rider head >= 6% Y (v <= 0.94),
            //           machine top >= 11.5% Y (v <= 0.885, below star/coin pills), lowest foot/wheel <= 72.5% Y (v >= 0.275).
            float uMin = isMenu ? 0.395f : 0.208f;
            float uMax = isMenu ? 0.960f : 0.718f;
            float maxCombinedW = (uMax - uMin) * 2f;
            float maxMachineW = (isMenu ? 0.425f : 0.455f) * 2f;

            float vWheelTarget = isMenu ? 0.340f : 0.220f;
            float vRiderHeadMax = isMenu ? 0.940f : 0.890f;
            float vMachineTopMax = isMenu ? 0.885f : 0.880f;
            float vBottomMin = isMenu ? 0.275f : 0.200f;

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

            float dist = 5.4f;
            float mPxMin = 0f, mPxMax = 0f, mPyMin = 0f, mPyMax = 0f;
            float rPxMin = 0f, rPxMax = 0f, rPyMin = 0f, rPyMax = 0f;
            float pyWheelAnchor = 0f;

            for (int iter = 0; iter < 8; iter++)
            {
                Vector3 camLocal = focusLocal - camFwd * dist;
                EvaluateProjectedBounds(camLocal, camRight, camUp, camFwd, tanHalfH, tanHalfV,
                    floorAnchorLocal,
                    out mPxMin, out mPxMax, out mPyMin, out mPyMax,
                    out rPxMin, out rPxMax, out rPyMin, out rPyMax,
                    out pyWheelAnchor);

                float cPxMin = Mathf.Min(mPxMin, rPxMin);
                float cPxMax = Mathf.Max(mPxMax, rPxMax);
                float cPyMin = Mathf.Min(mPyMin, rPyMin);

                float ratioCombinedW = (cPxMax - cPxMin) / maxCombinedW;
                float ratioMachineW = (mPxMax - mPxMin) / maxMachineW;
                float ratioRiderH = (rPyMax - cPyMin) / allowRiderTotalH;
                float ratioMachH = (mPyMax - cPyMin) / allowMachTotalH;
                float ratioRiderAbove = (rPyMax - pyWheelAnchor) / allowRiderAbove;
                float ratioMachAbove = (mPyMax - pyWheelAnchor) / allowMachAbove;

                float ratioW = Mathf.Max(ratioCombinedW, ratioMachineW);
                float ratioH = Mathf.Max(Mathf.Max(ratioRiderH, ratioMachH), Mathf.Max(ratioRiderAbove, ratioMachAbove));
                float ratio = Mathf.Max(ratioW, ratioH);

                // Keep rider strictly in front of near clip with safe depth margin.
                float minSafeDist = Mathf.Max(2.9f, -_riderLocalPos.z + 1.85f);
                dist = Mathf.Clamp(dist * Mathf.Clamp(ratio, 0.55f, 1.85f), minSafeDist, 18f);
            }

            Vector3 finalCamLocal = focusLocal - camFwd * dist;
            EvaluateProjectedBounds(finalCamLocal, camRight, camUp, camFwd, tanHalfH, tanHalfV,
                floorAnchorLocal,
                out mPxMin, out mPxMax, out mPyMin, out mPyMax,
                out rPxMin, out rPxMax, out rPyMin, out rPyMax,
                out pyWheelAnchor);

            float combPxMin = Mathf.Min(mPxMin, rPxMin);
            float combPxMax = Mathf.Max(mPxMax, rPxMax);
            float combPyMin = Mathf.Min(mPyMin, rPyMin);

            // Horizontal lens shift:
            // - Menu: aim machine centre at x = 70% while keeping rider >= 39.5% and machine right <= 96.0%.
            // - Garage: centre rider+machine cleanly inside [20.8%..71.8%] between rider column and upgrade cards.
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

            // Vertical lens shift: pin wheel floor contact to 78% (Garage) or 66% (Menu) from top,
            // clamped so head/roof never clips top UI and feet/wheels never drop behind bottom UI.
            float shiftY = ndcWheelY - pyWheelAnchor;
            float maxShiftY = Mathf.Min(ndcRiderHeadMaxY - rPyMax, ndcMachTopMaxY - mPyMax);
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

        void EvaluateProjectedBounds(
            Vector3 camLocal, Vector3 camRight, Vector3 camUp, Vector3 camFwd,
            float tanHalfH, float tanHalfV,
            Vector3 floorAnchorLocal,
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
                for (int i = 0; i < HullDirCount; i++)
                {
                    Vector3 rel = _machineHullPoints[i] - camLocal;
                    float cz = Mathf.Max(0.4f, Vector3.Dot(rel, camFwd));
                    float px = Vector3.Dot(rel, camRight) / (cz * tanHalfH);
                    float py = Vector3.Dot(rel, camUp) / (cz * tanHalfV);
                    if (px < mPxMin) mPxMin = px;
                    if (px > mPxMax) mPxMax = px;
                    if (py < mPyMin) mPyMin = py;
                    if (py > mPyMax) mPyMax = py;
                }
            }
            else
            {
                mPxMin = -0.3f; mPxMax = 0.3f; mPyMin = -0.3f; mPyMax = 0.3f;
            }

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

            float pyFrontWheel = ProjectY(floorAnchorLocal - camLocal, camUp, camFwd, tanHalfV);
            // Anchor on the lowest machine wheel/ground contact so tyres sit cleanly on the target line.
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
            _boundCamera.clearFlags = CameraClearFlags.SolidColor;
            _boundCamera.backgroundColor = _scene == Scene.Menu ? MenuSkyColor : GarageSkyColor;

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
                _boundCamera.clearFlags = _savedClearFlags;
                _boundCamera.backgroundColor = _savedBgColor;
                _boundCamera.transform.SetPositionAndRotation(_savedCamPos, _savedCamRot);
            }

            if (_boundFollow != null)
                _boundFollow.enabled = _savedFollowEnabled;

            _boundCamera = null;
            _boundFollow = null;
        }
    }
}
