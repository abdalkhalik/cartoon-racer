using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// The one place that turns a picked vehicle into a model with its driver: races, battles, garage,
    /// podium and the ghost all build here. Set <see cref="DriverVisualBuilder.NextRiderId"/> and its
    /// neighbours before the call, as for the single builders.
    /// </summary>
    public static class MachineVisuals
    {
        public static CarVisual Create(Transform parent, Color color, VehicleType vehicle, MachineId machine,
                                       string name = "Visual")
        {
            // The land hull uses road suspension but keeps the fan, boat seat and propeller.
            if (machine == MachineId.Airboat && vehicle == VehicleType.Car) vehicle = VehicleType.Boat;
            if (!Machines.Fits(machine, vehicle)) machine = Machines.DefaultFor(vehicle, 0);

            CarVisual visual = FleetVisual.Create(parent, color, vehicle, machine, name);
            if (visual == null)
            switch (vehicle)
            {
                case VehicleType.Plane:
                    visual = PlaneVisualBuilder.Create(parent, color, name, machine == MachineId.SportJet);
                    break;
                case VehicleType.Boat:
                    visual = machine == MachineId.Hydrofoil
                        ? SpeedboatVisualBuilder.Create(parent, color, name, true)
                        : BoatVisualBuilder.Create(parent, color, name);
                    break;
                case VehicleType.Speedboat:
                    visual = SpeedboatVisualBuilder.Create(parent, color, name, machine == MachineId.Hydrofoil);
                    break;
                case VehicleType.Bike:
                    visual = BikeVisualBuilder.Create(parent, color, name, machine == MachineId.Superbike);
                    break;
                case VehicleType.Tank:
                    visual = TankVisualBuilder.Create(parent, color, name, machine == MachineId.RaceTank);
                    break;
                default:
                    visual = CarKitBuilder.Create(parent, color, Machines.ArchetypeOf(machine), name);
                    break;
            }

            if (visual != null)
            {
                // Without its model file a modern vehicle is built as the old one: then the old places count.
                MachineInfo info = Machines.Info(machine);
                if (info.IsModern && visual.CraftedMachineName != info.Key) machine = Machines.DefaultFor(vehicle, 0);
                visual.Machine = machine;
                PlaceEffects(visual, machine);
            }
            return visual;
        }

        /// <summary>Where smoke, flames and sparks leave the modern vehicles; the old ones keep their places.</summary>
        static void PlaceEffects(CarVisual visual, MachineId machine)
        {
            switch (machine)
            {
                case MachineId.Hypercar:
                    visual.HasExhaust = false;
                    visual.FlameAt = new Vector3(0.42f, 0.62f, -2.42f);
                    visual.BurstAt = new Vector3(0f, 0.62f, -2.45f);
                    break;
                case MachineId.Superbike:
                    visual.OnePipe = true;
                    visual.ExhaustAt = visual.FlameAt = new Vector3(0.219f, 0.462f, -0.74f);
                    visual.SparkAt = new Vector3(0.10f, 0.10f, -1.18f);
                    visual.BurstAt = new Vector3(0.219f, 0.462f, -0.80f);
                    break;
                case MachineId.Hydrofoil:
                    visual.ExhaustAt = new Vector3(0.30f, 0.70f, -2.42f);
                    visual.FlameAt = new Vector3(0.30f, 0.70f, -2.46f);
                    visual.BurstAt = new Vector3(0f, 0.70f, -2.46f);
                    break;
                case MachineId.SportJet:
                    visual.OnePipe = true;
                    visual.ExhaustAt = visual.FlameAt = visual.BurstAt = new Vector3(0f, 1.125f, -2.68f);
                    break;
                case MachineId.RaceTank:
                    visual.ExhaustAt = visual.FlameAt = new Vector3(0.33f, 0.79f, -2.14f);
                    visual.SparkAt = new Vector3(1.00f, 0.14f, -1.40f);
                    visual.BurstAt = new Vector3(0f, 0.79f, -2.16f);
                    break;
            }
        }
    }
}
