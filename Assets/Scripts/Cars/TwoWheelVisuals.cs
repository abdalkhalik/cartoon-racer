using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>Sculpted crafted motorbikes (scrambler, superbike) with leaning rider, fork steering and swingarm suspension.</summary>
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

        /// <summary>What differs between the bikes. Places are on the right side; the left is the mirror image.</summary>
        sealed class BikeSpec
        {
            public string Model;
            public Vector3 SteerAxis;
            public float SteerMaxDeg, ForkTravel, SwingMaxDeg;
            public Vector3 Hips, Hand, Foot, Knee;
            public float HipsPitch, ChestPitch, GripPitch, GripBacksweep, FootPitch, ToeOut;
        }

        static readonly BikeSpec Scrambler = new BikeSpec
        {
            Model = "scrambler",
            SteerAxis = ScramblerSteerAxis,
            SteerMaxDeg = ScramblerSteerMaxDeg,
            ForkTravel = ScramblerForkTravel,
            SwingMaxDeg = ScramblerSwingMaxDeg,
            Hips = RiderHipsPos,
            Hand = RiderHandRightPos,
            Foot = RiderFootRightPos,
            Knee = new Vector3(0.32f, 0.08f, 1.00f),
            HipsPitch = RiderHipsPitchDeg,
            ChestPitch = RiderChestPitchDeg,
            GripPitch = RiderGripPitchDeg,
            GripBacksweep = RiderGripBacksweepDeg,
            FootPitch = 0f,
            ToeOut = RiderFootToeOutDeg
        };

        // Clip-on bars low in front, pegs high and far back: the rider lies forward over the tank.
        static readonly BikeSpec Superbike = new BikeSpec
        {
            Model = "superbike",
            SteerAxis = ScramblerSteerAxis,
            SteerMaxDeg = 22f,
            ForkTravel = 0.07f,
            SwingMaxDeg = 5f,
            Hips = new Vector3(0f, 1.50f, -0.50f),
            Hand = new Vector3(0.45f, 1.540f, 0.640f),
            Foot = new Vector3(0.29f, 0.710f, -0.32f),
            Knee = new Vector3(0.30f, 0.02f, 1.00f),
            HipsPitch = 30f,
            ChestPitch = 24f,
            GripPitch = 24f,
            GripBacksweep = 24f,
            FootPitch = 12f,
            ToeOut = 8f
        };

        public static CarVisual Create(Transform parent, Color bodyColor, string name = "Visual", bool superbike = false)
        {
            CarVisual bike = CreateCrafted(parent, bodyColor, name, superbike ? Superbike : Scrambler);
            if (bike == null && superbike) bike = CreateCrafted(parent, bodyColor, name, Scrambler);
            if (bike != null)
                return bike;

            return CreateMinimalFallback(parent, bodyColor, name);
        }

        static CarVisual CreateCrafted(Transform parent, Color bodyColor, string name, BikeSpec spec)
        {
            bool hi = DriverVisualBuilder.NextRiderHi && LookSettings.Current != LookTier.Classic;
            CraftedAsset machineAsset = MachineKit.LoadMachine(spec.Model, hi);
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
            visual.SteerAxis = spec.SteerAxis;
            visual.SteerMaxDeg = spec.SteerMaxDeg;
            visual.SteerMinDeg = ScramblerSteerMinDeg;
            visual.SteerWalkSpeed = ScramblerSteerWalkSpeed;
            visual.ForkCompressionTravel = spec.ForkTravel;
            visual.RearSwing = swingNode;
            visual.SwingCompressionMaxDeg = spec.SwingMaxDeg;
            visual.CacheCraftedRestPose();

            MachineKit.BindVisualRenderers(visual, built, spec.Model, bodyColor, hi);

            // Handlebar grips sit under the fork node so hands stay locked onto the bars while steering;
            // the foot pegs sit on the bike frame.
            Transform bars = forkNode != null ? forkNode : t;
            Transform frame = bodyNode != null ? bodyNode : t;
            Transform gripL = Anchor("RiderHand_L", bars, t, Mirror(spec.Hand), Quaternion.Euler(spec.GripPitch, -spec.GripBacksweep, 0f));
            Transform gripR = Anchor("RiderHand_R", bars, t, spec.Hand, Quaternion.Euler(spec.GripPitch, spec.GripBacksweep, 0f));
            Transform pegL = Anchor("RiderFoot_L", frame, t, Mirror(spec.Foot), Quaternion.Euler(spec.FootPitch, -spec.ToeOut, 0f));
            Transform pegR = Anchor("RiderFoot_R", frame, t, spec.Foot, Quaternion.Euler(spec.FootPitch, spec.ToeOut, 0f));

            if (!DriverVisualBuilder.NextVehicleType.HasValue)
                DriverVisualBuilder.NextVehicleType = VehicleType.Bike;
            Transform head;
            Transform[] arms;
            visual.Driver = DriverVisualBuilder.Create(t, new Vector3(0f, 1.24f, -0.30f),
                DriverStyle.For(bodyColor), DriverPose.Handlebars, 0.96f, out head, out arms);
            visual.DriverHead = head;
            visual.DriverArms = arms;
            ConfigureBikeRider(visual, t, spec, gripL, gripR, pegL, pegR);

            return visual;
        }

        static Vector3 Mirror(Vector3 p) { return new Vector3(-p.x, p.y, p.z); }

        /// <summary>Empty transform under <paramref name="host"/> at a place given in vehicle space.</summary>
        static Transform Anchor(string name, Transform host, Transform vehicle, Vector3 at, Quaternion rot)
        {
            Transform a = Build.Empty(name, host, host.InverseTransformPoint(vehicle.TransformPoint(at))).transform;
            a.localRotation = rot;
            return a;
        }

        static void ConfigureBikeRider(CarVisual visual, Transform visualRoot, BikeSpec spec,
                                       Transform handL, Transform handR, Transform footL, Transform footR)
        {
            var rig = visual.Driver != null ? visual.Driver.GetComponent<RiderRig>() : null;
            if (rig == null) return;

            visual.Rider = rig;

            rig.Seat(new RiderSeat
            {
                Space = visualRoot,
                Scale = RiderScale,
                HipsPos = spec.Hips,
                HipsPitchDeg = spec.HipsPitch,
                ChestPitchDeg = spec.ChestPitch,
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
                KneeLeftDir = Mirror(spec.Knee).normalized,
                KneeRightDir = spec.Knee.normalized,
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
