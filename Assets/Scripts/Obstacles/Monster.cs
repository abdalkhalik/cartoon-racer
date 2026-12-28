using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// The roadside monster winds up, lunges and knocks racers toward the open lane.
    /// A shield absorbs one grab.
    /// </summary>
    public class MonsterHazard : MonoBehaviour
    {
        public Vector3 RestPoint;
        public Vector3 LungePoint;
        public float IdleTime = 4.5f;
        public float TelegraphTime = 1.0f;
        public float LungeTime = 0.55f;

        enum Phase { Idle, Telegraph, Lunge, Catch, Return }

        Phase _phase = Phase.Idle;
        float _timer;
        float _blink;
        Transform _body;
        Vector3 _bodyScale = Vector3.one;
        readonly System.Collections.Generic.HashSet<CarController> _caught = new System.Collections.Generic.HashSet<CarController>();

        void Awake()
        {
            _body = transform.childCount > 0 ? transform.GetChild(0) : transform;
            _bodyScale = _body.localScale;
            _timer = IdleTime * Random.Range(0.5f, 1f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _timer -= dt;
            _blink += dt;

            switch (_phase)
            {
                case Phase.Idle:
                    // Happy bouncing nap by the roadside.
                    _body.localScale = Vector3.Lerp(_body.localScale,
                        _bodyScale * (1f + Mathf.Sin(_blink * 2.4f) * 0.04f), 8f * dt);
                    transform.position = Vector3.Lerp(transform.position, RestPoint, 2.5f * dt);
                    if (_timer <= 0f) Enter(Phase.Telegraph, TelegraphTime);
                    break;

                case Phase.Telegraph:
                    // Big obvious wind-up squash so players get a fair warning.
                    _body.localScale = Vector3.Lerp(_body.localScale,
                        new Vector3(_bodyScale.x * 1.25f, _bodyScale.y * 0.7f, _bodyScale.z * 1.25f), 10f * dt);
                    if (_timer <= 0f)
                    {
                        Enter(Phase.Lunge, LungeTime);
                        _caught.Clear();
                        AudioManager.Play(SfxId.Giant, transform.position, 0.8f);
                    }
                    break;

                case Phase.Lunge:
                    {
                        float t = 1f - Mathf.Clamp01(_timer / LungeTime);
                        transform.position = Vector3.Lerp(RestPoint, LungePoint, Mathf.SmoothStep(0f, 1f, t));
                        _body.localScale = Vector3.Lerp(_body.localScale, _bodyScale * 1.1f, 10f * dt);
                        if (_timer <= 0f) Enter(Phase.Catch, 0.8f);
                    }
                    break;

                case Phase.Catch:
                    // Sits on the road for a beat, still dangerous, then shuffles home.
                    if (_timer <= 0f)
                    {
                        Enter(Phase.Return, 1.4f);
                    }
                    break;

                case Phase.Return:
                    transform.position = Vector3.Lerp(transform.position, RestPoint, 2.2f * dt);
                    _body.localScale = Vector3.Lerp(_body.localScale, _bodyScale, 6f * dt);
                    if (_timer <= 0f) Enter(Phase.Idle, IdleTime * Random.Range(0.8f, 1.3f));
                    break;
            }
        }

        void Enter(Phase phase, float duration)
        {
            _phase = phase;
            _timer = duration;
        }

        void OnTriggerStay(Collider other)
        {
            // Only close the paws at the visibly telegraphed landing spot.
            // Sweeping the grab trigger across both lanes made the escape lane lethal.
            if (_phase != Phase.Catch) return;
            var rb = other.attachedRigidbody;
            if (rb == null) return;
            var car = rb.GetComponent<CarController>();
            if (car == null) return;

            if (car.IsGhost || car.IsInManoeuvre || car.Body.isKinematic || !_caught.Add(car)) return;
            if (car.TryGetComponent<PowerUpUser>(out var user) && user.Protected) return;
            if (car.ConsumeShield())
            {
                AudioManager.Play(SfxId.Break, car.transform.position);
                return;
            }

            // One hit per lunge. Keep the racer on the same road and preserve steering,
            // lap progress and momentum. Catching the nose costs more speed than a shield.
            Vector3 at = car.transform.position;
            Vector3 away = Vector3.ProjectOnPlane(LungePoint - RestPoint, Vector3.up).normalized;
            var road = car.TrackRef;
            if (road && car.TryGetComponent<RacerProgress>(out var rider) && rider.RoadIndex >= 0)
            {
                var right = road.Right(rider.RoadIndex);
                float side = Vector3.Dot(at-road.Point(rider.RoadIndex),right);
                if (Mathf.Abs(side) > .4f) away = -right * Mathf.Sign(side);
            }
            var velocity = car.Body.linearVelocity;
            car.Body.linearVelocity = velocity - Vector3.ProjectOnPlane(velocity,Vector3.up) * .45f;
            car.ApplyKnock(away, 6f);
            car.ApplySlow(1.1f, .62f);
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                var state = Random.state;
                FX.Burst(at + Vector3.up, new Color(1f,.71f,.35f), 18, 6f, .38f, .48f);
                Random.state = state;
            }
            AudioManager.Play(SfxId.Break, at);

            if (car.IsPlayer)
            {
                var cam = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
                if (cam != null) cam.Shake(0.8f);
            }
        }
    }

    /// <summary>Builds the monster out of primitives and plants it beside a waypoint.</summary>
    public static class MonsterBuilder
    {
        public static void Create(Transform parent, WaypointTrack wp, int index)
        {
            Create(parent, wp, index, WorldLook.CurrentTheme, WaterSurface.HasTrackField);
        }

        public static void Create(Transform parent, WaypointTrack wp, int index, TrackTheme theme, bool isWater)
        {
            float half = wp.Width * 0.5f;
            Vector3 right = wp.Right(index);
            Vector3 center = wp.Point(index);

            Vector3 rest = center + right * (half + 4.5f);
            Vector3 lunge = center - right * (half * 0.35f);

            var go = new GameObject("RoadMonster");
            go.transform.SetParent(parent, false);
            go.transform.position = rest;
            go.transform.rotation = Quaternion.LookRotation(-right, Vector3.up);

            var body = Build.Empty("Body", go.transform);

            if (RealLook.Active)
            {
                var effigy = Build.MeshObject("Effigy", body.transform,
                    RealHazardMeshes.RoadMonster(theme, isWater), RealLook.Surface(), false);
                var emr = effigy.GetComponent<MeshRenderer>();
                if (emr != null)
                {
                    emr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    emr.receiveShadows = true;
                }

                Mesh eyeMesh = RealHazardMeshes.RoadMonsterEyes(theme, isWater);
                if (eyeMesh != null)
                {
                    var eyes = Build.MeshObject("Eyes", body.transform, eyeMesh,
                        RealHazardMeshes.RealCraftedMat(), false);
                    var eyemr = eyes.GetComponent<MeshRenderer>();
                    if (eyemr != null)
                    {
                        eyemr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        eyemr.receiveShadows = true;
                    }
                }

                Color glowCol;
                float glowStrength;
                Mesh glowMesh = RealHazardMeshes.RoadMonsterGlow(theme, isWater, out glowCol, out glowStrength);
                if (glowMesh != null)
                {
                    var glow = Build.MeshObject("Glow", body.transform, glowMesh,
                        RealLook.Glow(glowCol, glowStrength), false);
                    var gmr = glow.GetComponent<MeshRenderer>();
                    if (gmr != null)
                    {
                        gmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        gmr.receiveShadows = false;
                    }
                }
            }
            else
            {
                Color skin = new Color(0.72f, 0.52f, 0.95f);
                Color belly = new Color(0.92f, 0.82f, 1f);
                Material skinMat = MatFactory.Solid(skin, 0.45f);
                Material bellyMat = MatFactory.Solid(belly, 0.5f);

                // Big squashy body with a belly patch.
                Build.Part("Torso", PrimitiveType.Sphere, body.transform,
                    new Vector3(0f, 2.1f, 0f), new Vector3(4.4f, 4.0f, 3.8f), skinMat);
                Build.Part("Belly", PrimitiveType.Sphere, body.transform,
                    new Vector3(0f, 1.7f, 1.35f), new Vector3(2.8f, 2.6f, 1.6f), bellyMat);

                // Giant friendly eyes.
                for (int s = -1; s <= 1; s += 2)
                {
                    Build.Part("Eye", PrimitiveType.Sphere, body.transform,
                        new Vector3(s * 0.85f, 3.3f, 1.55f), new Vector3(1.05f, 1.05f, 0.7f),
                        MatFactory.Solid(Color.white, 0.7f));
                    Build.Part("Pupil", PrimitiveType.Sphere, body.transform,
                        new Vector3(s * 0.85f, 3.28f, 1.95f), new Vector3(0.45f, 0.45f, 0.3f),
                        MatFactory.Solid(new Color(0.15f, 0.12f, 0.2f), 0.6f));
                }

                // Stubby horns, arms and feet.
                Build.Part("Horn_L", PrimitiveType.Sphere, body.transform,
                    new Vector3(-1.1f, 4.15f, 0f), new Vector3(0.6f, 0.8f, 0.6f), MatFactory.Glow(Palette.Gold, 1.2f));
                Build.Part("Horn_R", PrimitiveType.Sphere, body.transform,
                    new Vector3(1.1f, 4.15f, 0f), new Vector3(0.6f, 0.8f, 0.6f), MatFactory.Glow(Palette.Gold, 1.2f));
                Build.Part("Arm_L", PrimitiveType.Capsule, body.transform,
                    new Vector3(-2.15f, 2.0f, 0.6f), new Vector3(0.7f, 0.9f, 0.7f), skinMat, new Vector3(0f, 0f, 35f));
                Build.Part("Arm_R", PrimitiveType.Capsule, body.transform,
                    new Vector3(2.15f, 2.0f, 0.6f), new Vector3(0.7f, 0.9f, 0.7f), skinMat, new Vector3(0f, 0f, -35f));
                Build.Part("Foot_L", PrimitiveType.Sphere, body.transform,
                    new Vector3(-1.0f, 0.4f, 0.4f), new Vector3(1.3f, 0.8f, 1.5f), skinMat);
                Build.Part("Foot_R", PrimitiveType.Sphere, body.transform,
                    new Vector3(1.0f, 0.4f, 0.4f), new Vector3(1.3f, 0.8f, 1.5f), skinMat);
            }

            // The grab zone.
            var trigger = go.AddComponent<SphereCollider>();
            trigger.center = new Vector3(0f, 1.8f, 0.4f);
            trigger.radius = 2.3f;
            trigger.isTrigger = true;

            var hazard = go.AddComponent<MonsterHazard>();
            hazard.RestPoint = rest;
            hazard.LungePoint = lunge;
        }
    }
}
