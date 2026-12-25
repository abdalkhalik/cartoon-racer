using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Builds the sculpted crafted car archetypes (ClassicGT -> roadster, CityHatch -> pip,
    /// MuscleCoupe -> cruiser, RallyBuggy -> buggy, Hypercar -> hypercar) for all graphics tiers via <see cref="MachineKit"/>.
    /// Forces <c>_lo</c> meshes and skips crash damage on Light tier.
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
        public const float HypercarSuspensionTravel = 0.07f;   // low car, tight wheel arches

        public static CarVisual Create(Transform parent, Color bodyColor, CarArchetype archetype, string name = "Visual")
        {
            bool isLight = LookSettings.Current == LookTier.Classic;
            bool hi = DriverVisualBuilder.NextRiderHi && !isLight;

            CarVisual craftedCar = CreateCraftedCar(parent, bodyColor, archetype, hi, isLight, name);
            if (craftedCar == null && archetype == CarArchetype.Hypercar)
                craftedCar = CreateCraftedCar(parent, bodyColor, CarArchetype.ClassicGT, hi, isLight, name);
            if (craftedCar != null)
                return craftedCar;

            return CreateMinimalFallback(parent, bodyColor, archetype, name);
        }

        static string CraftedMachineNameFor(CarArchetype archetype)
        {
            switch (archetype)
            {
                case CarArchetype.RallyBuggy:  return "buggy";
                case CarArchetype.MuscleCoupe: return "cruiser";
                case CarArchetype.CityHatch:   return "pip";
                case CarArchetype.Hypercar:    return "hypercar";
                default:                       return "roadster"; // ClassicGT
            }
        }

        static CarVisual CreateCraftedCar(Transform parent, Color bodyColor, CarArchetype archetype,
                                          bool hi, bool isLight, string name)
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
            bool isHypercar = archetype == CarArchetype.Hypercar;
            float steerRadius = isBuggy ? CraftedBuggySteerRadius : CraftedOpenCarSteerRadius;
            float steerTiltDeg = isBuggy ? CraftedBuggySteerTiltDeg : CraftedOpenCarSteerTiltDeg;
            float steerMaxDeg = isBuggy ? CraftedBuggySteerMaxDeg : CraftedOpenCarSteerMaxDeg;
            float suspensionTravel = isBuggy ? CraftedBuggySuspensionTravel
                                   : isHypercar ? HypercarSuspensionTravel : CraftedOpenCarSuspensionTravel;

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

            if (!isLight)
            {
                Vector3 smokeAnchor = isBuggy
                    ? new Vector3(0.12f, 1.18f, 1.12f)
                    : isHypercar ? new Vector3(0f, 1.12f, -1.55f)   // no engine under the front lid
                    : new Vector3(0.12f, 1.05f, 1.15f);
                var damage = root.AddComponent<CarDamage>();
                damage.Configure(null, null, null, null, null, smokeAnchor);
            }

            return visual;
        }

        /// <summary>Minimal transform fallback preserving wheel axles if crafted assets are missing.</summary>
        static CarVisual CreateMinimalFallback(Transform parent, Color bodyColor, CarArchetype archetype, string name)
        {
            var root = Build.Empty(name, parent);
            var visual = root.AddComponent<CarVisual>();
            visual.Root = root.transform;
            visual.BaseScale = Vector3.one;
            visual.CurrentPaintColor = bodyColor;
            var t = root.transform;

            var bodyMr = Build.Part("Body", PrimitiveType.Cube, t,
                new Vector3(0f, 0.95f, 0f), new Vector3(1.75f, 0.75f, 3.90f),
                MatFactory.Solid(bodyColor, 0.5f)).GetComponent<MeshRenderer>();

            Transform wFL = Build.Empty("Wheel_FL", t, new Vector3(-0.88f, StandardWheelRadius,  1.30f)).transform;
            Transform wFR = Build.Empty("Wheel_FR", t, new Vector3( 0.88f, StandardWheelRadius,  1.30f)).transform;
            Transform wRL = Build.Empty("Wheel_RL", t, new Vector3(-0.92f, StandardWheelRadius, -1.34f)).transform;
            Transform wRR = Build.Empty("Wheel_RR", t, new Vector3( 0.92f, StandardWheelRadius, -1.34f)).transform;

            visual.Wheels = new[] { wFL, wFR, wRL, wRR };
            visual.FrontWheels = new[] { wFL, wFR };
            visual.WheelSpringIndices = new[] { 0, 1, 2, 3 };
            visual.BodyRenderers = new[] { bodyMr };
            visual.TailLights = System.Array.Empty<MeshRenderer>();
            return visual;
        }
    }
}
