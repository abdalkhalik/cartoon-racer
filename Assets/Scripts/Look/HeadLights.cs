using System;
using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Drives real-look vehicle headlights, tail-light ground glow, closest-rival ground pools,
    /// and nearest local lamps (street lamps, sodium/work lamps, lava &amp; crystals) strictly
    /// through shader globals — zero Unity Light components and zero per-frame allocations.
    /// Created by <see cref="WorldLook.Apply"/> while the real look is active and destroyed otherwise.
    /// </summary>
    public sealed class HeadLights : MonoBehaviour
    {
        const int MaxActiveLamps = 8;
        const int BalancedMaxLamps = 4;
        const int MaxActiveRivals = 4;
        const float MaxRivalDistSq = 88f * 88f;

        static readonly Color WarmHeadlightSrgb = new Color(1.00f, 0.90f, 0.72f, 1f);

        static readonly int PropHeadPos    = Shader.PropertyToID("_CRHeadPos");
        static readonly int PropHeadDir    = Shader.PropertyToID("_CRHeadDir");
        static readonly int PropHeadRight  = Shader.PropertyToID("_CRHeadRight");
        static readonly int PropHeadColor  = Shader.PropertyToID("_CRHeadColor");
        static readonly int PropRivalPos   = Shader.PropertyToID("_CRRivalPos");
        static readonly int PropRivalDir   = Shader.PropertyToID("_CRRivalDir");
        static readonly int PropRivalCount = Shader.PropertyToID("_CRRivalCount");
        static readonly int PropLampPos    = Shader.PropertyToID("_CRLampPos");
        static readonly int PropLampCol    = Shader.PropertyToID("_CRLampCol");
        static readonly int PropLampCount  = Shader.PropertyToID("_CRLampCount");

        internal struct LampEntry
        {
            public Vector3 Position;
            public Vector3 LinearColor;
            public float Radius;
            public bool Street;
        }

        static readonly List<LampEntry> _lamps = new List<LampEntry>(128);
        static bool _lampsSealed;
        static TrackDefinition _sealedDef;

        static GameObject _go;
        static HeadLights _instance;
        static TrackDefinition _activeDef;
        static LookTier _activeTier = LookTier.Classic;
        static bool _realActive;

        // Preallocated per-frame scratch buffers (strictly zero heap allocations in LateUpdate).
        static readonly Vector4[] _rivalPosArr = new Vector4[MaxActiveRivals];
        static readonly Vector4[] _rivalDirArr = new Vector4[MaxActiveRivals];
        static readonly int[]     _rivalTopIdx = new int[MaxActiveRivals];
        static readonly float[]   _rivalTopD2  = new float[MaxActiveRivals];

        static readonly Vector4[] _lampPosArr  = new Vector4[MaxActiveLamps];
        static readonly Vector4[] _lampColArr  = new Vector4[MaxActiveLamps];
        static readonly int[]     _lampTopIdx  = new int[MaxActiveLamps];
        static readonly float[]   _lampTopD2   = new float[MaxActiveLamps];

        static Transform _cachedCarsParent;
        static int _cachedCarsChildCount = -1;
        static readonly CarController[] _carsBuf = new CarController[16];
        static int _carsCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _lamps.Clear();
            _lampsSealed = false;
            _sealedDef = null;
            _go = null;
            _instance = null;
            _activeDef = null;
            _activeTier = LookTier.Classic;
            _realActive = false;
            _cachedCarsParent = null;
            _cachedCarsChildCount = -1;
            _carsCount = 0;
            Array.Clear(_carsBuf, 0, _carsBuf.Length);
        }

        /// <summary>
        /// Registers a static local lamp (street lamp, sodium/work lamp, lava glow or crystal)
        /// for the level currently being decorated. Safe to call during TrackBuilder decoration.
        /// </summary>
        public static void AddLamp(Vector3 pos, Color colour, float radius, bool street = false)
        {
            if (radius <= 0.05f) return;
            if (colour.maxColorComponent <= 0.001f) return;

            // If the previous level's lamp set was already sealed by WorldLook.Apply, this first
            // AddLamp call marks the start of a newly built level — drop the old level's lamps.
            if (_lampsSealed)
            {
                _lamps.Clear();
                _lampsSealed = false;
                _sealedDef = null;
            }

            Color lin = QualitySettings.activeColorSpace == ColorSpace.Linear ? colour.linear : colour;
            _lamps.Add(new LampEntry
            {
                Position = pos,
                LinearColor = new Vector3(lin.r, lin.g, lin.b),
                Street = street,
                Radius = radius
            });
        }

        /// <summary>Removes all registered local lamps and zeros lamp shader globals.</summary>
        public static void ClearLamps()
        {
            _lamps.Clear();
            _lampsSealed = false;
            _sealedDef = null;
            LampPicture.SetLamps(null);
            PushEmptyLamps();
        }

        /// <summary>
        /// Called by <see cref="WorldLook.Apply"/>. Creates the runtime updater when real look is
        /// active on Balanced/Best, seals the level's lamp list without erasing decorator lamps,
        /// and disables/clears everything when real look is off or on Light tier.
        /// </summary>
        internal static void Sync(TrackDefinition def, bool realActive, LookTier tier)
        {
            if (!realActive || tier == LookTier.Classic || def == null)
            {
                Disable();
                return;
            }

            // If switching to a different level whose decorators registered zero AddLamp calls,
            // clear the previous level's stale lamps. Same-def tier switches keep their lamps.
            if (_lampsSealed && !ReferenceEquals(def, _sealedDef))
            {
                _lamps.Clear();
            }

            bool newLamps = !_lampsSealed || !ReferenceEquals(def, _sealedDef);
            _lampsSealed = true;
            _sealedDef = def;
            if (newLamps) LampPicture.SetLamps(_lamps);
            else LampPicture.Show();
            _activeDef = def;
            _activeTier = tier;
            _realActive = true;

            if (_go == null || _instance == null)
            {
                _go = new GameObject("CR_HeadLights");
                _instance = _go.AddComponent<HeadLights>();
            }

            PushFrame();
        }

        /// <summary>
        /// No head lights and no lamps (e.g. Classic tier). The lamps of the track that was shown are kept: after
        /// Low and back in the settings it is shown again without being built again.
        /// </summary>
        internal static void Disable()
        {
            _realActive = false;
            _activeDef = null;
            _activeTier = LookTier.Classic;
            _cachedCarsParent = null;
            _cachedCarsChildCount = -1;
            _carsCount = 0;

            if (_go != null)
            {
                Build.SafeDestroy(_go);
                _go = null;
                _instance = null;
            }

            if (!_lampsSealed) _lamps.Clear();
            LampPicture.Hide();
            ResetShaderGlobals();
        }

        /// <summary>Full teardown called from <see cref="WorldLook.Cleanup"/>.</summary>
        internal static void Cleanup()
        {
            Disable();
            ClearLamps();
        }

        void LateUpdate()
        {
            if (!_realActive || !RealLook.Active || _activeTier == LookTier.Classic || _activeDef == null)
            {
                ResetShaderGlobals();
                return;
            }

            PushFrame();
        }

        void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
                _go = null;
            }
        }

        static void PushFrame()
        {
            Camera cam = Camera.main;
            Vector3 camPos = cam != null ? cam.transform.position : Vector3.zero;

            GameDirector gd = GameDirector.Instance;
            CarController player = gd != null ? gd.PlayerCar : null;

            float strength = ComputeHeadlightStrength(_activeDef, player);

            if (strength > 0.001f && player != null && player.gameObject.activeInHierarchy)
            {
                Transform pt = player.transform;
                Vector3 fwd = pt.forward;
                Vector3 right = pt.right;
                float fwdLenSq = fwd.sqrMagnitude;
                fwd = fwdLenSq > 1e-6f ? fwd / Mathf.Sqrt(fwdLenSq) : Vector3.forward;
                float rightLenSq = right.sqrMagnitude;
                right = rightLenSq > 1e-6f ? right / Mathf.Sqrt(rightLenSq) : Vector3.right;

                bool isBike = player.Vehicle == VehicleType.Bike;
                float halfWidth = isBike ? 0.40f : 0.48f;
                bool braking = IsVehicleBraking(player);
                float tailGlow = braking ? 1.15f : 0.42f;

                Color headCol = QualitySettings.activeColorSpace == ColorSpace.Linear
                    ? WarmHeadlightSrgb.linear
                    : WarmHeadlightSrgb;

                Vector3 p = pt.position;
                Shader.SetGlobalVector(PropHeadPos, new Vector4(p.x, p.y, p.z, strength * player.LampOutput));
                Shader.SetGlobalVector(PropHeadDir, new Vector4(fwd.x, fwd.y, fwd.z, halfWidth));
                Shader.SetGlobalVector(PropHeadRight, new Vector4(right.x, right.y, right.z, tailGlow));
                Shader.SetGlobalVector(PropHeadColor, new Vector4(headCol.r, headCol.g, headCol.b, isBike ? 0f : 1f));

                Vector3 rivalRef = p + fwd * 8f;
                PushClosestRivals(player, rivalRef, strength);
            }
            else
            {
                Shader.SetGlobalVector(PropHeadPos, Vector4.zero);
                Shader.SetGlobalVector(PropHeadDir, new Vector4(0f, 0f, 1f, 0.45f));
                Shader.SetGlobalVector(PropHeadRight, new Vector4(1f, 0f, 0f, 0f));
                Shader.SetGlobalFloat(PropRivalCount, 0f);
            }

            if (cam == null && player != null)
                camPos = player.transform.position;
            PushNearestLamps(camPos);
        }

        static float ComputeHeadlightStrength(TrackDefinition def, CarController player)
        {
            if (def == null || _activeTier == LookTier.Classic)
                return 0f;

            // Boats and planes never cast road headlights.
            if (def.Vehicle.IsWater() || def.Vehicle == VehicleType.Plane)
                return 0f;
            if (player != null && (player.Vehicle.IsWater() || player.Vehicle == VehicleType.Plane))
                return 0f;

            string name = def.Name ?? string.Empty;
            float baseStr = 0f;

            if (def.Theme == TrackTheme.NeonCity || string.Equals(name, "Neon Moto GP", StringComparison.OrdinalIgnoreCase))
            {
                baseStr = 1.15f;
            }
            else if (def.Theme == TrackTheme.Mine)
            {
                baseStr = 1.20f;
            }
            else if (def.Theme == TrackTheme.Volcano)
            {
                baseStr = 0.95f;
            }
            else if (def.Theme == TrackTheme.RobotFactory)
            {
                // Robot Factory & Steel Yard run under Storm skies (rainy grey day -> weaker headlights).
                baseStr = 0.48f;
            }

            // Dynamic storms on any land world also turn on weaker headlights.
            if (Weather.Active && Weather.Kind == WeatherKind.Storm && Weather.Intensity > 0.08f)
            {
                float stormStr = Mathf.Lerp(0.25f, 0.52f, Mathf.Clamp01(Weather.Intensity));
                if (stormStr > baseStr)
                    baseStr = stormStr;
            }

            return baseStr;
        }

        static bool IsVehicleBraking(CarController car)
        {
            if (car == null) return false;
            return car.Input.Handbrake
                || (car.ForwardSpeed > 1.5f && car.Input.Throttle < -0.10f)
                || car.Input.Throttle < -0.25f;
        }

        static void RefreshCarCache(CarController player)
        {
            Transform parent = player != null ? player.transform.parent : null;
            if (parent == null)
            {
                _cachedCarsParent = null;
                _cachedCarsChildCount = -1;
                _carsCount = 0;
                return;
            }

            int childCount = parent.childCount;
            if (ReferenceEquals(parent, _cachedCarsParent) && childCount == _cachedCarsChildCount)
                return;

            _cachedCarsParent = parent;
            _cachedCarsChildCount = childCount;
            _carsCount = 0;

            for (int i = 0; i < childCount && _carsCount < _carsBuf.Length; i++)
            {
                CarController c = parent.GetChild(i).GetComponent<CarController>();
                if (c != null)
                    _carsBuf[_carsCount++] = c;
            }
        }

        static void PushClosestRivals(CarController player, Vector3 refPos, float headStrength)
        {
            RefreshCarCache(player);
            int found = 0;

            for (int i = 0; i < _carsCount; i++)
            {
                CarController c = _carsBuf[i];
                if (c == null || ReferenceEquals(c, player) || !c.gameObject.activeInHierarchy)
                    continue;
                if (c.Vehicle.IsWater() || c.Vehicle == VehicleType.Plane)
                    continue;

                Vector3 diff = c.transform.position - refPos;
                float d2 = diff.sqrMagnitude;
                if (d2 > MaxRivalDistSq)
                    continue;

                if (found < MaxActiveRivals)
                {
                    int pos = found++;
                    while (pos > 0 && d2 < _rivalTopD2[pos - 1])
                    {
                        _rivalTopD2[pos] = _rivalTopD2[pos - 1];
                        _rivalTopIdx[pos] = _rivalTopIdx[pos - 1];
                        pos--;
                    }
                    _rivalTopD2[pos] = d2;
                    _rivalTopIdx[pos] = i;
                }
                else if (d2 < _rivalTopD2[MaxActiveRivals - 1])
                {
                    int pos = MaxActiveRivals - 1;
                    while (pos > 0 && d2 < _rivalTopD2[pos - 1])
                    {
                        _rivalTopD2[pos] = _rivalTopD2[pos - 1];
                        _rivalTopIdx[pos] = _rivalTopIdx[pos - 1];
                        pos--;
                    }
                    _rivalTopD2[pos] = d2;
                    _rivalTopIdx[pos] = i;
                }
            }

            float rivalFrontStr = headStrength * 0.72f;
            for (int k = 0; k < found; k++)
            {
                CarController r = _carsBuf[_rivalTopIdx[k]];
                Vector3 rp = r.transform.position;
                Vector3 rf = r.transform.forward;
                float lenSq = rf.sqrMagnitude;
                rf = lenSq > 1e-6f ? rf / Mathf.Sqrt(lenSq) : Vector3.forward;

                float dist = Mathf.Sqrt(_rivalTopD2[k]);
                float distFade = 1f - SmoothStep(64f, 88f, dist);
                float brakeGlow = (IsVehicleBraking(r) ? 1.05f : 0.40f) * distFade;

                _rivalPosArr[k] = new Vector4(rp.x, rp.y, rp.z, rivalFrontStr * distFade);
                _rivalDirArr[k] = new Vector4(rf.x, rf.y, rf.z, brakeGlow);
            }
            for (int k = found; k < MaxActiveRivals; k++)
            {
                _rivalPosArr[k] = Vector4.zero;
                _rivalDirArr[k] = Vector4.zero;
            }

            Shader.SetGlobalVectorArray(PropRivalPos, _rivalPosArr);
            Shader.SetGlobalVectorArray(PropRivalDir, _rivalDirArr);
            Shader.SetGlobalFloat(PropRivalCount, found);
        }

        static void PushNearestLamps(Vector3 camPos)
        {
            int budget = _activeTier == LookTier.Best ? MaxActiveLamps : BalancedMaxLamps;
            int total = _lamps.Count;
            if (total == 0 || budget <= 0)
            {
                PushEmptyLamps();
                return;
            }

            int found = 0;
            float nextDistSq = float.MaxValue;

            for (int i = 0; i < total; i++)
            {
                LampEntry e = _lamps[i];
                if (e.Street && _sealedDef?.StreetLights != null && !_sealedDef.StreetLights.activeSelf) continue;
                float maxRange = 98f + e.Radius;
                Vector3 diff = e.Position - camPos;
                float d2 = diff.sqrMagnitude;
                if (d2 >= maxRange * maxRange)
                    continue;

                if (found < budget)
                {
                    int pos = found++;
                    while (pos > 0 && d2 < _lampTopD2[pos - 1])
                    {
                        _lampTopD2[pos] = _lampTopD2[pos - 1];
                        _lampTopIdx[pos] = _lampTopIdx[pos - 1];
                        pos--;
                    }
                    _lampTopD2[pos] = d2;
                    _lampTopIdx[pos] = i;
                }
                else if (d2 < _lampTopD2[budget - 1])
                {
                    float evicted = _lampTopD2[budget - 1];
                    if (evicted < nextDistSq)
                        nextDistSq = evicted;

                    int pos = budget - 1;
                    while (pos > 0 && d2 < _lampTopD2[pos - 1])
                    {
                        _lampTopD2[pos] = _lampTopD2[pos - 1];
                        _lampTopIdx[pos] = _lampTopIdx[pos - 1];
                        pos--;
                    }
                    _lampTopD2[pos] = d2;
                    _lampTopIdx[pos] = i;
                }
                else if (d2 < nextDistSq)
                {
                    nextDistSq = d2;
                }
            }

            bool hasNext = nextDistSq < float.MaxValue * 0.5f;
            float nextDist = hasNext ? Mathf.Sqrt(nextDistSq) : 0f;

            int outCount = 0;
            for (int k = 0; k < found; k++)
            {
                LampEntry e = _lamps[_lampTopIdx[k]];
                float dist = Mathf.Sqrt(_lampTopD2[k]);

                // Soft distance fade-out approaching cutoff range.
                float fadeStart = 64f + e.Radius;
                float fadeEnd = 98f + e.Radius;
                float fade = 1f - SmoothStep(fadeStart, fadeEnd, dist);

                // Soft rank-boundary fade when swapping lamps past 22 m so lights never pop.
                if (hasNext && nextDist > 22f)
                {
                    float swapZone = Mathf.Clamp(nextDist * 0.22f, 4f, 12f);
                    float rankFade = Mathf.Clamp01((nextDist - dist) / swapZone);
                    float farWeight = SmoothStep(18f, 26f, dist);
                    fade *= Mathf.Lerp(1f, rankFade, farWeight);
                }

                if (fade <= 0.002f)
                    continue;

                _lampPosArr[outCount] = new Vector4(e.Position.x, e.Position.y, e.Position.z, e.Radius);
                _lampColArr[outCount] = new Vector4(e.LinearColor.x, e.LinearColor.y, e.LinearColor.z, fade);
                outCount++;
            }

            for (int k = outCount; k < MaxActiveLamps; k++)
            {
                _lampPosArr[k] = Vector4.zero;
                _lampColArr[k] = Vector4.zero;
            }

            Shader.SetGlobalVectorArray(PropLampPos, _lampPosArr);
            Shader.SetGlobalVectorArray(PropLampCol, _lampColArr);
            Shader.SetGlobalFloat(PropLampCount, outCount);
        }

        static void PushEmptyLamps()
        {
            Shader.SetGlobalFloat(PropLampCount, 0f);
        }

        static void ResetShaderGlobals()
        {
            Shader.SetGlobalVector(PropHeadPos, Vector4.zero);
            Shader.SetGlobalVector(PropHeadDir, new Vector4(0f, 0f, 1f, 0.45f));
            Shader.SetGlobalVector(PropHeadRight, new Vector4(1f, 0f, 0f, 0f));
            Shader.SetGlobalVector(PropHeadColor, Vector4.zero);
            Shader.SetGlobalFloat(PropRivalCount, 0f);
            Shader.SetGlobalFloat(PropLampCount, 0f);
        }

        static float SmoothStep(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / Mathf.Max(edge1 - edge0, 1e-5f));
            return t * t * (3f - 2f * t);
        }
    }
}
