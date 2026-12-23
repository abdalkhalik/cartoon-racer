using System;
using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>Chunky cartoon motorbike with a leaning rider, for dirt and moto GP levels.</summary>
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
            if (LookSettings.Current != LookTier.Classic)
                return CreateCrafted(parent, bodyColor, name);
            return CreateClassic(parent, bodyColor, name);
        }

        static CarVisual CreateClassic(Transform parent, Color bodyColor, string name)
        {
            var root = Build.Empty(name, parent);
            var visual = root.AddComponent<CarVisual>();
            visual.Root = root.transform;
            var t = root.transform;

            Material body = MatFactory.Solid(bodyColor, 0.5f);
            Material trim = MatFactory.Solid(Palette.Darker(bodyColor, 0.4f), 0.35f);
            Material chrome = MatFactory.Solid(Palette.Chrome, 0.85f, 0.7f);
            Material tyre = MatFactory.Solid(Palette.Tyre, 0.2f);
            Material rim = MatFactory.Solid(Palette.Chrome, 0.8f, 0.6f);
            Material suit = MatFactory.Solid(Palette.Darker(bodyColor, 0.25f), 0.4f);

            var bodyRenderers = new List<MeshRenderer>();

            // Fat fuel tank and low seat: the classic cartoon-moto silhouette.
            bodyRenderers.Add(Build.Part("Tank", PrimitiveType.Capsule, t,
                new Vector3(0f, 1.10f, 0.35f), new Vector3(0.62f, 0.75f, 0.62f), body,
                new Vector3(90f, 0f, 0f)).GetComponent<MeshRenderer>());
            bodyRenderers.Add(Build.Part("Seat", PrimitiveType.Cube, t,
                new Vector3(0f, 1.06f, -0.62f), new Vector3(0.52f, 0.22f, 0.95f), trim).GetComponent<MeshRenderer>());
            Build.Part("Engine", PrimitiveType.Cube, t,
                new Vector3(0f, 0.68f, 0.12f), new Vector3(0.55f, 0.48f, 0.85f), chrome);

            // Front fork + handlebar cluster.
            Build.Part("Fork", PrimitiveType.Cylinder, t,
                new Vector3(0f, 1.05f, 1.05f), new Vector3(0.14f, 0.62f, 0.14f), chrome,
                new Vector3(24f, 0f, 0f));
            Build.Part("HandleBar", PrimitiveType.Cylinder, t,
                new Vector3(0f, 1.52f, 0.88f), new Vector3(0.09f, 0.52f, 0.09f), trim,
                new Vector3(0f, 0f, 90f));
            Build.Part("Grip_L", PrimitiveType.Sphere, t,
                new Vector3(-0.52f, 1.52f, 0.88f), new Vector3(0.16f, 0.16f, 0.16f), tyre);
            Build.Part("Grip_R", PrimitiveType.Sphere, t,
                new Vector3(0.52f, 1.52f, 0.88f), new Vector3(0.16f, 0.16f, 0.16f), tyre);
            Build.Part("Headlight", PrimitiveType.Sphere, t,
                new Vector3(0f, 1.30f, 1.28f), new Vector3(0.30f, 0.30f, 0.22f), MatFactory.Solid(new Color(1f, 0.95f, 0.65f), 0.6f, 0.2f));

            // Rear fender + twin exhausts.
            bodyRenderers.Add(Build.Part("Fender", PrimitiveType.Sphere, t,
                new Vector3(0f, 1.02f, -1.15f), new Vector3(0.5f, 0.42f, 1.05f), body).GetComponent<MeshRenderer>());
            Build.Part("Exhaust_L", PrimitiveType.Cylinder, t,
                new Vector3(-0.28f, 0.62f, -0.95f), new Vector3(0.15f, 0.55f, 0.15f), chrome,
                new Vector3(100f, 0f, 0f));
            Build.Part("Exhaust_R", PrimitiveType.Cylinder, t,
                new Vector3(0.28f, 0.62f, -0.95f), new Vector3(0.15f, 0.55f, 0.15f), chrome,
                new Vector3(100f, 0f, 0f));

            // Rider: crafted RiderRig when available, otherwise primitive torso + legs on pegs.
            Transform head; Transform[] arms;
            visual.Driver = DriverVisualBuilder.Create(t, new Vector3(0f, 1.28f, -0.34f),
                DriverStyle.For(bodyColor), DriverPose.Handlebars, 1f, out head, out arms);
            visual.DriverHead = head;
            visual.DriverArms = arms;
            ConfigureBikeRider(visual, t);

            if (visual.Rider == null)
            {
                Build.Part("Leg_L", PrimitiveType.Capsule, t,
                    new Vector3(-0.30f, 0.92f, -0.34f), new Vector3(0.19f, 0.34f, 0.19f), suit,
                    new Vector3(-20f, 0f, 8f));
                Build.Part("Leg_R", PrimitiveType.Capsule, t,
                    new Vector3(0.30f, 0.92f, -0.34f), new Vector3(0.19f, 0.34f, 0.19f), suit,
                    new Vector3(-20f, 0f, -8f));
                Build.Part("Boot_L", PrimitiveType.Cube, t,
                    new Vector3(-0.32f, 0.58f, -0.12f), new Vector3(0.18f, 0.14f, 0.34f), trim);
                Build.Part("Boot_R", PrimitiveType.Cube, t,
                    new Vector3(0.32f, 0.58f, -0.12f), new Vector3(0.18f, 0.14f, 0.34f), trim);
            }

            // Two inline wheels, front steers.
            var wheels = new List<Transform>();
            wheels.Add(MakeWheel(t, new Vector3(0f, WheelRadius, 1.28f), WheelRadius, 0.26f, tyre, rim, "Wheel_F"));
            wheels.Add(MakeWheel(t, new Vector3(0f, WheelRadius, -1.18f), WheelRadius, 0.32f, tyre, rim, "Wheel_R"));

            visual.Wheels = wheels.ToArray();
            visual.FrontWheels = new[] { wheels[0] };
            visual.BodyRenderers = bodyRenderers.ToArray();
            visual.TailLights = new MeshRenderer[0];
            visual.BaseScale = Vector3.one;
            return visual;
        }

        static CarVisual CreateCrafted(Transform parent, Color bodyColor, string name)
        {
            CarVisual scrambler = CreateCraftedScrambler(parent, bodyColor, name);
            if (scrambler != null)
                return scrambler;

            var root = Build.Empty(name, parent);
            var visual = root.AddComponent<CarVisual>();
            visual.Root = root.transform;
            visual.BaseScale = Vector3.one;
            visual.PaintSmoothness = 0.80f;
            visual.PaintMetallic = 0.12f;
            var t = root.transform;

            Material body = MatFactory.Solid(bodyColor, 0.80f, 0.12f);
            Material trim = MatFactory.Solid(Palette.Darker(bodyColor, 0.44f), 0.42f, 0.08f);
            Material cream = MatFactory.Solid(new Color(0.96f, 0.96f, 0.98f), 0.78f, 0.06f);
            Material frameMat = MatFactory.Solid(new Color(0.70f, 0.73f, 0.78f), 0.78f, 0.78f);
            Material engineMat = MatFactory.Solid(new Color(0.46f, 0.48f, 0.54f), 0.62f, 0.68f);
            Material chrome = MatFactory.Solid(Palette.Chrome, 0.92f, 1.00f);
            Material forkGold = MatFactory.Solid(new Color(0.88f, 0.70f, 0.24f), 0.80f, 0.75f);
            Material dark = MatFactory.Solid(new Color(0.14f, 0.15f, 0.18f), 0.24f, 0.06f);
            Material tyre = MatFactory.Solid(Palette.Tyre, 0.18f, 0f);
            Material springMat = MatFactory.Solid(Palette.Danger, 0.65f, 0.20f);
            Material suit = MatFactory.Solid(Palette.Darker(bodyColor, 0.42f), 0.38f, 0.04f);
            Material lamp = MatFactory.Glow(Palette.Headlight, 2.8f);
            Material tailMat = MatFactory.Glow(new Color(0.95f, 0.10f, 0.10f), 1.4f);

            var bodyRenderers = new List<MeshRenderer>(14);

            // ---- 1. Exposed tubular motocross cradle frame, subframe & engine ---------------
            Mesh headTube = MeshKit.GetOrCreateShared("Bike_HeadTube", () => MeshKit.Tube(new[]
            {
                new Vector3(0f, 1.18f, 0.98f),
                new Vector3(0f, 1.46f, 0.84f)
            }, 0.046f, 8, true));
            VehicleKitUtil.AddMeshPart("HeadTube", t, headTube, frameMat, Vector3.zero, Vector3.zero, false);

            Mesh sparL = MeshKit.GetOrCreateShared("Bike_SparL", () => BuildFrameSpar(-1f));
            Mesh sparR = MeshKit.GetOrCreateShared("Bike_SparR", () => BuildFrameSpar( 1f));
            Mesh cradleL = MeshKit.GetOrCreateShared("Bike_CradleL", () => BuildFrameCradle(-1f));
            Mesh cradleR = MeshKit.GetOrCreateShared("Bike_CradleR", () => BuildFrameCradle( 1f));
            Mesh subL = MeshKit.GetOrCreateShared("Bike_SubframeL", () => BuildSubframe(-1f));
            Mesh subR = MeshKit.GetOrCreateShared("Bike_SubframeR", () => BuildSubframe( 1f));

            VehicleKitUtil.AddMeshPart("FrameSpar_L", t, sparL, frameMat, Vector3.zero, Vector3.zero, true);
            VehicleKitUtil.AddMeshPart("FrameSpar_R", t, sparR, frameMat, Vector3.zero, Vector3.zero, true);
            VehicleKitUtil.AddMeshPart("FrameCradle_L", t, cradleL, frameMat, Vector3.zero, Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("FrameCradle_R", t, cradleR, frameMat, Vector3.zero, Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("Subframe_L", t, subL, frameMat, Vector3.zero, Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("Subframe_R", t, subR, frameMat, Vector3.zero, Vector3.zero, false);

            // Compact finned motocross engine block, clutch covers & footpegs.
            Mesh crankCase = MeshKit.GetOrCreateShared("Bike_CrankCase",
                () => MeshKit.RoundedBox(new Vector3(0.32f, 0.30f, 0.56f), 0.055f, 1));
            Mesh cylinderBlk = MeshKit.GetOrCreateShared("Bike_Cylinder",
                () => MeshKit.RoundedBox(new Vector3(0.24f, 0.30f, 0.26f), 0.035f, 1));
            Mesh coolingFin = MeshKit.GetOrCreateShared("Bike_CoolFin",
                () => MeshKit.Box(new Vector3(0.30f, 0.024f, 0.30f)));
            Mesh clutchCover = MeshKit.GetOrCreateShared("Bike_ClutchCover", () => MeshKit.Disc(0.135f, 0.07f, 10));
            Mesh footPeg = MeshKit.GetOrCreateShared("Bike_FootPeg",
                () => MeshKit.RoundedBox(new Vector3(0.14f, 0.042f, 0.065f), 0.012f, 1));

            VehicleKitUtil.AddMeshPart("CrankCase", t, crankCase, engineMat, new Vector3(0f, 0.64f, 0.06f), Vector3.zero, true);
            VehicleKitUtil.AddMeshPart("Cylinder", t, cylinderBlk, dark, new Vector3(0f, 0.88f, 0.22f), new Vector3(14f, 0f, 0f), false);
            for (int finIdx = 0; finIdx < 3; finIdx++)
            {
                VehicleKitUtil.AddMeshPart("CoolFin_" + finIdx, t, coolingFin, engineMat,
                    new Vector3(0f, 0.82f + finIdx * 0.07f, 0.22f + finIdx * 0.015f), new Vector3(14f, 0f, 0f), false);
            }
            VehicleKitUtil.AddMeshPart("ClutchCover_L", t, clutchCover, chrome, new Vector3(-0.17f, 0.62f, 0.04f), Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("ClutchCover_R", t, clutchCover, chrome, new Vector3( 0.17f, 0.62f, 0.04f), Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("FootPeg_L", t, footPeg, dark, new Vector3(-0.27f, 0.50f, -0.14f), Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("FootPeg_R", t, footPeg, dark, new Vector3( 0.27f, 0.50f, -0.14f), Vector3.zero, false);

            // ---- 2. Sculpted fuel tank, radiator shrouds, side panels & motocross seat ------
            Mesh fuelTank = MeshKit.GetOrCreateShared("Bike_FuelTank", () => MeshKit.Loft(new[]
            {
                new LoftSection(-0.14f, 0.14f, 0.12f, 1.06f, 1.24f, 0.07f),
                new LoftSection( 0.22f, 0.22f, 0.19f, 1.04f, 1.38f, 0.11f),
                new LoftSection( 0.56f, 0.24f, 0.20f, 1.06f, 1.42f, 0.12f),
                new LoftSection( 0.80f, 0.15f, 0.12f, 1.14f, 1.36f, 0.08f)
            }, 4, 0.06f, 0.07f, 2));
            Mesh fuelCap = MeshKit.GetOrCreateShared("Bike_FuelCap", () => MeshKit.Disc(0.058f, 0.036f, 12));
            VehicleKitUtil.AddBodyPart("FuelTank", t, bodyRenderers, fuelTank, body, Vector3.zero, Vector3.zero, true);
            VehicleKitUtil.AddMeshPart("FuelCap", t, fuelCap, dark, new Vector3(0f, 1.43f, 0.52f), new Vector3(0f, 0f, 90f), false);

            // Swept radiator shrouds & blank white motocross side plates (NO numbers).
            Mesh shroudMesh = MeshKit.GetOrCreateShared("Bike_Shroud", () => MeshKit.Loft(new[]
            {
                new LoftSection(0.18f, 0.032f, 0.026f, 1.02f, 1.26f, 0.018f),
                new LoftSection(0.52f, 0.042f, 0.034f, 0.90f, 1.30f, 0.022f),
                new LoftSection(0.84f, 0.032f, 0.026f, 0.98f, 1.24f, 0.018f)
            }, 3, 0.03f, 0.04f, 1));
            Mesh sidePlate = MeshKit.GetOrCreateShared("Bike_SidePlate", () => MeshKit.Loft(new[]
            {
                new LoftSection(-1.04f, 0.028f, 0.024f, 0.96f, 1.12f, 0.015f),
                new LoftSection(-0.62f, 0.036f, 0.030f, 0.90f, 1.14f, 0.020f),
                new LoftSection(-0.26f, 0.030f, 0.024f, 0.94f, 1.12f, 0.016f)
            }, 3, 0.03f, 0.03f, 1));
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                VehicleKitUtil.AddBodyPart("Shroud_" + tag, t, bodyRenderers, shroudMesh, body,
                    new Vector3(side * 0.23f, 0f, 0f), new Vector3(0f, side * 7f, 0f), false);
                VehicleKitUtil.AddMeshPart("SidePlate_" + tag, t, sidePlate, cream,
                    new Vector3(side * 0.185f, 0f, 0f), Vector3.zero, false);
            }

            // Contoured motocross seat swooping up onto the fuel tank.
            Mesh seatMesh = MeshKit.GetOrCreateShared("Bike_Seat", () => MeshKit.Loft(new[]
            {
                new LoftSection(-1.06f, 0.14f, 0.12f, 1.06f, 1.20f, 0.055f),
                new LoftSection(-0.62f, 0.19f, 0.17f, 1.02f, 1.18f, 0.065f),
                new LoftSection(-0.20f, 0.18f, 0.16f, 1.04f, 1.20f, 0.065f),
                new LoftSection( 0.16f, 0.14f, 0.12f, 1.18f, 1.32f, 0.055f)
            }, 4, 0.05f, 0.05f, 1));
            VehicleKitUtil.AddMeshPart("Seat", t, seatMesh, dark, Vector3.zero, Vector3.zero, true);

            // ---- 3. Twin inverted front forks, triple clamps, rear swingarm & monoshock -----
            Mesh forkUpper = MeshKit.GetOrCreateShared("Bike_ForkUpper", () => MeshKit.Tube(new[]
            {
                new Vector3(0f, 1.48f, 0.85f),
                new Vector3(0f, 1.02f, 1.08f)
            }, 0.044f, 8, true));
            Mesh forkLower = MeshKit.GetOrCreateShared("Bike_ForkLower", () => MeshKit.Tube(new[]
            {
                new Vector3(0f, 1.04f, 1.07f),
                new Vector3(0f, 0.62f, 1.28f)
            }, 0.030f, 8, true));
            Mesh tripleClamp = MeshKit.GetOrCreateShared("Bike_TripleClamp",
                () => MeshKit.RoundedBox(new Vector3(0.42f, 0.055f, 0.12f), 0.018f, 1));
            Mesh axleClamp = MeshKit.GetOrCreateShared("Bike_AxleClamp",
                () => MeshKit.RoundedBox(new Vector3(0.08f, 0.09f, 0.09f), 0.02f, 1));

            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                float fx = side * 0.175f;
                VehicleKitUtil.AddMeshPart("ForkUpper_" + tag, t, forkUpper, forkGold, new Vector3(fx, 0f, 0f), Vector3.zero, true);
                VehicleKitUtil.AddMeshPart("ForkLower_" + tag, t, forkLower, chrome, new Vector3(fx, 0f, 0f), Vector3.zero, false);
                VehicleKitUtil.AddMeshPart("AxleLug_" + tag, t, axleClamp, frameMat, new Vector3(fx, 0.62f, 1.28f), Vector3.zero, false);
            }
            VehicleKitUtil.AddMeshPart("ClampTop", t, tripleClamp, frameMat, new Vector3(0f, 1.44f, 0.87f), new Vector3(-26f, 0f, 0f), false);
            VehicleKitUtil.AddMeshPart("ClampBot", t, tripleClamp, frameMat, new Vector3(0f, 1.22f, 0.98f), new Vector3(-26f, 0f, 0f), false);

            // Dual-sided aluminum rear swingarm + chain guard + bright coil-over monoshock.
            Mesh swingArmL = MeshKit.GetOrCreateShared("Bike_SwingarmL", () => BuildSwingarm(-1f));
            Mesh swingArmR = MeshKit.GetOrCreateShared("Bike_SwingarmR", () => BuildSwingarm( 1f));
            Mesh chainGuard = MeshKit.GetOrCreateShared("Bike_ChainGuard",
                () => MeshKit.Box(new Vector3(0.036f, 0.085f, 0.86f)));
            VehicleKitUtil.AddMeshPart("Swingarm_L", t, swingArmL, frameMat, Vector3.zero, Vector3.zero, true);
            VehicleKitUtil.AddMeshPart("Swingarm_R", t, swingArmR, frameMat, Vector3.zero, Vector3.zero, true);
            VehicleKitUtil.AddMeshPart("ChainGuard", t, chainGuard, dark, new Vector3(-0.21f, 0.70f, -0.76f), Vector3.zero, false);

            Mesh monoSpring = MeshKit.GetOrCreateShared("Bike_MonoSpring",
                () => MeshKit.Helix(0.056f, 0.42f, 4.5f, 24, 0.018f, 4));
            Mesh monoDamper = MeshKit.GetOrCreateShared("Bike_MonoDamper", () => MeshKit.Tube(new[]
            {
                new Vector3(0f, 0f, 0f),
                new Vector3(0f, 0.48f, 0f)
            }, 0.022f, 6, true));
            var shockPivot = Build.Empty("Monoshock", t, new Vector3(0f, 0.68f, -0.58f)).transform;
            shockPivot.localRotation = Quaternion.FromToRotation(Vector3.up, new Vector3(0f, 0.44f, 0.34f).normalized);
            VehicleKitUtil.AddMeshPart("Damper", shockPivot, monoDamper, chrome, Vector3.zero, Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("Coil", shockPivot, monoSpring, springMat, new Vector3(0f, 0.03f, 0f), Vector3.zero, false);

            // ---- 4. High motocross mudguards (front & rear) + taillight ---------------------
            Mesh frontGuard = MeshKit.GetOrCreateShared("Bike_FrontMudguard", () => MeshKit.Loft(new[]
            {
                new LoftSection(1.00f, 0.11f, 0.10f, 1.18f, 1.24f, 0.025f),
                new LoftSection(1.28f, 0.13f, 0.12f, 1.24f, 1.31f, 0.030f),
                new LoftSection(1.56f, 0.12f, 0.10f, 1.26f, 1.32f, 0.028f),
                new LoftSection(1.78f, 0.08f, 0.06f, 1.22f, 1.27f, 0.020f)
            }, 3, 0.03f, 0.05f, 1));
            Mesh rearGuard = MeshKit.GetOrCreateShared("Bike_RearMudguard", () => MeshKit.Loft(new[]
            {
                new LoftSection(-1.76f, 0.09f, 0.07f, 1.25f, 1.30f, 0.022f),
                new LoftSection(-1.46f, 0.13f, 0.12f, 1.20f, 1.26f, 0.028f),
                new LoftSection(-1.12f, 0.15f, 0.14f, 1.12f, 1.19f, 0.030f)
            }, 3, 0.05f, 0.03f, 1));
            VehicleKitUtil.AddBodyPart("Mudguard_F", t, bodyRenderers, frontGuard, body, Vector3.zero, Vector3.zero, true);
            VehicleKitUtil.AddBodyPart("Mudguard_R", t, bodyRenderers, rearGuard, body, Vector3.zero, Vector3.zero, true);

            Mesh bikeTailMesh = MeshKit.GetOrCreateShared("Bike_TailLight",
                () => MeshKit.RoundedBox(new Vector3(0.14f, 0.075f, 0.08f), 0.02f, 1));
            var tailMr = VehicleKitUtil.AddMeshPart("Taillight", t, bikeTailMesh, tailMat,
                new Vector3(0f, 1.22f, -1.66f), new Vector3(14f, 0f, 0f), false).GetComponent<MeshRenderer>();

            // ---- 5. Motocross handlebars, crossbar pad, grips, handguards & headlight mask --
            Mesh handleBar = MeshKit.GetOrCreateShared("Bike_Handlebar", () => MeshKit.Tube(new[]
            {
                new Vector3(-0.44f, 1.59f, 0.78f),
                new Vector3(-0.22f, 1.58f, 0.83f),
                new Vector3(-0.10f, 1.48f, 0.86f),
                new Vector3( 0.10f, 1.48f, 0.86f),
                new Vector3( 0.22f, 1.58f, 0.83f),
                new Vector3( 0.44f, 1.59f, 0.78f)
            }, 0.024f, 8, true));
            Mesh barPad = MeshKit.GetOrCreateShared("Bike_BarPad",
                () => MeshKit.RoundedBox(new Vector3(0.28f, 0.072f, 0.072f), 0.028f, 1));
            Mesh gripMesh = MeshKit.GetOrCreateShared("Bike_Grip", () => MeshKit.Lathe(new[]
            {
                new Vector2(-0.10f, 0f),
                new Vector2(-0.10f, 0.044f),
                new Vector2(-0.07f, 0.036f),
                new Vector2( 0.09f, 0.036f),
                new Vector2( 0.10f, 0.028f),
                new Vector2( 0.10f, 0f)
            }, 10));
            Mesh handGuard = MeshKit.GetOrCreateShared("Bike_HandGuard",
                () => MeshKit.RoundedBox(new Vector3(0.19f, 0.095f, 0.042f), 0.018f, 1));

            VehicleKitUtil.AddMeshPart("Handlebar", t, handleBar, chrome, Vector3.zero, Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("BarPad", t, barPad, trim, new Vector3(0f, 1.57f, 0.83f), Vector3.zero, false);
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                VehicleKitUtil.AddMeshPart("Grip_" + tag, t, gripMesh, dark,
                    new Vector3(side * 0.47f, 1.59f, 0.77f), new Vector3(0f, side * 12f, 0f), false);
                VehicleKitUtil.AddBodyPart("HandGuard_" + tag, t, bodyRenderers, handGuard, body,
                    new Vector3(side * 0.45f, 1.60f, 0.87f), new Vector3(0f, side * 14f, 0f), false);
            }

            // Blank front motocross number-mask cowl (NO numbers) with trail headlight.
            Mesh frontMask = MeshKit.GetOrCreateShared("Bike_FrontMask", () => MeshKit.Loft(new[]
            {
                new LoftSection(0.96f, 0.14f, 0.17f, 1.24f, 1.56f, 0.04f),
                new LoftSection(1.06f, 0.12f, 0.14f, 1.28f, 1.50f, 0.04f)
            }, 4, 0.03f, 0.04f, 1));
            Mesh headBezel = MeshKit.GetOrCreateShared("Bike_HeadBezel", () => MeshKit.LampHousing(0.115f, 0.08f, 12));
            Mesh headLens = MeshKit.GetOrCreateShared("Bike_HeadLens", () => MeshKit.LampDome(0.095f, 0.045f, 12));
            VehicleKitUtil.AddBodyPart("FrontMask", t, bodyRenderers, frontMask, body, Vector3.zero, Vector3.zero, true);
            VehicleKitUtil.AddMeshPart("HeadBezel", t, headBezel, dark, new Vector3(0f, 1.38f, 1.07f), new Vector3(0f, -90f, 0f), false);
            VehicleKitUtil.AddMeshPart("Headlight", t, headLens, lamp, new Vector3(0f, 1.38f, 1.11f), new Vector3(0f, -90f, 0f), false);

            // ---- 6. Swept motocross exhaust pipe & upturned alloy silencer ------------------
            Mesh exhaustPipe = MeshKit.GetOrCreateShared("Bike_ExhaustPipe", () => MeshKit.Tube(new[]
            {
                new Vector3(0.08f, 0.86f,  0.34f),
                new Vector3(0.24f, 0.82f,  0.32f),
                new Vector3(0.28f, 0.78f,  0.04f),
                new Vector3(0.24f, 0.82f, -0.34f),
                new Vector3(0.23f, 0.94f, -0.74f),
                new Vector3(0.23f, 1.04f, -0.96f)
            }, 0.040f, 8, true));
            Mesh silencerBody = MeshKit.GetOrCreateShared("Bike_Silencer",
                () => MeshKit.RoundedBox(new Vector3(0.115f, 0.145f, 0.56f), 0.042f, 1));
            Mesh silencerTip = MeshKit.GetOrCreateShared("Bike_SilencerTip", () => MeshKit.ExhaustTip(0.042f, 0.12f, 8));

            VehicleKitUtil.AddMeshPart("ExhaustPipe", t, exhaustPipe, chrome, Vector3.zero, Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("Silencer", t, silencerBody, frameMat,
                new Vector3(0.23f, 1.10f, -1.20f), new Vector3(16f, 0f, 0f), true);
            VehicleKitUtil.AddMeshPart("SilencerTip", t, silencerTip, dark,
                new Vector3(0.23f, 1.18f, -1.48f), new Vector3(0f, 90f, 16f), false);

            // ---- 7. Spoked alloy wheels with chunky knobbly motocross tyres -----------------
            Mesh frontTyre = MeshKit.GetOrCreateShared("Bike_TyreFront",
                () => MeshKit.Tyre(WheelRadius, -0.125f, 0.125f, 20, true, 0.032f, 16));
            Mesh rearTyre = MeshKit.GetOrCreateShared("Bike_TyreRear",
                () => MeshKit.Tyre(WheelRadius, -0.155f, 0.155f, 20, true, 0.034f, 16));
            Mesh frontRim = MeshKit.GetOrCreateShared("Bike_RimFront", () => BuildHollowAlloyRim(0.355f, 0.305f, 0.095f, 16));
            Mesh rearRim = MeshKit.GetOrCreateShared("Bike_RimRear", () => BuildHollowAlloyRim(0.355f, 0.305f, 0.120f, 16));
            Mesh wheelHub = MeshKit.GetOrCreateShared("Bike_WheelHub", () => MeshKit.Disc(0.105f, 0.16f, 10));
            Mesh spokesMesh = MeshKit.GetOrCreateShared("Bike_WheelSpokes",
                () => MeshKit.SpokedWheelHub(0.09f, 0.32f, 0.022f, 0.028f, 8));
            Mesh brakeRotor = MeshKit.GetOrCreateShared("Bike_BrakeRotor", () => MeshKit.Disc(0.235f, 0.016f, 12));
            Mesh rearSprocket = MeshKit.GetOrCreateShared("Bike_RearSprocket", () => MeshKit.Lathe(new[]
            {
                new Vector2(-0.012f, 0f),
                new Vector2(-0.012f, 0.21f),
                new Vector2( 0.012f, 0.21f),
                new Vector2( 0.012f, 0f)
            }, 18, 0.022f, 14, 0.20f));

            Transform wheelF = BuildCraftedWheel(t, "Wheel_F", new Vector3(0f, WheelRadius, 1.28f),
                frontTyre, frontRim, wheelHub, spokesMesh, brakeRotor, null,
                tyre, frameMat, chrome, dark);
            Transform wheelR = BuildCraftedWheel(t, "Wheel_R", new Vector3(0f, WheelRadius, -1.18f),
                rearTyre, rearRim, wheelHub, spokesMesh, brakeRotor, rearSprocket,
                tyre, frameMat, chrome, dark);

            // ---- 8. Rider leaning forward over the tank + fallback legs & motocross boots ---
            Transform head; Transform[] arms;
            visual.Driver = DriverVisualBuilder.Create(t, new Vector3(0f, 1.24f, -0.30f),
                DriverStyle.For(bodyColor), DriverPose.Handlebars, 0.96f, out head, out arms);
            visual.DriverHead = head;
            visual.DriverArms = arms;
            ConfigureBikeRider(visual, t);

            if (visual.Rider == null)
            {
                Mesh legL = MeshKit.GetOrCreateShared("Bike_RiderLegL", () => BuildRiderLeg(-1f));
                Mesh legR = MeshKit.GetOrCreateShared("Bike_RiderLegR", () => BuildRiderLeg( 1f));
                Mesh kneePad = MeshKit.GetOrCreateShared("Bike_KneePad", () => MeshKit.Sphere(0.095f, 8));
                Mesh bootMesh = MeshKit.GetOrCreateShared("Bike_Boot",
                    () => MeshKit.RoundedBox(new Vector3(0.16f, 0.14f, 0.34f), 0.042f, 1));

                for (int side = -1; side <= 1; side += 2)
                {
                    string tag = side < 0 ? "L" : "R";
                    VehicleKitUtil.AddMeshPart("RiderLeg_" + tag, t, side < 0 ? legL : legR, suit, Vector3.zero, Vector3.zero, false);
                    VehicleKitUtil.AddMeshPart("KneePad_" + tag, t, kneePad, dark,
                        new Vector3(side * 0.29f, 0.94f, -0.02f), Vector3.zero, false);
                    VehicleKitUtil.AddMeshPart("Boot_" + tag, t, bootMesh, trim,
                        new Vector3(side * 0.30f, 0.56f, -0.08f), Vector3.zero, false);
                }
            }

            visual.Wheels = new[] { wheelF, wheelR };
            visual.FrontWheels = new[] { wheelF };
            visual.BodyRenderers = bodyRenderers.ToArray();
            visual.TailLights = new[] { tailMr };
            return visual;
        }

        static CarVisual CreateCraftedScrambler(Transform parent, Color bodyColor, string name)
        {
            bool hi = DriverVisualBuilder.NextRiderHi;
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
            visual.FrontWheels = wheelF != null ? new[] { wheelF } : new Transform[0];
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
            Transform head; Transform[] arms;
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

        static Transform BuildCraftedWheel(Transform parent, string name, Vector3 pos,
                                           Mesh tyreMesh, Mesh rimMesh, Mesh hubMesh, Mesh spokesMesh,
                                           Mesh rotorMesh, Mesh sprocketMesh,
                                           Material tyreMat, Material rimMat, Material chromeMat, Material darkMat)
        {
            // Matches CarVisual.UpdateWheels: pivot localRotation = Euler(0, yaw, 90) * Euler(0, spin, 0).
            var pivot = Build.Empty(name, parent, pos).transform;
            pivot.localRotation = Quaternion.Euler(0f, 0f, 90f);

            var visual = Build.Empty("Mesh", pivot).transform;
            visual.localRotation = Quaternion.Euler(0f, 0f, -90f);

            VehicleKitUtil.AddMeshPart("Tyre", visual, tyreMesh, tyreMat, Vector3.zero, Vector3.zero, true);
            VehicleKitUtil.AddMeshPart("Rim", visual, rimMesh, rimMat, Vector3.zero, Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("Hub", visual, hubMesh, darkMat, Vector3.zero, Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("Spokes", visual, spokesMesh, chromeMat, Vector3.zero, Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("BrakeRotor", visual, rotorMesh, chromeMat, new Vector3(0.085f, 0f, 0f), Vector3.zero, false);
            if (sprocketMesh != null)
            {
                VehicleKitUtil.AddMeshPart("Sprocket", visual, sprocketMesh, darkMat, new Vector3(-0.105f, 0f, 0f), Vector3.zero, false);
            }
            return pivot;
        }

        static Mesh BuildHollowAlloyRim(float outerR, float innerR, float halfW, int segments)
        {
            var profile = new[]
            {
                new Vector2(-halfW, innerR),
                new Vector2(-halfW, outerR),
                new Vector2( halfW, outerR),
                new Vector2( halfW, innerR),
                new Vector2(-halfW, innerR)
            };
            return MeshKit.Lathe(profile, segments);
        }

        static Mesh BuildFrameSpar(float side)
        {
            return MeshKit.Tube(new[]
            {
                new Vector3(side * 0.04f, 1.38f,  0.88f),
                new Vector3(side * 0.14f, 1.12f,  0.42f),
                new Vector3(side * 0.16f, 0.88f, -0.08f),
                new Vector3(side * 0.16f, 0.68f, -0.32f)
            }, 0.032f, 6, true);
        }

        static Mesh BuildFrameCradle(float side)
        {
            return MeshKit.Tube(new[]
            {
                new Vector3(side * 0.04f, 1.24f,  0.94f),
                new Vector3(side * 0.13f, 0.48f,  0.46f),
                new Vector3(side * 0.14f, 0.46f, -0.24f),
                new Vector3(side * 0.16f, 0.68f, -0.32f)
            }, 0.026f, 6, true);
        }

        static Mesh BuildSubframe(float side)
        {
            return MeshKit.Tube(new[]
            {
                new Vector3(side * 0.15f, 0.72f, -0.30f),
                new Vector3(side * 0.14f, 1.06f, -1.04f),
                new Vector3(side * 0.15f, 1.08f, -0.22f)
            }, 0.024f, 6, true);
        }

        static Mesh BuildSwingarm(float side)
        {
            return MeshKit.EllipticalTube(new[]
            {
                new Vector3(side * 0.165f, 0.68f, -0.32f),
                new Vector3(side * 0.200f, 0.64f, -0.78f),
                new Vector3(side * 0.205f, 0.62f, -1.18f)
            }, 0.032f, 0.056f, 6, true);
        }

        static Mesh BuildRiderLeg(float side)
        {
            return MeshKit.Tube(new[]
            {
                new Vector3(side * 0.20f, 1.18f, -0.34f),
                new Vector3(side * 0.28f, 0.94f, -0.02f),
                new Vector3(side * 0.30f, 0.60f, -0.14f)
            }, 0.088f, 8, true);
        }

        internal static Transform MakeWheel(Transform parent, Vector3 pos, float radius, float width,
            Material tyre, Material rim, string name)
        {
            var pivot = Build.Empty(name, parent, pos);
            pivot.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            float d = radius * 2f;
            Build.Part("Tyre", PrimitiveType.Cylinder, pivot.transform,
                Vector3.zero, new Vector3(d, width * 0.5f, d), tyre);
            Build.Part("Hub", PrimitiveType.Cylinder, pivot.transform,
                new Vector3(0f, 0.01f, 0f), new Vector3(d * 0.5f, width * 0.55f, d * 0.5f), rim);
            return pivot.transform;
        }
    }
}
