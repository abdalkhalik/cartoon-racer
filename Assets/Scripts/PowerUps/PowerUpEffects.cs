using UnityEngine;

namespace CartoonRacer
{
    /// <summary>Spawns the actual world objects and bursts behind each power-up.</summary>
    public static class PowerUpEffects
    {
        public static void SpawnBoostFlames(CarController car)
        {
            FX.Burst(car.transform.position - car.transform.forward * 2.2f + Vector3.up * 0.7f,
                     Palette.Boost, 26, 7f, 0.8f, 0.5f);
        }

        public static void FireRocket(CarController owner, CarController target,
                                      float damage = 20f, float turnRate = 145f, float speed = 34f)
        {
            var go = new GameObject("Rocket");
            go.transform.position = owner.transform.position + owner.transform.forward * 3.2f + Vector3.up * 1.1f;
            go.transform.rotation = owner.transform.rotation;

            Build.Part("Hull", PrimitiveType.Capsule, go.transform, Vector3.zero,
                new Vector3(0.42f, 0.55f, 0.42f), MatFactory.Solid(new Color(1f, 0.35f, 0.25f), 0.6f),
                new Vector3(90f, 0f, 0f));
            Build.Part("Nose", PrimitiveType.Sphere, go.transform, new Vector3(0f, 0f, 0.55f),
                new Vector3(0.4f, 0.4f, 0.4f), MatFactory.Glow(Palette.Gold, 2f));
            Build.Part("Fin_L", PrimitiveType.Cube, go.transform, new Vector3(-0.3f, 0f, -0.45f),
                new Vector3(0.06f, 0.34f, 0.34f), MatFactory.Solid(Color.white, 0.4f));
            Build.Part("Fin_R", PrimitiveType.Cube, go.transform, new Vector3(0.3f, 0f, -0.45f),
                new Vector3(0.06f, 0.34f, 0.34f), MatFactory.Solid(Color.white, 0.4f));

            var col = go.AddComponent<SphereCollider>();
            col.radius = 0.55f;
            col.isTrigger = true;

            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            var trail = FX.Flames(go.transform, new Vector3(0f, 0f, -0.7f), new Color(1f, 0.6f, 0.2f));
            trail.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            trail.Play();

            var rocket = go.AddComponent<RocketProjectile>();
            rocket.Owner = owner;
            rocket.Target = target;
            rocket.Damage = damage;
            rocket.TurnRate = turnRate;
            rocket.Speed = speed;
        }

        public static void DropTrap(CarController owner, PowerUpType type)
        {
            Vector3 pos = owner.transform.position - owner.transform.forward * 3.4f + Vector3.up * 0.25f;

            var go = new GameObject(type == PowerUpType.Banana ? "BananaPeel" : "OilSlick");
            go.transform.position = pos;

            if (type == PowerUpType.Banana)
            {
                var body = Build.Part("Peel", PrimitiveType.Capsule, go.transform, Vector3.zero,
                    new Vector3(0.5f, 0.34f, 0.5f), MatFactory.Solid(new Color(1f, 0.87f, 0.2f), 0.55f),
                    new Vector3(0f, 0f, 90f));
                body.transform.localPosition = new Vector3(0f, 0.18f, 0f);
                Build.Part("Tip", PrimitiveType.Sphere, go.transform, new Vector3(0.32f, 0.30f, 0f),
                    new Vector3(0.22f, 0.22f, 0.22f), MatFactory.Solid(new Color(0.45f, 0.30f, 0.12f), 0.3f));
            }
            else
            {
                // Opaque near-black with a purple sheen: reads as oil, not road paint, on device.
                Build.Part("Slick", PrimitiveType.Cylinder, go.transform, Vector3.zero,
                    new Vector3(4.2f, 0.03f, 3.5f), MatFactory.Solid(new Color(0.09f, 0.08f, 0.12f), 0.9f));
                Build.Part("Blob1", PrimitiveType.Cylinder, go.transform, new Vector3(1.9f, 0.0f, 0.9f),
                    new Vector3(1.3f, 0.028f, 1.1f), MatFactory.Solid(new Color(0.09f, 0.08f, 0.12f), 0.9f));
                Build.Part("Sheen", PrimitiveType.Cylinder, go.transform, new Vector3(0.5f, 0.025f, 0.4f),
                    new Vector3(1.6f, 0.03f, 1.2f), MatFactory.Solid(new Color(0.4f, 0.32f, 0.55f), 0.95f));
            }

            var col = go.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = type == PowerUpType.Banana ? 1.2f : 2.4f;

            var trap = go.AddComponent<TrapObject>();
            trap.Type = type;
            trap.Owner = owner;
        }

        public static void Shockwave(CarController owner, float radius, float force)
        {
            var go = new GameObject("Shockwave");
            go.transform.position = owner.transform.position + Vector3.up * 0.6f;
            var ring = Build.Part("Ring", PrimitiveType.Sphere, go.transform, Vector3.zero,
                Vector3.one, MatFactory.Glass(new Color(0.75f, 0.45f, 1f), 0.5f));
            var expander = go.AddComponent<ShockwaveVisual>();
            expander.Ring = ring.transform;
            expander.MaxRadius = radius;

            FX.Burst(go.transform.position, new Color(0.75f, 0.45f, 1f), 40, 12f, 0.7f, 0.6f);

            var racers = PowerUpUser.ActiveRacers();
            for (int i = 0; i < racers.Count; i++)
            {
                var car = racers[i] != null ? racers[i].Car : null;
                if (car == null || car == owner) continue;
                Vector3 to = car.transform.position - owner.transform.position;
                float dist = to.magnitude;
                if (dist > radius) continue;
                if (car.IsGhost) continue;
                if (car.ConsumeShield()) continue;
                float falloff = 1f - dist / radius;
                car.ApplyKnock(to.normalized + Vector3.up * 0.4f, force * falloff, true);

                var health = car.GetComponent<VehicleHealth>();
                if (health != null) health.TakeDamage(15f * falloff, owner);
            }
        }

        public static void DropMine(CarController owner)
        {
            Vector3 pos = owner.transform.position - owner.transform.forward * 3.6f + Vector3.up * 0.35f;

            var go = new GameObject("Mine");
            go.transform.position = pos;

            // Spiky black ball with a blinking fuse light — unmistakably a cartoon bomb.
            Build.Part("Ball", PrimitiveType.Sphere, go.transform, Vector3.zero,
                new Vector3(0.9f, 0.9f, 0.9f), MatFactory.Solid(new Color(0.16f, 0.15f, 0.20f), 0.5f));
            var spikeMat = MatFactory.Solid(new Color(0.35f, 0.34f, 0.42f), 0.6f);
            for (int i = 0; i < 6; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, i * 60f, 0f) * Vector3.forward;
                Build.Part("Spike" + i, PrimitiveType.Cube, go.transform, dir * 0.5f,
                    new Vector3(0.16f, 0.16f, 0.34f), spikeMat, Quaternion.LookRotation(dir).eulerAngles);
            }
            var lamp = Build.Part("Lamp", PrimitiveType.Sphere, go.transform, new Vector3(0f, 0.52f, 0f),
                new Vector3(0.24f, 0.24f, 0.24f), MatFactory.Glow(new Color(1f, 0.25f, 0.2f), 3f));

            var col = go.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 1.5f;

            var mine = go.AddComponent<MineObject>();
            mine.Owner = owner;
            mine.Lamp = lamp.GetComponent<MeshRenderer>();
        }

        public static void FireTornado(CarController owner)
        {
            var go = new GameObject("Tornado");
            go.transform.position = owner.transform.position + owner.transform.forward * 4.5f + Vector3.up * 0.2f;
            go.transform.rotation = Quaternion.LookRotation(
                Vector3.ProjectOnPlane(owner.transform.forward, Vector3.up).normalized, Vector3.up);

            // Stacked, widening discs that spin — a cartoon twister.
            var spin = Build.Empty("Funnel", go.transform).transform;
            var mat = MatFactory.Glass(new Color(0.75f, 0.82f, 0.92f), 0.55f);
            for (int i = 0; i < 5; i++)
            {
                float h = 0.5f + i * 0.85f;
                float w = 0.9f + i * 0.75f;
                Build.Part("Disc" + i, PrimitiveType.Cylinder, spin, new Vector3((i % 2) * 0.18f, h, 0f),
                    new Vector3(w, 0.34f, w), mat);
            }

            var col = go.AddComponent<CapsuleCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 2.2f, 0f);
            col.radius = 2.0f;
            col.height = 4.6f;

            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            var tornado = go.AddComponent<TornadoProjectile>();
            tornado.Owner = owner;
            tornado.Funnel = spin;
        }

        public static void FreezeFlash(CarController victim)
        {
            if (victim == null) return;
            FX.Burst(victim.transform.position + Vector3.up * 1.2f, new Color(0.6f, 0.95f, 1f), 34, 5f, 0.5f, 0.9f);
        }

        public static void Teleport(CarController car, RacerProgress progress)
        {
            var manager = RaceManager.Instance;
            if (manager == null || manager.Track == null || manager.Track.Waypoints == null) return;

            var track = manager.Track.Waypoints;
            int nearest = track.NearestIndex(car.transform.position);
            int destination = nearest + 9;

            Vector3 pos = track.Point(destination) + Vector3.up * 1.1f;
            Quaternion rot = Quaternion.LookRotation(track.Forward(destination), Vector3.up);

            FX.Burst(car.transform.position + Vector3.up, new Color(0.45f, 0.8f, 1f), 40, 8f, 0.6f, 0.5f);
            car.Teleport(pos, rot);
            FX.Burst(pos + Vector3.up, new Color(0.45f, 0.8f, 1f), 40, 8f, 0.6f, 0.5f);
        }
    }

    /// <summary>Expanding translucent sphere used by the shockwave power.</summary>
    public class ShockwaveVisual : MonoBehaviour
    {
        public Transform Ring;
        public float MaxRadius = 14f;
        public float Duration = 0.45f;
        float _t;

        void Update()
        {
            _t += Time.deltaTime / Duration;
            if (Ring != null)
            {
                float s = Mathf.Lerp(1f, MaxRadius * 2f, _t);
                Ring.localScale = new Vector3(s, s * 0.35f, s);
            }
            if (_t >= 1f) Destroy(gameObject);
        }
    }

    /// <summary>Homing rocket. Chases its target, then knocks it spinning.</summary>
    public class RocketProjectile : MonoBehaviour
    {
        public CarController Owner;
        public CarController Target;
        public float Speed = 34f;
        public float TurnRate = 145f;
        public float Life = 7f;
        public float Damage = 20f;

        float _age;

        void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            if (_age > Life) { Explode(false); return; }

            if (Target != null)
            {
                Vector3 desired = (Target.transform.position + Vector3.up * 0.7f) - transform.position;
                if (desired.sqrMagnitude > 0.01f)
                {
                    Quaternion look = Quaternion.LookRotation(desired.normalized, Vector3.up);
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, look, TurnRate * dt);
                }
            }

            transform.position += transform.forward * (Speed * dt);
            if (transform.position.y < -20f) Explode(false);
        }

        void OnTriggerEnter(Collider other)
        {
            var rb = other.attachedRigidbody;
            if (rb != null)
            {
                var car = rb.GetComponent<CarController>();
                if (car != null && car == Owner && _age < 0.4f) return;
                if (car != null && car.IsGhost) return;   // sails straight through a ghost
                if (car != null) { Explode(true, car); return; }
            }
            if (other.isTrigger) return;
            Explode(false);
        }

        void Explode(bool hitCar, CarController victim = null)
        {
            FX.Burst(transform.position, new Color(1f, 0.55f, 0.2f), 60, 13f, 1.1f, 0.75f);
            AudioManager.Play(SfxId.Explosion, transform.position);

            var racers = PowerUpUser.ActiveRacers();
            for (int i = 0; i < racers.Count; i++)
            {
                var car = racers[i] != null ? racers[i].Car : null;
                if (car == null) continue;
                float dist = Vector3.Distance(car.transform.position, transform.position);
                if (dist > 6.5f) continue;
                if (car.IsGhost) continue;
                if (car.ConsumeShield()) continue;
                Vector3 dir = (car.transform.position - transform.position).normalized;
                car.ApplyKnock(dir + Vector3.up * 0.6f, car == victim ? 11f : 7f, true);
                car.ApplySlow(1.2f, 0.55f);

                // In battle, rockets do real damage — direct hits hurt more than splash.
                if (car != Owner)
                {
                    var health = car.GetComponent<VehicleHealth>();
                    if (health != null) health.TakeDamage(car == victim ? Damage : Damage * 0.5f, Owner);
                }
            }
            Destroy(gameObject);
        }
    }

    /// <summary>Dropped bomb: arms after a moment, blinks, then blows whoever touches it sky-high.</summary>
    public class MineObject : MonoBehaviour
    {
        public CarController Owner;
        public MeshRenderer Lamp;
        public float Lifetime = 30f;

        float _age;
        Material _bright, _dim;

        void Start()
        {
            _bright = MatFactory.Glow(new Color(1f, 0.25f, 0.2f), 3f);
            _dim = MatFactory.Glow(new Color(0.5f, 0.12f, 0.1f), 0.8f);
        }

        void Update()
        {
            _age += Time.deltaTime;
            if (_age > Lifetime) { Destroy(gameObject); return; }
            if (Lamp != null)
                Lamp.sharedMaterial = Mathf.PingPong(_age * 2.2f, 1f) > 0.5f ? _bright : _dim;
        }

        void OnTriggerEnter(Collider other)
        {
            var rb = other.attachedRigidbody;
            if (rb == null) return;
            var car = rb.GetComponent<CarController>();
            if (car == null) return;
            if (car == Owner && _age < 1.4f) return;   // grace so you don't eat your own drop
            if (car.IsGhost) return;

            FX.Burst(transform.position + Vector3.up * 0.5f, new Color(1f, 0.5f, 0.15f), 70, 14f, 1.2f, 0.8f);
            AudioManager.Play(SfxId.Explosion, transform.position);

            var racers = PowerUpUser.ActiveRacers();
            for (int i = 0; i < racers.Count; i++)
            {
                var victim = racers[i] != null ? racers[i].Car : null;
                if (victim == null) continue;
                float dist = Vector3.Distance(victim.transform.position, transform.position);
                if (dist > 7f) continue;
                if (victim.IsGhost) continue;
                if (victim.ConsumeShield()) continue;

                float falloff = 1f - dist / 7f;
                Vector3 dir = (victim.transform.position - transform.position).normalized;
                victim.ApplyKnock(dir + Vector3.up * 0.9f, (victim == car ? 13f : 8f) * Mathf.Max(falloff, 0.4f), true);
                victim.ApplySlow(1.4f, 0.5f);

                var health = victim.GetComponent<VehicleHealth>();
                if (health != null && victim != Owner)
                    health.TakeDamage(victim == car ? 30f : 15f * falloff, Owner);
            }
            Destroy(gameObject);
        }
    }

    /// <summary>Wandering twister: marches forward with a sway and flings anyone it clips.</summary>
    public class TornadoProjectile : MonoBehaviour
    {
        public CarController Owner;
        public Transform Funnel;
        public float Speed = 16f;
        public float Life = 6.5f;

        float _age;
        Vector3 _heading;

        void Start()
        {
            _heading = transform.forward;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            if (_age > Life) { Fade(); return; }

            if (Funnel != null) Funnel.Rotate(0f, 540f * dt, 0f, Space.Self);

            // Serpentine drift so it sweeps a wide path instead of a straight line.
            Vector3 side = Vector3.Cross(Vector3.up, _heading);
            transform.position += (_heading + side * (Mathf.Sin(_age * 2.6f) * 0.45f)).normalized * (Speed * dt);

            // Hug the road over crests and dips; in the sky there is no ground, so it keeps altitude.
            RaycastHit hit;
            if (Physics.Raycast(transform.position + Vector3.up * 5f, Vector3.down, out hit, 14f))
            {
                float targetY = hit.point.y + 0.2f;
                transform.position = new Vector3(transform.position.x,
                    Mathf.Lerp(transform.position.y, targetY, 6f * dt), transform.position.z);
            }
        }

        void OnTriggerEnter(Collider other)
        {
            var rb = other.attachedRigidbody;
            if (rb == null) return;
            var car = rb.GetComponent<CarController>();
            if (car == null) return;
            if (car == Owner && _age < 0.6f) return;
            if (car.IsGhost) return;
            if (car.ConsumeShield()) return;

            // Fling, spin, and in battle: hurt.
            Vector3 up = Vector3.up * 1.2f;
            Vector3 away = (car.transform.position - transform.position).normalized * 0.6f;
            car.ApplyKnock(away + up, 12f, true);
            car.ApplySpin(1.1f);
            car.ApplySlow(1.3f, 0.6f);
            FX.Burst(car.transform.position + Vector3.up, new Color(0.8f, 0.86f, 0.95f), 30, 8f, 0.8f, 0.6f);
            AudioManager.Play(SfxId.Bump, transform.position);

            var health = car.GetComponent<VehicleHealth>();
            if (health != null && car != Owner) health.TakeDamage(18f, Owner);
        }

        void Fade()
        {
            FX.Burst(transform.position + Vector3.up * 1.5f, new Color(0.8f, 0.86f, 0.95f), 20, 5f, 0.6f, 0.5f);
            Destroy(gameObject);
        }
    }

    /// <summary>Banana peels spin cars out; oil slicks make them slither and slow down.</summary>
    public class TrapObject : MonoBehaviour
    {
        public PowerUpType Type = PowerUpType.Banana;
        public CarController Owner;
        public float Lifetime = 26f;

        float _age;

        void Update()
        {
            _age += Time.deltaTime;
            if (Type == PowerUpType.Banana)
                transform.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
            if (_age > Lifetime) Destroy(gameObject);
        }

        void OnTriggerEnter(Collider other)
        {
            var rb = other.attachedRigidbody;
            if (rb == null) return;
            var car = rb.GetComponent<CarController>();
            if (car == null) return;
            if (car == Owner && _age < 1.2f) return;
            if (car.IsGhost) return;
            if (car.ConsumeShield()) return;

            if (Type == PowerUpType.Banana)
            {
                car.ApplySpin(1.2f);
                car.ApplySlow(1.0f, 0.5f);
                FX.Burst(transform.position + Vector3.up * 0.4f, new Color(1f, 0.87f, 0.2f), 24, 5f, 0.4f, 0.8f);
                AudioManager.Play(SfxId.Bump, transform.position);
                Destroy(gameObject);
            }
            else
            {
                car.ApplySlow(2.0f, 0.55f);
                car.ApplySlippery(2.0f);
                AudioManager.Play(SfxId.Drop, transform.position, 0.6f);
            }
        }
    }
}
