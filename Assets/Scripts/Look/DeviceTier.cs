using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace CartoonRacer
{
    /// <summary>
    /// Picks the graphics level for Automatic: by the graphics chip once per start (computers:
    /// <see cref="DesktopTier"/>), High when the chip is not known, and later by the frame times of real races (<see cref="DeviceTierMonitor"/>). What the
    /// races showed twice is kept until the game is updated or the player picks Automatic again; a phone that
    /// was fast enough and only got hot starts with its normal level the next time.
    /// </summary>
    public static class DeviceTier
    {
        const string AutoLevelKey = "cr_auto_level";
        const string AutoSeenKey = "cr_auto_level_seen";
        const string AutoVersionKey = "cr_auto_level_version";
        const string OldAutoTierKey = "cr_auto_tier"; // until 1.3
        const string WindowKey = "cr_window"; // 1: the player left the game in a window

        // The real world needs about 1 GB for the game alone.
        const int LowMemoryMB = 3400;
        const int UltraMemoryMB = 5500;
        const int MinShaderLevel = 35;
        const int LowProcessorCount = 4;

        // Strength of the graphics chip from which a level runs well. 1 = Mali-G76 MC4 of a Redmi Note 8 Pro.
        // Measured there in races: Medium 17 to 23 ms a picture, High 52 to 70, Ultra 109 to 141. High and Ultra
        // start where they reach 60 pictures a second, Medium earlier: Low is another, simpler world.
        const float MediumStrength = 0.70f;
        const float HighStrength = 4.00f;
        const float UltraStrength = 8.00f;

        static bool _decided;
        static GraphicsLevel _auto = GraphicsLevel.High;
        static string _reason = "";
        static GraphicsLevel _pending;
        static bool _hasPending;

        /// <summary>The level Automatic stands for on this device.</summary>
        public static GraphicsLevel AutoLevel
        {
            get
            {
                EnsureDecided();
                return _auto;
            }
        }

        /// <summary>Short note for logs: why Automatic picked its level.</summary>
        public static string DecisionReason
        {
            get
            {
                EnsureDecided();
                return _reason;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _decided = false;
            _auto = GraphicsLevel.High;
            _reason = "";
            _hasPending = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void ApplyBeforeFirstScene()
        {
            if (IsAutomatedOrBatch()) return;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            // Capture tools may request a smaller window and initialize after this hook.
            var args = Environment.GetCommandLineArgs();
            if (!Array.Exists(args, arg => arg.Equals("-autoshot", StringComparison.OrdinalIgnoreCase)
                || arg.Equals("-promo", StringComparison.OrdinalIgnoreCase)))
            {
                int pc = Array.IndexOf(QualitySettings.names, "PC");
                if (pc >= 0 && QualitySettings.GetQualityLevel() != pc)
                    QualitySettings.SetQualityLevel(pc, true);

                // Full screen at the monitor's own size, unless the player switched to a window (Alt+Enter).
                var display = Screen.mainWindowDisplayInfo;
                int width = display.width > 0 ? display.width : Screen.currentResolution.width;
                int height = display.height > 0 ? display.height : Screen.currentResolution.height;
                bool window = PlayerPrefs.GetInt(WindowKey, 0) == 1;
                if (!window && width > 0 && height > 0 && (Screen.width != width || Screen.height != height
                    || Screen.fullScreenMode != FullScreenMode.FullScreenWindow))
                    Screen.SetResolution(width, height, FullScreenMode.FullScreenWindow);
            }
#endif
            GraphicsQuality.Apply(LookSettings.Level);
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        internal static void RememberWindow()
        {
            int window = Screen.fullScreenMode == FullScreenMode.Windowed ? 1 : 0;
            if (IsAutomatedOrBatch() || AutoShot.SuppressSaves || PlayerPrefs.GetInt(WindowKey, 0) == window) return;
            PlayerPrefs.SetInt(WindowKey, window);
            PlayerPrefs.Save();
        }
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void SpawnMonitor()
        {
            if (!Application.isPlaying || Application.isBatchMode) return;
            DeviceTierMonitor.EnsureInstance();
        }

        static void EnsureDecided()
        {
            if (_decided) return;
            _decided = true;
            _auto = Detect(out _reason);

            if (IsAutomatedOrBatch() || PlayerPrefs.GetString(AutoVersionKey, "") != Application.version) return;
            int saved = PlayerPrefs.GetInt(AutoLevelKey, -1);
            if (saved >= (int)GraphicsLevel.Low && saved < (int)_auto)
            {
                _auto = (GraphicsLevel)saved;
                _reason = "frame times, " + _reason;
            }
        }

        /// <summary>Forgets what earlier races showed and goes by the device again.</summary>
        internal static void DecideAgain()
        {
            _decided = false;
            _hasPending = false;
            GraphicsQuality.ForgetScale();
            if (IsAutomatedOrBatch()) return;
            PlayerPrefs.DeleteKey(AutoLevelKey);
            PlayerPrefs.DeleteKey(AutoSeenKey);
            PlayerPrefs.DeleteKey(AutoVersionKey);
            PlayerPrefs.DeleteKey(OldAutoTierKey);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Automatic was too much for this device: a lower level from now on. Medium and High share their
        /// world, so that step is made at once; all others wait until the race is over.
        /// <paramref name="lasting"/>: also for the next starts of the game, if it comes a second time.
        /// </summary>
        internal static void StepDown(GraphicsLevel to, bool lasting)
        {
            if (to >= AutoLevel || (_hasPending && to >= _pending)) return;

            if (lasting && !IsAutomatedOrBatch() && !AutoShot.SuppressSaves) Remember(to);

            if (LookSettings.TierOf(to) == LookSettings.TierOf(_auto))
            {
                _auto = to;
                _reason = "frame times, " + _reason;
                WorldLook.ApplyLevel();
            }
            else
            {
                _pending = to;
                _hasPending = true;
            }
        }

        static void Remember(GraphicsLevel to)
        {
            if (PlayerPrefs.GetString(AutoVersionKey, "") != Application.version)
            {
                PlayerPrefs.DeleteKey(AutoLevelKey);
                PlayerPrefs.DeleteKey(AutoSeenKey);
                PlayerPrefs.SetString(AutoVersionKey, Application.version);
            }
            int seen = PlayerPrefs.GetInt(AutoSeenKey, 0);
            if (SeenBefore(ref seen, to)) PlayerPrefs.SetInt(AutoLevelKey, (int)to);
            PlayerPrefs.SetInt(AutoSeenKey, seen);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Once, a phone can be slow because it does something else, above all right after the game was
        /// installed. True when this step down came before.
        /// </summary>
        public static bool SeenBefore(ref int seen, GraphicsLevel to)
        {
            int bit = 1 << (int)to;
            bool before = (seen & bit) != 0;
            seen |= bit;
            return before;
        }

        /// <summary>Makes a waiting step between races. True if the level changed.</summary>
        internal static bool CommitPending()
        {
            if (!_hasPending) return false;
            _hasPending = false;
            if (_pending >= _auto) return false;
            _auto = _pending;
            _reason = "frame times, " + _reason;
            return true;
        }

        internal static bool IsAutomatedOrBatch()
        {
            if (Application.isBatchMode) return true;
            if (AutoShot.Active) return true;
#if UNITY_STANDALONE || UNITY_EDITOR
            if (PromoShot.Active) return true;
#endif
            return false;
        }

        // =====================================================================================
        //  WHAT THE DEVICE CAN DO
        // =====================================================================================

        static GraphicsLevel Detect(out string reason)
        {
            if (!Application.isMobilePlatform)
            {
                return DesktopTier.LevelFor(SystemInfo.graphicsDeviceName, SystemInfo.graphicsMemorySize,
                    SystemInfo.systemMemorySize, SystemInfo.processorCount, SystemInfo.graphicsShaderLevel, out reason);
            }
            return LevelForPhone(SystemInfo.graphicsDeviceName, SystemInfo.systemMemorySize, SystemInfo.processorCount,
                SystemInfo.supportsComputeShaders, SystemInfo.graphicsShaderLevel, out reason);
        }

        /// <summary>The level for a phone with these parts. High when the graphics chip is not known.</summary>
        public static GraphicsLevel LevelForPhone(string gpu, int memoryMB, int processors, bool compute, int shaderLevel, out string reason)
        {
            if (memoryMB > 0 && memoryMB < LowMemoryMB)
            {
                reason = "little memory";
                return GraphicsLevel.Low;
            }
            if (!compute || shaderLevel < MinShaderLevel)
            {
                reason = "old graphics driver";
                return GraphicsLevel.Low;
            }
            if (processors > 0 && processors <= LowProcessorCount)
            {
                reason = "few processor cores";
                return GraphicsLevel.Low;
            }

            float strength = GpuStrength(gpu);
            if (strength < 0f)
            {
                reason = "graphics chip not known";
                return GraphicsLevel.High;
            }

            reason = "graphics chip";
            if (strength < MediumStrength) return GraphicsLevel.Low;
            if (strength < HighStrength) return GraphicsLevel.Medium;
            return strength >= UltraStrength && memoryMB >= UltraMemoryMB ? GraphicsLevel.Ultra : GraphicsLevel.High;
        }

        // Rough strengths from public benchmarks, 1 = Mali-G76 MC4. They only have to be right enough for
        // a first level: the frame times correct the rest.
        static readonly float[,] Adreno =
        {
            { 600, 0.15f }, { 608, 0.25f }, { 610, 0.35f }, { 612, 0.40f }, { 613, 0.45f }, { 616, 0.50f },
            { 618, 0.70f }, { 619, 0.75f }, { 620, 1.05f }, { 630, 1.50f }, { 640, 2.00f }, { 642, 1.60f },
            { 644, 1.90f }, { 650, 2.80f }, { 660, 3.80f }, { 680, 2.80f }, { 690, 5.00f },
            { 700, 0.20f }, { 710, 1.80f }, { 720, 3.00f }, { 725, 5.00f }, { 730, 6.20f }, { 732, 6.00f },
            { 735, 7.50f }, { 740, 8.50f }, { 750, 11.0f },
            { 800, 1.50f }, { 810, 2.60f }, { 825, 9.00f }, { 830, 15.0f }
        };

        // Model, strength of one core, number of cores to go by when the driver does not tell it: that of the
        // phones most people have (two or three for the G71 and G72 of the Galaxy A series).
        static readonly float[,] Mali =
        {
            { 31, 0.08f, 2 }, { 51, 0.09f, 4 }, { 52, 0.21f, 2 }, { 57, 0.38f, 2 }, { 68, 0.36f, 4 },
            { 71, 0.055f, 2 }, { 72, 0.11f, 3 }, { 76, 0.19f, 10 }, { 77, 0.31f, 9 }, { 78, 0.23f, 14 },
            { 310, 0.30f, 2 }, { 510, 0.40f, 4 }, { 610, 0.63f, 4 }, { 615, 1.10f, 6 }, { 710, 0.66f, 7 },
            { 715, 0.80f, 7 }, { 720, 1.00f, 7 }, { 725, 1.20f, 7 }, { 925, 1.25f, 12 }
        };

        static readonly float[,] Xclipse = { { 500, 2.50f }, { 540, 3.50f }, { 900, 4.50f }, { 940, 10.0f } };

        // The A chips of iPhones. Newer ones than the last entry count as that.
        static readonly float[,] AppleA =
        {
            { 8, 0.50f }, { 9, 0.90f }, { 10, 1.30f }, { 11, 2.20f }, { 12, 3.60f }, { 13, 5.00f }, { 14, 5.80f },
            { 15, 6.50f }, { 16, 8.60f }, { 17, 10.0f }, { 18, 10.5f }, { 19, 12.5f }
        };
        const float AppleM = 12.0f; // iPads with an M chip

        /// <summary>How strong the graphics chip is (1 = Mali-G76 MC4), or -1 when it is not known.</summary>
        public static float GpuStrength(string gpu)
        {
            if (string.IsNullOrEmpty(gpu)) return -1f;
            string s = gpu.ToLowerInvariant();

            int at = s.IndexOf("adreno", StringComparison.Ordinal);
            if (at >= 0)
            {
                int model = NumberAfter(s, at + 6);
                if (model < 100) return -1f;
                return model < 600 ? 0.3f : FromSeries(Adreno, model); // before the 600s: drivers too old for the real world
            }

            // "Apple A18 Pro GPU", "Apple M2 GPU"
            at = s.IndexOf("apple ", StringComparison.Ordinal);
            if (at >= 0)
            {
                char family = at + 6 < s.Length ? s[at + 6] : ' ';
                int model = NumberAfter(s, at + 6);
                if (family == 'm' && model > 0) return AppleM;
                return family == 'a' ? FromSeries(AppleA, model) : -1f;
            }

            at = s.IndexOf("xclipse", StringComparison.Ordinal);
            if (at >= 0) return FromSeries(Xclipse, NumberAfter(s, at + 7));

            if (Has(s, "powervr") || Has(s, "img "))
            {
                if (Has(s, "bxm-8")) return 0.9f;
                if (Has(s, "gm9")) return 0.4f;
                if (Has(s, "rogue") || Has(s, "ge8") || Has(s, "bxe") || Has(s, "sgx")) return 0.2f;
                return -1f;
            }

            // "Mali-G76 MC4", "Mali-G715-Immortalis MC11", "Immortalis-G925", "Mali-T830", "Mali-450 MP"
            at = s.IndexOf("mali", StringComparison.Ordinal);
            if (at < 0) at = s.IndexOf("immortalis", StringComparison.Ordinal);
            if (at >= 0) return MaliStrength(s, at);

            return -1f;
        }

        static bool Has(string s, string part)
        {
            return s.IndexOf(part, StringComparison.Ordinal) >= 0;
        }

        static float MaliStrength(string s, int at)
        {
            int digit = at;
            while (digit < s.Length && !char.IsDigit(s[digit])) digit++;
            if (digit >= s.Length) return -1f;
            char family = s[digit - 1];
            int model = NumberAfter(s, digit);
            if (family == 't' || (family != 'g' && model >= 200 && model < 500)) return 0.15f;
            if (family != 'g') return -1f;

            for (int i = 0; i < Mali.GetLength(0); i++)
            {
                if ((int)Mali[i, 0] != model) continue;
                int cores = CoresAfter(s, digit);
                if (cores <= 0) return Mali[i, 1] * Mali[i, 2];
                // The small G76 of the Helio G90 runs a third faster per core than the big ones.
                float core = model == 76 && cores <= 5 ? 0.25f : Mali[i, 1];
                return core * cores;
            }
            return -1f;
        }

        // The entry for this model, or the next smaller one of the same hundred.
        static float FromSeries(float[,] table, int model)
        {
            float strength = -1f;
            for (int i = 0; i < table.GetLength(0); i++)
            {
                int entry = (int)table[i, 0];
                if (entry <= model && entry / 100 == model / 100) strength = table[i, 1];
            }
            return strength;
        }

        static int NumberAfter(string s, int at)
        {
            while (at < s.Length && !char.IsDigit(s[at])) at++;
            int value = 0, digits = 0;
            while (at < s.Length && char.IsDigit(s[at]) && digits < 6)
            {
                value = value * 10 + (s[at] - '0');
                at++;
                digits++;
            }
            return digits > 0 ? value : -1;
        }

        // The 4 of "MC4" or "MP4".
        static int CoresAfter(string s, int at)
        {
            for (int i = at; i + 2 < s.Length; i++)
                if (s[i] == 'm' && (s[i + 1] == 'c' || s[i + 1] == 'p') && char.IsDigit(s[i + 2]))
                    return NumberAfter(s, i + 2);
            return -1;
        }
    }

    /// <summary>
    /// Feeds the frame times of races to <see cref="FrameTimeWatch"/> while the level is Automatic and does
    /// what it says. Pauses, slow motion, the start and everything outside races do not count.
    /// </summary>
    sealed class DeviceTierMonitor : MonoBehaviour
    {
        const float WarmupSec = 3f;
        const float MaxValidFrame = 0.25f;

        static DeviceTierMonitor _instance;

        readonly FrameTimeWatch _watch = new FrameTimeWatch();
        bool _driving;
        float _warmup;
        float _lastRaceTime;
        float _second;
        int _frames;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _instance = null;
        }

        public static void EnsureInstance()
        {
            if (_instance != null) return;
            var go = new GameObject("CR_DeviceTierMonitor") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<DeviceTierMonitor>();
        }

        void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        System.Collections.IEnumerator Start()
        {
            // SetResolution takes effect at the end of a frame.
            yield return null;
            yield return null;
            if (DeviceTier.IsAutomatedOrBatch()) yield break;
            var display = Screen.mainWindowDisplayInfo;
            var asset = GraphicsQuality.Asset;
            Debug.Log($"[WindowsDisplay] desktop={display.width}x{display.height} game={Screen.width}x{Screen.height} " +
                $"mode={Screen.fullScreenMode} quality={QualitySettings.names[QualitySettings.GetQualityLevel()]} " +
                $"level={GraphicsQuality.Applied} automatic={LookSettings.IsAutomatic} ({DeviceTier.DecisionReason}) pipeline={asset?.name} scale={asset?.renderScale:F2}");
        }
#endif

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        void OnApplicationQuit()
        {
            DeviceTier.RememberWindow();
        }
#endif

        void StartOver()
        {
            _warmup = 0f;
            _second = 0f;
            _frames = 0;
            _watch.StartRace();
            // Each paced race gets the normal resolution for its tier, even if the
            // previous race ended during a temporary, unproven reduction.
            if (Application.targetFrameRate == 30)
            {
                var asset = GraphicsQuality.Asset;
                float full = GraphicsQuality.StartRenderScale(LookSettings.Level);
                if (asset != null && Mathf.Abs(asset.renderScale - full) > .002f)
                    asset.renderScale = full;
            }
        }

        int _pixels;

        /// <summary>Alt+Enter, a dragged window edge or another monitor.</summary>
        void WatchScreenSize()
        {
            int pixels = Screen.width * Screen.height;
            if (pixels == _pixels || pixels <= 0) return;
            bool first = _pixels == 0;
            _pixels = pixels;
            if (first || Application.isMobilePlatform) return;
            GraphicsQuality.ScreenChanged();
            _driving = false; // measure again
        }

        void Update()
        {
            if (!DeviceTier.IsAutomatedOrBatch()) WatchScreenSize();
            GameDirector director = GameDirector.Instance;
            if (DeviceTier.IsAutomatedOrBatch() || !LookSettings.IsAutomatic || director == null)
            {
                _driving = false;
                return;
            }

            if (director.Screen != GameScreen.Racing)
            {
                _driving = false;
                // Not on the results: the track of the last race still stands behind them.
                if (director.Screen == GameScreen.MainMenu && DeviceTier.CommitPending())
                    director.ApplyLook();
                return;
            }

            if (Time.timeScale < 0.85f)
            {
                _second = 0f;
                _frames = 0;
                return;
            }

            if (director.Arena != null)
            {
                if (BattleManager.Instance == null || !BattleManager.Instance.Fighting)
                {
                    _driving = false;
                    return;
                }
            }
            else
            {
                RaceManager race = RaceManager.Instance;
                if (race == null || race.State != RaceState.Racing)
                {
                    _driving = false;
                    return;
                }
                if (race.RaceTime < _lastRaceTime - 0.5f) _driving = false; // the same race again
                _lastRaceTime = race.RaceTime;
            }

            if (!_driving)
            {
                _driving = true;
                StartOver();
            }

            float dt = Time.unscaledDeltaTime;
            if (dt <= 0.0001f || dt > MaxValidFrame) return;
            if (_warmup < WarmupSec)
            {
                _warmup += dt;
                return;
            }

            _second += dt;
            _frames++;
            if (_second < 1f) return;
            float ms = _second * 1000f / _frames;
            _second = 0f;
            _frames = 0;
            Judge(ms);
        }

        void Judge(float ms)
        {
            UniversalRenderPipelineAsset urp = GraphicsQuality.Asset;
            if (urp == null) return;
            GraphicsLevel level = LookSettings.Level;
            float scale = urp.renderScale;

            _watch.Second(ms, level, scale, GraphicsQuality.StartRenderScale(level),
                steady30: Application.targetFrameRate == 30);
            if (_watch.Lower.HasValue)
            {
                DeviceTier.StepDown(_watch.Lower.Value, !_watch.RanWell);
                if (LookSettings.Level != level) _warmup = 0f; // the other programs are being set up
            }
            if (Mathf.Abs(_watch.Scale - scale) > 0.002f)
            {
                urp.renderScale = _watch.Scale;
                if (Application.targetFrameRate != 30)
                    GraphicsQuality.RememberScale(level, _watch.Scale);
            }
        }
    }
}
