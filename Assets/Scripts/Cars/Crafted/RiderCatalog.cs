using System;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>Metadata for one selectable racer character.</summary>
    public sealed class RiderInfo
    {
        public readonly string Id;
        public readonly string DisplayName;
        public readonly string Personality;
        public readonly int StarPrice;

        public RiderInfo(string id, string displayName, string personality, int starPrice)
        {
            Id = id;
            DisplayName = displayName;
            Personality = personality;
            StarPrice = starPrice;
        }
    }

    /// <summary>
    /// Catalogue of the five crafted riders, their star prices, per-vehicle gear section lists,
    /// persisted player selection (<c>cr_rider</c>), and deterministic rival assignment.
    /// </summary>
    public static class RiderCatalog
    {
        const string SelectedKey = "cr_rider";

        public static readonly RiderInfo[] All =
        {
            new RiderInfo("layla", "Layla",
                "Fearless apex hunter who treats every hairpin like an invitation.", 0),
            new RiderInfo("sami", "Sami",
                "Grinning stunt-lover who never met a ramp he didn't boost off.", 0),
            new RiderInfo("nuri", "Captain Nuri",
                "Steady old sea-dog who reads wind, waves and traffic three corners ahead.", 12),
            new RiderInfo("adam", "Adam",
                "Tinker-minded speed freak who tunes his gears for pure straight-line punch.", 24),
            new RiderInfo("huda", "Auntie Huda",
                "Unflappable tea-sipping legend who overtakes with a polite wave.", 40)
        };

        /// <summary>Sections worn in cars, bikes and tanks.</summary>
        public static readonly string[] LandSections = { "body", "face", "helmet", "goggles" };

        /// <summary>Sections worn in aeroplanes.</summary>
        public static readonly string[] PlaneSections = { "body", "face", "flycap", "goggles", "scarf" };

        /// <summary>Sections worn on boats and speedboats.</summary>
        public static readonly string[] BoatSections = { "body", "face", "hair", "vest" };

        /// <summary>Sections worn in the garage and on the podium.</summary>
        public static readonly string[] ShowcaseSections = { "body", "face", "hair" };

        static bool _selectedLoaded;
        static string _selectedId = "layla";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _selectedLoaded = false;
            _selectedId = All[0].Id;
        }

        /// <summary>The player's currently chosen rider id, persisted in PlayerPrefs (<c>cr_rider</c>).</summary>
        public static string Selected
        {
            get
            {
                EnsureLoaded();
                return _selectedId;
            }
            set
            {
                EnsureLoaded();
                string normalized = NormalizeId(value);
                _selectedId = normalized;
                PlayerPrefs.SetString(SelectedKey, _selectedId);
                PlayerPrefs.Save();
            }
        }

        /// <summary>Metadata for the currently selected rider.</summary>
        public static RiderInfo SelectedInfo
        {
            get { return Find(Selected); }
        }

        static void EnsureLoaded()
        {
            if (_selectedLoaded) return;
            _selectedLoaded = true;
            string saved = PlayerPrefs.GetString(SelectedKey, All[0].Id);
            _selectedId = NormalizeId(saved);
        }

        /// <summary>Returns the canonical id if valid, otherwise the default rider id (<c>layla</c>).</summary>
        public static string NormalizeId(string id)
        {
            int idx = IndexOf(id);
            return idx >= 0 ? All[idx].Id : All[0].Id;
        }

        public static bool IsValid(string id)
        {
            return IndexOf(id) >= 0;
        }

        public static int IndexOf(string id)
        {
            if (string.IsNullOrEmpty(id)) return -1;
            for (int i = 0; i < All.Length; i++)
            {
                if (string.Equals(All[i].Id, id, StringComparison.OrdinalIgnoreCase))
                    return i;
            }
            return -1;
        }

        public static RiderInfo Find(string id)
        {
            int idx = IndexOf(id);
            return idx >= 0 ? All[idx] : All[0];
        }

        public static bool IsUnlocked(string id, int earnedStars)
        {
            RiderInfo info = Find(id);
            return info.StarPrice <= 0 || earnedStars >= info.StarPrice;
        }

        /// <summary>Returns the four riders the player is not using, in stable catalogue order.</summary>
        public static string RivalFor(int rivalIndex)
        {
            return RivalFor(rivalIndex, Selected);
        }

        /// <summary>Returns the four riders other than <paramref name="playerRiderId"/>, in stable order.</summary>
        public static string RivalFor(int rivalIndex, string playerRiderId)
        {
            return RivalInfoFor(rivalIndex, playerRiderId).Id;
        }

        public static RiderInfo RivalInfoFor(int rivalIndex)
        {
            return RivalInfoFor(rivalIndex, Selected);
        }

        public static RiderInfo RivalInfoFor(int rivalIndex, string playerRiderId)
        {
            int skip = IndexOf(playerRiderId);
            if (skip < 0) skip = 0;

            int rivalCount = All.Length - 1;
            int target = ((rivalIndex % rivalCount) + rivalCount) % rivalCount;
            int seen = 0;

            for (int i = 0; i < All.Length; i++)
            {
                if (i == skip) continue;
                if (seen == target) return All[i];
                seen++;
            }

            return All[0];
        }

        /// <summary>Returns the crafted asset resource name (<c>Rider_&lt;id&gt;_hi</c> or <c>_lo</c>).</summary>
        public static string AssetName(string id, bool hi)
        {
            return "Rider_" + NormalizeId(id) + (hi ? "_hi" : "_lo");
        }

        /// <summary>
        /// Loads the requested rider asset (hi or lo). On Light tier and for a race at Medium always loads <c>_lo</c>.
        /// If a lo asset is requested and missing while hi exists, falls back to hi; returns null if neither exists.
        /// </summary>
        public static CraftedAsset LoadAsset(string id, bool hi)
        {
            if (MachineKit.LightModels || LookSettings.Current == LookTier.Classic) hi = false;
            string baseName = AssetName(id, hi);
            string variant = RealLook.CraftedVariant(baseName);
            if (!string.Equals(variant, baseName, StringComparison.Ordinal))
            {
                CraftedAsset realAsset = CraftedAsset.Load(variant);
                if (realAsset != null) return realAsset;
            }
            if (!hi)
            {
                string hiName = AssetName(id, true);
                string hiVariant = RealLook.CraftedVariant(hiName);
                if (!string.Equals(hiVariant, hiName, StringComparison.Ordinal))
                {
                    CraftedAsset realHi = CraftedAsset.Load(hiVariant);
                    if (realHi != null) return realHi;
                }
            }

            CraftedAsset asset = CraftedAsset.Load(baseName);
            if (asset == null && !hi)
                asset = CraftedAsset.Load(AssetName(id, true));
            return asset;
        }

        /// <summary>Returns the section names worn by a rider for the given vehicle type.</summary>
        public static string[] SectionsFor(VehicleType vehicle)
        {
            switch (vehicle)
            {
                case VehicleType.Plane:
                    return PlaneSections;
                case VehicleType.Boat:
                case VehicleType.Speedboat:
                    return BoatSections;
                default:
                    // Car, Bike, Tank
                    return LandSections;
            }
        }

        /// <summary>Returns the section names worn by a rider in the garage or on the podium.</summary>
        public static string[] SectionsForShowcase()
        {
            return ShowcaseSections;
        }
    }
}
