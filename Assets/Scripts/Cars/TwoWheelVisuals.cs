using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>Sculpted crafted motorbike with leaning rider, fork steering and swingarm suspension.</summary>
    public static class BikeVisualBuilder
    {
        public const float WheelRadius = 0.62f;

        // Tunable bike rider seat & scrambler control anchors in vehicle space at rest.
        public const float RiderScale = 1.45f;
        public static readonly Vector3 RiderHipsPos      = new Vector3( 0.00f, 1.40f, -0.44f);
        public static readonly Vector3 RiderHandLeftPos  = new Vector3(-0.475f, 1.560f, 0.625f);
        public static readonly Vector3 RiderHandRightPos = new Vector3( 0.475f, 1.560f, 0.625f);
        public static readonly Vector3 RiderFootLeftPos  = new Vector3(-0.29f,  0.483f, 0.02f);
        public static readonly Vector3 RiderFootRightPos = new Vector3( 0.29f,  0.483f, 0.02f);
        public const float RiderHipsPitchDeg     = 20f;
        public const float RiderChestPitchDeg    = 18f;
        public const float RiderGripPitchDeg     = 20f;
        public const float RiderGripBacksweepDeg = 12f;
        public const float RiderFootToeOutDeg    = 8f;

        // Tunable crafted scrambler steering & suspension constants.
        public static readonly Vector3 ScramblerSteerAxis = new Vector3(0f, 0.8867f, -0.4623f).normalized;
        public const float ScramblerSteerMaxDeg    = 26f;
        public const float ScramblerSteerMinDeg    = 5f;
        public const float ScramblerSteerWalkSpeed = 2f;
        public const float ScramblerForkTravel     = 0.10f;
        public const float ScramblerSwingMaxDeg    = 7f;

        public static CarVisual Create(Transform parent, Color bodyColor, string name = "Visual")
        {
            CarVisual scrambler = CreateCraftedScrambler(parent, bodyColor, name);
            if (scrambler != null)
                return scrambler;

            return CreateMinimalFallback(parent, bodyColor, name);
        }

        static CarVisual CreateCraftedScrambler(Transform parent, Color bodyColor, string name)
        {
            bool hi = DriverVisualBuilder.NextRiderHi && LookSettings.Current != LookTier.Classic;
            CraftedAsset machineAsset = MachineKit.LoadMachine("scrambler", hi);
            if (machineAsset == null)
                return null;

            var root = Build.Empty(name, parent);
            var visual = root.AddComponent<CarVisual>();
            visual.Root = root.transform;
            visual.BaseScale = Vector3.one;
            var t = root.transform;

            MachineInstance built = MachineKit.Build(machineAsset, t, bodyColor, hi);
            if (built == null)
            {
                Build.SafeDestroy(root);
                return null;
            }

            Transform bodyNode = built.Node("body");
            Transform swingNode = built.Node("swing");
            Transform forkNode = built.Node("fork");
            Transform wheelF = built.Node("wheelF");
            Transform wheelR = built.Node("wheelR");

            var wheels = new List<Transform>(2);
            if (wheelF != null) wheels.Add(wheelF);
            if (wheelR != null) wheels.Add(wheelR);

            visual.Wheels = wheels.ToArray();
            visual.FrontWheels = wheelF != null ? new[] { wheelF } : System.Array.Empty<Transform>();
            visual.CraftedWheels = true;
            visual.CraftedWheelRadius = WheelRadius;
            visual.SteerFork = forkNode;
            visual.SteerAxis = ScramblerSteerAxis;
            visual.SteerMaxDeg = ScramblerSteerMaxDeg;
            visual.SteerMinDeg = ScramblerSteerMinDeg;
            visual.SteerWalkSpeed = ScramblerSteerWalkSpeed;
            visual.ForkCompressionTravel = ScramblerForkTravel;
            visual.RearSwing = swingNode;
            visual.SwingCompressionMaxDeg = ScramblerSwingMaxDeg;
            visual.CacheCraftedRestPose();

            MachineKit.BindVisualRenderers(visual, built, "scrambler", bodyColor, hi);

            // Handlebar grips sit under the fork node so hands stay locked onto the bars while steering.
            Transform gripParent = forkNode != null ? forkNode : t;
            Vector3 gripLPos = gripParent.InverseTransformPoint(t.TransformPoint(RiderHandLeftPos));
            Vector3 gripRPos = gripParent.InverseTransformPoint(t.TransformPoint(RiderHandRightPos));
            var gripL = Build.Empty("RiderHand_L", gripParent, gripLPos).transform;
            gripL.localRotation = Quaternion.Euler(RiderGripPitchDeg, -RiderGripBacksweepDeg, 0f);
            var gripR = Build.Empty("RiderHand_R", gripParent, gripRPos).transform;
            gripR.localRotation = Quaternion.Euler(RiderGripPitchDeg,  RiderGripBacksweepDeg, 0f);

            // Foot pegs sit on the bike frame; toes point forward and 8 degrees out.
            Transform pegParent = bodyNode != null ? bodyNode : t;
            Vector3 pegLPos = pegParent.InverseTransformPoint(t.TransformPoint(RiderFootLeftPos));
            Vector3 pegRPos = pegParent.InverseTransformPoint(t.TransformPoint(RiderFootRightPos));
            var pegL = Build.Empty("RiderFoot_L", pegParent, pegLPos).transform;
            pegL.localRotation = Quaternion.Euler(0f, -RiderFootToeOutDeg, 0f);
            var pegR = Build.Empty("RiderFoot_R", pegParent, pegRPos).transform;
            pegR.localRotation = Quaternion.Euler(0f,  RiderFootToeOutDeg, 0f);

            if (!DriverVisualBuilder.NextVehicleType.HasValue)
                DriverVisualBuilder.NextVehicleType = VehicleType.Bike;
            Transform head;
            Transform[] arms;
            visual.Driver = DriverVisualBuilder.Create(t, new Vector3(0f, 1.24f, -0.30f),
                DriverStyle.For(bodyColor), DriverPose.Handlebars, 0.96f, out head, out arms);
            visual.DriverHead = head;
            visual.DriverArms = arms;
            ConfigureBikeRider(visual, t, gripL, gripR, pegL, pegR);

            return visual;
        }

        static void ConfigureBikeRider(CarVisual visual, Transform visualRoot,
                                       Transform handL = null, Transform handR = null,
                                       Transform footL = null, Transform footR = null)
        {
            var rig = visual.Driver != null ? visual.Driver.GetComponent<RiderRig>() : null;
            if (rig == null) return;

            visual.Rider = rig;

            if (handL == null)
            {
                handL = Build.Empty("RiderHand_L", visualRoot, RiderHandLeftPos).transform;
                handL.localRotation = Quaternion.Euler(RiderGripPitchDeg, -RiderGripBacksweepDeg, 0f);
            }
            if (handR == null)
            {
                handR = Build.Empty("RiderHand_R", visualRoot, RiderHandRightPos).transform;
                handR.localRotation = Quaternion.Euler(RiderGripPitchDeg,  RiderGripBacksweepDeg, 0f);
            }
            if (footL == null)
            {
                footL = Build.Empty("RiderFoot_L", visualRoot, RiderFootLeftPos).transform;
                footL.localRotation = Quaternion.Euler(0f, -RiderFootToeOutDeg, 0f);
            }
            if (footR == null)
            {
                footR = Build.Empty("RiderFoot_R", visualRoot, RiderFootRightPos).transform;
                footR.localRotation = Quaternion.Euler(0f,  RiderFootToeOutDeg, 0f);
            }

            rig.Seat(new RiderSeat
            {
                Space = visualRoot,
                Scale = RiderScale,
                HipsPos = RiderHipsPos,
                HipsPitchDeg = RiderHipsPitchDeg,
                ChestPitchDeg = RiderChestPitchDeg,
                HandLeftTarget = handL,
                HandLeftPos = Vector3.zero,
                HandLeftRot = Quaternion.identity,
                HandRightTarget = handR,
                HandRightPos = Vector3.zero,
                HandRightRot = Quaternion.identity,
                FootLeftTarget = footL,
                FootLeftPos = Vector3.zero,
                FootLeftRot = Quaternion.identity,
                FootRightTarget = footR,
                FootRightPos = Vector3.zero,
                FootRightRot = Quaternion.identity,
                KneeLeftDir = new Vector3(-0.32f, 0.08f, 1.00f).normalized,
                KneeRightDir = new Vector3(0.32f, 0.08f, 1.00f).normalized,
                ElbowLeftDir = new Vector3(-0.78f, -0.58f, -0.24f).normalized,
                ElbowRightDir = new Vector3(0.78f, -0.58f, -0.24f).normalized,
                UseArmIK = true,
                UseLegIK = true,
                Standing = false,
                DefaultVehicle = VehicleType.Bike
            });
        }

        static CarVisual CreateMinimalFallback(Transform parent, Color bodyColor, string name)
        {
            var root = Build.Empty(name, parent);
            var visual = root.AddComponent<CarVisual>();
            visual.Root = root.transform;
            visual.BaseScale = Vector3.one;
            visual.CurrentPaintColor = bodyColor;
            var t = root.transform;

            var bodyMr = Build.Part("Frame", PrimitiveType.Cube, t,
                new Vector3(0f, 0.90f, 0f), new Vector3(0.55f, 0.65f, 2.20f),
                MatFactory.Solid(bodyColor, 0.5f)).GetComponent<MeshRenderer>();

            Transform wF = Build.Empty("Wheel_F", t, new Vector3(0f, WheelRadius,  1.28f)).transform;
            Transform wR = Build.Empty("Wheel_R", t, new Vector3(0f, WheelRadius, -1.18f)).transform;

            visual.Wheels = new[] { wF, wR };
            visual.FrontWheels = new[] { wF };
            visual.BodyRenderers = new[] { bodyMr };
            visual.TailLights = System.Array.Empty<MeshRenderer>();
            return visual;
        }
    }
}
