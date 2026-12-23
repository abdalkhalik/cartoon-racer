using System;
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

        static readonly Color GoldTrim = Palette.Gold;
        static readonly Color SilverTrim = new Color(0.76f, 0.82f, 0.90f);
        static readonly Color BronzeTrim = new Color(0.84f, 0.54f, 0.28f);
        static readonly Color StepBodyColor = new Color(0.94f, 0.95f, 0.98f);
        static readonly Color PlaqueBgColor = new Color(0.11f, 0.14f, 0.24f);

        // ---- public state --------------------------------------------------------------
        public bool IsVisible { get; private set; }

        /// <summary>World-space camera pose that frames the three steps, riders and parked machine.</summary>
        public Pose CameraPose { get; private set; }

        /// <summary>Recommended vertical FOV when framing the podium with the game camera.</summary>
        public float CameraFov { get { return DefaultCameraFov; } }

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
            // Primitive fallback pivots when crafted rider assets are absent
            public Transform FallbackArmL;
            public Transform FallbackArmR;
            public Transform FallbackHead;
            public float PhaseOffset;
        }

        readonly RiderSlot[] _slots = new RiderSlot[3];
        int _slotCount;

        GameObject _stageRoot;
        Mesh _backdropMesh;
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

            cam.transform.SetPositionAndRotation(CameraPose.position, CameraPose.rotation);
            cam.fieldOfView = DefaultCameraFov;
        }

        /// <summary>Tears down the podium stage, particles, procedural meshes and restores the camera.</summary>
        public void Hide()
        {
            IsVisible = false;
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
        }

        // ================================================================================
        //  STAGE CONSTRUCTION
        // ================================================================================

        void ShowInternal(string[] riderIds, VehicleType vehicleType, Color paint, int paintIndex,
                          string playerId, TrackDefinition levelDef)
        {
            Hide();

            TrackDefinition def = ResolveLevelDefinition(levelDef);
            bool richLook = LookSettings.Current >= LookTier.Best;

            _stageRoot = new GameObject("PodiumStage");
            _stageRoot.transform.SetParent(transform, false);
            _stageRoot.transform.position = StageOrigin;
            _stageRoot.transform.rotation = Quaternion.identity;
            Transform root = _stageRoot.transform;

            BuildBackdropAndFloor(root, def);
            BuildSteps(root, def);
            BuildLighting(root, def);
            BuildParkedMachine(root, vehicleType, paint, paintIndex, richLook);
            BuildRiders(root, riderIds, playerId, richLook);

            // Compute camera pose framing the stage from +Z looking toward -Z.
            Vector3 camWorldPos = StageOrigin + new Vector3(0f, 2.10f, 7.85f);
            Vector3 lookTarget = StageOrigin + new Vector3(0f, 1.58f, -0.45f);
            CameraPose = new Pose(camWorldPos, Quaternion.LookRotation(lookTarget - camWorldPos, Vector3.up));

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

            // Calm matte stage floor disc.
            Material floorMat = MatFactory.Solid(Palette.Darker(floorBase, 0.18f), 0.15f, 0f);
            var floor = Build.Part("Floor", PrimitiveType.Cylinder, root,
                new Vector3(0f, -0.10f, -0.8f), new Vector3(22f, 0.10f, 22f), floorMat);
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

            // Plain smooth curved backdrop wall in the level's sky/palette colour.
            _backdropMesh = BuildCurvedBackdropMesh(12.8f, 12.0f, 175f, 24);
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

        void BuildParkedMachine(Transform root, VehicleType vehicleType, Color paint, int paintIndex, bool richLook)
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

            // Boats sit cleanly on low dark cradle chocks so the V-hull never floats in mid-air.
            if (vehicleType.IsWater())
            {
                Material chockMat = MatFactory.Solid(PlaqueBgColor, 0.25f, 0.1f);
                Build.Part("Cradle_F", PrimitiveType.Cube, machineRoot.transform,
                    new Vector3(0f, 0.18f, 0.95f), new Vector3(1.25f, 0.34f, 0.22f), chockMat);
                Build.Part("Cradle_R", PrimitiveType.Cube, machineRoot.transform,
                    new Vector3(0f, 0.18f, -1.05f), new Vector3(1.35f, 0.34f, 0.22f), chockMat);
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
                        visual = LookSettings.Current == LookTier.Classic
                            ? CarVisualBuilder.Create(machineRoot.transform, paint)
                            : CarKitBuilder.Create(machineRoot.transform, paint, archetype);
                        break;
                }
            }
            finally
            {
                DriverVisualBuilder.NextRiderId = prevRiderId;
                DriverVisualBuilder.NextRiderHi = prevRiderHi;
                DriverVisualBuilder.NextVehicleType = prevVehicle;
            }

            // Remove seated driver from the parked vehicle so the rider is only on the podium step.
            if (visual != null && visual.Driver != null)
            {
                Build.SafeDestroy(visual.Driver.gameObject);
                visual.Driver = null;
                visual.Rider = null;
            }

            // Strip any colliders or audio sources defensively.
            var cols = machineRoot.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++) Build.SafeDestroy(cols[i]);
            var audio = machineRoot.GetComponentsInChildren<AudioSource>(true);
            for (int i = 0; i < audio.Length; i++) Build.SafeDestroy(audio[i]);

            if (!richLook)
                Build.NoShadowRecursive(machineRoot);
        }

        void BuildRiders(Transform root, string[] riderIds, string playerId, bool richLook)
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

                // Crafted showcase rider (podium section set: body, face, hair).
                // Hi model for all three on the Best (Rich) look tier, lo otherwise.
                RiderRig rig = DriverVisualBuilder.CreateShowcase(
                    holder, id, Color.white, richLook, "PodiumRider_" + id);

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
                else
                {
                    BuildFallbackStandingRider(holder, i, ref slot);
                }

                _slots[_slotCount++] = slot;
            }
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

        static void BuildFallbackStandingRider(Transform parent, int slotIndex, ref RiderSlot slot)
        {
            Color suitCol = Palette.BodyColor(slotIndex);
            Color skinCol = DriverStyle.SkinTones[slotIndex % DriverStyle.SkinTones.Length];
            Material suit = MatFactory.Solid(suitCol, 0.35f);
            Material skin = MatFactory.Solid(skinCol, 0.25f);
            Material dark = MatFactory.Solid(new Color(0.18f, 0.18f, 0.24f), 0.3f);

            Build.Part("LegL", PrimitiveType.Capsule, parent, new Vector3(-0.14f, 0.44f, 0f), new Vector3(0.20f, 0.44f, 0.20f), dark);
            Build.Part("LegR", PrimitiveType.Capsule, parent, new Vector3( 0.14f, 0.44f, 0f), new Vector3(0.20f, 0.44f, 0.20f), dark);
            Build.Part("Torso", PrimitiveType.Capsule, parent, new Vector3(0f, 1.05f, 0f), new Vector3(0.46f, 0.36f, 0.32f), suit);

            var headPivot = Build.Empty("Head", parent, new Vector3(0f, 1.52f, 0f)).transform;
            Build.Part("Skull", PrimitiveType.Sphere, headPivot, Vector3.zero, new Vector3(0.34f, 0.36f, 0.34f), skin);

            var armL = Build.Empty("ArmL", parent, new Vector3(-0.28f, 1.32f, 0f)).transform;
            Build.Part("Limb", PrimitiveType.Capsule, armL, new Vector3(0f, -0.24f, 0f), new Vector3(0.14f, 0.26f, 0.14f), suit);

            var armR = Build.Empty("ArmR", parent, new Vector3(0.28f, 1.32f, 0f)).transform;
            Build.Part("Limb", PrimitiveType.Capsule, armR, new Vector3(0f, -0.24f, 0f), new Vector3(0.14f, 0.26f, 0.14f), suit);

            slot.FallbackHead = headPivot;
            slot.FallbackArmL = armL;
            slot.FallbackArmR = armR;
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

            for (int i = 0; i < _slotCount; i++)
            {
                RiderSlot slot = _slots[i];
                if (slot.Root == null) continue;

                float t = _animTime + slot.PhaseOffset;
                if (slot.Rig != null)
                {
                    if (slot.Pose == PodiumPoseKind.Wave)
                        ApplyWaveOverlay(in slot, t);
                    else if (slot.Pose == PodiumPoseKind.Clap)
                        ApplyClapOverlay(in slot, t);
                    // PodiumPoseKind.Cheer is driven natively by RiderRig (RiderState.Celebrate = true).
                }
                else
                {
                    ApplyFallbackPose(in slot, t);
                }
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

        static void ApplyFallbackPose(in RiderSlot slot, float t)
        {
            if (slot.FallbackArmL == null || slot.FallbackArmR == null) return;

            switch (slot.Pose)
            {
                case PodiumPoseKind.Cheer:
                    float pump = Mathf.Sin(t * 8.5f) * 18f;
                    slot.FallbackArmR.localRotation = Quaternion.Euler(0f, 0f, 155f + pump);
                    slot.FallbackArmL.localRotation = Quaternion.Euler(0f, 0f, -18f);
                    break;
                case PodiumPoseKind.Wave:
                    float wave = Mathf.Sin(t * 7.2f) * 24f;
                    slot.FallbackArmR.localRotation = Quaternion.Euler(0f, 0f, 145f + wave);
                    slot.FallbackArmL.localRotation = Quaternion.Euler(0f, 0f, -15f);
                    break;
                case PodiumPoseKind.Clap:
                    float clap = (0.5f - 0.5f * Mathf.Cos(t * 10.5f)) * 22f;
                    slot.FallbackArmL.localRotation = Quaternion.Euler(-65f, 26f - clap, 0f);
                    slot.FallbackArmR.localRotation = Quaternion.Euler(-65f, -26f + clap, 0f);
                    break;
            }

            if (slot.FallbackHead != null)
                slot.FallbackHead.localRotation = Quaternion.Euler(Mathf.Sin(t * 4f) * 5f, Mathf.Sin(t * 2f) * 10f, 0f);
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
