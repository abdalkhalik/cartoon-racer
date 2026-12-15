using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Pooled visual debris rigidbodies for breakable barriers and falling crates on Balanced and Best tiers.
    /// Debris pieces live on their own isolated layer (29) with no colliders, so they never collide with
    /// cars or wheel raycasts, bounce cleanly off the road plane, and fade out after 2 seconds with zero
    /// per-frame allocations.
    /// </summary>
    public class HazardDebrisPool : MonoBehaviour
    {
        const int DebrisLayer = 29;
        const int PoolSize = 40;

        static readonly int PropBaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int PropColor = Shader.PropertyToID("_Color");

        struct DebrisSlot
        {
            public GameObject Go;
            public Transform Tr;
            public MeshFilter Mf;
            public MeshRenderer Mr;
            public Rigidbody Rb;
            public MaterialPropertyBlock Mpb;
            public Color BaseColor;
            public Vector3 BaseScale;
            public float FloorY;
            public float Age;
            public float Lifetime;
            public bool Active;
        }

        static HazardDebrisPool _instance;
        static bool _layersConfigured;

        readonly DebrisSlot[] _slots = new DebrisSlot[PoolSize];
        Material _sharedMat;
        int _cursor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _instance = null;
            _layersConfigured = false;
        }

        static void EnsureLayerIsolation()
        {
            if (_layersConfigured) return;
            _layersConfigured = true;
            for (int layer = 0; layer < 32; layer++)
                Physics.IgnoreLayerCollision(DebrisLayer, layer, true);
        }

        static HazardDebrisPool EnsureInstance()
        {
            if (_instance != null) return _instance;
            EnsureLayerIsolation();
            var go = new GameObject("CR_HazardDebrisPool");
            go.layer = DebrisLayer;
            _instance = go.AddComponent<HazardDebrisPool>();
            return _instance;
        }

        Material EnsureMaterial()
        {
            if (_sharedMat != null) return _sharedMat;
            // Clone from built CR_Lit_Transparent template via MatFactory.Glass so device builds keep the shader.
            _sharedMat = new Material(MatFactory.Glass(Color.white, 1f));
            _sharedMat.name = "CR_HazardDebris_Fade";
            if (_sharedMat.HasProperty("_Smoothness")) _sharedMat.SetFloat("_Smoothness", 0.24f);
            if (_sharedMat.HasProperty("_Glossiness")) _sharedMat.SetFloat("_Glossiness", 0.24f);
            if (_sharedMat.HasProperty("_SrcBlend")) _sharedMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (_sharedMat.HasProperty("_DstBlend")) _sharedMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            _sharedMat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            return _sharedMat;
        }

        void OnDestroy()
        {
            if (_sharedMat != null)
            {
                Build.SafeDestroy(_sharedMat);
                _sharedMat = null;
            }
            if (_instance == this)
                _instance = null;
        }

        public static void Clear()
        {
            if (_instance == null) return;
            _instance.ClearAll();
        }

        void ClearAll()
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                if (!_slots[i].Active) continue;
                _slots[i].Active = false;
                if (_slots[i].Rb != null)
                {
                    _slots[i].Rb.linearVelocity = Vector3.zero;
                    _slots[i].Rb.angularVelocity = Vector3.zero;
                }
                if (_slots[i].Go != null)
                    _slots[i].Go.SetActive(false);
            }
        }

        /// <summary>Bursts a broken fence barrier into 6 tumbling wooden/panel plank rigidbodies.</summary>
        public static void SpawnBarrierDebris(Vector3 center, Quaternion rot, float width,
                                              Color primaryColor, Color accentColor, float floorY)
        {
            if (LookSettings.Current == LookTier.Classic) return;
            var pool = EnsureInstance();
            Vector3 right = rot * Vector3.right;
            Vector3 fwd = rot * Vector3.forward;
            float halfW = Mathf.Max(1.0f, width * 0.45f);

            const int count = 6;
            for (int i = 0; i < count; i++)
            {
                float frac = (i / (float)(count - 1)) * 2f - 1f;
                Vector3 pos = center + right * (frac * halfW * 0.85f)
                            + Vector3.up * Random.Range(-0.25f, 0.45f);
                Quaternion pieceRot = rot * Quaternion.Euler(
                    Random.Range(-28f, 28f), Random.Range(-35f, 35f), Random.Range(-24f, 24f));

                Vector3 vel = right * (frac * Random.Range(2.2f, 4.8f))
                            + fwd * Random.Range(-3.5f, 5.5f)
                            + Vector3.up * Random.Range(3.2f, 6.4f);
                Vector3 angVel = new Vector3(
                    Random.Range(-9f, 9f), Random.Range(-8f, 8f), Random.Range(-9f, 9f));

                Color col = (i % 3 == 0) ? accentColor : ((i & 1) == 0 ? primaryColor : Palette.Darker(primaryColor, 0.16f));
                Vector3 scale = new Vector3(Random.Range(0.85f, 1.20f), Random.Range(0.85f, 1.15f), 1f);

                pool.LaunchPiece(HazardMeshes.DebrisPlank(i), pos, pieceRot, scale, vel, angVel, col, floorY + 0.10f, 2.0f);
            }
        }

        /// <summary>Kicks a handful of tumbling wooden splinters outward when a falling crate hits the road.</summary>
        public static void SpawnCrateSplinters(Vector3 groundPos, Color woodColor)
        {
            if (LookSettings.Current == LookTier.Classic) return;
            var pool = EnsureInstance();
            int count = LookSettings.Current == LookTier.Best ? 6 : 4;

            for (int i = 0; i < count; i++)
            {
                float angle = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.35f, 0.35f);
                Vector3 outDir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 pos = groundPos + outDir * Random.Range(0.9f, 1.45f) + Vector3.up * Random.Range(0.12f, 0.35f);
                Quaternion rot = Quaternion.Euler(Random.Range(0f, 360f), Random.Range(0f, 360f), Random.Range(0f, 360f));
                Vector3 vel = outDir * Random.Range(4.0f, 7.2f) + Vector3.up * Random.Range(2.8f, 5.2f);
                Vector3 angVel = new Vector3(Random.Range(-14f, 14f), Random.Range(-14f, 14f), Random.Range(-14f, 14f));
                Color col = (i & 1) == 0 ? woodColor : Palette.Darker(woodColor, 0.22f);
                Vector3 scale = Vector3.one * Random.Range(0.85f, 1.25f);

                pool.LaunchPiece(HazardMeshes.DebrisSplinter(i), pos, rot, scale, vel, angVel, col, groundPos.y + 0.06f, 1.55f);
            }
        }

        void LaunchPiece(Mesh mesh, Vector3 pos, Quaternion rot, Vector3 scale,
                         Vector3 vel, Vector3 angVel, Color color, float floorY, float lifetime)
        {
            int idx = AcquireSlot();
            if (_slots[idx].Go == null)
                _slots[idx] = CreateSlot(idx);

            DebrisSlot slot = _slots[idx];
            slot.Mf.sharedMesh = mesh;
            slot.Tr.position = pos;
            slot.Tr.rotation = rot;
            slot.Tr.localScale = scale;
            slot.BaseColor = new Color(color.r, color.g, color.b, 1f);
            slot.BaseScale = scale;
            slot.FloorY = floorY;
            slot.Age = 0f;
            slot.Lifetime = lifetime;
            slot.Active = true;

            slot.Go.SetActive(true);
            slot.Rb.position = pos;
            slot.Rb.rotation = rot;
            slot.Rb.linearVelocity = vel;
            slot.Rb.angularVelocity = angVel;

            slot.Mpb.SetColor(PropBaseColor, slot.BaseColor);
            slot.Mpb.SetColor(PropColor, slot.BaseColor);
            slot.Mr.SetPropertyBlock(slot.Mpb);

            _slots[idx] = slot;
        }

        int AcquireSlot()
        {
            for (int n = 0; n < PoolSize; n++)
            {
                int idx = (_cursor + n) % PoolSize;
                if (!_slots[idx].Active)
                {
                    _cursor = (idx + 1) % PoolSize;
                    return idx;
                }
            }
            int recycle = _cursor;
            _cursor = (_cursor + 1) % PoolSize;
            return recycle;
        }

        DebrisSlot CreateSlot(int index)
        {
            var go = new GameObject("Debris_" + index);
            go.layer = DebrisLayer;
            go.transform.SetParent(transform, false);

            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = EnsureMaterial();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;

            // Rigidbody with no collider on isolated layer: real gravity & tumble, never touches cars.
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.6f;
            rb.useGravity = true;
            rb.isKinematic = false;
            rb.linearDamping = 0.25f;
            rb.angularDamping = 0.35f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            go.SetActive(false);

            return new DebrisSlot
            {
                Go = go,
                Tr = go.transform,
                Mf = mf,
                Mr = mr,
                Rb = rb,
                Mpb = new MaterialPropertyBlock(),
                Active = false
            };
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            for (int i = 0; i < PoolSize; i++)
            {
                if (!_slots[i].Active) continue;

                DebrisSlot slot = _slots[i];
                slot.Age += dt;

                if (slot.Age >= slot.Lifetime)
                {
                    slot.Active = false;
                    slot.Rb.linearVelocity = Vector3.zero;
                    slot.Rb.angularVelocity = Vector3.zero;
                    slot.Go.SetActive(false);
                    _slots[i] = slot;
                    continue;
                }

                // Gentle road-plane bounce so tumbling planks skip across the track without colliding with cars.
                Vector3 pos = slot.Rb.position;
                Vector3 vel = slot.Rb.linearVelocity;
                if (pos.y < slot.FloorY && vel.y < 0f)
                {
                    pos.y = slot.FloorY;
                    vel.y = -vel.y * 0.42f;
                    if (vel.y < 0.7f) vel.y = 0f;
                    vel.x *= 0.76f;
                    vel.z *= 0.76f;
                    slot.Rb.position = pos;
                    slot.Rb.linearVelocity = vel;
                    slot.Rb.angularVelocity *= 0.72f;
                }

                // Fade alpha cleanly over the last 35% of life and taper scale smoothly at the very end.
                float fadeStart = slot.Lifetime * 0.65f;
                if (slot.Age > fadeStart)
                {
                    float t = Mathf.Clamp01((slot.Age - fadeStart) / (slot.Lifetime - fadeStart));
                    float alpha = 1f - t;
                    Color c = new Color(slot.BaseColor.r, slot.BaseColor.g, slot.BaseColor.b, alpha);
                    slot.Mpb.SetColor(PropBaseColor, c);
                    slot.Mpb.SetColor(PropColor, c);
                    slot.Mr.SetPropertyBlock(slot.Mpb);

                    if (t > 0.65f)
                    {
                        float s = 1f - (t - 0.65f) / 0.35f;
                        slot.Tr.localScale = slot.BaseScale * Mathf.Max(0.01f, s);
                    }
                }

                _slots[i] = slot;
            }
        }
    }

    /// <summary>
    /// Zero-allocation pulsing glow driver for Boost Ramps (travelling forward wave across arrow chevrons)
    /// and airborne Boost Rings.
    /// </summary>
    public class BoostRampPulse : MonoBehaviour
    {
        static readonly int PropBaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int PropColor = Shader.PropertyToID("_Color");
        static readonly int PropEmission = Shader.PropertyToID("_EmissionColor");

        public Renderer[] WaveRenderers;
        public Renderer[] AccentRenderers;
        public Color GlowColor = new Color(0.35f, 0.85f, 1.00f);
        public float BaseIntensity = 1.25f;
        public float PeakIntensity = 2.85f;
        public float Speed = 4.5f;

        MaterialPropertyBlock _mpb;
        float _phaseOffset;

        void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            _phaseOffset = Random.Range(0f, Mathf.PI * 2f);
        }

        void Update()
        {
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            float t = Time.time * Speed + _phaseOffset;

            if (WaveRenderers != null)
            {
                for (int i = 0; i < WaveRenderers.Length; i++)
                {
                    var r = WaveRenderers[i];
                    if (r == null) continue;
                    float w = 0.5f + 0.5f * Mathf.Sin(t - i * 1.45f);
                    w = w * w;
                    Color baseCol = Color.Lerp(GlowColor, Color.white, w * 0.72f);
                    Color emis = GlowColor * Mathf.Lerp(BaseIntensity, PeakIntensity, w);
                    _mpb.SetColor(PropBaseColor, baseCol);
                    _mpb.SetColor(PropColor, baseCol);
                    _mpb.SetColor(PropEmission, emis);
                    r.SetPropertyBlock(_mpb);
                }
            }

            if (AccentRenderers != null)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(t * 0.85f);
                Color accBase = Color.Lerp(GlowColor, Color.white, pulse * 0.35f);
                Color accEmis = GlowColor * Mathf.Lerp(BaseIntensity * 0.9f, PeakIntensity * 0.78f, pulse);
                _mpb.SetColor(PropBaseColor, accBase);
                _mpb.SetColor(PropColor, accBase);
                _mpb.SetColor(PropEmission, accEmis);
                for (int i = 0; i < AccentRenderers.Length; i++)
                {
                    var r = AccentRenderers[i];
                    if (r != null) r.SetPropertyBlock(_mpb);
                }
            }
        }
    }

    /// <summary>
    /// Visual-only impact dust puff and upright ground-shadow toggle for crafted traffic cones.
    /// Never modifies rigidbody mass, damping or forces.
    /// </summary>
    public class ConeImpactFX : MonoBehaviour
    {
        public GameObject ShadowObject;
        public Color PuffColor = new Color(0.76f, 0.72f, 0.64f, 0.70f);

        float _nextPuffTime;
        bool _shadowVisible = true;

        void OnCollisionEnter(Collision collision)
        {
            if (LookSettings.Current == LookTier.Classic) return;
            if (Time.time < _nextPuffTime) return;
            if (collision.relativeVelocity.sqrMagnitude < 4.5f) return;

            _nextPuffTime = Time.time + 0.40f;
            Vector3 pos = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
            FX.Burst(pos, PuffColor, 6, 2.6f, 0.28f, 0.36f, 0.45f);
        }

        void LateUpdate()
        {
            if (ShadowObject == null) return;
            bool upright = transform.up.y > 0.78f;
            if (upright != _shadowVisible)
            {
                _shadowVisible = upright;
                ShadowObject.SetActive(upright);
            }
        }
    }
}
