namespace CartoonRacer
{
    /// <summary>The car bodies. A paint maps to one of the first four; the hypercar is only picked in the garage.</summary>
    public enum CarArchetype
    {
        ClassicGT = 0,
        CityHatch = 1,
        MuscleCoupe = 2,
        RallyBuggy = 3,
        Hypercar = 4
    }

    /// <summary>Maps garage/AI colour indexes to car shapes and tyre-model drive split.</summary>
    public static class CarArchetypes
    {
        static readonly CarArchetype[] IndexMap =
        {
            CarArchetype.ClassicGT,   // 0: Rocket Red
            CarArchetype.CityHatch,   // 1: Banana Bolt
            CarArchetype.MuscleCoupe, // 2: Blue Comet
            CarArchetype.RallyBuggy,  // 3: Turbo Turtle
            CarArchetype.ClassicGT,   // 4: Grape Gadget
            CarArchetype.MuscleCoupe  // 5: Tangerine Tank
        };

        public static CarArchetype ForIndex(int colorIndex)
        {
            int len = IndexMap.Length;
            int idx = ((colorIndex % len) + len) % len;
            return IndexMap[idx];
        }

        /// <summary>First garage colour index that maps to <paramref name="archetype"/>.</summary>
        public static int FirstIndexFor(CarArchetype archetype)
        {
            for (int i = 0; i < IndexMap.Length; i++)
            {
                if (IndexMap[i] == archetype) return i;
            }
            return 0;
        }

        /// <summary>
        /// Front/rear drive torque split for the tyre model (Classic handling ignores this field):
        /// CityHatch feels front-driven, MuscleCoupe rear-driven and tail-happy, RallyBuggy 50/50 AWD,
        /// Hypercar has a motor at each axle.
        /// </summary>
        public static float TyreDriveFrontFor(CarArchetype archetype)
        {
            switch (archetype)
            {
                case CarArchetype.CityHatch:   return 0.75f;
                case CarArchetype.MuscleCoupe: return 0.10f;
                case CarArchetype.RallyBuggy:  return 0.50f;
                case CarArchetype.Hypercar:    return 0.45f;
                default:                       return 0.35f; // ClassicGT
            }
        }
    }
}
