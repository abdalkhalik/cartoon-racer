using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Builds the four procedural cartoon car archetypes (ClassicGT, CityHatch, MuscleCoupe,
    /// RallyBuggy) using <see cref="MeshKit"/> procedural meshes and <see cref="MatFactory"/>
    /// materials. Populates the exact <see cref="CarVisual"/> contract and attaches
    /// <see cref="CarDamage"/> for cosmetic crash progression.
    /// </summary>
    public static class CarKitBuilder
    {
        public const float StandardWheelRadius = CarVisualBuilder.WheelRadius; // 0.62 m
        public const float BuggyWheelRadius = 0.62f;

        // Crafted car steering & suspension tuning constants.
        public const float CraftedBuggySteerRadius = 0.19f;
        public const float CraftedOpenCarSteerRadius = 0.185f;
        public const float CraftedBuggySteerTiltDeg = 30f;
        public const float CraftedOpenCarSteerTiltDeg = 30f;
        public const float CraftedBuggySteerMaxDeg = 110f;
        public const float CraftedOpenCarSteerMaxDeg = 110f;
        public const float CraftedBuggySuspensionTravel = 0.16f;
        public const float CraftedOpenCarSuspensionTravel = 0.10f;
        public const float StreetCarSuspensionTravel = 0.11f;

        const float KitPaintSmoothness = 0.80f;
        const float KitPaintMetallic = 0.10f;

        struct KitMaterials
        {
            public Material Body;
            public Material Trim;
            public Material Dark;
            public Material Chrome;
            public Material Tyre;
            public Material Rim;
            public Material Glass;
            public Material Headlight;
            public Material HeadlightDark;
            public Material Taillight;
            public Material Stripe;
            public Material Cream;
            public Material Spring;
            public Material GoldGlow;
        }

        struct BuildContext
        {
            public CarArchetype Archetype;
            public Transform Root;
            public KitMaterials Mats;
            public List<MeshRenderer> BodyRenderers;
            public List<MeshRenderer> TailLights;
            public Transform Spoiler;
            public Transform Antenna;
            public Transform FrontBumper;
            public Transform HoodPivot;
            public MeshRenderer BrokenHeadlight;
            public Vector3 SmokeAnchor;
            public Vector3 SeatPos;
            public float DriverScale;
            public bool OpenSideWindows;
        }

        struct GreenhouseSpec
        {
            public float BeltY;
            public float RearBeltY;
            public float RoofBotY;
            public float RoofTopY;

            // Z positions of A, B and C pillar centrelines at beltline and roof.
            public float ZABot, ZATop;
            public float ZBBot, ZBTop;
            public float ZCBot, ZCTop;

            // Outer X half-width of the greenhouse hull at A and C pillars (B is interpolated + bowed).
            public float OuterHwABot, OuterHwATop;
            public float OuterHwCBot, OuterHwCTop;

            // Pillar half-thickness (X) and half-chord (Z).
            public float AHalfX, AHalfZ;
            public float BHalfX, BHalfZ;
            public float CHalfX, CHalfZBot, CHalfZTop;

            // Subtle automotive curvature bows.
            public float WindscreenBow;
            public float RearWindowBow;
            public float SideBowV;
            public float SidePlanBow;

            public Material RoofMat;
            public bool RoofIsBody;
            public float RoofOverhangFront;
            public float RoofOverhangRear;
            public int RoofCornerPts;
        }

        public static CarVisual Create(Transform parent, Color bodyColor, CarArchetype archetype, string name = "Visual")
        {
            bool isPlayer = DriverVisualBuilder.NextRiderHi;
            if (LookSettings.Current != LookTier.Classic)
            {
                CarVisual craftedCar = CreateCraftedCar(parent, bodyColor, archetype, isPlayer, name);
                if (craftedCar != null)
                    return craftedCar;
            }

            var root = Build.Empty(name, parent);
            var visual = root.AddComponent<CarVisual>();
            visual.Root = root.transform;
            visual.BaseScale = Vector3.one;
            visual.PaintSmoothness = KitPaintSmoothness;
            visual.PaintMetallic = KitPaintMetallic;
            visual.CurrentPaintColor = bodyColor;

            var mats = CreateMaterials(bodyColor, archetype);
            var ctx = new BuildContext
            {
                Archetype = archetype,
                Root = root.transform,
                Mats = mats,
                BodyRenderers = new List<MeshRenderer>(18),
                TailLights = new List<MeshRenderer>(4),
                SmokeAnchor = new Vector3(0.14f, 1.18f, 1.24f),
                SeatPos = new Vector3(0f, 0.78f, -0.32f),
                DriverScale = 0.80f,
                OpenSideWindows = isPlayer && LookSettings.Current != LookTier.Classic
            };

            switch (archetype)
            {
                case CarArchetype.CityHatch:
                    BuildCityHatch(ref ctx);
                    break;
                case CarArchetype.MuscleCoupe:
                    BuildMuscleCoupe(ref ctx);
                    break;
                case CarArchetype.RallyBuggy:
                    BuildRallyBuggy(ref ctx);
                    break;
                default:
                    BuildClassicGT(ref ctx);
                    break;
            }

            // Wheels match CarVisualBuilder's exact axle positions so physics and handling stay identical.
            Transform[] allWheels;
            Transform[] frontWheels;
            BuildWheels(ref ctx, out allWheels, out frontWheels);

            // Steering wheel + Cartoon driver from DriverVisuals.
            visual.SteeringWheel = BuildSteeringWheel(ctx.Root, ctx.SeatPos, ctx.DriverScale, mats.Dark, mats.Chrome);

            if (!DriverVisualBuilder.NextVehicleType.HasValue)
                DriverVisualBuilder.NextVehicleType = VehicleType.Car;
            Transform head;
            Transform[] arms;
            visual.Driver = DriverVisualBuilder.Create(
                ctx.Root, ctx.SeatPos, DriverStyle.For(bodyColor), DriverPose.Wheel,
                ctx.DriverScale, out head, out arms);
            visual.DriverHead = head;
            visual.DriverArms = arms;
            visual.Rider = visual.Driver != null ? visual.Driver.GetComponent<RiderRig>() : null;
            if (visual.Rider != null)
            {
                if (archetype != CarArchetype.RallyBuggy)
                    visual.Rider.Seat(DriverVisualBuilder.SeatForCarArchetype(ctx.Root, archetype));
                if (visual.SteeringWheel != null)
                    visual.Rider.BindSteeringWheel(visual.SteeringWheel, 0.20f);
            }

            visual.Wheels = allWheels;
            visual.FrontWheels = frontWheels;
            visual.WheelSpringIndices = new[] { 0, 1, 2, 3 };
            visual.WheelSuspensionTravel = archetype == CarArchetype.RallyBuggy
                ? CraftedBuggySuspensionTravel
                : StreetCarSuspensionTravel;
            visual.Spoiler = ctx.Spoiler;
            visual.Antenna = ctx.Antenna;
            visual.BodyRenderers = ctx.BodyRenderers.ToArray();
            visual.TailLights = ctx.TailLights.ToArray();

            var damage = root.AddComponent<CarDamage>();
            damage.Configure(
                ctx.FrontBumper,
                ctx.HoodPivot,
                ctx.BrokenHeadlight,
                mats.Headlight,
                mats.HeadlightDark,
                ctx.SmokeAnchor);

            return visual;
        }

        static string CraftedMachineNameFor(CarArchetype archetype)
        {
            switch (archetype)
            {
                case CarArchetype.RallyBuggy:  return "buggy";
                case CarArchetype.MuscleCoupe: return "cruiser";
                case CarArchetype.CityHatch:   return "pip";
                default:                       return "roadster"; // ClassicGT
            }
        }

        static CarVisual CreateCraftedCar(Transform parent, Color bodyColor, CarArchetype archetype, bool hi, string name)
        {
            string machineName = CraftedMachineNameFor(archetype);
            CraftedAsset asset = MachineKit.LoadMachine(machineName, hi);
            if (asset == null)
                return null;

            var root = Build.Empty(name, parent);
            var visual = root.AddComponent<CarVisual>();
            visual.Root = root.transform;
            visual.BaseScale = Vector3.one;
            var t = root.transform;

            MachineInstance built = MachineKit.Build(asset, t, bodyColor, hi);
            if (built == null)
            {
                Build.SafeDestroy(root);
                return null;
            }

            bool isBuggy = archetype == CarArchetype.RallyBuggy;
            float steerRadius = isBuggy ? CraftedBuggySteerRadius : CraftedOpenCarSteerRadius;
            float steerTiltDeg = isBuggy ? CraftedBuggySteerTiltDeg : CraftedOpenCarSteerTiltDeg;
            float steerMaxDeg = isBuggy ? CraftedBuggySteerMaxDeg : CraftedOpenCarSteerMaxDeg;
            float suspensionTravel = isBuggy ? CraftedBuggySuspensionTravel : CraftedOpenCarSuspensionTravel;

            Transform steerNode = built.Node("steer");
            Transform wheelFL = built.Node("wheelFL");
            Transform wheelFR = built.Node("wheelFR");
            Transform wheelRL = built.Node("wheelRL");
            Transform wheelRR = built.Node("wheelRR");

            var wheels = new List<Transform>(4);
            var front = new List<Transform>(2);
            var springIndices = new List<int>(4);
            if (wheelFL != null) { wheels.Add(wheelFL); front.Add(wheelFL); springIndices.Add(0); }
            if (wheelFR != null) { wheels.Add(wheelFR); front.Add(wheelFR); springIndices.Add(1); }
            if (wheelRL != null) { wheels.Add(wheelRL); springIndices.Add(2); }
            if (wheelRR != null) { wheels.Add(wheelRR); springIndices.Add(3); }

            visual.Wheels = wheels.ToArray();
            visual.FrontWheels = front.ToArray();
            visual.CraftedWheels = true;
            visual.CraftedWheelRadius = isBuggy ? BuggyWheelRadius : StandardWheelRadius;
            visual.WheelSpringIndices = springIndices.ToArray();
            visual.WheelSuspensionTravel = suspensionTravel;

            Transform gripL, gripR;
            Vector3 steerAxis;
            MachineKit.CreateSteeringGrips(steerNode, steerRadius, steerTiltDeg,
                out gripL, out gripR, out steerAxis);
            visual.SteeringWheel = steerNode;
            visual.CraftedSteeringWheel = steerNode != null;
            visual.SteeringWheelAxis = steerAxis;
            visual.SteeringWheelMaxDeg = steerMaxDeg;

            MachineKit.BindVisualRenderers(visual, built, machineName, bodyColor, hi);
            visual.CacheCraftedRestPose();

            RiderSeat seat = DriverVisualBuilder.SeatForCraftedCar(t, archetype, gripL, gripR);
            if (!DriverVisualBuilder.NextVehicleType.HasValue)
                DriverVisualBuilder.NextVehicleType = VehicleType.Car;
            Transform head;
            Transform[] arms;
            visual.Driver = DriverVisualBuilder.Create(
                t, seat.HipsPos, DriverStyle.For(bodyColor), DriverPose.Wheel,
                0.90f, out head, out arms);
            visual.DriverHead = head;
            visual.DriverArms = arms;
            visual.Rider = visual.Driver != null ? visual.Driver.GetComponent<RiderRig>() : null;
            if (visual.Rider != null)
                visual.Rider.Seat(seat);

            Vector3 smokeAnchor = isBuggy
                ? new Vector3(0.12f, 1.18f, 1.12f)
                : new Vector3(0.12f, 1.05f, 1.15f);
            var damage = root.AddComponent<CarDamage>();
            damage.Configure(null, null, null, null, null, smokeAnchor);

            return visual;
        }

        static KitMaterials CreateMaterials(Color bodyColor, CarArchetype archetype)
        {
            Color rimColor = archetype == CarArchetype.RallyBuggy
                ? Palette.Rim
                : new Color(0.86f, 0.88f, 0.92f);

            Color springColor = archetype == CarArchetype.RallyBuggy
                ? Palette.Danger
                : Palette.Gold;

            return new KitMaterials
            {
                Body = MatFactory.Solid(bodyColor, KitPaintSmoothness, KitPaintMetallic),
                Trim = MatFactory.Solid(Palette.Darker(bodyColor, 0.45f), 0.35f, 0.05f),
                Dark = MatFactory.Solid(new Color(0.14f, 0.15f, 0.19f), 0.25f, 0.05f),
                Chrome = MatFactory.Solid(Palette.Chrome, 0.90f, 1.00f),
                Tyre = MatFactory.Solid(Palette.Tyre, 0.20f, 0.00f),
                Rim = MatFactory.Solid(rimColor, 0.78f, 0.80f),
                // Dark blue-grey automotive tint at ~0.62 alpha with 0.85 smoothness (MatFactory.Glass)
                // so windows catch sky reflections while the driver's helmet remains faintly visible.
                Glass = MatFactory.Glass(new Color(0.14f, 0.22f, 0.30f), 0.62f),
                Headlight = MatFactory.Glow(Palette.Headlight, 3.0f),
                HeadlightDark = MatFactory.Solid(new Color(0.12f, 0.13f, 0.16f), 0.35f, 0.10f),
                Taillight = MatFactory.Glow(new Color(0.95f, 0.08f, 0.08f), 1.4f),
                Stripe = MatFactory.Solid(new Color(0.96f, 0.96f, 0.98f), 0.80f, 0.10f),
                Cream = MatFactory.Solid(new Color(0.97f, 0.93f, 0.84f), 0.78f, 0.08f),
                Spring = MatFactory.Solid(springColor, 0.65f, 0.20f),
                GoldGlow = MatFactory.Glow(Palette.Gold, 1.6f)
            };
        }

        // =====================================================================================
        //  1. CLASSIC GT — smooth fastback (~1.68 m roof), closed doors (~1.12 m beltline),
        //     long-ish hood, round lamps front & rear, centre stripe over hood, roof & tail
        // =====================================================================================

        static void BuildClassicGT(ref BuildContext ctx)
        {
            ctx.SeatPos = new Vector3(0f, 0.78f, -0.32f);
            ctx.DriverScale = 0.80f;
            ctx.SmokeAnchor = new Vector3(0.16f, 1.16f, 1.22f);

            // Closed lower body with full door sides (sill 0.38 m -> beltline 1.12 m) and short rounded tail.
            Mesh bodyMesh = MeshKit.GetOrCreate(ctx.Archetype, "Body", () => MeshKit.Loft(new[]
            {
                new LoftSection(-1.72f, 0.64f, 0.60f, 0.56f, 1.06f, 0.13f),
                new LoftSection(-1.54f, 0.69f, 0.73f, 0.76f, 1.14f, 0.11f),
                new LoftSection(-1.34f, 0.65f, 0.72f, 0.90f, 1.15f, 0.10f),
                new LoftSection(-0.96f, 0.70f, 0.74f, 0.68f, 1.13f, 0.10f),
                new LoftSection(-0.66f, 0.84f, 0.80f, 0.38f, 1.12f, 0.09f),
                new LoftSection( 0.46f, 0.84f, 0.80f, 0.38f, 1.12f, 0.09f),
                new LoftSection( 0.72f, 0.72f, 0.77f, 0.66f, 1.11f, 0.10f),
                new LoftSection( 1.00f, 0.68f, 0.71f, 0.82f, 1.08f, 0.10f),
                new LoftSection( 1.30f, 0.65f, 0.70f, 0.90f, 1.05f, 0.10f),
                new LoftSection( 1.58f, 0.70f, 0.68f, 0.66f, 1.00f, 0.11f),
                new LoftSection( 1.78f, 0.64f, 0.60f, 0.52f, 0.92f, 0.13f)
            }, 5, 0.12f, 0.14f, 2));
            AddBodyPart(ref ctx, "Body", bodyMesh, Vector3.zero, Vector3.zero, true);

            // Sleek elliptical fender arches hugging the big wheels cleanly.
            AddWheelArches(ref ctx, 0.79f, 0.82f, 0.085f, 0.088f, 0.045f, 1.295f, 1.305f);
            AddDoorDetails(ref ctx, 0.815f, 0.42f, 0.98f, 0.44f, -0.64f, -0.30f);
            AddUnderbodyAndInterior(ref ctx, 1.18f, 0.34f, 3.06f, 0.44f, -0.32f, 0.92f, 0.36f, 1.08f);

            // Hinged long-ish GT hood (rear-left hinge so damage level 2 pops the front-right corner).
            Vector3 hoodHinge = new Vector3(-0.44f, 1.09f, 0.58f);
            ctx.HoodPivot = Build.Empty("HoodPivot", ctx.Root, hoodHinge).transform;
            Mesh hoodMesh = MeshKit.GetOrCreate(ctx.Archetype, "Hood", () => MeshKit.Loft(new[]
            {
                new LoftSection(0.02f, 0.54f, 0.52f, -0.04f, 0.06f, 0.04f),
                new LoftSection(0.42f, 0.52f, 0.48f, -0.06f, 0.03f, 0.04f),
                new LoftSection(0.82f, 0.46f, 0.42f, -0.10f, -0.02f, 0.04f),
                new LoftSection(1.10f, 0.40f, 0.36f, -0.15f, -0.08f, 0.04f)
            }, 4, 0.04f, 0.06f, 1));
            var hoodGo = AddMeshPart("Hood", ctx.HoodPivot, hoodMesh, ctx.Mats.Body,
                new Vector3(0.44f, 0f, 0f), Vector3.zero, true);
            ctx.BodyRenderers.Add(hoodGo.GetComponent<MeshRenderer>());

            // Real closed fastback greenhouse: A/B/C pillars, smooth roof (top ~1.68 m) & inset glass panels.
            BuildGreenhouse(ref ctx, new GreenhouseSpec
            {
                BeltY = 1.12f,
                RearBeltY = 1.14f,
                RoofBotY = 1.60f,
                RoofTopY = 1.68f,

                ZABot = 0.54f,
                ZATop = 0.12f,
                ZBBot = -0.38f,
                ZBTop = -0.42f,
                ZCBot = -1.42f,
                ZCTop = -0.84f,

                OuterHwABot = 0.73f,
                OuterHwATop = 0.58f,
                OuterHwCBot = 0.68f,
                OuterHwCTop = 0.56f,

                AHalfX = 0.042f,
                AHalfZ = 0.052f,
                BHalfX = 0.036f,
                BHalfZ = 0.044f,
                CHalfX = 0.046f,
                CHalfZBot = 0.13f,
                CHalfZTop = 0.10f,

                WindscreenBow = 0.042f,
                RearWindowBow = 0.034f,
                SideBowV = 0.015f,
                SidePlanBow = 0.018f,

                RoofMat = ctx.Mats.Body,
                RoofIsBody = true,
                RoofOverhangFront = 0.02f,
                RoofOverhangRear = 0.02f,
                RoofCornerPts = 4
            });

            // Bold centre racing stripe over hood, roof, and short rounded tail.
            Mesh hoodStripe = MeshKit.GetOrCreate(ctx.Archetype, "StripeHood", () => MeshKit.Stripe(new[]
            {
                new Vector2(0.04f, 0.072f),
                new Vector2(0.42f, 0.042f),
                new Vector2(0.82f, -0.008f),
                new Vector2(1.10f, -0.068f)
            }, 0f, 0.135f, 0.014f));
            AddMeshPart("Stripe_Hood", ctx.HoodPivot, hoodStripe, ctx.Mats.Stripe,
                new Vector3(0.44f, 0f, 0f), Vector3.zero, false);

            Mesh roofStripe = MeshKit.GetOrCreate(ctx.Archetype, "StripeRoof", () => MeshKit.Stripe(new[]
            {
                new Vector2(-0.92f, 1.668f),
                new Vector2(-0.68f, 1.692f),
                new Vector2(-0.10f, 1.692f),
                new Vector2( 0.15f, 1.668f)
            }, 0f, 0.135f, 0.014f));
            AddMeshPart("Stripe_Roof", ctx.Root, roofStripe, ctx.Mats.Stripe, Vector3.zero, Vector3.zero, false);

            Mesh tailStripe = MeshKit.GetOrCreate(ctx.Archetype, "StripeTail", () => MeshKit.Stripe(new[]
            {
                new Vector2(-1.72f, 1.074f),
                new Vector2(-1.60f, 1.132f),
                new Vector2(-1.52f, 1.152f)
            }, 0f, 0.135f, 0.014f));
            AddMeshPart("Stripe_Tail", ctx.Root, tailStripe, ctx.Mats.Stripe, Vector3.zero, Vector3.zero, false);

            // Subtle rounded ducktail lip spoiler (body-coloured).
            var spoilerPivot = Build.Empty("Spoiler", ctx.Root, new Vector3(0f, 1.10f, -1.74f)).transform;
            Mesh duckMesh = MeshKit.GetOrCreate(ctx.Archetype, "Ducktail",
                () => MeshKit.RoundedBox(new Vector3(1.18f, 0.13f, 0.28f), 0.045f, 1));
            var duckGo = AddMeshPart("Ducktail", spoilerPivot, duckMesh, ctx.Mats.Body,
                Vector3.zero, new Vector3(-20f, 0f, 0f), true);
            ctx.BodyRenderers.Add(duckGo.GetComponent<MeshRenderer>());
            ctx.Spoiler = spoilerPivot;

            // Chrome front & rear bumpers with classic overriders.
            Mesh bumperMesh = MeshKit.GetOrCreate(ctx.Archetype, "Bumper",
                () => MeshKit.RoundedBox(new Vector3(1.44f, 0.15f, 0.18f), 0.055f, 1));
            Mesh overriderMesh = MeshKit.GetOrCreateShared("Overrider",
                () => MeshKit.Box(new Vector3(0.085f, 0.22f, 0.13f)));

            var frontBumperPivot = Build.Empty("Bumper_F", ctx.Root, new Vector3(0f, 0.60f, 1.90f)).transform;
            AddMeshPart("Bar", frontBumperPivot, bumperMesh, ctx.Mats.Chrome, Vector3.zero, Vector3.zero, true);
            AddMeshPart("Overrider_L", frontBumperPivot, overriderMesh, ctx.Mats.Chrome, new Vector3(-0.36f, 0.04f, 0.05f), Vector3.zero, false);
            AddMeshPart("Overrider_R", frontBumperPivot, overriderMesh, ctx.Mats.Chrome, new Vector3( 0.36f, 0.04f, 0.05f), Vector3.zero, false);
            ctx.FrontBumper = frontBumperPivot;

            var rearBumperPivot = Build.Empty("Bumper_R", ctx.Root, new Vector3(0f, 0.60f, -1.86f)).transform;
            AddMeshPart("Bar", rearBumperPivot, bumperMesh, ctx.Mats.Chrome, Vector3.zero, Vector3.zero, true);
            AddMeshPart("Overrider_L", rearBumperPivot, overriderMesh, ctx.Mats.Chrome, new Vector3(-0.38f, 0.04f, -0.05f), Vector3.zero, false);
            AddMeshPart("Overrider_R", rearBumperPivot, overriderMesh, ctx.Mats.Chrome, new Vector3( 0.38f, 0.04f, -0.05f), Vector3.zero, false);

            // Oval chrome grille surround + dark recess.
            Mesh grilleRing = MeshKit.GetOrCreate(ctx.Archetype, "GrilleRing",
                () => MeshKit.RoundedBox(new Vector3(0.84f, 0.22f, 0.10f), 0.085f, 1));
            Mesh grilleCore = MeshKit.GetOrCreate(ctx.Archetype, "GrilleCore",
                () => MeshKit.Box(new Vector3(0.74f, 0.14f, 0.08f)));
            AddMeshPart("GrilleRing", ctx.Root, grilleRing, ctx.Mats.Chrome, new Vector3(0f, 0.76f, 1.87f), Vector3.zero, false);
            AddMeshPart("GrilleCore", ctx.Root, grilleCore, ctx.Mats.Dark, new Vector3(0f, 0.76f, 1.90f), Vector3.zero, false);

            // Round headlights with chrome bezels.
            ctx.BrokenHeadlight = AddRoundHeadlights(ref ctx, 0.48f, 0.90f, 1.79f, 0.175f, 0.14f);

            // Clean rear: round taillights with chrome bezels + recessed dark plate panel + dual chrome exhausts.
            AddRoundTaillights(ref ctx, 0.48f, 0.88f, -1.80f, 0.135f);
            AddRearPlatePanel(ref ctx, 0.48f, 0.20f, 0.85f, -1.82f);
            AddRearExhausts(ref ctx, 0.34f, 0.44f, -1.86f, 0.072f, true);

            // Sleek bullet side mirrors mounted cleanly at the front of the doors.
            AddSideMirrors(ref ctx, 0.78f, 1.15f, 0.34f, ctx.Mats.Body, true);
        }

        // =====================================================================================
        //  2. CITY HATCH — short (~3.5 m) & tall (~1.95 m roof), full doors (~1.22 m beltline),
        //     upright windscreen & near-vertical rear hatch, short hood, big round headlights,
        //     cream roof with roof rack & spare tyre lying flat on the rack
        // =====================================================================================

        static void BuildCityHatch(ref BuildContext ctx)
        {
            ctx.SeatPos = new Vector3(0f, 0.94f, -0.24f);
            ctx.DriverScale = 0.88f;
            ctx.SmokeAnchor = new Vector3(0.14f, 1.24f, 1.18f);

            // Short (~3.48 m including caps), chunky, tall-sided lower body (sill 0.36 m -> beltline 1.22 m).
            Mesh bodyMesh = MeshKit.GetOrCreate(ctx.Archetype, "Body", () => MeshKit.Loft(new[]
            {
                new LoftSection(-1.62f, 0.68f, 0.72f, 0.56f, 1.22f, 0.11f),
                new LoftSection(-1.48f, 0.69f, 0.74f, 0.78f, 1.23f, 0.11f),
                new LoftSection(-1.34f, 0.65f, 0.73f, 0.90f, 1.23f, 0.10f),
                new LoftSection(-0.96f, 0.70f, 0.74f, 0.68f, 1.22f, 0.10f),
                new LoftSection(-0.66f, 0.84f, 0.82f, 0.36f, 1.22f, 0.10f),
                new LoftSection( 0.58f, 0.84f, 0.82f, 0.36f, 1.22f, 0.10f),
                new LoftSection( 0.80f, 0.72f, 0.78f, 0.68f, 1.20f, 0.10f),
                new LoftSection( 1.04f, 0.68f, 0.72f, 0.82f, 1.17f, 0.10f),
                new LoftSection( 1.30f, 0.65f, 0.71f, 0.90f, 1.14f, 0.10f),
                new LoftSection( 1.54f, 0.68f, 0.67f, 0.66f, 1.08f, 0.11f),
                new LoftSection( 1.64f, 0.64f, 0.60f, 0.54f, 1.00f, 0.12f)
            }, 5, 0.10f, 0.12f, 2));
            AddBodyPart(ref ctx, "Body", bodyMesh, Vector3.zero, Vector3.zero, true);

            AddWheelArches(ref ctx, 0.79f, 0.82f, 0.086f, 0.088f, 0.046f, 1.305f, 1.310f);
            AddDoorDetails(ref ctx, 0.83f, 0.40f, 1.08f, 0.54f, -0.64f, -0.26f);
            AddUnderbodyAndInterior(ref ctx, 1.18f, 0.34f, 2.90f, 0.44f, -0.24f, 1.08f, 0.52f, 1.18f);

            // Short friendly clamshell hood (hinged rear-left for damage level 2).
            Vector3 hoodHinge = new Vector3(-0.42f, 1.19f, 0.76f);
            ctx.HoodPivot = Build.Empty("HoodPivot", ctx.Root, hoodHinge).transform;
            Mesh hoodMesh = MeshKit.GetOrCreate(ctx.Archetype, "Hood", () => MeshKit.Loft(new[]
            {
                new LoftSection(0.02f, 0.52f, 0.50f, -0.04f, 0.06f, 0.045f),
                new LoftSection(0.42f, 0.49f, 0.46f, -0.07f, 0.02f, 0.045f),
                new LoftSection(0.82f, 0.42f, 0.38f, -0.13f, -0.06f, 0.045f)
            }, 4, 0.04f, 0.05f, 1));
            var hoodGo = AddMeshPart("Hood", ctx.HoodPivot, hoodMesh, ctx.Mats.Body,
                new Vector3(0.42f, 0f, 0f), Vector3.zero, true);
            ctx.BodyRenderers.Add(hoodGo.GetComponent<MeshRenderer>());

            // Tall upright hatchback greenhouse (beltline 1.22 m -> roof top 1.95 m):
            // body-coloured A/B/C pillars, upright windscreen, near-vertical rear hatch & cream roof cap.
            BuildGreenhouse(ref ctx, new GreenhouseSpec
            {
                BeltY = 1.22f,
                RearBeltY = 1.22f,
                RoofBotY = 1.86f,
                RoofTopY = 1.95f,

                ZABot = 0.72f,
                ZATop = 0.44f,
                ZBBot = -0.34f,
                ZBTop = -0.36f,
                ZCBot = -1.52f,
                ZCTop = -1.36f,

                OuterHwABot = 0.74f,
                OuterHwATop = 0.62f,
                OuterHwCBot = 0.70f,
                OuterHwCTop = 0.61f,

                AHalfX = 0.044f,
                AHalfZ = 0.050f,
                BHalfX = 0.036f,
                BHalfZ = 0.044f,
                CHalfX = 0.046f,
                CHalfZBot = 0.075f,
                CHalfZTop = 0.070f,

                WindscreenBow = 0.042f,
                RearWindowBow = 0.028f,
                SideBowV = 0.014f,
                SidePlanBow = 0.018f,

                RoofMat = ctx.Mats.Cream,
                RoofIsBody = false,
                RoofOverhangFront = 0.025f,
                RoofOverhangRear = 0.025f,
                RoofCornerPts = 5
            });

            // Roof rack basket + spare tyre lying flat on the cream roof (nothing hanging off the tail).
            BuildRoofRackAndSpare(ref ctx);

            // Compact chrome smile bumpers (narrow enough to stay clear of the corner-mounted wheels).
            Mesh bumperMesh = MeshKit.GetOrCreate(ctx.Archetype, "Bumper",
                () => MeshKit.RoundedBox(new Vector3(1.32f, 0.16f, 0.18f), 0.06f, 1));
            var frontBumper = Build.Empty("Bumper_F", ctx.Root, new Vector3(0f, 0.60f, 1.77f)).transform;
            AddMeshPart("Bar", frontBumper, bumperMesh, ctx.Mats.Chrome, Vector3.zero, Vector3.zero, true);
            ctx.FrontBumper = frontBumper;

            AddMeshPart("Bumper_R", ctx.Root, bumperMesh, ctx.Mats.Chrome, new Vector3(0f, 0.62f, -1.75f), Vector3.zero, true);

            // Friendly oval grille + chrome smile bar.
            Mesh grille = MeshKit.GetOrCreate(ctx.Archetype, "Grille",
                () => MeshKit.RoundedBox(new Vector3(0.66f, 0.20f, 0.10f), 0.085f, 1));
            AddMeshPart("Grille", ctx.Root, grille, ctx.Mats.Dark, new Vector3(0f, 0.78f, 1.74f), Vector3.zero, false);
            Mesh grilleBar = MeshKit.GetOrCreate(ctx.Archetype, "GrilleBar",
                () => MeshKit.Box(new Vector3(0.74f, 0.055f, 0.08f)));
            AddMeshPart("GrilleBar", ctx.Root, grilleBar, ctx.Mats.Chrome, new Vector3(0f, 0.78f, 1.78f), Vector3.zero, false);

            // Big friendly round headlights!
            ctx.BrokenHeadlight = AddRoundHeadlights(ref ctx, 0.46f, 1.00f, 1.66f, 0.215f, 0.175f);

            // Clean rear: round taillights with chrome bezels, recessed dark plate panel, single chrome exhaust.
            AddRoundTaillights(ref ctx, 0.48f, 0.96f, -1.69f, 0.142f);
            AddRearPlatePanel(ref ctx, 0.48f, 0.22f, 0.92f, -1.71f);
            AddRearExhausts(ref ctx, 0.34f, 0.45f, -1.75f, 0.065f, false);

            // Cream side mirrors matching the two-tone roof.
            AddSideMirrors(ref ctx, 0.80f, 1.26f, 0.50f, ctx.Mats.Cream, false);

            // Cute little roof antenna at front-left of cream roof.
            ctx.Antenna = BuildAntenna(ctx.Root, new Vector3(-0.46f, 1.93f, 0.34f), 0.34f, ctx.Mats.Dark, ctx.Mats.Chrome);
        }

        static void BuildRoofRackAndSpare(ref BuildContext ctx)
        {
            var rack = Build.Empty("RoofRack", ctx.Root, new Vector3(0f, 1.96f, -0.48f)).transform;

            Mesh sideRail = MeshKit.GetOrCreate(ctx.Archetype, "RackSide",
                () => MeshKit.Tube(new[] { new Vector3(0f, 0f, -0.50f), new Vector3(0f, 0f, 0.50f) }, 0.025f, 6, true));
            Mesh endRail = MeshKit.GetOrCreate(ctx.Archetype, "RackEnd",
                () => MeshKit.Tube(new[] { new Vector3(-0.46f, 0f, 0f), new Vector3(0.46f, 0f, 0f) }, 0.025f, 6, true));
            Mesh crossBar = MeshKit.GetOrCreate(ctx.Archetype, "RackCross",
                () => MeshKit.Box(new Vector3(0.90f, 0.036f, 0.05f)));
            Mesh foot = MeshKit.GetOrCreate(ctx.Archetype, "RackFoot",
                () => MeshKit.Box(new Vector3(0.05f, 0.08f, 0.07f)));

            AddMeshPart("Rail_L", rack, sideRail, ctx.Mats.Chrome, new Vector3(-0.45f, 0.045f, 0f), Vector3.zero, false);
            AddMeshPart("Rail_R", rack, sideRail, ctx.Mats.Chrome, new Vector3( 0.45f, 0.045f, 0f), Vector3.zero, false);
            AddMeshPart("Bar_F", rack, endRail, ctx.Mats.Chrome, new Vector3(0f, 0.045f,  0.48f), Vector3.zero, false);
            AddMeshPart("Bar_R", rack, endRail, ctx.Mats.Chrome, new Vector3(0f, 0.045f, -0.48f), Vector3.zero, false);
            AddMeshPart("Bar_M", rack, crossBar, ctx.Mats.Dark,  new Vector3(0f, 0.01f,  0.00f), Vector3.zero, false);

            AddMeshPart("Foot_FL", rack, foot, ctx.Mats.Dark, new Vector3(-0.45f, -0.015f,  0.38f), Vector3.zero, false);
            AddMeshPart("Foot_FR", rack, foot, ctx.Mats.Dark, new Vector3( 0.45f, -0.015f,  0.38f), Vector3.zero, false);
            AddMeshPart("Foot_RL", rack, foot, ctx.Mats.Dark, new Vector3(-0.45f, -0.015f, -0.38f), Vector3.zero, false);
            AddMeshPart("Foot_RR", rack, foot, ctx.Mats.Dark, new Vector3( 0.45f, -0.015f, -0.38f), Vector3.zero, false);

            // Spare tyre lying flat inside the roof rack (rotated Z +90° so Lathe +X points UP).
            Mesh spareTyre = MeshKit.GetOrCreate(ctx.Archetype, "SpareTyre",
                () => BuildTyreMesh(0.32f, -0.085f, 0.085f, 16, false));
            Mesh spareRim = MeshKit.GetOrCreate(ctx.Archetype, "SpareRim",
                () => BuildRimMesh(0.18f, -0.075f, 0.09f, 14, true));

            AddMeshPart("SpareTyre", rack, spareTyre, ctx.Mats.Tyre,
                new Vector3(0f, 0.09f, -0.03f), new Vector3(0f, 0f, 90f), true);
            AddMeshPart("SpareRim", rack, spareRim, ctx.Mats.Cream,
                new Vector3(0f, 0.09f, -0.03f), new Vector3(0f, 0f, 90f), false);
        }

        // =====================================================================================
        //  3. MUSCLE COUPE — long, low (~1.55 m roof) & wide, closed doors (~1.10 m beltline),
        //     longest hood with scoop, flared rear hips over fat rear tyres, long sloping rear
        //     window, wide aggressive grille, full-width rear light bar & chrome exhaust tips
        // =====================================================================================

        static void BuildMuscleCoupe(ref BuildContext ctx)
        {
            ctx.SeatPos = new Vector3(0f, 0.72f, -0.44f);
            ctx.DriverScale = 0.74f;
            ctx.SmokeAnchor = new Vector3(0.16f, 1.16f, 1.26f);

            // Long (~3.92 m), low, chisel-shouldered lower body: full door sides (0.34 -> 1.10 m),
            // narrower nose & wider flared rear hips kicking out ahead of & over the fat rear tyres.
            Mesh bodyMesh = MeshKit.GetOrCreate(ctx.Archetype, "Body", () => MeshKit.Loft(new[]
            {
                new LoftSection(-1.86f, 0.71f, 0.82f, 0.52f, 1.14f, 0.085f),
                new LoftSection(-1.66f, 0.68f, 0.74f, 0.78f, 1.18f, 0.085f),
                new LoftSection(-1.34f, 0.65f, 0.72f, 0.92f, 1.20f, 0.085f),
                new LoftSection(-0.96f, 0.68f, 0.73f, 0.72f, 1.18f, 0.085f),
                new LoftSection(-0.70f, 0.85f, 0.87f, 0.36f, 1.14f, 0.085f),
                new LoftSection(-0.56f, 0.85f, 0.82f, 0.34f, 1.10f, 0.080f),
                new LoftSection( 0.30f, 0.83f, 0.80f, 0.34f, 1.10f, 0.080f),
                new LoftSection( 0.70f, 0.70f, 0.77f, 0.66f, 1.10f, 0.085f),
                new LoftSection( 1.00f, 0.67f, 0.71f, 0.82f, 1.08f, 0.085f),
                new LoftSection( 1.30f, 0.65f, 0.71f, 0.88f, 1.06f, 0.085f),
                new LoftSection( 1.62f, 0.72f, 0.73f, 0.64f, 1.02f, 0.085f),
                new LoftSection( 1.87f, 0.72f, 0.70f, 0.48f, 0.96f, 0.085f)
            }, 5, 0.09f, 0.10f, 2));
            AddBodyPart(ref ctx, "Body", bodyMesh, Vector3.zero, Vector3.zero, true);

            // Muscular flared wheel arches — extra wide over the fat rear tyres for unmistakable rear hips!
            AddWheelArches(ref ctx, 0.79f, 0.86f, 0.085f, 0.125f, 0.044f, 1.295f, 1.305f);
            AddDoorDetails(ref ctx, 0.825f, 0.38f, 0.96f, 0.28f, -0.58f, -0.34f);
            AddUnderbodyAndInterior(ref ctx, 1.22f, 0.32f, 3.20f, 0.42f, -0.44f, 0.86f, 0.18f, 1.06f);

            // Longest hinged hood (1.44 m) + bold forward-facing hood scoop!
            Vector3 hoodHinge = new Vector3(-0.46f, 1.09f, 0.36f);
            ctx.HoodPivot = Build.Empty("HoodPivot", ctx.Root, hoodHinge).transform;
            Mesh hoodMesh = MeshKit.GetOrCreate(ctx.Archetype, "Hood", () => MeshKit.Loft(new[]
            {
                new LoftSection(0.02f, 0.56f, 0.54f, -0.04f, 0.05f, 0.038f),
                new LoftSection(0.72f, 0.54f, 0.52f, -0.07f, 0.02f, 0.038f),
                new LoftSection(1.42f, 0.48f, 0.46f, -0.13f, -0.05f, 0.038f)
            }, 4, 0.04f, 0.05f, 1));
            var hoodGo = AddMeshPart("Hood", ctx.HoodPivot, hoodMesh, ctx.Mats.Body,
                new Vector3(0.46f, 0f, 0f), Vector3.zero, true);
            ctx.BodyRenderers.Add(hoodGo.GetComponent<MeshRenderer>());

            // Hood scoop mounted onto the hood pivot so it lifts with the hood on damage level 2.
            Mesh scoopBody = MeshKit.GetOrCreate(ctx.Archetype, "HoodScoop",
                () => MeshKit.RoundedBox(new Vector3(0.50f, 0.14f, 0.80f), 0.04f, 1));
            Mesh scoopMouth = MeshKit.GetOrCreate(ctx.Archetype, "ScoopMouth",
                () => MeshKit.Box(new Vector3(0.40f, 0.08f, 0.08f)));
            var scoopGo = AddMeshPart("HoodScoop", ctx.HoodPivot, scoopBody, ctx.Mats.Body,
                new Vector3(0.46f, 0.075f, 0.64f), new Vector3(3.5f, 0f, 0f), true);
            ctx.BodyRenderers.Add(scoopGo.GetComponent<MeshRenderer>());
            AddMeshPart("ScoopMouth", ctx.HoodPivot, scoopMouth, ctx.Mats.Dark,
                new Vector3(0.46f, 0.065f, 1.02f), new Vector3(3.5f, 0f, 0f), false);

            // Low chopped fastback greenhouse (beltline 1.10 m -> roof top 1.55 m) with broad
            // C-pillar sail panels framing a long sloping rear window!
            BuildGreenhouse(ref ctx, new GreenhouseSpec
            {
                BeltY = 1.10f,
                RearBeltY = 1.17f,
                RoofBotY = 1.48f,
                RoofTopY = 1.55f,

                ZABot = 0.34f,
                ZATop = -0.06f,
                ZBBot = -0.46f,
                ZBTop = -0.52f,
                ZCBot = -1.56f,
                ZCTop = -0.84f,

                OuterHwABot = 0.73f,
                OuterHwATop = 0.60f,
                OuterHwCBot = 0.71f,
                OuterHwCTop = 0.59f,

                AHalfX = 0.042f,
                AHalfZ = 0.054f,
                BHalfX = 0.036f,
                BHalfZ = 0.044f,
                CHalfX = 0.048f,
                CHalfZBot = 0.15f,
                CHalfZTop = 0.11f,

                WindscreenBow = 0.040f,
                RearWindowBow = 0.030f,
                SideBowV = 0.014f,
                SidePlanBow = 0.018f,

                RoofMat = ctx.Mats.Body,
                RoofIsBody = true,
                RoofOverhangFront = 0.02f,
                RoofOverhangRear = 0.02f,
                RoofCornerPts = 4
            });

            // Twin bold parallel racing stripes (flanking the hood scoop, running over roof & short rear deck).
            Mesh hoodStripeL = MeshKit.GetOrCreate(ctx.Archetype, "StripeHoodL", () => MeshKit.Stripe(new[]
            {
                new Vector2(0.04f, 0.062f),
                new Vector2(0.72f, 0.032f),
                new Vector2(1.40f, -0.038f)
            }, -0.35f, 0.072f, 0.014f));
            Mesh hoodStripeR = MeshKit.GetOrCreate(ctx.Archetype, "StripeHoodR", () => MeshKit.Stripe(new[]
            {
                new Vector2(0.04f, 0.062f),
                new Vector2(0.72f, 0.032f),
                new Vector2(1.40f, -0.038f)
            }, 0.35f, 0.072f, 0.014f));
            AddMeshPart("Stripe_HoodL", ctx.HoodPivot, hoodStripeL, ctx.Mats.Stripe, new Vector3(0.46f, 0f, 0f), Vector3.zero, false);
            AddMeshPart("Stripe_HoodR", ctx.HoodPivot, hoodStripeR, ctx.Mats.Stripe, new Vector3(0.46f, 0f, 0f), Vector3.zero, false);

            Mesh roofStripeL = MeshKit.GetOrCreate(ctx.Archetype, "StripeRoofL", () => MeshKit.Stripe(new[]
            {
                new Vector2(-0.92f, 1.542f),
                new Vector2(-0.71f, 1.562f),
                new Vector2(-0.24f, 1.562f),
                new Vector2(-0.02f, 1.540f)
            }, -0.17f, 0.078f, 0.014f));
            Mesh roofStripeR = MeshKit.GetOrCreate(ctx.Archetype, "StripeRoofR", () => MeshKit.Stripe(new[]
            {
                new Vector2(-0.92f, 1.542f),
                new Vector2(-0.71f, 1.562f),
                new Vector2(-0.24f, 1.562f),
                new Vector2(-0.02f, 1.540f)
            }, 0.17f, 0.078f, 0.014f));
            AddMeshPart("Stripe_RoofL", ctx.Root, roofStripeL, ctx.Mats.Stripe, Vector3.zero, Vector3.zero, false);
            AddMeshPart("Stripe_RoofR", ctx.Root, roofStripeR, ctx.Mats.Stripe, Vector3.zero, Vector3.zero, false);

            Mesh deckStripeL = MeshKit.GetOrCreate(ctx.Archetype, "StripeDeckL", () => MeshKit.Stripe(new[]
            {
                new Vector2(-1.84f, 1.154f),
                new Vector2(-1.74f, 1.174f),
                new Vector2(-1.66f, 1.190f)
            }, -0.17f, 0.078f, 0.014f));
            Mesh deckStripeR = MeshKit.GetOrCreate(ctx.Archetype, "StripeDeckR", () => MeshKit.Stripe(new[]
            {
                new Vector2(-1.84f, 1.154f),
                new Vector2(-1.74f, 1.174f),
                new Vector2(-1.66f, 1.190f)
            }, 0.17f, 0.078f, 0.014f));
            AddMeshPart("Stripe_DeckL", ctx.Root, deckStripeL, ctx.Mats.Stripe, Vector3.zero, Vector3.zero, false);
            AddMeshPart("Stripe_DeckR", ctx.Root, deckStripeR, ctx.Mats.Stripe, Vector3.zero, Vector3.zero, false);

            // Bold wide muscle ducktail spoiler.
            var spoilerPivot = Build.Empty("Spoiler", ctx.Root, new Vector3(0f, 1.19f, -1.86f)).transform;
            Mesh duckMesh = MeshKit.GetOrCreate(ctx.Archetype, "Ducktail",
                () => MeshKit.RoundedBox(new Vector3(1.52f, 0.18f, 0.30f), 0.048f, 1));
            var duckGo = AddMeshPart("Ducktail", spoilerPivot, duckMesh, ctx.Mats.Body,
                Vector3.zero, new Vector3(-26f, 0f, 0f), true);
            ctx.BodyRenderers.Add(duckGo.GetComponent<MeshRenderer>());
            ctx.Spoiler = spoilerPivot;

            // Aggressive low chrome chin bumper & rear chrome bumper.
            Mesh frontBumperMesh = MeshKit.GetOrCreate(ctx.Archetype, "BumperF",
                () => MeshKit.RoundedBox(new Vector3(1.54f, 0.17f, 0.20f), 0.048f, 1));
            var frontBumper = Build.Empty("Bumper_F", ctx.Root, new Vector3(0f, 0.54f, 1.94f)).transform;
            AddMeshPart("Chin", frontBumper, frontBumperMesh, ctx.Mats.Chrome, Vector3.zero, Vector3.zero, true);
            ctx.FrontBumper = frontBumper;

            Mesh rearBumperMesh = MeshKit.GetOrCreate(ctx.Archetype, "BumperR",
                () => MeshKit.RoundedBox(new Vector3(1.58f, 0.15f, 0.18f), 0.045f, 1));
            AddMeshPart("Bumper_R", ctx.Root, rearBumperMesh, ctx.Mats.Chrome, new Vector3(0f, 0.56f, -1.95f), Vector3.zero, true);

            // Wide aggressive front muscle grille with chrome surround & horizontal slats.
            Mesh grilleSurround = MeshKit.GetOrCreate(ctx.Archetype, "GrilleSurround",
                () => MeshKit.RoundedBox(new Vector3(1.44f, 0.28f, 0.10f), 0.048f, 1));
            Mesh grilleCore = MeshKit.GetOrCreate(ctx.Archetype, "GrilleCore",
                () => MeshKit.Box(new Vector3(1.34f, 0.20f, 0.08f)));
            Mesh grilleSlat = MeshKit.GetOrCreate(ctx.Archetype, "GrilleSlat",
                () => MeshKit.Box(new Vector3(1.32f, 0.028f, 0.05f)));
            AddMeshPart("GrilleSurround", ctx.Root, grilleSurround, ctx.Mats.Chrome, new Vector3(0f, 0.80f, 1.92f), Vector3.zero, false);
            AddMeshPart("GrilleCore", ctx.Root, grilleCore, ctx.Mats.Dark, new Vector3(0f, 0.80f, 1.95f), Vector3.zero, false);
            AddMeshPart("GrilleSlat_Top", ctx.Root, grilleSlat, ctx.Mats.Chrome, new Vector3(0f, 0.84f, 1.98f), Vector3.zero, false);
            AddMeshPart("GrilleSlat_Bot", ctx.Root, grilleSlat, ctx.Mats.Chrome, new Vector3(0f, 0.76f, 1.98f), Vector3.zero, false);

            // Headlights tucked fiercely into the wide front grille corners.
            ctx.BrokenHeadlight = AddRoundHeadlights(ref ctx, 0.54f, 0.80f, 1.94f, 0.145f, 0.115f);

            // Clean aggressive rear: full-width glowing taillight bar inside a dark fascia,
            // recessed dark plate panel below, and chunky dual chrome rear exhaust tips.
            Mesh tailPanel = MeshKit.GetOrCreate(ctx.Archetype, "TailPanel",
                () => MeshKit.RoundedBox(new Vector3(1.50f, 0.21f, 0.09f), 0.038f, 1));
            AddMeshPart("TailPanel", ctx.Root, tailPanel, ctx.Mats.Dark, new Vector3(0f, 0.98f, -1.92f), Vector3.zero, false);

            Mesh tailBar = MeshKit.GetOrCreate(ctx.Archetype, "TailLightBar",
                () => MeshKit.RoundedBox(new Vector3(1.36f, 0.11f, 0.065f), 0.032f, 1));
            var barMr = AddMeshPart("Taillight_Bar", ctx.Root, tailBar, ctx.Mats.Taillight,
                new Vector3(0f, 0.98f, -1.96f), Vector3.zero, false).GetComponent<MeshRenderer>();
            ctx.TailLights.Add(barMr);

            AddRearPlatePanel(ref ctx, 0.50f, 0.18f, 0.75f, -1.93f);
            AddRearExhausts(ref ctx, 0.48f, 0.43f, -1.95f, 0.082f, true);

            // Low body-coloured side mirrors.
            AddSideMirrors(ref ctx, 0.79f, 1.13f, 0.16f, ctx.Mats.Body, true);
        }

        // =====================================================================================
        //  4. RALLY BUGGY — open cage buggy: raised body, visible coil springs, knobbly tyres,
        //     4-lamp roof light bar, exposed roll cage, metallic skid plate
        // =====================================================================================

        static void BuildRallyBuggy(ref BuildContext ctx)
        {
            ctx.SeatPos = new Vector3(0f, 1.18f, -0.32f);
            ctx.DriverScale = 0.92f;
            ctx.SmokeAnchor = new Vector3(0.12f, 1.44f, 1.18f);

            // Raised off-road tub: narrow tapered nose so front wheels + long coil springs stand exposed.
            Mesh bodyMesh = MeshKit.GetOrCreate(ctx.Archetype, "Body", () => MeshKit.Loft(new[]
            {
                new LoftSection(-1.74f, 0.56f, 0.52f, 0.86f, 1.38f, 0.16f),
                new LoftSection(-1.34f, 0.58f, 0.64f, 0.98f, 1.44f, 0.16f),
                new LoftSection(-0.94f, 0.72f, 0.72f, 0.78f, 1.42f, 0.18f),
                new LoftSection(-0.56f, 0.76f, 0.74f, 0.68f, 1.40f, 0.18f),
                new LoftSection( 0.24f, 0.76f, 0.72f, 0.68f, 1.38f, 0.18f),
                new LoftSection( 0.62f, 0.68f, 0.64f, 0.74f, 1.36f, 0.18f),
                new LoftSection( 0.98f, 0.56f, 0.54f, 0.86f, 1.32f, 0.15f),
                new LoftSection( 1.30f, 0.52f, 0.50f, 0.92f, 1.26f, 0.14f),
                new LoftSection( 1.66f, 0.48f, 0.44f, 0.82f, 1.16f, 0.14f)
            }, 5, 0.10f, 0.12f, 2));
            AddBodyPart(ref ctx, "Body", bodyMesh, Vector3.zero, Vector3.zero, true);

            // Dark raised chassis belly + open cockpit seatback/dash.
            AddUnderbodyAndInterior(ref ctx, 0.96f, 0.24f, 2.75f, 0.68f, -0.32f, 1.34f, 0.32f, 1.46f);

            // Hinged buggy hood panel (lifts on damage level 2).
            Vector3 hoodHinge = new Vector3(-0.34f, 1.34f, 0.58f);
            ctx.HoodPivot = Build.Empty("HoodPivot", ctx.Root, hoodHinge).transform;
            Mesh hoodMesh = MeshKit.GetOrCreate(ctx.Archetype, "Hood", () => MeshKit.Loft(new[]
            {
                new LoftSection(0.02f, 0.42f, 0.40f, -0.04f, 0.06f, 0.04f),
                new LoftSection(0.50f, 0.38f, 0.36f, -0.08f, 0.01f, 0.04f),
                new LoftSection(0.96f, 0.34f, 0.30f, -0.15f, -0.08f, 0.04f)
            }, 4, 0.04f, 0.05f, 1));
            var hoodGo = AddMeshPart("Hood", ctx.HoodPivot, hoodMesh, ctx.Mats.Body,
                new Vector3(0.34f, 0f, 0f), Vector3.zero, true);
            ctx.BodyRenderers.Add(hoodGo.GetComponent<MeshRenderer>());

            // Compact angled off-road windscreen (sides & rear open so cage + driver pop).
            Mesh screenMesh = MeshKit.GetOrCreate(ctx.Archetype, "Windscreen",
                () => MeshKit.RoundedBox(new Vector3(1.06f, 0.54f, 0.07f), 0.025f, 1));
            AddMeshPart("Windscreen", ctx.Root, screenMesh, ctx.Mats.Glass,
                new Vector3(0f, 1.66f, 0.42f), new Vector3(-28f, 0f, 0f), false);

            // Exposed tubular roll-cage hoop + front A-pillar rails + rear diagonal braces.
            BuildRollCageAndLightBar(ref ctx);

            // Visible long helical coil springs + shock dampers on all 4 wheels.
            BuildBuggySuspension(ref ctx);

            // Front angled metallic bash skid plate + tubular bull-bar bumper (CarDamage.FrontBumper).
            Mesh skidPlate = MeshKit.GetOrCreate(ctx.Archetype, "SkidPlate",
                () => MeshKit.RoundedBox(new Vector3(0.92f, 0.10f, 0.58f), 0.035f, 1));
            AddMeshPart("SkidPlate", ctx.Root, skidPlate, ctx.Mats.Chrome,
                new Vector3(0f, 0.72f, 1.72f), new Vector3(-34f, 0f, 0f), true);

            Mesh bullBar = MeshKit.GetOrCreate(ctx.Archetype, "BullBar", () => MeshKit.Tube(new[]
            {
                new Vector3(-0.56f, -0.10f, -0.08f),
                new Vector3(-0.52f,  0.10f,  0.04f),
                new Vector3( 0.52f,  0.10f,  0.04f),
                new Vector3( 0.56f, -0.10f, -0.08f)
            }, 0.052f, 8, true));
            var frontBumper = Build.Empty("Bumper_F", ctx.Root, new Vector3(0f, 0.96f, 1.82f)).transform;
            AddMeshPart("BullBar", frontBumper, bullBar, ctx.Mats.Dark, Vector3.zero, Vector3.zero, true);
            ctx.FrontBumper = frontBumper;

            // Rear tubular bash bar.
            Mesh rearBar = MeshKit.GetOrCreate(ctx.Archetype, "RearBar",
                () => MeshKit.RoundedBox(new Vector3(1.16f, 0.14f, 0.16f), 0.055f, 1));
            AddMeshPart("Bumper_R", ctx.Root, rearBar, ctx.Mats.Dark, new Vector3(0f, 0.90f, -1.84f), Vector3.zero, true);

            // Rugged trail headlights, round taillights, recessed plate & dual rear exhausts.
            ctx.BrokenHeadlight = AddRoundHeadlights(ref ctx, 0.42f, 1.12f, 1.72f, 0.16f, 0.125f);
            AddRoundTaillights(ref ctx, 0.44f, 1.16f, -1.82f, 0.14f);
            AddRearPlatePanel(ref ctx, 0.40f, 0.18f, 1.12f, -1.82f);

            AddRearExhausts(ref ctx, 0.28f, 0.80f, -1.84f, 0.075f, true);
            ctx.Antenna = BuildAntenna(ctx.Root, new Vector3(-0.52f, 1.40f, -1.52f), 0.62f, ctx.Mats.Dark, ctx.Mats.GoldGlow);
        }

        static void BuildRollCageAndLightBar(ref BuildContext ctx)
        {
            // Main exposed roll-cage hoop arching high behind the driver's helmet.
            Mesh mainHoop = MeshKit.GetOrCreate(ctx.Archetype, "RollHoop", () => MeshKit.Tube(new[]
            {
                new Vector3(-0.62f, 1.36f, -0.68f),
                new Vector3(-0.58f, 2.02f, -0.66f),
                new Vector3(-0.42f, 2.24f, -0.60f),
                new Vector3( 0.42f, 2.24f, -0.60f),
                new Vector3( 0.58f, 2.02f, -0.66f),
                new Vector3( 0.62f, 1.36f, -0.68f)
            }, 0.048f, 8, true));
            AddMeshPart("RollHoop", ctx.Root, mainHoop, ctx.Mats.Dark, Vector3.zero, Vector3.zero, true);

            // Left and right roof rails from windscreen top back to the main hoop and down to rear deck.
            Mesh railL = MeshKit.GetOrCreate(ctx.Archetype, "CageRailL", () => MeshKit.Tube(new[]
            {
                new Vector3(-0.56f, 1.36f,  0.50f),
                new Vector3(-0.50f, 1.94f,  0.22f),
                new Vector3(-0.46f, 2.22f,  0.04f),
                new Vector3(-0.46f, 2.24f, -0.60f),
                new Vector3(-0.48f, 1.84f, -1.16f),
                new Vector3(-0.50f, 1.38f, -1.56f)
            }, 0.042f, 8, true));
            Mesh railR = MeshKit.GetOrCreate(ctx.Archetype, "CageRailR", () => MeshKit.Tube(new[]
            {
                new Vector3( 0.56f, 1.36f,  0.50f),
                new Vector3( 0.50f, 1.94f,  0.22f),
                new Vector3( 0.46f, 2.22f,  0.04f),
                new Vector3( 0.46f, 2.24f, -0.60f),
                new Vector3( 0.48f, 1.84f, -1.16f),
                new Vector3( 0.50f, 1.38f, -1.56f)
            }, 0.042f, 8, true));
            AddMeshPart("CageRail_L", ctx.Root, railL, ctx.Mats.Dark, Vector3.zero, Vector3.zero, true);
            AddMeshPart("CageRail_R", ctx.Root, railR, ctx.Mats.Dark, Vector3.zero, Vector3.zero, true);

            // Front crossbar + glowing 4-lamp roof light bar.
            Mesh lightBarMount = MeshKit.GetOrCreate(ctx.Archetype, "LightBarMount",
                () => MeshKit.Box(new Vector3(1.00f, 0.07f, 0.09f)));
            AddMeshPart("LightBarMount", ctx.Root, lightBarMount, ctx.Mats.Dark,
                new Vector3(0f, 2.22f, 0.05f), Vector3.zero, false);

            Mesh podShell = MeshKit.GetOrCreate(ctx.Archetype, "LightPodShell",
                () => BuildLampHousingMesh(0.095f, 0.11f, 10));
            Mesh podLens = MeshKit.GetOrCreate(ctx.Archetype, "LightPodLens",
                () => BuildLampDomeMesh(0.078f, 0.045f, 10));

            Material spotGlow = MatFactory.Glow(Palette.Headlight, 3.4f);
            float[] podX = { -0.34f, -0.115f, 0.115f, 0.34f };
            for (int i = 0; i < podX.Length; i++)
            {
                Vector3 pos = new Vector3(podX[i], 2.31f, 0.08f);
                AddMeshPart("RoofLampShell_" + i, ctx.Root, podShell, ctx.Mats.Dark, pos, new Vector3(0f, -90f, 0f), false);
                AddMeshPart("RoofLampLens_" + i, ctx.Root, podLens, spotGlow, pos + new Vector3(0f, 0f, 0.05f), new Vector3(0f, -90f, 0f), false);
            }
        }

        static void BuildBuggySuspension(ref BuildContext ctx)
        {
            Mesh coilMesh = MeshKit.GetOrCreate(ctx.Archetype, "CoilSpring", () => BuildHelixMesh(0.060f, 0.54f, 4.0f, 24, 0.020f, 4));
            Mesh damperMesh = MeshKit.GetOrCreate(ctx.Archetype, "DamperRod", () => MeshKit.Tube(new[]
            {
                new Vector3(0f, 0f, 0f),
                new Vector3(0f, 0.62f, 0f)
            }, 0.026f, 6, true));
            Mesh armMesh = MeshKit.GetOrCreate(ctx.Archetype, "WishboneArm",
                () => MeshKit.Box(new Vector3(0.42f, 0.055f, 0.14f)));

            Vector3[] topMounts =
            {
                new Vector3(-0.44f, 1.28f,  1.30f),
                new Vector3( 0.44f, 1.28f,  1.30f),
                new Vector3(-0.50f, 1.30f, -1.34f),
                new Vector3( 0.50f, 1.30f, -1.34f)
            };
            Vector3[] hubTargets =
            {
                new Vector3(-0.62f, 0.68f,  1.30f),
                new Vector3( 0.62f, 0.68f,  1.30f),
                new Vector3(-0.65f, 0.68f, -1.34f),
                new Vector3( 0.65f, 0.68f, -1.34f)
            };
            string[] names = { "FL", "FR", "RL", "RR" };

            for (int i = 0; i < 4; i++)
            {
                Vector3 bot = hubTargets[i];
                Vector3 top = topMounts[i];
                Vector3 upDir = (top - bot).normalized;
                Quaternion rot = Quaternion.FromToRotation(Vector3.up, upDir);

                var strut = Build.Empty("Suspension_" + names[i], ctx.Root, bot).transform;
                strut.localRotation = rot;
                AddMeshPart("Damper", strut, damperMesh, ctx.Mats.Chrome, Vector3.zero, Vector3.zero, false);
                AddMeshPart("Coil", strut, coilMesh, ctx.Mats.Spring, new Vector3(0f, 0.04f, 0f), Vector3.zero, false);

                float side = bot.x < 0f ? -1f : 1f;
                AddMeshPart("Arm_" + names[i], ctx.Root, armMesh, ctx.Mats.Dark,
                    new Vector3(side * 0.58f, 0.66f, bot.z), Vector3.zero, false);
            }
        }

        // =====================================================================================
        //  GREENHOUSE — body-coloured A/B/C pillars, solid roof cap & inset curved glass panels
        // =====================================================================================

        static void BuildGreenhouse(ref BuildContext ctx, GreenhouseSpec s)
        {
            const float glassInset = 0.025f;

            // Interpolate B-pillar outer half-width onto the exact same bowed side plane as the side glass.
            float uBBot = Mathf.InverseLerp(s.ZCBot, s.ZABot, s.ZBBot);
            float uBTop = Mathf.InverseLerp(s.ZCTop, s.ZATop, s.ZBTop);
            float outerHwBBot = Mathf.Lerp(s.OuterHwCBot, s.OuterHwABot, uBBot) + Mathf.Sin(uBBot * Mathf.PI) * s.SidePlanBow;
            float outerHwBTop = Mathf.Lerp(s.OuterHwCTop, s.OuterHwATop, uBTop) + Mathf.Sin(uBTop * Mathf.PI) * s.SidePlanBow;

            float pillarTopY = s.RoofBotY + 0.025f;
            float aBotY = s.BeltY - 0.06f;
            float bBotY = s.BeltY - 0.06f;
            float cBotY = s.RearBeltY - 0.06f;

            // --- A, B and C pillars (body-coloured, rising from beltline into the roof with zero gap) ---
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";

                float axBot = side * (s.OuterHwABot - s.AHalfX);
                float axTop = side * (s.OuterHwATop - s.AHalfX);
                float axMid = (axBot + axTop) * 0.5f + side * s.SideBowV;
                float ayMid = (s.BeltY + s.RoofBotY) * 0.5f;
                float azMid = (s.ZABot + s.ZATop) * 0.5f;
                Mesh aMesh = MeshKit.GetOrCreate(ctx.Archetype, "PillarA_" + tag, () => MeshKit.Pillar(new[]
                {
                    new PillarSection(new Vector3(axBot, aBotY,      s.ZABot), s.AHalfX, s.AHalfZ, s.AHalfX * 0.72f),
                    new PillarSection(new Vector3(axMid, ayMid,      azMid  ), s.AHalfX * 0.96f, s.AHalfZ * 0.96f, s.AHalfX * 0.70f),
                    new PillarSection(new Vector3(axTop, pillarTopY, s.ZATop), s.AHalfX * 0.95f, s.AHalfZ * 0.96f, s.AHalfX * 0.70f)
                }, 3));
                AddBodyPart(ref ctx, "PillarA_" + tag, aMesh, Vector3.zero, Vector3.zero, true);

                float bxBot = side * (outerHwBBot - s.BHalfX);
                float bxTop = side * (outerHwBTop - s.BHalfX);
                float bxMid = (bxBot + bxTop) * 0.5f + side * s.SideBowV;
                float byMid = (s.BeltY + s.RoofBotY) * 0.5f;
                float bzMid = (s.ZBBot + s.ZBTop) * 0.5f;
                Mesh bMesh = MeshKit.GetOrCreate(ctx.Archetype, "PillarB_" + tag, () => MeshKit.Pillar(new[]
                {
                    new PillarSection(new Vector3(bxBot, bBotY,      s.ZBBot), s.BHalfX, s.BHalfZ, s.BHalfX * 0.72f),
                    new PillarSection(new Vector3(bxMid, byMid,      bzMid  ), s.BHalfX * 0.96f, s.BHalfZ * 0.96f, s.BHalfX * 0.70f),
                    new PillarSection(new Vector3(bxTop, pillarTopY, s.ZBTop), s.BHalfX * 0.95f, s.BHalfZ * 0.96f, s.BHalfX * 0.70f)
                }, 3));
                AddBodyPart(ref ctx, "PillarB_" + tag, bMesh, Vector3.zero, Vector3.zero, true);

                float cxBot = side * (s.OuterHwCBot - s.CHalfX);
                float cxTop = side * (s.OuterHwCTop - s.CHalfX);
                float cxMid = (cxBot + cxTop) * 0.5f + side * s.SideBowV;
                float cyMid = (s.RearBeltY + s.RoofBotY) * 0.5f;
                float czMid = (s.ZCBot + s.ZCTop) * 0.5f;
                float cHalfZMid = (s.CHalfZBot + s.CHalfZTop) * 0.5f;
                Mesh cMesh = MeshKit.GetOrCreate(ctx.Archetype, "PillarC_" + tag, () => MeshKit.Pillar(new[]
                {
                    new PillarSection(new Vector3(cxBot, cBotY,      s.ZCBot), s.CHalfX, s.CHalfZBot, s.CHalfX * 0.72f),
                    new PillarSection(new Vector3(cxMid, cyMid,      czMid  ), s.CHalfX * 0.98f, cHalfZMid, s.CHalfX * 0.70f),
                    new PillarSection(new Vector3(cxTop, pillarTopY, s.ZCTop), s.CHalfX * 0.96f, s.CHalfZTop, s.CHalfX * 0.70f)
                }, 3));
                AddBodyPart(ref ctx, "PillarC_" + tag, cMesh, Vector3.zero, Vector3.zero, true);
            }

            // --- Solid roof sitting directly atop all six pillars with no gap ---
            float zR0 = s.ZCTop - s.CHalfZTop - s.RoofOverhangRear;
            float zR3 = s.ZATop + s.AHalfZ + s.RoofOverhangFront;
            float zR1 = Mathf.Lerp(zR0, zR3, 0.26f);
            float zR2 = Mathf.Lerp(zR0, zR3, 0.74f);
            float midRoofHwBot = Mathf.Max(s.OuterHwATop, s.OuterHwCTop) + s.SidePlanBow + 0.014f;
            float roofCornerR = Mathf.Min(0.034f, (s.RoofTopY - s.RoofBotY) * 0.40f);

            Mesh roofMesh = MeshKit.GetOrCreate(ctx.Archetype, "RoofCap", () => MeshKit.Loft(new[]
            {
                new LoftSection(zR0, s.OuterHwCTop + 0.010f, s.OuterHwCTop - 0.045f, s.RoofBotY - 0.012f, s.RoofTopY - 0.022f, roofCornerR),
                new LoftSection(zR1, midRoofHwBot,           midRoofHwBot - 0.055f,  s.RoofBotY,          s.RoofTopY,          roofCornerR),
                new LoftSection(zR2, midRoofHwBot,           midRoofHwBot - 0.055f,  s.RoofBotY,          s.RoofTopY,          roofCornerR),
                new LoftSection(zR3, s.OuterHwATop + 0.010f, s.OuterHwATop - 0.045f, s.RoofBotY - 0.012f, s.RoofTopY - 0.022f, roofCornerR)
            }, s.RoofCornerPts, 0.045f, 0.045f, 1));

            var roofGo = AddMeshPart(s.RoofIsBody ? "RoofCap" : "CreamRoof", ctx.Root, roofMesh, s.RoofMat,
                Vector3.zero, Vector3.zero, true);
            if (s.RoofIsBody)
                ctx.BodyRenderers.Add(roofGo.GetComponent<MeshRenderer>());

            // --- Inset curved glass panels (windscreen, rear window, left & right side windows) ---
            float glassTopY = s.RoofBotY + 0.022f;

            // Windscreen (inset ~2.5 cm behind A-pillar leading edge, buried inside A-pillar centres).
            float zWindBot = s.ZABot + s.AHalfZ - 0.025f;
            float zWindTop = s.ZATop + s.AHalfZ - 0.025f;
            float xWindBot = s.OuterHwABot - s.AHalfX;
            float xWindTop = s.OuterHwATop - s.AHalfX;
            Mesh windscreenMesh = MeshKit.GetOrCreate(ctx.Archetype, "Windscreen", () => MeshKit.CurvedPanel(
                new Vector3(-xWindBot, s.BeltY - 0.02f, zWindBot),
                new Vector3( xWindBot, s.BeltY - 0.02f, zWindBot),
                new Vector3( xWindTop, glassTopY,       zWindTop),
                new Vector3(-xWindTop, glassTopY,       zWindTop),
                Vector3.forward, s.WindscreenBow, 0f, 4, 2));
            AddMeshPart("Windscreen", ctx.Root, windscreenMesh, ctx.Mats.Glass, Vector3.zero, Vector3.zero, false);

            // Rear window (inset ~3 cm ahead of C-pillar trailing edge, clearly visible from chase camera).
            float zRearBot = s.ZCBot - s.CHalfZBot + 0.030f;
            float zRearTop = s.ZCTop - s.CHalfZTop + 0.030f;
            float xRearBot = s.OuterHwCBot - s.CHalfX;
            float xRearTop = s.OuterHwCTop - s.CHalfX;
            Mesh rearGlassMesh = MeshKit.GetOrCreate(ctx.Archetype, "RearWindow", () => MeshKit.CurvedPanel(
                new Vector3( xRearBot, s.RearBeltY - 0.02f, zRearBot),
                new Vector3(-xRearBot, s.RearBeltY - 0.02f, zRearBot),
                new Vector3(-xRearTop, glassTopY,           zRearTop),
                new Vector3( xRearTop, glassTopY,           zRearTop),
                Vector3.back, s.RearWindowBow, 0f, 4, 2));
            AddMeshPart("RearWindow", ctx.Root, rearGlassMesh, ctx.Mats.Glass, Vector3.zero, Vector3.zero, false);

            // Right & left side windows (omitted on the player's closed-cabin car so the rider reads clearly).
            if (!ctx.OpenSideWindows)
            {
                float xSideABot = s.OuterHwABot - glassInset;
                float xSideATop = s.OuterHwATop - glassInset;
                float xSideCBot = s.OuterHwCBot - glassInset;
                float xSideCTop = s.OuterHwCTop - glassInset;

                Mesh sideGlassR = MeshKit.GetOrCreate(ctx.Archetype, "SideWindow_R", () => MeshKit.CurvedPanel(
                    new Vector3(xSideABot, s.BeltY - 0.02f,     s.ZABot),
                    new Vector3(xSideCBot, s.RearBeltY - 0.02f, s.ZCBot),
                    new Vector3(xSideCTop, glassTopY,           s.ZCTop),
                    new Vector3(xSideATop, glassTopY,           s.ZATop),
                    Vector3.right, s.SidePlanBow, s.SideBowV, 4, 2));
                AddMeshPart("SideWindow_R", ctx.Root, sideGlassR, ctx.Mats.Glass, Vector3.zero, Vector3.zero, false);

                Mesh sideGlassL = MeshKit.GetOrCreate(ctx.Archetype, "SideWindow_L", () => MeshKit.CurvedPanel(
                    new Vector3(-xSideCBot, s.RearBeltY - 0.02f, s.ZCBot),
                    new Vector3(-xSideABot, s.BeltY - 0.02f,     s.ZABot),
                    new Vector3(-xSideATop, glassTopY,           s.ZATop),
                    new Vector3(-xSideCTop, glassTopY,           s.ZCTop),
                    Vector3.left, s.SidePlanBow, s.SideBowV, 4, 2));
                AddMeshPart("SideWindow_L", ctx.Root, sideGlassL, ctx.Mats.Glass, Vector3.zero, Vector3.zero, false);
            }

            // Dark interior cabin shelf covering the body top inside the greenhouse so looking through
            // tinted windows shows a recessed dark cabin rather than bright exterior paint.
            float floorW = (Mathf.Min(s.OuterHwABot, s.OuterHwCBot) - 0.09f) * 2f;
            float floorZMin = zRearBot + 0.08f;
            float floorZMax = zWindBot - 0.08f;
            float floorL = Mathf.Max(0.4f, floorZMax - floorZMin);
            float floorY = Mathf.Min(s.BeltY, s.RearBeltY) - 0.008f;
            Mesh cabinFloor = MeshKit.GetOrCreate(ctx.Archetype, "CabinFloor",
                () => MeshKit.Box(new Vector3(floorW, 0.04f, floorL)));
            AddMeshPart("CabinFloor", ctx.Root, cabinFloor, ctx.Mats.Dark,
                new Vector3(0f, floorY, (floorZMin + floorZMax) * 0.5f), Vector3.zero, false);
        }

        // =====================================================================================
        //  WHEELS — Lathe tyres, rims, hubcaps & spokes mounted to match CarVisual.UpdateWheels
        // =====================================================================================

        static void BuildWheels(ref BuildContext ctx, out Transform[] allWheels, out Transform[] frontWheels)
        {
            bool isBuggy = ctx.Archetype == CarArchetype.RallyBuggy;
            bool isMuscle = ctx.Archetype == CarArchetype.MuscleCoupe;
            bool isHatch = ctx.Archetype == CarArchetype.CityHatch;

            float radius = isBuggy ? BuggyWheelRadius : StandardWheelRadius;
            float fHalfW = isBuggy ? 0.175f : (isMuscle ? 0.155f : 0.16f);
            float rInner = isMuscle ? -0.18f : (isBuggy ? -0.18f : -0.16f);
            float rOuter = isMuscle ? 0.20f : (isBuggy ? 0.18f : 0.16f);

            Mesh frontTyre = MeshKit.GetOrCreate(ctx.Archetype, "TyreFront",
                () => BuildTyreMesh(radius, -fHalfW, fHalfW, isBuggy ? 24 : 18, isBuggy));
            Mesh rearTyre = MeshKit.GetOrCreate(ctx.Archetype, "TyreRear",
                () => BuildTyreMesh(radius, rInner, rOuter, isBuggy ? 24 : 18, isBuggy));

            float rimR = radius * (isBuggy ? 0.54f : 0.58f);
            Mesh frontRim = MeshKit.GetOrCreate(ctx.Archetype, "RimFront",
                () => BuildRimMesh(rimR, -fHalfW * 0.88f, fHalfW + 0.012f, 16, isHatch));
            Mesh rearRim = MeshKit.GetOrCreate(ctx.Archetype, "RimRear",
                () => BuildRimMesh(rimR, rInner * 0.88f, rOuter + 0.012f, 16, isHatch));

            Mesh spokeMesh = MeshKit.GetOrCreateShared("WheelSpoke",
                () => MeshKit.Box(new Vector3(0.036f, 0.095f, 0.52f)));

            Transform fl = CreateWheel(ctx.Root, "Wheel_FL", new Vector3(-0.88f, radius,  1.30f), true,
                frontTyre, frontRim, spokeMesh, fHalfW, ctx.Mats.Tyre, ctx.Mats.Rim, ctx.Mats.Chrome, !isHatch);
            Transform fr = CreateWheel(ctx.Root, "Wheel_FR", new Vector3( 0.88f, radius,  1.30f), false,
                frontTyre, frontRim, spokeMesh, fHalfW, ctx.Mats.Tyre, ctx.Mats.Rim, ctx.Mats.Chrome, !isHatch);
            Transform rl = CreateWheel(ctx.Root, "Wheel_RL", new Vector3(-0.92f, radius, -1.34f), true,
                rearTyre, rearRim, spokeMesh, rOuter, ctx.Mats.Tyre, ctx.Mats.Rim, ctx.Mats.Chrome, !isHatch);
            Transform rr = CreateWheel(ctx.Root, "Wheel_RR", new Vector3( 0.92f, radius, -1.34f), false,
                rearTyre, rearRim, spokeMesh, rOuter, ctx.Mats.Tyre, ctx.Mats.Rim, ctx.Mats.Chrome, !isHatch);

            allWheels = new[] { fl, fr, rl, rr };
            frontWheels = new[] { fl, fr };
        }

        static Transform CreateWheel(Transform parent, string name, Vector3 pos, bool isLeft,
                                     Mesh tyreMesh, Mesh rimMesh, Mesh spokeMesh, float outerX,
                                     Material tyreMat, Material rimMat, Material chromeMat, bool addSpoke)
        {
            // CarVisual.UpdateWheels sets localRotation = Euler(0, yaw, 90) * Euler(0, spin, 0).
            // Inside this pivot, local +Y is the wheel axle, so rotating our X-axis Lathe child
            // by +90° (left) or -90° (right) aligns Lathe +X outward and spins cleanly in-plane.
            var pivot = Build.Empty(name, parent, pos).transform;
            pivot.localRotation = Quaternion.Euler(0f, 0f, 90f);

            var visual = Build.Empty("Mesh", pivot).transform;
            visual.localRotation = Quaternion.Euler(0f, 0f, isLeft ? 90f : -90f);

            AddMeshPart("Tyre", visual, tyreMesh, tyreMat, Vector3.zero, Vector3.zero, true);
            AddMeshPart("Rim", visual, rimMesh, rimMat, Vector3.zero, Vector3.zero, false);

            if (addSpoke)
            {
                AddMeshPart("SpokeA", visual, spokeMesh, chromeMat,
                    new Vector3(outerX - 0.01f, 0f, 0f), Vector3.zero, false);
            }

            return pivot;
        }

        // =====================================================================================
        //  SHARED SUB-BUILDERS (wheel arches, door details, lamps, plates, mirrors, exhausts)
        // =====================================================================================

        static void AddBodyPart(ref BuildContext ctx, string name, Mesh mesh, Vector3 pos, Vector3 euler, bool castShadow)
        {
            var go = AddMeshPart(name, ctx.Root, mesh, ctx.Mats.Body, pos, euler, castShadow);
            ctx.BodyRenderers.Add(go.GetComponent<MeshRenderer>());
        }

        static GameObject AddMeshPart(string name, Transform parent, Mesh mesh, Material mat,
                                      Vector3 localPos, Vector3 euler, bool castShadow)
        {
            var go = Build.MeshObject(name, parent, mesh, mat, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(euler);
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
                mr.shadowCastingMode = castShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        static void AddWheelArches(ref BuildContext ctx, float frontX, float rearX,
                                   float frontWidthR, float rearWidthR, float thickR,
                                   float frontPeakY, float rearPeakY)
        {
            Mesh frontArch = MeshKit.GetOrCreate(ctx.Archetype, "ArchF",
                () => BuildArchMesh(frontPeakY, 0.62f, frontWidthR, thickR));
            Mesh rearArch = MeshKit.GetOrCreate(ctx.Archetype, "ArchR",
                () => BuildArchMesh(rearPeakY, 0.64f, rearWidthR, thickR));

            AddBodyPart(ref ctx, "Arch_FL", frontArch, new Vector3(-frontX, 0f,  1.30f), Vector3.zero, false);
            AddBodyPart(ref ctx, "Arch_FR", frontArch, new Vector3( frontX, 0f,  1.30f), Vector3.zero, false);
            AddBodyPart(ref ctx, "Arch_RL", rearArch,  new Vector3(-rearX,  0f, -1.34f), Vector3.zero, false);
            AddBodyPart(ref ctx, "Arch_RR", rearArch,  new Vector3( rearX,  0f, -1.34f), Vector3.zero, false);
        }

        static void AddDoorDetails(ref BuildContext ctx, float doorX, float sillY, float handleY,
                                   float sillFrontZ, float sillRearZ, float handleZ)
        {
            Mesh handle = MeshKit.GetOrCreateShared("DoorHandle",
                () => MeshKit.Box(new Vector3(0.045f, 0.036f, 0.16f)));
            AddMeshPart("DoorHandle_L", ctx.Root, handle, ctx.Mats.Chrome,
                new Vector3(-doorX, handleY, handleZ), Vector3.zero, false);
            AddMeshPart("DoorHandle_R", ctx.Root, handle, ctx.Mats.Chrome,
                new Vector3( doorX, handleY, handleZ), Vector3.zero, false);

            float sillLen = Mathf.Max(0.4f, sillFrontZ - sillRearZ);
            Mesh sill = MeshKit.GetOrCreate(ctx.Archetype, "RockerSill",
                () => MeshKit.Box(new Vector3(0.05f, 0.075f, sillLen)));
            float sillZ = (sillFrontZ + sillRearZ) * 0.5f;
            AddMeshPart("RockerSill_L", ctx.Root, sill, ctx.Mats.Dark,
                new Vector3(-(doorX + 0.015f), sillY, sillZ), Vector3.zero, false);
            AddMeshPart("RockerSill_R", ctx.Root, sill, ctx.Mats.Dark,
                new Vector3( (doorX + 0.015f), sillY, sillZ), Vector3.zero, false);
        }

        static void AddUnderbodyAndInterior(ref BuildContext ctx, float floorW, float floorH, float floorL,
                                            float floorY, float seatZ, float seatBackY,
                                            float dashZ, float dashY)
        {
            Mesh undertray = MeshKit.GetOrCreate(ctx.Archetype, "Undertray",
                () => MeshKit.Box(new Vector3(floorW, floorH, floorL)));
            AddMeshPart("Undertray", ctx.Root, undertray, ctx.Mats.Dark,
                new Vector3(0f, floorY, 0f), Vector3.zero, false);

            Mesh seatBack = MeshKit.GetOrCreateShared("SeatBack",
                () => MeshKit.Box(new Vector3(0.72f, 0.46f, 0.15f)));
            AddMeshPart("SeatBack", ctx.Root, seatBack, ctx.Mats.Trim,
                new Vector3(0f, seatBackY + 0.22f, seatZ - 0.30f), new Vector3(-12f, 0f, 0f), false);

            Mesh dash = MeshKit.GetOrCreateShared("Dashboard",
                () => MeshKit.Box(new Vector3(1.02f, 0.16f, 0.24f)));
            AddMeshPart("Dashboard", ctx.Root, dash, ctx.Mats.Dark,
                new Vector3(0f, dashY, dashZ), Vector3.zero, false);
        }

        static MeshRenderer AddRoundHeadlights(ref BuildContext ctx, float xOffset, float y, float z,
                                               float bezelR, float lensR)
        {
            Mesh bezel = MeshKit.GetOrCreate(ctx.Archetype, "HeadlightBezel",
                () => BuildLampHousingMesh(bezelR, 0.10f, 14));
            Mesh lens = MeshKit.GetOrCreate(ctx.Archetype, "HeadlightLens",
                () => BuildLampDomeMesh(lensR, 0.065f, 14));

            AddMeshPart("HeadlightBezel_L", ctx.Root, bezel, ctx.Mats.Chrome,
                new Vector3(-xOffset, y, z), new Vector3(0f, -90f, 0f), false);
            AddMeshPart("HeadlightBezel_R", ctx.Root, bezel, ctx.Mats.Chrome,
                new Vector3( xOffset, y, z), new Vector3(0f, -90f, 0f), false);

            var leftLens = AddMeshPart("Headlight_L", ctx.Root, lens, ctx.Mats.Headlight,
                new Vector3(-xOffset, y, z + 0.045f), new Vector3(0f, -90f, 0f), false).GetComponent<MeshRenderer>();
            AddMeshPart("Headlight_R", ctx.Root, lens, ctx.Mats.Headlight,
                new Vector3( xOffset, y, z + 0.045f), new Vector3(0f, -90f, 0f), false);

            return leftLens;
        }

        static void AddRoundTaillights(ref BuildContext ctx, float xOffset, float y, float z, float r)
        {
            Mesh bezel = MeshKit.GetOrCreate(ctx.Archetype, "TaillightBezel",
                () => BuildLampHousingMesh(r * 1.15f, 0.07f, 12));
            Mesh lens = MeshKit.GetOrCreate(ctx.Archetype, "TaillightLens",
                () => BuildLampDomeMesh(r * 0.92f, 0.045f, 12));

            AddMeshPart("TaillightBezel_L", ctx.Root, bezel, ctx.Mats.Chrome,
                new Vector3(-xOffset, y, z), new Vector3(0f, 90f, 0f), false);
            AddMeshPart("TaillightBezel_R", ctx.Root, bezel, ctx.Mats.Chrome,
                new Vector3( xOffset, y, z), new Vector3(0f, 90f, 0f), false);

            var tl = AddMeshPart("Taillight_L", ctx.Root, lens, ctx.Mats.Taillight,
                new Vector3(-xOffset, y, z - 0.03f), new Vector3(0f, 90f, 0f), false).GetComponent<MeshRenderer>();
            var tr = AddMeshPart("Taillight_R", ctx.Root, lens, ctx.Mats.Taillight,
                new Vector3( xOffset, y, z - 0.03f), new Vector3(0f, 90f, 0f), false).GetComponent<MeshRenderer>();

            ctx.TailLights.Add(tl);
            ctx.TailLights.Add(tr);
        }

        static void AddRearPlatePanel(ref BuildContext ctx, float width, float height, float y, float z)
        {
            Mesh recess = MeshKit.GetOrCreate(ctx.Archetype, "PlateRecess",
                () => MeshKit.Box(new Vector3(width, height, 0.05f)));
            Mesh plate = MeshKit.GetOrCreate(ctx.Archetype, "PlateFace",
                () => MeshKit.Box(new Vector3(Mathf.Max(0.20f, width - 0.08f), Mathf.Max(0.08f, height - 0.06f), 0.03f)));

            AddMeshPart("PlateRecess", ctx.Root, recess, ctx.Mats.Dark,
                new Vector3(0f, y, z), Vector3.zero, false);
            AddMeshPart("PlateFace", ctx.Root, plate, ctx.Mats.Cream,
                new Vector3(0f, y, z - 0.015f), Vector3.zero, false);
        }

        static void AddSideMirrors(ref BuildContext ctx, float xOffset, float y, float z,
                                   Material mat, bool isBodyColored)
        {
            Mesh mirrorHead = MeshKit.GetOrCreateShared("MirrorHead",
                () => MeshKit.RoundedBox(new Vector3(0.18f, 0.11f, 0.14f), 0.042f, 1));
            var ml = AddMeshPart("Mirror_L", ctx.Root, mirrorHead, mat,
                new Vector3(-xOffset, y, z), new Vector3(0f, -12f, 0f), false);
            var mr = AddMeshPart("Mirror_R", ctx.Root, mirrorHead, mat,
                new Vector3( xOffset, y, z), new Vector3(0f,  12f, 0f), false);

            if (isBodyColored)
            {
                ctx.BodyRenderers.Add(ml.GetComponent<MeshRenderer>());
                ctx.BodyRenderers.Add(mr.GetComponent<MeshRenderer>());
            }
        }

        static void AddRearExhausts(ref BuildContext ctx, float xOffset, float y, float z, float r, bool dual)
        {
            Mesh tip = MeshKit.GetOrCreateShared("ExhaustTip", () => BuildExhaustTipMesh(0.075f, 0.18f, 10));
            float scale = r / 0.075f;

            var right = AddMeshPart("Exhaust_R", ctx.Root, tip, ctx.Mats.Chrome,
                new Vector3(xOffset, y, z), new Vector3(0f, 90f, 0f), false);
            right.transform.localScale = Vector3.one * scale;

            if (dual)
            {
                var left = AddMeshPart("Exhaust_L", ctx.Root, tip, ctx.Mats.Chrome,
                    new Vector3(-xOffset, y, z), new Vector3(0f, 90f, 0f), false);
                left.transform.localScale = Vector3.one * scale;
            }
        }

        static Transform BuildSteeringWheel(Transform parent, Vector3 seatPos, float driverScale,
                                            Material rimMat, Material spokeMat)
        {
            Vector3 pos = new Vector3(0f, seatPos.y + 0.34f * driverScale, seatPos.z + 0.48f * driverScale);
            var pivot = Build.Empty("SteeringWheel", parent, pos).transform;
            pivot.localRotation = Quaternion.Euler(-22f, 0f, 0f);
            pivot.localScale = Vector3.one * Mathf.Clamp(driverScale, 0.72f, 1.0f);

            Mesh ring = MeshKit.GetOrCreateShared("SteeringRing", () => BuildSteeringRingMesh(0.20f, 0.028f, 10));
            Mesh spoke = MeshKit.GetOrCreateShared("SteeringSpoke",
                () => MeshKit.Box(new Vector3(0.36f, 0.042f, 0.036f)));

            // Rotate X-axis Lathe ring by -90° around Y so its axis aligns with pivot +Z (UpdateDriver spin axis).
            AddMeshPart("Rim", pivot, ring, rimMat, Vector3.zero, new Vector3(0f, -90f, 0f), false);
            AddMeshPart("Spoke", pivot, spoke, spokeMat, Vector3.zero, Vector3.zero, false);
            return pivot;
        }

        static Transform BuildAntenna(Transform parent, Vector3 basePos, float height, Material rodMat, Material tipMat)
        {
            var pivot = Build.Empty("Antenna", parent, basePos).transform;
            Mesh rod = MeshKit.GetOrCreateShared("AntennaRod", () => MeshKit.Tube(new[]
            {
                new Vector3(0f, 0f, 0f),
                new Vector3(0f, 0.5f, -0.04f),
                new Vector3(0f, 1.0f, -0.10f)
            }, 0.016f, 6, true));
            Mesh ball = MeshKit.GetOrCreateShared("AntennaBall", () => BuildSphereMesh(0.055f, 10));

            var rodGo = AddMeshPart("Rod", pivot, rod, rodMat, Vector3.zero, Vector3.zero, false);
            rodGo.transform.localScale = new Vector3(1f, height, 1f);
            AddMeshPart("Tip", pivot, ball, tipMat, new Vector3(0f, height, -0.10f * height), Vector3.zero, false);
            return pivot;
        }

        // =====================================================================================
        //  PROCEDURAL PROFILE & CURVE GENERATORS
        // =====================================================================================

        static Mesh BuildTyreMesh(float outerR, float xMin, float xMax, int segments, bool knobbly)
        {
            float baseR = knobbly ? outerR - 0.026f : outerR;
            float innerR = outerR * 0.52f;
            float sh = 0.044f; // generous rounded shoulder bevel
            float w = xMax - xMin;
            float s = Mathf.Min(sh, w * 0.25f);

            var profile = new[]
            {
                new Vector2(xMin + s * 0.35f, innerR),
                new Vector2(xMin, baseR - s),
                new Vector2(xMin + s, baseR),
                new Vector2(xMax - s, baseR),
                new Vector2(xMax, baseR - s),
                new Vector2(xMax - s * 0.35f, innerR)
            };

            return knobbly
                ? MeshKit.Lathe(profile, segments, 0.028f, 12, baseR - 0.015f)
                : MeshKit.Lathe(profile, segments);
        }

        static Mesh BuildRimMesh(float rimR, float xInner, float xOuter, int segments, bool domedHubcap)
        {
            if (domedHubcap)
            {
                // Friendly cartoon baby-moon hubcap (CityHatch).
                var dome = new[]
                {
                    new Vector2(xInner, 0f),
                    new Vector2(xInner, rimR),
                    new Vector2(xOuter - 0.02f, rimR),
                    new Vector2(xOuter + 0.022f, rimR * 0.58f),
                    new Vector2(xOuter + 0.048f, 0f)
                };
                return MeshKit.Lathe(dome, segments);
            }

            // Deep-dish multi-step sporty rim with protruding centre hub cap.
            float dishX = xOuter - 0.075f;
            var dish = new[]
            {
                new Vector2(xInner, 0f),
                new Vector2(xInner, rimR),
                new Vector2(xOuter, rimR),
                new Vector2(dishX, rimR * 0.80f),
                new Vector2(dishX, rimR * 0.30f),
                new Vector2(xOuter + 0.012f, 0f)
            };
            return MeshKit.Lathe(dish, segments);
        }

        static Mesh BuildLampHousingMesh(float r, float depth, int segments)
        {
            var profile = new[]
            {
                new Vector2(-depth * 0.5f, r * 0.84f),
                new Vector2( depth * 0.12f, r),
                new Vector2( depth * 0.50f, r * 0.94f),
                new Vector2( depth * 0.50f, r * 0.74f)
            };
            return MeshKit.Lathe(profile, segments);
        }

        static Mesh BuildLampDomeMesh(float r, float depth, int segments)
        {
            var profile = new[]
            {
                new Vector2(0f, r),
                new Vector2(depth * 0.42f, r * 0.86f),
                new Vector2(depth * 0.84f, r * 0.46f),
                new Vector2(depth, 0f)
            };
            return MeshKit.Lathe(profile, segments);
        }

        static Mesh BuildExhaustTipMesh(float r, float len, int segments)
        {
            float innerR = r * 0.72f;
            var profile = new[]
            {
                new Vector2(-len * 0.5f, r),
                new Vector2( len * 0.48f, r * 1.04f),
                new Vector2( len * 0.48f, innerR),
                new Vector2( len * 0.14f, innerR),
                new Vector2( len * 0.14f, 0f)
            };
            return MeshKit.Lathe(profile, segments);
        }

        static Mesh BuildSphereMesh(float r, int segments)
        {
            var profile = new Vector2[5];
            for (int i = 0; i <= 4; i++)
            {
                float a = -Mathf.PI * 0.5f + (i / 4f) * Mathf.PI;
                profile[i] = new Vector2(Mathf.Sin(a) * r, Mathf.Max(0f, Mathf.Cos(a) * r));
            }
            return MeshKit.Lathe(profile, segments);
        }

        static Mesh BuildSteeringRingMesh(float majorR, float tubeR, int segments)
        {
            var profile = new Vector2[7];
            for (int i = 0; i <= 6; i++)
            {
                float a = (i / 6f) * (Mathf.PI * 2f);
                profile[i] = new Vector2(Mathf.Sin(a) * tubeR, majorR + Mathf.Cos(a) * tubeR);
            }
            return MeshKit.Lathe(profile, segments);
        }

        static Mesh BuildArchMesh(float peakY, float spanHalfZ, float widthR, float thickR)
        {
            // Smooth 7-point elliptical fender arch eyebrow hugging the wheel cleanly without towering vertically.
            const int pts = 7;
            var curve = new Vector3[pts];
            float archDrop = 0.44f;
            for (int i = 0; i < pts; i++)
            {
                float t = i / (float)(pts - 1);
                float angle = Mathf.Lerp(-Mathf.PI * 0.42f, Mathf.PI * 0.42f, t);
                float z = Mathf.Sin(angle) * spanHalfZ;
                float y = peakY - archDrop * (1f - Mathf.Cos(angle));
                curve[i] = new Vector3(0f, y, z);
            }
            return MeshKit.EllipticalTube(curve, widthR, thickR, 8, true);
        }

        static Mesh BuildHelixMesh(float coilR, float height, float turns, int steps, float wireR, int radialSegs)
        {
            var pts = new Vector3[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float a = t * turns * Mathf.PI * 2f;
                pts[i] = new Vector3(Mathf.Cos(a) * coilR, t * height, Mathf.Sin(a) * coilR);
            }
            return MeshKit.Tube(pts, wireR, radialSegs, true);
        }
    }
}
