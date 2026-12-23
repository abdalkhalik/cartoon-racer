using UnityEngine;

namespace CartoonRacer
{
    /// <summary>How the character is sitting — decides the torso lean and where the hands go.</summary>
    public enum DriverPose
    {
        Wheel,       // upright in a car, hands on the wheel
        Handlebars,  // hunched forward over a motorbike
        Yoke,        // leaning back in a cockpit
        Helm         // standing at a boat's helm
    }

    /// <summary>The colours one character is wearing. Derived from the vehicle's paint.</summary>
    public struct DriverStyle
    {
        public Color Skin;
        public Color Suit;
        public Color Helmet;
        public Color Glove;
        public bool Cap;      // captain's cap instead of a crash helmet

        public static readonly Color[] SkinTones =
        {
            new Color(0.99f, 0.84f, 0.69f),
            new Color(0.87f, 0.66f, 0.48f),
            new Color(0.68f, 0.47f, 0.32f),
            new Color(0.48f, 0.32f, 0.22f),
            new Color(0.36f, 0.24f, 0.17f)
        };

        public static DriverStyle For(Color bodyColor, int seed = 0)
        {
            return new DriverStyle
            {
                Skin = SkinTones[Mathf.Abs(seed) % SkinTones.Length],
                Suit = Palette.Darker(bodyColor, 0.42f),
                Helmet = bodyColor,
                Glove = new Color(0.96f, 0.96f, 0.98f),
                Cap = false
            };
        }
    }

    /// <summary>
    /// The little cartoon racer that sits in every vehicle: big round helmet, goggles, stubby
    /// arms reaching for the controls. Deliberately chunky so it reads from the chase camera.
    /// Driver parts are kept OUT of CarVisual.BodyRenderers so repainting or ghosting the
    /// vehicle never turns the character's face into bodywork.
    /// </summary>
    public static class DriverVisualBuilder
    {
        public const float BikeRiderScale = 1.45f;
        public const float CarRiderScale = 1.30f;
        public const float TankRiderScale = 1.30f;
        public const float BoatRiderScale = 1.35f;
        public const float SpeedboatRiderScale = 1.35f;
        public const float PlaneRiderScale = 1.30f;

        // ---- Named seat constants (vehicle space unless noted as turret-local) -------------

        // Crafted Rally Buggy (Machine_buggy: cushion (0, 0.665, -0.36), floor ~0.45, cage roof 2.06)
        public const float BuggyRiderScale = 1.30f;
        public static readonly Vector3 BuggyHipsPos = new Vector3(0f, 0.72f, -0.38f);
        public const float BuggyHipsPitchDeg = -8f;
        public const float BuggyChestPitchDeg = 14f;
        public static readonly Vector3 BuggyFootLeftPos = new Vector3(-0.20f, 0.45f, 0.36f);
        public static readonly Vector3 BuggyFootRightPos = new Vector3(0.20f, 0.45f, 0.36f);
        public const float BuggyFootPitchDeg = -28f;
        public const float BuggyFootToeOutDeg = 8f;

        // Crafted Open-Top Cars (cushion (0, 0.63, -0.42), floor ~0.47, steer (0, 1.095, 0.050) r 0.185 tilt 30)
        // Machine_roadster (ClassicGT): open cockpit, windscreen top ~y 1.50
        public const float RoadsterRiderScale = 1.30f;
        public static readonly Vector3 RoadsterHipsPos = new Vector3(0f, 0.68f, -0.44f);
        public const float RoadsterHipsPitchDeg = -8f;
        public const float RoadsterChestPitchDeg = 14f;
        public static readonly Vector3 RoadsterFootLeftPos = new Vector3(-0.18f, 0.47f, 0.28f);
        public static readonly Vector3 RoadsterFootRightPos = new Vector3(0.18f, 0.47f, 0.28f);
        public const float RoadsterFootPitchDeg = -28f;
        public const float RoadsterFootToeOutDeg = 7f;

        // Machine_cruiser (MuscleCoupe): open cockpit, windscreen top ~y 1.55, roll hoop behind seat up to y 1.83
        public const float CruiserRiderScale = 1.30f;
        public static readonly Vector3 CruiserHipsPos = new Vector3(0f, 0.70f, -0.42f);
        public const float CruiserHipsPitchDeg = -8f;
        public const float CruiserChestPitchDeg = 14f;
        public static readonly Vector3 CruiserFootLeftPos = new Vector3(-0.18f, 0.47f, 0.30f);
        public static readonly Vector3 CruiserFootRightPos = new Vector3(0.18f, 0.47f, 0.30f);
        public const float CruiserFootPitchDeg = -28f;
        public const float CruiserFootToeOutDeg = 7f;

        // Machine_pip (CityHatch): open cockpit, frame up to y 1.84 with surfboard at y 1.95 (helmet < 1.80)
        public const float PipRiderScale = 1.30f;
        public static readonly Vector3 PipHipsPos = new Vector3(0f, 0.60f, -0.42f);
        public const float PipHipsPitchDeg = -10f;
        public const float PipChestPitchDeg = 16f;
        public static readonly Vector3 PipFootLeftPos = new Vector3(-0.18f, 0.47f, 0.28f);
        public static readonly Vector3 PipFootRightPos = new Vector3(0.18f, 0.47f, 0.28f);
        public const float PipFootPitchDeg = -28f;
        public const float PipFootToeOutDeg = 7f;

        // Crafted Speedboat (Machine_speedboat: cushion (0, 0.85, -0.72), waterline ~0.45)
        public static readonly Vector3 SpeedboatHipsPos = new Vector3(0f, 0.92f, -0.70f);
        public const float SpeedboatHipsPitchDeg = -10f;
        public const float SpeedboatChestPitchDeg = 14f;
        public static readonly Vector3 SpeedboatFootLeftPos = new Vector3(-0.16f, 0.56f, 0.02f);
        public static readonly Vector3 SpeedboatFootRightPos = new Vector3(0.16f, 0.56f, 0.02f);
        public const float SpeedboatFootPitchDeg = -32f;
        public const float SpeedboatFootToeOutDeg = 6f;

        // Crafted Riverboat (Machine_riverboat: floor 0.60, standing behind helm z ~ -0.35)
        public const float RiverboatRiderScale = 1.35f;
        public static readonly Vector3 RiverboatHipsPos = new Vector3(0f, 1.46f, -0.35f);
        public const float RiverboatHipsPitchDeg = 14f;
        public const float RiverboatChestPitchDeg = 18f;
        public static readonly Vector3 RiverboatFootLeftPos = new Vector3(-0.23f, 0.60f, -0.28f);
        public static readonly Vector3 RiverboatFootRightPos = new Vector3(0.23f, 0.60f, -0.28f);
        public const float RiverboatFootToeOutDeg = 8f;

        // Crafted Stuntplane (Machine_stuntplane: cushion (0, 0.95, -0.20), stick (0, 0.80, 0.06))
        public static readonly Vector3 PlaneHipsPos = new Vector3(0f, 1.01f, -0.22f);
        public const float PlaneHipsPitchDeg = -8f;
        public const float PlaneChestPitchDeg = 12f;
        public static readonly Vector3 PlaneStickGripLocal = new Vector3(0f, 0.36f, -0.02f);
        public static readonly Vector3 PlaneThrottleHandPos = new Vector3(-0.34f, 1.16f, 0.06f);
        public static readonly Vector3 PlaneFootLeftPos = new Vector3(-0.15f, 0.72f, 0.56f);
        public static readonly Vector3 PlaneFootRightPos = new Vector3(0.15f, 0.72f, 0.56f);
        public const float PlaneFootPitchDeg = -34f;
        public const float PlaneFootToeOutDeg = 5f;

        // Crafted Tank (Machine_tank: turret (0, 1.30, -0.12), hatch ring (0, 1.87, -0.42) = (0, 0.57, -0.30) turret-local)
        public static readonly Vector3 TankHatchHipsLocal = new Vector3(0f, 0.40f, -0.30f);
        public const float TankHipsPitchDeg = 4f;
        public const float TankChestPitchDeg = 6f;
        public static readonly Vector3 TankHandLeftLocal = new Vector3(-0.28f, 0.61f, -0.02f);
        public static readonly Vector3 TankHandRightLocal = new Vector3(0.28f, 0.61f, -0.02f);
        public static readonly Vector3 TankFootLeftLocal = new Vector3(-0.14f, -0.45f, -0.05f);
        public static readonly Vector3 TankFootRightLocal = new Vector3(0.14f, -0.45f, -0.05f);

        // CarKit Closed-Cabin Cars (fitted to clear each car's RoofBotY while eyes centre in windows)
        public const float ClassicGTRiderScale = 1.26f;
        public static readonly Vector3 ClassicGTHipsPos = new Vector3(0f, 0.43f, -0.36f);
        public const float ClassicGTHipsPitchDeg = -10f;
        public const float ClassicGTChestPitchDeg = 14f;
        public static readonly Vector3 ClassicGTFootLeftPos = new Vector3(-0.16f, 0.42f, 0.22f);
        public static readonly Vector3 ClassicGTFootRightPos = new Vector3(0.16f, 0.42f, 0.22f);

        public const float CityHatchRiderScale = 1.30f;
        public static readonly Vector3 CityHatchHipsPos = new Vector3(0f, 0.64f, -0.30f);
        public const float CityHatchHipsPitchDeg = -4f;
        public const float CityHatchChestPitchDeg = 10f;
        public static readonly Vector3 CityHatchFootLeftPos = new Vector3(-0.16f, 0.48f, 0.34f);
        public static readonly Vector3 CityHatchFootRightPos = new Vector3(0.16f, 0.48f, 0.34f);

        public const float MuscleCoupeRiderScale = 1.22f;
        public static readonly Vector3 MuscleCoupeHipsPos = new Vector3(0f, 0.38f, -0.48f);
        public const float MuscleCoupeHipsPitchDeg = -12f;
        public const float MuscleCoupeChestPitchDeg = 10f;
        public static readonly Vector3 MuscleCoupeFootLeftPos = new Vector3(-0.16f, 0.38f, 0.10f);
        public static readonly Vector3 MuscleCoupeFootRightPos = new Vector3(0.16f, 0.38f, 0.10f);

        /// <summary>Builds the crafted seat for <c>Machine_buggy</c>.</summary>
        public static RiderSeat SeatForBuggy(Transform space, Transform gripL, Transform gripR)
        {
            return BuildOpenCarSeat(space, gripL, gripR,
                BuggyRiderScale, BuggyHipsPos, BuggyHipsPitchDeg, BuggyChestPitchDeg,
                BuggyFootLeftPos, BuggyFootRightPos, BuggyFootPitchDeg, BuggyFootToeOutDeg,
                new Vector3(-0.22f, 0.36f, 0.90f), new Vector3(0.22f, 0.36f, 0.90f));
        }

        /// <summary>Builds the crafted seat for <c>Machine_roadster</c> (<see cref="CarArchetype.ClassicGT"/>).</summary>
        public static RiderSeat SeatForRoadster(Transform space, Transform gripL, Transform gripR)
        {
            return BuildOpenCarSeat(space, gripL, gripR,
                RoadsterRiderScale, RoadsterHipsPos, RoadsterHipsPitchDeg, RoadsterChestPitchDeg,
                RoadsterFootLeftPos, RoadsterFootRightPos, RoadsterFootPitchDeg, RoadsterFootToeOutDeg,
                new Vector3(-0.18f, 0.30f, 0.94f), new Vector3(0.18f, 0.30f, 0.94f));
        }

        /// <summary>Builds the crafted seat for <c>Machine_cruiser</c> (<see cref="CarArchetype.MuscleCoupe"/>).</summary>
        public static RiderSeat SeatForCruiser(Transform space, Transform gripL, Transform gripR)
        {
            return BuildOpenCarSeat(space, gripL, gripR,
                CruiserRiderScale, CruiserHipsPos, CruiserHipsPitchDeg, CruiserChestPitchDeg,
                CruiserFootLeftPos, CruiserFootRightPos, CruiserFootPitchDeg, CruiserFootToeOutDeg,
                new Vector3(-0.18f, 0.30f, 0.94f), new Vector3(0.18f, 0.30f, 0.94f));
        }

        /// <summary>Builds the crafted seat for <c>Machine_pip</c> (<see cref="CarArchetype.CityHatch"/>).</summary>
        public static RiderSeat SeatForPip(Transform space, Transform gripL, Transform gripR)
        {
            return BuildOpenCarSeat(space, gripL, gripR,
                PipRiderScale, PipHipsPos, PipHipsPitchDeg, PipChestPitchDeg,
                PipFootLeftPos, PipFootRightPos, PipFootPitchDeg, PipFootToeOutDeg,
                new Vector3(-0.18f, 0.28f, 0.94f), new Vector3(0.18f, 0.28f, 0.94f));
        }

        /// <summary>Selects the matching crafted car seat for <paramref name="archetype"/>.</summary>
        public static RiderSeat SeatForCraftedCar(Transform space, CarArchetype archetype,
                                                  Transform gripL, Transform gripR)
        {
            switch (archetype)
            {
                case CarArchetype.RallyBuggy:  return SeatForBuggy(space, gripL, gripR);
                case CarArchetype.MuscleCoupe: return SeatForCruiser(space, gripL, gripR);
                case CarArchetype.CityHatch:   return SeatForPip(space, gripL, gripR);
                default:                       return SeatForRoadster(space, gripL, gripR);
            }
        }

        static RiderSeat BuildOpenCarSeat(Transform space, Transform gripL, Transform gripR,
                                          float scale, Vector3 hipsPos, float hipsPitchDeg, float chestPitchDeg,
                                          Vector3 footL, Vector3 footR, float footPitchDeg, float footToeOutDeg,
                                          Vector3 kneeL, Vector3 kneeR)
        {
            return new RiderSeat
            {
                Space = space,
                Scale = scale,
                HipsPos = hipsPos,
                HipsPitchDeg = hipsPitchDeg,
                ChestPitchDeg = chestPitchDeg,
                HandLeftTarget = gripL,
                HandLeftPos = Vector3.zero,
                HandLeftRot = Quaternion.identity,
                HandRightTarget = gripR,
                HandRightPos = Vector3.zero,
                HandRightRot = Quaternion.identity,
                FootLeftPos = footL,
                FootRightPos = footR,
                FootLeftRot = Quaternion.Euler(footPitchDeg, -footToeOutDeg, 0f),
                FootRightRot = Quaternion.Euler(footPitchDeg, footToeOutDeg, 0f),
                KneeLeftDir = kneeL.normalized,
                KneeRightDir = kneeR.normalized,
                ElbowLeftDir = new Vector3(-0.78f, -0.58f, -0.24f).normalized,
                ElbowRightDir = new Vector3(0.78f, -0.58f, -0.24f).normalized,
                UseArmIK = true,
                UseLegIK = true,
                Standing = false,
                DefaultVehicle = VehicleType.Car
            };
        }

        /// <summary>Builds the crafted seat for <c>Machine_speedboat</c>.</summary>
        public static RiderSeat SeatForSpeedboat(Transform space, Transform gripL, Transform gripR)
        {
            return new RiderSeat
            {
                Space = space,
                Scale = SpeedboatRiderScale,
                HipsPos = SpeedboatHipsPos,
                HipsPitchDeg = SpeedboatHipsPitchDeg,
                ChestPitchDeg = SpeedboatChestPitchDeg,
                HandLeftTarget = gripL,
                HandLeftPos = Vector3.zero,
                HandLeftRot = Quaternion.identity,
                HandRightTarget = gripR,
                HandRightPos = Vector3.zero,
                HandRightRot = Quaternion.identity,
                FootLeftPos = SpeedboatFootLeftPos,
                FootRightPos = SpeedboatFootRightPos,
                FootLeftRot = Quaternion.Euler(SpeedboatFootPitchDeg, -SpeedboatFootToeOutDeg, 0f),
                FootRightRot = Quaternion.Euler(SpeedboatFootPitchDeg, SpeedboatFootToeOutDeg, 0f),
                KneeLeftDir = new Vector3(-0.12f, 0.25f, 1.00f).normalized,
                KneeRightDir = new Vector3(0.12f, 0.25f, 1.00f).normalized,
                ElbowLeftDir = new Vector3(-0.78f, -0.58f, -0.24f).normalized,
                ElbowRightDir = new Vector3(0.78f, -0.58f, -0.24f).normalized,
                UseArmIK = true,
                UseLegIK = true,
                Standing = false,
                DefaultVehicle = VehicleType.Speedboat
            };
        }

        /// <summary>Builds the standing helm seat for <c>Machine_riverboat</c>.</summary>
        public static RiderSeat SeatForRiverboat(Transform space, Transform gripL, Transform gripR)
        {
            return new RiderSeat
            {
                Space = space,
                Scale = RiverboatRiderScale,
                HipsPos = RiverboatHipsPos,
                HipsPitchDeg = RiverboatHipsPitchDeg,
                ChestPitchDeg = RiverboatChestPitchDeg,
                HandLeftTarget = gripL,
                HandLeftPos = Vector3.zero,
                HandLeftRot = Quaternion.identity,
                HandRightTarget = gripR,
                HandRightPos = Vector3.zero,
                HandRightRot = Quaternion.identity,
                FootLeftPos = RiverboatFootLeftPos,
                FootRightPos = RiverboatFootRightPos,
                FootLeftRot = Quaternion.Euler(0f, -RiverboatFootToeOutDeg, 0f),
                FootRightRot = Quaternion.Euler(0f, RiverboatFootToeOutDeg, 0f),
                KneeLeftDir = new Vector3(-0.18f, 0.05f, 1.00f).normalized,
                KneeRightDir = new Vector3(0.18f, 0.05f, 1.00f).normalized,
                ElbowLeftDir = new Vector3(-0.78f, -0.58f, -0.24f).normalized,
                ElbowRightDir = new Vector3(0.78f, -0.58f, -0.24f).normalized,
                UseArmIK = true,
                UseLegIK = true,
                Standing = true,
                DefaultVehicle = VehicleType.Boat
            };
        }

        /// <summary>Builds the cockpit seat for <c>Machine_stuntplane</c> (right hand on stick, left on throttle).</summary>
        public static RiderSeat SeatForStuntplane(Transform space, Transform stickGripR)
        {
            return new RiderSeat
            {
                Space = space,
                Scale = PlaneRiderScale,
                HipsPos = PlaneHipsPos,
                HipsPitchDeg = PlaneHipsPitchDeg,
                ChestPitchDeg = PlaneChestPitchDeg,
                HandLeftPos = PlaneThrottleHandPos,
                HandLeftRot = Quaternion.Euler(14f, -14f, 0f),
                HandRightTarget = stickGripR,
                HandRightPos = Vector3.zero,
                HandRightRot = Quaternion.identity,
                FootLeftPos = PlaneFootLeftPos,
                FootRightPos = PlaneFootRightPos,
                FootLeftRot = Quaternion.Euler(PlaneFootPitchDeg, -PlaneFootToeOutDeg, 0f),
                FootRightRot = Quaternion.Euler(PlaneFootPitchDeg, PlaneFootToeOutDeg, 0f),
                KneeLeftDir = new Vector3(-0.10f, 0.25f, 1.00f).normalized,
                KneeRightDir = new Vector3(0.10f, 0.25f, 1.00f).normalized,
                ElbowLeftDir = new Vector3(-0.78f, -0.58f, -0.24f).normalized,
                ElbowRightDir = new Vector3(0.78f, -0.58f, -0.24f).normalized,
                UseArmIK = true,
                UseLegIK = true,
                Standing = false,
                DefaultVehicle = VehicleType.Plane
            };
        }

        /// <summary>Builds the turret-hatch commander seat for <c>Machine_tank</c> in turret local space.</summary>
        public static RiderSeat SeatForTank(Transform turretSpace)
        {
            return new RiderSeat
            {
                Space = turretSpace,
                Scale = TankRiderScale,
                HipsPos = TankHatchHipsLocal,
                HipsPitchDeg = TankHipsPitchDeg,
                ChestPitchDeg = TankChestPitchDeg,
                HandLeftPos = TankHandLeftLocal,
                HandRightPos = TankHandRightLocal,
                HandLeftRot = Quaternion.Euler(22f, -26f, 0f),
                HandRightRot = Quaternion.Euler(22f, 26f, 0f),
                FootLeftPos = TankFootLeftLocal,
                FootRightPos = TankFootRightLocal,
                FootLeftRot = Quaternion.Euler(-15f, -6f, 0f),
                FootRightRot = Quaternion.Euler(-15f, 6f, 0f),
                KneeLeftDir = new Vector3(-0.08f, -0.10f, 1.00f).normalized,
                KneeRightDir = new Vector3(0.08f, -0.10f, 1.00f).normalized,
                ElbowLeftDir = new Vector3(-0.78f, -0.58f, -0.24f).normalized,
                ElbowRightDir = new Vector3(0.78f, -0.58f, -0.24f).normalized,
                UseArmIK = true,
                UseLegIK = true,
                Standing = false,
                DefaultVehicle = VehicleType.Tank
            };
        }

        /// <summary>Builds the closed-cabin seat for a procedural <see cref="CarKitBuilder"/> street car.</summary>
        public static RiderSeat SeatForCarArchetype(Transform space, CarArchetype archetype)
        {
            float scale;
            Vector3 hips;
            float hipsPitch, chestPitch;
            Vector3 footL, footR;

            switch (archetype)
            {
                case CarArchetype.CityHatch:
                    scale = CityHatchRiderScale;
                    hips = CityHatchHipsPos;
                    hipsPitch = CityHatchHipsPitchDeg;
                    chestPitch = CityHatchChestPitchDeg;
                    footL = CityHatchFootLeftPos;
                    footR = CityHatchFootRightPos;
                    break;

                case CarArchetype.MuscleCoupe:
                    scale = MuscleCoupeRiderScale;
                    hips = MuscleCoupeHipsPos;
                    hipsPitch = MuscleCoupeHipsPitchDeg;
                    chestPitch = MuscleCoupeChestPitchDeg;
                    footL = MuscleCoupeFootLeftPos;
                    footR = MuscleCoupeFootRightPos;
                    break;

                default: // ClassicGT (and fallback)
                    scale = ClassicGTRiderScale;
                    hips = ClassicGTHipsPos;
                    hipsPitch = ClassicGTHipsPitchDeg;
                    chestPitch = ClassicGTChestPitchDeg;
                    footL = ClassicGTFootLeftPos;
                    footR = ClassicGTFootRightPos;
                    break;
            }

            return new RiderSeat
            {
                Space = space,
                Scale = scale,
                HipsPos = hips,
                HipsPitchDeg = hipsPitch,
                ChestPitchDeg = chestPitch,
                HandLeftPos = hips + new Vector3(-0.16f, 0.56f, 0.42f),
                HandRightPos = hips + new Vector3(0.16f, 0.56f, 0.42f),
                HandLeftRot = Quaternion.Euler(0f, 0f, 60f),
                HandRightRot = Quaternion.Euler(0f, 0f, -60f),
                FootLeftPos = footL,
                FootRightPos = footR,
                FootLeftRot = Quaternion.Euler(-28f, -6f, 0f),
                FootRightRot = Quaternion.Euler(-28f, 6f, 0f),
                KneeLeftDir = new Vector3(-0.15f, 0.16f, 1.00f).normalized,
                KneeRightDir = new Vector3(0.15f, 0.16f, 1.00f).normalized,
                ElbowLeftDir = new Vector3(-0.78f, -0.58f, -0.24f).normalized,
                ElbowRightDir = new Vector3(0.78f, -0.58f, -0.24f).normalized,
                UseArmIK = true,
                UseLegIK = true,
                Standing = false,
                DefaultVehicle = VehicleType.Car
            };
        }

        /// <summary>
        /// Optional rider id for the next <see cref="Create"/> call (null/empty defaults to
        /// <see cref="RiderCatalog.Selected"/>). Consumed and reset on each call.
        /// </summary>
        public static string NextRiderId;

        /// <summary>
        /// Mesh detail for the next <see cref="Create"/> call (true = player hi-res, false = rival lo-res).
        /// Defaults to true and resets after each call.
        /// </summary>
        public static bool NextRiderHi = true;

        /// <summary>
        /// Optional vehicle type override for the next <see cref="Create"/> call (null infers from
        /// pose and cap style). Consumed and reset on each call.
        /// </summary>
        public static VehicleType? NextVehicleType;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            NextRiderId = null;
            NextRiderHi = true;
            NextVehicleType = null;
        }

        /// <summary>
        /// Builds a driver under <paramref name="parent"/> and reports its animated bits. Uses a
        /// crafted <see cref="RiderRig"/> when the rider asset loads, falling back to primitives.
        /// </summary>
        public static Transform Create(Transform parent, Vector3 seatPos, DriverStyle style,
                                       DriverPose pose, float scale, out Transform head,
                                       out Transform[] arms, string name = "Driver")
        {
            string riderId = string.IsNullOrEmpty(NextRiderId) ? RiderCatalog.Selected : NextRiderId;
            bool hi = NextRiderHi;
            VehicleType vehicle = NextVehicleType.HasValue
                ? NextVehicleType.Value
                : InferVehicle(pose, style.Cap);

            NextRiderId = null;
            NextRiderHi = true;
            NextVehicleType = null;

            // Classic look tier stays strictly on the original primitive driver visuals.
            if (LookSettings.Current != LookTier.Classic)
            {
                CraftedAsset asset = RiderCatalog.LoadAsset(riderId, hi);
                if (asset != null)
                {
                    var rigRoot = Build.Empty(name, parent, Vector3.zero).transform;
                    var rig = rigRoot.gameObject.AddComponent<RiderRig>();

                    // Rider outfits keep their own vertex colours; never tint with vehicle paint.
                    string[] sections = RiderCatalog.SectionsFor(vehicle);
                    if (rig.Init(asset, sections, Color.white, hi))
                    {
                        rig.Seat(DefaultSeatFor(parent, seatPos, pose, vehicle));
                        head = rig.HeadBone;
                        arms = System.Array.Empty<Transform>();
                        return rigRoot;
                    }

                    Build.SafeDestroy(rigRoot.gameObject);
                }
            }

            return CreatePrimitives(parent, seatPos, style, pose, scale, out head, out arms, name);
        }

        /// <summary>
        /// Builds a standing showcase rider (garage / podium sections: body, face, hair).
        /// Returns null if the crafted rider asset does not exist yet.
        /// </summary>
        public static RiderRig CreateShowcase(Transform parent, string riderId, Color paintColor,
                                              bool hi = true, string name = "RiderShowcase")
        {
            string id = string.IsNullOrEmpty(riderId) ? RiderCatalog.Selected : riderId;
            CraftedAsset asset = RiderCatalog.LoadAsset(id, hi);
            if (asset == null) return null;

            var go = Build.Empty(name, parent, Vector3.zero);
            var rig = go.AddComponent<RiderRig>();
            if (!rig.Init(asset, RiderCatalog.SectionsForShowcase(), paintColor, hi))
            {
                Build.SafeDestroy(go);
                return null;
            }
            return rig;
        }

        static VehicleType InferVehicle(DriverPose pose, bool cap)
        {
            switch (pose)
            {
                case DriverPose.Handlebars: return VehicleType.Bike;
                case DriverPose.Yoke:       return VehicleType.Plane;
                case DriverPose.Helm:       return cap ? VehicleType.Boat : VehicleType.Tank;
                default:                    return VehicleType.Car;
            }
        }

        static RiderSeat DefaultSeatFor(Transform space, Vector3 seatPos, DriverPose pose,
                                        VehicleType vehicle)
        {
            var seat = new RiderSeat
            {
                Space = space,
                Scale = RiderRig.DefaultSeatScale,
                UseArmIK = true,
                UseLegIK = true,
                DefaultVehicle = vehicle,
                KneeLeftDir = new Vector3(-0.28f, 0.10f, 1.00f).normalized,
                KneeRightDir = new Vector3(0.28f, 0.10f, 1.00f).normalized,
                ElbowLeftDir = new Vector3(-0.78f, -0.58f, -0.24f).normalized,
                ElbowRightDir = new Vector3(0.78f, -0.58f, -0.24f).normalized
            };

            switch (vehicle)
            {
                case VehicleType.Bike:
                    seat.Scale = BikeRiderScale;
                    seat.HipsPos = new Vector3(0f, 1.40f, -0.44f);
                    seat.HipsPitchDeg = 20f;
                    seat.ChestPitchDeg = 18f;
                    seat.HandLeftPos = new Vector3(-0.475f, 1.560f, 0.625f);
                    seat.HandRightPos = new Vector3(0.475f, 1.560f, 0.625f);
                    seat.HandLeftRot = Quaternion.Euler(20f, -12f, 0f);
                    seat.HandRightRot = Quaternion.Euler(20f, 12f, 0f);
                    seat.FootLeftPos = new Vector3(-0.29f, 0.483f, 0.02f);
                    seat.FootRightPos = new Vector3(0.29f, 0.483f, 0.02f);
                    seat.FootLeftRot = Quaternion.Euler(0f, -8f, 0f);
                    seat.FootRightRot = Quaternion.Euler(0f, 8f, 0f);
                    break;

                case VehicleType.Tank:
                    // Only upper body out of the hatch; fold legs inside the turret/hull.
                    seat.Scale = TankRiderScale;
                    seat.Standing = false;
                    seat.HipsPos = seatPos + new Vector3(0f, -0.26f, 0f);
                    seat.HipsPitchDeg = 4f;
                    seat.ChestPitchDeg = 6f;
                    seat.HandLeftPos = seatPos + new Vector3(-0.28f, 0.34f, 0.34f);
                    seat.HandRightPos = seatPos + new Vector3(0.28f, 0.34f, 0.34f);
                    seat.HandLeftRot = Quaternion.Euler(20f, -25f, 0f);
                    seat.HandRightRot = Quaternion.Euler(20f, 25f, 0f);
                    seat.FootLeftPos = seatPos + new Vector3(-0.16f, -0.78f, 0.28f);
                    seat.FootRightPos = seatPos + new Vector3(0.16f, -0.78f, 0.28f);
                    seat.FootLeftRot = Quaternion.Euler(-15f, -6f, 0f);
                    seat.FootRightRot = Quaternion.Euler(-15f, 6f, 0f);
                    seat.KneeLeftDir = new Vector3(-0.10f, -0.10f, 1.00f).normalized;
                    seat.KneeRightDir = new Vector3(0.10f, -0.10f, 1.00f).normalized;
                    break;

                case VehicleType.Boat:
                    // Standing at the helm with bent knees, feet planted on the cockpit deck.
                    seat.Scale = BoatRiderScale;
                    seat.Standing = true;
                    seat.HipsPos = seatPos + new Vector3(0f, 0.28f, -0.08f);
                    seat.HipsPitchDeg = 8f;
                    seat.ChestPitchDeg = 8f;
                    seat.HandLeftPos = seatPos + new Vector3(-0.18f, 0.32f, 0.54f);
                    seat.HandRightPos = seatPos + new Vector3(0.18f, 0.32f, 0.54f);
                    seat.HandLeftRot = Quaternion.Euler(0f, 0f, 90f);
                    seat.HandRightRot = Quaternion.Euler(0f, 0f, -90f);
                    seat.FootLeftPos = seatPos + new Vector3(-0.22f, -0.58f, 0.06f);
                    seat.FootRightPos = seatPos + new Vector3(0.22f, -0.58f, 0.06f);
                    seat.FootLeftRot = Quaternion.Euler(0f, -8f, 0f);
                    seat.FootRightRot = Quaternion.Euler(0f, 8f, 0f);
                    seat.KneeLeftDir = new Vector3(-0.18f, 0.05f, 1.00f).normalized;
                    seat.KneeRightDir = new Vector3(0.18f, 0.05f, 1.00f).normalized;
                    break;

                case VehicleType.Speedboat:
                    // Low seated inside racing canopy; legs folded forward inside the V-hull bow.
                    seat.Scale = SpeedboatRiderScale;
                    seat.Standing = false;
                    seat.HipsPos = seatPos + new Vector3(0f, -0.24f, -0.06f);
                    seat.HipsPitchDeg = -6f;
                    seat.ChestPitchDeg = 8f;
                    seat.HandLeftPos = seatPos + new Vector3(-0.16f, 0.33f, 0.54f);
                    seat.HandRightPos = seatPos + new Vector3(0.16f, 0.33f, 0.54f);
                    seat.HandLeftRot = Quaternion.Euler(0f, 0f, 90f);
                    seat.HandRightRot = Quaternion.Euler(0f, 0f, -90f);
                    seat.FootLeftPos = seatPos + new Vector3(-0.14f, -0.30f, 1.00f);
                    seat.FootRightPos = seatPos + new Vector3(0.14f, -0.30f, 1.00f);
                    seat.FootLeftRot = Quaternion.Euler(-32f, -6f, 0f);
                    seat.FootRightRot = Quaternion.Euler(-32f, 6f, 0f);
                    seat.KneeLeftDir = new Vector3(-0.10f, 0.35f, 1.00f).normalized;
                    seat.KneeRightDir = new Vector3(0.10f, 0.35f, 1.00f).normalized;
                    break;

                case VehicleType.Plane:
                    // Reclined in cockpit canopy; legs folded onto rudder pedals inside fuselage.
                    seat.Scale = PlaneRiderScale;
                    seat.Standing = false;
                    seat.HipsPos = seatPos + new Vector3(0f, -0.22f, -0.06f);
                    seat.HipsPitchDeg = -8f;
                    seat.ChestPitchDeg = 8f;
                    seat.HandLeftPos = seatPos + new Vector3(-0.18f, 0.34f, 0.34f);
                    seat.HandRightPos = seatPos + new Vector3(0.18f, 0.34f, 0.34f);
                    seat.HandLeftRot = Quaternion.Euler(0f, 0f, 75f);
                    seat.HandRightRot = Quaternion.Euler(0f, 0f, -75f);
                    seat.FootLeftPos = seatPos + new Vector3(-0.14f, -0.24f, 0.86f);
                    seat.FootRightPos = seatPos + new Vector3(0.14f, -0.24f, 0.86f);
                    seat.FootLeftRot = Quaternion.Euler(-35f, -5f, 0f);
                    seat.FootRightRot = Quaternion.Euler(-35f, 5f, 0f);
                    seat.KneeLeftDir = new Vector3(-0.10f, 0.35f, 1.00f).normalized;
                    seat.KneeRightDir = new Vector3(0.10f, 0.35f, 1.00f).normalized;
                    break;

                default:
                    // Car cockpit: legs folded cleanly inside the footwell under the dash.
                    seat.Scale = CarRiderScale;
                    seat.Standing = false;
                    seat.HipsPos = seatPos + new Vector3(0f, -0.08f, -0.06f);
                    seat.HipsPitchDeg = 4f;
                    seat.ChestPitchDeg = 8f;
                    seat.HandLeftPos = seatPos + new Vector3(-0.19f, 0.30f, 0.46f);
                    seat.HandRightPos = seatPos + new Vector3(0.19f, 0.30f, 0.46f);
                    seat.HandLeftRot = Quaternion.Euler(0f, 0f, 90f);
                    seat.HandRightRot = Quaternion.Euler(0f, 0f, -90f);
                    seat.FootLeftPos = seatPos + new Vector3(-0.15f, -0.32f, 0.74f);
                    seat.FootRightPos = seatPos + new Vector3(0.15f, -0.32f, 0.74f);
                    seat.FootLeftRot = Quaternion.Euler(-28f, -6f, 0f);
                    seat.FootRightRot = Quaternion.Euler(-28f, 6f, 0f);
                    seat.KneeLeftDir = new Vector3(-0.16f, 0.25f, 1.00f).normalized;
                    seat.KneeRightDir = new Vector3(0.16f, 0.25f, 1.00f).normalized;
                    break;
            }

            return seat;
        }

        static Transform CreatePrimitives(Transform parent, Vector3 seatPos, DriverStyle style,
                                          DriverPose pose, float scale, out Transform head,
                                          out Transform[] arms, string name)
        {
            var root = Build.Empty(name, parent, seatPos).transform;
            root.localScale = Vector3.one * scale;

            Material skin = MatFactory.Solid(style.Skin, 0.25f);
            Material suit = MatFactory.Solid(style.Suit, 0.4f);
            Material helmet = MatFactory.Solid(style.Helmet, 0.55f);
            Material glove = MatFactory.Solid(style.Glove, 0.3f);
            Material dark = MatFactory.Solid(new Color(0.16f, 0.16f, 0.20f), 0.4f);
            Material lens = MatFactory.Glass(new Color(0.55f, 0.85f, 1f), 0.45f);

            float torsoLean, armPitch, armReach, armLift;
            switch (pose)
            {
                case DriverPose.Handlebars: torsoLean = 34f; armPitch = 58f; armReach = 0.52f; armLift = 0.02f; break;
                case DriverPose.Yoke:       torsoLean = -6f; armPitch = 68f; armReach = 0.40f; armLift = -0.04f; break;
                case DriverPose.Helm:       torsoLean = 4f;  armPitch = 62f; armReach = 0.44f; armLift = 0.06f; break;
                default:                    torsoLean = 12f; armPitch = 64f; armReach = 0.46f; armLift = 0.00f; break;
            }

            // Body: a capsule torso leaning into the job.
            Build.Part("Torso", PrimitiveType.Capsule, root, new Vector3(0f, 0.30f, 0f),
                new Vector3(0.46f, 0.34f, 0.42f), suit, new Vector3(torsoLean, 0f, 0f));
            Build.Part("Shoulders", PrimitiveType.Sphere, root, new Vector3(0f, 0.50f, 0.02f),
                new Vector3(0.54f, 0.34f, 0.44f), suit);

            // Head assembly rides its own pivot so it can turn into the corners.
            var headPivot = Build.Empty("Head", root, new Vector3(0f, 0.70f, 0.03f)).transform;
            Build.Part("Face", PrimitiveType.Sphere, headPivot, new Vector3(0f, 0f, 0.02f),
                new Vector3(0.34f, 0.36f, 0.34f), skin);
            if (style.Cap)
            {
                Build.Part("Cap", PrimitiveType.Cylinder, headPivot, new Vector3(0f, 0.16f, 0f),
                    new Vector3(0.40f, 0.09f, 0.40f), helmet);
                Build.Part("Peak", PrimitiveType.Cube, headPivot, new Vector3(0f, 0.11f, 0.22f),
                    new Vector3(0.34f, 0.05f, 0.20f), helmet);
            }
            else
            {
                Build.Part("Helmet", PrimitiveType.Sphere, headPivot, new Vector3(0f, 0.06f, 0f),
                    new Vector3(0.46f, 0.44f, 0.46f), helmet);
                Build.Part("Stripe", PrimitiveType.Cube, headPivot, new Vector3(0f, 0.24f, 0f),
                    new Vector3(0.08f, 0.10f, 0.44f), glove);
                Build.Part("Goggles", PrimitiveType.Cube, headPivot, new Vector3(0f, 0.07f, 0.19f),
                    new Vector3(0.36f, 0.11f, 0.10f), dark);
                Build.Part("Lens_L", PrimitiveType.Sphere, headPivot, new Vector3(-0.10f, 0.07f, 0.23f),
                    new Vector3(0.13f, 0.11f, 0.05f), lens);
                Build.Part("Lens_R", PrimitiveType.Sphere, headPivot, new Vector3(0.10f, 0.07f, 0.23f),
                    new Vector3(0.13f, 0.11f, 0.05f), lens);
            }

            // Arms on their own pivots so they can sway with the steering.
            var armL = Build.Empty("Arm_L", root, new Vector3(-0.26f, 0.46f, 0.04f)).transform;
            var armR = Build.Empty("Arm_R", root, new Vector3(0.26f, 0.46f, 0.04f)).transform;
            armL.localRotation = Quaternion.Euler(armPitch, 0f, 14f);
            armR.localRotation = Quaternion.Euler(armPitch, 0f, -14f);
            BuildArm(armL, armReach, armLift, suit, glove);
            BuildArm(armR, armReach, armLift, suit, glove);

            head = headPivot;
            arms = new[] { armL, armR };
            Build.NoShadowRecursive(root.gameObject);
            return root;
        }

        static void BuildArm(Transform pivot, float reach, float lift, Material suit, Material glove)
        {
            Build.Part("Upper", PrimitiveType.Capsule, pivot, new Vector3(0f, 0f, reach * 0.45f),
                new Vector3(0.15f, reach * 0.55f, 0.15f), suit, new Vector3(90f, 0f, 0f));
            Build.Part("Glove", PrimitiveType.Sphere, pivot, new Vector3(0f, lift, reach),
                new Vector3(0.19f, 0.19f, 0.19f), glove);
        }
    }
}
