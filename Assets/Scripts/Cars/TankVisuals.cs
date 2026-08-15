using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Stubby cartoon battle tank: fat tracks, a rounded hull and a turret that swivels onto
    /// whoever is unlucky enough to be in front. The commander rides in the hatch.
    /// </summary>
    public static class TankVisualBuilder
    {
        public static CarVisual Create(Transform parent, Color bodyColor, string name = "Visual")
        {
            var root = Build.Empty(name, parent);
            var visual = root.AddComponent<CarVisual>();
            visual.Root = root.transform;
            var t = root.transform;

            Material body = MatFactory.Solid(bodyColor, 0.35f);
            Material trim = MatFactory.Solid(Palette.Darker(bodyColor, 0.4f), 0.3f);
            Material track = MatFactory.Solid(new Color(0.17f, 0.17f, 0.20f), 0.15f);
            Material steel = MatFactory.Solid(new Color(0.55f, 0.57f, 0.62f), 0.7f, 0.5f);
            Material lamp = MatFactory.Glow(Palette.Headlight, 2.5f);

            var bodyRenderers = new List<MeshRenderer>();

            // Hull: a wide slab with a sloped glacis plate at the front.
            bodyRenderers.Add(Build.Part("Hull", PrimitiveType.Cube, t,
                new Vector3(0f, 1.05f, 0f), new Vector3(2.30f, 0.85f, 4.10f), body).GetComponent<MeshRenderer>());
            bodyRenderers.Add(Build.Part("Glacis", PrimitiveType.Cube, t,
                new Vector3(0f, 1.02f, 2.05f), new Vector3(2.30f, 0.90f, 1.10f), body,
                new Vector3(38f, 0f, 0f)).GetComponent<MeshRenderer>());
            Build.Part("Skirt_L", PrimitiveType.Cube, t,
                new Vector3(-1.18f, 0.95f, 0f), new Vector3(0.18f, 0.55f, 3.90f), trim);
            Build.Part("Skirt_R", PrimitiveType.Cube, t,
                new Vector3(1.18f, 0.95f, 0f), new Vector3(0.18f, 0.55f, 3.90f), trim);

            // Tracks: a long box each side with visible road wheels that roll.
            var wheels = new List<Transform>();
            for (int side = -1; side <= 1; side += 2)
            {
                Build.Part("Track", PrimitiveType.Cube, t,
                    new Vector3(side * 1.16f, 0.62f, 0f), new Vector3(0.62f, 1.10f, 4.30f), track);
                for (int w = 0; w < 4; w++)
                {
                    float z = -1.45f + w * 0.97f;
                    var pivot = Build.Empty("Wheel_" + (side < 0 ? "L" : "R") + w, t,
                        new Vector3(side * 1.16f, 0.52f, z)).transform;
                    pivot.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    Build.Part("Roller", PrimitiveType.Cylinder, pivot, Vector3.zero,
                        new Vector3(0.80f, 0.16f, 0.80f), steel);
                    wheels.Add(pivot);
                }
            }

            // Turret ring + turret + gun. The turret is a pivot so TankGun can aim it.
            Build.Part("Ring", PrimitiveType.Cylinder, t,
                new Vector3(0f, 1.48f, -0.15f), new Vector3(1.70f, 0.08f, 1.70f), trim);
            var turret = Build.Empty("Turret", t, new Vector3(0f, 1.56f, -0.15f)).transform;
            bodyRenderers.Add(Build.Part("TurretBody", PrimitiveType.Sphere, turret,
                new Vector3(0f, 0.20f, 0f), new Vector3(1.85f, 1.05f, 2.10f), body).GetComponent<MeshRenderer>());
            Build.Part("Hatch", PrimitiveType.Cylinder, turret,
                new Vector3(0f, 0.52f, -0.45f), new Vector3(0.80f, 0.08f, 0.80f), trim);
            Build.Part("Mantlet", PrimitiveType.Cube, turret,
                new Vector3(0f, 0.18f, 0.85f), new Vector3(0.85f, 0.60f, 0.50f), trim);

            // Barrel hangs off the turret so it swings with it.
            var barrel = Build.Empty("Barrel", turret, new Vector3(0f, 0.18f, 1.05f)).transform;
            Build.Part("Tube", PrimitiveType.Cylinder, barrel, new Vector3(0f, 0f, 1.15f),
                new Vector3(0.22f, 1.15f, 0.22f), steel, new Vector3(90f, 0f, 0f));
            Build.Part("Muzzle", PrimitiveType.Cylinder, barrel, new Vector3(0f, 0f, 2.28f),
                new Vector3(0.32f, 0.18f, 0.32f), trim, new Vector3(90f, 0f, 0f));

            // Commander in the hatch — half a driver, so no legs poke through the roof.
            Transform head; Transform[] arms;
            visual.Driver = DriverVisualBuilder.Create(turret, new Vector3(0f, 0.34f, -0.45f),
                DriverStyle.For(bodyColor), DriverPose.Helm, 0.9f, out head, out arms);
            visual.DriverHead = head;
            visual.DriverArms = arms;

            Build.Part("Headlight_L", PrimitiveType.Sphere, t,
                new Vector3(-0.72f, 1.35f, 2.28f), new Vector3(0.34f, 0.34f, 0.22f), lamp);
            Build.Part("Headlight_R", PrimitiveType.Sphere, t,
                new Vector3(0.72f, 1.35f, 2.28f), new Vector3(0.34f, 0.34f, 0.22f), lamp);

            // Aerial reuses the antenna wobble.
            var aerial = Build.Empty("Aerial", t, new Vector3(-0.85f, 1.60f, -1.55f));
            Build.Part("Rod", PrimitiveType.Cylinder, aerial.transform, new Vector3(0f, 0.85f, 0f),
                new Vector3(0.05f, 0.85f, 0.05f), steel);
            visual.Antenna = aerial.transform;

            visual.Turret = turret;
            visual.Barrel = barrel;
            visual.Wheels = wheels.ToArray();
            visual.FrontWheels = new Transform[0];   // tracks do not steer
            visual.BodyRenderers = bodyRenderers.ToArray();
            visual.TailLights = new MeshRenderer[0];
            visual.BaseScale = Vector3.one;
            return visual;
        }
    }

    /// <summary>
    /// The tank's main gun. Finds a target ahead, swings the turret onto it, and fires a shell
    /// on demand with a reload delay. Races are not health-based, so a hit slams the victim
    /// sideways and kills their speed; in the arena it also does real damage.
    /// </summary>
    public class TankGun : MonoBehaviour
    {
        public float Reload = 1.6f;
        public float Range = 90f;
        public float ShellSpeed = 62f;

        CarController _car;
        PowerUpUser _power;
        float _cooldown;
        float _turretYaw;

        public bool Ready { get { return _cooldown <= 0f; } }
        public float ReloadFraction { get { return Mathf.Clamp01(1f - _cooldown / Reload); } }

        void Awake()
        {
            _car = GetComponent<CarController>();
            _power = GetComponent<PowerUpUser>();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (_cooldown > 0f) _cooldown -= dt;

            var target = AimTarget();
            AimTurret(target, dt);

            bool wantsFire = _car != null && _car.ControlsEnabled && !_car.Frozen && _car.Input.Fire;
            if (wantsFire && _cooldown <= 0f) Fire();
        }

        CarController AimTarget()
        {
            if (_power == null) return null;
            // Anything in front, whether or not it is a race rival we are chasing.
            return _power.FindTargetAhead(Range);
        }

        void AimTurret(CarController target, float dt)
        {
            if (_car == null || _car.Visual == null || _car.Visual.Turret == null) return;

            float desired = 0f;
            if (target != null)
            {
                Vector3 to = target.transform.position - transform.position;
                Vector3 local = transform.InverseTransformDirection(to);
                desired = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
                desired = Mathf.Clamp(desired, -100f, 100f);
            }
            _turretYaw = Mathf.MoveTowardsAngle(_turretYaw, desired, 130f * dt);
            _car.Visual.Turret.localRotation = Quaternion.Euler(0f, _turretYaw, 0f);
        }

        void Fire()
        {
            _cooldown = Reload;

            Transform muzzle = _car.Visual != null && _car.Visual.Barrel != null
                ? _car.Visual.Barrel : transform;
            Vector3 dir = muzzle.forward;
            Vector3 origin = muzzle.position + dir * 2.4f;

            TankShell.Spawn(origin, dir, _car);

            FX.Burst(origin, new Color(1f, 0.85f, 0.35f), 26, 9f, 0.5f, 0.35f);
            AudioManager.Play(SfxId.Rocket, transform.position, 0.9f);

            // Recoil: a real shove backwards, which on a light surface can even step the tail out.
            if (_car.Body != null)
                _car.Body.AddForce(-dir * 4.5f, ForceMode.VelocityChange);
        }
    }

    /// <summary>A tank shell: fast, straight, and it hits hard.</summary>
    public class TankShell : MonoBehaviour
    {
        public CarController Owner;
        public float Speed = 62f;
        public float Life = 3.2f;
        public float Damage = 26f;

        float _age;

        public static void Spawn(Vector3 position, Vector3 direction, CarController owner)
        {
            var go = new GameObject("TankShell");
            go.transform.position = position;
            go.transform.rotation = Quaternion.LookRotation(direction, Vector3.up);

            Build.Part("Slug", PrimitiveType.Capsule, go.transform, Vector3.zero,
                new Vector3(0.28f, 0.34f, 0.28f), MatFactory.Glow(new Color(1f, 0.78f, 0.28f), 2.2f),
                new Vector3(90f, 0f, 0f));
            Build.Part("Tip", PrimitiveType.Sphere, go.transform, new Vector3(0f, 0f, 0.32f),
                new Vector3(0.26f, 0.26f, 0.26f), MatFactory.Solid(new Color(0.5f, 0.5f, 0.55f), 0.8f, 0.6f));

            var col = go.AddComponent<SphereCollider>();
            col.radius = 0.42f;
            col.isTrigger = true;

            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            var shell = go.AddComponent<TankShell>();
            shell.Owner = owner;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            if (_age > Life) { Burst(false); return; }
            transform.position += transform.forward * (Speed * dt);
            if (transform.position.y < -25f) Destroy(gameObject);
        }

        void OnTriggerEnter(Collider other)
        {
            var rb = other.attachedRigidbody;
            if (rb != null)
            {
                var car = rb.GetComponent<CarController>();
                if (car != null)
                {
                    if (car == Owner) return;          // never our own barrel
                    if (car.IsGhost) return;
                    Burst(true, car);
                    return;
                }
            }
            if (other.isTrigger) return;
            Burst(false);                               // scenery and walls stop it
        }

        void Burst(bool hitCar, CarController victim = null)
        {
            FX.Burst(transform.position, new Color(1f, 0.6f, 0.25f), 48, 12f, 0.9f, 0.6f);
            AudioManager.Play(SfxId.Explosion, transform.position, 0.85f);

            if (hitCar && victim != null && !victim.ConsumeShield())
            {
                Vector3 dir = (victim.transform.position - transform.position).normalized;
                victim.ApplyKnock(dir + Vector3.up * 0.55f, 12f, true);
                victim.ApplySpin(0.9f);
                victim.ApplySlow(1.6f, 0.5f);

                var health = victim.GetComponent<VehicleHealth>();
                if (health != null) health.TakeDamage(Damage, Owner);
            }
            Destroy(gameObject);
        }
    }
}
