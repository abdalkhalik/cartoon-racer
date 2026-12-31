namespace CartoonRacer
{
    /// <summary>Every power-up the game can hand out. None means "empty slot".</summary>
    public enum PowerUpType
    {
        None = 0,
        Turbo,
        Shield,
        Rocket,
        Banana,
        Oil,
        Shockwave,
        Freeze,
        Magnet,
        Giant,
        Teleport,
        Mine,       // dropped bomb — big boom when someone drives over it
        Tornado,    // wandering twister that flings whoever it touches
        Ghost,      // phase through rivals and traps for a few seconds

        // Battle-mode arsenal
        Bullets,
        GuidedMissile,
        Arrow,
        SwordGuard,
        Whirlpool,
        Thundercloud,
        FoamWall,
        EMP, Grapple, Pulse, Smoke, Gravity, Ignition, WaterCannon, Theft
    }

    /// <summary>Driving flavour for the AI racers so they do not all feel identical.</summary>
    public enum AIPersonality
    {
        Speedy,
        Aggressive,
        Defensive,
        Beginner
    }

    public enum TrackTheme
    {
        SunnyMeadow,
        CandyCanyon,
        RobotFactory,

        // Phase 8 environments — each has its own scenery set and road surface.
        Volcano,
        Dunes,
        Forest,
        Glacier,
        Beach,
        Swamp,
        NeonCity,
        Mine,
        Farm,
        Mesa,
        Riverside
    }

    /// <summary>What the racers drive on a given level — each has its own physics and visuals.</summary>
    public enum VehicleType
    {
        Car,
        Plane,
        Boat,
        Bike,      // motorbike: fast, twitchy, leans hard
        Speedboat, // planing race hull: the fastest thing on water
        Tank       // heavy, slow, and armed: fires shells while it races
    }

    /// <summary>
    /// What the road is made of. Each surface drives its own grip, drag and rumble, so a dirt
    /// track never feels like city asphalt. Applied to the whole course by its TrackDefinition.
    /// </summary>
    public enum SurfaceType
    {
        Asphalt,
        Dirt,
        Sand,
        Ice,
        Snow,
        Mud,
        Rock,
        Gravel,
        Grass,
        Metal,
        Water,
        Cloud
    }

    public static class VehicleTypeExtensions
    {
        /// <summary>True for anything that races on water — boats and speedboats alike.</summary>
        public static bool IsWater(this VehicleType v)
        {
            return v == VehicleType.Boat || v == VehicleType.Speedboat;
        }
    }

    public enum RaceState
    {
        Idle,
        Countdown,
        Racing,
        Finished
    }

    /// <summary>Top level screens driven by <see cref="GameDirector"/>.</summary>
    public enum GameScreen
    {
        MainMenu,
        CarSelect,
        TrackSelect,
        Racing,
        Results
    }
}
