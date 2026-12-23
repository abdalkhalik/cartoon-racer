using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CartoonRacer
{
    /// <summary>
    /// Decides the automatic graphics tier once per app start before the first scene is built
    /// and runs the zero-allocation runtime frame-time safety net while driving in Automatic mode.
    /// </summary>
    public static class DeviceTier
    {
        public const string AutoTierPrefKey = "cr_auto_tier";

        public const float LightStartRenderScale = 0.80f;
        public const float MinSafetyRenderScale = 0.65f;
        public const float RenderScaleStep = 0.10f;

        const int LowSystemMemoryMB = 3600;
        const int LowGraphicsMemoryMB = 700;
        const int MinShaderLevel = 35;
        const int LowProcessorCount = 4;

        static bool _initialized;
        static bool _baseScaleCaptured;
        static float _baseRenderScale = 1.0f;
        static LookTier _resolvedAutoTier = LookTier.Balanced;
        static bool _pendingLightDemotion;
        static bool _demotedThisSession;
        static string _decisionReason = "Default";

        /// <summary>The tier resolved for Automatic mode for this session (never Best automatically).</summary>
        public static LookTier ResolvedAutoTier
        {
            get
            {
                EnsureInitialized();
                return _resolvedAutoTier;
            }
        }

        /// <summary>Short diagnostic note explaining why Automatic chose its tier.</summary>
        public static string DecisionReason
        {
            get
            {
                EnsureInitialized();
                return _decisionReason;
            }
        }

        /// <summary>True when the runtime safety net has demoted this device to Light for future races.</summary>
        public static bool HasPendingLightDemotion
        {
            get { return _pendingLightDemotion; }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _initialized = false;
            _baseScaleCaptured = false;
            _baseRenderScale = 1.0f;
            _resolvedAutoTier = LookTier.Balanced;
            _pendingLightDemotion = false;
            _demotedThisSession = false;
            _decisionReason = "Default";
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void InitializeBeforeSceneLoad()
        {
            EnsureInitialized();
            if (!IsAutomatedOrBatch())
                ApplyRenderScaleForTier(LookSettings.Current);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void SpawnSafetyMonitor()
        {
            if (!Application.isPlaying || Application.isBatchMode) return;
            DeviceTierMonitor.EnsureInstance();
        }

        public static void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            CaptureBaseRenderScale();

            // Check if a previous session's safety net already remembered Light for this device.
            if (!IsAutomatedOrBatch() && PlayerPrefs.HasKey(AutoTierPrefKey))
            {
                int saved = PlayerPrefs.GetInt(AutoTierPrefKey, -1);
                if (saved == (int)LookTier.Classic)
                {
                    _resolvedAutoTier = LookTier.Classic;
                    _demotedThisSession = true;
                    _decisionReason = "SavedAutoDemotion";
                    return;
                }
            }

            _resolvedAutoTier = DetectHardwareTier(out _decisionReason);
        }

        /// <summary>Returns the starting URP render scale for the given active tier.</summary>
        public static float StartRenderScaleFor(LookTier tier)
        {
            CaptureBaseRenderScale();
            if (tier == LookTier.Classic)
                return Mathf.Min(_baseRenderScale, LightStartRenderScale);
            return _baseRenderScale;
        }

        /// <summary>Sets the active URP asset render scale to the starting scale for <paramref name="tier"/>.</summary>
        public static void ApplyRenderScaleForTier(LookTier tier)
        {
            UniversalRenderPipelineAsset urp = GetActiveUrpAsset();
            if (urp == null) return;

            float target = StartRenderScaleFor(tier);
            if (Mathf.Abs(urp.renderScale - target) > 0.002f)
                urp.renderScale = target;
        }

        /// <summary>
        /// Commits a pending safety-net demotion to Light (called between races so the
        /// transition never stalls mid-race). Returns true if the active tier changed.
        /// </summary>
        public static bool CommitPendingDemotion()
        {
            if (!_pendingLightDemotion) return false;
            _pendingLightDemotion = false;
            bool changed = _resolvedAutoTier != LookTier.Classic;
            _resolvedAutoTier = LookTier.Classic;
            _decisionReason = "SafetyNetDemoted";
            return changed;
        }

        internal static void RecordSafetyDemotionToLight()
        {
            if (_demotedThisSession) return;
            _demotedThisSession = true;
            _pendingLightDemotion = true;

            if (!IsAutomatedOrBatch() && !AutoShot.SuppressSaves)
            {
                PlayerPrefs.SetInt(AutoTierPrefKey, (int)LookTier.Classic);
                PlayerPrefs.Save();
            }
        }

        internal static UniversalRenderPipelineAsset GetActiveUrpAsset()
        {
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null) return urp;
            return QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
        }

        static void CaptureBaseRenderScale()
        {
            if (_baseScaleCaptured) return;
            UniversalRenderPipelineAsset urp = GetActiveUrpAsset();
            if (urp != null)
            {
                _baseRenderScale = Mathf.Clamp(urp.renderScale, 0.70f, 1.50f);
                _baseScaleCaptured = true;
            }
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

        /// <summary>
        /// Evaluates static device hardware capabilities once at startup.
        /// Desktop always receives Standard (Balanced); phones receive Light (Classic) on low-end
        /// hardware/GPUs and Standard (Balanced) otherwise — never Best automatically.
        /// </summary>
        public static LookTier DetectHardwareTier(out string reason)
        {
            if (!Application.isMobilePlatform)
            {
                reason = "Desktop";
                return LookTier.Balanced;
            }

            int sysMem = SystemInfo.systemMemorySize;
            if (sysMem > 0 && sysMem < LowSystemMemoryMB)
            {
                reason = "LowSystemMemory";
                return LookTier.Classic;
            }

            int gfxMem = SystemInfo.graphicsMemorySize;
            if (gfxMem > 0 && gfxMem < LowGraphicsMemoryMB)
            {
                reason = "LowGraphicsMemory";
                return LookTier.Classic;
            }

            if (!SystemInfo.supportsComputeShaders || SystemInfo.graphicsShaderLevel < MinShaderLevel)
            {
                reason = "LowShaderOrNoCompute";
                return LookTier.Classic;
            }

            int cores = SystemInfo.processorCount;
            if (cores > 0 && cores <= LowProcessorCount)
            {
                reason = "LowCpuCores";
                return LookTier.Classic;
            }

            if (IsOldMobileGpu(SystemInfo.graphicsDeviceName))
            {
                reason = "OldMobileGpu";
                return LookTier.Classic;
            }

            reason = "StandardMobile";
            return LookTier.Balanced;
        }

        /// <summary>
        /// Identifies older low-end mobile GPU families:
        /// - Adreno 3xx, 4xx, 5xx, 605, 608, 610
        /// - Mali-4xx, Mali-T*, Mali-G31, Mali-G51, Mali-G52 (with fewer than 3 cores if known), Mali-G57 MC1
        /// - PowerVR GE8xxx, Rogue
        /// </summary>
        public static bool IsOldMobileGpu(string gpuName)
        {
            if (string.IsNullOrEmpty(gpuName)) return false;

            string s = gpuName.ToLowerInvariant();

            // 1. Qualcomm Adreno
            int adrenoIdx = s.IndexOf("adreno", StringComparison.Ordinal);
            if (adrenoIdx >= 0)
            {
                int model = ParseFirstIntAfter(s, adrenoIdx + 6);
                if (model >= 300 && model < 600) return true;
                if (model == 605 || model == 608 || model == 610) return true;
                return false;
            }

            // 2. ARM Mali
            int maliIdx = s.IndexOf("mali", StringComparison.Ordinal);
            if (maliIdx >= 0)
            {
                // Mali-T6xx / T7xx / T8xx
                if (ContainsTokenPrefix(s, maliIdx + 4, 't')) return true;

                // Mali-400 / Mali-450 (4xx)
                int maliNum = ParseFirstIntAfter(s, maliIdx + 4);
                if (maliNum >= 400 && maliNum < 500 && s.IndexOf("g4", maliIdx, StringComparison.Ordinal) < 0)
                    return true;

                // Mali-G31, Mali-G51
                if (ContainsModelTag(s, maliIdx, "g31") || ContainsModelTag(s, maliIdx, "g51"))
                    return true;

                // Mali-G52: demote if core count is < 3 or unreported (spare only when >= 3 cores is known)
                int g52Idx = FindModelTag(s, maliIdx, "g52");
                if (g52Idx >= 0)
                {
                    int coreCount = ParseMaliCoreCount(s, g52Idx + 3);
                    return coreCount <= 0 || coreCount < 3;
                }

                // Mali-G57 MC1
                int g57Idx = FindModelTag(s, maliIdx, "g57");
                if (g57Idx >= 0)
                {
                    int coreCount = ParseMaliCoreCount(s, g57Idx + 3);
                    return coreCount == 1;
                }

                return false;
            }

            // 3. Imagination PowerVR (Rogue / GE8xxx)
            if (s.IndexOf("rogue", StringComparison.Ordinal) >= 0)
                return true;

            int geIdx = s.IndexOf("ge8", StringComparison.Ordinal);
            if (geIdx >= 0 && geIdx + 3 < s.Length && char.IsDigit(s[geIdx + 3]))
                return true;

            return false;
        }

        static int ParseFirstIntAfter(string s, int startIdx)
        {
            int n = s.Length;
            int i = startIdx;
            while (i < n && !char.IsDigit(s[i])) i++;
            if (i >= n) return -1;

            int val = 0;
            while (i < n && char.IsDigit(s[i]))
            {
                val = val * 10 + (s[i] - '0');
                i++;
            }
            return val;
        }

        static bool ContainsTokenPrefix(string s, int startIdx, char letter)
        {
            int n = s.Length;
            for (int i = startIdx; i < n; i++)
            {
                char c = s[i];
                if (c == ' ' || c == '-' || c == '_') continue;
                return c == letter;
            }
            return false;
        }

        static bool ContainsModelTag(string s, int startIdx, string tag)
        {
            return FindModelTag(s, startIdx, tag) >= 0;
        }

        static int FindModelTag(string s, int startIdx, string tag)
        {
            int idx = s.IndexOf(tag, startIdx, StringComparison.Ordinal);
            while (idx >= 0)
            {
                int after = idx + tag.Length;
                bool boundaryBefore = idx == 0 || !char.IsLetterOrDigit(s[idx - 1]);
                bool boundaryAfter = after >= s.Length || !char.IsDigit(s[after]);
                if (boundaryBefore && boundaryAfter)
                    return idx;
                idx = s.IndexOf(tag, idx + 1, StringComparison.Ordinal);
            }
            return -1;
        }

        /// <summary>
        /// Parses core count suffixes such as "MC1", "MC2", "MP4", "2EE" following a Mali model tag.
        /// Returns -1 if no core count is present.
        /// </summary>
        static int ParseMaliCoreCount(string s, int startIdx)
        {
            int mcIdx = s.IndexOf("mc", startIdx, StringComparison.Ordinal);
            if (mcIdx >= 0)
            {
                int v = ParseImmediateInt(s, mcIdx + 2);
                if (v > 0) return v;
            }

            int mpIdx = s.IndexOf("mp", startIdx, StringComparison.Ordinal);
            if (mpIdx >= 0)
            {
                int v = ParseImmediateInt(s, mpIdx + 2);
                if (v > 0) return v;
            }

            int eeIdx = s.IndexOf("ee", startIdx, StringComparison.Ordinal);
            if (eeIdx > startIdx && char.IsDigit(s[eeIdx - 1]))
            {
                int dStart = eeIdx - 1;
                while (dStart > startIdx && char.IsDigit(s[dStart - 1])) dStart--;
                int v = ParseImmediateInt(s, dStart);
                if (v > 0) return v;
            }

            return -1;
        }

        static int ParseImmediateInt(string s, int idx)
        {
            int n = s.Length;
            if (idx < 0 || idx >= n || !char.IsDigit(s[idx])) return -1;
            int val = 0;
            while (idx < n && char.IsDigit(s[idx]))
            {
                val = val * 10 + (s[idx] - '0');
                idx++;
            }
            return val;
        }
    }

    /// <summary>
    /// Zero-allocation runtime frame-time safety net active only while graphics mode is Automatic
    /// during active driving (skipped in batch mode, audits, AutoShot and PromoShot).
    /// </summary>
    sealed class DeviceTierMonitor : MonoBehaviour
    {
        const float WindowDurationSec = 4.0f;
        const float MinWindowFilledSec = 3.5f;
        const float WarmupSkipSec = 3.0f;
        const float StepCooldownSec = 2.0f;
        const float SlowDownThresholdSec = 0.027f;  // 27 ms
        const float DemoteThresholdSec = 0.030f;    // 30 ms
        const float DemoteHoldSec = 6.0f;
        const float FastUpThresholdSec = 0.019f;    // 19 ms
        const float FastUpHoldSec = 10.0f;
        const float MaxValidFrameDt = 0.25f;
        const int RingCapacity = 512;

        static DeviceTierMonitor _instance;

        readonly float[] _dtRing = new float[RingCapacity];
        int _ringHead;
        int _ringCount;
        float _windowSum;

        bool _wasDriving;
        float _driveWarmupElapsed;
        float _prevRaceTime;
        float _stepCooldown;
        float _lowScaleSlowElapsed;
        float _fastElapsed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _instance = null;
        }

        public static void EnsureInstance()
        {
            if (_instance != null) return;
            var go = new GameObject("CR_DeviceTierMonitor");
            go.hideFlags = HideFlags.HideAndDontSave;
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<DeviceTierMonitor>();
        }

        void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        void ResetWindow(bool resetWarmup)
        {
            _ringHead = 0;
            _ringCount = 0;
            _windowSum = 0f;
            _lowScaleSlowElapsed = 0f;
            _fastElapsed = 0f;
            _stepCooldown = StepCooldownSec;
            if (resetWarmup)
                _driveWarmupElapsed = 0f;
        }

        void Update()
        {
            if (DeviceTier.IsAutomatedOrBatch() || LookSettings.Override.HasValue)
            {
                if (_wasDriving)
                {
                    _wasDriving = false;
                    ResetWindow(true);
                }
                return;
            }

            if (!LookSettings.IsAutomatic)
            {
                if (_wasDriving)
                {
                    _wasDriving = false;
                    ResetWindow(true);
                }
                return;
            }

            GameDirector director = GameDirector.Instance;
            bool onRacingScreen = director != null && director.Screen == GameScreen.Racing;

            // Commit any pending Light demotion cleanly between races (never mid-race).
            if (!onRacingScreen && DeviceTier.HasPendingLightDemotion)
            {
                if (DeviceTier.CommitPendingDemotion())
                {
                    DeviceTier.ApplyRenderScaleForTier(LookSettings.Current);
                    if (director != null)
                        director.ApplyLook();
                }
            }

            if (!onRacingScreen)
            {
                if (_wasDriving)
                {
                    _wasDriving = false;
                    ResetWindow(true);
                }
                return;
            }

            // Skip pauses, finish slow-motion, countdowns and post-finish overlays.
            if (Time.timeScale <= 0.01f || Time.timeScale < 0.85f)
                return;

            bool isBattle = director.Arena != null;
            RaceManager rm = RaceManager.Instance;
            if (!isBattle)
            {
                if (rm == null || rm.State != RaceState.Racing)
                {
                    if (_wasDriving)
                    {
                        _wasDriving = false;
                        ResetWindow(true);
                    }
                    return;
                }

                // Detect immediate in-place restart of the same race.
                if (_wasDriving && rm.RaceTime < _prevRaceTime - 0.5f)
                    ResetWindow(true);
                _prevRaceTime = rm.RaceTime;
            }

            if (!_wasDriving)
            {
                _wasDriving = true;
                ResetWindow(true);
            }

            float dt = Time.unscaledDeltaTime;
            if (dt <= 0.0001f || dt > MaxValidFrameDt)
                return;

            // Skip the first 3 seconds of each race while caches/particles settle.
            if (_driveWarmupElapsed < WarmupSkipSec)
            {
                _driveWarmupElapsed += dt;
                return;
            }

            // Push frame duration into fixed-capacity ring buffer (zero allocations).
            if (_ringCount == RingCapacity)
            {
                int tail = _ringHead - _ringCount;
                if (tail < 0) tail += RingCapacity;
                _windowSum -= _dtRing[tail];
                _ringCount--;
            }

            _dtRing[_ringHead] = dt;
            _ringHead++;
            if (_ringHead == RingCapacity) _ringHead = 0;
            _ringCount++;
            _windowSum += dt;

            // Trim samples older than the 4-second sliding window.
            while (_ringCount > 1 && _windowSum > WindowDurationSec)
            {
                int tail = _ringHead - _ringCount;
                if (tail < 0) tail += RingCapacity;
                float oldest = _dtRing[tail];
                if (_windowSum - oldest < WindowDurationSec)
                    break;
                _windowSum -= oldest;
                _ringCount--;
            }

            _stepCooldown += dt;

            if (_windowSum < MinWindowFilledSec || _ringCount < 10)
                return;

            UniversalRenderPipelineAsset urp = DeviceTier.GetActiveUrpAsset();
            if (urp == null) return;

            float meanFrameTime = _windowSum / _ringCount;
            float curScale = urp.renderScale;
            float startScale = DeviceTier.StartRenderScaleFor(LookSettings.Current);

            if (meanFrameTime > SlowDownThresholdSec)
            {
                _fastElapsed = 0f;

                if (curScale > DeviceTier.MinSafetyRenderScale + 0.005f)
                {
                    _lowScaleSlowElapsed = 0f;
                    if (_stepCooldown >= StepCooldownSec)
                    {
                        float nextScale = Mathf.Max(
                            DeviceTier.MinSafetyRenderScale,
                            Mathf.Round((curScale - DeviceTier.RenderScaleStep) * 100f) * 0.01f);
                        urp.renderScale = nextScale;
                        _stepCooldown = 0f;
                    }
                }
                else if (meanFrameTime > DemoteThresholdSec)
                {
                    if (LookSettings.Current != LookTier.Classic)
                    {
                        _lowScaleSlowElapsed += dt;
                        if (_lowScaleSlowElapsed >= DemoteHoldSec)
                        {
                            DeviceTier.RecordSafetyDemotionToLight();
                            _lowScaleSlowElapsed = 0f;
                        }
                    }
                }
                else
                {
                    _lowScaleSlowElapsed = 0f;
                }
            }
            else if (meanFrameTime < FastUpThresholdSec)
            {
                _lowScaleSlowElapsed = 0f;

                if (curScale < startScale - 0.005f)
                {
                    _fastElapsed += dt;
                    if (_fastElapsed >= FastUpHoldSec && _stepCooldown >= StepCooldownSec)
                    {
                        float nextScale = Mathf.Min(
                            startScale,
                            Mathf.Round((curScale + DeviceTier.RenderScaleStep) * 100f) * 0.01f);
                        urp.renderScale = nextScale;
                        _fastElapsed = 0f;
                        _stepCooldown = 0f;
                    }
                }
                else
                {
                    _fastElapsed = 0f;
                }
            }
            else
            {
                _lowScaleSlowElapsed = 0f;
                _fastElapsed = 0f;
            }
        }
    }
}
