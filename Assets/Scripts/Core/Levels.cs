using UnityEngine;

namespace CartoonRacer
{
    /// <summary>One entry in the campaign: a track plus the settings that make it a challenge.</summary>
    public class LevelDef
    {
        public readonly string Name;
        public readonly int Laps;
        public readonly float AISkill;   // 0 = pushover rivals, 1 = ruthless
        public readonly System.Func<TrackDefinition> MakeDef;
        public readonly VehicleType Vehicle;
        public readonly bool Battle;     // arena fight instead of a race

        public LevelDef(string name, int laps, float aiSkill, VehicleType vehicle,
                        System.Func<TrackDefinition> makeDef, bool battle = false)
        {
            Name = name;
            Laps = laps;
            AISkill = aiSkill;
            Vehicle = vehicle;
            MakeDef = makeDef;
            Battle = battle;
        }

        public string DifficultyName
        {
            get
            {
                if (AISkill < 0.30f) return "EASY";
                if (AISkill < 0.60f) return "MEDIUM";
                if (AISkill < 0.90f) return "HARD";
                return "INSANE";
            }
        }
    }

    /// <summary>
    /// The campaign ladder. Finish a race 1st or 2nd to unlock the next level; progress is stored
    /// in PlayerPrefs so it survives restarts (and lives on the phone between sessions).
    /// </summary>
    public static class Levels
    {
        public static readonly LevelDef[] All =
        {
            new LevelDef("Sunny Meadow",     2, 0.15f, VehicleType.Car,       TrackDefinition.SunnyMeadow),
            new LevelDef("Candy Canyon",     2, 0.35f, VehicleType.Car,       TrackDefinition.CandyCanyon),
            new LevelDef("Dirt Rally",       2, 0.40f, VehicleType.Bike,      TrackDefinition.DirtRally),
            new LevelDef("Sky Meadow",       2, 0.45f, VehicleType.Plane,     TrackDefinition.SkyMeadow),
            new LevelDef("Robot Factory",    3, 0.50f, VehicleType.Car,       TrackDefinition.RobotFactory),
            new LevelDef("Candy Bay",        2, 0.55f, VehicleType.Boat,      TrackDefinition.CandyBay),
            new LevelDef("Thunder Bay",      2, 0.60f, VehicleType.Speedboat, TrackDefinition.ThunderBay),
            new LevelDef("Sunny Meadow GP",  3, 0.70f, VehicleType.Car,       TrackDefinition.SunnyMeadow),
            new LevelDef("Sky Factory",      3, 0.75f, VehicleType.Plane,     TrackDefinition.SkyFactory),
            new LevelDef("Neon Moto GP",     3, 0.80f, VehicleType.Bike,      TrackDefinition.NeonMotoGP),
            new LevelDef("Choco Rapids",     3, 0.85f, VehicleType.Boat,      TrackDefinition.ChocoRapids),
            new LevelDef("Sugar Sprint",     3, 0.88f, VehicleType.Speedboat, TrackDefinition.SugarSprint),
            new LevelDef("Candy Canyon GP",  3, 0.90f, VehicleType.Car,       TrackDefinition.CandyCanyon),
            new LevelDef("Robot Factory GP", 3, 1.00f, VehicleType.Car,       TrackDefinition.RobotFactory),

            // ---- Phase 8: ten new worlds, each with its own road surface -------------------
            new LevelDef("Ember Ridge",      2, 0.45f, VehicleType.Car,       TrackDefinition.EmberRidge),
            new LevelDef("Pine Hollow",      2, 0.50f, VehicleType.Car,       TrackDefinition.PineHollow),
            new LevelDef("Sun Dunes",        2, 0.55f, VehicleType.Car,       TrackDefinition.SunDunes),
            new LevelDef("Harvest Fields",   2, 0.58f, VehicleType.Car,       TrackDefinition.HarvestFields),
            new LevelDef("Palm Cove",        3, 0.62f, VehicleType.Car,       TrackDefinition.PalmCove),
            new LevelDef("Frost Peak",       3, 0.70f, VehicleType.Car,       TrackDefinition.FrostPeak),
            new LevelDef("Croc Creek",       3, 0.75f, VehicleType.Bike,      TrackDefinition.CrocCreek),
            new LevelDef("Red Mesa",         3, 0.80f, VehicleType.Bike,      TrackDefinition.RedMesa),
            new LevelDef("Deep Delve",       3, 0.88f, VehicleType.Car,       TrackDefinition.DeepDelve),
            new LevelDef("Neon Downtown",    3, 0.95f, VehicleType.Car,       TrackDefinition.NeonDowntown),

            // ---- Tank division: three lanes wide, live guns --------------------------------
            new LevelDef("Iron Valley",      2, 0.50f, VehicleType.Tank,      TrackDefinition.IronValley),
            new LevelDef("Steel Yard",       3, 0.72f, VehicleType.Tank,      TrackDefinition.SteelYard),
            new LevelDef("Ash Battalion",    3, 0.90f, VehicleType.Tank,      TrackDefinition.AshBattalion),

            // ---- Tigris Riverside: old Baghdad riverbank & town lanes ----------------------
            new LevelDef("Tigris Riverside", 3, 0.78f, VehicleType.Car,       TrackDefinition.TigrisRiverside)
        };

        const string Key = "cr_unlocked";

        public static int HighestUnlocked
        {
            get { return Mathf.Clamp(PlayerPrefs.GetInt(Key, 0), 0, All.Length - 1); }
        }

        public static bool IsUnlocked(int index)
        {
            // Campaign ladder: you only get the next level by finishing 1st or 2nd on this one,
            // unless the remote review switch has opened every level.
            return index >= 0 && index < All.Length && (index <= HighestUnlocked || RemoteFlags.UnlockAllLevels);
        }

        /// <summary>Called after a top-two finish. True when this actually opened a new level.</summary>
        public static bool UnlockNext(int completedIndex)
        {
#if UNITY_STANDALONE || UNITY_EDITOR
            if (PromoShot.Active) return false;
#endif
            if (completedIndex != HighestUnlocked) return false;
            if (completedIndex + 1 >= All.Length) return false;
            PlayerPrefs.SetInt(Key, completedIndex + 1);
            PlayerPrefs.Save();
            return true;
        }
    }
}
