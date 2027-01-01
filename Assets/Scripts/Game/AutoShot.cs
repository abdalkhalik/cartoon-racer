using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Unattended in-game screenshot runner activated only when "-autoshot &lt;folder&gt;" is present
    /// on the command line. Switches to the Mobile quality level, forces Balanced visuals and the
    /// new tyre model via non-persistent overrides (never writing PlayerPrefs), lets AI drive the
    /// player car, captures the menu and two in-race shots per level, then quits.
    /// </summary>
    public partial class AutoShot : MonoBehaviour
    {
#if UNITY_ANDROID && !UNITY_EDITOR && !DEVELOPMENT_BUILD && !CR_CAPTURE_TOOLS
        // Keep the gameplay gates, but leave the capture runner and its startup hooks
        // out of Android releases. Dedicated capture builds can opt in explicitly.
        public static bool Active => false;
        public static bool RaceAudit => false;
        public static bool SuppressSaves => false;
#else
        const string ArgFolder = "-autoshot";
        const string ArgLevels = "-autoshotLevels";
        const string ArgPowerups = "-autoshotPowerups"; // fire every race power-up on the first level and capture each
        const string ArgScreens = "-autoshotScreens";   // capture countdown, pause, finish replay, podium and results on level 1
        const string ArgCup = "-autoshotCup";           // start first cup, capture cup countdown and cup standings
        const string ArgTier = "-autoshotTier";         // LookTier override: 0=Classic, 1=Balanced, 2=Best, or "medium" (graphics level)
        const string ArgViews = "-autoshotViews";       // capture v1..v8 close-up/street views + 5 s perf log
        const string ArgRes = "-autoshotRes";           // optional WxH resolution override during the 5 s perf log
        const string MobileQualityName = "Mobile";

        const float ViewDriveGapSeconds = 0.5f;
        const int ViewPreCaptureFrames = 3;
        const float ViewWallCheckRadius = 0.3f;
        const float PuddleSightClearRadius = 0.85f;
        const float PerfSampleSeconds = 5.0f;
        const int PerfResSettleFrames = 10;

        const float MenuWaitSeconds = 2f;
        const float GarageWaitSeconds = 1.2f;
        const float ScreenWaitSeconds = 0.8f;
        const float CountdownShotDelaySeconds = 0.35f;
        const float ShotASeconds = 7f;
        const float ShotBSeconds = 14f;
        const float ReplayCaptureDelaySeconds = 0.75f;
        const float PodiumWaitSeconds = 1.0f;
        const float ResultsSettledSeconds = 2.3f;
        const float CupRaceRunSeconds = 2.0f;
        const float CountdownTimeoutSeconds = 12f;
        const float ResultsTimeoutSeconds = 12f;
        const float FileFlushTimeoutSeconds = 10f;
        const float SafetyTimeoutSeconds = 360f; // 6 minutes minimum; scales with level count

        static readonly byte[] PngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        static readonly byte[] PngIendChunk = { 0x00, 0x00, 0x00, 0x00, 0x49, 0x45, 0x4E, 0x44, 0xAE, 0x42, 0x60, 0x82 };
        static readonly byte[] PngHeaderBuf = new byte[8];
        static readonly byte[] PngTrailerBuf = new byte[12];

        static readonly TrackTheme[] DefaultThemes =
        {
            TrackTheme.SunnyMeadow,
            TrackTheme.Dunes,
            TrackTheme.Beach,
            TrackTheme.NeonCity,
            TrackTheme.Mesa,
            TrackTheme.Riverside
        };

        /// <summary>True only while an "-autoshot" run is active.</summary>
        public static bool Active { get; private set; }
        public static bool RaceAudit { get; private set; }

        /// <summary>
        /// Always true for the full lifetime of an "-autoshot" run (even during replay/podium
        /// capture windows), guaranteeing save helpers never touch the real player's PlayerPrefs.
        /// </summary>
        public static bool SuppressSaves { get; private set; }

        struct IntPrefSnap
        {
            public string Key;
            public bool HadKey;
            public int Value;
        }

        enum ViewCamMode
        {
            None = 0,
            CarRelative,
            FixedWorldLookAtCar,
            CarUpwardAngle,
            FixedWorldLookAtPoint
        }

        struct CanvasSnap
        {
            public Canvas Canvas;
            public bool WasEnabled;
        }

        string _outDir;
        string _levelsArg;
        LookTier _lookTier = LookTier.Balanced;
        GraphicsLevel? _level;
        int _perfWidth;
        int _perfHeight;
        bool _quitting;
        float _safetyDeadline;
        Coroutine _safetyRoutine;
        readonly List<IntPrefSnap> _prefSnaps = new List<IntPrefSnap>(16);
        bool _hasPrefSnapshot;

        // Rigid camera-lock state driven from LateUpdate while capturing -autoshotViews.
        ViewCamMode _viewMode = ViewCamMode.None;
        Camera _viewCam;
        Transform _viewTarget;
        Vector3 _viewLocalPos;
        Vector3 _viewLocalLook;
        Vector3 _viewWorldPos;
        Vector3 _viewWorldLook;
        float _viewFov = 56f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Active = false;
            RaceAudit = false;
            SuppressSaves = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            string outDir;
            if (!TryGetArg(ArgFolder, out outDir)) return;

            string levelsArg;
            TryGetArg(ArgLevels, out levelsArg);

            LookTier lookTier = LookTier.Balanced;
            GraphicsLevel? level = null;
            string tierArg;
            if (TryGetArg(ArgTier, out tierArg))
            {
                int parsedTier;
                if (string.Equals(tierArg.Trim(), "medium", System.StringComparison.OrdinalIgnoreCase))
                {
                    level = GraphicsLevel.Medium;
                }
                else if (int.TryParse(tierArg.Trim(), out parsedTier)
                    && parsedTier >= (int)LookTier.Classic
                    && parsedTier <= (int)LookTier.Best)
                {
                    lookTier = (LookTier)parsedTier;
                }
                else
                {
                    Debug.LogWarning("[AutoShot] Ignoring invalid -autoshotTier value: '" + tierArg + "' (expected 0|1|2|medium).");
                }
            }

            int perfW = 0;
            int perfH = 0;
            string resArg;
            if (TryGetArg(ArgRes, out resArg))
            {
                if (!TryParseResolution(resArg, out perfW, out perfH))
                    Debug.LogWarning("[AutoShot] Ignoring invalid -autoshotRes value: '" + resArg + "' (expected WxH, e.g. 2400x1080).");
            }

            Active = true;
            SuppressSaves = true;
            RaceAudit = HasFlag("-powerAudit");
            Application.runInBackground = true;

            // Apply quality and non-persistent overrides before GameDirector.Start() runs.
            SelectCaptureQuality();
            LookSettings.Override = lookTier;
            LookSettings.LevelOverride = level;
            PhysicsSettings.TyreModelOverride = true;

            var go = new GameObject("AutoShot");
            DontDestroyOnLoad(go);
            var runner = go.AddComponent<AutoShot>();
            runner._outDir = outDir;
            runner._levelsArg = levelsArg;
            runner._lookTier = lookTier;
            runner._level = level;
            runner._perfWidth = perfW;
            runner._perfHeight = perfH;
        }

        void Start()
        {
            _safetyDeadline = Time.realtimeSinceStartup + SafetyTimeoutSeconds;
            _safetyRoutine = StartCoroutine(SafetyTimeoutRoutine());
            StartCoroutine(RunRoutine());
        }

        void OnDestroy()
        {
            RestorePrefSnapshot();
            if (Active || SuppressSaves)
            {
                Active = false;
                SuppressSaves = false;
                LookSettings.Override = null;
                LookSettings.LevelOverride = null;
                PhysicsSettings.TyreModelOverride = null;
            }
        }

        IEnumerator SafetyTimeoutRoutine()
        {
            while (Time.realtimeSinceStartup < _safetyDeadline)
                yield return null;

            if (_quitting) yield break;
            Debug.LogWarning("[AutoShot] Safety timeout reached; quitting.");
            QuitNow();
        }

        static IEnumerator WaitRealtime(float seconds)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < deadline)
                yield return null;
        }

        IEnumerator RunRoutine()
        {
            bool completed = false;
            try
            {
                Directory.CreateDirectory(_outDir);
                Debug.Log("[AutoShot] Output folder: " + Path.GetFullPath(_outDir));

                // Wait for GameDirector to finish Start() and enter the main menu with a built world.
                while (GameDirector.Instance == null
                    || GameDirector.Instance.Screen != GameScreen.MainMenu
                    || (GameDirector.Instance.Track == null && GameDirector.Instance.Arena == null))
                {
                    yield return null;
                }

                var director = GameDirector.Instance;
                SelectCaptureQuality();
                LookSettings.Override = _lookTier;
                LookSettings.LevelOverride = _level;
                PhysicsSettings.TyreModelOverride = true;
                Debug.Log("[AutoShot] LookTier=" + _lookTier + " (" + (int)_lookTier + ")");
                director.ApplyLook();

#if UNITY_STANDALONE || UNITY_EDITOR
                if (HasFlag("-powerAudit"))
                {
                    yield return AuditRaces(director);
                    completed = true;
                    yield break;
                }
#endif
                yield return StartCoroutine(WaitRealtime(MenuWaitSeconds));
                yield return StartCoroutine(CaptureShot("00-menu.png"));

                // The garage, level and cup screens, so layout changes can be checked on every aspect ratio.
                var ui = FindFirstObjectByType<UIManager>();
                if (ui != null)
                {
                    ui.ShowCarSelect();
                    yield return StartCoroutine(WaitRealtime(GarageWaitSeconds));
                    yield return StartCoroutine(CaptureShot("00-cars.png"));

                    ui.ShowLevelSelect();
                    yield return StartCoroutine(WaitRealtime(ScreenWaitSeconds));
                    yield return StartCoroutine(CaptureShot("00-levels.png"));

                    ui.ShowCups();
                    yield return StartCoroutine(WaitRealtime(ScreenWaitSeconds));
                    yield return StartCoroutine(CaptureShot("00-cups.png"));

                    ui.ShowMenu();
                    yield return StartCoroutine(WaitRealtime(0.3f));
                }

                bool captureScreens = HasFlag(ArgScreens);
                bool captureCup = HasFlag(ArgCup);
                bool captureViews = HasFlag(ArgViews);

                List<int> levelIndices = ResolveLevels(_levelsArg);
                float extraBudget = (captureScreens ? 60f : 0f) + (captureCup ? 60f : 0f)
                                  + (captureViews ? levelIndices.Count * 50f : 0f);
                _safetyDeadline = Mathf.Max(_safetyDeadline, Time.realtimeSinceStartup + 120f + levelIndices.Count * 90f + extraBudget);
                Debug.Log("[AutoShot] Capturing " + levelIndices.Count + " level(s): " + string.Join(",", levelIndices));

                for (int i = 0; i < levelIndices.Count; i++)
                {
                    int levelIndex = levelIndices[i];
                    LevelDef level = Levels.All[levelIndex];
                    string prefix = string.Format("{0:00}-{1}", i + 1, SanitizeName(level.Name, levelIndex));
                    bool doScreens = i == 0 && captureScreens && !level.Battle;

                    Debug.Log("[AutoShot] Level " + levelIndex + " (" + level.Name + ")");
                    SelectLevelForShot(director, levelIndex);
                    yield return null;

                    director.StartRace();

                    if (doScreens)
                    {
                        float cdAppearDeadline = Time.realtimeSinceStartup + 2.5f;
                        while (Time.realtimeSinceStartup < cdAppearDeadline
                            && (RaceManager.Instance == null || RaceManager.Instance.State != RaceState.Countdown))
                        {
                            yield return null;
                        }
                        yield return StartCoroutine(WaitRealtime(CountdownShotDelaySeconds));
                        yield return StartCoroutine(CaptureShot("02-countdown.png"));
                    }

                    // Wait for the 3-2-1-GO countdown to finish before starting the shot clock.
                    float countdownDeadline = Time.realtimeSinceStartup + CountdownTimeoutSeconds;
                    while (Time.realtimeSinceStartup < countdownDeadline)
                    {
                        if (level.Battle)
                        {
                            if (BattleManager.Instance != null && BattleManager.Instance.Fighting)
                                break;
                        }
                        else
                        {
                            if (RaceManager.Instance != null && RaceManager.Instance.State == RaceState.Racing)
                                break;
                        }
                        yield return null;
                    }

                    float raceStartRealtime = Time.realtimeSinceStartup;

                    yield return StartCoroutine(WaitRealtime(ShotASeconds));
                    yield return StartCoroutine(CaptureShot(prefix + "-a.png"));

                    float waitB = ShotBSeconds - (Time.realtimeSinceStartup - raceStartRealtime);
                    if (waitB > 0f)
                        yield return StartCoroutine(WaitRealtime(waitB));
                    else
                        yield return null;
                    yield return StartCoroutine(CaptureShot(prefix + "-b.png"));

                    if (captureViews)
                        yield return StartCoroutine(CaptureViewsAndPerf(director, level, levelIndex, prefix));

                    if (doScreens && ui != null)
                    {
                        ui.SetPaused(true);
                        yield return StartCoroutine(WaitRealtime(0.35f));
                        yield return StartCoroutine(CaptureShot("02-pause.png"));
                        ui.SetPaused(false);
                        yield return StartCoroutine(WaitRealtime(0.25f));
                    }

                    if (i == 0 && HasFlag(ArgPowerups) && !level.Battle)
                        yield return StartCoroutine(PowerupShowcase(prefix));

                    if (doScreens)
                    {
                        yield return StartCoroutine(FinishRaceAndCapture(
                            director, "02-replay.png", "02-podium.png", "02-results.png"));
                    }

                    if (i + 1 < levelIndices.Count)
                    {
                        director.GoToMenu();
                        yield return StartCoroutine(WaitRealtime(0.5f));
                    }
                }

                if (captureCup)
                {
                    yield return StartCoroutine(RunCupCapture(director, ui));
                }

                // Let the final rendered frame and OS file buffers settle before quitting.
                yield return new WaitForEndOfFrame();
                yield return null;
                completed = true;
            }
            finally
            {
                if (_safetyRoutine != null)
                {
                    StopCoroutine(_safetyRoutine);
                    _safetyRoutine = null;
                }
                if (!completed)
                    Debug.LogError("[AutoShot] RunRoutine exited early before completing all shots.");
                QuitNow();
            }
        }

        static readonly PowerUpType[] ShowcaseTypes =
        {
            PowerUpType.Turbo, PowerUpType.Shield, PowerUpType.Rocket, PowerUpType.Banana, PowerUpType.Oil,
            PowerUpType.Shockwave, PowerUpType.Freeze, PowerUpType.Magnet, PowerUpType.Giant,
            PowerUpType.Teleport, PowerUpType.Mine, PowerUpType.Tornado, PowerUpType.Ghost
        };

        static bool HasFlag(string flag)
        {
            foreach (string a in Environment.GetCommandLineArgs())
                if (string.Equals(a, flag, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        /// <summary>
        /// Ends the active race cleanly via <see cref="RaceManager.FinishPlayerForAutoShot"/> so the
        /// real finish replay, 3D podium, results and cup standings code run without mutating saves.
        /// </summary>
        IEnumerator FinishRaceAndCapture(
            GameDirector director,
            string replayFile,
            string podiumFile,
            string resultsFile)
        {
            var rm = RaceManager.Instance;
            if (director == null || rm == null) yield break;

            TakePrefSnapshot();
            float resultsOpenedAt = -1f;
            try
            {
                // Temporarily release Active (while SuppressSaves stays true) so GameDirector and
                // FinishReplay execute the real replay, podium and cup standings flow.
                Active = false;
                rm.FinishPlayerForAutoShot();

                if (!string.IsNullOrEmpty(replayFile))
                {
                    float replayStart = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - replayStart < ReplayCaptureDelaySeconds)
                    {
                        if (director.Screen == GameScreen.Results)
                        {
                            resultsOpenedAt = Time.realtimeSinceStartup;
                            break;
                        }
                        yield return null;
                    }

                    if (director.Screen != GameScreen.Results)
                        yield return StartCoroutine(CaptureShot(replayFile));
                }

                float resultsDeadline = Time.realtimeSinceStartup + ResultsTimeoutSeconds;
                while (director.Screen != GameScreen.Results && Time.realtimeSinceStartup < resultsDeadline)
                    yield return null;

                if (resultsOpenedAt < 0f)
                    resultsOpenedAt = Time.realtimeSinceStartup;
            }
            finally
            {
                Active = true;
                RestorePrefSnapshot();
            }

            if (director.Screen != GameScreen.Results)
            {
                Debug.LogWarning("[AutoShot] Timed out waiting for GameScreen.Results.");
                yield break;
            }

            if (!string.IsNullOrEmpty(podiumFile))
            {
                float waitPodium = PodiumWaitSeconds - (Time.realtimeSinceStartup - resultsOpenedAt);
                if (waitPodium > 0f) yield return StartCoroutine(WaitRealtime(waitPodium));
                yield return StartCoroutine(CaptureShot(podiumFile));
            }

            if (!string.IsNullOrEmpty(resultsFile))
            {
                float waitResults = ResultsSettledSeconds - (Time.realtimeSinceStartup - resultsOpenedAt);
                if (waitResults > 0f) yield return StartCoroutine(WaitRealtime(waitResults));
                yield return StartCoroutine(CaptureShot(resultsFile));
            }
        }

        /// <summary>Starts Cup 0 (Meadow Cup) as the Cups screen does, captures countdown and standings.</summary>
        IEnumerator RunCupCapture(GameDirector director, UIManager ui)
        {
            if (director == null) yield break;

            director.GoToMenu();
            yield return StartCoroutine(WaitRealtime(0.4f));

            if (ui != null) ui.HideMenus();
            Debug.Log("[AutoShot] Starting first cup (Cup 0)");
            director.StartCup(0);

            float cdAppearDeadline = Time.realtimeSinceStartup + 2.5f;
            while (Time.realtimeSinceStartup < cdAppearDeadline
                && (RaceManager.Instance == null || RaceManager.Instance.State != RaceState.Countdown))
            {
                yield return null;
            }
            yield return StartCoroutine(WaitRealtime(CountdownShotDelaySeconds));
            yield return StartCoroutine(CaptureShot("03-cup-countdown.png"));

            float countdownDeadline = Time.realtimeSinceStartup + CountdownTimeoutSeconds;
            while (Time.realtimeSinceStartup < countdownDeadline)
            {
                if (RaceManager.Instance != null && RaceManager.Instance.State == RaceState.Racing)
                    break;
                yield return null;
            }

            yield return StartCoroutine(WaitRealtime(CupRaceRunSeconds));
            yield return StartCoroutine(FinishRaceAndCapture(director, null, null, "03-cup-standings.png"));

            Cups.Abandon();
        }

        void TakePrefSnapshot()
        {
            if (_hasPrefSnapshot) return;
            _prefSnaps.Clear();
            RecordPrefSnap("cr_unlocked");
            for (int i = 0; i < RiderCatalog.All.Length; i++)
            {
                string id = RiderCatalog.All[i].Id;
                RecordPrefSnap("cr_rival_won_" + id);
                RecordPrefSnap("cr_rival_lost_" + id);
            }
            _hasPrefSnapshot = true;
        }

        void RecordPrefSnap(string key)
        {
            bool has = PlayerPrefs.HasKey(key);
            _prefSnaps.Add(new IntPrefSnap
            {
                Key = key,
                HadKey = has,
                Value = has ? PlayerPrefs.GetInt(key, 0) : 0
            });
        }

        void RestorePrefSnapshot()
        {
            if (!_hasPrefSnapshot) return;
            _hasPrefSnapshot = false;

            bool dirty = false;
            for (int i = 0; i < _prefSnaps.Count; i++)
            {
                IntPrefSnap snap = _prefSnaps[i];
                if (snap.HadKey)
                {
                    if (!PlayerPrefs.HasKey(snap.Key) || PlayerPrefs.GetInt(snap.Key, 0) != snap.Value)
                    {
                        PlayerPrefs.SetInt(snap.Key, snap.Value);
                        dirty = true;
                    }
                }
                else if (PlayerPrefs.HasKey(snap.Key))
                {
                    PlayerPrefs.DeleteKey(snap.Key);
                    dirty = true;
                }
            }
            _prefSnaps.Clear();
            if (dirty) PlayerPrefs.Save();
        }

        void LateUpdate()
        {
            if (_viewMode != ViewCamMode.None)
                ApplyViewCamera();
        }

        void ApplyViewCamera()
        {
            if (_viewCam == null) return;
            Transform camT = _viewCam.transform;

            switch (_viewMode)
            {
                case ViewCamMode.CarRelative:
                    if (_viewTarget == null) return;
                    Vector3 worldPos = _viewTarget.TransformPoint(_viewLocalPos);
                    Vector3 worldLook = _viewTarget.TransformPoint(_viewLocalLook);
                    camT.position = worldPos;
                    Vector3 dir = worldLook - worldPos;
                    camT.rotation = dir.sqrMagnitude > 1e-6f
                        ? Quaternion.LookRotation(dir, Vector3.up)
                        : _viewTarget.rotation;
                    break;

                case ViewCamMode.FixedWorldLookAtCar:
                    if (_viewTarget == null) return;
                    camT.position = _viewWorldPos;
                    Vector3 toCar = (_viewTarget.position + Vector3.up * 0.9f) - _viewWorldPos;
                    camT.rotation = toCar.sqrMagnitude > 1e-6f
                        ? Quaternion.LookRotation(toCar, Vector3.up)
                        : Quaternion.identity;
                    break;

                case ViewCamMode.CarUpwardAngle:
                    if (_viewTarget == null) return;
                    camT.position = _viewTarget.position + Vector3.up * 1.7f;
                    Vector3 flatFwd = _viewTarget.forward;
                    flatFwd.y = 0f;
                    if (flatFwd.sqrMagnitude < 1e-4f) flatFwd = Vector3.forward;
                    else flatFwd.Normalize();
                    camT.rotation = Quaternion.LookRotation(flatFwd, Vector3.up) * Quaternion.Euler(-8f, 35f, 0f);
                    break;

                case ViewCamMode.FixedWorldLookAtPoint:
                    camT.position = _viewWorldPos;
                    Vector3 toPt = _viewWorldLook - _viewWorldPos;
                    camT.rotation = toPt.sqrMagnitude > 1e-6f
                        ? Quaternion.LookRotation(toPt, Vector3.up)
                        : Quaternion.identity;
                    break;
            }

            _viewCam.fieldOfView = _viewFov;
            if (RealLook.Active)
                RealLook.UpdatePuddles(camT.position);
        }

        IEnumerator CaptureViewsAndPerf(GameDirector director, LevelDef level, int levelIndex, string prefix)
        {
            Camera cam = Camera.main;
            CarController playerCar = director != null ? director.PlayerCar : null;
            if (playerCar == null && RaceManager.Instance != null && RaceManager.Instance.PlayerProgress != null)
                playerCar = RaceManager.Instance.PlayerProgress.Car;

            if (cam == null || playerCar == null)
            {
                Debug.LogWarning("[AutoShot] Skipping -autoshotViews: missing Camera.main or PlayerCar.");
                yield break;
            }

            CameraFollow camFollow = cam.GetComponent<CameraFollow>();
            bool origFollowEnabled = camFollow != null && camFollow.enabled;
            float origFov = cam.fieldOfView;

            // Hide every active Canvas (the whole HUD canvas) for v1..v8, always restored in finally.
            var hiddenCanvases = new List<CanvasSnap>(8);
            Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < canvases.Length; i++)
            {
                if (canvases[i] != null && canvases[i].enabled)
                {
                    hiddenCanvases.Add(new CanvasSnap { Canvas = canvases[i], WasEnabled = true });
                    canvases[i].enabled = false;
                }
            }

            try
            {
                // v1 front three-quarter low
                yield return StartCoroutine(CaptureCarRelativeView(
                    cam, camFollow, origFollowEnabled, origFov, playerCar.transform,
                    new Vector3(2.6f, 1.0f, 5.2f), new Vector3(0f, 0.8f, 0.3f), 34f, prefix + "-v1.png"));

                // v2 driver close
                yield return StartCoroutine(CaptureCarRelativeView(
                    cam, camFollow, origFollowEnabled, origFov, playerCar.transform,
                    new Vector3(1.15f, 1.75f, 1.35f), new Vector3(0f, 1.45f, -0.5f), 38f, prefix + "-v2.png"));

                // v3 side
                yield return StartCoroutine(CaptureCarRelativeView(
                    cam, camFollow, origFollowEnabled, origFov, playerCar.transform,
                    new Vector3(6.0f, 1.0f, 0.2f), new Vector3(0f, 0.75f, 0f), 36f, prefix + "-v3.png"));

                // v4 rear three-quarter low
                yield return StartCoroutine(CaptureCarRelativeView(
                    cam, camFollow, origFollowEnabled, origFov, playerCar.transform,
                    new Vector3(-2.6f, 1.1f, -5.4f), new Vector3(0f, 0.8f, 0f), 38f, prefix + "-v4.png"));

                // v5 over the shoulder
                yield return StartCoroutine(CaptureCarRelativeView(
                    cam, camFollow, origFollowEnabled, origFov, playerCar.transform,
                    new Vector3(0.55f, 1.95f, -1.9f), new Vector3(0f, 1.2f, 3.0f), 60f, prefix + "-v5.png"));

                // v6 street from the kerb: fixed world camera 1.6 m above road edge, 14 m ahead, looking back at car
                yield return StartCoroutine(CaptureKerbView(
                    director, cam, camFollow, origFollowEnabled, origFov, playerCar, prefix + "-v6.png"));

                // v7 street upward: car pos + 1.7 m, looking 35 deg right and 8 deg up
                yield return StartCoroutine(CaptureUpwardView(
                    cam, camFollow, origFollowEnabled, origFov, playerCar.transform, prefix + "-v7.png"));

                // v8 puddle: fixed world camera 1.2 m high, 5 m before nearest puddle ahead, looking at it along road
                yield return StartCoroutine(CapturePuddleView(
                    director, cam, camFollow, origFollowEnabled, origFov, playerCar, prefix + "-v8.png"));
            }
            finally
            {
                _viewMode = ViewCamMode.None;
                _viewCam = null;
                _viewTarget = null;
                if (cam != null) cam.fieldOfView = origFov;
                if (camFollow != null) camFollow.enabled = origFollowEnabled;
                for (int i = 0; i < hiddenCanvases.Count; i++)
                {
                    if (hiddenCanvases[i].Canvas != null)
                        hiddenCanvases[i].Canvas.enabled = hiddenCanvases[i].WasEnabled;
                }
            }

            // Let normal camera & HUD settle for a frame, then run the 5-second uncapped speed log.
            yield return null;
            yield return StartCoroutine(RunPerfLog(SanitizeName(level.Name, levelIndex)));
        }

        IEnumerator CaptureCarRelativeView(
            Camera cam, CameraFollow camFollow, bool origFollowEnabled, float origFov,
            Transform carT, Vector3 localPos, Vector3 localLook, float fov, string fileName)
        {
            yield return StartCoroutine(WaitRealtime(ViewDriveGapSeconds));
            if (cam == null || carT == null) yield break;

            Vector3 chosenPos = localPos;
            if (Physics.CheckSphere(carT.TransformPoint(chosenPos), ViewWallCheckRadius, ~0, QueryTriggerInteraction.Ignore))
                chosenPos.x = -chosenPos.x;

            if (camFollow != null) camFollow.enabled = false;
            try
            {
                _viewCam = cam;
                _viewTarget = carT;
                _viewLocalPos = chosenPos;
                _viewLocalLook = localLook;
                _viewFov = fov;
                _viewMode = ViewCamMode.CarRelative;
                ApplyViewCamera();

                for (int f = 0; f < ViewPreCaptureFrames; f++)
                    yield return null;

                yield return StartCoroutine(CaptureShot(fileName));
            }
            finally
            {
                _viewMode = ViewCamMode.None;
                if (cam != null) cam.fieldOfView = origFov;
                if (camFollow != null) camFollow.enabled = origFollowEnabled;
            }
        }

        IEnumerator CaptureKerbView(
            GameDirector director, Camera cam, CameraFollow camFollow, bool origFollowEnabled, float origFov,
            CarController playerCar, string fileName)
        {
            yield return StartCoroutine(WaitRealtime(ViewDriveGapSeconds));
            if (cam == null || playerCar == null) yield break;

            Transform carT = playerCar.transform;
            Vector3 kerbPos;
            WaypointTrack wp = playerCar.TrackRef != null
                ? playerCar.TrackRef
                : (director != null && director.Track != null ? director.Track.Waypoints : null);

            if (wp != null && wp.Count > 4)
            {
                int idx = wp.NearestIndex(carT.position);
                int aheadIdx = AdvanceWaypointsByMetres(wp, idx, 14f);
                Vector3 center = wp.Point(aheadIdx);
                Vector3 right = wp.Right(aheadIdx);
                right.y = 0f;
                if (right.sqrMagnitude < 1e-4f) right = Vector3.right;
                else right.Normalize();

                float sideX = wp.Width * 0.5f;
                kerbPos = center + right * sideX + Vector3.up * 1.6f;
                if (Physics.CheckSphere(kerbPos, ViewWallCheckRadius, ~0, QueryTriggerInteraction.Ignore))
                    kerbPos = center - right * sideX + Vector3.up * 1.6f;
            }
            else
            {
                Vector3 flatFwd = carT.forward;
                flatFwd.y = 0f;
                if (flatFwd.sqrMagnitude < 1e-4f) flatFwd = Vector3.forward;
                else flatFwd.Normalize();
                Vector3 flatRight = Vector3.Cross(Vector3.up, flatFwd).normalized;
                float sideX = 7.0f;
                kerbPos = carT.position + flatFwd * 14f + flatRight * sideX + Vector3.up * 1.6f;
                if (Physics.CheckSphere(kerbPos, ViewWallCheckRadius, ~0, QueryTriggerInteraction.Ignore))
                    kerbPos = carT.position + flatFwd * 14f - flatRight * sideX + Vector3.up * 1.6f;
            }

            if (camFollow != null) camFollow.enabled = false;
            try
            {
                _viewCam = cam;
                _viewTarget = carT;
                _viewWorldPos = kerbPos;
                _viewFov = 40f;
                _viewMode = ViewCamMode.FixedWorldLookAtCar;
                ApplyViewCamera();

                for (int f = 0; f < ViewPreCaptureFrames; f++)
                    yield return null;

                yield return StartCoroutine(CaptureShot(fileName));
            }
            finally
            {
                _viewMode = ViewCamMode.None;
                if (cam != null) cam.fieldOfView = origFov;
                if (camFollow != null) camFollow.enabled = origFollowEnabled;
            }
        }

        IEnumerator CaptureUpwardView(
            Camera cam, CameraFollow camFollow, bool origFollowEnabled, float origFov,
            Transform carT, string fileName)
        {
            yield return StartCoroutine(WaitRealtime(ViewDriveGapSeconds));
            if (cam == null || carT == null) yield break;

            if (camFollow != null) camFollow.enabled = false;
            try
            {
                _viewCam = cam;
                _viewTarget = carT;
                _viewFov = 62f;
                _viewMode = ViewCamMode.CarUpwardAngle;
                ApplyViewCamera();

                for (int f = 0; f < ViewPreCaptureFrames; f++)
                    yield return null;

                yield return StartCoroutine(CaptureShot(fileName));
            }
            finally
            {
                _viewMode = ViewCamMode.None;
                if (cam != null) cam.fieldOfView = origFov;
                if (camFollow != null) camFollow.enabled = origFollowEnabled;
            }
        }

        IEnumerator CapturePuddleView(
            GameDirector director, Camera cam, CameraFollow camFollow, bool origFollowEnabled, float origFov,
            CarController playerCar, string fileName)
        {
            if (!RealLook.Active || cam == null || playerCar == null)
                yield break;

            WaypointTrack wp = playerCar.TrackRef != null
                ? playerCar.TrackRef
                : (director != null && director.Track != null ? director.Track.Waypoints : null);

            yield return StartCoroutine(WaitRealtime(ViewDriveGapSeconds));
            if (cam == null || playerCar == null) yield break;

            Vector3 camPos;
            Vector3 puddleCenter;
            if (!TryFindClearPuddleViewAhead(wp, playerCar.transform.position, out camPos, out puddleCenter))
            {
                Debug.Log("[AutoShot] Skipping v8: no puddle with a clear 5 m sightline found ahead via RealLook.PuddleAt.");
                yield break;
            }

            if (camFollow != null) camFollow.enabled = false;
            try
            {
                _viewCam = cam;
                _viewTarget = null;
                _viewWorldPos = camPos;
                _viewWorldLook = puddleCenter;
                _viewFov = 50f;
                _viewMode = ViewCamMode.FixedWorldLookAtPoint;
                ApplyViewCamera();

                for (int f = 0; f < ViewPreCaptureFrames; f++)
                    yield return null;

                yield return StartCoroutine(CaptureShot(fileName));
            }
            finally
            {
                _viewMode = ViewCamMode.None;
                if (cam != null) cam.fieldOfView = origFov;
                if (camFollow != null) camFollow.enabled = origFollowEnabled;
            }
        }

        /// <summary>
        /// Scans forward along <paramref name="wp"/> using <see cref="RealLook.PuddleAt"/> (public API only)
        /// and picks the first puddle whose 5 m camera-to-puddle line of sight is free of walls, cars and
        /// colliderless <see cref="RealStreet"/> loose market props (baskets, stools, crates).
        /// </summary>
        static bool TryFindClearPuddleViewAhead(
            WaypointTrack wp, Vector3 carPos, out Vector3 outCamPos, out Vector3 outPuddleCenter)
        {
            outCamPos = Vector3.zero;
            outPuddleCenter = Vector3.zero;

            if (!RealLook.Active || wp == null || wp.Count < 4) return false;

            RealStreet street = FindFirstObjectByType<RealStreet>();
            MeshRenderer[] streetRenderers = street != null
                ? street.GetComponentsInChildren<MeshRenderer>(false)
                : null;

            int startIdx = wp.NearestIndex(carPos);
            float halfW = Mathf.Max(2f, wp.Width * 0.5f);
            const int lateralSamples = 11;
            var testedPuddles = new HashSet<int>();

            for (int step = 1; step <= wp.Count; step++)
            {
                int wpA = wp.Wrap(startIdx + step);
                int wpB = wp.Wrap(startIdx + step + 1);
                Vector3 pA = wp.Point(wpA);
                Vector3 pB = wp.Point(wpB);
                Vector3 rA = wp.Right(wpA);
                rA.y = 0f;
                if (rA.sqrMagnitude < 1e-4f) rA = Vector3.right;
                else rA.Normalize();

                for (int sub = 0; sub < 2; sub++)
                {
                    Vector3 basePt = sub == 0 ? pA : (pA + pB) * 0.5f;
                    for (int lane = 0; lane < lateralSamples; lane++)
                    {
                        float frac = ((lane / (float)(lateralSamples - 1)) * 2f - 1f) * 0.92f;
                        Vector3 probe = basePt + rA * (frac * halfW);
                        int pIdx;
                        float depth;
                        if (!RealLook.PuddleAt(probe, out pIdx, out depth)) continue;
                        if (!testedPuddles.Add(pIdx)) continue;

                        // Refine puddle centre to peak depth01 (1.0 at exact centre).
                        Vector3 center = probe;
                        float bestDepth = depth;
                        RefinePuddleCenter(pIdx, center, 3.0f, 0.75f, ref center, ref bestDepth);
                        RefinePuddleCenter(pIdx, center, 0.75f, 0.25f, ref center, ref bestDepth);

                        int centerWp = wp.NearestIndex(center, wpA, 12);
                        Vector3 roadBase = wp.Point(centerWp);
                        Vector3 roadFwd = wp.Forward(centerWp);
                        roadFwd.y = 0f;
                        if (roadFwd.sqrMagnitude < 1e-4f) roadFwd = Vector3.forward;
                        else roadFwd.Normalize();
                        Vector3 roadRight = wp.Right(centerWp);
                        roadRight.y = 0f;
                        if (roadRight.sqrMagnitude < 1e-4f) roadRight = Vector3.Cross(Vector3.up, roadFwd).normalized;
                        else roadRight.Normalize();

                        Vector3 camPos = center - roadFwd * 5.0f;
                        camPos.y = center.y + 1.2f;
                        if (Physics.CheckSphere(camPos, ViewWallCheckRadius, ~0, QueryTriggerInteraction.Ignore))
                        {
                            Vector3 baseBack = roadBase - roadFwd * 5.0f;
                            float lat = Vector3.Dot(camPos - baseBack, roadRight);
                            camPos -= roadRight * (2f * lat);
                            if (Physics.CheckSphere(camPos, ViewWallCheckRadius, ~0, QueryTriggerInteraction.Ignore))
                                continue;
                        }

                        if (!IsPuddleSightlineClear(camPos, center, streetRenderers))
                            continue;

                        outCamPos = camPos;
                        outPuddleCenter = center;
                        return true;
                    }
                }
            }

            return false;
        }

        static bool IsPuddleSightlineClear(Vector3 camPos, Vector3 puddleCenter, MeshRenderer[] streetRenderers)
        {
            Vector3 target = puddleCenter + Vector3.up * 0.15f;
            Vector3 seg = target - camPos;
            float dist = seg.magnitude;
            if (dist < 0.5f) return false;
            Vector3 dir = seg / dist;

            // 1. Check solid colliders (walls, barriers, obstacles, vehicles) along the 5 m corridor.
            float castDist = Mathf.Max(0.25f, dist - 0.35f);
            RaycastHit[] hits = Physics.SphereCastAll(
                camPos, 0.35f, dir, castDist, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i].collider;
                if (col == null || IsRoadOrGroundCollider(col)) continue;
                return false;
            }

            // 2. Check colliderless RealStreet loose props (baskets, stools, crates, pots, pigeons).
            if (streetRenderers != null)
            {
                Vector3 segFlat = puddleCenter - camPos;
                float segLenSq = segFlat.sqrMagnitude;
                float clearSq = PuddleSightClearRadius * PuddleSightClearRadius;
                for (int i = 0; i < streetRenderers.Length; i++)
                {
                    MeshRenderer mr = streetRenderers[i];
                    if (mr == null || !mr.enabled || !mr.gameObject.activeInHierarchy) continue;
                    Bounds b = mr.bounds;
                    if (b.size.sqrMagnitude < 1e-6f) continue;

                    float u = segLenSq > 1e-5f ? Vector3.Dot(b.center - camPos, segFlat) / segLenSq : 0f;
                    if (u < -0.15f || u > 1.10f) continue;

                    Vector3 closestOnSeg = camPos + segFlat * Mathf.Clamp01(u);
                    Vector3 closestOnBox = b.ClosestPoint(closestOnSeg);
                    if ((closestOnBox - closestOnSeg).sqrMagnitude < clearSq)
                        return false;
                }
            }

            return true;
        }

        static bool IsRoadOrGroundCollider(Collider col)
        {
            if (col == null) return false;
            if (col.TryGetComponent(out OffRoadSurface _)) return true;
            string n = col.gameObject.name;
            if (n == "Road" || n == "Ground" || n == "Floor" || n == "DirtPath"
                || n == "Shoulder_L" || n == "Shoulder_R")
                return true;
            Transform p = col.transform.parent;
            if (p != null)
            {
                string pn = p.name;
                if (pn == "Surfaces" || pn == "Shortcut" || pn == "Ramp")
                    return true;
            }
            return false;
        }

        static void RefinePuddleCenter(
            int targetIdx, Vector3 origin, float halfSpan, float step,
            ref Vector3 bestPos, ref float bestDepth)
        {
            for (float dx = -halfSpan; dx <= halfSpan + 0.001f; dx += step)
            {
                for (float dz = -halfSpan; dz <= halfSpan + 0.001f; dz += step)
                {
                    Vector3 probe = new Vector3(origin.x + dx, origin.y, origin.z + dz);
                    int idx;
                    float depth;
                    if (RealLook.PuddleAt(probe, out idx, out depth) && idx == targetIdx && depth > bestDepth)
                    {
                        bestDepth = depth;
                        bestPos = probe;
                    }
                }
            }
        }

        static int AdvanceWaypointsByMetres(WaypointTrack wp, int startIdx, float metres)
        {
            float accum = 0f;
            int cur = startIdx;
            int limit = Mathf.Min(wp.Count, 64);
            for (int i = 0; i < limit; i++)
            {
                int next = wp.Wrap(cur + 1);
                accum += Vector3.Distance(wp.Point(cur), wp.Point(next));
                cur = next;
                if (accum >= metres) break;
            }
            return cur;
        }

        IEnumerator RunPerfLog(string levelName)
        {
            int oldTargetFps = Application.targetFrameRate;
            int oldVSync = QualitySettings.vSyncCount;
            int oldW = UnityEngine.Screen.width;
            int oldH = UnityEngine.Screen.height;
            FullScreenMode oldMode = UnityEngine.Screen.fullScreenMode;
            bool changedRes = false;

            ProfilerRecorder recCpuMain = default(ProfilerRecorder);
            ProfilerRecorder recCpuRender = default(ProfilerRecorder);
            ProfilerRecorder recGpu = default(ProfilerRecorder);
            ProfilerRecorder recDrawCalls = default(ProfilerRecorder);
            ProfilerRecorder recTotalDraws = default(ProfilerRecorder);
            ProfilerRecorder recBatches = default(ProfilerRecorder);
            ProfilerRecorder recSrpBatches = default(ProfilerRecorder);
            ProfilerRecorder recSetPass = default(ProfilerRecorder);
            ProfilerRecorder recTris = default(ProfilerRecorder);
            ProfilerRecorder recVerts = default(ProfilerRecorder);
            ProfilerRecorder recTexMem = default(ProfilerRecorder);

            try
            {
                if (_perfWidth > 0 && _perfHeight > 0 && (_perfWidth != oldW || _perfHeight != oldH))
                {
                    UnityEngine.Screen.SetResolution(_perfWidth, _perfHeight, oldMode);
                    changedRes = true;
                    for (int f = 0; f < PerfResSettleFrames; f++)
                        yield return null;
                }

                Application.targetFrameRate = -1;
                QualitySettings.vSyncCount = 0;

                recCpuMain = StartFirstValidRecorder("CPU Main Thread Frame Time", ProfilerCategory.Internal, ProfilerCategory.Scripts);
                recCpuRender = StartFirstValidRecorder("CPU Render Thread Frame Time", ProfilerCategory.Internal, ProfilerCategory.Render);
                recGpu = StartFirstValidRecorder("GPU Frame Time", ProfilerCategory.Internal, ProfilerCategory.Render);

                recDrawCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
                recTotalDraws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Total Draw Calls Count");
                recBatches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
                recSrpBatches = StartFirstValidRecorder(ProfilerCategory.Render, "SRP Batches Count", "SRP Batcher Batches Count", "SRP Batch");
                recSetPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
                recTris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
                recVerts = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Vertices Count");
                recTexMem = StartFirstValidRecorder("Texture Memory", ProfilerCategory.Memory, ProfilerCategory.Render);

                var ftBuf = new FrameTiming[1];
                ulong lastFtComplete = 0ul;

                // Warm up two frames after lifting caps and prime FrameTimingManager.
                FrameTimingManager.CaptureFrameTimings();
                yield return null;
                FrameTimingManager.CaptureFrameTimings();
                yield return null;

                var frameMs = new List<float>(600);
                var ftCpuMain = new List<float>(600);
                var ftCpuRender = new List<float>(600);
                var ftGpu = new List<float>(600);
                var prCpuMain = new List<float>(600);
                var prCpuRender = new List<float>(600);
                var prGpu = new List<float>(600);

                double drawCallsSum = 0.0; int drawCallsCount = 0;
                double totalDrawsSum = 0.0; int totalDrawsCount = 0;
                double batchesSum = 0.0; int batchesCount = 0;
                double srpBatchesSum = 0.0; int srpBatchesCount = 0;
                double setPassSum = 0.0; int setPassCount = 0;
                double trisSum = 0.0; int trisCount = 0;
                double vertsSum = 0.0; int vertsCount = 0;
                double texRecSum = 0.0; int texRecCount = 0;
                double gfxDriverSum = 0.0; int gfxDriverCount = 0;
                double heapSum = 0.0; int heapCount = 0;

                float startTime = Time.realtimeSinceStartup;
                float prevTime = startTime;
                float deadline = startTime + PerfSampleSeconds;

                while (Time.realtimeSinceStartup < deadline)
                {
                    yield return null;
                    float now = Time.realtimeSinceStartup;
                    float dtMs = (now - prevTime) * 1000f;
                    prevTime = now;
                    if (dtMs > 0f) frameMs.Add(dtMs);

                    FrameTimingManager.CaptureFrameTimings();
                    if (FrameTimingManager.GetLatestTimings(1u, ftBuf) > 0u)
                    {
                        FrameTiming ft = ftBuf[0];
                        if (ft.cpuTimeFrameComplete == 0ul || ft.cpuTimeFrameComplete != lastFtComplete)
                        {
                            if (ft.cpuTimeFrameComplete != 0ul) lastFtComplete = ft.cpuTimeFrameComplete;
                            if (ft.cpuMainThreadFrameTime > 0.0) ftCpuMain.Add((float)ft.cpuMainThreadFrameTime);
                            if (ft.cpuRenderThreadFrameTime > 0.0) ftCpuRender.Add((float)ft.cpuRenderThreadFrameTime);
                            if (ft.gpuFrameTime > 0.0) ftGpu.Add((float)ft.gpuFrameTime);
                        }
                    }

                    SampleRecorderMs(recCpuMain, prCpuMain);
                    SampleRecorderMs(recCpuRender, prCpuRender);
                    SampleRecorderMs(recGpu, prGpu);

                    SampleRecorderLong(recDrawCalls, ref drawCallsSum, ref drawCallsCount);
                    SampleRecorderLong(recTotalDraws, ref totalDrawsSum, ref totalDrawsCount);
                    SampleRecorderLong(recBatches, ref batchesSum, ref batchesCount);
                    SampleRecorderLong(recSrpBatches, ref srpBatchesSum, ref srpBatchesCount);
                    SampleRecorderLong(recSetPass, ref setPassSum, ref setPassCount);
                    SampleRecorderLong(recTris, ref trisSum, ref trisCount);
                    SampleRecorderLong(recVerts, ref vertsSum, ref vertsCount);

                    if (recTexMem.Valid && recTexMem.Count > 0 && recTexMem.LastValue > 0L)
                    {
                        texRecSum += recTexMem.LastValue;
                        texRecCount++;
                    }
                    long gfxBytes = Profiler.GetAllocatedMemoryForGraphicsDriver();
                    if (gfxBytes > 0L) { gfxDriverSum += gfxBytes; gfxDriverCount++; }
                    long heapBytes = Profiler.GetTotalAllocatedMemoryLong();
                    if (heapBytes > 0L) { heapSum += heapBytes; heapCount++; }
                }

                float frameAvg, frameP95;
                ComputeAvgAndP95(frameMs, out frameAvg, out frameP95);

                float cpuMainAvg, cpuMainP95;
                ComputeAvgAndP95(ftCpuMain.Count > 0 ? ftCpuMain : prCpuMain, out cpuMainAvg, out cpuMainP95);

                float cpuRenderAvg, cpuRenderP95;
                ComputeAvgAndP95(ftCpuRender.Count > 0 ? ftCpuRender : prCpuRender, out cpuRenderAvg, out cpuRenderP95);

                float gpuAvg, gpuP95;
                ComputeAvgAndP95(ftGpu.Count > 0 ? ftGpu : prGpu, out gpuAvg, out gpuP95);

                long drawCallsAvg = drawCallsCount > 0 ? (long)Math.Round(drawCallsSum / drawCallsCount) : -1L;
                long totalDrawsAvg = totalDrawsCount > 0 ? (long)Math.Round(totalDrawsSum / totalDrawsCount) : -1L;
                long batchesAvg = batchesCount > 0 ? (long)Math.Round(batchesSum / batchesCount) : -1L;
                long srpBatchesAvg = srpBatchesCount > 0 ? (long)Math.Round(srpBatchesSum / srpBatchesCount) : -1L;
                long setPassAvg = setPassCount > 0 ? (long)Math.Round(setPassSum / setPassCount) : -1L;
                long trisAvg = trisCount > 0 ? (long)Math.Round(trisSum / trisCount) : -1L;
                long vertsAvg = vertsCount > 0 ? (long)Math.Round(vertsSum / vertsCount) : -1L;

                long drawsAvg = -1L;
                if (drawCallsAvg > 0L) drawsAvg = drawCallsAvg;
                else if (totalDrawsAvg > 0L) drawsAvg = totalDrawsAvg;
                else if (batchesAvg > 0L) drawsAvg = batchesAvg;
                else if (drawCallsAvg >= 0L) drawsAvg = drawCallsAvg;
                else if (totalDrawsAvg >= 0L) drawsAvg = totalDrawsAvg;
                else if (batchesAvg >= 0L) drawsAvg = batchesAvg;

                const double invMb = 1.0 / (1024.0 * 1024.0);
                double texMb = texRecCount > 0
                    ? (texRecSum / texRecCount) * invMb
                    : (gfxDriverCount > 0 ? (gfxDriverSum / gfxDriverCount) * invMb : -1.0);
                double heapMb = heapCount > 0 ? (heapSum / heapCount) * invMb : -1.0;

                CultureInfo inv = CultureInfo.InvariantCulture;
                var sb = new StringBuilder(256);
                sb.Append("[AutoShot] PERF level=").Append(levelName);
                sb.Append(" tier=").Append(_lookTier);
                sb.Append(" real=").Append(RealLook.Active);
                sb.Append(" res=").Append(UnityEngine.Screen.width).Append('x').Append(UnityEngine.Screen.height);
                sb.Append(" frameMsAvg=").Append(FormatMs(frameAvg, inv));
                sb.Append(" frameMsP95=").Append(FormatMs(frameP95, inv));
                sb.Append(" cpuMainAvg=").Append(FormatMs(cpuMainAvg, inv));
                sb.Append(" cpuMainP95=").Append(FormatMs(cpuMainP95, inv));
                sb.Append(" cpuRenderAvg=").Append(FormatMs(cpuRenderAvg, inv));
                sb.Append(" cpuRenderP95=").Append(FormatMs(cpuRenderP95, inv));
                sb.Append(" gpuAvg=").Append(FormatMs(gpuAvg, inv));
                sb.Append(" gpuP95=").Append(FormatMs(gpuP95, inv));
                sb.Append(" draws=").Append(drawsAvg);
                sb.Append(" setpass=").Append(setPassAvg);
                sb.Append(" tris=").Append(trisAvg);
                sb.Append(" verts=").Append(vertsAvg);
                if (batchesAvg >= 0L) sb.Append(" batches=").Append(batchesAvg);
                if (srpBatchesAvg >= 0L) sb.Append(" srpBatches=").Append(srpBatchesAvg);
                sb.Append(" texMB=").Append(texMb >= 0.0 ? texMb.ToString("F1", inv) : "-1");
                sb.Append(" heapMB=").Append(heapMb >= 0.0 ? heapMb.ToString("F1", inv) : "-1");
                Debug.Log(sb.ToString());
            }
            finally
            {
                DisposeRecorder(ref recCpuMain);
                DisposeRecorder(ref recCpuRender);
                DisposeRecorder(ref recGpu);
                DisposeRecorder(ref recDrawCalls);
                DisposeRecorder(ref recTotalDraws);
                DisposeRecorder(ref recBatches);
                DisposeRecorder(ref recSrpBatches);
                DisposeRecorder(ref recSetPass);
                DisposeRecorder(ref recTris);
                DisposeRecorder(ref recVerts);
                DisposeRecorder(ref recTexMem);
                Application.targetFrameRate = oldTargetFps;
                QualitySettings.vSyncCount = oldVSync;
                if (changedRes)
                    UnityEngine.Screen.SetResolution(oldW, oldH, oldMode);
            }

            if (changedRes)
            {
                yield return null;
                yield return null;
            }
        }

        static ProfilerRecorder StartFirstValidRecorder(string statName, ProfilerCategory primary, ProfilerCategory secondary)
        {
            ProfilerRecorder rec = ProfilerRecorder.StartNew(primary, statName);
            if (rec.Valid) return rec;
            rec = ProfilerRecorder.StartNew(secondary, statName);
            return rec;
        }

        static ProfilerRecorder StartFirstValidRecorder(ProfilerCategory category, string nameA, string nameB, string nameC)
        {
            ProfilerRecorder rec = ProfilerRecorder.StartNew(category, nameA);
            if (rec.Valid) return rec;
            rec = ProfilerRecorder.StartNew(category, nameB);
            if (rec.Valid) return rec;
            return ProfilerRecorder.StartNew(category, nameC);
        }

        static void DisposeRecorder(ref ProfilerRecorder rec)
        {
            if (rec.Valid) rec.Dispose();
        }

        static void SampleRecorderMs(ProfilerRecorder rec, List<float> dst)
        {
            if (!rec.Valid || rec.Count <= 0) return;
            long raw = rec.LastValue;
            if (raw <= 0L) return;
            float ms = rec.UnitType == ProfilerMarkerDataUnit.TimeNanoseconds
                ? (float)(raw * 1e-6)
                : (float)raw;
            if (ms > 0f) dst.Add(ms);
        }

        static void SampleRecorderLong(ProfilerRecorder rec, ref double sum, ref int count)
        {
            if (!rec.Valid || rec.Count <= 0) return;
            sum += rec.LastValue;
            count++;
        }

        static void ComputeAvgAndP95(List<float> samples, out float avg, out float p95)
        {
            if (samples == null || samples.Count == 0)
            {
                avg = -1f;
                p95 = -1f;
                return;
            }
            double sum = 0.0;
            for (int i = 0; i < samples.Count; i++) sum += samples[i];
            avg = (float)(sum / samples.Count);
            samples.Sort();
            int p95Idx = Mathf.Clamp(Mathf.CeilToInt(samples.Count * 0.95f) - 1, 0, samples.Count - 1);
            p95 = samples[p95Idx];
        }

        static string FormatMs(float ms, CultureInfo inv)
        {
            return ms >= 0f ? ms.ToString("F2", inv) : "-1";
        }

        static bool TryParseResolution(string text, out int width, out int height)
        {
            width = 0;
            height = 0;
            if (string.IsNullOrEmpty(text)) return false;
            string s = text.Trim();
            int sep = s.IndexOf('x');
            if (sep < 0) sep = s.IndexOf('X');
            if (sep <= 0 || sep >= s.Length - 1) return false;

            int w, h;
            if (!int.TryParse(s.Substring(0, sep), out w) || !int.TryParse(s.Substring(sep + 1), out h))
                return false;
            if (w < 64 || w > 16384 || h < 64 || h > 16384)
                return false;

            width = w;
            height = h;
            return true;
        }

        /// <summary>Grants and fires each race power-up on the player car and captures its effect twice.</summary>
        IEnumerator PowerupShowcase(string prefix)
        {
            for (int t = 0; t < ShowcaseTypes.Length; t++)
            {
                var rm = RaceManager.Instance;
                if (rm == null || rm.PlayerProgress == null || rm.State != RaceState.Racing) yield break;
                var user = rm.PlayerProgress.GetComponent<PowerUpUser>();
                if (user == null) yield break;
                PowerUpType type = ShowcaseTypes[t];
                user.Grant(type);
                user.TryUse();
                Debug.Log("[AutoShot] Power-up " + type);
                yield return StartCoroutine(WaitRealtime(0.35f));
                yield return StartCoroutine(CaptureShot(prefix + "-pu-" + type + "-a.png"));
                yield return StartCoroutine(WaitRealtime(0.8f));
                yield return StartCoroutine(CaptureShot(prefix + "-pu-" + type + "-b.png"));
                yield return StartCoroutine(WaitRealtime(1.2f));
            }
        }

        IEnumerator CaptureShot(string fileName)
        {
            string fullPath = Path.GetFullPath(Path.Combine(_outDir, fileName));
            if (File.Exists(fullPath))
            {
                try { File.Delete(fullPath); }
                catch (Exception) { }
            }

            // Issue CaptureScreenshot BEFORE WaitForEndOfFrame so Unity captures this frame
            // rather than deferring the async write to a subsequent frame.
            ScreenCapture.CaptureScreenshot(fullPath);
            yield return new WaitForEndOfFrame();

            float deadline = Time.realtimeSinceStartup + FileFlushTimeoutSeconds;
            bool ready = false;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (IsFileReady(fullPath))
                {
                    ready = true;
                    break;
                }
                yield return null;
            }

            // Fallback: if Unity's async CaptureScreenshot did not flush in time (e.g. on the
            // final shot right before quit), capture synchronously at end-of-frame and write now.
            if (!ready)
            {
                Debug.LogWarning("[AutoShot] Async CaptureScreenshot timed out for " + fileName + "; falling back to synchronous readback.");
                yield return new WaitForEndOfFrame();
                Texture2D tex = ScreenCapture.CaptureScreenshotAsTexture();
                if (tex != null)
                {
                    try
                    {
                        byte[] png = tex.EncodeToPNG();
                        if (png != null && png.Length > 0)
                        {
                            File.WriteAllBytes(fullPath, png);
                            ready = IsFileReady(fullPath);
                        }
                    }
                    catch (Exception e)
                    {
                        Debug.LogError("[AutoShot] Synchronous screenshot write failed for " + fullPath + ": " + e.Message);
                    }
                    finally
                    {
                        Destroy(tex);
                    }
                }
            }

            if (ready)
                Debug.Log("[AutoShot] Wrote " + fullPath);
            else
                Debug.LogWarning("[AutoShot] Screenshot file did not complete before timeout: " + fullPath);
        }

        static bool IsFileReady(string path)
        {
            if (!File.Exists(path)) return false;
            try
            {
                var info = new FileInfo(path);
                if (info.Length < PngSignature.Length + PngIendChunk.Length) return false;
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
                {
                    if (stream.Length < PngSignature.Length + PngIendChunk.Length) return false;
                    if (!ReadExact(stream, PngHeaderBuf, PngHeaderBuf.Length)) return false;
                    for (int i = 0; i < PngSignature.Length; i++)
                        if (PngHeaderBuf[i] != PngSignature[i]) return false;

                    stream.Seek(-PngTrailerBuf.Length, SeekOrigin.End);
                    if (!ReadExact(stream, PngTrailerBuf, PngTrailerBuf.Length)) return false;
                    for (int i = 0; i < PngIendChunk.Length; i++)
                        if (PngTrailerBuf[i] != PngIendChunk[i]) return false;

                    return true;
                }
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }

        static bool ReadExact(Stream stream, byte[] buffer, int count)
        {
            int offset = 0;
            while (offset < count)
            {
                int read = stream.Read(buffer, offset, count - offset);
                if (read <= 0) return false;
                offset += read;
            }
            return true;
        }

        static void SelectLevelForShot(GameDirector director, int index)
        {
            if (Levels.IsUnlocked(index))
            {
                director.SelectLevel(index);
                return;
            }

            // Locked campaign levels are skipped by GameDirector.SelectLevel, and AutoShot must
            // never write PlayerPrefs. Mirror SelectLevel's three steps via reflection.
            var prop = typeof(GameDirector).GetProperty(
                "CurrentLevel",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var setter = prop != null ? prop.GetSetMethod(true) : null;
            if (setter != null)
                setter.Invoke(director, new object[] { index });
            else
                Debug.LogError("[AutoShot] Could not set GameDirector.CurrentLevel.");

            director.Laps = Levels.All[index].Laps;

            var rebuild = typeof(GameDirector).GetMethod(
                "RebuildTrack",
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (rebuild != null)
                rebuild.Invoke(director, null);
            else
                Debug.LogError("[AutoShot] Could not invoke GameDirector.RebuildTrack.");
        }

        static void SelectCaptureQuality()
        {
            string profile = HasFlag("-pcFps") || HasFlag("-pcAudit") ? "PC" : MobileQualityName;
            string[] names = QualitySettings.names;
            int qualityIndex = -1;
            if (names != null)
            {
                for (int i = 0; i < names.Length; i++)
                {
                    if (string.Equals(names[i], profile, StringComparison.Ordinal))
                    {
                        qualityIndex = i;
                        break;
                    }
                }
            }

            if (qualityIndex >= 0)
            {
                if (QualitySettings.GetQualityLevel() != qualityIndex)
                    QualitySettings.SetQualityLevel(qualityIndex, true);
            }
            else
            {
                Debug.LogWarning("[AutoShot] Quality level '" + profile + "' not found; available=["
                    + (names != null ? string.Join(",", names) : "") + "]");
            }

            int active = QualitySettings.GetQualityLevel();
            string activeName = (names != null && active >= 0 && active < names.Length) ? names[active] : active.ToString();
            RenderPipelineAsset rp = GraphicsSettings.currentRenderPipeline;
            Debug.Log("[AutoShot] Quality=" + activeName + " Pipeline=" + (rp != null ? rp.name : "<none>"));
        }

        static List<int> ResolveLevels(string levelsArg)
        {
            var result = new List<int>();
            if (!string.IsNullOrEmpty(levelsArg))
            {
                string[] parts = levelsArg.Split(',');
                for (int i = 0; i < parts.Length; i++)
                {
                    int idx;
                    if (int.TryParse(parts[i].Trim(), out idx) && idx >= 0 && idx < Levels.All.Length)
                        result.Add(idx);
                    else
                        Debug.LogWarning("[AutoShot] Ignoring invalid level index: '" + parts[i] + "'");
                }
                if (result.Count > 0) return result;
            }

            for (int t = 0; t < DefaultThemes.Length; t++)
            {
                int idx = FindFirstNonBattleLevel(DefaultThemes[t]);
                if (idx >= 0)
                    result.Add(idx);
                else
                    Debug.LogWarning("[AutoShot] No non-battle level found for theme " + DefaultThemes[t]);
            }

            return result;
        }

        static int FindFirstNonBattleLevel(TrackTheme theme)
        {
            for (int i = 0; i < Levels.All.Length; i++)
            {
                var level = Levels.All[i];
                if (level.Battle) continue;
                var def = level.MakeDef();
                if (def != null && def.Theme == theme)
                    return i;
            }
            return -1;
        }

        static string SanitizeName(string name, int fallbackIndex)
        {
            if (string.IsNullOrEmpty(name)) return "Level" + fallbackIndex;
            var sb = new StringBuilder(name.Length);
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if (char.IsLetterOrDigit(c) || c == '-' || c == '_')
                    sb.Append(c);
            }
            return sb.Length > 0 ? sb.ToString() : "Level" + fallbackIndex;
        }

        static bool TryGetArg(string flag, out string value)
        {
            value = null;
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase))
                {
                    string next = args[i + 1];
                    if (!string.IsNullOrEmpty(next) && !next.StartsWith("-", StringComparison.Ordinal))
                    {
                        value = next;
                        return true;
                    }
                }
            }
            return false;
        }

        void QuitNow()
        {
            if (_quitting) return;
            _quitting = true;

            RestorePrefSnapshot();
            Active = false;
            SuppressSaves = false;
            LookSettings.Override = null;
            LookSettings.LevelOverride = null;
            PhysicsSettings.TyreModelOverride = null;

            Debug.Log("[AutoShot] Quitting.");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
#endif
    }
}
