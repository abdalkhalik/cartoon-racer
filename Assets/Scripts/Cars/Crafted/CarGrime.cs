using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Tracks real-look surface grime (dust, mud, wetness and edge wear) on a car and its rider,
    /// owning per-car material copies of <c>CartoonRacer/Crafted</c> (opaque and glass) and
    /// pushing throttled shader property updates with zero per-frame allocations.
    /// Attached to the car root only when <see cref="RealLook.Active"/> is true.
    /// </summary>
    public class CarGrime : MonoBehaviour
    {
        const float PlayerStartDust = 0.22f;
        const float PlayerStartWear = 0.25f;
        const float RoadDustPerMetre = 0.05f / 400f;
        const float OffRoadDustPerMetre = 0.05f / 40f;
        const float WetDrySeconds = 12f;
        const float WetDryRate = 1f / WetDrySeconds;
        const float PushInterval = 0.20f;      // at most 5 updates per second
        const float PushEpsilon = 0.01f;       // skip SetFloat until value changes by > 0.01
        const float MatCheckInterval = 0.25f;  // detect replaced sharedMaterials 4 times per second
        const float MaxStepDist = 15f;         // ignore teleports / respawns
        const float RefRoadsterHeight = 1.15f;
        const float RefRoadsterMinY = 0.05f;
        const float BoatMaxSaltDust = 0.24f;   // stays strictly in Crafted.shader lowBand (waterline salt only)
        // Capped worlds: the remaining 55 % of the world's dust ceiling fills in about two laps.
        const float CapFillRoadPerMetre = 0.55f / 2200f;
        const float CapFillOffRoadPerMetre = 0.55f / 380f;
        const float CapSettleRate = 0.05f;     // per second, when above the ceiling (rain washes, world change)

        static readonly int PropRealDetail = Shader.PropertyToID("_RealDetail");
        static readonly int PropSkinTex = Shader.PropertyToID("_SkinTex");
        static readonly int PropSkinNTex = Shader.PropertyToID("_SkinNTex");
        static readonly int PropDust = Shader.PropertyToID("_Dust");
        static readonly int PropMud = Shader.PropertyToID("_Mud");
        static readonly int PropWet = Shader.PropertyToID("_Wet");
        static readonly int PropWear = Shader.PropertyToID("_Wear");
        static readonly int PropDustColor = Shader.PropertyToID("_DustColor");
        static readonly int PropGrimeHeight = Shader.PropertyToID("_GrimeHeight");
        static readonly int PropGrimeMinY = Shader.PropertyToID("_GrimeMinY");

        static readonly Dictionary<CarController, CarGrime> ByCar = new Dictionary<CarController, CarGrime>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            ByCar.Clear();
        }

        public float Dust01;
        public float Mud01;
        public float Wet01;
        public float Wear01;

        CarController _car;
        Vector3 _lastPos;
        bool _hasLastPos;

        Material _carOpaqueCopy;
        Material _carGlassCopy;
        Material _riderOpaqueCopy;
        Material _riderGlassCopy;
        Texture _carInitialSkinTex;
        Texture _carInitialSkinNTex;
        Texture _carGlassInitialSkinTex;
        Texture _carGlassInitialSkinNTex;
        Texture _riderInitialSkinTex;
        Texture _riderInitialSkinNTex;

        readonly List<Material> _riderMatScratch = new List<Material>(2);
        readonly Material[] _riderMats1 = new Material[1];
        readonly Material[] _riderMats2 = new Material[2];

        float _pushTimer;
        float _matCheckTimer;
        bool _forcePush = true;

        float _sentDust = -1f;
        float _sentMud = -1f;
        float _sentWet = -1f;
        float _sentWear = -1f;
        Color _sentDustColor = new Color(-1f, -1f, -1f, -1f);

        bool _boundsMeasured;
        float _measuredMinY = RefRoadsterMinY;
        float _measuredMaxY = RefRoadsterMinY + RefRoadsterHeight;
        float _measuredHeight = RefRoadsterHeight;
        float _boundsGrimeScale = 1f;
        float _boundsMudScale = 1f;

        bool IsBoat { get { return _car != null && _car.Vehicle.IsWater(); } }
        bool IsPlane { get { return _car != null && _car.Vehicle == VehicleType.Plane; } }

        public void AddDust(float a)
        {
            if (IsBoat || IsPlane) return;
            Dust01 = Mathf.Clamp01(Dust01 + a);
        }
        public void AddMud(float a)
        {
            if (IsBoat || IsPlane) return;
            Mud01 = Mathf.Clamp01(Mud01 + a);
        }
        public void AddWet(float a)  { Wet01  = Mathf.Clamp01(Wet01  + a); }
        public void AddWear(float a) { Wear01 = Mathf.Clamp01(Wear01 + a); }

        /// <summary>Returns the grime component on <paramref name="car"/>, or null when real look is off.</summary>
        public static CarGrime Of(CarController car)
        {
            if (!RealLook.Active || car == null) return null;
            CarGrime g;
            if (ByCar.TryGetValue(car, out g) && g != null) return g;
            g = car.GetComponent<CarGrime>();
            if (g != null) ByCar[car] = g;
            return g;
        }

        void Awake()
        {
            _car = GetComponent<CarController>();
            if (_car != null) ByCar[_car] = this;

            var progress = GetComponent<RacerProgress>();
            bool isRival = (_car != null && !_car.IsPlayer) || (progress != null && !progress.IsPlayer);
            int idx = progress != null ? progress.CarIndex : 1;

            if (IsBoat)
            {
                // Boats start clean on deck with a faint waterline salt crust & wet hull spray.
                Dust01 = isRival ? Mathf.Lerp(0.08f, 0.16f, Hash01(idx * 17 + 3)) : 0.08f;
                Wear01 = isRival ? Mathf.Lerp(0.10f, 0.24f, Hash01(idx * 31 + 11)) : 0.12f;
                Mud01 = 0f;
                Wet01 = 0.45f;
            }
            else if (IsPlane)
            {
                // Planes stay clean except subtle dark oil/exhaust streaks along the lower cowling/fuselage.
                Dust01 = 0f;
                Mud01 = isRival ? Mathf.Lerp(0.10f, 0.20f, Hash01(idx * 17 + 3)) : 0.12f;
                Wear01 = isRival ? Mathf.Lerp(0.08f, 0.18f, Hash01(idx * 31 + 11)) : 0.10f;
                Wet01 = 0f;
            }
            else
            {
                if (isRival)
                {
                    Dust01 = Mathf.Lerp(0.15f, 0.45f, Hash01(idx * 17 + 3));
                    Wear01 = Mathf.Lerp(0.15f, 0.45f, Hash01(idx * 31 + 11));
                }
                else
                {
                    Dust01 = PlayerStartDust;
                    Wear01 = PlayerStartWear;
                }
                float startCap = DustCapFor(WorldLook.CurrentTheme);
                if (startCap < 0.999f)
                    Dust01 = startCap * (isRival ? Mathf.Lerp(0.45f, 0.90f, Hash01(idx * 17 + 3)) : 0.45f);
                Mud01 = 0f;
                Wet01 = IsWetWorld(WorldLook.CurrentTheme) ? 0.35f : 0f;
            }

            _lastPos = transform.position;
            _hasLastPos = true;

            if (RealLook.Active)
            {
                MeasureVehicleBounds();
                SyncMaterials();
                PushShaderValues(true);
                _forcePush = false;
            }
        }

        void Start()
        {
            if (!RealLook.Active) return;
            if (SyncMaterials())
            {
                PushShaderValues(true);
                _forcePush = false;
            }
        }

        void OnDestroy()
        {
            if (_car != null)
            {
                CarGrime existing;
                if (ByCar.TryGetValue(_car, out existing) && existing == this)
                    ByCar.Remove(_car);
            }

            DestroyCopy(ref _carOpaqueCopy);
            DestroyCopy(ref _carGlassCopy);
            DestroyCopy(ref _riderOpaqueCopy);
            DestroyCopy(ref _riderGlassCopy);
        }

        void Update()
        {
            if (!RealLook.Active) return;

            float dt = Time.deltaTime;
            if (dt > 0f)
                UpdateGrimeState(dt);

            _matCheckTimer += dt;
            if (_matCheckTimer >= MatCheckInterval)
            {
                _matCheckTimer = 0f;
                if (SyncMaterials())
                    _forcePush = true;
            }

            _pushTimer += dt;
            if (_forcePush || _pushTimer >= PushInterval)
            {
                _pushTimer = 0f;
                PushShaderValues(_forcePush);
                _forcePush = false;
            }
        }

        void UpdateGrimeState(float dt)
        {
            Vector3 pos = transform.position;
            float dist = _hasLastPos ? Vector3.Distance(pos, _lastPos) : 0f;
            _lastPos = pos;
            _hasLastPos = true;

            if (dist > MaxStepDist) dist = 0f;

            // ---- Boats & Speedboats: wet hull + low waterline salt streaks, zero road dust/mud ----
            if (IsBoat)
            {
                Mud01 = 0f;
                float waterContact = _car != null ? Mathf.Clamp01(_car.WaterContact) : 0f;
                float speed01 = _car != null ? _car.SpeedFactor : 0f;
                float rainBoat = Weather.Active ? Mathf.Clamp01(Weather.RainAmount) : 0f;
                float targetWet = Mathf.Clamp01(Mathf.Max(rainBoat * 0.85f, waterContact * (0.42f + speed01 * 0.58f)));
                if (Wet01 < targetWet)
                    Wet01 = Mathf.MoveTowards(Wet01, targetWet, (0.35f + speed01 * 0.55f) * dt);
                else
                    Wet01 = Mathf.MoveTowards(Wet01, targetWet, (WetDryRate * 0.65f) * dt);

                // Subtle salt film dries along the low hull waterline after spray, capped strictly <= 0.24.
                if (dist > 0.001f && waterContact > 0.05f)
                    Dust01 = Mathf.Min(BoatMaxSaltDust, Dust01 + dist * (0.04f / 500f));
                if (rainBoat > 0.15f)
                    Dust01 = Mathf.Max(0f, Dust01 - rainBoat * 0.015f * dt);
                return;
            }

            // ---- Planes: stay clean except subtle dark oil/exhaust streaks & rain wetness ----
            if (IsPlane)
            {
                Dust01 = 0f;
                float throttle = _car != null ? Mathf.Clamp01(Mathf.Abs(_car.Input.Throttle)) : 0.5f;
                if (dist > 0.001f)
                    Mud01 = Mathf.Clamp(Mud01 + dist * (0.04f / 800f) * (0.5f + throttle * 0.8f), 0f, 0.34f);

                float rainPlane = Weather.Active ? Mathf.Clamp01(Weather.RainAmount) : 0f;
                if (rainPlane > 0.01f)
                {
                    float targetWet = Mathf.Clamp01(0.30f + rainPlane * 0.65f);
                    Wet01 = Mathf.MoveTowards(Wet01, targetWet, (0.20f + rainPlane * 0.25f) * dt);
                }
                else if (Wet01 > 0f)
                {
                    Wet01 = Mathf.MoveTowards(Wet01, 0f, (WetDryRate * 1.6f) * dt);
                }
                return;
            }

            // ---- Land vehicles (Car, Bike, Tank): dust, mud, or snow by world ----
            TrackTheme theme = WorldLook.CurrentTheme;
            bool isTank = _car != null && _car.Vehicle == VehicleType.Tank;
            bool isBike = _car != null && _car.Vehicle == VehicleType.Bike;
            float vehicleDustMul = isTank ? 1.25f : (isBike ? 0.78f : 1.0f);
            float vehicleMudMul  = isTank ? 1.35f : (isBike ? 0.85f : 1.0f);

            float dustCap = DustCapFor(theme);
            float mudCap = MudCapFor(theme);
            if (Weather.Active && Weather.RainAmount > 0.05f)
                dustCap = 0f; // all rain: wet instead of dusty

            bool grounded = _car != null && _car.IsGrounded;
            if (grounded && dist > 0.0001f)
            {
                bool offRoad = IsAnyWheelOffRoad();
                float worldDustMul = (theme == TrackTheme.Glacier || theme == TrackTheme.Dunes || theme == TrackTheme.Mesa || theme == TrackTheme.Volcano)
                    ? 1.25f
                    : (theme == TrackTheme.NeonCity ? 0.45f : 1.0f);
                float dustGain = dustCap < 0.999f
                    ? dist * dustCap * (offRoad ? CapFillOffRoadPerMetre : CapFillRoadPerMetre) * vehicleDustMul
                    : dist * (offRoad ? OffRoadDustPerMetre : RoadDustPerMetre) * vehicleDustMul * worldDustMul;
                if (Dust01 < dustCap)
                    Dust01 = Mathf.Min(dustCap, Mathf.Clamp01(Dust01 + dustGain));

                if (theme == TrackTheme.Swamp)
                {
                    Mud01 = Mathf.Clamp01(Mud01 + dist * (offRoad ? 0.0038f : 0.0011f) * vehicleMudMul);
                    Wet01 = Mathf.Max(Wet01, offRoad ? 0.45f : 0.20f);
                }
                else if (theme == TrackTheme.Farm && offRoad)
                {
                    Mud01 = Mathf.Clamp01(Mud01 + dist * 0.0020f * vehicleMudMul);
                }
                else if (IsWetWorld(theme))
                {
                    float speed01 = _car != null ? _car.SpeedFactor : 0f;
                    Wet01 = Mathf.MoveTowards(Wet01, Mathf.Clamp01(0.35f + speed01 * 0.45f), 0.14f * dt);
                }

                int puddleIdx;
                float puddleDepth;
                if (RealLook.PuddleAt(pos, out puddleIdx, out puddleDepth) && puddleDepth > 0.01f)
                {
                    Wet01 = Mathf.Clamp01(Wet01 + dist * puddleDepth * 0.06f);
                    if (Dust01 > 0.01f && theme != TrackTheme.Glacier)
                        Mud01 = Mathf.Clamp01(Mud01 + dist * puddleDepth * (0.010f + Dust01 * 0.045f) * vehicleMudMul);
                }
                else if (Weather.Active && Weather.Puddle > 0.10f && Dust01 > 0.05f && theme != TrackTheme.Glacier)
                {
                    Mud01 = Mathf.Clamp01(Mud01 + dist * Weather.Puddle * Dust01 * 0.004f * vehicleMudMul);
                }
            }

            float rain = Weather.Active ? Mathf.Clamp01(Weather.RainAmount) : 0f;
            if (rain > 0.01f)
            {
                float targetWet = Mathf.Clamp01(0.35f + rain * 0.65f);
                if (Wet01 < targetWet)
                    Wet01 = Mathf.MoveTowards(Wet01, targetWet, (0.18f + rain * 0.25f) * dt);
                else if (Wet01 > targetWet)
                    Wet01 = Mathf.MoveTowards(Wet01, targetWet, WetDryRate * dt);

                Dust01 = Mathf.Max(0f, Dust01 - rain * 0.035f * dt);
                Mud01  = Mathf.Max(0f, Mud01  - rain * 0.025f * dt);
            }
            else if (Wet01 > 0f && !IsWetWorld(theme))
            {
                Wet01 = Mathf.MoveTowards(Wet01, 0f, WetDryRate * dt);
            }

            // World ceilings: dust settles down to the cap, mud stays low on the body.
            if (Dust01 > dustCap)
                Dust01 = Mathf.MoveTowards(Dust01, dustCap, CapSettleRate * dt);
            if (Mud01 > mudCap)
                Mud01 = mudCap;
        }

        /// <summary>Real-look dust ceiling per world (1 = uncapped, Riverside keeps its part-1 behaviour).</summary>
        static float DustCapFor(TrackTheme theme)
        {
            switch (theme)
            {
                case TrackTheme.SunnyMeadow:
                case TrackTheme.Forest:
                case TrackTheme.Farm:         return 0.30f;
                case TrackTheme.Dunes:
                case TrackTheme.Beach:
                case TrackTheme.Mesa:         return 0.38f;
                case TrackTheme.Volcano:      return 0.30f;
                case TrackTheme.Mine:         return 0.25f;
                case TrackTheme.Glacier:      return 0.18f;
                case TrackTheme.Swamp:        return 0.15f;
                case TrackTheme.CandyCanyon:  return 0.10f;
                case TrackTheme.RobotFactory:
                case TrackTheme.NeonCity:     return 0f;
                default:                      return 1f;
            }
        }

        /// <summary>Real-look mud ceiling per world (mud sits low on the body in the shader).</summary>
        static float MudCapFor(TrackTheme theme)
        {
            switch (theme)
            {
                case TrackTheme.Swamp:        return 0.45f;
                case TrackTheme.Farm:         return 0.30f;
                case TrackTheme.SunnyMeadow:
                case TrackTheme.Forest:       return 0.25f;
                case TrackTheme.Glacier:      return 0f;
                case TrackTheme.CandyCanyon:  return 0.05f;
                case TrackTheme.RobotFactory:
                case TrackTheme.NeonCity:     return 0.10f;
                case TrackTheme.Dunes:
                case TrackTheme.Beach:
                case TrackTheme.Mesa:
                case TrackTheme.Volcano:
                case TrackTheme.Mine:         return 0.15f;
                default:                      return 1f;
            }
        }

        static bool IsWetWorld(TrackTheme theme)
        {
            return theme == TrackTheme.NeonCity || theme == TrackTheme.RobotFactory;
        }

        /// <summary>
        /// Measures the vehicle's actual local mesh bounds from <see cref="CarVisual.BodyRenderers"/>
        /// so grime intensity and optional shader height uniforms adapt cleanly to bikes, tanks,
        /// boats, speedboats and planes rather than using roadster-only heights.
        /// </summary>
        const float HydrofoilKeel = 0.27f;

        void MeasureVehicleBounds()
        {
            if (_car == null || _car.Visual == null) return;
            MeshRenderer[] body = _car.Visual.BodyRenderers;
            if (body == null || body.Length == 0) return;

            float minY = float.MaxValue;
            float maxY = float.MinValue;
            bool found = false;

            for (int i = 0; i < body.Length; i++)
            {
                MeshRenderer mr = body[i];
                if (mr == null) continue;
                if (_car.Visual.LandingGear != null && mr.transform.IsChildOf(_car.Visual.LandingGear)) continue;
                var mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                Bounds mb = mf.sharedMesh.bounds;
                if (mb.size.sqrMagnitude < 1e-6f) continue;

                // Measure in mesh local space (matching posOS.y in Crafted.shader) scaled by renderer local scale.
                float sy = Mathf.Abs(mr.transform.localScale.y);
                float lo = mb.min.y * sy;
                float hi = mb.max.y * sy;
                if (lo < minY) minY = lo;
                if (hi > maxY) maxY = hi;
                found = true;
            }

            if (!found) return;
            if (_car.Visual.Foils) minY = Mathf.Max(minY, HydrofoilKeel);   // its wings hang far below the hull
            _measuredMinY = minY;
            _measuredMaxY = maxY;
            _measuredHeight = Mathf.Max(0.35f, maxY - minY);
            _boundsMeasured = true;

            // Compare vehicle vertical extent against the roadster reference (~1.15 m) so taller hulls
            // (tanks, upright bikes) and lower hulls (speedboats) calibrate their grime coverage cleanly.
            float heightRatio = _measuredHeight / RefRoadsterHeight;
            _boundsGrimeScale = Mathf.Clamp(Mathf.Lerp(1.0f, heightRatio, 0.35f), 0.72f, 1.28f);
            float belowSill = Mathf.Clamp01((0.75f - _measuredMinY) / _measuredHeight);
            _boundsMudScale = Mathf.Clamp(0.65f / Mathf.Max(0.28f, belowSill), 0.78f, 1.35f);
        }

        Color ResolveDustColor()
        {
            if (IsBoat)
                return new Color(0.92f, 0.94f, 0.96f, 1f); // pale crusty sea-salt waterline streaks
            if (IsPlane)
                return new Color(0.15f, 0.13f, 0.12f, 1f); // dark engine oil & exhaust soot streaks

            switch (WorldLook.CurrentTheme)
            {
                case TrackTheme.Glacier:      return new Color(0.88f, 0.92f, 0.96f, 1f); // snow powder
                case TrackTheme.Swamp:        return new Color(0.36f, 0.32f, 0.21f, 1f); // dark bayou mud
                case TrackTheme.Farm:         return new Color(0.50f, 0.39f, 0.27f, 1f); // rich tilled soil
                case TrackTheme.SunnyMeadow:
                case TrackTheme.Forest:       return new Color(0.54f, 0.44f, 0.31f, 1f); // brown woodland earth
                case TrackTheme.Dunes:        return new Color(0.83f, 0.72f, 0.49f, 1f); // golden desert sand
                case TrackTheme.Beach:        return new Color(0.80f, 0.74f, 0.58f, 1f); // pale coastal sand
                case TrackTheme.Mesa:         return new Color(0.73f, 0.47f, 0.33f, 1f); // terracotta canyon dust
                case TrackTheme.Volcano:      return new Color(0.27f, 0.25f, 0.26f, 1f); // charcoal volcanic ash
                case TrackTheme.Mine:         return new Color(0.48f, 0.49f, 0.53f, 1f); // slate rock dust
                case TrackTheme.RobotFactory: return new Color(0.44f, 0.45f, 0.47f, 1f); // industrial grit
                case TrackTheme.NeonCity:     return new Color(0.36f, 0.38f, 0.42f, 1f); // damp urban road film
                case TrackTheme.CandyCanyon:  return new Color(0.84f, 0.74f, 0.59f, 1f); // biscuit & sugar dust
                default:                      return new Color(0.74f, 0.62f, 0.46f, 1f); // Riverside warm sand
            }
        }

        bool IsAnyWheelOffRoad()
        {
            if (_car == null) return false;
            if (_car.IsOffRoad) return true;
            bool[] wheelOff = _car.WheelOffRoad;
            bool[] wheelGnd = _car.WheelGrounded;
            if (wheelOff != null && wheelGnd != null)
            {
                int n = Mathf.Min(wheelOff.Length, wheelGnd.Length);
                for (int i = 0; i < n; i++)
                {
                    if (wheelGnd[i] && wheelOff[i]) return true;
                }
            }
            return false;
        }

        bool SyncMaterials()
        {
            if (_car == null || _car.Visual == null) return false;
            CarVisual visual = _car.Visual;

            if (!_boundsMeasured)
                MeasureVehicleBounds();

            bool anyCreated = false;
            if (SyncRendererGroup(visual.BodyRenderers, ref _carOpaqueCopy, ref _carInitialSkinTex, ref _carInitialSkinNTex))
                anyCreated = true;
            if (SyncRendererGroup(visual.CraftedGlassRenderers, ref _carGlassCopy, ref _carGlassInitialSkinTex, ref _carGlassInitialSkinNTex))
                anyCreated = true;
            if (SyncRider(visual.Rider))
                anyCreated = true;

            if (anyCreated)
                ApplyBoundsProperties();

            return anyCreated;
        }

        void ApplyBoundsProperties()
        {
            if (!_boundsMeasured) return;
            ApplyBoundsToMaterial(_carOpaqueCopy);
            ApplyBoundsToMaterial(_carGlassCopy);
        }

        void ApplyBoundsToMaterial(Material mat)
        {
            if (mat == null) return;
            if (mat.HasProperty(PropGrimeHeight)) mat.SetFloat(PropGrimeHeight, _measuredHeight);
            if (mat.HasProperty(PropGrimeMinY))   mat.SetFloat(PropGrimeMinY, _measuredMinY);
        }

        bool SyncRendererGroup(MeshRenderer[] renderers, ref Material copy, ref Texture initialSkin, ref Texture initialSkinN)
        {
            if (renderers == null || renderers.Length == 0) return false;

            bool anyHasCopy = false;
            bool anyNeedsAssign = false;
            Material newSource = null;

            for (int i = 0; i < renderers.Length; i++)
            {
                MeshRenderer mr = renderers[i];
                if (mr == null) continue;
                Material cur = mr.sharedMaterial;
                if (cur == null) continue;

                if (copy != null && cur == copy)
                {
                    anyHasCopy = true;
                }
                else if (IsCraftedMaterial(cur))
                {
                    anyNeedsAssign = true;
                    if (newSource == null) newSource = cur;
                }
            }

            if (!anyNeedsAssign) return false;

            bool created = false;
            if (copy == null || !anyHasCopy)
            {
                if (newSource == null) return false;
                CaptureInitialSkin(newSource, ref initialSkin, ref initialSkinN);
                DestroyCopy(ref copy);
                copy = CreateCopy(newSource, initialSkin, initialSkinN);
                created = true;
            }

            for (int i = 0; i < renderers.Length; i++)
            {
                MeshRenderer mr = renderers[i];
                if (mr == null) continue;
                Material cur = mr.sharedMaterial;
                if (cur != copy && IsCraftedMaterial(cur))
                    mr.sharedMaterial = copy;
            }

            return created;
        }

        bool SyncRider(RiderRig rider)
        {
            if (rider == null) return false;
            SkinnedMeshRenderer smr = rider.Renderer;
            if (smr == null) return false;

            _riderMatScratch.Clear();
            smr.GetSharedMaterials(_riderMatScratch);
            int count = _riderMatScratch.Count;
            if (count == 0) return false;

            bool created = false;
            bool changed = false;

            Material m0 = _riderMatScratch[0];
            if (m0 != _riderOpaqueCopy && IsCraftedMaterial(m0))
            {
                CaptureInitialSkin(m0, ref _riderInitialSkinTex, ref _riderInitialSkinNTex);
                DestroyCopy(ref _riderOpaqueCopy);
                _riderOpaqueCopy = CreateCopy(m0, _riderInitialSkinTex, _riderInitialSkinNTex);
                _riderMatScratch[0] = _riderOpaqueCopy;
                created = true;
                changed = true;
            }

            if (count > 1)
            {
                Material m1 = _riderMatScratch[1];
                if (m1 != _riderGlassCopy && IsCraftedMaterial(m1))
                {
                    DestroyCopy(ref _riderGlassCopy);
                    _riderGlassCopy = CreateCopy(m1, null, null);
                    _riderMatScratch[1] = _riderGlassCopy;
                    created = true;
                    changed = true;
                }
            }

            if (changed)
            {
                if (count == 1)
                {
                    _riderMats1[0] = _riderMatScratch[0];
                    smr.sharedMaterials = _riderMats1;
                }
                else if (count == 2)
                {
                    _riderMats2[0] = _riderMatScratch[0];
                    _riderMats2[1] = _riderMatScratch[1];
                    smr.sharedMaterials = _riderMats2;
                }
                else
                {
                    smr.sharedMaterials = _riderMatScratch.ToArray();
                }
            }

            return created;
        }

        void PushShaderValues(bool force)
        {
            float d = IsBoat ? Mathf.Clamp(Dust01, 0f, BoatMaxSaltDust)
                    : (IsPlane ? 0f : Mathf.Clamp01(Dust01 * _boundsGrimeScale));
            float m = IsBoat ? 0f : Mathf.Clamp01(Mud01 * _boundsMudScale);
            float w = Mathf.Clamp01(Wet01);
            float r = Mathf.Clamp01(Wear01);
            Color dustCol = ResolveDustColor();

            if (force
                || Mathf.Abs(dustCol.r - _sentDustColor.r) > PushEpsilon
                || Mathf.Abs(dustCol.g - _sentDustColor.g) > PushEpsilon
                || Mathf.Abs(dustCol.b - _sentDustColor.b) > PushEpsilon)
            {
                _sentDustColor = dustCol;
                if (_carOpaqueCopy != null && _carOpaqueCopy.HasProperty(PropDustColor)) _carOpaqueCopy.SetColor(PropDustColor, dustCol);
                if (_carGlassCopy != null && _carGlassCopy.HasProperty(PropDustColor)) _carGlassCopy.SetColor(PropDustColor, dustCol);
                if (_riderOpaqueCopy != null && _riderOpaqueCopy.HasProperty(PropDustColor)) _riderOpaqueCopy.SetColor(PropDustColor, dustCol);
                if (_riderGlassCopy != null && _riderGlassCopy.HasProperty(PropDustColor)) _riderGlassCopy.SetColor(PropDustColor, dustCol);
            }

            if (force || Mathf.Abs(d - _sentDust) > PushEpsilon)
            {
                _sentDust = d;
                if (_carOpaqueCopy != null) _carOpaqueCopy.SetFloat(PropDust, d);
                if (_carGlassCopy != null) _carGlassCopy.SetFloat(PropDust, IsBoat ? 0f : d);
                float riderDust = (IsBoat || IsPlane) ? 0f : d * 0.5f;
                if (_riderOpaqueCopy != null) _riderOpaqueCopy.SetFloat(PropDust, riderDust);
                if (_riderGlassCopy != null) _riderGlassCopy.SetFloat(PropDust, riderDust);
            }

            if (force || Mathf.Abs(m - _sentMud) > PushEpsilon)
            {
                _sentMud = m;
                if (_carOpaqueCopy != null) _carOpaqueCopy.SetFloat(PropMud, m);
                if (_carGlassCopy != null) _carGlassCopy.SetFloat(PropMud, IsPlane ? 0f : m);
            }

            if (force || Mathf.Abs(w - _sentWet) > PushEpsilon)
            {
                _sentWet = w;
                if (_carOpaqueCopy != null) _carOpaqueCopy.SetFloat(PropWet, w);
                if (_carGlassCopy != null) _carGlassCopy.SetFloat(PropWet, w);
                if (_riderOpaqueCopy != null) _riderOpaqueCopy.SetFloat(PropWet, w);
                if (_riderGlassCopy != null) _riderGlassCopy.SetFloat(PropWet, w);
            }

            if (force || Mathf.Abs(r - _sentWear) > PushEpsilon)
            {
                _sentWear = r;
                if (_carOpaqueCopy != null) _carOpaqueCopy.SetFloat(PropWear, r);
            }
        }

        static bool IsCraftedMaterial(Material mat)
        {
            return mat != null && mat.HasProperty(PropRealDetail);
        }

        static void CaptureInitialSkin(Material src, ref Texture skinSlot, ref Texture skinNSlot)
        {
            if (src == null) return;
            if (src.HasProperty(PropSkinTex))
            {
                Texture tex = src.GetTexture(PropSkinTex);
                if (tex != null) skinSlot = tex;
            }
            if (src.HasProperty(PropSkinNTex))
            {
                Texture texN = src.GetTexture(PropSkinNTex);
                if (texN != null) skinNSlot = texN;
            }
        }

        static Material CreateCopy(Material src, Texture fallbackSkin, Texture fallbackSkinN)
        {
            var copy = new Material(src);
            copy.name = src.name + "_Grime";
            if (copy.HasProperty(PropRealDetail))
                copy.SetFloat(PropRealDetail, 1f);
            if (fallbackSkin != null && copy.HasProperty(PropSkinTex) && copy.GetTexture(PropSkinTex) == null)
                copy.SetTexture(PropSkinTex, fallbackSkin);
            if (fallbackSkinN != null && copy.HasProperty(PropSkinNTex) && copy.GetTexture(PropSkinNTex) == null)
                copy.SetTexture(PropSkinNTex, fallbackSkinN);
            return copy;
        }

        static void DestroyCopy(ref Material mat)
        {
            if (mat == null) return;
            Build.SafeDestroy(mat);
            mat = null;
        }

        static float Hash01(int seed)
        {
            uint h = (uint)(seed * 374761393 + 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0x00FFFFFFu) / 16777216f;
        }
    }
}
