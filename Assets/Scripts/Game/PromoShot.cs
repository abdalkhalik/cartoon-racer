#if UNITY_STANDALONE || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Scripting;

namespace CartoonRacer
{
    /// <summary>
    /// Unattended promo capture runner activated only when "-promo &lt;folder&gt;" is present on
    /// the command line. Reads a JSON shot plan ("-promoPlan &lt;plan.json&gt;"), runs deterministic
    /// fixed-timestep races under Mobile quality + LookTier.Best without ever writing PlayerPrefs,
    /// records video frames + AudioRenderer WAV or PNG stills, writes promo.json, then quits.
    /// </summary>
    public class PromoShot : MonoBehaviour
    {
        const string ArgFolder = "-promo";
        const string ArgPlan = "-promoPlan";
        const string ArgAutoShot = "-autoshot";
        const string MobileQualityName = "Mobile";

        const int DefaultFps = 30;
        const int TargetVideoWidth = 1920;
        const int TargetVideoHeight = 1080;
        const int VideoJpgQuality = 95;
        const float OrbitDegPerSecond = 12f;
        const float CountdownGameTimeoutSeconds = 20f;
        const float SafetyTimeoutSeconds = 600f; // 10 minutes of real time

        const float UnsetFloat = -9999f;
        const float UnsetThreshold = -999f;

        /// <summary>True only while a "-promo" run is active.</summary>
        public static bool Active { get; private set; }

        static string _pendingOutDir;
        static string _pendingPlanPath;

        [Serializable]
        [Preserve]
        public class PromoPlan
        {
            public int fps = DefaultFps;
            public PromoShotSpec[] shots;
        }

        [Serializable]
        [Preserve]
        public class PromoShotSpec
        {
            public string name = "";
            public string level = "";
            public float from = 6f;
            public float seconds = 3f;
            public string mode = "video";
            public float[] times;
            public string camera = "game";
            public float distance = UnsetFloat;
            public float height = UnsetFloat;
            public float angle = UnsetFloat;
            public float fov = UnsetFloat;
            public string hud = "none";
            public string powerup = "";
            public float powerupAt = UnsetFloat;
            public bool pack = false;
            public int seed = 1;
        }

        [Serializable]
        [Preserve]
        public class PromoReport
        {
            public int fps;
            public bool ok;
            public string error = "";
            public List<PromoShotReport> shots = new List<PromoShotReport>();
        }

        [Serializable]
        [Preserve]
        public class PromoShotReport
        {
            public string name = "";
            public string mode = "";
            public string level = "";
            public bool ok;
            public int frames;
            public int playerPosition;
            public List<string> files = new List<string>();
            public List<string> warnings = new List<string>();
        }

        enum CameraMode { Game, Chase, Low, Side, Front, Orbit }
        enum HudMode { None, Race, Full }

        struct RivalBaseStats
        {
            public CarController Car;
            public AICarController Ai;
            public RacerProgress Progress;
            public float BaseTopSpeed;
            public float BaseSpeedScale;
            public float CurrentMult;
        }

        string _outDir;
        string _planPath;
        int _fps = DefaultFps;
        bool _quitting;
        bool _timedOut;
        float _safetyDeadline;
        Coroutine _safetyRoutine;

        PromoReport _report;
        PromoShotReport _currentShotReport;
        WavAudioCapture _activeAudio;

        // Race reuse state
        bool _raceActive;
        int _activeLevelIndex = -1;
        int _activeSeed;
        readonly List<RivalBaseStats> _rivalStats = new List<RivalBaseStats>();
        bool _packActive;

        // Camera takeover state
        Camera _mainCam;
        CameraFollow _cameraFollow;
        float _savedFov = 62f;
        bool _promoCamActive;
        bool _promoCamInitialized;
        CameraMode _promoCamMode;
        float _promoCamDist;
        float _promoCamHeight;
        float _promoCamAngle;
        float _promoCamFov;
        bool _orbitAdvancing;
        float _orbitElapsed;
        Vector3 _camSmoothPos;
        Vector3 _camPosVel;
        Vector3 _camSmoothLook;
        Vector3 _camLookVel;
        float _camArmFraction = 1f;

        readonly RaycastHit[] _camCastHits = new RaycastHit[24];
        readonly RaycastHit[] _groundCastHits = new RaycastHit[16];
        readonly Collider[] _overlapHits = new Collider[24];

        // Cached HUD references
        Canvas _gameCanvas;
        Transform _hudPanel;
        Transform _hintPlate;
        Transform _powerKeyHint;
        Transform _actionKeyHint;
        HudMinimap _minimap;

        static readonly float[] PackLongitudinalOffsets = { 11.5f, 7.0f, -7.5f, -12.0f };
        static readonly float[] PackLateralCandidates = { -3.2f, 3.2f, 0f, -4.8f, 4.8f };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Active = false;
            _pendingOutDir = null;
            _pendingPlanPath = null;
        }

        /// <summary>
        /// Runs before scene load so PromoShot.Active, Mobile quality, and non-persistent look/tyre
        /// overrides are active before GameDirector.Awake() and RemoteFlags.Bootstrap() run.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void BootstrapEarly()
        {
            if (HasFlag(ArgAutoShot)) return;

            string outDir;
            if (!TryGetArg(ArgFolder, out outDir)) return;

            string planPath;
            TryGetArg(ArgPlan, out planPath);

            Active = true;
            _pendingOutDir = outDir;
            _pendingPlanPath = planPath;

            Application.runInBackground = true;
            SwitchToMobileQuality();
            LookSettings.Override = LookTier.Best;
            PhysicsSettings.TyreModelOverride = true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void BootstrapRunner()
        {
            if (!Active) return;

            var go = new GameObject("PromoShot");
            DontDestroyOnLoad(go);
            var runner = go.AddComponent<PromoShot>();
            runner._outDir = _pendingOutDir;
            runner._planPath = _pendingPlanPath;
        }

        void Start()
        {
            _safetyDeadline = Time.realtimeSinceStartup + SafetyTimeoutSeconds;
            _safetyRoutine = StartCoroutine(SafetyTimeoutRoutine());
            StartCoroutine(RunRoutine());
        }

        void OnDestroy()
        {
            StopActiveAudio();
            EndPromoCamera(false);
            Time.captureFramerate = 0;

            if (Active)
            {
                Active = false;
                LookSettings.Override = null;
                PhysicsSettings.TyreModelOverride = null;
            }
        }

        IEnumerator SafetyTimeoutRoutine()
        {
            while (Time.realtimeSinceStartup < _safetyDeadline)
                yield return null;

            if (_quitting) yield break;
            _timedOut = true;
            Debug.LogError("[PromoShot] Safety timeout (10 min real time) reached; aborting.");

            if (_currentShotReport != null && !_currentShotReport.ok)
                _currentShotReport.warnings.Add("Aborted by 10-minute safety timeout.");

            if (_report != null)
            {
                _report.ok = false;
                if (string.IsNullOrEmpty(_report.error))
                    _report.error = "Safety timeout (600s real time) exceeded.";
            }

            StopActiveAudio();
            EndPromoCamera(false);
            WriteReportSafe();
            QuitNow(1);
        }

        void Update()
        {
            if (!_raceActive) return;
            SuppressDebugOverlays();
            if (_packActive) UpdatePackRubberBand(Time.deltaTime);
        }

        void LateUpdate()
        {
            if (!_promoCamActive) return;
            UpdatePromoCamera(Time.deltaTime, false);
        }

        // ==============================================================================
        //  MAIN RUNNER
        // ==============================================================================
        IEnumerator RunRoutine()
        {
            _report = new PromoReport { fps = DefaultFps, ok = false };
            bool allShotsOk = false;

            try
            {
                Directory.CreateDirectory(_outDir);
                Debug.Log("[PromoShot] Output folder: " + Path.GetFullPath(_outDir));

                PromoPlan plan;
                string planError;
                if (!LoadPlan(_planPath, out plan, out planError))
                {
                    _report.error = planError;
                    Debug.LogError("[PromoShot] " + planError);
                    yield break;
                }

                _fps = plan.fps > 0 ? Mathf.Clamp(plan.fps, 1, 120) : DefaultFps;
                _report.fps = _fps;

                if (plan.shots == null || plan.shots.Length == 0)
                {
                    _report.error = "Plan contains no shots.";
                    Debug.LogError("[PromoShot] " + _report.error);
                    yield break;
                }

                // Wait for GameDirector to finish Start() and enter the main menu with a built world.
                while (GameDirector.Instance == null
                    || GameDirector.Instance.Screen != GameScreen.MainMenu
                    || (GameDirector.Instance.Track == null && GameDirector.Instance.Arena == null))
                {
                    yield return null;
                }

                var director = GameDirector.Instance;
                SwitchToMobileQuality();
                LookSettings.Override = LookTier.Best;
                PhysicsSettings.TyreModelOverride = true;
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                director.ApplyLook();

                CacheHudReferences();

                // Fixed game-time step for the whole promo session.
                Time.captureFramerate = _fps;
                Debug.Log("[PromoShot] Starting " + plan.shots.Length + " shot(s) at " + _fps + " fps.");

                allShotsOk = true;
                for (int i = 0; i < plan.shots.Length; i++)
                {
                    if (_quitting) yield break;

                    PromoShotSpec spec = plan.shots[i];
                    var shotReport = new PromoShotReport();
                    _report.shots.Add(shotReport);
                    _currentShotReport = shotReport;

                    if (spec == null)
                    {
                        shotReport.name = "shot-" + i;
                        shotReport.ok = false;
                        shotReport.warnings.Add("Shot entry is null.");
                        allShotsOk = false;
                        continue;
                    }

                    yield return StartCoroutine(ExecuteShot(director, spec, i, shotReport));
                    if (!shotReport.ok) allShotsOk = false;

                    _currentShotReport = null;
                }

                _report.ok = allShotsOk && !_timedOut;
                yield return new WaitForEndOfFrame();
                yield return null;
            }
            finally
            {
                StopActiveAudio();
                EndPromoCamera(false);
                RestoreBaseAiStats();
                Time.captureFramerate = 0;

                if (_safetyRoutine != null)
                {
                    StopCoroutine(_safetyRoutine);
                    _safetyRoutine = null;
                }

                if (_report != null && _timedOut)
                    _report.ok = false;

                WriteReportSafe();
                int exitCode = (_report != null && _report.ok) ? 0 : 1;
                QuitNow(exitCode);
            }
        }

        IEnumerator ExecuteShot(GameDirector director, PromoShotSpec spec, int shotIndex, PromoShotReport shotReport)
        {
            string safeName = SanitizeName(spec.name, shotIndex);
            shotReport.name = string.IsNullOrEmpty(spec.name) ? safeName : spec.name;

            string modeRaw = string.IsNullOrEmpty(spec.mode) ? "video" : spec.mode.Trim().ToLowerInvariant();
            bool isVideo = modeRaw == "video";
            bool isStill = modeRaw == "still";
            shotReport.mode = modeRaw;

            if (!isVideo && !isStill)
            {
                shotReport.warnings.Add("Unknown mode '" + spec.mode + "' (expected 'video' or 'still').");
                shotReport.ok = false;
                Debug.LogError("[PromoShot] Shot '" + shotReport.name + "': unknown mode '" + spec.mode + "'.");
                yield break;
            }

            int levelIndex = FindLevelByName(spec.level);
            if (levelIndex < 0)
            {
                shotReport.level = spec.level ?? "";
                shotReport.warnings.Add("Level not found: '" + (spec.level ?? "") + "'.");
                shotReport.ok = false;
                Debug.LogError("[PromoShot] Shot '" + shotReport.name + "': level not found '" + spec.level + "'.");
                yield break;
            }

            LevelDef level = Levels.All[levelIndex];
            shotReport.level = level.Name;

            // Parse camera mode and resolve preset defaults.
            CameraMode camMode = ParseCameraMode(spec.camera, shotReport);
            float camDist, camHeight, camAngle, camFov;
            ResolveCameraParams(camMode, spec, out camDist, out camHeight, out camAngle, out camFov);

            // Parse HUD mode.
            HudMode hudMode = ParseHudMode(spec.hud, shotReport);

            // Parse optional power-up.
            bool hasPowerup = false;
            PowerUpType powerupType = PowerUpType.None;
            if (!string.IsNullOrWhiteSpace(spec.powerup))
            {
                PowerUpType parsedPu;
                if (Enum.TryParse(spec.powerup.Trim(), true, out parsedPu) && parsedPu != PowerUpType.None)
                {
                    hasPowerup = true;
                    powerupType = parsedPu;
                }
                else
                {
                    shotReport.warnings.Add("Unknown powerup '" + spec.powerup + "'; ignoring.");
                }
            }

            // Compute timestamps.
            float recordStartTime;
            float videoSeconds = 0f;
            float[] stillTimes = null;

            if (isVideo)
            {
                recordStartTime = Mathf.Max(0f, spec.from);
                if (spec.seconds <= 0f)
                {
                    shotReport.warnings.Add("Non-positive seconds (" + spec.seconds + "); defaulting to 3.0s.");
                    videoSeconds = 3f;
                }
                else
                {
                    videoSeconds = spec.seconds;
                }
            }
            else
            {
                if (spec.times != null && spec.times.Length > 0)
                {
                    stillTimes = new float[spec.times.Length];
                    for (int t = 0; t < spec.times.Length; t++)
                        stillTimes[t] = Mathf.Max(0f, spec.times[t]);
                    Array.Sort(stillTimes);
                }
                else
                {
                    stillTimes = new[] { Mathf.Max(0f, spec.from) };
                }
                recordStartTime = stillTimes[0];
            }

            float powerupTriggerTime = spec.powerupAt > UnsetThreshold
                ? Mathf.Max(0f, spec.powerupAt)
                : recordStartTime;

            float requiredStartTime = hasPowerup
                ? Mathf.Min(recordStartTime, powerupTriggerTime)
                : recordStartTime;

            // Reuse the running race if same level, same seed, still racing, and time goes forward.
            bool canReuse = _raceActive
                && _activeLevelIndex == levelIndex
                && _activeSeed == spec.seed
                && IsRaceRunning(level)
                && GetRaceTime(level) <= requiredStartTime + (0.5f / _fps);

            if (!canReuse)
            {
                bool started = false;
                yield return StartCoroutine(StartFreshRace(director, levelIndex, spec.seed, hudMode, ok => started = ok));
                if (!started)
                {
                    shotReport.warnings.Add("Race failed to reach GO before timeout.");
                    shotReport.ok = false;
                    yield break;
                }
            }
            else
            {
                Debug.Log("[PromoShot] Reusing race on '" + level.Name + "' at t="
                    + GetRaceTime(level).ToString("F2", CultureInfo.InvariantCulture) + "s for shot '" + shotReport.name + "'.");
            }

            // Apply HUD and pack settings for this shot.
            ApplyHudMode(hudMode);
            _packActive = spec.pack && !level.Battle;
            if (!_packActive) RestoreBaseAiStats();

            bool powerupFired = false;
            bool packStaged = false;
            float stageTime = Mathf.Max(0.25f, recordStartTime - 1.25f);
            float halfFrame = 0.5f / _fps;

            // Advance without writing frames until recordStartTime.
            while (GetRaceTime(level) < recordStartTime - halfFrame)
            {
                if (_quitting) yield break;
                if (!IsRaceRunning(level))
                {
                    shotReport.warnings.Add("Race ended at t="
                        + GetRaceTime(level).ToString("F2", CultureInfo.InvariantCulture)
                        + "s before shot start (" + recordStartTime.ToString("F2", CultureInfo.InvariantCulture) + "s).");
                    shotReport.ok = false;
                    shotReport.playerPosition = ReadPlayerPosition(level);
                    yield break;
                }

                float tNow = GetRaceTime(level);

                if (_packActive && !packStaged && tNow >= stageTime && (recordStartTime - tNow) >= 0.35f)
                {
                    packStaged = true;
                    StagePackNearPlayer(director, shotReport);
                }

                if (hasPowerup && !powerupFired && tNow >= powerupTriggerTime - halfFrame)
                {
                    powerupFired = true;
                    TriggerPlayerPowerup(director, powerupType, shotReport);
                }

                // Activate promo camera slightly before recording so smoothing is settled at frame 0.
                if (camMode != CameraMode.Game && !_promoCamActive && (recordStartTime - tNow) <= 0.30f)
                {
                    BeginPromoCamera(camMode, camDist, camHeight, camAngle, camFov);
                    _orbitAdvancing = false;
                }

                yield return null;
            }

            // Ensure camera is in the requested mode right at recording start.
            if (camMode == CameraMode.Game)
            {
                if (_promoCamActive) EndPromoCamera(true);
            }
            else
            {
                if (!_promoCamActive)
                    BeginPromoCamera(camMode, camDist, camHeight, camAngle, camFov);
                _orbitAdvancing = camMode == CameraMode.Orbit;
                _orbitElapsed = 0f;
            }

            // Re-assert HUD right before recording in case anything changed during advance.
            ApplyHudMode(hudMode);

            if (isVideo)
            {
                yield return StartCoroutine(CaptureVideoShot(
                    director, level, safeName, videoSeconds,
                    hasPowerup, powerupType, powerupTriggerTime, powerupFired,
                    shotReport));
            }
            else
            {
                yield return StartCoroutine(CaptureStillShot(
                    director, level, safeName, stillTimes,
                    hasPowerup, powerupType, powerupTriggerTime, powerupFired,
                    shotReport));
            }

            // Restore camera after each shot (Rule 5).
            if (_promoCamActive)
                EndPromoCamera(true);

            shotReport.playerPosition = ReadPlayerPosition(level);
            Debug.Log("[PromoShot] Shot '" + shotReport.name + "' done: ok=" + shotReport.ok
                + " frames=" + shotReport.frames + " pos=" + shotReport.playerPosition);
        }

        // ==============================================================================
        //  VIDEO & STILL CAPTURE
        // ==============================================================================
        IEnumerator CaptureVideoShot(
            GameDirector director,
            LevelDef level,
            string safeName,
            float durationSeconds,
            bool hasPowerup,
            PowerUpType powerupType,
            float powerupTriggerTime,
            bool powerupAlreadyFired,
            PromoShotReport shotReport)
        {
            string shotDir = Path.Combine(_outDir, safeName);
            Directory.CreateDirectory(shotDir);

            int totalFrames = Mathf.Max(1, Mathf.RoundToInt(durationSeconds * _fps));
            float halfFrame = 0.5f / _fps;
            bool powerupFired = powerupAlreadyFired;
            bool warnedResize = false;

            string wavRelPath = safeName + "/audio.wav";
            string wavFullPath = Path.Combine(shotDir, "audio.wav");
            _activeAudio = new WavAudioCapture(wavFullPath);
            string audioWarn;
            if (!_activeAudio.Start(out audioWarn))
            {
                if (!string.IsNullOrEmpty(audioWarn))
                {
                    Debug.LogWarning("[PromoShot] " + audioWarn);
                    shotReport.warnings.Add(audioWarn);
                }
                _activeAudio.Dispose();
                _activeAudio = null;
            }

            bool completed = false;
            try
            {
                for (int f = 0; f < totalFrames; f++)
                {
                    if (_quitting) yield break;

                    if (!IsRaceRunning(level))
                    {
                        shotReport.warnings.Add("Race ended early during video capture after "
                            + f + "/" + totalFrames + " frames.");
                        break;
                    }

                    if (hasPowerup && !powerupFired && GetRaceTime(level) >= powerupTriggerTime - halfFrame)
                    {
                        powerupFired = true;
                        TriggerPlayerPowerup(director, powerupType, shotReport);
                    }

                    yield return new WaitForEndOfFrame();

                    string frameFile = string.Format("f{0:00000}.jpg", f);
                    string frameFullPath = Path.Combine(shotDir, frameFile);
                    string frameRelPath = safeName + "/" + frameFile;

                    bool frameOk = CaptureFrameToJpg(frameFullPath, TargetVideoWidth, TargetVideoHeight,
                        VideoJpgQuality, ref warnedResize, shotReport);
                    if (!frameOk)
                    {
                        shotReport.warnings.Add("Failed to capture frame " + frameFile + ".");
                        break;
                    }

                    shotReport.files.Add(frameRelPath);
                    shotReport.frames++;

                    if (_activeAudio != null)
                    {
                        string renderWarn;
                        if (!_activeAudio.CaptureFrame(out renderWarn) && !string.IsNullOrEmpty(renderWarn))
                        {
                            Debug.LogWarning("[PromoShot] " + renderWarn);
                            shotReport.warnings.Add(renderWarn);
                            StopActiveAudio();
                        }
                    }

                    if (f + 1 < totalFrames)
                        yield return null;
                }

                completed = shotReport.frames == totalFrames;
            }
            finally
            {
                bool hadAudio = _activeAudio != null && _activeAudio.HasData;
                StopActiveAudio();
                if (hadAudio && File.Exists(wavFullPath))
                    shotReport.files.Add(wavRelPath);
            }

            shotReport.ok = completed;
        }

        IEnumerator CaptureStillShot(
            GameDirector director,
            LevelDef level,
            string safeName,
            float[] sortedTimes,
            bool hasPowerup,
            PowerUpType powerupType,
            float powerupTriggerTime,
            bool powerupAlreadyFired,
            PromoShotReport shotReport)
        {
            float halfFrame = 0.5f / _fps;
            bool powerupFired = powerupAlreadyFired;
            int captured = 0;

            for (int i = 0; i < sortedTimes.Length; i++)
            {
                float targetTime = sortedTimes[i];

                while (GetRaceTime(level) < targetTime - halfFrame)
                {
                    if (_quitting) yield break;
                    if (!IsRaceRunning(level))
                    {
                        shotReport.warnings.Add("Race ended at t="
                            + GetRaceTime(level).ToString("F2", CultureInfo.InvariantCulture)
                            + "s before still timestamp " + FormatTimeToken(targetTime) + "s.");
                        shotReport.ok = false;
                        yield break;
                    }

                    if (hasPowerup && !powerupFired && GetRaceTime(level) >= powerupTriggerTime - halfFrame)
                    {
                        powerupFired = true;
                        TriggerPlayerPowerup(director, powerupType, shotReport);
                    }

                    yield return null;
                }

                if (hasPowerup && !powerupFired && GetRaceTime(level) >= powerupTriggerTime - halfFrame)
                {
                    powerupFired = true;
                    TriggerPlayerPowerup(director, powerupType, shotReport);
                }

                yield return new WaitForEndOfFrame();

                string fileName = safeName + "-" + FormatTimeToken(targetTime) + ".png";
                string fullPath = Path.Combine(_outDir, fileName);

                if (!CaptureFrameToPng(fullPath, shotReport))
                {
                    shotReport.warnings.Add("Failed to capture still " + fileName + ".");
                    shotReport.ok = false;
                    yield break;
                }

                shotReport.files.Add(fileName);
                shotReport.frames++;
                captured++;

                if (i + 1 < sortedTimes.Length)
                    yield return null;
            }

            shotReport.ok = captured == sortedTimes.Length;
        }

        static bool CaptureFrameToJpg(
            string fullPath,
            int targetW,
            int targetH,
            int quality,
            ref bool warnedResize,
            PromoShotReport shotReport)
        {
            Texture2D raw = null;
            Texture2D resized = null;
            try
            {
                raw = ScreenCapture.CaptureScreenshotAsTexture();
                if (raw == null) return false;

                Texture2D encodeSource = raw;
                if (raw.width != targetW || raw.height != targetH)
                {
                    if (!warnedResize)
                    {
                        warnedResize = true;
                        string msg = "Framebuffer size " + raw.width + "x" + raw.height
                            + " differs from " + targetW + "x" + targetH + "; resizing video frames.";
                        Debug.LogWarning("[PromoShot] " + msg);
                        shotReport.warnings.Add(msg);
                    }
                    resized = ResizeTexture(raw, targetW, targetH);
                    encodeSource = resized;
                }

                byte[] jpg = encodeSource.EncodeToJPG(quality);
                if (jpg == null || jpg.Length == 0) return false;
                File.WriteAllBytes(fullPath, jpg);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("[PromoShot] JPG capture failed for " + fullPath + ": " + e.Message);
                return false;
            }
            finally
            {
                if (resized != null) Destroy(resized);
                if (raw != null) Destroy(raw);
            }
        }

        static bool CaptureFrameToPng(string fullPath, PromoShotReport shotReport)
        {
            Texture2D raw = null;
            try
            {
                raw = ScreenCapture.CaptureScreenshotAsTexture();
                if (raw == null) return false;

                byte[] png = raw.EncodeToPNG();
                if (png == null || png.Length == 0) return false;
                File.WriteAllBytes(fullPath, png);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("[PromoShot] PNG capture failed for " + fullPath + ": " + e.Message);
                return false;
            }
            finally
            {
                if (raw != null) Destroy(raw);
            }
        }

        static Texture2D ResizeTexture(Texture2D src, int width, int height)
        {
            RenderTexture rt = RenderTexture.GetTemporary(
                width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture prev = RenderTexture.active;
            try
            {
                Graphics.Blit(src, rt);
                RenderTexture.active = rt;
                var dst = new Texture2D(width, height, TextureFormat.RGB24, false);
                dst.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
                return dst;
            }
            finally
            {
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
            }
        }

        // ==============================================================================
        //  RACE LIFECYCLE & LEVEL SELECTION
        // ==============================================================================
        IEnumerator StartFreshRace(
            GameDirector director,
            int levelIndex,
            int seed,
            HudMode initialHud,
            Action<bool> onDone)
        {
            EndPromoCamera(false);
            RestoreBaseAiStats();
            _raceActive = false;
            _packActive = false;

            LevelDef level = Levels.All[levelIndex];
            UnityEngine.Random.InitState(seed);

            bool needTrackRebuild = director.CurrentLevel != levelIndex
                || (level.Battle ? director.Arena == null : director.Track == null);

            if (needTrackRebuild)
            {
                SelectLevelForShot(director, levelIndex);
                yield return null;
            }

            // Re-seed right before StartRace so car variations, obstacle/powerup spawns and AI seeds
            // are deterministic for this seed even when reusing an already-built track.
            UnityEngine.Random.InitState(seed);
            director.StartRace();

            // Re-assert unlimited frame pacing & look after StartRace().
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            CacheHudReferences();
            ApplyHudMode(initialHud);

            // Wait for 3-2-1-GO countdown in game time (never real time).
            float countdownDeadline = Time.time + CountdownGameTimeoutSeconds;
            bool goReached = false;
            while (Time.time < countdownDeadline)
            {
                if (_quitting)
                {
                    onDone(false);
                    yield break;
                }

                if (IsRaceRunning(level))
                {
                    goReached = true;
                    break;
                }
                yield return null;
            }

            if (!goReached)
            {
                onDone(false);
                yield break;
            }

            _raceActive = true;
            _activeLevelIndex = levelIndex;
            _activeSeed = seed;
            CaptureBaseAiStats();
            SuppressDebugOverlays();
            onDone(true);
        }

        static bool IsRaceRunning(LevelDef level)
        {
            if (level != null && level.Battle)
                return BattleManager.Instance != null && BattleManager.Instance.Fighting;
            return RaceManager.Instance != null && RaceManager.Instance.State == RaceState.Racing;
        }

        static float GetRaceTime(LevelDef level)
        {
            if (level != null && level.Battle)
                return BattleManager.Instance != null ? Mathf.Max(0f, 150f - BattleManager.Instance.TimeLeft) : 0f;
            return RaceManager.Instance != null ? RaceManager.Instance.RaceTime : 0f;
        }

        static int ReadPlayerPosition(LevelDef level)
        {
            if (level != null && level.Battle)
            {
                var bm = BattleManager.Instance;
                if (bm != null && bm.Fighters != null)
                {
                    for (int i = 0; i < bm.Fighters.Count; i++)
                        if (bm.Fighters[i] != null && bm.Fighters[i].IsPlayer)
                            return bm.Fighters[i].Position;
                }
                return 0;
            }

            var rm = RaceManager.Instance;
            if (rm == null) return 0;
            rm.UpdatePositions();
            return rm.PlayerProgress != null ? rm.PlayerProgress.Position : 0;
        }

        static int FindLevelByName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return -1;
            string trimmed = name.Trim();
            for (int i = 0; i < Levels.All.Length; i++)
            {
                if (string.Equals(Levels.All[i].Name, trimmed, StringComparison.OrdinalIgnoreCase))
                    return i;
            }
            return -1;
        }

        static void SelectLevelForShot(GameDirector director, int index)
        {
            if (Levels.IsUnlocked(index))
            {
                director.SelectLevel(index);
                return;
            }

            // Locked campaign levels are skipped by GameDirector.SelectLevel, and PromoShot must
            // never write PlayerPrefs. Mirror SelectLevel's three steps via reflection (same as AutoShot).
            var prop = typeof(GameDirector).GetProperty(
                "CurrentLevel",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var setter = prop != null ? prop.GetSetMethod(true) : null;
            if (setter != null)
                setter.Invoke(director, new object[] { index });
            else
                Debug.LogError("[PromoShot] Could not set GameDirector.CurrentLevel.");

            director.Laps = Levels.All[index].Laps;

            var rebuild = typeof(GameDirector).GetMethod(
                "RebuildTrack",
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (rebuild != null)
                rebuild.Invoke(director, null);
            else
                Debug.LogError("[PromoShot] Could not invoke GameDirector.RebuildTrack.");
        }

        // ==============================================================================
        //  PACK RUBBER-BANDING & PRE-SHOT STAGING
        // ==============================================================================
        void CaptureBaseAiStats()
        {
            _rivalStats.Clear();
            var rm = RaceManager.Instance;
            if (rm == null || rm.Racers == null) return;

            for (int i = 0; i < rm.Racers.Count; i++)
            {
                RacerProgress p = rm.Racers[i];
                if (p == null || p.IsPlayer || p.Car == null) continue;
                var ai = p.GetComponent<AICarController>();
                if (ai == null) continue;

                _rivalStats.Add(new RivalBaseStats
                {
                    Car = p.Car,
                    Ai = ai,
                    Progress = p,
                    BaseTopSpeed = p.Car.TopSpeed,
                    BaseSpeedScale = ai.SpeedScale,
                    CurrentMult = 1f
                });
            }
        }

        void RestoreBaseAiStats()
        {
            for (int i = 0; i < _rivalStats.Count; i++)
            {
                RivalBaseStats s = _rivalStats[i];
                if (s.Car != null) s.Car.TopSpeed = s.BaseTopSpeed;
                if (s.Ai != null) s.Ai.SpeedScale = s.BaseSpeedScale;
                s.CurrentMult = 1f;
                _rivalStats[i] = s;
            }
        }

        void UpdatePackRubberBand(float dt)
        {
            if (dt <= 0f || _rivalStats.Count == 0) return;

            var rm = RaceManager.Instance;
            var director = GameDirector.Instance;
            if (rm == null || rm.State != RaceState.Racing || director == null || director.PlayerCar == null) return;
            if (director.Track == null || director.Track.Waypoints == null) return;

            WaypointTrack wp = director.Track.Waypoints;
            if (wp.Count < 4) return;
            if (wp.TotalLength <= 0f) wp.Rebuild();
            float totalLen = wp.TotalLength;
            if (totalLen <= 1f) return;

            int playerWp = wp.NearestIndex(director.PlayerCar.transform.position);
            float playerAlong = wp.DistanceAlong(playerWp);

            for (int i = 0; i < _rivalStats.Count; i++)
            {
                RivalBaseStats s = _rivalStats[i];
                if (s.Car == null || s.Ai == null || (s.Progress != null && s.Progress.Finished)) continue;

                int rivalWp = wp.NearestIndex(s.Car.transform.position, s.Ai.CurrentWaypoint, 32);
                float rivalAlong = wp.DistanceAlong(rivalWp);

                float delta = rivalAlong - playerAlong;
                if (delta > totalLen * 0.5f) delta -= totalLen;
                else if (delta < -totalLen * 0.5f) delta += totalLen;

                float desiredOffset = PackLongitudinalOffsets[i % PackLongitudinalOffsets.Length];
                float error = desiredOffset - delta;

                float adjust = Mathf.Clamp(error / 25f, -0.22f, 0.26f);
                float targetMult = 1f + adjust;
                s.CurrentMult = Mathf.Lerp(s.CurrentMult, targetMult, Mathf.Clamp01(dt * 3.5f));

                s.Ai.SpeedScale = s.BaseSpeedScale * s.CurrentMult;
                s.Car.TopSpeed = s.BaseTopSpeed * s.CurrentMult;
                _rivalStats[i] = s;
            }
        }

        /// <summary>
        /// Called strictly BEFORE recording starts when pack=true: brings any straggler rivals
        /// onto clear racing-line lanes 6..14 m around the player at matching speed, verifying
        /// zero overlaps with vehicles or scenery. Never called while recording.
        /// </summary>
        void StagePackNearPlayer(GameDirector director, PromoShotReport shotReport)
        {
            if (_rivalStats.Count == 0 || director == null || director.PlayerCar == null) return;
            if (director.Track == null || director.Track.Waypoints == null) return;

            var rm = RaceManager.Instance;
            if (rm == null || rm.State != RaceState.Racing || rm.PlayerProgress == null) return;

            WaypointTrack wp = director.Track.Waypoints;
            if (wp.Count < 8) return;
            if (wp.TotalLength <= 0f) wp.Rebuild();
            float totalLen = wp.TotalLength;
            if (totalLen <= 1f) return;

            CarController playerCar = director.PlayerCar;
            int playerWp = wp.NearestIndex(playerCar.transform.position);
            float playerAlong = wp.DistanceAlong(playerWp);
            float halfSafeWidth = Mathf.Max(2f, wp.Width * 0.5f - 2.3f);
            float matchSpeed = Mathf.Max(10f, playerCar.ForwardSpeed * 0.96f);

            for (int i = 0; i < _rivalStats.Count; i++)
            {
                RivalBaseStats s = _rivalStats[i];
                if (s.Car == null || s.Ai == null || s.Progress == null || s.Progress.Finished) continue;

                int rivalWp = wp.NearestIndex(s.Car.transform.position);
                float rivalAlong = wp.DistanceAlong(rivalWp);
                float delta = rivalAlong - playerAlong;
                if (delta > totalLen * 0.5f) delta -= totalLen;
                else if (delta < -totalLen * 0.5f) delta += totalLen;

                // Already naturally close to the player on track — leave untouched!
                if (Mathf.Abs(delta) >= 5.5f && Mathf.Abs(delta) <= 15.5f && !wp.IsOffTrack(s.Car.transform.position, rivalWp))
                    continue;

                float desiredOffset = PackLongitudinalOffsets[i % PackLongitudinalOffsets.Length];
                int targetWp = StepWaypointByMeters(wp, playerWp, desiredOffset);
                Vector3 center = wp.Point(targetWp);
                Vector3 right = wp.Right(targetWp);
                Vector3 fwd = wp.Forward(targetWp);
                Quaternion rot = Quaternion.LookRotation(fwd, Vector3.up);

                bool placed = false;
                for (int c = 0; c < PackLateralCandidates.Length; c++)
                {
                    float lat = Mathf.Clamp(
                        PackLateralCandidates[(c + i) % PackLateralCandidates.Length],
                        -halfSafeWidth, halfSafeWidth);
                    Vector3 pos = center + right * lat;

                    if (s.Car.Vehicle == VehicleType.Plane)
                    {
                        float playerAlt = Mathf.Clamp(playerCar.transform.position.y - wp.Point(playerWp).y, 0.2f, 4.5f);
                        pos.y = center.y + playerAlt;
                    }
                    else
                    {
                        float surfaceY;
                        if (TrySampleRoadHeight(pos, s.Car.transform, out surfaceY))
                            pos.y = surfaceY + 0.15f;
                        else
                            pos.y = center.y + 0.25f;
                    }

                    if (!IsVehicleSpotClear(pos, rot, s.Car, rm.Racers))
                        continue;

                    s.Car.Teleport(pos, rot);
                    if (s.Car.Body != null)
                        s.Car.Body.linearVelocity = fwd * Mathf.Min(matchSpeed, s.Car.TopSpeed);

                    s.Car.SetSafePoint(pos, rot);
                    s.Ai.Bind(wp, playerCar.transform);
                    SyncRivalCheckpoints(s.Progress, rm.PlayerProgress, director.Track, pos, fwd);
                    s.Progress.RoadIndex = targetWp;
                    s.Progress.StalledTime = 0f;
                    s.Progress.StallAnchor = pos;
                    s.Progress.OutOfBoundsTime = 0f;
                    s.Progress.WarnedOutOfBounds = false;

                    Physics.SyncTransforms();
                    placed = true;
                    break;
                }

                if (!placed)
                    shotReport.warnings.Add("Pack staging skipped clear-lane placement for rival " + s.Progress.RacerName + ".");
            }
        }

        static int StepWaypointByMeters(WaypointTrack wp, int startIndex, float meters)
        {
            int n = wp.Count;
            if (n == 0) return 0;
            int step = meters >= 0f ? 1 : -1;
            float remaining = Mathf.Abs(meters);
            int cur = wp.Wrap(startIndex);

            int maxSteps = Mathf.Min(n, 128);
            for (int k = 0; k < maxSteps && remaining > 0f; k++)
            {
                int next = wp.Wrap(cur + step);
                remaining -= Vector3.Distance(wp.Point(cur), wp.Point(next));
                cur = next;
            }
            return cur;
        }

        bool TrySampleRoadHeight(Vector3 pos, Transform ignoreRoot, out float groundY)
        {
            groundY = pos.y;
            Vector3 origin = new Vector3(pos.x, pos.y + 4f, pos.z);
            int count = Physics.RaycastNonAlloc(origin, Vector3.down, _groundCastHits, 12f, ~0, QueryTriggerInteraction.Ignore);
            float bestY = float.MinValue;
            bool found = false;

            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = _groundCastHits[i];
                if (IsCarCollider(hit.collider, hit.rigidbody, ignoreRoot)) continue;
                if (hit.normal.y < 0.45f) continue;
                if (hit.point.y > pos.y + 2.5f) continue;
                if (hit.point.y > bestY)
                {
                    bestY = hit.point.y;
                    found = true;
                }
            }

            if (found) groundY = bestY;
            return found;
        }

        bool IsVehicleSpotClear(Vector3 pos, Quaternion rot, CarController selfCar, List<RacerProgress> racers)
        {
            // Keep generous separation from all other vehicles.
            for (int i = 0; i < racers.Count; i++)
            {
                RacerProgress r = racers[i];
                if (r == null || r.Car == null || r.Car == selfCar) continue;
                Vector3 diff = r.transform.position - pos;
                diff.y = 0f;
                if (diff.sqrMagnitude < 5.0f * 5.0f) return false;
            }

            // Check clearance against solid scenery/walls (box raised slightly above the road).
            Vector3 boxCenter = pos + Vector3.up * 1.15f;
            Vector3 halfExtents = new Vector3(1.25f, 0.70f, 2.35f);
            int count = Physics.OverlapBoxNonAlloc(
                boxCenter, halfExtents, _overlapHits, rot, ~0, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                Collider col = _overlapHits[i];
                if (col == null) continue;
                if (col.transform == selfCar.transform || col.transform.IsChildOf(selfCar.transform)) continue;
                return false;
            }
            return true;
        }

        static void SyncRivalCheckpoints(RacerProgress rival, RacerProgress player, BuiltTrack track, Vector3 placedPos, Vector3 placedFwd)
        {
            if (rival == null || player == null || track == null || track.Checkpoints == null || track.Checkpoints.Count == 0)
                return;

            // Keep the rival on the same lap/checkpoint neighbourhood as the player so positions
            // and checkpoint progression remain consistent.
            int cpCount = track.Checkpoints.Count;
            int nextIdx = Mathf.Clamp(player.NextCheckpointIndex, 0, cpCount - 1);
            int passed = player.CheckpointsPassed;

            Checkpoint nextCp = track.Checkpoints[nextIdx];
            if (nextCp != null && !nextCp.IsFinishLine)
            {
                // If placed just ahead of the player's next non-finish gate, advance past it.
                Vector3 toGate = nextCp.transform.position - placedPos;
                if (toGate.sqrMagnitude < 30f * 30f && Vector3.Dot(toGate, placedFwd) < -1.5f)
                {
                    nextIdx = (nextIdx + 1) % cpCount;
                    passed++;
                }
            }

            rival.Lap = player.Lap;
            rival.CheckpointsPassed = passed;
            rival.NextCheckpointIndex = nextIdx;
        }

        // ==============================================================================
        //  PROMO CAMERA RIG
        // ==============================================================================
        void BeginPromoCamera(CameraMode mode, float distance, float height, float angle, float fov)
        {
            _mainCam = Camera.main;
            if (_mainCam == null) return;

            _cameraFollow = _mainCam.GetComponent<CameraFollow>();
            if (!_promoCamActive)
                _savedFov = _mainCam.fieldOfView;

            if (_cameraFollow != null)
                _cameraFollow.enabled = false;

            _promoCamActive = true;
            _promoCamInitialized = false;
            _promoCamMode = mode;
            _promoCamDist = distance;
            _promoCamHeight = height;
            _promoCamAngle = angle;
            _promoCamFov = fov;
            _orbitElapsed = 0f;
            _camArmFraction = 1f;

            UpdatePromoCamera(0f, true);
        }

        void EndPromoCamera(bool snapGameFollow)
        {
            if (!_promoCamActive) return;
            _promoCamActive = false;
            _promoCamInitialized = false;
            _orbitAdvancing = false;

            if (_mainCam != null && _savedFov > 1f)
                _mainCam.fieldOfView = _savedFov;

            if (_cameraFollow != null)
            {
                _cameraFollow.enabled = true;
                if (snapGameFollow)
                    _cameraFollow.SnapBehindTarget();
            }
        }

        void UpdatePromoCamera(float dt, bool snap)
        {
            var director = GameDirector.Instance;
            if (_mainCam == null || director == null || director.PlayerCar == null) return;

            CarController car = director.PlayerCar;
            Transform target = car.transform;

            if (_promoCamMode == CameraMode.Orbit && _orbitAdvancing && dt > 0f)
                _orbitElapsed += dt;

            float curAngle = _promoCamMode == CameraMode.Orbit
                ? _promoCamAngle + OrbitDegPerSecond * _orbitElapsed
                : _promoCamAngle;

            Vector3 flatFwd = target.forward;
            flatFwd.y = 0f;
            if (flatFwd.sqrMagnitude < 0.0001f) flatFwd = Vector3.forward;
            flatFwd.Normalize();
            Vector3 flatRight = Vector3.Cross(Vector3.up, flatFwd).normalized;

            // Angle convention: 0 behind (-fwd), 90 right (+right), 180 front (+fwd).
            float rad = curAngle * Mathf.Deg2Rad;
            Vector3 radialDir = (-flatFwd * Mathf.Cos(rad) + flatRight * Mathf.Sin(rad)).normalized;

            Vector3 desiredPos = target.position + radialDir * _promoCamDist + Vector3.up * _promoCamHeight;

            float speedFactor = car.SpeedFactor;
            float lookAhead = 2.2f + speedFactor * 3.5f;
            float frontBlend = Mathf.InverseLerp(110f, 165f, Mathf.Abs(Mathf.DeltaAngle(0f, curAngle)));
            lookAhead = Mathf.Lerp(lookAhead, 0.8f, frontBlend);
            float lift = car.Visual != null ? car.Visual.FoilLift : 0f;
            Vector3 desiredLook = target.position + Vector3.up * (1.15f + lift) + flatFwd * lookAhead;

            if (snap || !_promoCamInitialized || dt <= 0f)
            {
                _camSmoothPos = desiredPos;
                _camPosVel = Vector3.zero;
                _camSmoothLook = desiredLook;
                _camLookVel = Vector3.zero;
                _camArmFraction = 1f;
                _promoCamInitialized = true;
            }
            else
            {
                _camSmoothPos = Vector3.SmoothDamp(_camSmoothPos, desiredPos, ref _camPosVel, 0.14f, Mathf.Infinity, dt);
                _camSmoothLook = Vector3.SmoothDamp(_camSmoothLook, desiredLook, ref _camLookVel, 0.10f, Mathf.Infinity, dt);
            }

            // Wall/scenery pull-in via spherecast from the car pivot.
            Vector3 origin = target.position + Vector3.up * 1.4f;
            float allowed = ComputeCameraAllowedFraction(origin, _camSmoothPos, target);
            if (snap || allowed < _camArmFraction)
            {
                _camArmFraction = allowed;
            }
            else if (allowed > _camArmFraction)
            {
                float ease = 1f - Mathf.Exp(-5.5f * dt);
                _camArmFraction = Mathf.Lerp(_camArmFraction, allowed, ease);
                if (allowed - _camArmFraction < 0.001f) _camArmFraction = allowed;
            }

            Vector3 finalPos = Vector3.Lerp(origin, _camSmoothPos, _camArmFraction);

            // Never dip under the ground/road surface.
            float minFloorY = target.position.y + (car.Vehicle == VehicleType.Plane ? -2.0f : 0.45f);
            float rayOriginY = Mathf.Max(finalPos.y, target.position.y + 1.5f) + 1.0f;
            int gHits = Physics.RaycastNonAlloc(
                new Vector3(finalPos.x, rayOriginY, finalPos.z),
                Vector3.down, _groundCastHits, 12f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < gHits; i++)
            {
                RaycastHit hit = _groundCastHits[i];
                if (IsCarCollider(hit.collider, hit.rigidbody, target)) continue;
                if (hit.normal.y < 0.40f) continue;
                if (hit.point.y > rayOriginY - 0.1f) continue;
                float safeGroundY = hit.point.y + 0.55f;
                if (safeGroundY > minFloorY) minFloorY = safeGroundY;
            }
            if (finalPos.y < minFloorY) finalPos.y = minFloorY;

            _mainCam.transform.position = finalPos;

            Vector3 lookDir = _camSmoothLook - finalPos;
            if (lookDir.sqrMagnitude < 0.0001f) lookDir = flatFwd;
            Quaternion targetRot = Quaternion.LookRotation(lookDir.normalized, Vector3.up);
            if (snap || dt <= 0f)
                _mainCam.transform.rotation = targetRot;
            else
                _mainCam.transform.rotation = Quaternion.Slerp(_mainCam.transform.rotation, targetRot, 1f - Mathf.Exp(-10f * dt));

            _mainCam.fieldOfView = snap || dt <= 0f
                ? _promoCamFov
                : Mathf.Lerp(_mainCam.fieldOfView, _promoCamFov, 1f - Mathf.Exp(-8f * dt));
        }

        float ComputeCameraAllowedFraction(Vector3 origin, Vector3 desiredPos, Transform playerRoot)
        {
            Vector3 toCam = desiredPos - origin;
            float dist = toCam.magnitude;
            if (dist <= 0.001f) return 1f;

            Vector3 dir = toCam / dist;
            int hitCount = Physics.SphereCastNonAlloc(
                origin, 0.35f, dir, _camCastHits, dist, ~0, QueryTriggerInteraction.Ignore);

            float closest = dist;
            bool blocked = false;
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = _camCastHits[i];
                if (IsCarCollider(hit.collider, hit.rigidbody, playerRoot)) continue;
                if (hit.distance < closest)
                {
                    closest = hit.distance;
                    blocked = true;
                }
            }

            if (!blocked) return 1f;
            float minDist = Mathf.Min(1.2f, dist);
            float safeDist = Mathf.Clamp(closest - 0.25f, minDist, dist);
            return Mathf.Clamp01(safeDist / dist);
        }

        static bool IsCarCollider(Collider col, Rigidbody rb, Transform playerRoot)
        {
            if (col == null) return true;
            Transform t = col.transform;
            if (playerRoot != null && (t == playerRoot || t.IsChildOf(playerRoot))) return true;
            if (rb != null && rb.TryGetComponent(out CarController _)) return true;
            if (col.TryGetComponent(out CarController _)) return true;
            return false;
        }

        // ==============================================================================
        //  HUD & POWER-UPS
        // ==============================================================================
        void CacheHudReferences()
        {
            var ui = FindFirstObjectByType<UIManager>();
            if (ui == null) return;

            var canvasGo = ui.transform.Find("GameCanvas");
            if (canvasGo != null)
            {
                _gameCanvas = canvasGo.GetComponent<Canvas>();
                _hudPanel = canvasGo.Find("SafeRoot/HUD");
                if (_hudPanel != null)
                {
                    _hintPlate = _hudPanel.Find("HintPlate");
                    _powerKeyHint = _hudPanel.Find("PowerSlot/KeyHint");
                    _actionKeyHint = _hudPanel.Find("DesktopActionSign/KeyHint");
                }
            }
            _minimap = ui.GetComponent<HudMinimap>();
        }

        void ApplyHudMode(HudMode mode)
        {
            if (_gameCanvas == null) CacheHudReferences();

            if (mode == HudMode.None)
            {
                if (_gameCanvas != null) _gameCanvas.enabled = false;
                SuppressDebugOverlays();
                return;
            }

            if (_gameCanvas != null) _gameCanvas.enabled = true;

            if (mode == HudMode.Race)
            {
                if (TouchControls.Instance != null) TouchControls.Instance.SetVisible(false);
                if (_hudPanel != null)
                {
                    Transform tc = _hudPanel.Find("TouchControls");
                    if (tc != null) tc.gameObject.SetActive(false);
                }
                if (_hintPlate != null) _hintPlate.gameObject.SetActive(false);
                if (_powerKeyHint != null) _powerKeyHint.gameObject.SetActive(false);
                if (_actionKeyHint != null) _actionKeyHint.gameObject.SetActive(false);
                if (_minimap != null) _minimap.SetVisible(true);
            }
            else // Full
            {
                if (TouchControls.Instance != null) TouchControls.Instance.SetVisible(TouchControls.ShouldShow);
                if (_powerKeyHint != null) _powerKeyHint.gameObject.SetActive(!TouchControls.ShouldShow);
                if (_actionKeyHint != null) _actionKeyHint.gameObject.SetActive(!TouchControls.ShouldShow);
                if (_minimap != null) _minimap.SetVisible(true);
            }

            SuppressDebugOverlays();
        }

        static void SuppressDebugOverlays()
        {
            var director = GameDirector.Instance;
            if (director != null && director.PlayerCar != null)
            {
                var overlay = director.PlayerCar.GetComponent<TyreDebugOverlay>();
                if (overlay != null && overlay.enabled)
                    overlay.enabled = false;
            }
        }

        static void TriggerPlayerPowerup(GameDirector director, PowerUpType type, PromoShotReport shotReport)
        {
            PowerUpUser user = null;
            if (RaceManager.Instance != null && RaceManager.Instance.PlayerProgress != null)
                user = RaceManager.Instance.PlayerProgress.GetComponent<PowerUpUser>();
            if (user == null && director != null && director.PlayerCar != null)
                user = director.PlayerCar.GetComponent<PowerUpUser>();

            if (user == null)
            {
                shotReport.warnings.Add("Could not find player PowerUpUser to fire " + type + ".");
                return;
            }

            user.Grant(type);
            if (!user.TryUse())
                shotReport.warnings.Add("PowerUpUser.TryUse() returned false for " + type + ".");
            else
                Debug.Log("[PromoShot] Fired power-up " + type + " on player.");
        }

        // ==============================================================================
        //  PLAN & PARSING HELPERS
        // ==============================================================================
        static bool LoadPlan(string planPath, out PromoPlan plan, out string error)
        {
            plan = null;
            error = null;

            if (string.IsNullOrWhiteSpace(planPath))
            {
                error = "Missing -promoPlan <plan.json> argument.";
                return false;
            }

            string fullPath;
            try
            {
                fullPath = Path.GetFullPath(planPath);
            }
            catch (Exception e)
            {
                error = "Invalid plan path '" + planPath + "': " + e.Message;
                return false;
            }

            if (!File.Exists(fullPath))
            {
                error = "Plan file not found: " + fullPath;
                return false;
            }

            try
            {
                string json = File.ReadAllText(fullPath, Encoding.UTF8);
                plan = JsonUtility.FromJson<PromoPlan>(json);
                if (plan == null)
                {
                    error = "Failed to deserialize plan JSON: " + fullPath;
                    return false;
                }
                return true;
            }
            catch (Exception e)
            {
                error = "Error parsing plan JSON '" + fullPath + "': " + e.Message;
                return false;
            }
        }

        static CameraMode ParseCameraMode(string raw, PromoShotReport report)
        {
            if (string.IsNullOrWhiteSpace(raw)) return CameraMode.Game;
            switch (raw.Trim().ToLowerInvariant())
            {
                case "game": return CameraMode.Game;
                case "chase": return CameraMode.Chase;
                case "low": return CameraMode.Low;
                case "side": return CameraMode.Side;
                case "front": return CameraMode.Front;
                case "orbit": return CameraMode.Orbit;
                default:
                    report.warnings.Add("Unknown camera '" + raw + "'; falling back to 'game'.");
                    return CameraMode.Game;
            }
        }

        static void ResolveCameraParams(
            CameraMode mode,
            PromoShotSpec spec,
            out float distance,
            out float height,
            out float angle,
            out float fov)
        {
            // Defaults per preset.
            switch (mode)
            {
                case CameraMode.Low:
                    distance = 5.5f; height = 1.0f; angle = 0f; fov = 64f;
                    break;
                case CameraMode.Side:
                    distance = 6.5f; height = 1.8f; angle = 90f; fov = 58f;
                    break;
                case CameraMode.Front:
                    distance = 6.5f; height = 1.7f; angle = 180f; fov = 58f;
                    break;
                case CameraMode.Orbit:
                    distance = 7.0f; height = 2.2f; angle = 0f; fov = 60f;
                    break;
                default: // Chase / Game
                    distance = 7.5f; height = 2.6f; angle = 0f; fov = 60f;
                    break;
            }

            if (spec.distance > 0.1f) distance = spec.distance;
            if (spec.height > UnsetThreshold) height = spec.height;
            if (spec.angle > UnsetThreshold) angle = spec.angle;
            if (spec.fov > 1f) fov = Mathf.Clamp(spec.fov, 15f, 120f);
        }

        static HudMode ParseHudMode(string raw, PromoShotReport report)
        {
            if (string.IsNullOrWhiteSpace(raw)) return HudMode.None;
            switch (raw.Trim().ToLowerInvariant())
            {
                case "none": return HudMode.None;
                case "race": return HudMode.Race;
                case "full": return HudMode.Full;
                default:
                    report.warnings.Add("Unknown hud mode '" + raw + "'; falling back to 'none'.");
                    return HudMode.None;
            }
        }

        static string FormatTimeToken(float seconds)
        {
            return seconds.ToString("0.0#", CultureInfo.InvariantCulture);
        }

        static string SanitizeName(string name, int fallbackIndex)
        {
            if (string.IsNullOrEmpty(name)) return "shot-" + fallbackIndex;
            var sb = new StringBuilder(name.Length);
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if (char.IsLetterOrDigit(c) || c == '-' || c == '_')
                    sb.Append(c);
            }
            return sb.Length > 0 ? sb.ToString() : "shot-" + fallbackIndex;
        }

        static void SwitchToMobileQuality()
        {
            string[] names = QualitySettings.names;
            int mobileIndex = -1;
            if (names != null)
            {
                for (int i = 0; i < names.Length; i++)
                {
                    if (string.Equals(names[i], MobileQualityName, StringComparison.Ordinal))
                    {
                        mobileIndex = i;
                        break;
                    }
                }
            }

            if (mobileIndex >= 0)
            {
                if (QualitySettings.GetQualityLevel() != mobileIndex)
                    QualitySettings.SetQualityLevel(mobileIndex, true);
            }
            else
            {
                Debug.LogWarning("[PromoShot] Quality level '" + MobileQualityName + "' not found; available=["
                    + (names != null ? string.Join(",", names) : "") + "]");
            }

            int active = QualitySettings.GetQualityLevel();
            string activeName = (names != null && active >= 0 && active < names.Length) ? names[active] : active.ToString();
            RenderPipelineAsset rp = GraphicsSettings.currentRenderPipeline;
            Debug.Log("[PromoShot] Quality=" + activeName + " LookTier=" + LookSettings.Current
                + " Pipeline=" + (rp != null ? rp.name : "<none>"));
        }

        static bool HasFlag(string flag)
        {
            string[] args = Environment.GetCommandLineArgs();
            if (args == null) return false;
            for (int i = 0; i < args.Length; i++)
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        static bool TryGetArg(string flag, out string value)
        {
            value = null;
            string[] args = Environment.GetCommandLineArgs();
            if (args == null) return false;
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

        void StopActiveAudio()
        {
            if (_activeAudio == null) return;
            try { _activeAudio.Dispose(); }
            catch (Exception e) { Debug.LogWarning("[PromoShot] Audio close error: " + e.Message); }
            _activeAudio = null;
        }

        void WriteReportSafe()
        {
            if (_report == null || string.IsNullOrEmpty(_outDir)) return;
            try
            {
                Directory.CreateDirectory(_outDir);
                string path = Path.Combine(_outDir, "promo.json");
                string json = JsonUtility.ToJson(_report, true);
                File.WriteAllText(path, json, Encoding.UTF8);
                Debug.Log("[PromoShot] Wrote " + Path.GetFullPath(path));
            }
            catch (Exception e)
            {
                Debug.LogError("[PromoShot] Failed to write promo.json: " + e.Message);
            }
        }

        void QuitNow(int exitCode)
        {
            if (_quitting) return;
            _quitting = true;

            StopActiveAudio();
            EndPromoCamera(false);
            Time.captureFramerate = 0;

            Active = false;
            LookSettings.Override = null;
            PhysicsSettings.TyreModelOverride = null;

            Debug.Log("[PromoShot] Quitting with exit code " + exitCode + ".");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit(exitCode);
#endif
        }

        // ==============================================================================
        //  AUDIO RENDERER -> 16-BIT PCM WAV WRITER
        // ==============================================================================
        sealed class WavAudioCapture : IDisposable
        {
            readonly string _path;
            FileStream _stream;
            byte[] _pcmBuffer = Array.Empty<byte>();
            int _sampleRate;
            int _channels;
            uint _dataBytes;
            bool _rendererStarted;
            bool _disposed;

            public bool HasData { get { return _dataBytes > 0; } }

            public WavAudioCapture(string path)
            {
                _path = path;
            }

            public bool Start(out string warning)
            {
                warning = null;
                try
                {
                    AudioConfiguration cfg = AudioSettings.GetConfiguration();
                    _sampleRate = AudioSettings.outputSampleRate;
                    if (_sampleRate <= 0) _sampleRate = cfg.sampleRate;
                    _channels = ChannelCountForSpeakerMode(cfg.speakerMode);

                    if (_sampleRate <= 0 || _channels <= 0)
                    {
                        warning = "AudioRenderer skipped: invalid audio configuration (rate="
                            + _sampleRate + ", channels=" + _channels + ").";
                        return false;
                    }

                    if (!AudioRenderer.Start())
                    {
                        warning = "AudioRenderer.Start() returned false; recording video without sound.";
                        return false;
                    }
                    _rendererStarted = true;

                    _stream = new FileStream(_path, FileMode.Create, FileAccess.Write, FileShare.None);
                    // Reserve 44-byte RIFF/WAVE header; filled in on Dispose().
                    var header = new byte[44];
                    _stream.Write(header, 0, header.Length);
                    _dataBytes = 0;
                    return true;
                }
                catch (Exception e)
                {
                    warning = "AudioRenderer unavailable (" + e.Message + "); recording video without sound.";
                    StopInternal(true);
                    return false;
                }
            }

            public bool CaptureFrame(out string warning)
            {
                warning = null;
                if (!_rendererStarted || _stream == null) return false;

                try
                {
                    int sampleFrames = AudioRenderer.GetSampleCountForCaptureFrame();
                    if (sampleFrames <= 0) return true;

                    int totalFloats = sampleFrames * _channels;
                    int byteCount = totalFloats * 2;
                    if (_pcmBuffer.Length < byteCount)
                        _pcmBuffer = new byte[byteCount];

                    var samples = new NativeArray<float>(totalFloats, Allocator.Temp);
                    try
                    {
                        if (!AudioRenderer.Render(samples))
                        {
                            warning = "AudioRenderer.Render() returned false; stopping audio capture.";
                            return false;
                        }

                        for (int i = 0; i < totalFloats; i++)
                        {
                            float clamped = Mathf.Clamp(samples[i], -1f, 1f);
                            short pcm = (short)Mathf.RoundToInt(clamped * 32767f);
                            int o = i * 2;
                            _pcmBuffer[o] = (byte)(pcm & 0xFF);
                            _pcmBuffer[o + 1] = (byte)((pcm >> 8) & 0xFF);
                        }
                    }
                    finally
                    {
                        samples.Dispose();
                    }

                    _stream.Write(_pcmBuffer, 0, byteCount);
                    _dataBytes += (uint)byteCount;
                    return true;
                }
                catch (Exception e)
                {
                    warning = "AudioRenderer frame capture failed (" + e.Message + "); stopping audio capture.";
                    return false;
                }
            }

            public void Dispose()
            {
                if (_disposed) return;
                _disposed = true;
                StopInternal(false);
            }

            void StopInternal(bool deleteFile)
            {
                if (_rendererStarted)
                {
                    _rendererStarted = false;
                    try { AudioRenderer.Stop(); }
                    catch (Exception) { }
                }

                if (_stream != null)
                {
                    try
                    {
                        if (!deleteFile && _dataBytes > 0)
                        {
                            _stream.Seek(0, SeekOrigin.Begin);
                            WriteWavHeader(_stream, _sampleRate, _channels, _dataBytes);
                            _stream.Flush();
                        }
                    }
                    catch (Exception) { }
                    finally
                    {
                        try { _stream.Dispose(); }
                        catch (Exception) { }
                        _stream = null;
                    }
                }

                if ((deleteFile || _dataBytes == 0) && !string.IsNullOrEmpty(_path) && File.Exists(_path))
                {
                    try { File.Delete(_path); }
                    catch (Exception) { }
                }
            }

            static void WriteWavHeader(Stream s, int sampleRate, int channels, uint dataBytes)
            {
                using (var bw = new BinaryWriter(s, Encoding.ASCII, true))
                {
                    ushort blockAlign = (ushort)(channels * 2);
                    uint byteRate = (uint)(sampleRate * blockAlign);
                    bw.Write(new[] { 'R', 'I', 'F', 'F' });
                    bw.Write(36u + dataBytes);
                    bw.Write(new[] { 'W', 'A', 'V', 'E' });
                    bw.Write(new[] { 'f', 'm', 't', ' ' });
                    bw.Write(16u);
                    bw.Write((ushort)1); // PCM
                    bw.Write((ushort)channels);
                    bw.Write((uint)sampleRate);
                    bw.Write(byteRate);
                    bw.Write(blockAlign);
                    bw.Write((ushort)16); // bits per sample
                    bw.Write(new[] { 'd', 'a', 't', 'a' });
                    bw.Write(dataBytes);
                }
            }

            static int ChannelCountForSpeakerMode(AudioSpeakerMode mode)
            {
                switch (mode)
                {
                    case AudioSpeakerMode.Mono: return 1;
                    case AudioSpeakerMode.Stereo: return 2;
                    case AudioSpeakerMode.Quad: return 4;
                    case AudioSpeakerMode.Surround: return 5;
                    case AudioSpeakerMode.Mode5point1: return 6;
                    case AudioSpeakerMode.Mode7point1: return 8;
                    case AudioSpeakerMode.Prologic: return 2;
                    default: return 2;
                }
            }
        }
    }
}
#endif
