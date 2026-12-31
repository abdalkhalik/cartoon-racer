using UnityEngine;

namespace CartoonRacer
{
    /// <summary>Assembles a complete, drivable car: body, physics, controller and effects.</summary>
    public static class CarFactory
    {
        static PhysicsMaterial _slippy;

        static PhysicsMaterial SlipperyShell
        {
            get
            {
                if (_slippy == null)
                {
                    _slippy = new PhysicsMaterial("CarShell")
                    {
                        dynamicFriction = 0.05f,
                        staticFriction = 0.05f,
                        bounciness = 0.15f,
                        frictionCombine = PhysicsMaterialCombine.Minimum,
                        bounceCombine = PhysicsMaterialCombine.Maximum
                    };
                }
                return _slippy;
            }
        }

        internal static void AddBox(GameObject go, Vector3 center, Vector3 size)
        {
            var box = go.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
            box.material = SlipperyShell;
        }

        public static GameObject Spawn(int colorIndex, string displayName, bool isPlayer,
                                       AIPersonality personality, Pose pose, Transform parent,
                                       VehicleType vehicle = VehicleType.Car, string riderId = null,
                                       int engineUpgrade = 0, int tyresUpgrade = 0,
                                       int springsUpgrade = 0, int bodyUpgrade = 0,
                                       MachineId? machine = null, bool fixedPerformance = false)
        {
            var go = new GameObject((isPlayer ? "PlayerCar_" : "AICar_") + displayName.Replace(" ", ""));
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pose.position, pose.rotation);

            Color color = Palette.BodyColor(colorIndex);
            MachineId drives = machine.HasValue && (Machines.Fits(machine.Value, vehicle) ||
                (machine.Value == MachineId.Airboat && vehicle == VehicleType.Car))
                ? machine.Value
                : Machines.DefaultFor(vehicle, colorIndex);

            if (isPlayer) color = Palette.BodyColor(Livery.Paint(drives, colorIndex));
            CarVisual visual;
            try
            {
                DriverVisualBuilder.NextRiderId = string.IsNullOrEmpty(riderId)
                    ? (isPlayer ? RiderCatalog.Selected : RiderCatalog.RivalFor(colorIndex))
                    : riderId;
                DriverVisualBuilder.NextRiderHi = isPlayer && LookSettings.Current != LookTier.Classic;
                MachineKit.LightModels = LookSettings.Level <= GraphicsLevel.Medium;
                DriverVisualBuilder.NextVehicleType = vehicle;
                visual = MachineVisuals.Create(go.transform, color, vehicle, drives);
            }
            finally
            {
                DriverVisualBuilder.NextRiderId = null;
                DriverVisualBuilder.NextRiderHi = true;
                MachineKit.LightModels = false;
                DriverVisualBuilder.NextVehicleType = null;
            }

            if (visual != null)
            {
                if (visual.Rider == null && visual.Driver != null)
                    visual.Rider = visual.Driver.GetComponent<RiderRig>();
                if (visual.Rider != null && visual.SteeringWheel != null && !visual.CraftedSteeringWheel)
                    visual.Rider.BindSteeringWheel(visual.SteeringWheel);
                UpgradeParts.Apply(visual, engineUpgrade, tyresUpgrade, springsUpgrade, bodyUpgrade);
                if (isPlayer) Livery.Fit(visual, drives);
                if (LookSettings.Current == LookTier.Classic && vehicle != VehicleType.Plane)
                    visual.AttachLightBlobShadow(vehicle);
            }

            // Compound colliders hug the silhouette, so contacts land where the bodywork actually
            // is — a single big box registered hits from visibly empty air.
            if (FleetVisual.Supports(drives))
                FleetVisual.AddHull(go, drives);
            else switch (vehicle)
            {
                case VehicleType.Plane:
                    AddBox(go, new Vector3(0f, 1.05f, 0.1f), new Vector3(1.25f, 1.05f, 4.4f));
                    AddBox(go, new Vector3(0f, 1.12f, 0.35f), new Vector3(4.9f, 0.35f, 1.4f));
                    break;
                case VehicleType.Boat:
                    AddBox(go, new Vector3(0f, 0.85f, -0.1f), new Vector3(1.9f, 0.95f, 4.5f));
                    AddBox(go, new Vector3(0f, 1.6f, -0.7f), new Vector3(1.25f, 0.6f, 1.45f));
                    break;
                case VehicleType.Bike:
                    // Narrow: wheels + engine low, rider high.
                    AddBox(go, new Vector3(0f, 0.85f, 0.05f), new Vector3(0.75f, 1.05f, 3.35f));
                    AddBox(go, new Vector3(0f, 1.80f, -0.15f), new Vector3(0.65f, 0.85f, 1.30f));
                    break;
                case VehicleType.Tank:
                    // Wide hull plus the turret dome.
                    AddBox(go, new Vector3(0f, 0.95f, 0f), new Vector3(2.45f, 1.35f, 4.35f));
                    AddBox(go, new Vector3(0f, 1.85f, -0.15f), new Vector3(1.85f, 0.95f, 2.10f));
                    break;
                case VehicleType.Speedboat:
                    // Long narrow wedge, low in the water.
                    AddBox(go, new Vector3(0f, 0.75f, -0.1f), new Vector3(1.5f, 0.85f, 5.1f));
                    AddBox(go, new Vector3(0f, 1.35f, -0.5f), new Vector3(1.2f, 0.55f, 2.0f));
                    break;
                default:
                    // The cabin box hugs the open cockpit and the driver's helmet — the old one
                    // still covered a roof that no longer exists.
                    AddBox(go, new Vector3(0f, 0.95f, 0f), new Vector3(1.72f, 0.85f, 3.95f));
                    AddBox(go, new Vector3(0f, 1.62f, -0.45f), new Vector3(1.30f, 0.80f, 1.75f));
                    break;
            }

            var rb = go.AddComponent<Rigidbody>();
            // Mass is applied by ConfigureVehicle below — CarController.Awake runs inside this
            // AddComponent call and would overwrite anything set here.

            var car = go.AddComponent<CarController>();
            car.Visual = visual;
            car.Machine = drives;
            car.Init(); // Edit mode does not invoke Awake when the component is added.
            car.ConfigureVehicle(vehicle);
            var info = Machines.Info(drives);
            info.Handling?.Apply(car);
            car.FitMachine();
            switch (drives)
            {
                case MachineId.Superbike:
                    car.Body.mass = 470f;
                    car.BrakePower *= 1.14f;
                    car.TurnSpeed *= 1.04f;
                    car.BoostMultiplier *= .96f;
                    break;
                case MachineId.Hydrofoil:
                    car.Body.mass *= 0.9f;
                    car.EnginePower *= 0.91f;
                    car.BoostMultiplier *= .98f;
                    break;
                case MachineId.SportJet:
                    car.Body.mass *= 1.10f;
                    car.BoostMultiplier *= .92f;
                    break;
                case MachineId.RaceTank:
                    car.Body.mass = 1850f;
                    car.TurnSpeed *= 1.18f;
                    car.BoostMultiplier *= 1.05f;
                    car.BrakePower *= 0.96f;
                    break;
            }
            car.DisplayName = displayName;
            car.BodyColor = color;
            car.IsPlayer = isPlayer;
            car.SetSafePoint(pose.position, pose.rotation);

            var progress = go.AddComponent<RacerProgress>();
            progress.RacerName = displayName;
            progress.IsPlayer = isPlayer;
            progress.CarIndex = colorIndex;

            go.AddComponent<PowerUpUser>();

            // Tanks carry a main gun that works during the race, not just in the arena.
            if (vehicle == VehicleType.Tank)
                go.AddComponent<TankGun>().TurretSpeed = info.TurretSpeed;

            bool autopilot = AutoShot.Active;
#if UNITY_STANDALONE || UNITY_EDITOR
            if (PromoShot.Active) autopilot = true;
#endif
            if (isPlayer && !autopilot)
            {
                go.AddComponent<PlayerCarController>();
            }
            else
            {
                var ai = go.AddComponent<AICarController>();
                ai.ApplyPersonality(personality);
                if (!isPlayer && !fixedPerformance)
                {
                    // Small per-car variation so no two rivals drive identically.
                    car.TopSpeed *= Random.Range(0.98f, 1.03f);
                    car.TurnSpeed *= Random.Range(0.97f, 1.04f);
                }
            }

            go.AddComponent<CarStatusFX>();
            if (RealLook.Active) go.AddComponent<CarGrime>();
            if (RealLook.Active && vehicle != VehicleType.Plane && !vehicle.IsWater()) go.AddComponent<ContactShadow>();
            return go;
        }
    }
}
