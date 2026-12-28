using System;
using System.ComponentModel;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Garage category for vehicles. Boats and Speedboats share the <see cref="Boat"/> family.
    /// </summary>
    public enum VehicleFamily
    {
        Car = 0,
        Bike = 1,
        Boat = 2,
        Plane = 3,
        Tank = 4
    }

    /// <summary>The four upgrade tracks available on every vehicle family.</summary>
    public enum UpgradeKind
    {
        Engine = 0,
        Tyres = 1,
        Springs = 2,
        Body = 3
    }

    /// <summary>
    /// Multiplier bundle applied to vehicle physics and stunt boost gain.
    /// At step 0 every field is 1.0 (neutral).
    /// <list type="bullet">
    /// <item><see cref="Power"/>: drive power multiplier (1.00..1.09, +3% per step).</item>
    /// <item><see cref="TopSpeed"/>: top speed multiplier (1.00..1.036, +1.2% per step).</item>
    /// <item><see cref="Grip"/>: lateral grip multiplier (1.00..1.075, +2.5% per step).</item>
    /// <item><see cref="Landing"/>: landing shock/impact multiplier (1.00..0.64, -12% per step).</item>
    /// <item><see cref="BoostGain"/>: stunt/drift boost charge multiplier (1.00..1.12, +4% per step).</item>
    /// <item><see cref="Knock"/>: incoming knock force multiplier (1.00..0.70, -10% per step).</item>
    /// </list>
    /// </summary>
    public readonly struct UpgradeEffects
    {
        public static readonly UpgradeEffects Neutral = new UpgradeEffects(1f, 1f, 1f, 1f, 1f, 1f);

        public readonly float Power;
        public readonly float TopSpeed;
        public readonly float Grip;
        public readonly float Landing;
        public readonly float BoostGain;
        public readonly float Knock;

        public UpgradeEffects(float power, float topSpeed, float grip, float landing, float boostGain, float knock)
        {
            Power = power;
            TopSpeed = topSpeed;
            Grip = grip;
            Landing = landing;
            BoostGain = boostGain;
            Knock = knock;
        }
    }

    /// <summary>
    /// Per-machine upgrades (steps 0..3 across Engine, Tyres, Springs, Body), bought with
    /// <see cref="Wallet"/> points and persisted in PlayerPrefs. Per-frame getters read from a
    /// small static cache with zero allocations.
    /// </summary>
    public static class Upgrades
    {
        public const int MaxStep = 3;
        public const int FamilyCount = 5;
        public const int KindCount = 4;

        public const float PowerPerStep = 0.03f;
        public const float TopSpeedPerStep = 0.012f;
        public const float GripPerStep = 0.025f;
        public const float LandingReductionPerStep = 0.12f;
        public const float BoostGainPerStep = 0.04f;
        public const float KnockReductionPerStep = 0.10f;

        const string DefaultKeyPrefix = "cr_";

#if UNITY_EDITOR
        static string _keyPrefix = DefaultKeyPrefix;
        static string KeyPrefix { get { return string.IsNullOrEmpty(_keyPrefix) ? DefaultKeyPrefix : _keyPrefix; } }
#else
        const string KeyPrefix = DefaultKeyPrefix;
#endif

        static readonly int[] StepPrices = { 150, 350, 700 };

        static readonly string[] FamilyKeys = { "car", "bike", "boat", "plane", "tank" };
        static readonly string[] KindKeys = { "engine", "tyres", "springs", "body" };
        static readonly string[] FamilyDisplayNames = { "Car", "Bike", "Boat", "Plane", "Tank" };

        static readonly string[,] PartNames =
        {
            // Engine,       Tyres,    Springs,        Body
            { "Engine",     "Tyres",  "Springs",      "Body" },           // Car
            { "Engine",     "Tyres",  "Forks",        "Frame" },          // Bike
            { "Engine",     "Hull",   "Trim Tabs",    "Reinforced Bow" }, // Boat / Speedboat
            { "Engine",     "Wings",  "Airframe",     "Fuselage" },       // Plane: the jet has no propeller
            { "Turbine",    "Tracks", "Torsion Bars", "Plating" }         // Tank
        };

        static readonly string[,] PartDescriptions =
        {
            // Car
            {
                "More punch off the line and higher top speed.",
                "Stickier rubber for sharper, tighter corners.",
                "Softer jump landings and faster boost charge.",
                "Tougher bumper frame to shrug off knocks."
            },
            // Bike
            {
                "Snappier throttle punch and higher top speed.",
                "Deeper corner grip for confident lean angles.",
                "Softer ramp landings and faster boost charge.",
                "Braced chassis that holds steady through bumps."
            },
            // Boat / Speedboat
            {
                "Stronger prop thrust and faster straight speed.",
                "Sharper chine bite for cleaner water turns.",
                "Softer wave landings and faster boost charge.",
                "Sturdier hull ribs that soak up hard knocks."
            },
            // Plane
            {
                "Stronger climb pull and faster cruise speed.",
                "Crisper air grip for tighter banked turns.",
                "Smoother air recovery and faster boost charge.",
                "Braced airframe that resists mid-air jolts."
            },
            // Tank
            {
                "Heavier torque pull and higher top speed.",
                "Wider tread grip on mud, sand and stone.",
                "Softer drop landings and faster charge.",
                "Thicker side plates that reduce knockback."
            }
        };

        static readonly int[] _levels = new int[Machines.All.Length * KindCount];
        static readonly UpgradeEffects[] _cachedEffects = new UpgradeEffects[Machines.All.Length];
        static bool _loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _loaded = false;
#if UNITY_EDITOR
            _keyPrefix = DefaultKeyPrefix;
#endif
        }

        static bool IsPromoActive()
        {
            if (AutoShot.Active || AutoShot.SuppressSaves) return true;
#if UNITY_STANDALONE || UNITY_EDITOR
            return PromoShot.Active;
#else
            return false;
#endif
        }

        /// <summary>Maps any <see cref="VehicleType"/> to its garage category.</summary>
        public static VehicleFamily FamilyOf(VehicleType vehicle)
        {
            switch (vehicle)
            {
                case VehicleType.Bike: return VehicleFamily.Bike;
                case VehicleType.Boat:
                case VehicleType.Speedboat: return VehicleFamily.Boat;
                case VehicleType.Plane: return VehicleFamily.Plane;
                case VehicleType.Tank: return VehicleFamily.Tank;
                default: return VehicleFamily.Car;
            }
        }

        public static string FamilyName(VehicleFamily family)
        {
            int f = (int)family;
            if (f < 0 || f >= FamilyCount) return FamilyDisplayNames[0];
            return FamilyDisplayNames[f];
        }

        /// <summary>Family-appropriate upgrade name (e.g. "Hull" for boats, "Wings" for planes).</summary>
        public static string Name(VehicleFamily family, UpgradeKind kind)
        {
            int f = ClampFamily(family);
            int k = ClampKind(kind);
            return PartNames[f, k];
        }

        public static string Name(MachineId id, UpgradeKind kind)
        {
            switch (id)
            {
                case MachineId.Snowmobile:
                    if (kind == UpgradeKind.Tyres) return "Skis";
                    if (kind == UpgradeKind.Springs) return "Track shocks";
                    break;
                case MachineId.Airboat:
                    if (kind == UpgradeKind.Tyres) return "Hull strakes";
                    if (kind == UpgradeKind.Springs) return "Skid plates";
                    break;
                case MachineId.Helicopter:
                    if (kind == UpgradeKind.Tyres) return "Rotor blades";
                    if (kind == UpgradeKind.Springs) return "Landing skids";
                    break;
                case MachineId.Quffa:
                    if (kind == UpgradeKind.Tyres) return "Keel fins";
                    if (kind == UpgradeKind.Body) return "Hull rim";
                    break;
            }
            return Name(Machines.Info(id).Family,kind);
        }

        public static string Name(VehicleType vehicle, UpgradeKind kind)
        {
            return Name(FamilyOf(vehicle), kind);
        }

        /// <summary>One-line plain description tailored to the vehicle family and upgrade kind.</summary>
        public static string Description(VehicleFamily family, UpgradeKind kind)
        {
            int f = ClampFamily(family);
            int k = ClampKind(kind);
            return PartDescriptions[f, k];
        }

        public static string Description(VehicleType vehicle, UpgradeKind kind)
        {
            return Description(FamilyOf(vehicle), kind);
        }

        // Family overloads follow the equipped machine. The garage passes the
        // preview ID explicitly so a locked preview can never upgrade a different car.
        public static int Level(MachineId id, UpgradeKind kind)
        {
            int index = IndexOf(id);
            if (index < 0 || !IsValidKind(kind)) return 0;
            EnsureLoaded();
            return _levels[Slot(index, (int)kind)];
        }

        public static int Level(VehicleFamily family, UpgradeKind kind) =>
            IsValidFamily(family) ? Level(Machines.Selected(family),kind) : 0;

        public static int Level(VehicleType vehicle, UpgradeKind kind) => Level(FamilyOf(vehicle),kind);

        public static int TotalLevel(MachineId id)
        {
            int sum = 0;
            for (int k = 0; k < KindCount; k++) sum += Level(id,(UpgradeKind)k);
            return sum;
        }

        public static int TotalLevel(VehicleFamily family) =>
            IsValidFamily(family) ? TotalLevel(Machines.Selected(family)) : 0;

        public static int TotalLevel(VehicleType vehicle) => TotalLevel(FamilyOf(vehicle));

        public static int Price(MachineId id, UpgradeKind kind) =>
            IndexOf(id) < 0 || !IsValidKind(kind) ? -1 : PriceForStep(Level(id,kind));

        public static int Price(VehicleFamily family, UpgradeKind kind) =>
            IsValidFamily(family) ? Price(Machines.Selected(family),kind) : -1;

        public static int Price(VehicleType vehicle, UpgradeKind kind) => Price(FamilyOf(vehicle),kind);

        public static int PriceForStep(int currentStep)
        {
            if (currentStep < 0 || currentStep >= StepPrices.Length) return -1;
            return StepPrices[currentStep];
        }

        public static bool CanBuy(MachineId id, UpgradeKind kind)
        {
            int price = Price(id,kind);
            return price > 0 && Machines.Owns(id) && Wallet.Points >= price;
        }

        public static bool CanBuy(VehicleFamily family, UpgradeKind kind) =>
            IsValidFamily(family) && CanBuy(Machines.Selected(family),kind);

        public static bool TryBuy(MachineId id, UpgradeKind kind)
        {
            if (IsPromoActive() || !CanBuy(id,kind)) return false;
            int index = IndexOf(id);
            int slot = Slot(index,(int)kind);
            if (!Wallet.Spend(PriceForStep(_levels[slot]))) return false;
            _levels[slot]++;
            RebuildCache(index);
            PlayerPrefs.SetInt(MachineKey(Machines.All[index],(int)kind),_levels[slot]);
            PlayerPrefs.Save();
            return true;
        }

        public static bool TryBuy(VehicleFamily family, UpgradeKind kind) =>
            IsValidFamily(family) && TryBuy(Machines.Selected(family),kind);

        public static bool TryBuy(VehicleType vehicle, UpgradeKind kind) => TryBuy(FamilyOf(vehicle),kind);

        public static UpgradeEffects Effects(MachineId id)
        {
            int index = IndexOf(id);
            if (index < 0) return UpgradeEffects.Neutral;
            EnsureLoaded();
            return _cachedEffects[index];
        }

        public static UpgradeEffects Effects(VehicleFamily family) =>
            IsValidFamily(family) ? Effects(Machines.Selected(family)) : UpgradeEffects.Neutral;

        public static UpgradeEffects Effects(VehicleType vehicle) => Effects(FamilyOf(vehicle));

        /// <summary>
        /// Matching upgrade effects for AI rivals derived from level <paramref name="aiSkill"/> (0..1),
        /// scaling smoothly from step 0 at skill 0 to step 3 at skill 1. Zero allocations per call.
        /// </summary>
        public static UpgradeEffects RivalEffects(float aiSkill)
        {
            if (float.IsNaN(aiSkill) || float.IsInfinity(aiSkill)) aiSkill = 0f;
            float step = Mathf.Clamp01(aiSkill) * MaxStep;
            return ComputeEffects(step, step, step, step);
        }

        static UpgradeEffects ComputeEffects(float engineStep, float tyresStep, float springsStep, float bodyStep)
        {
            float power = 1f + PowerPerStep * engineStep;
            float topSpeed = 1f + TopSpeedPerStep * engineStep;
            float grip = 1f + GripPerStep * tyresStep;
            float landing = 1f - LandingReductionPerStep * springsStep;
            float boostGain = 1f + BoostGainPerStep * springsStep;
            float knock = 1f - KnockReductionPerStep * bodyStep;
            return new UpgradeEffects(power, topSpeed, grip, landing, boostGain, knock);
        }

        static int IndexOf(MachineId id)
        {
            for (int i = 0; i < Machines.All.Length; i++)
                if (Machines.All[i].Id == id) return i;
            return -1;
        }

        static string MachineKey(MachineInfo machine, int kind) =>
            KeyPrefix + "upg_machine_" + machine.Key + "_" + KindKeys[kind];

        static void EnsureLoaded()
        {
            if (_loaded) return;
            for (int i = 0; i < Machines.All.Length; i++)
            {
                var info = Machines.All[i];
                for (int k = 0; k < KindCount; k++)
                {
                    // Prior purchases are the baseline for every member of that family.
                    // Leave the legacy keys intact and never write them during play.
                    int inherited = PlayerPrefs.GetInt(PrefKey((int)info.Family,k),0);
                    int saved = PlayerPrefs.GetInt(MachineKey(info,k),inherited);
                    _levels[Slot(i,k)] = Mathf.Clamp(saved,0,MaxStep);
                }
                RebuildCache(i);
            }
            _loaded = true;
        }

        static void RebuildCache(int f)
        {
            int e = _levels[Slot(f, (int)UpgradeKind.Engine)];
            int t = _levels[Slot(f, (int)UpgradeKind.Tyres)];
            int s = _levels[Slot(f, (int)UpgradeKind.Springs)];
            int b = _levels[Slot(f, (int)UpgradeKind.Body)];
            _cachedEffects[f] = ComputeEffects(e, t, s, b);
        }

        static int Slot(int f, int k)
        {
            return f * KindCount + k;
        }

        static string PrefKey(int f, int k)
        {
            return KeyPrefix + "upg_" + FamilyKeys[f] + "_" + KindKeys[k];
        }

        static bool IsValidFamily(VehicleFamily family)
        {
            int f = (int)family;
            return f >= 0 && f < FamilyCount;
        }

        static bool IsValidKind(UpgradeKind kind)
        {
            int k = (int)kind;
            return k >= 0 && k < KindCount;
        }

        static int ClampFamily(VehicleFamily family)
        {
            return Mathf.Clamp((int)family, 0, FamilyCount - 1);
        }

        static int ClampKind(UpgradeKind kind)
        {
            return Mathf.Clamp((int)kind, 0, KindCount - 1);
        }

#if UNITY_EDITOR
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void SetTestKeyPrefix(string prefix)
        {
            _keyPrefix = string.IsNullOrEmpty(prefix) ? DefaultKeyPrefix : prefix;
            _loaded = false;
        }

        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void ReloadFromPrefs()
        {
            _loaded = false;
            EnsureLoaded();
        }

        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void ClearCurrentPrefixKeys()
        {
            foreach (var info in Machines.All)
                for (int k = 0; k < KindCount; k++)
                    PlayerPrefs.DeleteKey(MachineKey(info,k));
            for (int f = 0; f < FamilyCount; f++)
            {
                for (int k = 0; k < KindCount; k++)
                    PlayerPrefs.DeleteKey(PrefKey(f, k));
            }
            PlayerPrefs.Save();
            _loaded = false;
        }
#endif
    }
}
