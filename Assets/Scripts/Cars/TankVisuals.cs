using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Sculpted crafted battle tank with road wheels, swivelling turret, recoiling barrel and
    /// hatch-mounted commander for all graphics tiers.
    /// </summary>
    public static class TankVisualBuilder
    {
        // Crafted tank road-wheel radii (w0 and w5 are elevated sprockets/idlers at 0.30 m; w1..w4 are 0.27 m).
        public static readonly float[] CraftedWheelRadii = { 0.30f, 0.27f, 0.27f, 0.27f, 0.27f, 0.30f };
        // Distance from crafted barrel pivot (0, 1.56, 0.66) to muzzle tip (0, 1.56, 1.93).
        public const float CraftedBarrelMuzzleOffsetZ = 1.27f;
        // Existing TankGun.Fire() spawn offset along Barrel.forward.
        public const float TankGunShellForwardOffset = 2.40f;
        public const float CraftedBarrelRecoilDist = 0.28f;
        public const float RaceTankMuzzleOffsetZ = 1.10f;
        public const float RaceTankRecoilDist = 0.20f;

        public static CarVisual Create(Transform parent, Color bodyColor, string name = "Visual", bool racing = false)
        {
            CarVisual craftedTank = CreateCraftedTank(parent, bodyColor, name, racing);
            if (craftedTank == null && racing) craftedTank = CreateCraftedTank(parent, bodyColor, name, false);
            if (craftedTank != null)
                return craftedTank;

            return CreateMinimalFallback(parent, bodyColor, name);
        }

        static CarVisual CreateCraftedTank(Transform parent, Color bodyColor, string name, bool racing)
        {
            string model = racing ? "racetank" : "tank";
            bool hi = DriverVisualBuilder.NextRiderHi && LookSettings.Current != LookTier.Classic;
            CraftedAsset asset = MachineKit.LoadMachine(model, hi);
            if (asset == null)
                return null;

            var root = Build.Empty(name, parent);
            var visual = root.AddComponent<CarVisual>();
            visual.Root = root.transform;
            visual.BaseScale = Vector3.one;
            var t = root.transform;

            MachineInstance built = MachineKit.Build(asset, t, bodyColor, hi);
            if (built == null)
            {
                Build.SafeDestroy(root);
                return null;
            }

            Transform turretNode = built.Node("turret");
            Transform barrelNode = built.Node("barrel");

            var wheels = new List<Transform>(6);
            var radii = new List<float>(6);
            for (int i = 0; i < CraftedWheelRadii.Length; i++)
            {
                Transform w = built.Node("w" + i);
                if (w == null) continue;
                wheels.Add(w);
                radii.Add(CraftedWheelRadii[i]);
            }

            visual.Wheels = wheels.ToArray();
            visual.FrontWheels = System.Array.Empty<Transform>();
            visual.CraftedWheels = true;
            visual.CraftedWheelRadius = 0.27f;
            visual.CraftedWheelRadii = radii.ToArray();

            visual.Turret = turretNode;
            visual.RecoilBarrel = barrelNode;
            visual.BarrelRecoilDist = racing ? RaceTankRecoilDist : CraftedBarrelRecoilDist;

            // TankGun spawns shells at visual.Barrel.position + visual.Barrel.forward * 2.4f.
            // Anchor a child under the barrel node so shells emerge cleanly at the crafted muzzle.
            Transform barrelHost = barrelNode != null ? barrelNode : (turretNode != null ? turretNode : t);
            float anchorLocalZ = barrelNode != null
                ? ((racing ? RaceTankMuzzleOffsetZ : CraftedBarrelMuzzleOffsetZ) - TankGunShellForwardOffset)
                : 0f;
            var muzzleAnchor = Build.Empty("BarrelMuzzleAnchor", barrelHost, new Vector3(0f, 0f, anchorLocalZ)).transform;
            visual.Barrel = muzzleAnchor;

            MachineKit.BindVisualRenderers(visual, built, model, bodyColor, hi);
            visual.CacheCraftedRestPose();

            // Commander stands waist-up in the turret hatch and turns with the turret.
            Transform driverParent = turretNode != null ? turretNode : t;
            if (!DriverVisualBuilder.NextVehicleType.HasValue)
                DriverVisualBuilder.NextVehicleType = VehicleType.Tank;
            Transform head;
            Transform[] arms;
            visual.Driver = DriverVisualBuilder.Create(
                driverParent, racing ? DriverVisualBuilder.RaceTankHipsLocal : DriverVisualBuilder.TankHatchHipsLocal,
                DriverStyle.For(bodyColor),
                DriverPose.Helm, 0.88f, out head, out arms);
            visual.DriverHead = head;
            visual.DriverArms = arms;
            visual.Rider = visual.Driver != null ? visual.Driver.GetComponent<RiderRig>() : null;
            if (visual.Rider != null)
                visual.Rider.Seat(racing ? DriverVisualBuilder.SeatForRaceTank(driverParent)
                                         : DriverVisualBuilder.SeatForTank(driverParent));

            return visual;
        }

        static CarVisual CreateMinimalFallback(Transform parent, Color bodyColor, string name)
        {
            var root = Build.Empty(name, parent);
            var visual = root.AddComponent<CarVisual>();
            visual.Root = root.transform;
            visual.BaseScale = Vector3.one;
            visual.CurrentPaintColor = bodyColor;
            var t = root.transform;

            var bodyMr = Build.Part("Hull", PrimitiveType.Cube, t,
                new Vector3(0f, 0.95f, 0f), new Vector3(2.30f, 0.90f, 4.10f),
                MatFactory.Solid(bodyColor, 0.35f)).GetComponent<MeshRenderer>();
            var turret = Build.Empty("Turret", t, new Vector3(0f, 1.30f, -0.12f)).transform;
            var barrel = Build.Empty("Barrel", turret, new Vector3(0f, 0.26f, 0.78f)).transform;

            visual.Turret = turret;
            visual.Barrel = barrel;
            visual.Wheels = System.Array.Empty<Transform>();
            visual.FrontWheels = System.Array.Empty<Transform>();
            visual.BodyRenderers = new[] { bodyMr };
            visual.TailLights = System.Array.Empty<MeshRenderer>();
            return visual;
        }
    }

    /// <summary>
    /// The tank's main gun. Finds a target ahead (or follows manual aim), swings the turret onto
    /// it, and fires a shell on demand with a reload delay. Races are not health-based, so a hit
    /// slams the victim sideways and kills their speed; in the arena it also does real damage.
    /// </summary>
    public class TankGun : MonoBehaviour
    {
        public float Reload = 1.6f;
        public float Range = 90f;
        public float ShellSpeed = 62f;
        public float TurretSpeed = 1f;        // the racing tank turns its turret faster

        const float AutoTurretTurnRate = 130f;
        const float AimTurretTurnRate = 300f;
        const float AimAssistConeDeg = 9f;
        const float AimFireToleranceDeg = 4f;
        const float WaitShotWindow = 0.8f;    // long enough for half a turn while the hull turns the other way
        const float KeptShotWindow = 0.35f;

        CarController _car;
        PowerUpUser _power;
        float _cooldown;
        float _turretYaw;
        float _waitShotTimer;
        float _waitAimYaw;
        float _keptShotTimer;
        bool _keptHasAim;

        public bool Ready { get { return _cooldown <= 0f; } }
        public float ReloadFraction { get { return Mathf.Clamp01(1f - _cooldown / Reload); } }

        /// <summary>The vehicle the turret currently points at, used by the HUD target frame.</summary>
        public CarController Target { get; private set; }

        void Awake()
        {
            _car = GetComponent<CarController>();
            _power = GetComponent<PowerUpUser>();
        }

        void Update()
        {
            Step(Time.deltaTime);
        }

        /// <summary>Advances reload, turret aiming and buffered shots by dt. Exposed for headless checks.</summary>
        public void Step(float dt)
        {
            if (dt <= 0f) return;   // paused
            if (_car == null) _car = GetComponent<CarController>();
            if (_power == null) _power = GetComponent<PowerUpUser>();

            if (_cooldown > 0f) _cooldown -= dt;

            bool canFire = _car != null && _car.ControlsEnabled && !_car.Frozen;
            if (!canFire)
            {
                _keptShotTimer = 0f;
                _keptHasAim = false;
                _waitShotTimer = 0f;
            }
            else
            {
                if (_keptShotTimer > 0f)
                {
                    _keptShotTimer = Mathf.Max(0f, _keptShotTimer - dt);
                    if (_keptShotTimer <= 0f) _keptHasAim = false;
                }
                if (_waitShotTimer > 0f) _waitShotTimer = Mathf.Max(0f, _waitShotTimer - dt);
            }

            bool hasInputAim = _car != null && _car.Input.HasAim;
            bool aiming = hasInputAim || _waitShotTimer > 0f || (_keptShotTimer > 0f && _keptHasAim);
            float activeAimYaw = hasInputAim ? _car.Input.AimYaw : _waitAimYaw;

            float turretErr = 0f;
            if (aiming)
            {
                float yawRad = activeAimYaw * Mathf.Deg2Rad;
                Vector3 aimDir = new Vector3(Mathf.Sin(yawRad), 0f, Mathf.Cos(yawRad));
                CarController target = FindAimTarget(aimDir);
                Target = target;
                turretErr = AimTurretAtDirection(aimDir, target, dt);
            }
            else
            {
                CarController target = AimTarget();
                Target = target;
                AimTurret(target, dt);
            }

            bool wantsFire = canFire && _car.Input.Fire;
            if (wantsFire)
            {
                if (_cooldown > 0f)
                {
                    // Player only: keep a shot asked for within 0.35 s of reload completion.
                    if (_car.IsPlayer)
                    {
                        // Letting go of the aim a moment before the fire button keeps the last direction.
                        _keptShotTimer = KeptShotWindow;
                        if (hasInputAim)
                        {
                            _keptHasAim = true;
                            _waitAimYaw = _car.Input.AimYaw;
                        }
                    }
                }
                else if (aiming && turretErr > AimFireToleranceDeg)
                {
                    if (hasInputAim)
                    {
                        _waitShotTimer = WaitShotWindow;
                        _waitAimYaw = _car.Input.AimYaw;
                    }
                    else if (_keptShotTimer > 0f && _keptHasAim)
                    {
                        // The aim was let go with the fire button still down: finish the turn, then shoot.
                        _keptShotTimer = 0f;
                        _keptHasAim = false;
                        _waitShotTimer = WaitShotWindow;
                    }
                }
                else
                {
                    Fire();
                    _keptShotTimer = 0f;
                    _keptHasAim = false;
                    _waitShotTimer = 0f;
                }
            }
            else if (canFire && _cooldown <= 0f)
            {
                if (_keptShotTimer > 0f)
                {
                    if (aiming && turretErr > AimFireToleranceDeg)
                    {
                        _keptShotTimer = 0f;
                        _keptHasAim = false;
                        _waitShotTimer = WaitShotWindow;
                        if (hasInputAim) _waitAimYaw = _car.Input.AimYaw;
                    }
                    else
                    {
                        Fire();
                        _keptShotTimer = 0f;
                        _keptHasAim = false;
                        _waitShotTimer = 0f;
                    }
                }
                else if (_waitShotTimer > 0f && turretErr <= AimFireToleranceDeg)
                {
                    Fire();
                    _waitShotTimer = 0f;
                }
            }
        }

        CarController AimTarget()
        {
            if (_power == null) return null;
            // Anything in front, whether or not it is a race rival we are chasing.
            return _power.FindTargetAhead(Range);
        }

        CarController FindAimTarget(Vector3 aimDir)
        {
            var racers = PowerUpUser.ActiveRacers();
            if (racers == null || racers.Count == 0) return null;

            CarController best = null;
            float bestAngle = AimAssistConeDeg;
            Vector3 myPos = transform.position;

            for (int i = 0; i < racers.Count; i++)
            {
                var other = racers[i];
                if (other == null || other.Car == null || other.Car == _car) continue;

                var health = other.Car.GetComponent<VehicleHealth>();
                if (health != null && health.Dead) continue;

                Vector3 to = other.transform.position - myPos;
                float dist = to.magnitude;
                if (dist > Range || dist < 1f) continue;

                Vector3 flatTo = new Vector3(to.x, 0f, to.z);
                if (flatTo.sqrMagnitude < 0.01f) continue;

                float angle = Vector3.Angle(aimDir, flatTo);
                if (angle <= bestAngle)
                {
                    bestAngle = angle;
                    best = other.Car;
                }
            }
            return best;
        }

        float AimTurretAtDirection(Vector3 aimDir, CarController target, float dt)
        {
            if (_car == null || _car.Visual == null || _car.Visual.Turret == null) return 0f;

            Vector3 localDir;
            if (target != null)
            {
                Vector3 to = target.transform.position - transform.position;
                localDir = transform.InverseTransformDirection(to);
            }
            else
            {
                localDir = transform.InverseTransformDirection(aimDir);
            }

            float desired = Mathf.Atan2(localDir.x, localDir.z) * Mathf.Rad2Deg;
            _turretYaw = Mathf.MoveTowardsAngle(_turretYaw, desired, AimTurretTurnRate * TurretSpeed * dt);
            _car.Visual.Turret.localRotation = Quaternion.Euler(0f, _turretYaw, 0f);
            UpdateBarrelPitch(target, dt);

            return Mathf.Abs(Mathf.DeltaAngle(_turretYaw, desired));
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
            _turretYaw = Mathf.MoveTowardsAngle(_turretYaw, desired, AutoTurretTurnRate * TurretSpeed * dt);
            _car.Visual.Turret.localRotation = Quaternion.Euler(0f, _turretYaw, 0f);
            UpdateBarrelPitch(target, dt);
        }

        void UpdateBarrelPitch(CarController target, float dt)
        {
            if (_car.Visual.RecoilBarrel == null) return;

            float desiredPitch = 0f;
            if (target != null)
            {
                Vector3 toTarget = (target.transform.position + Vector3.up * 0.9f) - _car.Visual.RecoilBarrel.position;
                Vector3 localTo = _car.Visual.Turret.InverseTransformDirection(toTarget);
                float horiz = Mathf.Sqrt(localTo.x * localTo.x + localTo.z * localTo.z);
                desiredPitch = Mathf.Atan2(localTo.y, Mathf.Max(2f, horiz)) * Mathf.Rad2Deg;
            }
            _car.Visual.SetBarrelPitch(desiredPitch, dt);
        }

        void Fire()
        {
            _cooldown = Reload;

            Transform muzzle = _car.Visual != null && _car.Visual.Barrel != null
                ? _car.Visual.Barrel : transform;
            Vector3 dir = muzzle.forward;
            Vector3 origin = muzzle.position + dir * 2.4f;

            if (_car.Visual != null)
                _car.Visual.TriggerBarrelRecoil();

            TankShell.Spawn(origin, dir, _car);

            if (Application.isPlaying)
            {
                FX.Burst(origin, new Color(1f, 0.85f, 0.35f), 26, 9f, 0.5f, 0.35f);
                AudioManager.Play(SfxId.Rocket, transform.position, 0.9f);
            }

            if (_car.IsPlayer)
                Haptics.Thump(0.7f);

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
        bool _spent;

        float _age;

        public static void Spawn(Vector3 position, Vector3 direction, CarController owner)
        {
            var go = new GameObject("TankShell");
            go.transform.position = position;
            go.transform.rotation = Quaternion.LookRotation(direction, Vector3.up);

            Model(go.transform);

            var col = go.AddComponent<SphereCollider>();
            col.radius = 0.42f;
            col.isTrigger = true;

            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            var shell = go.AddComponent<TankShell>();
            shell.Owner = owner;
        }

        internal static void Model(Transform root)
        {
            if (RealLook.Active)
            {
                // Dull brass slug with a short orange trail, not a shining white capsule.
                Build.Part("Slug", PrimitiveType.Capsule, root, Vector3.zero,
                    new Vector3(0.21f, 0.27f, 0.21f), MatFactory.Solid(new Color(0.46f, 0.35f, 0.18f), 0.55f, 0.75f),
                    new Vector3(90f, 0f, 0f));
                Build.Part("Trail", PrimitiveType.Capsule, root, new Vector3(0f, 0f, -0.66f),
                    new Vector3(0.08f, 0.52f, 0.08f), MatFactory.Glow(new Color(1f, 0.42f, 0.10f), 1.3f),
                    new Vector3(90f, 0f, 0f));
            }
            else
            {
                Build.Part("Slug", PrimitiveType.Capsule, root, Vector3.zero,
                    new Vector3(0.28f, 0.34f, 0.28f), MatFactory.Glow(new Color(1f, 0.78f, 0.28f), 2.2f),
                    new Vector3(90f, 0f, 0f));
                Build.Part("Tip", PrimitiveType.Sphere, root, new Vector3(0f, 0f, 0.32f),
                    new Vector3(0.26f, 0.26f, 0.26f), MatFactory.Solid(new Color(0.5f, 0.5f, 0.55f), 0.8f, 0.6f));
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            if (_age > Life) { Burst(false); return; }
            Vector3 step = transform.forward * (Speed * dt);
            if (RaceField.PaintCrossesWall(transform.position, step)) { Burst(false); return; }
            transform.position += step;
            if (transform.position.y < -25f) Destroy(gameObject);
        }

        void OnTriggerEnter(Collider other)
        {
            if (_spent) return;
            if (other.TryGetComponent<RaceField>(out var foam) && foam.OpenFoam())
            {
                Burst(false);
                return;
            }
            var rb = other.attachedRigidbody;
            if (rb != null)
            {
                var car = rb.GetComponent<CarController>();
                if (car != null)
                {
                    if (car == Owner) return;          // never our own barrel
                    if (car.IsGhost || car.IsInManoeuvre) return;
                    Burst(true, car);
                    return;
                }
            }
            if (other.isTrigger) return;
            Burst(false);                               // scenery and walls stop it
        }

        void Burst(bool hitCar, CarController victim = null)
        {
            // Hull and turret can overlap the same projectile during one physics tick.
            if (_spent) return;
            _spent = true;
            FX.Burst(transform.position, new Color(1f, 0.6f, 0.25f), 48, 12f, 0.9f, 0.6f);
            AudioManager.Play(SfxId.Explosion, transform.position, 0.85f);

            if (hitCar && victim && victim.TryGetComponent<PowerUpUser>(out var user) && user.OnRoad)
            {
                // A head-on paint hit used to add up to 12 m/s vertically,
                // launching tanks over the edge and sometimes stacking twice.
                user.TakePaintHit(transform.forward);
            }
            else if (hitCar && victim != null && !victim.ConsumeShield())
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
