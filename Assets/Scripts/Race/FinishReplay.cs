using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace CartoonRacer
{
    /// <summary>
    /// Slow-motion finish-line replay: 2.6 s (unscaled) of eased slow motion (1.0 -> 0.28 -> 1.0)
    /// across three collision-checked trackside camera cuts that keep the player's machine in frame
    /// and out of scenery, walls and water. Any tap or key skips immediately.
    /// Guarantees restoration of <see cref="Time.timeScale"/> and <see cref="Time.fixedDeltaTime"/>
    /// across every exit path (completion, skip, cancel, scene change, disable, pause, exception).
    /// Zero per-frame allocations.
    /// </summary>
    public class FinishReplay : MonoBehaviour
    {
        public const string ReducedEffectsPrefKey = "cr_reduced_effects";
        public const float TotalDuration = 2.6f;
        public const float SlowTimeScale = 0.28f;

        const float EaseInFraction = 0.18f;
        const float EaseOutStartFraction = 0.72f;
        const float Cut1Time = 0.90f;
        const float Cut2Time = 1.80f;
        const float SkipGraceSeconds = 0.25f;

        const float MinFixedDelta = 0.004f;
        const float FallbackFixedDelta = 0.02f;

        const float CamSphereRadius = 0.42f;
        const float CamPullMargin = 0.35f;
        const float MinDistToTarget = 2.8f;
        const float MinGroundClearance = 1.25f;
        const float MinWaterClearance = 1.45f;
        const float CalmCameraFov = 58f;

        // Shared narrow-screen adaptation (identical formula to CameraFollow: untouched >= 1.9, <= +9 deg vFOV & pull-back below 1.9).
        const float NarrowAspectThreshold = 1.9f;
        const float NarrowTabletRefAspect = 4f / 3f;
        const float MaxNarrowFovAdd = 9.0f;
        const float NarrowTargetEffAspect = 2.12f;
        const float MaxNarrowDistScale = 1.85f;
        const float NarrowHeightScaleShare = 0.72f;
        const float AspectSmoothRate = 8.0f;
        const float MaxReplayFov = 78f;

        // ---- Reduced effects preference & global time safety guard ---------------------
        static bool _reducedLoaded;
        static bool _reducedPref;

        /// <summary>Non-persistent override for tests/tools (null = use saved value).</summary>
        public static bool? ReducedEffectsOverride;

        static bool _canonicalFixedCaptured;
        static float _canonicalFixedDelta = FallbackFixedDelta;
        static bool _globalTimeOverridden;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _reducedLoaded = false;
            _reducedPref = false;
            ReducedEffectsOverride = null;
            _canonicalFixedCaptured = false;
            _canonicalFixedDelta = FallbackFixedDelta;
            _globalTimeOverridden = false;
        }

        static void EnsureReducedLoaded()
        {
            if (_reducedLoaded) return;
            _reducedLoaded = true;
            _reducedPref = PlayerPrefs.GetInt(ReducedEffectsPrefKey, 0) != 0;
        }

        /// <summary>
        /// Accessibility setting (<c>cr_reduced_effects</c>, default off).
        /// When enabled, finish replay uses no slow motion and one calm camera angle only.
        /// </summary>
        public static bool ReducedEffects
        {
            get
            {
                if (ReducedEffectsOverride.HasValue) return ReducedEffectsOverride.Value;
                EnsureReducedLoaded();
                return _reducedPref;
            }
            set
            {
                EnsureReducedLoaded();
                _reducedPref = value;
                if (!IsAutomatedRun())
                {
                    PlayerPrefs.SetInt(ReducedEffectsPrefKey, value ? 1 : 0);
                    PlayerPrefs.Save();
                }
            }
        }

        static bool IsAutomatedRun()
        {
            if (AutoShot.Active) return true;
#if UNITY_STANDALONE || UNITY_EDITOR
            if (PromoShot.Active) return true;
#endif
            if (Application.isBatchMode) return true;
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return true;
            return false;
        }

        // ---- public state --------------------------------------------------------------
        public bool IsPlaying { get { return _playing; } }

        // ---- preallocated physics cast buffers (zero GC per frame) ---------------------
        readonly RaycastHit[] _sphereHits = new RaycastHit[24];
        readonly RaycastHit[] _groundHits = new RaycastHit[16];
        readonly Collider[] _overlapHits = new Collider[16];

        // ---- runtime state -------------------------------------------------------------
        bool _playing;
        bool _reducedMode;
        float _elapsed;
        int _activeCut = -1;

        Transform _target;
        CarController _targetCar;
        WaypointTrack _track;
        bool _isWaterLevel;
        bool _isPlaneLevel;

        Camera _cam;
        CameraFollow _camFollow;
        bool _savedCamFollowEnabled;
        float _savedFov = 62f;
        bool _cameraCaptured;

        float _savedTimeScale = 1f;
        float _savedFixedDelta = FallbackFixedDelta;
        bool _timeOverridden;
        float _lastAppliedTimeScale = 1f;

        Action _onDone;

        // Current cut framing state
        Vector3 _cutAnchorPos;
        Vector3 _cutDriftVel;
        Vector3 _camCurrentPos;
        Quaternion _camCurrentRot;
        float _cutBaseFov = 52f;
        float _cutDistScale = 1f;
        float _smoothAspect = 16f / 9f;
        bool _calmCamInitialized;

        void Awake()
        {
            CaptureCanonicalFixedDeltaIfClean();
        }

        void OnEnable()
        {
            SceneManager.activeSceneChanged -= HandleActiveSceneChanged;
            SceneManager.activeSceneChanged += HandleActiveSceneChanged;
        }

        void OnDisable()
        {
            SceneManager.activeSceneChanged -= HandleActiveSceneChanged;
            ForceRestoreAndStop(false);
        }

        void OnDestroy()
        {
            SceneManager.activeSceneChanged -= HandleActiveSceneChanged;
            ForceRestoreAndStop(false);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && _playing)
                ForceRestoreAndStop(true);
        }

        void OnApplicationQuit()
        {
            ForceRestoreAndStop(false);
        }

        void HandleActiveSceneChanged(Scene prev, Scene next)
        {
            ForceRestoreAndStop(false);
        }

        // ================================================================================
        //  PUBLIC API
        // ================================================================================

        /// <summary>Starts the finish replay focusing on <paramref name="target"/>.</summary>
        public void Play(Transform target, CameraFollow camera, Action onDone)
        {
            Camera cam = camera != null ? camera.GetComponent<Camera>() : null;
            if (cam == null && camera != null) cam = camera.GetComponentInChildren<Camera>();
            if (cam == null) cam = Camera.main;
            BeginInternal(target, cam, camera, onDone);
        }

        /// <summary>Starts the finish replay using a <see cref="Camera"/> reference.</summary>
        public void Play(Transform target, Camera camera, Action onDone)
        {
            Camera cam = camera != null ? camera : Camera.main;
            CameraFollow follow = cam != null ? cam.GetComponent<CameraFollow>() : null;
            BeginInternal(target, cam, follow, onDone);
        }

        /// <summary>Convenience overload accepting <see cref="CarController"/> directly.</summary>
        public void Play(CarController target, CameraFollow camera, Action onDone)
        {
            Play(target != null ? target.transform : null, camera, onDone);
        }

        /// <summary>Convenience overload accepting <see cref="CarController"/> and <see cref="Camera"/>.</summary>
        public void Play(CarController target, Camera camera, Action onDone)
        {
            Play(target != null ? target.transform : null, camera, onDone);
        }

        /// <summary>Skips the replay immediately, restoring time &amp; camera and invoking <c>onDone</c>.</summary>
        public void Skip()
        {
            if (!_playing) return;
            ForceRestoreAndStop(true);
        }

        /// <summary>Cancels the replay immediately (e.g. on restart or menu) without invoking <c>onDone</c>.</summary>
        public void Cancel()
        {
            ForceRestoreAndStop(false);
        }

        // ================================================================================
        //  LIFECYCLE & TIME SCALE MANAGEMENT
        // ================================================================================

        void BeginInternal(Transform target, Camera cam, CameraFollow follow, Action onDone)
        {
            // Cleanly cancel any previous in-flight replay without triggering stale callbacks.
            ForceRestoreAndStop(false);

            if (target == null || cam == null || IsAutomatedRun())
            {
                InvokeCallbackSafe(onDone);
                return;
            }

            try
            {
                CaptureCanonicalFixedDeltaIfClean();

                _target = target;
                _targetCar = target.GetComponent<CarController>();
                if (_targetCar == null) _targetCar = target.GetComponentInParent<CarController>();

                _track = _targetCar != null ? _targetCar.TrackRef : null;
                TrackDefinition trackDef = null;
                RaceManager rm = RaceManager.Instance;
                if (rm != null && rm.Track != null)
                {
                    if (_track == null) _track = rm.Track.Waypoints;
                    trackDef = rm.Track.Definition;
                }

                _isWaterLevel = (_targetCar != null && _targetCar.Vehicle.IsWater())
                    || (trackDef != null && trackDef.Surface == SurfaceType.Water);
                _isPlaneLevel = _targetCar != null && _targetCar.Vehicle == VehicleType.Plane;

                _cam = cam;
                _camFollow = follow != null ? follow : cam.GetComponent<CameraFollow>();
                _savedFov = _cam.fieldOfView;
                _savedCamFollowEnabled = _camFollow != null && _camFollow.enabled;
                if (_camFollow != null) _camFollow.enabled = false;
                _cameraCaptured = true;

                _reducedMode = ReducedEffects;
                _onDone = onDone;
                _elapsed = 0f;
                _activeCut = -1;
                _calmCamInitialized = false;
                _smoothAspect = ResolveViewportAspect();
                _cutDistScale = 1f;

                if (!_reducedMode)
                {
                    _savedTimeScale = Time.timeScale > 0.05f ? Time.timeScale : 1f;
                    _savedFixedDelta = _canonicalFixedDelta;
                    _timeOverridden = true;
                    _globalTimeOverridden = true;
                    ApplyTimeScale(1f);
                }

                _playing = true;
                SelectCut(0);
                ApplyCameraFrame(0f);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                ForceRestoreAndStop(true);
            }
        }

        void Update()
        {
            if (!_playing) return;

            try
            {
                if (_target == null || _cam == null)
                {
                    ForceRestoreAndStop(true);
                    return;
                }

                // External pause guard: if something froze Time.timeScale to 0 during slow-mo,
                // immediately restore fixedDeltaTime & timeScale and end cleanly.
                if (_timeOverridden && Time.timeScale <= 0.0001f && _lastAppliedTimeScale > 0.05f)
                {
                    ForceRestoreAndStop(true);
                    return;
                }

                float udt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.1f);
                _elapsed += udt;

                if (_elapsed >= SkipGraceSeconds && CheckSkipPressed())
                {
                    ForceRestoreAndStop(true);
                    return;
                }

                if (_elapsed >= TotalDuration)
                {
                    ForceRestoreAndStop(true);
                    return;
                }

                if (!_reducedMode)
                {
                    float u = Mathf.Clamp01(_elapsed / TotalDuration);
                    float scale = EvaluateTimeScaleCurve(u);
                    ApplyTimeScale(scale);

                    int desiredCut = _elapsed < Cut1Time ? 0 : (_elapsed < Cut2Time ? 1 : 2);
                    if (desiredCut != _activeCut)
                        SelectCut(desiredCut);
                }
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                ForceRestoreAndStop(true);
            }
        }

        void LateUpdate()
        {
            if (!_playing) return;

            try
            {
                if (_target == null || _cam == null)
                {
                    ForceRestoreAndStop(true);
                    return;
                }

                float udt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.1f);
                ApplyCameraFrame(udt);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                ForceRestoreAndStop(true);
            }
        }

        static float EvaluateTimeScaleCurve(float u)
        {
            if (u < EaseInFraction)
            {
                float k = Mathf.SmoothStep(0f, 1f, u / EaseInFraction);
                return Mathf.Lerp(1f, SlowTimeScale, k);
            }
            if (u < EaseOutStartFraction)
            {
                return SlowTimeScale;
            }
            float outK = Mathf.SmoothStep(0f, 1f, (u - EaseOutStartFraction) / (1f - EaseOutStartFraction));
            return Mathf.Lerp(SlowTimeScale, 1f, outK);
        }

        /// <summary>
        /// Scales <see cref="Time.fixedDeltaTime"/> proportionally with <see cref="Time.timeScale"/>
        /// (clamped to [0.004 s, canonicalFixedDelta]) so physics maintains a steady real-time step
        /// rate during slow motion without interpolation stutter or solver instability.
        /// </summary>
        void ApplyTimeScale(float scale)
        {
            float clampedScale = Mathf.Clamp(scale, 0.10f, 1f);
            float baseFixed = _savedFixedDelta > 0.001f ? _savedFixedDelta : FallbackFixedDelta;
            float scaledFixed = Mathf.Clamp(baseFixed * clampedScale, MinFixedDelta, baseFixed);

            Time.timeScale = clampedScale;
            Time.fixedDeltaTime = scaledFixed;
            _lastAppliedTimeScale = clampedScale;
        }

        void CaptureCanonicalFixedDeltaIfClean()
        {
            if (!_globalTimeOverridden && !_canonicalFixedCaptured)
            {
                float current = Time.fixedDeltaTime;
                if (current >= 0.005f && current <= 0.1f)
                    _canonicalFixedDelta = current;
                else
                    _canonicalFixedDelta = FallbackFixedDelta;
                _canonicalFixedCaptured = true;
            }
        }

        void ForceRestoreAndStop(bool invokeCallback)
        {
            Action callback = invokeCallback ? _onDone : null;
            _onDone = null;
            _playing = false;
            _activeCut = -1;

            if (_timeOverridden)
            {
                _timeOverridden = false;
                _globalTimeOverridden = false;
                Time.timeScale = _savedTimeScale > 0.05f ? _savedTimeScale : 1f;
                Time.fixedDeltaTime = _savedFixedDelta > 0.001f ? _savedFixedDelta : FallbackFixedDelta;
                _lastAppliedTimeScale = Time.timeScale;
            }

            if (_cameraCaptured)
            {
                _cameraCaptured = false;
                if (_cam != null)
                    _cam.fieldOfView = _savedFov;
                if (_camFollow != null)
                    _camFollow.enabled = _savedCamFollowEnabled;
            }

            _target = null;
            _targetCar = null;
            _track = null;
            _cam = null;
            _camFollow = null;

            InvokeCallbackSafe(callback);
        }

        static void InvokeCallbackSafe(Action callback)
        {
            if (callback == null) return;
            try
            {
                callback();
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
        }

        // ================================================================================
        //  CAMERA CUTS & COLLISION SAFETY (SPHERE CASTS + OVERLAP + WATER/GROUND FLOOR)
        // ================================================================================

        void SelectCut(int cutIndex)
        {
            _activeCut = cutIndex;
            if (_target == null) return;

            Vector3 aimPoint = GetAimPoint();
            Vector3 fwd, right, courseCenter;
            float halfWidth;
            ResolveTrackFrame(_target.position, out fwd, out right, out courseCenter, out halfWidth);

            if (_reducedMode)
            {
                // Single calm elevated three-quarter camera: no cuts, no sudden motion.
                _cutBaseFov = CalmCameraFov;
                float calmFov, calmDistScale, calmHeightScale;
                ComputeNarrowScreenAdaptation(_cutBaseFov, out calmFov, out calmDistScale, out calmHeightScale);
                _cutDistScale = calmDistScale;
                Vector3 calmDesired = _target.position
                    - fwd * (8.6f * calmDistScale)
                    + right * (2.6f * calmDistScale)
                    + Vector3.up * (4.2f * calmHeightScale);
                _cutAnchorPos = ValidateCameraPosition(aimPoint, calmDesired, courseCenter.y);
                _cutDriftVel = Vector3.zero;
                _camCurrentPos = _cutAnchorPos;
                _camCurrentRot = LookAtAim(_camCurrentPos, aimPoint, fwd);
                _calmCamInitialized = true;
                return;
            }

            // Keep lateral offset comfortably inside the track corridor so walls rarely intrude.
            float sideDist = Mathf.Clamp(halfWidth * 0.68f, 3.6f, 6.4f);

            // Slight forward lead based on how fast the vehicle is coasting across the line.
            float speed = _targetCar != null && _targetCar.Body != null
                ? Mathf.Clamp(_targetCar.Body.linearVelocity.magnitude, 0f, 38f)
                : 16f;
            float lead = Mathf.Clamp(speed * 0.24f, 3.5f, 8.5f);

            float prefSide;
            float forwardOffset;
            float heightOffset;
            Vector3 drift;

            switch (cutIndex)
            {
                case 0:
                    // Cut 0: low hero trackside camera on the right ahead of the line.
                    prefSide = 1f;
                    forwardOffset = lead + 2.2f;
                    heightOffset = _isPlaneLevel ? 1.0f : 1.75f;
                    _cutBaseFov = 50f;
                    drift = right * 0.45f + Vector3.up * 0.15f;
                    break;

                case 1:
                    // Cut 1: opposite-side low-mid sweeping angle ahead-left.
                    prefSide = -1f;
                    forwardOffset = lead + 1.4f;
                    heightOffset = _isPlaneLevel ? 1.8f : 2.35f;
                    _cutBaseFov = 52f;
                    drift = -right * 0.55f + fwd * 0.6f;
                    break;

                default:
                    // Cut 2: elevated three-quarter victory wide angle pulling softly out.
                    prefSide = 1f;
                    forwardOffset = lead + 4.2f;
                    heightOffset = _isPlaneLevel ? 3.2f : 4.35f;
                    _cutBaseFov = 58f;
                    drift = fwd * 1.1f + Vector3.up * 0.65f;
                    break;
            }

            float cutFov, cutDistScale, cutHeightScale;
            ComputeNarrowScreenAdaptation(_cutBaseFov, out cutFov, out cutDistScale, out cutHeightScale);
            _cutDistScale = cutDistScale;

            float scaledSideDist = Mathf.Min(sideDist * cutDistScale, Mathf.Max(sideDist, halfWidth * 0.88f));
            float scaledForward = forwardOffset * cutDistScale;
            float scaledHeight = heightOffset * cutHeightScale;

            float baseY = _isPlaneLevel ? _target.position.y : courseCenter.y;
            Vector3 chosen;
            if (!TryPickSafeCutPosition(aimPoint, _target.position, fwd, right, baseY,
                prefSide, scaledSideDist, scaledForward, scaledHeight, cutDistScale, out chosen))
            {
                // Guaranteed safe fallback right behind/above the target.
                Vector3 fallback = _target.position
                    - fwd * (6.5f * cutDistScale)
                    + Vector3.up * (3.8f * cutHeightScale);
                chosen = ValidateCameraPosition(aimPoint, fallback, baseY);
            }

            _cutAnchorPos = chosen;
            _cutDriftVel = drift;
            _camCurrentPos = chosen;
            _camCurrentRot = LookAtAim(_camCurrentPos, aimPoint, fwd);
        }

        void ApplyCameraFrame(float udt)
        {
            if (_cam == null || _target == null) return;

            UpdateSmoothAspect(udt);

            Vector3 aimPoint = GetAimPoint();
            Vector3 fwd, right, courseCenter;
            float halfWidth;
            ResolveTrackFrame(_target.position, out fwd, out right, out courseCenter, out halfWidth);
            float baseY = _isPlaneLevel ? _target.position.y : courseCenter.y;

            if (_reducedMode)
            {
                float calmFov, calmDistScale, calmHeightScale;
                ComputeNarrowScreenAdaptation(CalmCameraFov, out calmFov, out calmDistScale, out calmHeightScale);
                Vector3 desired = _target.position
                    - fwd * (8.6f * calmDistScale)
                    + right * (2.6f * calmDistScale)
                    + Vector3.up * (4.2f * calmHeightScale);
                Vector3 safe = ValidateCameraPosition(aimPoint, desired, baseY);
                if (!_calmCamInitialized)
                {
                    _camCurrentPos = safe;
                    _calmCamInitialized = true;
                }
                else
                {
                    float posEase = 1f - Mathf.Exp(-3.5f * udt);
                    _camCurrentPos = Vector3.Lerp(_camCurrentPos, safe, posEase);
                    _camCurrentPos = ValidateCameraPosition(aimPoint, _camCurrentPos, baseY);
                }

                Quaternion wantRot = LookAtAim(_camCurrentPos, aimPoint, fwd);
                _camCurrentRot = udt > 0f
                    ? Quaternion.Slerp(_camCurrentRot, wantRot, 1f - Mathf.Exp(-6f * udt))
                    : wantRot;

                _cam.transform.SetPositionAndRotation(_camCurrentPos, _camCurrentRot);
                _cam.fieldOfView = calmFov;
                return;
            }

            // Gentle cinematic camera drift, continuously checked for scenery/walls/water.
            _cutAnchorPos += _cutDriftVel * udt;

            float dummyFov, liveDistScale, dummyHeightScale;
            ComputeNarrowScreenAdaptation(_cutBaseFov, out dummyFov, out liveDistScale, out dummyHeightScale);
            Vector3 desiredAnchor = _cutAnchorPos;
            if (Mathf.Abs(liveDistScale - _cutDistScale) > 0.002f && _cutDistScale > 0.1f)
            {
                float ratio = liveDistScale / _cutDistScale;
                desiredAnchor = aimPoint + (_cutAnchorPos - aimPoint) * ratio;
            }

            Vector3 liveSafe = ValidateCameraPosition(aimPoint, desiredAnchor, baseY);
            _camCurrentPos = liveSafe;

            Quaternion desiredRot = LookAtAim(_camCurrentPos, aimPoint, fwd);
            _camCurrentRot = udt > 0f
                ? Quaternion.Slerp(_camCurrentRot, desiredRot, 1f - Mathf.Exp(-14f * udt))
                : desiredRot;

            _cam.transform.SetPositionAndRotation(_camCurrentPos, _camCurrentRot);

            // Keep the full vehicle comfortably in frame if it whips very close to a trackside cut.
            float dist = Vector3.Distance(_camCurrentPos, aimPoint);
            float baseTargetFov = dist < 5.2f
                ? Mathf.Clamp(_cutBaseFov + (5.2f - dist) * 4.2f, _cutBaseFov, 74f)
                : _cutBaseFov;
            float targetFov, unusedScale, unusedHeight;
            ComputeNarrowScreenAdaptation(baseTargetFov, out targetFov, out unusedScale, out unusedHeight);
            targetFov = Mathf.Min(targetFov, MaxReplayFov);

            _cam.fieldOfView = udt > 0f
                ? Mathf.Lerp(_cam.fieldOfView, targetFov, 1f - Mathf.Exp(-8f * udt))
                : targetFov;
        }

        float ResolveViewportAspect()
        {
            float raw = _cam != null && _cam.aspect > 0.01f
                ? _cam.aspect
                : (float)Screen.width / Mathf.Max(1, Screen.height);
            return Mathf.Clamp(raw, 0.5f, 3.5f);
        }

        void UpdateSmoothAspect(float udt)
        {
            float live = ResolveViewportAspect();
            if (udt <= 0f || Mathf.Abs(live - _smoothAspect) < 0.0005f)
                _smoothAspect = live;
            else
                _smoothAspect = Mathf.Lerp(_smoothAspect, live, 1f - Mathf.Exp(-AspectSmoothRate * udt));
        }

        void ComputeNarrowScreenAdaptation(
            float baseVFovDeg,
            out float effectiveFovDeg,
            out float distScale,
            out float heightScale)
        {
            float aspect = Mathf.Max(_smoothAspect, 0.5f);
            if (aspect >= NarrowAspectThreshold)
            {
                effectiveFovDeg = baseVFovDeg;
                distScale = 1f;
                heightScale = 1f;
                return;
            }

            float t = Mathf.Clamp01((NarrowAspectThreshold - aspect) / (NarrowAspectThreshold - NarrowTabletRefAspect));
            float fovAdd = t * MaxNarrowFovAdd;
            effectiveFovDeg = Mathf.Min(baseVFovDeg + fovAdd, MaxReplayFov);

            float baseTanHalf = Mathf.Tan(baseVFovDeg * 0.5f * Mathf.Deg2Rad);
            float effTanHalf = Mathf.Tan(effectiveFovDeg * 0.5f * Mathf.Deg2Rad);
            float tanRatio = baseTanHalf > 0.001f ? (effTanHalf / baseTanHalf) : 1f;

            float targetEffAspect = Mathf.Lerp(NarrowAspectThreshold, NarrowTargetEffAspect, t);
            distScale = Mathf.Clamp(targetEffAspect / Mathf.Max(0.2f, aspect * tanRatio), 1f, MaxNarrowDistScale);
            heightScale = Mathf.Lerp(1f, distScale, NarrowHeightScaleShare);
        }

        bool TryPickSafeCutPosition(
            Vector3 aimPoint,
            Vector3 targetPos,
            Vector3 fwd,
            Vector3 right,
            float baseY,
            float prefSide,
            float sideDist,
            float forwardOffset,
            float heightOffset,
            float distScale,
            out Vector3 bestPos)
        {
            // Candidate order: preferred side -> opposite side -> higher preferred side -> rear 3/4.
            for (int attempt = 0; attempt < 5; attempt++)
            {
                Vector3 candidate;
                switch (attempt)
                {
                    case 0:
                        candidate = targetPos + fwd * forwardOffset + right * (prefSide * sideDist);
                        candidate.y = baseY + heightOffset;
                        break;
                    case 1:
                        candidate = targetPos + fwd * forwardOffset - right * (prefSide * sideDist);
                        candidate.y = baseY + heightOffset;
                        break;
                    case 2:
                        candidate = targetPos + fwd * (forwardOffset * 0.65f) + right * (prefSide * sideDist * 0.7f);
                        candidate.y = baseY + heightOffset + 2.0f;
                        break;
                    case 3:
                        candidate = targetPos - fwd * (6.5f * distScale) + right * (prefSide * sideDist * 0.75f);
                        candidate.y = baseY + heightOffset + 1.4f;
                        break;
                    default:
                        candidate = targetPos - fwd * (7.2f * distScale);
                        candidate.y = baseY + 4.2f * Mathf.Lerp(1f, distScale, NarrowHeightScaleShare);
                        break;
                }

                Vector3 safe = ValidateCameraPosition(aimPoint, candidate, baseY);
                if ((safe - aimPoint).sqrMagnitude >= MinDistToTarget * MinDistToTarget
                    && !IsInsideSolid(safe))
                {
                    bestPos = safe;
                    return true;
                }
            }

            bestPos = Vector3.zero;
            return false;
        }

        Vector3 ValidateCameraPosition(Vector3 aimPoint, Vector3 desiredPos, float courseY)
        {
            Vector3 pos = desiredPos;

            // 1. Enforce minimum clearance above water surface (including wave crests) and terrain.
            float minY = ResolveMinimumSafeY(pos, courseY);
            if (pos.y < minY) pos.y = minY;

            // 2. Sphere-cast from the vehicle toward the camera so walls/trees/arches/rocks never block or swallow it.
            Vector3 toCam = pos - aimPoint;
            float dist = toCam.magnitude;
            if (dist > 0.01f)
            {
                Vector3 dir = toCam / dist;
                int hits = Physics.SphereCastNonAlloc(
                    aimPoint, CamSphereRadius, dir, _sphereHits, dist, ~0, QueryTriggerInteraction.Ignore);

                float closest = dist;
                bool blocked = false;
                for (int i = 0; i < hits; i++)
                {
                    RaycastHit hit = _sphereHits[i];
                    if (IsIgnoredCollider(hit.collider, hit.rigidbody)) continue;
                    if (hit.distance < closest)
                    {
                        closest = hit.distance;
                        blocked = true;
                    }
                }

                if (blocked)
                {
                    float safeDist = Mathf.Max(1.6f, closest - CamPullMargin);
                    pos = aimPoint + dir * safeDist;
                    float pulledMinY = ResolveMinimumSafeY(pos, courseY);
                    if (pos.y < pulledMinY) pos.y = pulledMinY;
                }
            }

            // 3. Final overlap lift if the pulled position still clips an angled wall or overhanging mesh.
            if (IsInsideSolid(pos))
            {
                Vector3 lifted = pos + Vector3.up * 1.6f;
                if (!IsInsideSolid(lifted))
                    pos = lifted;
                else
                    pos = Vector3.Lerp(aimPoint + Vector3.up * 1.4f, pos, 0.5f);
            }

            return pos;
        }

        float ResolveMinimumSafeY(Vector3 pos, float courseY)
        {
            float minY = courseY + MinGroundClearance;

            if (_isWaterLevel)
            {
                float waveY = courseY + WaterSurface.Height(pos.x, pos.z);
                float waterCeiling = Mathf.Max(waveY, courseY + WaterSurface.Amplitude) + MinWaterClearance;
                if (waterCeiling > minY) minY = waterCeiling;
            }

            // Raycast downward from above candidate to avoid dipping under slopes, hills or bridges.
            Vector3 castOrigin = new Vector3(pos.x, Mathf.Max(pos.y, courseY) + 8f, pos.z);
            int hits = Physics.RaycastNonAlloc(
                castOrigin, Vector3.down, _groundHits, 24f, ~0, QueryTriggerInteraction.Ignore);

            float highestGround = float.NegativeInfinity;
            for (int i = 0; i < hits; i++)
            {
                RaycastHit hit = _groundHits[i];
                if (IsIgnoredCollider(hit.collider, hit.rigidbody)) continue;
                // Only treat upward-facing surfaces below cast ceiling as ground/floor (skip arch roofs).
                if (hit.normal.y < 0.45f) continue;
                if (hit.point.y > pos.y + 1.5f) continue;
                if (hit.point.y > highestGround) highestGround = hit.point.y;
            }

            if (highestGround > float.NegativeInfinity)
            {
                float groundClear = highestGround + MinGroundClearance;
                if (groundClear > minY) minY = groundClear;
            }

            return minY;
        }

        bool IsInsideSolid(Vector3 pos)
        {
            int count = Physics.OverlapSphereNonAlloc(
                pos, CamSphereRadius, _overlapHits, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider col = _overlapHits[i];
                if (IsIgnoredCollider(col, col != null ? col.attachedRigidbody : null)) continue;
                return true;
            }
            return false;
        }

        bool IsIgnoredCollider(Collider col, Rigidbody rb)
        {
            if (col == null) return true;
            Transform t = col.transform;
            if (_target != null && (t == _target || t.IsChildOf(_target))) return true;
            if (rb != null && rb.TryGetComponent(out CarController _)) return true;
            if (col.TryGetComponent(out CarController _)) return true;
            return false;
        }

        Vector3 GetAimPoint()
        {
            float lift = _targetCar != null && _targetCar.Visual != null ? _targetCar.Visual.FoilLift : 0f;
            return _target.position + Vector3.up * ((_isPlaneLevel ? 1.0f : 1.15f) + lift);
        }

        void ResolveTrackFrame(Vector3 pos, out Vector3 fwd, out Vector3 right, out Vector3 courseCenter, out float halfWidth)
        {
            if (_track != null && _track.Count >= 4)
            {
                int idx = _track.NearestIndex(pos);
                courseCenter = _track.Point(idx);
                fwd = _track.Forward(idx);
                fwd.y = 0f;
                if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
                else fwd.Normalize();

                right = _track.Right(idx);
                right.y = 0f;
                if (right.sqrMagnitude < 1e-4f) right = Vector3.Cross(Vector3.up, fwd).normalized;
                else right.Normalize();

                halfWidth = Mathf.Max(4f, _track.Width * 0.5f);
                return;
            }

            courseCenter = pos;
            fwd = _target != null ? _target.forward : Vector3.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
            else fwd.Normalize();
            right = Vector3.Cross(Vector3.up, fwd).normalized;
            halfWidth = 6f;
        }

        static Quaternion LookAtAim(Vector3 camPos, Vector3 aimPoint, Vector3 fallbackFwd)
        {
            Vector3 dir = aimPoint - camPos;
            if (dir.sqrMagnitude < 1e-4f) dir = fallbackFwd.sqrMagnitude > 1e-4f ? fallbackFwd : Vector3.forward;
            return Quaternion.LookRotation(dir.normalized, Vector3.up);
        }

        // ================================================================================
        //  SKIP INPUT (TAP OR ANY KEY, ZERO ALLOCATIONS)
        // ================================================================================

        static bool CheckSkipPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && kb.anyKey.wasPressedThisFrame) return true;

            var touch = Touchscreen.current;
            if (touch != null)
            {
                if (touch.primaryTouch.press.wasPressedThisFrame) return true;
                var touches = touch.touches;
                for (int i = 0; i < touches.Count; i++)
                {
                    if (touches[i].press.wasPressedThisFrame) return true;
                }
            }

            var mouse = Mouse.current;
            if (mouse != null
                && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
                return true;

            var pad = Gamepad.current;
            if (pad != null
                && (pad.buttonSouth.wasPressedThisFrame
                    || pad.buttonEast.wasPressedThisFrame
                    || pad.buttonWest.wasPressedThisFrame
                    || pad.buttonNorth.wasPressedThisFrame
                    || pad.startButton.wasPressedThisFrame))
                return true;

            return false;
#else
            if (UnityEngine.Input.anyKeyDown) return true;
            if (UnityEngine.Input.GetMouseButtonDown(0)) return true;
            for (int i = 0; i < UnityEngine.Input.touchCount; i++)
            {
                if (UnityEngine.Input.GetTouch(i).phase == TouchPhase.Began) return true;
            }
            return false;
#endif
        }
    }
}
