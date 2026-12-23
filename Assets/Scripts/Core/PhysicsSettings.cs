using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Runtime handling settings persisted in PlayerPrefs. Loaded lazily once so FixedUpdate
    /// never reads PlayerPrefs, and written straight through whenever the setting changes.
    /// </summary>
    public static class PhysicsSettings
    {
        const string TyreModelKey = "cr_tyre_model";
        const string AssistKey = "cr_assist";

        static bool _loaded;
        static bool _useTyreModel = true;
        static float _playerAssist = 0.7f;

        /// <summary>Non-persistent test override (null = use the saved setting).</summary>
        public static bool? TyreModelOverride;

        /// <summary>Non-persistent test override (null = use the saved setting).</summary>
        public static float? AssistOverride;

        static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;
            _useTyreModel = PlayerPrefs.GetInt(TyreModelKey, 1) != 0;
            _playerAssist = Mathf.Clamp01(PlayerPrefs.GetFloat(AssistKey, 0.7f));
        }

        public static bool UseTyreModel
        {
            get
            {
                if (TyreModelOverride.HasValue) return TyreModelOverride.Value;
                EnsureLoaded();
                return _useTyreModel;
            }
            set
            {
                EnsureLoaded();
                _useTyreModel = value;
                PlayerPrefs.SetInt(TyreModelKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static float PlayerAssist
        {
            get
            {
                if (AssistOverride.HasValue) return Mathf.Clamp01(AssistOverride.Value);
                EnsureLoaded();
                return _playerAssist;
            }
            set
            {
                EnsureLoaded();
                _playerAssist = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(AssistKey, _playerAssist);
                PlayerPrefs.Save();
            }
        }
    }
}
