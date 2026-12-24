using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Real look: the soft dark spot under every tyre or track, and the wide faint one under the body. The sun
    /// throws the shadow of a car to the side, so without these a car seems to hover over a bright road.
    /// Picture only: one small mesh per vehicle, laid on the ground the wheels touch, fading while they are in the air.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class ContactShadow : MonoBehaviour
    {
        const float Lift = 0.064f;          // just over the road paint (0.06)
        const float FarDistance = 85f;
        const int MaxPatches = 9;           // 4 wheels x 2 layers and the body

        static Texture2D _softTex;
        static int[] _tris;

        readonly Vector3[] _verts = new Vector3[MaxPatches * 4];
        readonly Color32[] _cols = new Color32[MaxPatches * 4];
        readonly Vector2[] _uvs = new Vector2[MaxPatches * 4];
        readonly Vector3[] _planePoint = new Vector3[4];
        readonly Vector3[] _planeNormal = new Vector3[4];
        readonly float[] _touch = new float[4];
        CarController _car;
        GameObject _sheet;
        MeshRenderer _renderer;
        Mesh _mesh;
        int _used;

        void Awake()
        {
            _car = GetComponent<CarController>();
            for (int i = 0; i < 4; i++) _planeNormal[i] = Vector3.up;
        }

        void OnDisable()
        {
            Show(false);
        }

        void OnDestroy()
        {
            if (_sheet != null) Destroy(_sheet);
            if (_mesh != null) Destroy(_mesh);
        }

        void Show(bool on)
        {
            if (_renderer != null && _renderer.enabled != on) _renderer.enabled = on;
        }

        /// <summary>False when the car itself is not drawn (knocked out in the arena).</summary>
        bool CarIsDrawn()
        {
            MeshRenderer[] body = _car.Visual != null ? _car.Visual.BodyRenderers : null;
            return body == null || body.Length == 0 || body[0] == null || body[0].enabled;
        }

        void LateUpdate()
        {
            Camera cam = Camera.main;
            if (_car == null || !RealLook.Active || cam == null || !CarIsDrawn()) { Show(false); return; }
            float dist = Vector3.Distance(cam.transform.position, transform.position);
            if (dist > FarDistance) { Show(false); return; }

            bool bike = _car.Vehicle == VehicleType.Bike;
            bool tank = _car.Vehicle == VehicleType.Tank;
            int wheels = bike ? 2 : 4;
            float scale = Mathf.Max(0.3f, transform.lossyScale.y);
            float shown = 1f - Mathf.Clamp01((dist - FarDistance * 0.7f) / (FarDistance * 0.3f));
            if (_car.Visual != null && _car.Visual.IsGhosted) shown *= 0.3f;

            bool[] grounded = _car.WheelGrounded;
            Vector3[] points = _car.WheelPoint;
            Vector3[] normals = _car.WheelNormal;
            Transform[] rims = _car.Visual != null ? _car.Visual.Wheels : null;
            bool useRims = !tank && rims != null && rims.Length == wheels;
            float radius = CarVisualBuilder.WheelRadius * scale;
            float dt = Time.deltaTime;

            Vector3 midPoint = Vector3.zero, midNormal = Vector3.zero;
            float midTouch = 0f;
            _used = 0;

            for (int i = 0; i < wheels; i++)
            {
                if (grounded[i])
                {
                    _planePoint[i] = points[i];
                    _planeNormal[i] = normals[i].sqrMagnitude > 0.01f ? normals[i].normalized : Vector3.up;
                }
                _touch[i] = Mathf.MoveTowards(_touch[i], grounded[i] ? 1f : 0f, dt * (grounded[i] ? 14f : 7f));

                Vector3 n = _planeNormal[i];
                Vector3 hub = useRims && rims[i] != null ? rims[i].position : transform.TransformPoint(WheelSpot(i)) + transform.up * radius;
                float above = Vector3.Dot(hub - _planePoint[i], n);
                float gap = Mathf.Max(0f, above - radius);
                float touch = useRims ? _touch[i] * (1f - Mathf.SmoothStep(0f, 1f, (gap - 0.03f) / 0.5f)) : _touch[i];
                Vector3 spot = hub - n * above + n * Lift;
                midPoint += spot;
                midNormal += n;
                midTouch += touch;
                if (tank || touch <= 0.01f) continue;

                float spread = 1f + gap * 1.2f;
                Patch(spot, n, (bike ? 0.18f : 0.32f) * scale * spread, (bike ? 0.44f : 0.52f) * scale * spread, 0.88f * touch * shown, false);
                Patch(spot, n, (bike ? 0.40f : 0.60f) * scale * spread, (bike ? 0.90f : 1.00f) * scale * spread, 0.46f * touch * shown, false);
            }

            if (midTouch > 0.02f)
            {
                midPoint /= wheels;
                midNormal.Normalize();
                midTouch = midTouch / wheels * shown;
                if (tank)
                {
                    Vector3 side = Vector3.ProjectOnPlane(transform.right, midNormal).normalized * (1.08f * scale);
                    Patch(midPoint - side, midNormal, 0.60f * scale, 2.35f * scale, 0.82f * midTouch, true);
                    Patch(midPoint + side, midNormal, 0.60f * scale, 2.35f * scale, 0.82f * midTouch, true);
                    Patch(midPoint, midNormal, 2.05f * scale, 2.95f * scale, 0.66f * midTouch, true);
                }
                else if (bike) Patch(midPoint, midNormal, 0.52f * scale, 1.75f * scale, 0.40f * midTouch, false);
                else Patch(midPoint, midNormal, 1.62f * scale, 2.60f * scale, 0.70f * midTouch, true);
            }

            if (_used == 0) { Show(false); return; }
            Draw();
            Show(true);
        }

        /// <summary>Where the springs of the vehicles without separate wheel models stand (tank tracks).</summary>
        static Vector3 WheelSpot(int i)
        {
            return new Vector3((i & 1) == 0 ? -1.10f : 1.10f, 0f, i < 2 ? 1.55f : -1.55f);
        }

        /// <summary>One flat soft patch: a round spot under a tyre, or a box with soft edges under a body or track.</summary>
        void Patch(Vector3 at, Vector3 normal, float halfWidth, float halfLength, float alpha, bool box)
        {
            if (_used >= MaxPatches || alpha <= 0.004f) return;
            Vector3 fwd = Vector3.ProjectOnPlane(transform.forward, normal);
            if (fwd.sqrMagnitude < 1e-4f) return;
            fwd = fwd.normalized * halfLength;
            Vector3 right = Vector3.Cross(normal, fwd).normalized * halfWidth;
            int v = _used * 4;
            _verts[v] = at - right - fwd;
            _verts[v + 1] = at - right + fwd;
            _verts[v + 2] = at + right + fwd;
            _verts[v + 3] = at + right - fwd;
            var c = new Color32(6, 6, 8, (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f));
            _cols[v] = c; _cols[v + 1] = c; _cols[v + 2] = c; _cols[v + 3] = c;
            float u0 = box ? 0.5f : 0f, u1 = u0 + 0.5f;
            _uvs[v] = new Vector2(u0, 0f); _uvs[v + 1] = new Vector2(u0, 1f);
            _uvs[v + 2] = new Vector2(u1, 1f); _uvs[v + 3] = new Vector2(u1, 0f);
            _used++;
        }

        void Draw()
        {
            if (_tris == null)
            {
                _tris = new int[MaxPatches * 6];
                for (int q = 0; q < MaxPatches; q++)
                {
                    int v = q * 4, t = q * 6;
                    _tris[t] = v; _tris[t + 1] = v + 1; _tris[t + 2] = v + 2;
                    _tris[t + 3] = v; _tris[t + 4] = v + 2; _tris[t + 5] = v + 3;
                }
            }

            // Unused patches collapse into one point.
            for (int v = _used * 4; v < _verts.Length; v++) _verts[v] = _verts[0];

            if (_mesh != null)
            {
                _mesh.vertices = _verts;
                _mesh.colors32 = _cols;
                _mesh.uv = _uvs;
                _mesh.RecalculateBounds();
                return;
            }

            _mesh = new Mesh { name = "ContactShadow" };
            _mesh.MarkDynamic();
            _mesh.vertices = _verts;
            _mesh.colors32 = _cols;
            _mesh.uv = _uvs;
            _mesh.triangles = _tris;
            _mesh.RecalculateBounds();

            // Beside the car, not under it: the points are world positions.
            _sheet = new GameObject("ContactShadow");
            _sheet.transform.SetParent(transform.parent, false);
            _sheet.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            _sheet.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = _sheet.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = MatFactory.SkidMark(SoftSpot());
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.lightProbeUsage = LightProbeUsage.Off;
            _renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            _renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }

        /// <summary>Left half: a round soft spot. Right half: a box with soft edges. Nothing at any border.</summary>
        static Texture2D SoftSpot()
        {
            if (_softTex != null) return _softTex;
            const int size = 64;
            _softTex = new Texture2D(size * 2, size, TextureFormat.RGBA32, true)
            {
                name = "ContactSpot",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };
            var px = new Color32[size * 2 * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size * 2; x++)
                {
                    float u = Mathf.Abs((x % size + 0.5f) / size * 2f - 1f), w = Mathf.Abs((y + 0.5f) / size * 2f - 1f);
                    float d = x < size ? Mathf.Sqrt(u * u + w * w) : Mathf.Pow(u * u * u * u + w * w * w * w, 0.25f);
                    float soft = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(x < size ? 0.10f : 0.38f, 0.97f, d));
                    px[y * size * 2 + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(soft * 255f));
                }
            }
            _softTex.SetPixels32(px);
            _softTex.Apply(true, true);
            return _softTex;
        }
    }
}
