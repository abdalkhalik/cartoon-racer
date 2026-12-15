using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Unattended in-game screenshot runner activated only when "-autoshot &lt;folder&gt;" is present
    /// on the command line. Switches to the Mobile quality level, forces Balanced visuals and the
    /// new tyre model via non-persistent overrides (never writing PlayerPrefs), lets AI drive the
    /// player car, captures the menu and two in-race shots per level, then quits.
    /// </summary>
    public class AutoShot : MonoBehaviour
    {
        const string ArgFolder = "-autoshot";
        const string ArgLevels = "-autoshotLevels";
        const string ArgPowerups = "-autoshotPowerups"; // fire every race power-up on the first level and capture each
        const string MobileQualityName = "Mobile";

        const float MenuWaitSeconds = 2f;
        const float ShotASeconds = 7f;
        const float ShotBSeconds = 14f;
        const float CountdownTimeoutSeconds = 12f;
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

        string _outDir;
        string _levelsArg;
        bool _quitting;
        float _safetyDeadline;
        Coroutine _safetyRoutine;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            string outDir;
            if (!TryGetArg(ArgFolder, out outDir)) return;

            string levelsArg;
            TryGetArg(ArgLevels, out levelsArg);

            Active = true;
            Application.runInBackground = true;

            // Apply quality and non-persistent overrides before GameDirector.Start() runs.
            SwitchToMobileQuality();
            LookSettings.Override = LookTier.Balanced;
            PhysicsSettings.TyreModelOverride = true;

            var go = new GameObject("AutoShot");
            DontDestroyOnLoad(go);
            var runner = go.AddComponent<AutoShot>();
            runner._outDir = outDir;
            runner._levelsArg = levelsArg;
        }

        void Start()
        {
            _safetyDeadline = Time.realtimeSinceStartup + SafetyTimeoutSeconds;
            _safetyRoutine = StartCoroutine(SafetyTimeoutRoutine());
            StartCoroutine(RunRoutine());
        }

        void OnDestroy()
        {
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
                SwitchToMobileQuality();
                LookSettings.Override = LookTier.Balanced;
                PhysicsSettings.TyreModelOverride = true;
                director.ApplyLook();

                yield return StartCoroutine(WaitRealtime(MenuWaitSeconds));
                yield return StartCoroutine(CaptureShot("00-menu.png"));

                // The car and level screens, so layout changes can be checked on every aspect ratio.
                var ui = FindFirstObjectByType<UIManager>();
                if (ui != null)
                {
                    ui.ShowCarSelect();
                    yield return StartCoroutine(WaitRealtime(0.6f));
                    yield return StartCoroutine(CaptureShot("00-cars.png"));
                    ui.ShowLevelSelect();
                    yield return StartCoroutine(WaitRealtime(0.6f));
                    yield return StartCoroutine(CaptureShot("00-levels.png"));
                    ui.ShowMenu();
                    yield return StartCoroutine(WaitRealtime(0.3f));
                }

                List<int> levelIndices = ResolveLevels(_levelsArg);
                _safetyDeadline = Mathf.Max(_safetyDeadline, Time.realtimeSinceStartup + 120f + levelIndices.Count * 90f);
                Debug.Log("[AutoShot] Capturing " + levelIndices.Count + " level(s): " + string.Join(",", levelIndices));

                for (int i = 0; i < levelIndices.Count; i++)
                {
                    int levelIndex = levelIndices[i];
                    LevelDef level = Levels.All[levelIndex];
                    string prefix = string.Format("{0:00}-{1}", i + 1, SanitizeName(level.Name, levelIndex));

                    Debug.Log("[AutoShot] Level " + levelIndex + " (" + level.Name + ")");
                    SelectLevelForShot(director, levelIndex);
                    yield return null;

                    director.StartRace();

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

                    if (i == 0 && HasFlag(ArgPowerups) && !level.Battle)
                        yield return StartCoroutine(PowerupShowcase(prefix));

                    if (i + 1 < levelIndices.Count)
                    {
                        director.GoToMenu();
                        yield return StartCoroutine(WaitRealtime(0.5f));
                    }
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
                Debug.LogWarning("[AutoShot] Quality level '" + MobileQualityName + "' not found; available=["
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

            Active = false;
            LookSettings.Override = null;
            PhysicsSettings.TyreModelOverride = null;

            Debug.Log("[AutoShot] Quitting.");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
