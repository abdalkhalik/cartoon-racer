using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Shared four-wave ocean surface for both boat buoyancy physics and the water shader.
    /// Each wave follows deep-water dispersion: speed = sqrt(g * wavelength / (2 * pi)).
    /// All runtime queries are pure, deterministic functions with zero per-call allocations.
    /// </summary>
    public static class WaterSurface
    {
        public const int WaveCount = 4;

        // ---- Physical & spectrum constants ---------------------------------------------
        const float Gravity = 9.81f;            // m/s^2: gravitational acceleration for deep-water dispersion
        const float TwoPi = Mathf.PI * 2f;      // rad: full wave cycle

        // Relative spectrum across the four directional waves (weights sum to 1.0).
        const float AmpWeight0 = 0.50f;         // unitless: primary swell share of configured peak amplitude
        const float AmpWeight1 = 0.26f;         // unitless: secondary cross-swell share
        const float AmpWeight2 = 0.15f;         // unitless: medium chop share
        const float AmpWeight3 = 0.09f;         // unitless: short surface chop share

        const float Wavelength0 = 24.0f;        // m: primary rolling swell wavelength
        const float Wavelength1 = 15.5f;        // m: secondary oblique swell wavelength
        const float Wavelength2 = 9.2f;         // m: medium chop wavelength
        const float Wavelength3 = 5.4f;         // m: short cross-chop wavelength

        const float AngleOffset0 = 0f;          // deg: primary wave aligned with prevailing wind
        const float AngleOffset1 = 28f;         // deg: secondary swell crossed 28 deg off wind
        const float AngleOffset2 = -37f;        // deg: medium chop crossed -37 deg off wind
        const float AngleOffset3 = 73f;         // deg: short chop crossed 73 deg off wind

        const float DefaultAmplitude = 0.15f;   // m: fallback calm-water amplitude before a track configures it
        const float DefaultWindDegrees = 25f;   // deg: fallback wind heading before a track configures it

        struct Wave
        {
            public float DirX;
            public float DirZ;
            public float Amp;
            public float Wavelength;
            public float K;
            public float Speed;
            public float Omega;
            public Vector4 Packed; // (dir.x, dir.z, amplitude, wavelength)
        }

        static Wave _w0;
        static Wave _w1;
        static Wave _w2;
        static Wave _w3;

        static float _amplitude;
        static float _windDegrees;

        static bool _idsReady;
        static int _wave0Id;
        static int _wave1Id;
        static int _wave2Id;
        static int _wave3Id;
        static int _waveTimeId;
        static int _waterWindId;

        static int _lastPushedFrame = -1;
        static float _lastPushedTime = float.NaN;
        static bool _dirty = true;

        // ---- Deterministic edit-mode audit clock state ---------------------------------
        static int _auditEpoch = 1;
        static int _auditStep;
        static float _auditTime;

        // ---- Cached per-track base-water-height and local calm field -------------------
        static bool _hasTrackField;
        static int _trackFieldRevision;
        static float _gridOriginX;
        static float _gridOriginZ;
        static float _gridInvCell;
        static int _gridW;
        static int _gridH;
        static float _farSeaY;
        static float[] _baseYGrid;
        static float[] _calmGrid;
        static Collider[] _floorColliders;

        /// <summary>Deterministic clock override for headless audits (null uses Time.time).</summary>
        public static float? ManualClock;

        /// <summary>Current wave clock in seconds.</summary>
        public static float Now
        {
            get { return ManualClock.HasValue ? ManualClock.Value : Time.time; }
        }

        /// <summary>Configured combined peak wave amplitude in metres.</summary>
        public static float Amplitude { get { return _amplitude; } }

        /// <summary>Configured prevailing wind direction in degrees.</summary>
        public static float WindDegrees { get { return _windDegrees; } }

        /// <summary>True when a water level has registered its base-height and calm grids.</summary>
        public static bool HasTrackField { get { return _hasTrackField; } }

        /// <summary>Monotonic revision incremented whenever the active track water field changes.</summary>
        public static int TrackFieldRevision { get { return _trackFieldRevision; } }

        /// <summary>
        /// Flat road/shoulder/ground floor colliders registered by <see cref="TrackBuilder"/> on water
        /// levels so boat hulls can ignore the invisible flat floor and drop cleanly into wave troughs.
        /// </summary>
        public static Collider[] FloorColliders { get { return _floorColliders; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            ManualClock = null;
            _auditEpoch = 1;
            _auditStep = 0;
            _auditTime = 0f;
            _lastPushedFrame = -1;
            _lastPushedTime = float.NaN;
            _dirty = true;
            _idsReady = false;
            ClearTrackField();
            Configure(DefaultAmplitude, DefaultWindDegrees);
        }

        static WaterSurface()
        {
            Configure(DefaultAmplitude, DefaultWindDegrees);
        }

        /// <summary>
        /// Sets the overall wave amplitude (metres) and wind heading (degrees) for the four
        /// directional wave components.
        /// </summary>
        public static void Configure(float amplitude, float windDegrees)
        {
            _amplitude = Mathf.Max(0f, amplitude);
            _windDegrees = windDegrees;

            _w0 = MakeWave(windDegrees + AngleOffset0, _amplitude * AmpWeight0, Wavelength0);
            _w1 = MakeWave(windDegrees + AngleOffset1, _amplitude * AmpWeight1, Wavelength1);
            _w2 = MakeWave(windDegrees + AngleOffset2, _amplitude * AmpWeight2, Wavelength2);
            _w3 = MakeWave(windDegrees + AngleOffset3, _amplitude * AmpWeight3, Wavelength3);

            _dirty = true;
            _lastPushedFrame = -1;
        }

        /// <summary>
        /// Registers the cached course base-height and local calm grids for the active water track.
        /// Both the water surface mesh and CPU hull buoyancy read this exact same calm function.
        /// </summary>
        public static void SetTrackField(float originX, float originZ, float cellSize, int gridW, int gridH,
                                         float[] baseYGrid, float[] calmGrid, float farSeaY,
                                         Collider[] floorColliders)
        {
            bool valid = baseYGrid != null && calmGrid != null
                      && gridW >= 2 && gridH >= 2 && cellSize > 0.01f
                      && baseYGrid.Length >= gridW * gridH
                      && calmGrid.Length >= gridW * gridH;

            _hasTrackField = valid;
            _gridOriginX = originX;
            _gridOriginZ = originZ;
            _gridInvCell = valid ? (1f / cellSize) : 0f;
            _gridW = valid ? gridW : 0;
            _gridH = valid ? gridH : 0;
            _baseYGrid = valid ? baseYGrid : null;
            _calmGrid = valid ? calmGrid : null;
            _farSeaY = farSeaY;
            _floorColliders = floorColliders;
            _trackFieldRevision++;
        }

        /// <summary>Clears any cached per-track water height/calm grids (e.g. when loading a land level).</summary>
        public static void ClearTrackField()
        {
            _hasTrackField = false;
            _gridW = 0;
            _gridH = 0;
            _gridInvCell = 0f;
            _baseYGrid = null;
            _calmGrid = null;
            _farSeaY = 0f;
            _floorColliders = null;
            _trackFieldRevision++;
        }

        /// <summary>
        /// Prepares the wave clock for a newly generated level: uses <see cref="Time.time"/> in play
        /// mode, and resets the deterministic manual audit clock to 0 s in edit mode.
        /// </summary>
        public static void ResetAuditClock()
        {
            _auditEpoch++;
            _auditStep = 0;
            _auditTime = 0f;
            if (Application.isPlaying)
                ManualClock = null;
            else
                ManualClock = 0f;
            _dirty = true;
            _lastPushedFrame = -1;
        }

        /// <summary>
        /// Advances <see cref="ManualClock"/> deterministically once per fixed step across all boats
        /// during edit-mode audits when <see cref="Time.time"/> does not advance. No-op in play mode.
        /// </summary>
        public static void StepAuditClock(float dt, ref int agentEpoch, ref int agentStep)
        {
            if (Application.isPlaying) return;

            if (agentEpoch != _auditEpoch)
            {
                agentEpoch = _auditEpoch;
                agentStep = -1;
            }

            // First boat to revisit the current step index starts the next fixed step for all boats.
            if (agentStep == _auditStep)
            {
                if (ManualClock.HasValue) _auditTime = ManualClock.Value;
                _auditStep++;
                _auditTime += dt;
                ManualClock = _auditTime;
                _dirty = true;
            }
            else if (!ManualClock.HasValue)
            {
                ManualClock = _auditTime;
                _dirty = true;
            }

            agentStep = _auditStep;
        }

        static Wave MakeWave(float angleDeg, float amplitude, float wavelength)
        {
            float rad = angleDeg * Mathf.Deg2Rad;
            float dx = Mathf.Sin(rad);
            float dz = Mathf.Cos(rad);
            float k = TwoPi / wavelength;
            float speed = Mathf.Sqrt(Gravity * wavelength / TwoPi);
            float omega = k * speed;

            return new Wave
            {
                DirX = dx,
                DirZ = dz,
                Amp = amplitude,
                Wavelength = wavelength,
                K = k,
                Speed = speed,
                Omega = omega,
                Packed = new Vector4(dx, dz, amplitude, wavelength)
            };
        }

        /// <summary>
        /// Cached undisplaced water elevation (metres) at world (x, z): course height on the
        /// channel, smoothly blending to open-sea elevation further out.
        /// </summary>
        public static float BaseHeight(float x, float z)
        {
            if (!_hasTrackField) return _farSeaY;

            float fx = (x - _gridOriginX) * _gridInvCell;
            float fz = (z - _gridOriginZ) * _gridInvCell;
            if (fx <= 0f || fz <= 0f || fx >= _gridW - 1 || fz >= _gridH - 1)
                return _farSeaY;

            int ix = (int)fx;
            int iz = (int)fz;
            float tx = fx - ix;
            float tz = fz - iz;

            int row0 = iz * _gridW + ix;
            int row1 = row0 + _gridW;
            float y0 = _baseYGrid[row0] + (_baseYGrid[row0 + 1] - _baseYGrid[row0]) * tx;
            float y1 = _baseYGrid[row1] + (_baseYGrid[row1 + 1] - _baseYGrid[row1]) * tx;
            return y0 + (y1 - y0) * tz;
        }

        /// <summary>
        /// Local calm factor at world position (x, z) in 0..1 (0 at start line, docks, shores and
        /// islands; 1 in open channel and open sea). Baked into water mesh vertex alpha as well.
        /// </summary>
        public static float Calm(float x, float z)
        {
            if (!_hasTrackField) return 1f;

            float fx = (x - _gridOriginX) * _gridInvCell;
            float fz = (z - _gridOriginZ) * _gridInvCell;
            if (fx <= 0f || fz <= 0f || fx >= _gridW - 1 || fz >= _gridH - 1)
                return 1f;

            int ix = (int)fx;
            int iz = (int)fz;
            float tx = fx - ix;
            float tz = fz - iz;

            int row0 = iz * _gridW + ix;
            int row1 = row0 + _gridW;
            float c0 = _calmGrid[row0] + (_calmGrid[row0 + 1] - _calmGrid[row0]) * tx;
            float c1 = _calmGrid[row1] + (_calmGrid[row1 + 1] - _calmGrid[row1]) * tx;
            return Mathf.Clamp01(c0 + (c1 - c0) * tz);
        }

        /// <summary>Wave surface displacement (metres) at world (x, z) at <see cref="Now"/>.</summary>
        public static float Height(float x, float z)
        {
            return Height(x, z, Now);
        }

        /// <summary>Wave surface displacement (metres) at world (x, z) at the given time.</summary>
        public static float Height(float x, float z, float time)
        {
            if (_amplitude <= 0f) return 0f;
            float calm = Calm(x, z);
            if (calm <= 0f) return 0f;

            float h =
                _w0.Amp * Mathf.Sin(_w0.K * (x * _w0.DirX + z * _w0.DirZ - _w0.Speed * time)) +
                _w1.Amp * Mathf.Sin(_w1.K * (x * _w1.DirX + z * _w1.DirZ - _w1.Speed * time)) +
                _w2.Amp * Mathf.Sin(_w2.K * (x * _w2.DirX + z * _w2.DirZ - _w2.Speed * time)) +
                _w3.Amp * Mathf.Sin(_w3.K * (x * _w3.DirX + z * _w3.DirZ - _w3.Speed * time));

            return calm * h;
        }

        /// <summary>Upward unit surface normal at world (x, z) at <see cref="Now"/>.</summary>
        public static Vector3 Normal(float x, float z)
        {
            return Normal(x, z, Now);
        }

        /// <summary>Upward unit surface normal at world (x, z) at the given time.</summary>
        public static Vector3 Normal(float x, float z, float time)
        {
            if (_amplitude <= 0f) return Vector3.up;
            float calm = Calm(x, z);
            if (calm <= 0f) return Vector3.up;

            float c0 = _w0.Amp * _w0.K * Mathf.Cos(_w0.K * (x * _w0.DirX + z * _w0.DirZ - _w0.Speed * time));
            float c1 = _w1.Amp * _w1.K * Mathf.Cos(_w1.K * (x * _w1.DirX + z * _w1.DirZ - _w1.Speed * time));
            float c2 = _w2.Amp * _w2.K * Mathf.Cos(_w2.K * (x * _w2.DirX + z * _w2.DirZ - _w2.Speed * time));
            float c3 = _w3.Amp * _w3.K * Mathf.Cos(_w3.K * (x * _w3.DirX + z * _w3.DirZ - _w3.Speed * time));

            float dhdx = calm * (c0 * _w0.DirX + c1 * _w1.DirX + c2 * _w2.DirX + c3 * _w3.DirX);
            float dhdz = calm * (c0 * _w0.DirZ + c1 * _w1.DirZ + c2 * _w2.DirZ + c3 * _w3.DirZ);

            float invLen = 1f / Mathf.Sqrt(dhdx * dhdx + 1f + dhdz * dhdz);
            return new Vector3(-dhdx * invLen, invLen, -dhdz * invLen);
        }

        /// <summary>Vertical speed of the water surface (m/s, up positive) at world (x, z) at <see cref="Now"/>.</summary>
        public static float Velocity(float x, float z)
        {
            return Velocity(x, z, Now);
        }

        /// <summary>Vertical speed of the water surface (m/s, up positive) at world (x, z) at the given time.</summary>
        public static float Velocity(float x, float z, float time)
        {
            if (_amplitude <= 0f) return 0f;
            float calm = Calm(x, z);
            if (calm <= 0f) return 0f;

            float v =
                _w0.Amp * _w0.Omega * Mathf.Cos(_w0.K * (x * _w0.DirX + z * _w0.DirZ - _w0.Speed * time)) +
                _w1.Amp * _w1.Omega * Mathf.Cos(_w1.K * (x * _w1.DirX + z * _w1.DirZ - _w1.Speed * time)) +
                _w2.Amp * _w2.Omega * Mathf.Cos(_w2.K * (x * _w2.DirX + z * _w2.DirZ - _w2.Speed * time)) +
                _w3.Amp * _w3.Omega * Mathf.Cos(_w3.K * (x * _w3.DirX + z * _w3.DirZ - _w3.Speed * time));

            return -calm * v;
        }

        /// <summary>Packed shader descriptor (dir.x, dir.z, amplitude, wavelength) for wave 0..3.</summary>
        public static Vector4 GetWave(int index)
        {
            switch (index)
            {
                case 0: return _w0.Packed;
                case 1: return _w1.Packed;
                case 2: return _w2.Packed;
                case 3: return _w3.Packed;
                default: return Vector4.zero;
            }
        }

        static void EnsureShaderIds()
        {
            if (_idsReady) return;
            _idsReady = true;
            _wave0Id = Shader.PropertyToID("_CRWave0");
            _wave1Id = Shader.PropertyToID("_CRWave1");
            _wave2Id = Shader.PropertyToID("_CRWave2");
            _wave3Id = Shader.PropertyToID("_CRWave3");
            _waveTimeId = Shader.PropertyToID("_CRWaveTime");
            _waterWindId = Shader.PropertyToID("_CRWaterWind");
        }

        /// <summary>
        /// Uploads _CRWave0.._CRWave3 and _CRWaveTime shader globals at most once per rendered frame.
        /// </summary>
        public static void PushToShader()
        {
            int frame = Time.frameCount;
            float time = Now;
            if (!_dirty && frame == _lastPushedFrame && (!ManualClock.HasValue || time == _lastPushedTime))
                return;

            EnsureShaderIds();
            _lastPushedFrame = frame;
            _lastPushedTime = time;
            _dirty = false;

            Shader.SetGlobalVector(_wave0Id, _w0.Packed);
            Shader.SetGlobalVector(_wave1Id, _w1.Packed);
            Shader.SetGlobalVector(_wave2Id, _w2.Packed);
            Shader.SetGlobalVector(_wave3Id, _w3.Packed);
            Shader.SetGlobalFloat(_waveTimeId, time);

            // Purely visual wind/storm vector for CRWater.shader (never alters physics or wave height).
            float windSpeed = Weather.Active ? Weather.WindVector.magnitude : 3.2f;
            float storm01 = (Weather.Active && Weather.Kind == WeatherKind.Storm)
                ? Mathf.Clamp01(Weather.Intensity)
                : 0f;
            Shader.SetGlobalVector(_waterWindId, new Vector4(_w0.DirX, _w0.DirZ, windSpeed, storm01));
        }
    }

    /// <summary>
    /// Lightweight per-track updater attached to water surfaces so _CRWaveTime advances every frame
    /// even on the menu orbit camera before any boats have spawned.
    /// </summary>
    public sealed class WaterSurfaceDriver : MonoBehaviour
    {
        void Update()
        {
            WaterSurface.PushToShader();
        }
    }
}
