using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Procedural victory podium stage built far from the track (no RenderTexture or second camera
    /// pass needed — the main game camera jumps to <see cref="CameraPose"/>, culling the track for
    /// free on mobile tile-based GPUs). Features three round numbered steps (0.95 / 0.65 / 0.40 m),
    /// soft key lighting, a plain level-coloured curved backdrop, confetti streamers from
    /// <see cref="FX"/>, the top three riders from <see cref="RiderCatalog"/> in the podium section
    /// set (hi model for all three on the Best/Rich look, lo otherwise), and the player's machine
    /// parked behind the winner step. Zero per-frame allocations.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class Podium : MonoBehaviour
    {
        public static readonly Vector3 StageOrigin = new Vector3(2400f, 0f, 2400f);

        public const float Step1Height = 0.95f;
        public const float Step2Height = 0.65f;
        public const float Step3Height = 0.40f;
        public const float DefaultCameraFov = 44f;

        const float Step1Radius = 0.94f;
        const float Step2Radius = 0.85f;
        const float Step3Radius = 0.85f;
        const float SideStepX = 1.86f;
        const float SideStepZ = -0.10f;

        const float ConfettiInterval = 5.5f;

        // Aspect-aware podium framing (keeps >= 1.6 including 20:9 pixel-for-pixel unchanged).
        const float NarrowAspectThreshold = 1.6f;        // below 1.6 move camera back & up into panel gap
        const float NarrowHalfSpanX = 2.48f;             // m: covers 2nd/3rd place riders + waving arm
        const float NarrowFreeHalfNdcX = 0.35f;          // leaves outer 31%+ panels clear on both sides (x in 32.5%..67.5%)
        const float NarrowFloorTargetScreenY = 0.795f;   // step front base sits at ~79.5% (<= 80%, above bottom bar)
        const float NarrowMaxFov = 50f;                  // deg: mild FOV assist only below 4:3 (e.g. 1:1 split screen)
        const float AspectSmoothRate = 8.0f;             // 1/s: smooth camera refit on rotation / split screen

        static readonly Color GoldTrim = Palette.Gold;
        static readonly Color SilverTrim = new Color(0.76f, 0.82f, 0.90f);
        static readonly Color BronzeTrim = new Color(0.84f, 0.54f, 0.28f);
        static readonly Color StepBodyColor = new Color(0.94f, 0.95f, 0.98f);
        static readonly Color PlaqueBgColor = new Color(0.11f, 0.14f, 0.24f);

        static Material _lightBlobMat;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _lightBlobMat = null;
        }

        static Material LightBlobMaterial()
        {
            if (_lightBlobMat == null)
            {
                _lightBlobMat = MatFactory.TransparentSurface(
                    FXTextures.SoftPuff,
                    new Color(0.04f, 0.06f, 0.12f, 0.56f),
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

        /// <summary>World-space camera pose that frames the three steps, riders and parked machine.</summary>
        public Pose CameraPose { get; private set; }

        /// <summary>Recommended vertical FOV when framing the podium with the game camera.</summary>
        public float CameraFov { get { return _currentCameraFov; } }

        /// <summary>World-space focal centre of the podium stage.</summary>
        public Vector3 StageCenter { get { return StageOrigin + new Vector3(0f, 1.55f, -0.40f); } }

        // ---- rider pose overlay state (preallocated for 3 places, zero per-frame GC) ---
        enum PodiumPoseKind
        {
            None = 0,
            Cheer = 1, // 1st place: native RiderRig Celebrate pose
            Wave = 2,  // 2nd place: post-RiderRig bone overlay (missing in RiderRig)
            Clap = 3   // 3rd place: post-RiderRig bone overlay (missing in RiderRig)
        }

        struct ArmBind
        {
            public Transform Upper;
            public Transform Lower;
            public Transform Hand;
            public Vector3 UpperAxis;
            public Vector3 LowerAxis;
            public float UpperLen;
            public float LowerLen;
            public bool Valid;
        }

        struct RiderSlot
        {
            public PodiumPoseKind Pose;
            public Transform Root;
            public RiderRig Rig;
            public Transform Chest;
            public Transform Head;
            public ArmBind ArmL;
            public ArmBind ArmR;
            public float PhaseOffset;
        }

        readonly RiderSlot[] _slots = new RiderSlot[3];
        int _slotCount;

        GameObject _stageRoot;
        Mesh _backdropMesh;
        Mesh _stageBlobMesh;
        Mesh _machineBlobMesh;
        readonly List<Mesh> _realOwnedMeshes = new List<Mesh>(8);
        bool _builtReal;
        ParticleSystem _confetti;
        Color _confettiColorA;
        Color _confettiColorB;
        float _confettiTimer;
        float _animTime;

        // Optional camera ownership when ApplyToCamera is used
        Camera _boundCamera;
        CameraFollow _boundFollow;
        bool _savedFollowEnabled;
        float _savedCameraFov = 62f;
        bool _cameraBound;
        float _currentCameraFov = DefaultCameraFov;
        float _smoothAspect = 16f / 9f;
        float _framedAspect = -1f;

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
        /// Builds and shows the podium for up to three finishing riders (<paramref name="riderIds"/>
        /// in 1st, 2nd, 3rd order), with the player's machine parked behind the winner step.
        /// </summary>
        public void Show(string[] riderIds, VehicleType vehicleType, Color paint,
                         string playerId = null, TrackDefinition levelDef = null)
        {
            int paintIndex = FindClosestPaletteIndex(paint);
            ShowInternal(riderIds, vehicleType, paint, paintIndex, playerId, levelDef);
        }

        /// <summary>
        /// Overload accepting a <see cref="Palette"/> paint index directly.
        /// </summary>
        public void Show(string[] riderIds, VehicleType vehicleType, int paintIndex,
                         string playerId = null, TrackDefinition levelDef = null)
        {
            ShowInternal(riderIds, vehicleType, Palette.BodyColor(paintIndex), paintIndex, playerId, levelDef);
        }

        /// <summary>
        /// Moves the main game camera directly to <see cref="CameraPose"/> (disabling
        /// <see cref="CameraFollow"/> while open) and restores both automatically in <see cref="Hide"/>.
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
            _savedFollowEnabled = cf != null && cf.enabled;
            if (cf != null) cf.enabled = false;
            _cameraBound = true;

            _smoothAspect = ResolveCameraAspect(cam);
            ApplyAspectFraming(_smoothAspect, true);
        }

        /// <summary>Tears down the podium stage, particles, procedural meshes and restores the camera.</summary>
        public void Hide()
        {
            IsVisible = false;
            _builtReal = false;
            _slotCount = 0;
            for (int i = 0; i < _slots.Length; i++)
                _slots[i] = default(RiderSlot);

            RestoreBoundCamera();

            if (_confetti != null)
            {
                Build.SafeDestroy(_confetti.gameObject);
                _confetti = null;
            }

            if (_stageRoot != null)
            {
                Build.SafeDestroy(_stageRoot);
                _stageRoot = null;
            }

            if (_backdropMesh != null)
            {
                Build.SafeDestroy(_backdropMesh);
                _backdropMesh = null;
            }

            if (_stageBlobMesh != null)
            {
                Build.SafeDestroy(_stageBlobMesh);
                _stageBlobMesh = null;
            }

            if (_machineBlobMesh != null)
            {
                Build.SafeDestroy(_machineBlobMesh);
                _machineBlobMesh = null;
            }

            for (int i = 0; i < _realOwnedMeshes.Count; i++)
            {
                if (_realOwnedMeshes[i] != null)
                    Build.SafeDestroy(_realOwnedMeshes[i]);
            }
            _realOwnedMeshes.Clear();
        }

        // ================================================================================
        //  STAGE CONSTRUCTION
        // ================================================================================

        void ShowInternal(string[] riderIds, VehicleType vehicleType, Color paint, int paintIndex,
                          string playerId, TrackDefinition levelDef)
        {
            Hide();

            TrackDefinition def = ResolveLevelDefinition(levelDef);
            bool isLight = LookSettings.Current == LookTier.Classic;
            bool richLook = LookSettings.Current >= LookTier.Best;
            bool useReal = !isLight && RealLook.Active;
            _builtReal = useReal;

            _stageRoot = new GameObject("PodiumStage");
            _stageRoot.transform.SetParent(transform, false);
            _stageRoot.transform.position = StageOrigin;
            _stageRoot.transform.rotation = Quaternion.identity;
            Transform root = _stageRoot.transform;

            if (useReal)
            {
                RealStage.BuildPodium(root, def, LookSettings.Current, _realOwnedMeshes);
            }
            else
            {
                BuildBackdropAndFloor(root, def);
                BuildSteps(root, def);
            }
            BuildLighting(root, def);
            BuildParkedMachine(root, vehicleType, paint, paintIndex, richLook, isLight);
            BuildRiders(root, riderIds, playerId, richLook, isLight);

            if (isLight)
            {
                BuildStageBlobShadows(root);
                ConfigureRenderersForLight(_stageRoot);
            }

            // Compute camera pose framing the stage from +Z looking toward -Z (aspect-aware below 1.6).
            _framedAspect = -1f;
            _smoothAspect = ResolveCameraAspect(_boundCamera != null ? _boundCamera : Camera.main);
            Pose initPose;
            float initFov;
            ComputeCameraFramingForAspect(_smoothAspect, out initPose, out initFov);
            CameraPose = initPose;
            _currentCameraFov = initFov;
            _framedAspect = _smoothAspect;

            _confettiColorA = def != null ? def.DecorA : Palette.Gold;
            _confettiColorB = def != null ? def.DecorB : new Color(0.35f, 0.85f, 1f);
            if (ColorSqrDiff(_confettiColorA, _confettiColorB) < 0.08f)
                _confettiColorB = Palette.Gold;

            _animTime = 0f;
            _confettiTimer = ConfettiInterval;
            SpawnConfettiBurst();

            IsVisible = true;
        }

        void BuildBackdropAndFloor(Transform root, TrackDefinition def)
        {
            Color skyCol = def != null ? def.Sky : Palette.Sky;
            Color floorBase = def != null ? Color.Lerp(def.Road, def.Ground, 0.30f) : Palette.Road;
            Color accentCol = def != null ? def.Curb : Palette.Gold;

            // Calm matte stage floor disc (sized wide enough for 4:3 pull-back and 21:9 ultrawide).
            Material floorMat = MatFactory.Solid(Palette.Darker(floorBase, 0.18f), 0.15f, 0f);
            var floor = Build.Part("Floor", PrimitiveType.Cylinder, root,
                new Vector3(0f, -0.10f, -0.8f), new Vector3(34f, 0.10f, 34f), floorMat);
            var floorMr = floor.GetComponent<MeshRenderer>();
            if (floorMr != null)
            {
                floorMr.shadowCastingMode = ShadowCastingMode.Off;
                floorMr.receiveShadows = true;
            }

            // Subtle stage rim ring around the podium pad (level accent colour).
            Material padMat = MatFactory.Solid(Palette.Darker(floorBase, 0.34f), 0.25f, 0f);
            var stagePad = Build.Part("StagePad", PrimitiveType.Cylinder, root,
                new Vector3(0f, -0.02f, -1.2f), new Vector3(11.4f, 0.04f, 11.4f), padMat);
            var padMr = stagePad.GetComponent<MeshRenderer>();
            if (padMr != null)
            {
                padMr.shadowCastingMode = ShadowCastingMode.Off;
                padMr.receiveShadows = true;
            }

            Material trimMat = MatFactory.Solid(accentCol, 0.40f, 0.05f);
            var stageTrim = Build.Part("StageTrim", PrimitiveType.Cylinder, root,
                new Vector3(0f, -0.03f, -1.2f), new Vector3(11.75f, 0.03f, 11.75f), trimMat);
            var trimMr = stageTrim.GetComponent<MeshRenderer>();
            if (trimMr != null)
            {
                trimMr.shadowCastingMode = ShadowCastingMode.Off;
                trimMr.receiveShadows = false;
            }

            // Plain smooth curved backdrop wall in the level's sky/palette colour (wraps wide for 4:3 & 21:9).
            _backdropMesh = BuildCurvedBackdropMesh(16.0f, 15.5f, 205f, 28);
            Color backdropCol = Color.Lerp(skyCol, new Color(0.18f, 0.22f, 0.32f), 0.14f);
            Material backdropMat = MatFactory.Solid(backdropCol, 0.06f, 0f);
            var backdropGo = Build.MeshObject("Backdrop", root, _backdropMesh, backdropMat, false);
            backdropGo.transform.localPosition = new Vector3(0f, -0.5f, 0.8f);
            var backdropMr = backdropGo.GetComponent<MeshRenderer>();
            if (backdropMr != null)
            {
                backdropMr.shadowCastingMode = ShadowCastingMode.Off;
                backdropMr.receiveShadows = false;
            }
        }

        void BuildSteps(Transform root, TrackDefinition def)
        {
            Color stepAccent = def != null ? Color.Lerp(StepBodyColor, def.Sky, 0.08f) : StepBodyColor;
            Material stepMat = MatFactory.Solid(stepAccent, 0.42f, 0.04f);
            Material baseMat = MatFactory.Solid(PlaqueBgColor, 0.35f, 0.08f);

            // Viewer faces -Z, so viewer's left is +X (2nd) and viewer's right is -X (3rd).
            BuildSingleStep(root, "Step_1", 1, new Vector3(0f, 0f, 0f),
                Step1Height, Step1Radius, stepMat, MatFactory.Solid(GoldTrim, 0.65f, 0.35f), baseMat, GoldTrim);

            BuildSingleStep(root, "Step_2", 2, new Vector3(SideStepX, 0f, SideStepZ),
                Step2Height, Step2Radius, stepMat, MatFactory.Solid(SilverTrim, 0.65f, 0.35f), baseMat, SilverTrim);

            BuildSingleStep(root, "Step_3", 3, new Vector3(-SideStepX, 0f, SideStepZ),
                Step3Height, Step3Radius, stepMat, MatFactory.Solid(BronzeTrim, 0.60f, 0.30f), baseMat, BronzeTrim);
        }

        static void BuildSingleStep(Transform parent, string name, int place, Vector3 basePos,
                                    float height, float radius, Material bodyMat, Material trimMat,
                                    Material plaqueMat, Color numeralColor)
        {
            var stepRoot = Build.Empty(name, parent, basePos).transform;
            float diam = radius * 2f;

            // Main round drum: Unity Cylinder has native height 2.0 and diameter 1.0.
            Build.Part("Drum", PrimitiveType.Cylinder, stepRoot,
                new Vector3(0f, height * 0.5f, 0f), new Vector3(diam, height * 0.5f, diam), bodyMat);

            // Top cap ring (flush with y = height) and subtle bottom plinth ring.
            Build.Part("TopRim", PrimitiveType.Cylinder, stepRoot,
                new Vector3(0f, height - 0.03f, 0f), new Vector3(diam + 0.08f, 0.03f, diam + 0.08f), trimMat);

            Build.Part("BaseRim", PrimitiveType.Cylinder, stepRoot,
                new Vector3(0f, 0.025f, 0f), new Vector3(diam + 0.10f, 0.025f, diam + 0.10f), plaqueMat);

            // Front number medallion on the +Z face (facing the camera).
            float plaqueDiam = Mathf.Min(0.46f, height * 0.78f);
            float plaqueY = height * 0.50f;
            var plaque = Build.Part("NumberPlaque", PrimitiveType.Cylinder, stepRoot,
                new Vector3(0f, plaqueY, radius + 0.015f),
                new Vector3(plaqueDiam, 0.02f, plaqueDiam), plaqueMat, new Vector3(90f, 0f, 0f));
            Build.NoShadowRecursive(plaque);

            // Rotate numeral holder 180 deg around Y so local +X runs left-to-right from the camera.
            var numPivot = Build.Empty("PlaceNumber_" + place, stepRoot,
                new Vector3(0f, plaqueY, radius + 0.042f)).transform;
            numPivot.localRotation = Quaternion.Euler(0f, 180f, 0f);

            float numH = plaqueDiam * 0.58f;
            Material numMat = MatFactory.Glow(numeralColor, 1.35f);
            BuildPlaceNumeral(numPivot, place, numH, numMat);
            Build.NoShadowRecursive(numPivot.gameObject);
        }

        /// <summary>
        /// Builds a clean, chunky geometric numeral (1, 2 or 3) out of cubes in the pivot's XY plane.
        /// No font assets, no extra Canvas draw calls, and reads crisp at every resolution.
        /// </summary>
        static void BuildPlaceNumeral(Transform pivot, int place, float h, Material mat)
        {
            float t = h * 0.22f; // bar thickness
            float w = h * 0.62f; // numeral width
            float d = 0.024f;    // extrusion depth
            float halfH = h * 0.5f;
            float halfW = w * 0.5f;

            switch (place)
            {
                case 1:
                    // Vertical stem + small top-left serif + flat base bar.
                    Build.Part("Stem", PrimitiveType.Cube, pivot,
                        new Vector3(0f, 0f, 0f), new Vector3(t, h, d), mat);
                    Build.Part("Serif", PrimitiveType.Cube, pivot,
                        new Vector3(-t * 0.72f, halfH - t * 0.65f, 0f), new Vector3(t * 0.95f, t * 0.78f, d), mat,
                        new Vector3(0f, 0f, 24f));
                    Build.Part("Base", PrimitiveType.Cube, pivot,
                        new Vector3(0f, -halfH + t * 0.45f, 0f), new Vector3(w * 0.95f, t * 0.90f, d), mat);
                    break;

                case 2:
                    Build.Part("Top", PrimitiveType.Cube, pivot,
                        new Vector3(0f, halfH - t * 0.5f, 0f), new Vector3(w, t, d), mat);
                    Build.Part("UpperR", PrimitiveType.Cube, pivot,
                        new Vector3(halfW - t * 0.5f, halfH * 0.5f, 0f), new Vector3(t, halfH, d), mat);
                    Build.Part("Mid", PrimitiveType.Cube, pivot,
                        new Vector3(0f, 0f, 0f), new Vector3(w, t, d), mat);
                    Build.Part("LowerL", PrimitiveType.Cube, pivot,
                        new Vector3(-halfW + t * 0.5f, -halfH * 0.5f, 0f), new Vector3(t, halfH, d), mat);
                    Build.Part("Bot", PrimitiveType.Cube, pivot,
                        new Vector3(0f, -halfH + t * 0.5f, 0f), new Vector3(w, t, d), mat);
                    break;

                default:
                    Build.Part("Top", PrimitiveType.Cube, pivot,
                        new Vector3(0f, halfH - t * 0.5f, 0f), new Vector3(w, t, d), mat);
                    Build.Part("Mid", PrimitiveType.Cube, pivot,
                        new Vector3(0f, 0f, 0f), new Vector3(w * 0.88f, t, d), mat);
                    Build.Part("Bot", PrimitiveType.Cube, pivot,
                        new Vector3(0f, -halfH + t * 0.5f, 0f), new Vector3(w, t, d), mat);
                    Build.Part("Right", PrimitiveType.Cube, pivot,
                        new Vector3(halfW - t * 0.5f, 0f, 0f), new Vector3(t, h, d), mat);
                    break;
            }
        }

        void BuildLighting(Transform root, TrackDefinition def)
        {
            // Soft warm key light aimed across the three riders and parked machine.
            var keyGo = Build.Empty("KeyLight", root, new Vector3(3.4f, 6.0f, 6.8f));
            keyGo.transform.LookAt(root.TransformPoint(new Vector3(0f, 1.45f, -0.5f)));
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Spot;
            key.color = new Color(1.00f, 0.96f, 0.90f);
            key.intensity = 62f; // URP inverse-square falloff at ~7.5 m -> soft ~1.1 lux key
            key.range = 26f;
            key.spotAngle = 74f;
            key.innerSpotAngle = 36f;
            key.shadows = LightShadows.None;

            // Gentle cool fill light on Balanced/Best tiers to keep faces readable without harshness.
            if (LookSettings.Current >= LookTier.Balanced)
            {
                var fillGo = Build.Empty("FillLight", root, new Vector3(-4.6f, 3.2f, 4.6f));
                var fill = fillGo.AddComponent<Light>();
                fill.type = LightType.Point;
                Color skyTint = def != null ? def.Sky : Palette.Sky;
                fill.color = Color.Lerp(Color.white, skyTint, 0.35f);
                fill.intensity = 18f;
                fill.range = 16f;
                fill.shadows = LightShadows.None;
            }
        }

        void BuildParkedMachine(Transform root, VehicleType vehicleType, Color paint, int paintIndex, bool richLook, bool isLight)
        {
            Vector3 parkPos;
            Vector3 parkEuler;
            switch (vehicleType)
            {
                case VehicleType.Plane:
                    parkPos = new Vector3(0f, 0.04f, -4.25f);
                    parkEuler = new Vector3(0f, 22f, 0f);
                    break;
                case VehicleType.Bike:
                    parkPos = new Vector3(0f, 0f, -3.15f);
                    parkEuler = new Vector3(0f, 32f, -6f); // slight parked kickstand lean
                    break;
                case VehicleType.Boat:
                case VehicleType.Speedboat:
                    parkPos = new Vector3(0f, 0.04f, -3.75f);
                    parkEuler = new Vector3(0f, 26f, 0f);
                    break;
                default:
                    parkPos = new Vector3(0f, 0f, -3.55f);
                    parkEuler = new Vector3(0f, 26f, 0f);
                    break;
            }

            var machineRoot = Build.Empty("ParkedMachine", root, parkPos);
            machineRoot.transform.localRotation = Quaternion.Euler(parkEuler);

            // Boats sit cleanly on low cradle chocks so the V-hull never floats in mid-air.
            if (vehicleType.IsWater())
            {
                if (_builtReal)
                {
                    RealStage.BuildPodiumBoatChocks(machineRoot.transform, _realOwnedMeshes);
                }
                else
                {
                    Material chockMat = MatFactory.Solid(PlaqueBgColor, 0.25f, 0.1f);
                    Build.Part("Cradle_F", PrimitiveType.Cube, machineRoot.transform,
                        new Vector3(0f, 0.18f, 0.95f), new Vector3(1.25f, 0.34f, 0.22f), chockMat);
                    Build.Part("Cradle_R", PrimitiveType.Cube, machineRoot.transform,
                        new Vector3(0f, 0.18f, -1.05f), new Vector3(1.35f, 0.34f, 0.22f), chockMat);
                }
            }

            string prevRiderId = DriverVisualBuilder.NextRiderId;
            bool prevRiderHi = DriverVisualBuilder.NextRiderHi;
            VehicleType? prevVehicle = DriverVisualBuilder.NextVehicleType;

            CarVisual visual = null;
            try
            {
                DriverVisualBuilder.NextRiderId = RiderCatalog.Selected;
                DriverVisualBuilder.NextRiderHi = false;
                DriverVisualBuilder.NextVehicleType = vehicleType;

                CarArchetype archetype = CarArchetypes.ForIndex(paintIndex);
                switch (vehicleType)
                {
                    case VehicleType.Plane:
                        visual = PlaneVisualBuilder.Create(machineRoot.transform, paint);
                        break;
                    case VehicleType.Boat:
                        visual = BoatVisualBuilder.Create(machineRoot.transform, paint);
                        break;
                    case VehicleType.Bike:
                        visual = BikeVisualBuilder.Create(machineRoot.transform, paint);
                        break;
                    case VehicleType.Speedboat:
                        visual = SpeedboatVisualBuilder.Create(machineRoot.transform, paint);
                        break;
                    case VehicleType.Tank:
                        visual = TankVisualBuilder.Create(machineRoot.transform, paint);
                        break;
                    default:
                        visual = CarKitBuilder.Create(machineRoot.transform, paint, archetype);
                        break;
                }
            }
            finally
            {
                DriverVisualBuilder.NextRiderId = prevRiderId;
                DriverVisualBuilder.NextRiderHi = prevRiderHi;
                DriverVisualBuilder.NextVehicleType = prevVehicle;
            }

            // Detach & destroy seated driver from the parked vehicle so the rider is only on the step.
            if (visual != null && visual.Driver != null)
            {
                DetachAndDestroy(visual.Driver.gameObject);
                visual.Driver = null;
                visual.Rider = null;
            }
            var strayRigs = machineRoot.GetComponentsInChildren<RiderRig>(true);
            for (int i = 0; i < strayRigs.Length; i++)
                if (strayRigs[i] != null) DetachAndDestroy(strayRigs[i].gameObject);

            // Strip any colliders or audio sources defensively.
            var cols = machineRoot.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++) Build.SafeDestroy(cols[i]);
            var audio = machineRoot.GetComponentsInChildren<AudioSource>(true);
            for (int i = 0; i < audio.Length; i++) Build.SafeDestroy(audio[i]);

            if (!richLook && !_builtReal)
                Build.NoShadowRecursive(machineRoot);

            if (isLight)
                BuildParkedMachineBlobShadow(root, parkPos, parkEuler.y, visual, vehicleType);
        }

        void BuildRiders(Transform root, string[] riderIds, string playerId, bool richLook, bool isLight)
        {
            string fallbackPlayer = string.IsNullOrEmpty(playerId) ? RiderCatalog.Selected : RiderCatalog.NormalizeId(playerId);

            // Resolve up to 3 rider ids in 1st / 2nd / 3rd order.
            int count = riderIds != null && riderIds.Length > 0 ? Mathf.Min(3, riderIds.Length) : 1;
            _slotCount = 0;

            for (int i = 0; i < count; i++)
            {
                string rawId = (riderIds != null && i < riderIds.Length && !string.IsNullOrEmpty(riderIds[i]))
                    ? riderIds[i]
                    : (i == 0 ? fallbackPlayer : RiderCatalog.RivalFor(i - 1, fallbackPlayer));
                string id = RiderCatalog.NormalizeId(rawId);

                Vector3 stepTopPos;
                float yawDeg;
                PodiumPoseKind poseKind;
                switch (i)
                {
                    case 0:
                        stepTopPos = new Vector3(0f, Step1Height, 0f);
                        yawDeg = 0f;
                        poseKind = PodiumPoseKind.Cheer;
                        break;
                    case 1:
                        stepTopPos = new Vector3(SideStepX, Step2Height, SideStepZ);
                        yawDeg = -12f;
                        poseKind = PodiumPoseKind.Wave;
                        break;
                    default:
                        stepTopPos = new Vector3(-SideStepX, Step3Height, SideStepZ);
                        yawDeg = 12f;
                        poseKind = PodiumPoseKind.Clap;
                        break;
                }

                var holder = Build.Empty("RiderPlace_" + (i + 1), root, stepTopPos).transform;
                holder.localRotation = Quaternion.Euler(0f, yawDeg, 0f);

                var slot = new RiderSlot
                {
                    Pose = poseKind,
                    Root = holder,
                    PhaseOffset = i * 1.15f
                };

                // Sculpted showcase rider (podium section set: body, face, hair).
                // On Light: _lo if it holds a standing skeleton, else _hi. Never capsule placeholders.
                RiderRig rig = CreateStandingPodiumRider(holder, id, richLook, isLight);
                if (rig != null && rig.IsInitialized)
                {
                    rig.transform.localPosition = Vector3.zero;
                    rig.transform.localRotation = Quaternion.identity;
                    rig.transform.localScale = Vector3.one;

                    var state = new RiderState
                    {
                        Vehicle = VehicleType.Car,
                        Celebrate = poseKind == PodiumPoseKind.Cheer
                    };
                    rig.SetState(in state);

                    slot.Rig = rig;
                    Transform chestBone = rig.GetBone("chest");
                    if (chestBone == null) chestBone = rig.GetBone("spine");
                    if (chestBone == null) chestBone = rig.HipsBone;
                    slot.Chest = chestBone;
                    slot.Head = rig.HeadBone;
                    slot.ArmL = CaptureArmBind(rig.GetBone("upArmL"), rig.GetBone("foreArmL"), rig.GetBone("handL"));
                    slot.ArmR = CaptureArmBind(rig.GetBone("upArmR"), rig.GetBone("foreArmR"), rig.GetBone("handR"));
                }

                _slots[_slotCount++] = slot;
            }
        }

        static RiderRig CreateStandingPodiumRider(Transform parent, string riderId, bool richLook, bool isLight)
        {
            if (isLight)
            {
                RiderRig lo = TryCreateStandingRig(parent, riderId, hi: false, isLight: true);
                if (lo != null) return lo;
                return TryCreateStandingRig(parent, riderId, hi: true, isLight: true);
            }

            RiderRig primary = TryCreateStandingRig(parent, riderId, hi: richLook, isLight: false);
            if (primary != null) return primary;
            return TryCreateStandingRig(parent, riderId, hi: !richLook, isLight: false);
        }

        static RiderRig TryCreateStandingRig(Transform parent, string riderId, bool hi, bool isLight)
        {
            CraftedAsset asset = isLight
                ? CraftedAsset.Load(RiderCatalog.AssetName(riderId, hi))
                : RiderCatalog.LoadAsset(riderId, hi);
            if (asset == null) return null;

            var go = Build.Empty("PodiumRider_" + riderId, parent, Vector3.zero);
            var rig = go.AddComponent<RiderRig>();
            if (!rig.Init(asset, RiderCatalog.SectionsForShowcase(), Color.white, !isLight && hi))
            {
                DetachAndDestroy(go);
                return null;
            }

            // Ensure the asset contains the standing upper/lower skeleton needed for podium poses.
            if (rig.HipsBone == null
                || rig.GetBone("upArmL") == null || rig.GetBone("upArmR") == null
                || rig.GetBone("footL") == null || rig.GetBone("footR") == null)
            {
                DetachAndDestroy(go);
                return null;
            }

            return rig;
        }

        void BuildStageBlobShadows(Transform root)
        {
            var verts = new List<Vector3>(36);
            var norms = new List<Vector3>(36);
            var uvs = new List<Vector2>(36);
            var cols = new List<Color32>(36);
            var tris = new List<int>(54);

            // Soft base shadows anchoring the three podium steps on the floor.
            AddBlobQuad(verts, norms, uvs, cols, tris, 0f, 0.008f, 0f, Step1Radius * 2.55f, Step1Radius * 2.55f, 0.62f);
            AddBlobQuad(verts, norms, uvs, cols, tris, SideStepX, 0.008f, SideStepZ, Step2Radius * 2.55f, Step2Radius * 2.55f, 0.62f);
            AddBlobQuad(verts, norms, uvs, cols, tris, -SideStepX, 0.008f, SideStepZ, Step3Radius * 2.55f, Step3Radius * 2.55f, 0.62f);

            // Soft body + boot contact shadows directly under each standing rider on their step top.
            for (int i = 0; i < _slotCount; i++)
            {
                if (_slots[i].Rig == null || _slots[i].Root == null) continue;
                Vector3 sp = _slots[i].Root.localPosition;
                Vector3 right = _slots[i].Root.localRotation * Vector3.right;
                float topY = sp.y + 0.008f;
                AddBlobQuad(verts, norms, uvs, cols, tris, sp.x, topY, sp.z, 0.86f, 0.82f, 0.72f);
                AddBlobQuad(verts, norms, uvs, cols, tris, sp.x - right.x * 0.14f, topY + 0.002f, sp.z - right.z * 0.14f, 0.34f, 0.44f, 1.00f);
                AddBlobQuad(verts, norms, uvs, cols, tris, sp.x + right.x * 0.14f, topY + 0.002f, sp.z + right.z * 0.14f, 0.34f, 0.44f, 1.00f);
            }

            _stageBlobMesh = FinishBlobMesh("PodiumStageBlobShadows", verts, norms, uvs, cols, tris);
            Build.MeshObject("StageBlobShadows", root, _stageBlobMesh, LightBlobMaterial(), false);
        }

        void BuildParkedMachineBlobShadow(Transform stageRoot, Vector3 parkPos, float parkYawDeg,
                                          CarVisual visual, VehicleType vehicleType)
        {
            var shadowGo = Build.Empty("MachineBlobShadow", stageRoot, new Vector3(parkPos.x, 0f, parkPos.z));
            shadowGo.transform.localRotation = Quaternion.Euler(0f, parkYawDeg, 0f);
            Transform shadowTf = shadowGo.transform;

            var verts = new List<Vector3>(24);
            var norms = new List<Vector3>(24);
            var uvs = new List<Vector2>(24);
            var cols = new List<Color32>(24);
            var tris = new List<int>(36);

            float y = 0.008f;
            switch (vehicleType)
            {
                case VehicleType.Bike:
                    AddBlobQuad(verts, norms, uvs, cols, tris, 0f, y, 0f, 1.30f, 3.10f, 0.72f);
                    break;
                case VehicleType.Tank:
                    AddBlobQuad(verts, norms, uvs, cols, tris, 0f, y, 0f, 3.10f, 4.90f, 0.72f);
                    AddBlobQuad(verts, norms, uvs, cols, tris, -0.92f, y + 0.003f, 0f, 1.05f, 4.30f, 0.95f);
                    AddBlobQuad(verts, norms, uvs, cols, tris,  0.92f, y + 0.003f, 0f, 1.05f, 4.30f, 0.95f);
                    break;
                case VehicleType.Plane:
                    AddBlobQuad(verts, norms, uvs, cols, tris, 0f, y, 0.25f, 4.60f, 1.80f, 0.48f);
                    AddBlobQuad(verts, norms, uvs, cols, tris, 0f, y + 0.002f, -0.10f, 1.65f, 4.80f, 0.62f);
                    break;
                case VehicleType.Boat:
                case VehicleType.Speedboat:
                    AddBlobQuad(verts, norms, uvs, cols, tris, 0f, y, 0f, 2.30f, 5.20f, 0.74f);
                    break;
                default:
                    AddBlobQuad(verts, norms, uvs, cols, tris, 0f, y, 0f, 2.50f, 4.50f, 0.72f);
                    break;
            }

            // Add tight wheel contact ovals in horizontal floor space so tyres sit firmly even when tilted.
            if (vehicleType != VehicleType.Tank && vehicleType != VehicleType.Plane && !vehicleType.IsWater()
                && visual != null && visual.Wheels != null && visual.Wheels.Length > 0)
            {
                float blobW = vehicleType == VehicleType.Bike ? 0.44f : 0.72f;
                for (int i = 0; i < visual.Wheels.Length; i++)
                {
                    Transform w = visual.Wheels[i];
                    if (w == null || !w.gameObject.activeInHierarchy) continue;
                    Vector3 lp = shadowTf.InverseTransformPoint(w.position);
                    AddBlobQuad(verts, norms, uvs, cols, tris, lp.x, y + 0.003f, lp.z, blobW, 1.00f, 1.00f);
                }
            }

            _machineBlobMesh = FinishBlobMesh("PodiumMachineBlobShadow", verts, norms, uvs, cols, tris);
            var mf = shadowGo.AddComponent<MeshFilter>();
            mf.sharedMesh = _machineBlobMesh;
            var mr = shadowGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = LightBlobMaterial();
        }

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

        static void ConfigureRenderersForLight(GameObject root)
        {
            if (root == null) return;
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                r.lightProbeUsage = LightProbeUsage.Off;
            }
        }

        static void DetachAndDestroy(GameObject go)
        {
            if (go == null) return;
            go.transform.SetParent(null, false);
            go.SetActive(false);
            Build.SafeDestroy(go);
        }

        static ArmBind CaptureArmBind(Transform upper, Transform lower, Transform hand)
        {
            var bind = new ArmBind { Upper = upper, Lower = lower, Hand = hand };
            if (upper == null || lower == null || hand == null) return bind;

            Vector3 uVec = lower.localPosition;
            Vector3 lVec = hand.localPosition;
            float uLen = uVec.magnitude;
            float lLen = lVec.magnitude;
            if (uLen < 0.04f || lLen < 0.04f) return bind;

            bind.UpperLen = uLen;
            bind.LowerLen = lLen;
            bind.UpperAxis = uVec / uLen;
            bind.LowerAxis = lVec / lLen;
            bind.Valid = true;
            return bind;
        }

        // ================================================================================
        //  RUNTIME ANIMATION (POST-RIDERRIG WAVE & CLAP OVERLAY + CONFETTI REFRESH)
        // ================================================================================

        void Update()
        {
            if (!IsVisible) return;

            float udt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
            _animTime += udt;

            if (!FinishReplay.ReducedEffects)
            {
                _confettiTimer -= udt;
                if (_confettiTimer <= 0f)
                {
                    _confettiTimer = ConfettiInterval;
                    SpawnConfettiBurst();
                }
            }
        }

        void LateUpdate()
        {
            if (!IsVisible) return;

            if (_cameraBound && _boundCamera != null)
            {
                float udt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
                float liveAspect = ResolveCameraAspect(_boundCamera);
                if (Mathf.Abs(liveAspect - _smoothAspect) < 0.0005f)
                    _smoothAspect = liveAspect;
                else
                    _smoothAspect = Mathf.Lerp(_smoothAspect, liveAspect, 1f - Mathf.Exp(-AspectSmoothRate * udt));

                if (Mathf.Abs(_smoothAspect - _framedAspect) > 0.001f)
                    ApplyAspectFraming(_smoothAspect, false);
            }

            for (int i = 0; i < _slotCount; i++)
            {
                RiderSlot slot = _slots[i];
                if (slot.Root == null || slot.Rig == null) continue;

                float t = _animTime + slot.PhaseOffset;
                if (slot.Pose == PodiumPoseKind.Wave)
                    ApplyWaveOverlay(in slot, t);
                else if (slot.Pose == PodiumPoseKind.Clap)
                    ApplyClapOverlay(in slot, t);
                // PodiumPoseKind.Cheer is driven natively by RiderRig (RiderState.Celebrate = true).
            }
        }

        /// <summary>
        /// Wave pose overlay (2nd place) applied after <see cref="RiderRig.LateUpdate"/>:
        /// right hand raised and waving side-to-side, left hand relaxed near the hip, warm head tilt.
        /// </summary>
        static void ApplyWaveOverlay(in RiderSlot slot, float t)
        {
            Transform space = slot.Root;
            Vector3 chestPos = slot.Chest != null ? slot.Chest.position : space.TransformPoint(new Vector3(0f, 1.24f, 0f));
            Vector3 right = space.right;
            Vector3 up = space.up;
            Vector3 fwd = space.forward;
            float scale = Mathf.Max(0.1f, Mathf.Abs(space.lossyScale.y));

            float wave = Mathf.Sin(t * 7.2f);
            if (slot.ArmR.Valid)
            {
                Vector3 handRTarget = chestPos
                    + right * ((0.42f + 0.16f * wave) * scale)
                    + up * ((0.48f - 0.03f * wave * wave) * scale)
                    + fwd * (0.16f * scale);
                Vector3 poleR = (right * 0.78f - up * 0.58f - fwd * 0.22f).normalized;
                SolveTwoBoneArm(in slot.ArmR, handRTarget, poleR, scale);
            }

            if (slot.ArmL.Valid)
            {
                Vector3 handLTarget = chestPos
                    - right * (0.28f * scale)
                    - up * (0.34f * scale)
                    + fwd * (0.06f * scale);
                Vector3 poleL = (-right * 0.85f - up * 0.30f - fwd * 0.35f).normalized;
                SolveTwoBoneArm(in slot.ArmL, handLTarget, poleL, scale);
            }

            if (slot.Head != null)
            {
                slot.Head.localRotation = slot.Head.localRotation
                    * Quaternion.Euler(-4f + Mathf.Sin(t * 3.6f) * 3f, Mathf.Sin(t * 2.1f) * 10f, -wave * 5f);
            }
        }

        /// <summary>
        /// Clap pose overlay (3rd place) applied after <see cref="RiderRig.LateUpdate"/>:
        /// both hands brought together rhythmically in front of the chest with a cheerful nod.
        /// </summary>
        static void ApplyClapOverlay(in RiderSlot slot, float t)
        {
            Transform space = slot.Root;
            Vector3 chestPos = slot.Chest != null ? slot.Chest.position : space.TransformPoint(new Vector3(0f, 1.24f, 0f));
            Vector3 right = space.right;
            Vector3 up = space.up;
            Vector3 fwd = space.forward;
            float scale = Mathf.Max(0.1f, Mathf.Abs(space.lossyScale.y));

            float raw = 0.5f - 0.5f * Mathf.Cos(t * 10.5f);
            float open = raw * raw; // snappy contact at 0, open bounce at 1
            float halfGap = Mathf.Lerp(0.035f, 0.17f, open) * scale;
            float lift = (0.04f + (1f - open) * 0.025f) * scale;
            float reach = 0.36f * scale;

            if (slot.ArmL.Valid)
            {
                Vector3 handLTarget = chestPos - right * halfGap + up * lift + fwd * reach;
                Vector3 poleL = (-right * 0.78f - up * 0.58f - fwd * 0.22f).normalized;
                SolveTwoBoneArm(in slot.ArmL, handLTarget, poleL, scale);
            }

            if (slot.ArmR.Valid)
            {
                Vector3 handRTarget = chestPos + right * halfGap + up * lift + fwd * reach;
                Vector3 poleR = (right * 0.78f - up * 0.58f - fwd * 0.22f).normalized;
                SolveTwoBoneArm(in slot.ArmR, handRTarget, poleR, scale);
            }

            if (slot.Head != null)
            {
                float nod = (1f - open) * 6f - 2f;
                slot.Head.localRotation = slot.Head.localRotation
                    * Quaternion.Euler(nod, Mathf.Sin(t * 2.3f) * 8f, 0f);
            }
        }

        static void SolveTwoBoneArm(in ArmBind arm, Vector3 targetWorldPos, Vector3 poleWorldDir, float scale)
        {
            if (!arm.Valid || arm.Upper == null || arm.Lower == null) return;

            float l1 = arm.UpperLen * scale;
            float l2 = arm.LowerLen * scale;
            if (l1 < 1e-4f || l2 < 1e-4f) return;

            Vector3 a = arm.Upper.position;
            Vector3 toTarget = targetWorldPos - a;
            float dist = toTarget.magnitude;

            float maxReach = (l1 + l2) * 0.992f;
            float minReach = Mathf.Max(Mathf.Abs(l1 - l2) * 1.04f, 0.03f * scale);

            Vector3 dir;
            if (dist < 1e-5f)
            {
                dir = poleWorldDir.sqrMagnitude > 1e-5f ? poleWorldDir.normalized : Vector3.forward;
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

            Vector3 curUpperDir = arm.Upper.TransformDirection(arm.UpperAxis);
            if (curUpperDir.sqrMagnitude > 1e-6f)
                arm.Upper.rotation = Quaternion.FromToRotation(curUpperDir.normalized, upperDir) * arm.Upper.rotation;

            Vector3 curLowerDir = arm.Lower.TransformDirection(arm.LowerAxis);
            if (curLowerDir.sqrMagnitude > 1e-6f)
                arm.Lower.rotation = Quaternion.FromToRotation(curLowerDir.normalized, lowerDir) * arm.Lower.rotation;
        }

        // ================================================================================
        //  CONFETTI, CAMERA RESTORE & HELPERS
        // ================================================================================

        void SpawnConfettiBurst()
        {
            if (_confetti != null)
            {
                Build.SafeDestroy(_confetti.gameObject);
                _confetti = null;
            }
            // FX.Confetti offsets its emitter by +9 m Y; subtract 3.4 m so streamers fall from +5.6 m.
            Vector3 emitterAnchor = StageOrigin + new Vector3(0f, -3.4f, -0.25f);
            _confetti = FX.Confetti(emitterAnchor, _confettiColorA, _confettiColorB, 5.2f);
        }

        void ApplyAspectFraming(float aspect, bool force)
        {
            if (!force && Mathf.Abs(aspect - _framedAspect) <= 0.001f) return;

            Pose pose;
            float fov;
            ComputeCameraFramingForAspect(aspect, out pose, out fov);
            CameraPose = pose;
            _currentCameraFov = fov;
            _framedAspect = aspect;

            if (_cameraBound && _boundCamera != null)
            {
                _boundCamera.transform.SetPositionAndRotation(CameraPose.position, CameraPose.rotation);
                _boundCamera.fieldOfView = _currentCameraFov;
            }
        }

        static void ComputeCameraFramingForAspect(float aspect, out Pose pose, out float fov)
        {
            // Keep >= 1.6 (including 16:9, 20:9 phones and 21:9 ultrawide) pixel-for-pixel unchanged.
            if (aspect >= NarrowAspectThreshold)
            {
                Vector3 camPos = StageOrigin + new Vector3(0f, 2.10f, 7.85f);
                Vector3 lookTarget = StageOrigin + new Vector3(0f, 1.58f, -0.45f);
                pose = new Pose(camPos, Quaternion.LookRotation(lookTarget - camPos, Vector3.up));
                fov = DefaultCameraFov;
                return;
            }

            // Below aspect 1.6 (e.g. 4:3 tablet), move back and up so all three riders with raised
            // arms fit horizontally inside the free gap between the outer 31% panels and vertically
            // inside y 38%..80% of screen height (above the bottom coins/actions bar).
            float safeAspect = Mathf.Clamp(aspect, 0.75f, NarrowAspectThreshold);
            float narrowFovT = Mathf.Clamp01((1.30f - safeAspect) / 0.35f);
            fov = Mathf.Lerp(DefaultCameraFov, NarrowMaxFov, narrowFovT);

            float tanHalfV = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            float tanHalfH = tanHalfV * safeAspect;

            float zCam = Mathf.Clamp(NarrowHalfSpanX / Mathf.Max(0.05f, NarrowFreeHalfNdcX * tanHalfH), 9.6f, 16.2f);
            float camY = 2.10f + (zCam - 7.85f) * 0.28f;

            // Solve downward pitch so Step 1's front floor edge sits at NarrowFloorTargetScreenY (~79.5%).
            float floorHoriz = Mathf.Max(1f, zCam - Step1Radius);
            float alphaFloor = Mathf.Atan2(camY, floorHoriz);
            float betaFloor = Mathf.Atan((2f * NarrowFloorTargetScreenY - 1f) * tanHalfV);
            float pitchRad = Mathf.Clamp(alphaFloor - betaFloor, 0.01f, 0.35f);
            float lookY = camY - (zCam + 0.45f) * Mathf.Tan(pitchRad);

            Vector3 narrowCamPos = StageOrigin + new Vector3(0f, camY, zCam);
            Vector3 narrowLookTarget = StageOrigin + new Vector3(0f, lookY, -0.45f);
            pose = new Pose(narrowCamPos, Quaternion.LookRotation(narrowLookTarget - narrowCamPos, Vector3.up));
        }

        static float ResolveCameraAspect(Camera cam)
        {
            if (cam != null && cam.aspect > 0.1f) return cam.aspect;
            if (UnityEngine.Screen.height > 0) return UnityEngine.Screen.width / (float)UnityEngine.Screen.height;
            return 16f / 9f;
        }

        void RestoreBoundCamera()
        {
            if (!_cameraBound) return;
            _cameraBound = false;
            if (_boundCamera != null)
                _boundCamera.fieldOfView = _savedCameraFov;
            if (_boundFollow != null)
                _boundFollow.enabled = _savedFollowEnabled;
            _boundCamera = null;
            _boundFollow = null;
        }

        static TrackDefinition ResolveLevelDefinition(TrackDefinition explicitDef)
        {
            if (explicitDef != null) return explicitDef;
            GameDirector gd = GameDirector.Instance;
            if (gd != null)
            {
                if (gd.Track != null && gd.Track.Definition != null)
                    return gd.Track.Definition;
                if (gd.CurrentLevel >= 0 && gd.CurrentLevel < Levels.All.Length)
                    return Levels.All[gd.CurrentLevel].MakeDef();
            }
            return null;
        }

        static int FindClosestPaletteIndex(Color paint)
        {
            int best = 0;
            float bestDiff = float.MaxValue;
            for (int i = 0; i < Palette.CarBody.Length; i++)
            {
                float d = ColorSqrDiff(paint, Palette.CarBody[i]);
                if (d < bestDiff)
                {
                    bestDiff = d;
                    best = i;
                }
            }
            return best;
        }

        static float ColorSqrDiff(Color a, Color b)
        {
            float dr = a.r - b.r;
            float dg = a.g - b.g;
            float db = a.b - b.b;
            return dr * dr + dg * dg + db * db;
        }

        /// <summary>
        /// Builds a smooth inward-facing cylindrical arc mesh behind the podium (-Z side) with
        /// clockwise front faces facing the camera at +Z.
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
                // Sweep from -halfArc to +halfArc centered on -Z (angle = PI).
                float angle = Mathf.PI - halfArc + u * (halfArc * 2f);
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
                    // Clockwise winding when viewed from inside the arc (+Z looking toward -Z).
                    tris[ti] = a;
                    tris[ti + 1] = b;
                    tris[ti + 2] = c;
                    tris[ti + 3] = b;
                    tris[ti + 4] = d;
                    tris[ti + 5] = c;
                }
            }

            var mesh = new Mesh { name = "PodiumBackdropArc" };
            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
