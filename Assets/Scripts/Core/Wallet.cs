using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// The player's points. Earned by finishing races (position bonus + coins collected), spent in
    /// the garage on new vehicle looks. Persisted in PlayerPrefs.
    /// </summary>
    public static class Wallet
    {
        const string Key = "cr_points";

        public static int Points
        {
            get { return Mathf.Max(0, PlayerPrefs.GetInt(Key, 0)); }
        }

        public static void Add(int amount)
        {
            if (AutoShot.Active || AutoShot.SuppressSaves) return;
#if UNITY_STANDALONE || UNITY_EDITOR
            if (PromoShot.Active) return;
#endif
            if (amount <= 0) return;
            PlayerPrefs.SetInt(Key, Points + amount);
            PlayerPrefs.Save();
        }

        public static bool Spend(int amount)
        {
            if (AutoShot.Active || AutoShot.SuppressSaves) return false;
#if UNITY_STANDALONE || UNITY_EDITOR
            if (PromoShot.Active) return false;
#endif
            if (amount > Points) return false;
            PlayerPrefs.SetInt(Key, Points - amount);
            PlayerPrefs.Save();
            return true;
        }

        /// <summary>Position bonus + coin bonus + first-time level unlock bonus.</summary>
        public static int RaceReward(int position, int coins, bool unlockedNewLevel)
        {
            int earned;
            switch (position)
            {
                case 1: earned = 120; break;
                case 2: earned = 80; break;
                case 3: earned = 50; break;
                default: earned = 25; break;
            }
            earned += coins * 5;
            if (unlockedNewLevel) earned += 100;
            return earned;
        }
    }

    /// <summary>
    /// Which vehicle looks the player owns. A look is a paint index shared by the car, plane and
    /// boat models. The first two are free; the rest are bought with points.
    /// </summary>
    public static class Garage
    {
        const string Key = "cr_owned";

        public static bool Owns(int index)
        {
            if (index <= 1) return true;
            return (PlayerPrefs.GetInt(Key, 0) & (1 << index)) != 0;
        }

        public static void Own(int index)
        {
            if (AutoShot.Active || AutoShot.SuppressSaves) return;
#if UNITY_STANDALONE || UNITY_EDITOR
            if (PromoShot.Active) return;
#endif
            PlayerPrefs.SetInt(Key, PlayerPrefs.GetInt(Key, 0) | (1 << index));
            PlayerPrefs.Save();
        }

        public static int Price(int index)
        {
            if (index <= 1) return 0;
            return 200 * (index - 1);   // 200, 400, 600, 800
        }

        public static bool TryBuy(int index)
        {
            if (Owns(index)) return true;
            if (!Wallet.Spend(Price(index))) return false;
            Own(index);
            return true;
        }
    }
}
