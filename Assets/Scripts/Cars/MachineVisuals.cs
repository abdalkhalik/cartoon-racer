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

        /// <summary>Where sparks leave the modern vehicles; the old ones keep their places. The pipes are in BoostLook.</summary>
        static void PlaceEffects(CarVisual visual, MachineId machine)
        {
            switch (machine)
            {
                case MachineId.Hypercar:
                    visual.HasExhaust = false;
                    break;
                case MachineId.Superbike:
                    visual.SparkAt = new Vector3(0.10f, 0.10f, -1.18f);
                    break;
                case MachineId.RaceTank:
                    visual.SparkAt = new Vector3(1.00f, 0.14f, -1.40f);
                    break;
            }
        }
    }
}
