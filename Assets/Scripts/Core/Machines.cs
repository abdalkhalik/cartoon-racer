using System;
using System.ComponentModel;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>Every vehicle the player can pick. Saved by key text, so the numbers may change.</summary>
    public enum MachineId
    {
        Roadster = 0,
        Pip = 1,
        Cruiser = 2,
        Buggy = 3,
        Hypercar = 4,
        TukTuk = 5,
        MonsterTruck = 6,
        Kart = 7,
        IceVan = 8,
        Scrambler = 10,
        Superbike = 11,
        Snowmobile = 12,
        ClassicBoats = 20,   // river boat or speedboat, the level decides
        Hydrofoil = 21,
        Airboat = 22,
        Quffa = 23,
        StuntPlane = 30,
        SportJet = 31,
        Helicopter = 32,
        PaintTank = 40,
        RaceTank = 41
    }

    /// <summary>One line of the vehicle list.</summary>
    public sealed class MachineInfo
    {
        public readonly MachineId Id;
        public readonly VehicleFamily Family;
        public readonly string Key;          // used in the saved settings
        public readonly string Name;
        public readonly string Line;         // how it drives, in one short sentence
        public readonly int Price;           // coins, 0 = everybody has it
        public readonly UpgradeEffects Road;
        public readonly UpgradeEffects Rough;
        public readonly MachineHandling Handling;
        public readonly float TurretSpeed;   // tanks: how fast the turret turns, 1 = normal

        public bool IsModern { get { return Price > 0; } }

        public MachineInfo(MachineId id, VehicleFamily family, string key, string name, string line, int price,
                           UpgradeEffects road, UpgradeEffects rough, float turretSpeed = 1f, MachineHandling handling = null)
        {
            Id = id;
            Family = family;
            Key = key;
            Name = name;
            Line = line;
            Price = price;
            Handling = handling;
            Road = handling?.Road ?? road;
            Rough = handling?.Rough ?? rough;
            TurretSpeed = turretSpeed;
        }
    }

    /// <summary>
    /// Which vehicles exist, which the player owns and which one is picked per family. A paint only
    /// recolours; upgrades belong to the chosen machine. Nothing is saved in automated runs, and those
    /// runs drive the old vehicles unless the test switch <c>-machine &lt;key&gt;[,&lt;key&gt;]</c> is given.
    /// </summary>
    public static class Machines
    {
        // power, top speed, grip, landing, boost gain, knock. Only numbers that do something in that
        // vehicle are not 1: a plane has no grip in the air, "landing" only changes a bike's jump.
        static readonly UpgradeEffects Plain = UpgradeEffects.Neutral;

        public static readonly MachineInfo[] All =
        {
            new MachineInfo(MachineId.Roadster, VehicleFamily.Car, "roadster", "Roadster",
                "Open sports car, good at everything.", 0, Plain, Plain, handling: MachineHandling.Roadster),
            new MachineInfo(MachineId.Pip, VehicleFamily.Car, "pip", "Pip",
                "Tiny and nimble, pulls with its front wheels.", 0, Plain, Plain, handling: MachineHandling.Pip),
            new MachineInfo(MachineId.Cruiser, VehicleFamily.Car, "cruiser", "Cruiser",
                "Big and strong, loves to slide.", 0, Plain, Plain, handling: MachineHandling.Cruiser),
            new MachineInfo(MachineId.Buggy, VehicleFamily.Car, "buggy", "Buggy",
                "Long springs and four driven wheels.", 0, Plain, Plain, handling: MachineHandling.Buggy),
            new MachineInfo(MachineId.Hypercar, VehicleFamily.Car, "hypercar", "Zipspark",
                "Fastest on long straights. Less grip on loose ground.", 1500,
                Plain, Plain, handling: MachineHandling.Zipspark),
            new MachineInfo(MachineId.TukTuk, VehicleFamily.Car, "tuktuk", "Tuk-tuk",
                "Honk to clear a lane ahead.", 1200,
                Plain, Plain, handling: MachineHandling.TukTuk),
            new MachineInfo(MachineId.MonsterTruck, VehicleFamily.Car, "monster", "Monster truck",
                "Crush obstacles and flatten light cars.", 1800,
                Plain, Plain, handling: MachineHandling.MonsterTruck),
            new MachineInfo(MachineId.Kart, VehicleFamily.Car, "kart", "Go-kart",
                "Tight turns and fast drift charges.", 1000,
                Plain, Plain, handling: MachineHandling.Kart),
            new MachineInfo(MachineId.IceVan, VehicleFamily.Car, "icevan", "Ice-cream van",
                "Throw three scoops at racers behind.", 1200,
                Plain, Plain, handling: MachineHandling.IceVan),

            new MachineInfo(MachineId.Scrambler, VehicleFamily.Bike, "scrambler", "Dirt bike",
                "Goes everywhere, forgives everything.", 0, Plain, Plain),
            new MachineInfo(MachineId.Superbike, VehicleFamily.Bike, "superbike", "Swerve",
                "Very fast on the road, nervous on dirt.", 1200,
                new UpgradeEffects(1.06f, 1.05f, 1.03f, 1.20f, 1f, 1.10f),
                new UpgradeEffects(0.96f, 0.97f, 0.90f, 1.20f, 1f, 1.10f)),
            new MachineInfo(MachineId.Snowmobile, VehicleFamily.Bike, "snow", "Snowmobile",
                "Grip on ice. Try it on Frost Peak.", 1500,
                new UpgradeEffects(1f, 1f, 1f, 1f, 1f, 1f),
                new UpgradeEffects(1f, 1f, 1f, 1f, 1f, 1f)),

            new MachineInfo(MachineId.ClassicBoats, VehicleFamily.Boat, "boats", "Classic boats",
                "River boat and speedboat, the race decides.", 0, Plain, Plain),
            new MachineInfo(MachineId.Hydrofoil, VehicleFamily.Boat, "hydrofoil", "Skimfin",
                "Lifts out of the water at speed, slow to start.", 1200,
                new UpgradeEffects(0.94f, 1.06f, 1f, 1f, 1f, 1.10f),
                new UpgradeEffects(0.94f, 1.06f, 1f, 1f, 1f, 1.10f)),
            new MachineInfo(MachineId.Airboat, VehicleFamily.Boat, "airboat", "Swamp airboat",
                "Ride over water, mud and dry roads.", 1500,
                new UpgradeEffects(1.03f, 1f, 1f, 1f, 1f, 1f),
                new UpgradeEffects(1.03f, 1f, 1f, 1f, 1f, 1f)),
            new MachineInfo(MachineId.Quffa, VehicleFamily.Boat, "quffa", "River coracle",
                "Spin for stunt points at full speed.", 1000,
                new UpgradeEffects(1.05f, 1f, 1f, 1f, 1f, 1f),
                new UpgradeEffects(1.05f, 1f, 1f, 1f, 1f, 1f)),

            new MachineInfo(MachineId.StuntPlane, VehicleFamily.Plane, "stuntplane", "Stunt plane",
                "Turns on a coin, made for loops.", 0, Plain, Plain),
            new MachineInfo(MachineId.SportJet, VehicleFamily.Plane, "jet", "Zoomwing",
                "Fastest in the sky, loves wide turns.", 1500,
                new UpgradeEffects(1f, 1.05f, 1f, 1f, 1f, 1.15f),
                new UpgradeEffects(1f, 1.05f, 1f, 1f, 1f, 1.15f)),
            new MachineInfo(MachineId.Helicopter, VehicleFamily.Plane, "heli", "Helicopter",
                "Hold brake to hover and move sideways.", 1800,
                new UpgradeEffects(1f, 0.98f, 1f, 1f, 1f, 1f),
                new UpgradeEffects(1f, 0.98f, 1f, 1f, 1f, 1f)),

            new MachineInfo(MachineId.PaintTank, VehicleFamily.Tank, "tank", "Paint tank",
                "Heavy and calm, nothing pushes it around.", 0, Plain, Plain),
            new MachineInfo(MachineId.RaceTank, VehicleFamily.Tank, "racetank", "Puck",
                "Quick, with a fast turret, easy to push away.", 1000,
                new UpgradeEffects(1.08f, 1.05f, 1f, 1f, 1f, 1.35f),
                new UpgradeEffects(1.08f, 1.05f, 1f, 1f, 1f, 1.35f), 1.25f)
        };

        const string DefaultKeyPrefix = "cr_";
        const string PaintKey = "paint";

#if UNITY_EDITOR
        static string _keyPrefix = DefaultKeyPrefix;
        static string KeyPrefix { get { return string.IsNullOrEmpty(_keyPrefix) ? DefaultKeyPrefix : _keyPrefix; } }
#else
        const string KeyPrefix = DefaultKeyPrefix;
#endif

        static readonly string[] FamilyKeys = { "car", "bike", "boat", "plane", "tank" };

        static readonly MachineId[] _picked = new MachineId[Upgrades.FamilyCount];
        static readonly MachineId?[] _forced = new MachineId?[Upgrades.FamilyCount];
        static bool _loaded;
        static bool _switchRead;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _loaded = false;
            _switchRead = false;
            Array.Clear(_forced, 0, _forced.Length);
#if UNITY_EDITOR
            _keyPrefix = DefaultKeyPrefix;
            _saveInBatchMode = false;
#endif
        }

#if UNITY_EDITOR
        static bool _saveInBatchMode;   // only for the editor test, with its own key prefix
#endif

        /// <summary>Picture runs, promo runs and tests must never touch the player's saved vehicles.</summary>
        static bool Automated
        {
            get
            {
                if (AutoShot.Active || AutoShot.SuppressSaves) return true;
#if UNITY_STANDALONE || UNITY_EDITOR
                if (PromoShot.Active) return true;
#endif
#if UNITY_EDITOR
                if (_saveInBatchMode) return false;
#endif
                return Application.isBatchMode;
            }
        }

        // ---- the list -------------------------------------------------------------------------

        public static MachineInfo Info(MachineId id)
        {
            for (int i = 0; i < All.Length; i++)
                if (All[i].Id == id) return All[i];
            return All[0];
        }

        public static MachineInfo Find(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            for (int i = 0; i < All.Length; i++)
                if (string.Equals(All[i].Key, key, StringComparison.OrdinalIgnoreCase)) return All[i];
            return null;
        }

        public static int CountIn(VehicleFamily family)
        {
            int n = 0;
            for (int i = 0; i < All.Length; i++)
                if (All[i].Family == family) n++;
            return n;
        }

        /// <summary>The <paramref name="index"/>-th vehicle of a family; the list goes round at both ends.</summary>
        public static MachineInfo At(VehicleFamily family, int index)
        {
            int n = CountIn(family);
            if (n == 0) return All[0];
            int want = ((index % n) + n) % n;
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i].Family != family) continue;
                if (want-- == 0) return All[i];
            }
            return All[0];
        }

        public static int IndexInFamily(MachineId id)
        {
            VehicleFamily family = Info(id).Family;
            int n = 0;
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i].Id == id) return n;
                if (All[i].Family == family) n++;
            }
            return 0;
        }

        /// <summary>The modern vehicle of a family.</summary>
        public static MachineId ModernOf(VehicleFamily family)
        {
            for (int i = 0; i < All.Length; i++)
                if (All[i].Family == family && All[i].IsModern) return All[i].Id;
            return FreeOf(family);
        }

        static MachineId FreeOf(VehicleFamily family)
        {
            for (int i = 0; i < All.Length; i++)
                if (All[i].Family == family && All[i].Price == 0) return All[i].Id;
            return MachineId.Roadster;
        }

        /// <summary>The vehicle a racer without an own choice drives: the car model comes from the paint, as always.</summary>
        public static MachineId DefaultFor(VehicleType vehicle, int paintIndex)
        {
            if (vehicle != VehicleType.Car) return FreeOf(Upgrades.FamilyOf(vehicle));
            switch (CarArchetypes.ForIndex(paintIndex))
            {
                case CarArchetype.CityHatch: return MachineId.Pip;
                case CarArchetype.MuscleCoupe: return MachineId.Cruiser;
                case CarArchetype.RallyBuggy: return MachineId.Buggy;
                default: return MachineId.Roadster;
            }
        }

        /// <summary>Car body of a car vehicle.</summary>
        public static CarArchetype ArchetypeOf(MachineId id)
        {
            switch (id)
            {
                case MachineId.Pip: return CarArchetype.CityHatch;
                case MachineId.Cruiser: return CarArchetype.MuscleCoupe;
                case MachineId.Buggy: return CarArchetype.RallyBuggy;
                case MachineId.Hypercar: return CarArchetype.Hypercar;
                default: return CarArchetype.ClassicGT;
            }
        }

        /// <summary>False when somebody asks for a bike in a boat race.</summary>
        public static bool Fits(MachineId id, VehicleType vehicle)
        {
            return Info(id).Family == Upgrades.FamilyOf(vehicle);
        }

        // A cross-class choice lasts for this event and its retries only.
        internal static bool CanCross(int level, MachineId id)
        {
            if (level < 0 || level >= Levels.All.Length) return false;
            var course = Levels.All[level];
            if (course.Battle) return false;
            if (id == MachineId.Snowmobile) return course.Name == "Frost Peak";
            return id == MachineId.Airboat && (course.Vehicle == VehicleType.Car || course.Vehicle == VehicleType.Bike);
        }

        internal static bool CanChoose(int level, MachineId id)
        {
            if (!CanCross(level,id)) return false;
            if (!Automated) return Owns(id);
            ReadSwitchOnce();
            return _forced[(int)Info(id).Family] == id;
        }

        // ---- owning and picking ---------------------------------------------------------------

        public static bool Owns(MachineId id)
        {
            MachineInfo info = Info(id);
            return info.Price <= 0 || PlayerPrefs.GetInt(OwnKey(info), 0) != 0;
        }

        /// <summary>The vehicle the player drives in this family.</summary>
        public static MachineId Selected(VehicleFamily family)
        {
            int f = Mathf.Clamp((int)family, 0, Upgrades.FamilyCount - 1);
            ReadSwitchOnce();
            if (_forced[f].HasValue) return _forced[f].Value;
            EnsureLoaded();
            return _picked[f];
        }

        /// <summary>The player's vehicle for a level. Automated runs keep the old one, so that tests stay comparable.</summary>
        public static MachineId ForPlayer(VehicleType vehicle, int paintIndex)
        {
            VehicleFamily family = Upgrades.FamilyOf(vehicle);
            ReadSwitchOnce();
            if (_forced[(int)family].HasValue) return _forced[(int)family].Value;
            return Automated ? DefaultFor(vehicle, paintIndex) : Selected(family);
        }

        /// <summary>Picks an owned vehicle for its family. Returns false when it is not owned.</summary>
        public static bool Select(MachineId id)
        {
            if (!Owns(id)) return false;
            if (Automated) return true;   // looked at in a picture run: nothing is picked
            EnsureLoaded();
            MachineInfo info = Info(id);
            _picked[(int)info.Family] = info.Id;
            PlayerPrefs.SetString(PickKey(info.Family), info.Key);
            PlayerPrefs.Save();
            return true;
        }

        // Part of the boss reward transaction. The caller saves after crediting the wallet.
        internal static void Award(MachineId id)
        {
            if (!Automated && !Owns(id)) PlayerPrefs.SetInt(OwnKey(Info(id)), 1);
        }

        /// <summary>Pays with coins, then picks the vehicle. Returns false when there are not enough coins.</summary>
        public static bool TryBuy(MachineId id)
        {
            if (Owns(id)) return Select(id);
            if (Automated) return false;
            MachineInfo info = Info(id);
            if (!Wallet.Spend(info.Price)) return false;
            PlayerPrefs.SetInt(OwnKey(info), 1);
            return Select(id);
        }

        static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;
            for (int f = 0; f < Upgrades.FamilyCount; f++)
            {
                var family = (VehicleFamily)f;
                MachineInfo saved = Find(PlayerPrefs.GetString(PickKey(family), ""));
                bool good = saved != null && saved.Family == family && Owns(saved.Id);
                _picked[f] = good ? saved.Id : FreeOf(family);
            }

            // Until now the paint decided the car. Whoever updates keeps the car they know.
            if (!PlayerPrefs.HasKey(PickKey(VehicleFamily.Car)))
            {
                int paint = PlayerPrefs.GetInt(KeyPrefix + PaintKey, 0);
                int last = Palette.CarBody != null ? Palette.CarBody.Length - 1 : 0;
                paint = Mathf.Clamp(paint, 0, Mathf.Max(0, last));
                if (!Garage.Owns(paint)) paint = 0;
                MachineId car = DefaultFor(VehicleType.Car, paint);
                _picked[(int)VehicleFamily.Car] = car;
                if (Automated)
                {
                    _loaded = false;   // ask again when a real player plays
                }
                else
                {
                    PlayerPrefs.SetString(PickKey(VehicleFamily.Car), Info(car).Key);
                    PlayerPrefs.Save();
                }
            }
        }

        static string PickKey(VehicleFamily family) { return KeyPrefix + "machine_" + FamilyKeys[(int)family]; }
        static string OwnKey(MachineInfo info) { return KeyPrefix + "own_" + info.Key; }

        // ---- how they drive -------------------------------------------------------------------

        /// <summary>The upgrades of the player together with the character of the picked vehicle.</summary>
        public static UpgradeEffects WithTraits(UpgradeEffects upgrades, MachineId id, SurfaceType ground, string level = null)
        {
            MachineInfo info = Info(id);
            UpgradeEffects t = IsRoad(ground) ? info.Road : info.Rough;
            float bonus = info.Handling != null && info.Handling.Favoured(ground, level) ? 1.04f : 1f;
            return new UpgradeEffects(
                upgrades.Power * t.Power, upgrades.TopSpeed * t.TopSpeed * bonus, upgrades.Grip * t.Grip,
                upgrades.Landing * t.Landing, upgrades.BoostGain * t.BoostGain, upgrades.Knock * t.Knock);
        }

        public static bool IsRoad(SurfaceType ground)
        {
            switch (ground)
            {
                case SurfaceType.Asphalt:
                case SurfaceType.Metal:
                case SurfaceType.Water:
                case SurfaceType.Cloud: return true;
                default: return false;
            }
        }

        // ---- a rival shows the new vehicle ----------------------------------------------------

        const int FirstShowLevel = 7;       // from the eighth level on
        const int FirstShowTankLevel = 25;  // tanks: from their second level on

        /// <summary>
        /// One rival per race wears the new vehicle of the family, so that players see it before they
        /// buy it. Its handling follows the displayed body, independently of paint.
        /// </summary>
        public static MachineId ForRival(VehicleType vehicle, int paintIndex, int rivalIndex, int rivalCount, int levelIndex)
        {
            int first = vehicle == VehicleType.Tank ? FirstShowTankLevel : FirstShowLevel;
            // Preserve the classic screenshot lineup, but exercise the live grid in race audits.
            bool shows = (!Automated || AutoShot.RaceAudit) && rivalCount > 0 && levelIndex >= first && rivalIndex == levelIndex % rivalCount;
            if (!shows) return DefaultFor(vehicle, paintIndex);
            var family = Upgrades.FamilyOf(vehicle);
            int firstPaid = IndexInFamily(ModernOf(family));
            int occurrence = 0;
            for (int i = first; i < levelIndex && i < Levels.All.Length; i++)
                if (Upgrades.FamilyOf(Levels.All[i].Vehicle) == family) occurrence++;
            return At(family, firstPaid + occurrence % (CountIn(family) - firstPaid)).Id;
        }

        // ---- test switch ----------------------------------------------------------------------

        static void ReadSwitchOnce()
        {
            if (_switchRead) return;
            _switchRead = true;
            string[] args = Environment.GetCommandLineArgs();
            if (args == null) return;
            for (int i = 0; i + 1 < args.Length; i++)
                if (string.Equals(args[i], "-machine", StringComparison.OrdinalIgnoreCase)) Force(args[i + 1]);
        }

        /// <summary>Uses these vehicles without owning or saving them (keys with commas; empty = back to normal).</summary>
        public static void Force(string keys)
        {
            _switchRead = true;
            Array.Clear(_forced, 0, _forced.Length);
            if (string.IsNullOrEmpty(keys)) return;
            foreach (string key in keys.Split(','))
            {
                MachineInfo info = Find(key.Trim());
                if (info != null) _forced[(int)info.Family] = info.Id;
            }
        }

#if UNITY_EDITOR
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void SetTestKeyPrefix(string prefix)
        {
            _keyPrefix = string.IsNullOrEmpty(prefix) ? DefaultKeyPrefix : prefix;
            _saveInBatchMode = !string.IsNullOrEmpty(prefix);
            _loaded = false;
        }
#endif
    }
}
