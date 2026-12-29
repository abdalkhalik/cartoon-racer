using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Records the player's laps at 15 Hz (quantised, up to 180 s), persists the fastest complete
    /// lap per level and vehicle under <c>Application.persistentDataPath/ghosts</c>, and replays
    /// it in the next race from the start line of every lap as a pale-cyan see-through copy of
    /// the player's machine and rider.
    /// Zero per-frame allocations; off in battles, promo runs and headless audits.
    /// </summary>
    public class GhostLap : MonoBehaviour
    {
        public const string PrefKey = "cr_ghost";
        public const int SampleRate = 15;
        public const float SampleInterval = 1f / SampleRate;
        public const float MaxDurationSeconds = 180f;
        public const int MaxSamples = SampleRate * 180 + 1; // 2701 samples covering [0, 180 s]

        const int FileMagic = 0x54534847; // 'GHST' little-endian
        // 2: holds the route it was driven on. Laps of version 1 belong to the courses of 1.4 and older.
        const ushort FileVersion = 2;
        const int RoutePoints = 96;
        const float RouteTolerance = 1.5f; // m: rounding on another processor is far smaller, a new bend far bigger
        const int HeaderBytes = 48 + RoutePoints * 12;
        const int SampleBytes = 18;
        const int MinSamples = SampleRate * 3;
        const float MinValidLapSeconds = 3f;

        const float BaseAlpha = 0.28f;
        const float FadeStartDistance = 6.0f;
        const float FadeEndDistance = 1.6f;
        const float TeleportSnapDistSq = 36f; // 6 m in 1/15 s (>324 km/h) -> teleport/respawn

        const byte FlagAirborne = 1 << 0;
        const byte FlagDrifting = 1 << 1;
        const byte FlagBoosting = 1 << 2;

        static readonly Color PaleCyan = new Color(0.55f, 0.94f, 1.00f, BaseAlpha);
        static readonly int PropBaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int PropColor = Shader.PropertyToID("_Color");

        // ---- persistent toggle (cr_ghost, default on) ----------------------------------
        static bool _prefLoaded;
        static bool _prefEnabled = true;

        /// <summary>Non-persistent override for tests and audits (null = use saved setting).</summary>
        public static bool? EnabledOverride;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _prefLoaded = false;
            _prefEnabled = true;
            EnabledOverride = null;
        }

        static void EnsurePrefLoaded()
        {
            if (_prefLoaded) return;
            _prefLoaded = true;
            _prefEnabled = PlayerPrefs.GetInt(PrefKey, 1) != 0;
        }

        /// <summary>Saved ghost toggle (<c>cr_ghost</c>, default on).</summary>
        public static bool Enabled
        {
            get
            {
                if (EnabledOverride.HasValue) return EnabledOverride.Value;
                EnsurePrefLoaded();
                return _prefEnabled;
            }
            set
            {
                EnsurePrefLoaded();
                _prefEnabled = value;
                if (!IsAutomatedRun())
                {
                    PlayerPrefs.SetInt(PrefKey, value ? 1 : 0);
                    PlayerPrefs.Save();
                }
            }
        }

        /// <summary>True during promo captures, AutoShot, or headless/batchmode audits.</summary>
        public static bool IsAutomatedRun()
        {
            if (AutoShot.Active) return true;
#if UNITY_STANDALONE || UNITY_EDITOR
            if (PromoShot.Active) return true;
#endif
            if (Application.isBatchMode) return true;
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return true;
            if (WaterSurface.ManualClock.HasValue) return true;
            return false;
        }

        public static string GhostDirectory
        {
            get { return Path.Combine(Application.persistentDataPath, "ghosts"); }
        }

        public static string GhostFilePath(int levelIndex, VehicleType vehicle)
        {
            return Path.Combine(GhostDirectory,
                string.Format("ghost_L{0:D2}_V{1}.crg", levelIndex, (int)vehicle));
        }

        // ---- public runtime state ------------------------------------------------------
        /// <summary>
        /// Seconds ahead (negative) or behind (positive) the ghost at the same place on the track.
        /// Zero when no ghost is active or before crossing the start line on lap 1.
        /// </summary>
        public float LapDelta { get; private set; }

        /// <summary>True when a valid saved ghost was loaded for this race.</summary>
        public bool HasGhost { get; private set; }

        /// <summary>True while <see cref="LapDelta"/> holds a live split against the ghost.</summary>
        public bool HasLapDelta { get; private set; }

        /// <summary>True while this GhostLap session is active for the current race.</summary>
        public bool IsActive { get; private set; }

        /// <summary>Lap time in seconds of the currently loaded ghost (0 if none).</summary>
        public float GhostLapTime { get; private set; }

        // ---- sample structs (preallocated, zero per-frame GC) --------------------------
        struct Sample
        {
            public Vector3 Pos;
            public Quaternion Rot;
            public float BankDeg;
            public float Steer;
            public byte Flags;
        }

        // ---- session state -------------------------------------------------------------
        CarController _car;
        RacerProgress _progress;
        WaypointTrack _track;
        int _levelIndex = -1;
        VehicleType _vehicle;
        int _checkpointCount;

        Vector3 _startOrigin;
        Vector3 _startForward;

        // Preallocated sample buffers reused across restarts
        Sample[] _recordBuf;
        Sample[] _playBuf;
        float[] _playDist;

        int _recordCount;
        float _recordElapsed;
        float _sampleAccum;
        bool _recording;
        bool _recordOverflowed;
        bool _crossedStartLine;
        bool _waitingStartCross;
        float _prevSignedStartDist;

        int _trackedLap;
        bool _trackedFinished;
        int _lapStartCheckpoints;

        int _playCount;
        float _playElapsed;
        bool _playing;
        bool _fadingOutAfterFinish;
        float _postFinishFade;
        float _bestSavedLapTime = float.MaxValue;
        bool _hasBestSavedLap;

        // Track progress tracking for LapDelta (zero alloc)
        int _playerWpHint;
        float _playerTrackDist;
        float _smoothedGhostSpeed;

        // Ghost visual hierarchy & dedicated fade material
        GameObject _ghostRoot;
        CarVisual _ghostVisual;
        Material _ghostMat;
        Renderer[] _ghostRenderers;
        bool _ghostRenderersVisible;
        float _lastAppliedAlpha = -1f;
        RiderState _ghostRiderState;

        void OnDisable()
        {
            End();
        }

        void OnDestroy()
        {
            End();
        }

        // ================================================================================
        //  PUBLIC API
        // ================================================================================

        /// <summary>
        /// Starts ghost recording and (if a fastest lap exists on disk) ghost playback for the
        /// player's race on <paramref name="levelIndex"/>. No-op when disabled, in battles, or
        /// during promo/audit runs.
        /// </summary>
        public void Begin(CarController car, RacerProgress progress, int levelIndex)
        {
            End();

            if (!Enabled || IsAutomatedRun()) return;
            if (car == null || progress == null) return;
            if (IsBattleLevel(levelIndex)) return;

            WaypointTrack wp = car.TrackRef;
            int cpCount = 0;
            RaceManager rm = RaceManager.Instance;
            if (rm != null && rm.Track != null)
            {
                if (wp == null) wp = rm.Track.Waypoints;
                if (rm.Track.Checkpoints != null) cpCount = rm.Track.Checkpoints.Count;
            }
            if (wp == null || wp.Count < 4) return;

            EnsureBuffers();

            _car = car;
            _progress = progress;
            _track = wp;
            _levelIndex = levelIndex;
            _vehicle = car.Vehicle;
            _checkpointCount = cpCount;

            if (_track.TotalLength <= 0.01f) _track.Rebuild();
            _startOrigin = _track.Point(0);
            _startForward = _track.Forward(0);
            _startForward.y = 0f;
            if (_startForward.sqrMagnitude < 1e-4f) _startForward = Vector3.forward;
            else _startForward.Normalize();

            _trackedLap = progress.Lap;
            _trackedFinished = progress.Finished;
            _lapStartCheckpoints = progress.CheckpointsPassed;
            _recordCount = 0;
            _recordElapsed = 0f;
            _sampleAccum = 0f;
            _recording = false;
            _recordOverflowed = false;
            _crossedStartLine = false;
            _playerWpHint = 0;
            _playerTrackDist = 0f;
            _smoothedGhostSpeed = 0f;
            _fadingOutAfterFinish = false;
            _postFinishFade = 1f;

            _prevSignedStartDist = HorizontalSignedStartDist(car.transform.position);
            _waitingStartCross = _prevSignedStartDist < -1.5f;

            _hasBestSavedLap = false;
            _bestSavedLapTime = float.MaxValue;
            HasGhost = false;
            HasLapDelta = false;
            GhostLapTime = 0f;
            LapDelta = 0f;
            _playCount = 0;
            _playElapsed = 0f;
            _playing = false;

            float loadedTime;
            int loadedCount;
            if (TryLoadGhost(_levelIndex, _vehicle, _track, _playBuf, out loadedCount, out loadedTime))
            {
                _playCount = loadedCount;
                GhostLapTime = loadedTime;
                _bestSavedLapTime = loadedTime;
                _hasBestSavedLap = true;
                HasGhost = true;

                BuildGhostTrackDistances();
                SpawnGhostVisual(car, progress.CarIndex);
                ApplyGhostSampleImmediate(0, 0f);
                UpdateGhostFadeAndVisibility();
            }

            IsActive = true;
        }

        /// <summary>Advances ghost recording, playback, proximity fade and <see cref="LapDelta"/>.</summary>
        public void Tick(float dt)
        {
            if (!IsActive || _car == null || _progress == null || _track == null) return;
            if (dt < 0f) dt = 0f;

            if (_fadingOutAfterFinish)
            {
                TickPostFinishFade();
                return;
            }

            RaceManager rm = RaceManager.Instance;
            if (rm != null && rm.State == RaceState.Countdown)
            {
                // Keep ghost poised at the start line during countdown, faded if player is nearby.
                if (HasGhost && _ghostRoot != null)
                    UpdateGhostFadeAndVisibility();
                return;
            }

            if (rm != null && rm.State == RaceState.Idle)
                return;

            // Detect lap completion or race finish before advancing timers so boundary samples align.
            bool lapAdvanced = _progress.Lap > _trackedLap;
            bool justFinished = _progress.Finished && !_trackedFinished;

            if (lapAdvanced || justFinished)
            {
                HandleLapBoundary(justFinished);
                if (justFinished) return;
            }

            if (rm != null && rm.State == RaceState.Finished)
            {
                BeginPostFinishFade();
                return;
            }

            // On Lap 1 from the standing grid, start recording & ghost playback as the player
            // crosses the start line so every lap begins cleanly at the line.
            if (!_crossedStartLine)
            {
                float signedDist = HorizontalSignedStartDist(_car.transform.position);
                bool nearStart = (_car.transform.position - _startOrigin).sqrMagnitude < 2500f;
                bool crossedPlane = !_waitingStartCross
                    || (nearStart && _prevSignedStartDist < 0f && signedDist >= 0f)
                    || _progress.CheckpointsPassed > _lapStartCheckpoints;
                _prevSignedStartDist = signedDist;

                if (!crossedPlane)
                {
                    if (HasGhost && _ghostRoot != null)
                        UpdateGhostFadeAndVisibility();
                    return;
                }

                StartLapAtLine();
            }

            // ---- Recording at 15 Hz ----------------------------------------------------
            if (_recording && dt > 0f)
            {
                _recordElapsed += dt;
                _sampleAccum += dt;

                if (_recordElapsed > MaxDurationSeconds)
                {
                    _recordOverflowed = true;
                    _recording = false;
                }
                else
                {
                    while (_sampleAccum >= SampleInterval)
                    {
                        _sampleAccum -= SampleInterval;
                        if (_recordCount < MaxSamples)
                        {
                            CapturePlayerSample(_recordCount++);
                        }
                        else
                        {
                            _recordOverflowed = true;
                            _recording = false;
                            break;
                        }
                    }
                }
            }

            // ---- Playback & LapDelta ---------------------------------------------------
            if (HasGhost && _playing && _playCount >= 2)
            {
                _playElapsed += dt;
                UpdateGhostPlayback(dt);
                UpdateLapDelta(dt);
            }
        }

        /// <summary>Tears down the ghost visual, releases temporary resources and resets state.</summary>
        public void End()
        {
            IsActive = false;
            HasGhost = false;
            HasLapDelta = false;
            LapDelta = 0f;
            GhostLapTime = 0f;

            _car = null;
            _progress = null;
            _track = null;
            _recording = false;
            _playing = false;
            _crossedStartLine = false;
            _fadingOutAfterFinish = false;
            _recordCount = 0;
            _playCount = 0;
            _ghostRenderers = null;
            _ghostRenderersVisible = false;
            _lastAppliedAlpha = -1f;
            _ghostVisual = null;

            if (_ghostRoot != null)
            {
                Build.SafeDestroy(_ghostRoot);
                _ghostRoot = null;
            }
            if (_ghostMat != null)
            {
                Build.SafeDestroy(_ghostMat);
                _ghostMat = null;
            }
        }

        // ================================================================================
        //  LAP LIFECYCLE
        // ================================================================================

        void StartLapAtLine()
        {
            _crossedStartLine = true;
            _recording = true;
            _recordOverflowed = false;
            _recordElapsed = 0f;
            _sampleAccum = 0f;
            _recordCount = 0;
            CapturePlayerSample(_recordCount++);

            _playerWpHint = 0;
            _playerTrackDist = 0f;
            LapDelta = 0f;

            if (HasGhost && _playCount >= 2)
            {
                _playing = true;
                _playElapsed = 0f;
                _smoothedGhostSpeed = 0f;
                HasLapDelta = true;
                if (_ghostVisual != null) _ghostVisual.ResetBodyMotion();
                ApplyGhostSampleImmediate(0, 0f);
                UpdateGhostFadeAndVisibility();
            }
        }

        void HandleLapBoundary(bool raceFinished)
        {
            // Capture the closing sample at the finish line before checking PB.
            if (_recording && !_recordOverflowed)
            {
                if (_sampleAccum > SampleInterval * 0.35f && _recordCount < MaxSamples)
                    CapturePlayerSample(_recordCount++);
                else if (_recordCount > 0)
                    CapturePlayerSample(_recordCount - 1);
            }

            bool completeLap = _recording
                && !_recordOverflowed
                && _recordCount >= MinSamples
                && _recordElapsed >= MinValidLapSeconds
                && _recordElapsed <= MaxDurationSeconds
                && IsCheckpointLapComplete();

            if (completeLap && (!_hasBestSavedLap || _recordElapsed < _bestSavedLapTime))
            {
                if (TrySaveGhost(_levelIndex, _vehicle, _track, _recordBuf, _recordCount, _recordElapsed))
                {
                    _bestSavedLapTime = _recordElapsed;
                    _hasBestSavedLap = true;
                }
            }

            _trackedLap = _progress.Lap;
            _trackedFinished = _progress.Finished;
            _lapStartCheckpoints = _progress.CheckpointsPassed;

            if (raceFinished)
            {
                _recording = false;
                HasLapDelta = false;
                BeginPostFinishFade();
            }
            else
            {
                // Immediately begin recording and replaying the ghost from the start line for the new lap.
                StartLapAtLine();
            }
        }

        bool IsCheckpointLapComplete()
        {
            if (_progress == null) return false;
            if (_checkpointCount <= 0) return true;
            int delta = _progress.CheckpointsPassed - _lapStartCheckpoints;
            return delta >= _checkpointCount && (_progress.CheckpointsPassed % _checkpointCount) == 0;
        }

        void BeginPostFinishFade()
        {
            _recording = false;
            _playing = false;
            HasLapDelta = false;
            if (_ghostRoot == null)
            {
                IsActive = false;
                return;
            }
            _fadingOutAfterFinish = true;
            _postFinishFade = 1f;
        }

        void TickPostFinishFade()
        {
            float udt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            _postFinishFade = Mathf.MoveTowards(_postFinishFade, 0f, udt * 4.5f);
            UpdateGhostFadeAndVisibility();
            if (_postFinishFade <= 0.001f)
            {
                SetGhostRenderersVisible(false);
                _fadingOutAfterFinish = false;
                IsActive = false;
            }
        }

        // ================================================================================
        //  RECORDING
        // ================================================================================

        void CapturePlayerSample(int index)
        {
            Transform t = _car.transform;
            byte flags = 0;
            if (!_car.IsGrounded) flags |= FlagAirborne;
            if (_car.IsDrifting) flags |= FlagDrifting;
            if (_car.BoostTimer > 0f) flags |= FlagBoosting;

            _recordBuf[index] = new Sample
            {
                Pos = t.position,
                Rot = NormalizeShortestHemisphere(t.rotation),
                BankDeg = ExtractVisualBankDeg(_car),
                Steer = Mathf.Clamp(_car.Input.Steer, -1f, 1f),
                Flags = flags
            };
        }

        static float ExtractVisualBankDeg(CarController car)
        {
            if (car == null) return 0f;
            if (car.Visual != null && car.Visual.Root != null)
            {
                // CarVisual.ApplyBank rotates Visual.Root around local Z by -leanDeg (right positive).
                float z = car.Visual.Root.localEulerAngles.z;
                if (z > 180f) z -= 360f;
                return Mathf.Clamp(-z, -180f, 180f);
            }
            return Mathf.Clamp(car.LeanDeg, -180f, 180f);
        }

        static Quaternion NormalizeShortestHemisphere(Quaternion q)
        {
            float lenSq = q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w;
            if (lenSq < 1e-8f) return Quaternion.identity;
            float inv = 1f / Mathf.Sqrt(lenSq);
            if (q.w < 0f) inv = -inv;
            return new Quaternion(q.x * inv, q.y * inv, q.z * inv, q.w * inv);
        }

        // ================================================================================
        //  PLAYBACK, INTERPOLATION & PROXIMITY FADE
        // ================================================================================

        void UpdateGhostPlayback(float dt)
        {
            if (_ghostRoot == null || _playCount < 2) return;

            float maxTime = (_playCount - 1) * SampleInterval;
            float clampedTime = Mathf.Clamp(_playElapsed, 0f, maxTime);

            float fIdx = clampedTime * SampleRate;
            int i0 = Mathf.Clamp((int)fIdx, 0, _playCount - 2);
            int i1 = i0 + 1;
            float u = Mathf.Clamp01(fIdx - i0);

            Sample s0 = _playBuf[i0];
            Sample s1 = _playBuf[i1];

            Vector3 pos;
            Quaternion rot;
            float segSq = (s1.Pos - s0.Pos).sqrMagnitude;
            if (segSq > TeleportSnapDistSq)
            {
                // Avoid spline overshoot across a teleport or respawn jump.
                pos = u < 0.5f ? s0.Pos : s1.Pos;
                rot = u < 0.5f ? s0.Rot : s1.Rot;
            }
            else
            {
                int iPrev = i0 > 0 ? i0 - 1 : i0;
                int iNext = i1 + 1 < _playCount ? i1 + 1 : i1;
                Sample sPrev = _playBuf[iPrev];
                Sample sNext = _playBuf[iNext];

                bool prevJump = (s0.Pos - sPrev.Pos).sqrMagnitude > TeleportSnapDistSq;
                bool nextJump = (sNext.Pos - s1.Pos).sqrMagnitude > TeleportSnapDistSq;
                if (prevJump || nextJump)
                    pos = Vector3.Lerp(s0.Pos, s1.Pos, u);
                else
                    pos = CatmullRom(sPrev.Pos, s0.Pos, s1.Pos, sNext.Pos, u);

                rot = SlerpShortest(s0.Rot, s1.Rot, u);
            }

            float bankDeg = Mathf.Lerp(s0.BankDeg, s1.BankDeg, u);
            float steer = Mathf.Lerp(s0.Steer, s1.Steer, u);

            _ghostRoot.transform.SetPositionAndRotation(pos, rot);

            if (_ghostVisual != null)
            {
                float instSpeed = segSq > TeleportSnapDistSq ? _smoothedGhostSpeed : Mathf.Min(60f, Mathf.Sqrt(segSq) * SampleRate);
                _smoothedGhostSpeed = dt > 0f
                    ? Mathf.Lerp(_smoothedGhostSpeed, instSpeed, 1f - Mathf.Exp(-10f * dt))
                    : instSpeed;

                if (_ghostVisual.Root != null)
                    _ghostVisual.Root.localRotation = Quaternion.Euler(0f, 0f, -bankDeg);

                _ghostVisual.UpdateWheels(_smoothedGhostSpeed, steer, dt);

                byte activeFlags = u < 0.5f ? s0.Flags : s1.Flags;
                float top = _car != null ? Mathf.Max(1f, _car.TopSpeed) : 29f;
                _ghostRiderState.Vehicle = _vehicle;
                _ghostRiderState.Steer = steer;
                _ghostRiderState.Throttle = _smoothedGhostSpeed > 1f ? 0.85f : 0f;
                _ghostRiderState.SpeedFactor = Mathf.Clamp01(_smoothedGhostSpeed / top);
                _ghostRiderState.LeanDeg = bankDeg;
                _ghostRiderState.PitchDeg = 0f;
                _ghostRiderState.Airborne = (activeFlags & FlagAirborne) != 0;
                _ghostRiderState.Drifting = (activeFlags & FlagDrifting) != 0;
                _ghostRiderState.Boosting = (activeFlags & FlagBoosting) != 0;
                _ghostRiderState.Tumbling = false;
                _ghostRiderState.Celebrate = false;
                _ghostRiderState.Dejected = false;
                _ghostVisual.UpdateDriver(in _ghostRiderState, dt);
            }

            UpdateGhostFadeAndVisibility();
        }

        void ApplyGhostSampleImmediate(int index, float dt)
        {
            if (_ghostRoot == null || index < 0 || index >= _playCount) return;
            Sample s = _playBuf[index];
            _ghostRoot.transform.SetPositionAndRotation(s.Pos, s.Rot);
            if (_ghostVisual != null)
            {
                if (_ghostVisual.Root != null)
                    _ghostVisual.Root.localRotation = Quaternion.Euler(0f, 0f, -s.BankDeg);
                _ghostVisual.UpdateWheels(0f, s.Steer, dt);
            }
        }

        void UpdateGhostFadeAndVisibility()
        {
            if (_ghostRoot == null || _ghostMat == null) return;

            float fade = 1f;

            // Fade out cleanly within 6 m of the player so the ghost never blocks visibility.
            if (_car != null)
            {
                float distSq = (_ghostRoot.transform.position - _car.transform.position).sqrMagnitude;
                if (distSq <= FadeEndDistance * FadeEndDistance)
                {
                    fade = 0f;
                }
                else if (distSq < FadeStartDistance * FadeStartDistance)
                {
                    float d = Mathf.Sqrt(distSq);
                    float t = (d - FadeEndDistance) / (FadeStartDistance - FadeEndDistance);
                    fade = t * t * (3f - 2f * t);
                }
            }

            // Fade out once the ghost has already crossed the finish line and is waiting for the player.
            if (_playing && GhostLapTime > 0.01f && _playElapsed > GhostLapTime)
            {
                float over = (_playElapsed - GhostLapTime) / 0.35f;
                fade *= Mathf.Clamp01(1f - over);
            }

            if (_fadingOutAfterFinish)
                fade *= _postFinishFade;

            float alpha = BaseAlpha * fade;
            bool visible = alpha > 0.006f;
            SetGhostRenderersVisible(visible);

            if (visible && Mathf.Abs(alpha - _lastAppliedAlpha) > 0.002f)
            {
                _lastAppliedAlpha = alpha;
                Color c = new Color(PaleCyan.r * fade, PaleCyan.g * fade, PaleCyan.b * fade, alpha);
                if (_ghostMat.HasProperty(PropBaseColor)) _ghostMat.SetColor(PropBaseColor, c);
                if (_ghostMat.HasProperty(PropColor)) _ghostMat.SetColor(PropColor, c);
            }
        }

        void SetGhostRenderersVisible(bool visible)
        {
            if (_ghostRenderers == null || _ghostRenderersVisible == visible) return;
            _ghostRenderersVisible = visible;
            for (int i = 0; i < _ghostRenderers.Length; i++)
                if (_ghostRenderers[i] != null) _ghostRenderers[i].enabled = visible;
        }

        // ================================================================================
        //  TRACK PROGRESS & LAP DELTA
        // ================================================================================

        void BuildGhostTrackDistances()
        {
            if (_track == null || _playCount <= 0) return;

            float totalLen = Mathf.Max(1f, _track.TotalLength);
            int hint = 0;
            float prevDist = 0f;
            _playDist[0] = 0f;

            for (int i = 1; i < _playCount; i++)
            {
                float raw = ComputeContinuousTrackDistance(_playBuf[i].Pos, ref hint);

                // Keep distance monotonic across the start/finish wrap.
                if (i < _playCount / 4 && raw > totalLen * 0.80f)
                    raw = 0f;
                else if (i > (_playCount * 3) / 4 && raw < totalLen * 0.20f)
                    raw = totalLen;

                if (raw < prevDist) raw = prevDist;
                _playDist[i] = raw;
                prevDist = raw;
            }

            _playDist[_playCount - 1] = totalLen;
        }

        void UpdateLapDelta(float dt)
        {
            if (_car == null || _track == null || _playCount < 2)
            {
                HasLapDelta = false;
                LapDelta = 0f;
                return;
            }

            float totalLen = Mathf.Max(1f, _track.TotalLength);
            float rawDist = ComputeContinuousTrackDistance(_car.transform.position, ref _playerWpHint);

            // Prevent wrap-around spikes right after start or right before finish.
            int cpProgress = _progress != null ? (_progress.CheckpointsPassed - _lapStartCheckpoints) : 0;
            bool earlyLap = _checkpointCount > 0 ? cpProgress < Mathf.Max(1, _checkpointCount / 4) : _recordElapsed < 4f;
            bool lateLap = _checkpointCount > 0 ? cpProgress > (_checkpointCount * 3) / 4 : _playerTrackDist > totalLen * 0.75f;

            if (earlyLap && rawDist > totalLen * 0.80f) rawDist = 0f;
            else if (lateLap && rawDist < totalLen * 0.20f) rawDist = totalLen;

            _playerTrackDist = Mathf.Clamp(rawDist, 0f, totalLen);

            // Binary search ghost cumulative distance table for the ghost's time at _playerTrackDist.
            int lo = 0;
            int hi = _playCount - 1;
            while (lo + 1 < hi)
            {
                int mid = (lo + hi) >> 1;
                if (_playDist[mid] <= _playerTrackDist) lo = mid;
                else hi = mid;
            }

            float d0 = _playDist[lo];
            float d1 = _playDist[hi];
            float frac = (d1 - d0) > 1e-4f ? Mathf.Clamp01((_playerTrackDist - d0) / (d1 - d0)) : 0f;
            float ghostTimeAtPlace = Mathf.Clamp((lo + frac) * SampleInterval, 0f, GhostLapTime);

            float targetDelta = _recordElapsed - ghostTimeAtPlace;
            LapDelta = dt > 0f
                ? Mathf.Lerp(LapDelta, targetDelta, 1f - Mathf.Exp(-12f * dt))
                : targetDelta;
            HasLapDelta = true;
        }

        float ComputeContinuousTrackDistance(Vector3 pos, ref int hint)
        {
            int n = _track.Count;
            if (n < 2) return 0f;

            int nearest = _track.NearestIndex(pos, hint, 24);
            hint = nearest;

            int prev = _track.Wrap(nearest - 1);
            int next = _track.Wrap(nearest + 1);

            Vector3 pPrev = _track.Point(prev);
            Vector3 pCur = _track.Point(nearest);
            Vector3 pNext = _track.Point(next);

            float tA, sqA;
            ProjectOnSegment(pos, pPrev, pCur, out tA, out sqA);
            float tB, sqB;
            ProjectOnSegment(pos, pCur, pNext, out tB, out sqB);

            float totalLen = Mathf.Max(1f, _track.TotalLength);
            float dist;
            if (sqB <= sqA)
            {
                float segLen = Vector3.Distance(pCur, pNext);
                dist = _track.DistanceAlong(nearest) + tB * segLen;
            }
            else
            {
                float segLen = Vector3.Distance(pPrev, pCur);
                dist = _track.DistanceAlong(prev) + tA * segLen;
            }

            if (dist >= totalLen) dist -= totalLen;
            if (dist < 0f) dist += totalLen;
            return dist;
        }

        static void ProjectOnSegment(Vector3 p, Vector3 a, Vector3 b, out float t, out float sqrDist)
        {
            Vector3 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 1e-6f)
            {
                t = 0f;
                sqrDist = (p - a).sqrMagnitude;
                return;
            }
            t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / lenSq);
            Vector3 closest = a + ab * t;
            sqrDist = (p - closest).sqrMagnitude;
        }

        float HorizontalSignedStartDist(Vector3 pos)
        {
            Vector3 d = pos - _startOrigin;
            d.y = 0f;
            return Vector3.Dot(d, _startForward);
        }

        // ================================================================================
        //  GHOST VISUAL CONSTRUCTION (NO COLLIDER, NO SHADOW, NO ENGINE AUDIO)
        // ================================================================================

        void SpawnGhostVisual(CarController playerCar, int colorIndex)
        {
            _ghostRoot = new GameObject("GhostLapVisual");
            _ghostRoot.transform.SetParent(transform, false);

            // Pale cyan with a brighter outline (Shaders/Ghost.shader). Glass is only the way out without it.
            var template = Resources.Load<Material>("CRMats/CR_Ghost");
            _ghostMat = new Material(template != null ? template : MatFactory.Glass(PaleCyan, BaseAlpha));
            _ghostMat.name = "CR_GhostLapMat";
            if (_ghostMat.HasProperty(PropBaseColor)) _ghostMat.SetColor(PropBaseColor, PaleCyan);
            _lastAppliedAlpha = BaseAlpha;

            string prevRiderId = DriverVisualBuilder.NextRiderId;
            bool prevRiderHi = DriverVisualBuilder.NextRiderHi;
            VehicleType? prevVehicle = DriverVisualBuilder.NextVehicleType;

            CarVisual visual = null;
            try
            {
                DriverVisualBuilder.NextRiderId = RiderCatalog.Selected;
                DriverVisualBuilder.NextRiderHi = false; // lo-res keeps mobile skinning cheap on a ghost
                DriverVisualBuilder.NextVehicleType = _vehicle;

                Color color = playerCar != null ? playerCar.BodyColor : Palette.BodyColor(colorIndex);
                MachineId machine = playerCar != null ? playerCar.Machine : Machines.ForPlayer(_vehicle, colorIndex);
                visual = MachineVisuals.Create(_ghostRoot.transform, color, _vehicle, machine);
            }
            finally
            {
                DriverVisualBuilder.NextRiderId = prevRiderId;
                DriverVisualBuilder.NextRiderHi = prevRiderHi;
                DriverVisualBuilder.NextVehicleType = prevVehicle;
            }

            _ghostVisual = visual;
            if (_ghostVisual != null)
            {
                if (_ghostVisual.Rider == null && _ghostVisual.Driver != null)
                    _ghostVisual.Rider = _ghostVisual.Driver.GetComponent<RiderRig>();
                if (_ghostVisual.Rider != null && _ghostVisual.SteeringWheel != null)
                    _ghostVisual.Rider.BindSteeringWheel(_ghostVisual.SteeringWheel);

                // Prevent brake-light updates from swapping materials back to opaque/emissive.
                _ghostVisual.TailLights = Array.Empty<MeshRenderer>();
                _ghostVisual.CraftedGlowBrakeRenderers = Array.Empty<MeshRenderer>();
            }

            // Defensively strip any colliders, rigidbodies, or audio sources.
            var colliders = _ghostRoot.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++) Build.SafeDestroy(colliders[i]);
            var bodies = _ghostRoot.GetComponentsInChildren<Rigidbody>(true);
            for (int i = 0; i < bodies.Length; i++) Build.SafeDestroy(bodies[i]);
            var sources = _ghostRoot.GetComponentsInChildren<AudioSource>(true);
            for (int i = 0; i < sources.Length; i++) Build.SafeDestroy(sources[i]);

            // Apply pale-cyan translucent material and disable all shadows on machine AND rider.
            _ghostRenderers = _ghostRoot.GetComponentsInChildren<Renderer>(true);
            Material[] singleMat = { _ghostMat };
            Material[] dualMat = { _ghostMat, _ghostMat };

            for (int i = 0; i < _ghostRenderers.Length; i++)
            {
                Renderer r = _ghostRenderers[i];
                if (r == null) continue;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;

                int subCount = r.sharedMaterials != null ? r.sharedMaterials.Length : 1;
                if (subCount <= 1)
                {
                    r.sharedMaterials = singleMat;
                }
                else if (subCount == 2)
                {
                    r.sharedMaterials = dualMat;
                }
                else
                {
                    var mats = new Material[subCount];
                    for (int m = 0; m < subCount; m++) mats[m] = _ghostMat;
                    r.sharedMaterials = mats;
                }
            }
            _ghostRenderersVisible = true;
        }

        // ================================================================================
        //  BINARY STORAGE (VERSIONED, LENGTH-CHECKED, CHECKSUMMED, ATOMIC SWAP)
        // ================================================================================

        static bool TrySaveGhost(int levelIndex, VehicleType vehicle, WaypointTrack route, Sample[] samples, int count, float lapTime)
        {
            if (route == null || samples == null || count < MinSamples || count > MaxSamples) return false;
            if (float.IsNaN(lapTime) || float.IsInfinity(lapTime) || lapTime < MinValidLapSeconds || lapTime > MaxDurationSeconds)
                return false;

            string dir = GhostDirectory;
            string finalPath = GhostFilePath(levelIndex, vehicle);
            string tmpPath = finalPath + ".tmp";

            try
            {
                Directory.CreateDirectory(dir);

                // Compute bounding box center so int16 position quantisation keeps maximum precision.
                Vector3 min = samples[0].Pos;
                Vector3 max = min;
                for (int i = 1; i < count; i++)
                {
                    Vector3 p = samples[i].Pos;
                    if (p.x < min.x) min.x = p.x; else if (p.x > max.x) max.x = p.x;
                    if (p.y < min.y) min.y = p.y; else if (p.y > max.y) max.y = p.y;
                    if (p.z < min.z) min.z = p.z; else if (p.z > max.z) max.z = p.z;
                }
                Vector3 origin = (min + max) * 0.5f;
                Vector3 halfExtent = (max - min) * 0.5f;
                float maxExtent = Mathf.Max(1f, Mathf.Max(halfExtent.x, Mathf.Max(halfExtent.y, halfExtent.z)));
                // 2 cm precision up to ±655 m from lap center; gracefully scales down on huge maps.
                float posScale = Mathf.Min(50f, 32760f / maxExtent);

                int payloadSize = count * SampleBytes;
                var fileBytes = new byte[HeaderBytes + payloadSize];

                using (var ms = new MemoryStream(fileBytes, true))
                using (var bw = new BinaryWriter(ms))
                {
                    // Reserve header space; write payload first so we can hash it cleanly.
                    ms.Position = HeaderBytes;
                    for (int i = 0; i < count; i++)
                    {
                        Sample s = samples[i];
                        Vector3 rel = (s.Pos - origin) * posScale;
                        short px = ClampShort(rel.x);
                        short py = ClampShort(rel.y);
                        short pz = ClampShort(rel.z);

                        Quaternion q = NormalizeShortestHemisphere(s.Rot);
                        short qx = ClampShort(q.x * 32767f);
                        short qy = ClampShort(q.y * 32767f);
                        short qz = ClampShort(q.z * 32767f);
                        short qw = ClampShort(q.w * 32767f);

                        short bankQ = ClampShort(Mathf.Clamp(s.BankDeg, -180f, 180f) * 100f);
                        sbyte steerQ = (sbyte)Mathf.Clamp(Mathf.RoundToInt(s.Steer * 127f), -127, 127);

                        bw.Write(px);
                        bw.Write(py);
                        bw.Write(pz);
                        bw.Write(qx);
                        bw.Write(qy);
                        bw.Write(qz);
                        bw.Write(qw);
                        bw.Write(bankQ);
                        bw.Write(steerQ);
                        bw.Write(s.Flags);
                    }

                    uint checksum = ComputeFnv1a(fileBytes, HeaderBytes, payloadSize);

                    ms.Position = 0;
                    bw.Write(FileMagic);
                    bw.Write(FileVersion);
                    bw.Write((ushort)SampleRate);
                    bw.Write(levelIndex);
                    bw.Write((int)vehicle);
                    bw.Write(lapTime);
                    bw.Write(origin.x);
                    bw.Write(origin.y);
                    bw.Write(origin.z);
                    bw.Write(posScale);
                    bw.Write(count);
                    bw.Write(checksum);
                    WriteRoute(bw, route);
                }

                // Write completely to temp file first, flush to storage, then swap into place.
                using (var fs = new FileStream(tmpPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    fs.Write(fileBytes, 0, fileBytes.Length);
                    fs.Flush(true);
                }

                SwapTempFile(tmpPath, finalPath);
                return true;
            }
            catch (Exception)
            {
                TryDeleteSilent(tmpPath);
                return false;
            }
        }

        static bool TryLoadGhost(int expectedLevel, VehicleType expectedVehicle, WaypointTrack route, Sample[] dest, out int outCount, out float outLapTime)
        {
            outCount = 0;
            outLapTime = 0f;

            string path = GhostFilePath(expectedLevel, expectedVehicle);
            try
            {
                if (!File.Exists(path)) return false;

                var info = new FileInfo(path);
                long maxAllowedBytes = HeaderBytes + (long)MaxSamples * SampleBytes;
                if (info.Length < HeaderBytes + MinSamples * SampleBytes || info.Length > maxAllowedBytes)
                    return false;

                byte[] bytes = File.ReadAllBytes(path);
                if (bytes == null || bytes.Length < HeaderBytes) return false;

                using (var ms = new MemoryStream(bytes, false))
                using (var br = new BinaryReader(ms))
                {
                    int magic = br.ReadInt32();
                    if (magic != FileMagic) return false;

                    ushort version = br.ReadUInt16();
                    if (version != FileVersion) return false;

                    ushort rate = br.ReadUInt16();
                    if (rate != SampleRate) return false;

                    int level = br.ReadInt32();
                    int veh = br.ReadInt32();
                    if (level != expectedLevel || veh != (int)expectedVehicle) return false;

                    float lapTime = br.ReadSingle();
                    if (float.IsNaN(lapTime) || float.IsInfinity(lapTime)
                        || lapTime < MinValidLapSeconds || lapTime > MaxDurationSeconds)
                        return false;

                    float ox = br.ReadSingle();
                    float oy = br.ReadSingle();
                    float oz = br.ReadSingle();
                    float posScale = br.ReadSingle();
                    if (!IsFinite(ox) || !IsFinite(oy) || !IsFinite(oz)
                        || !IsFinite(posScale) || posScale < 0.01f || posScale > 1000f)
                        return false;

                    int count = br.ReadInt32();
                    if (count < MinSamples || count > MaxSamples || count > dest.Length)
                        return false;

                    uint expectedChecksum = br.ReadUInt32();
                    if (!SameRoute(br, route)) return false;

                    int expectedByteLength = HeaderBytes + count * SampleBytes;
                    if (bytes.Length != expectedByteLength) return false;

                    uint actualChecksum = ComputeFnv1a(bytes, HeaderBytes, count * SampleBytes);
                    if (actualChecksum != expectedChecksum) return false;

                    Vector3 origin = new Vector3(ox, oy, oz);
                    float invPosScale = 1f / posScale;
                    const float invQuatScale = 1f / 32767f;
                    const float invSteerScale = 1f / 127f;

                    for (int i = 0; i < count; i++)
                    {
                        float px = origin.x + br.ReadInt16() * invPosScale;
                        float py = origin.y + br.ReadInt16() * invPosScale;
                        float pz = origin.z + br.ReadInt16() * invPosScale;

                        float qx = br.ReadInt16() * invQuatScale;
                        float qy = br.ReadInt16() * invQuatScale;
                        float qz = br.ReadInt16() * invQuatScale;
                        float qw = br.ReadInt16() * invQuatScale;

                        float bankDeg = br.ReadInt16() * 0.01f;
                        float steer = Mathf.Clamp(br.ReadSByte() * invSteerScale, -1f, 1f);
                        byte flags = br.ReadByte();

                        dest[i] = new Sample
                        {
                            Pos = new Vector3(px, py, pz),
                            Rot = NormalizeShortestHemisphere(new Quaternion(qx, qy, qz, qw)),
                            BankDeg = bankDeg,
                            Steer = steer,
                            Flags = flags
                        };
                    }

                    outCount = count;
                    outLapTime = lapTime;
                    return true;
                }
            }
            catch (Exception)
            {
                outCount = 0;
                outLapTime = 0f;
                return false;
            }
        }

        /// <summary>The course a lap was driven on: its length and points spread evenly round it.</summary>
        public static void WriteRoute(BinaryWriter bw, WaypointTrack route)
        {
            bw.Write(route.TotalLength);
            for (int i = 0; i < RoutePoints; i++)
            {
                Vector3 p = route.Point(i * route.Count / RoutePoints);
                bw.Write(p.x);
                bw.Write(p.y);
                bw.Write(p.z);
            }
        }

        /// <summary>
        /// False when the course has another shape now: such a lap would drive through the scenery, and its time
        /// could never be beaten where the old course was shorter. The next lap then takes its place.
        /// </summary>
        public static bool SameRoute(BinaryReader br, WaypointTrack route)
        {
            if (route == null || route.Count == 0) return false;
            bool same = Mathf.Abs(br.ReadSingle() - route.TotalLength) <= RouteTolerance * 2f;
            for (int i = 0; i < RoutePoints; i++)
            {
                var p = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                // Written this way round so that a broken number counts as another course too.
                if (!((p - route.Point(i * route.Count / RoutePoints)).sqrMagnitude <= RouteTolerance * RouteTolerance))
                    same = false;
            }
            return same;
        }

        static void SwapTempFile(string tmpPath, string finalPath)
        {
            if (!File.Exists(finalPath))
            {
                File.Move(tmpPath, finalPath);
                return;
            }

            try
            {
                File.Replace(tmpPath, finalPath, null);
            }
            catch (Exception)
            {
                // Fallback for filesystems where File.Replace is unsupported (e.g. some Android mounts).
                File.Delete(finalPath);
                File.Move(tmpPath, finalPath);
            }
        }

        static void TryDeleteSilent(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                    File.Delete(path);
            }
            catch (Exception)
            {
            }
        }

        static uint ComputeFnv1a(byte[] data, int offset, int length)
        {
            uint hash = 2166136261u;
            int end = offset + length;
            for (int i = offset; i < end; i++)
            {
                hash ^= data[i];
                hash *= 16777619u;
            }
            return hash;
        }

        // ================================================================================
        //  MATH & HELPERS
        // ================================================================================

        void EnsureBuffers()
        {
            if (_recordBuf == null) _recordBuf = new Sample[MaxSamples];
            if (_playBuf == null) _playBuf = new Sample[MaxSamples];
            if (_playDist == null) _playDist = new float[MaxSamples];
        }

        static bool IsBattleLevel(int levelIndex)
        {
            if (levelIndex >= 0 && levelIndex < Levels.All.Length && Levels.All[levelIndex].Battle)
                return true;
            if (GameDirector.Instance != null && GameDirector.Instance.Arena != null)
                return true;
            return false;
        }

        static short ClampShort(float value)
        {
            int iv = Mathf.RoundToInt(value);
            if (iv < -32767) return -32767;
            if (iv > 32767) return 32767;
            return (short)iv;
        }

        static bool IsFinite(float v)
        {
            return !float.IsNaN(v) && !float.IsInfinity(v);
        }

        static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * ((2f * p1)
                + (-p0 + p2) * t
                + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2
                + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        static Quaternion SlerpShortest(Quaternion a, Quaternion b, float t)
        {
            if (Quaternion.Dot(a, b) < 0f)
                b = new Quaternion(-b.x, -b.y, -b.z, -b.w);
            return Quaternion.Slerp(a, b, t);
        }
    }
}
