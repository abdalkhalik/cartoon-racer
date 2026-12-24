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

        static readonly int PropRealDetail = Shader.PropertyToID("_RealDetail");
        static readonly int PropSkinTex = Shader.PropertyToID("_SkinTex");
        static readonly int PropSkinNTex = Shader.PropertyToID("_SkinNTex");
        static readonly int PropDust = Shader.PropertyToID("_Dust");
        static readonly int PropMud = Shader.PropertyToID("_Mud");
        static readonly int PropWet = Shader.PropertyToID("_Wet");
        static readonly int PropWear = Shader.PropertyToID("_Wear");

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

        public void AddDust(float a) { Dust01 = Mathf.Clamp01(Dust01 + a); }
        public void AddMud(float a)  { Mud01  = Mathf.Clamp01(Mud01  + a); }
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
            if (isRival)
            {
                int idx = progress != null ? progress.CarIndex : 1;
                Dust01 = Mathf.Lerp(0.15f, 0.45f, Hash01(idx * 17 + 3));
                Wear01 = Mathf.Lerp(0.15f, 0.45f, Hash01(idx * 31 + 11));
            }
            else
            {
                Dust01 = PlayerStartDust;
                Wear01 = PlayerStartWear;
            }

            Mud01 = 0f;
            Wet01 = 0f;
            _lastPos = transform.position;
            _hasLastPos = true;

            if (RealLook.Active)
            {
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

            bool grounded = _car != null && _car.IsGrounded;
            if (grounded && dist > 0.0001f)
            {
                bool offRoad = IsAnyWheelOffRoad();
                float dustGain = dist * (offRoad ? OffRoadDustPerMetre : RoadDustPerMetre);
                Dust01 = Mathf.Clamp01(Dust01 + dustGain);

                int puddleIdx;
                float puddleDepth;
                if (RealLook.PuddleAt(pos, out puddleIdx, out puddleDepth) && puddleDepth > 0.01f)
                {
                    Wet01 = Mathf.Clamp01(Wet01 + dist * puddleDepth * 0.06f);
                    if (Dust01 > 0.01f)
                        Mud01 = Mathf.Clamp01(Mud01 + dist * puddleDepth * (0.010f + Dust01 * 0.045f));
                }
                else if (Weather.Active && Weather.Puddle > 0.10f && Dust01 > 0.05f)
                {
                    Mud01 = Mathf.Clamp01(Mud01 + dist * Weather.Puddle * Dust01 * 0.004f);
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
            else if (Wet01 > 0f)
            {
                Wet01 = Mathf.MoveTowards(Wet01, 0f, WetDryRate * dt);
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

            bool anyCreated = false;
            if (SyncRendererGroup(visual.BodyRenderers, ref _carOpaqueCopy, ref _carInitialSkinTex, ref _carInitialSkinNTex))
                anyCreated = true;
            if (SyncRendererGroup(visual.CraftedGlassRenderers, ref _carGlassCopy, ref _carGlassInitialSkinTex, ref _carGlassInitialSkinNTex))
                anyCreated = true;
            if (SyncRider(visual.Rider))
                anyCreated = true;

            return anyCreated;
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
            float d = Mathf.Clamp01(Dust01);
            float m = Mathf.Clamp01(Mud01);
            float w = Mathf.Clamp01(Wet01);
            float r = Mathf.Clamp01(Wear01);

            if (force || Mathf.Abs(d - _sentDust) > PushEpsilon)
            {
                _sentDust = d;
                if (_carOpaqueCopy != null) _carOpaqueCopy.SetFloat(PropDust, d);
                if (_carGlassCopy != null) _carGlassCopy.SetFloat(PropDust, d);
                float riderDust = d * 0.5f;
                if (_riderOpaqueCopy != null) _riderOpaqueCopy.SetFloat(PropDust, riderDust);
                if (_riderGlassCopy != null) _riderGlassCopy.SetFloat(PropDust, riderDust);
            }

            if (force || Mathf.Abs(m - _sentMud) > PushEpsilon)
            {
                _sentMud = m;
                if (_carOpaqueCopy != null) _carOpaqueCopy.SetFloat(PropMud, m);
                if (_carGlassCopy != null) _carGlassCopy.SetFloat(PropMud, m);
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
