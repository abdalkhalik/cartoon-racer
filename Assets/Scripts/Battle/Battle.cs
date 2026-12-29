using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    // =====================================================================================
    //  BATTLE MODE — arena fights instead of races. Cars brawl on a walled arena floor,
    //  boats on an open-water pool, planes inside a tall sky cage with full climb freedom.
    //  Every fighter has health; combat powers are handed out automatically. Last one
    //  standing wins; when the clock runs out, remaining fighters rank by health.
    // =====================================================================================

    /// <summary>Everything the battle needs to know about its generated arena.</summary>
    public class BattleArena
    {
        public Transform Root;
        public Vector3 Center;
        public float Radius;
        public float WallHeight;
        public List<Pose> Spawns = new List<Pose>();
        public TrackDefinition Def;
    }

    /// <summary>Builds the circular fight arena for the level's vehicle type.</summary>
    public static class ArenaBuilder
    {
        public static BattleArena Generate(TrackDefinition def, Transform parent)
        {
            var arena = new BattleArena { Def = def, Center = Vector3.zero, Radius = 62f };
            bool sky = def.Vehicle == VehicleType.Plane;
            bool water = def.Vehicle.IsWater();
            arena.WallHeight = sky ? 30f : 3f;

            var root = Build.Empty("Arena_" + def.Name.Replace(" ", ""), parent);
            arena.Root = root.transform;

            // Floor: a big slab — water, cloud or ground depending on the vehicle.
            Material floorMat;
            if (sky) floorMat = MatFactory.Solid(new Color(0.93f, 0.95f, 1f), 0.06f);
            else if (water) floorMat = MatFactory.Solid(def.Road, 0.65f);
            else floorMat = MatFactory.Solid(def.Ground, 0.12f);

            float span = arena.Radius * 2.4f;
            var floor = Build.Part("Floor", PrimitiveType.Cube, arena.Root,
                new Vector3(0f, -0.5f, 0f), new Vector3(span, 1f, span), floorMat, Vector3.zero, true);
            floor.isStatic = true;

            // A ring accent so the fight zone reads clearly.
            Build.Part("RingMark", PrimitiveType.Cylinder, arena.Root,
                new Vector3(0f, 0.02f, 0f), new Vector3(arena.Radius * 2f, 0.02f, arena.Radius * 2f),
                MatFactory.Solid(Palette.Darker(water ? def.Road : def.Ground, 0.18f), 0.3f));

            // Circular wall — solid boards for ground/water, a tall translucent cage for the sky.
            const int segments = 36;
            Material wallMat = sky
                ? MatFactory.Glass(new Color(0.75f, 0.88f, 1f), 0.22f)
                : MatFactory.Solid(def.Wall, 0.25f);
            float segLen = 2f * Mathf.PI * arena.Radius / segments + 0.5f;
            for (int s = 0; s < segments; s++)
            {
                float a = s / (float)segments * Mathf.PI * 2f;
                Vector3 pos = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * arena.Radius;
                var seg = Build.Part("Wall" + s, PrimitiveType.Cube, arena.Root,
                    pos + Vector3.up * (arena.WallHeight * 0.5f),
                    new Vector3(segLen, arena.WallHeight, 0.8f), wallMat,
                    new Vector3(0f, -a * Mathf.Rad2Deg + 90f, 0f), true);
                seg.isStatic = true;
            }

            // Sky cage gets a lid so nobody climbs out of the fight.
            if (sky)
            {
                var lid = Build.Part("Lid", PrimitiveType.Cube, arena.Root,
                    new Vector3(0f, arena.WallHeight + 0.5f, 0f), new Vector3(span, 1f, span),
                    MatFactory.Glass(new Color(0.8f, 0.9f, 1f), 0.10f), Vector3.zero, true);
                lid.isStatic = true;
            }

            // Ambience matches the level's palette.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.Lighter(def.Sky, 0.25f);
            RenderSettings.ambientEquatorColor = def.Sky;
            RenderSettings.ambientGroundColor = Palette.Darker(water ? def.Road : def.Ground, 0.4f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = def.Sky;
            RenderSettings.fogStartDistance = 150f;
            RenderSettings.fogEndDistance = 450f;

            // Five spawn slots on a ring, all facing the centre.
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * Mathf.PI * 2f;
                Vector3 pos = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (arena.Radius - 9f);
                pos.y = sky ? 5f : 0.5f;
                Vector3 look = -new Vector3(pos.x, 0f, pos.z).normalized;
                arena.Spawns.Add(new Pose(pos, Quaternion.LookRotation(look, Vector3.up)));
            }

            return arena;
        }
    }

    // =====================================================================================
    /// <summary>Hit points for a battle vehicle, with a floating world-space health bar.</summary>
    public class VehicleHealth : MonoBehaviour
    {
        public float MaxHP = 100f;
        public float HP = 100f;
        public bool Dead { get; private set; }
        public Action<VehicleHealth, CarController> OnDeath;   // victim, killer (may be null)

        CarController _car;
        Transform _barRoot;
        Transform _barFill;
        readonly Dictionary<object, float> _sourceCooldowns = new Dictionary<object, float>();

        public void Init(CarController car)
        {
            _car = car;
            HP = MaxHP;

            _barRoot = Build.Empty("HealthBar", transform, new Vector3(0f, 3.4f, 0f)).transform;
            Build.Part("Back", PrimitiveType.Cube, _barRoot, Vector3.zero,
                new Vector3(2.0f, 0.26f, 0.02f), MatFactory.Flat(new Color(0.08f, 0.08f, 0.1f, 0.9f)));
            _barFill = Build.Part("Fill", PrimitiveType.Cube, _barRoot, new Vector3(0f, 0f, -0.02f),
                new Vector3(1.9f, 0.18f, 0.02f), MatFactory.Flat(new Color(0.3f, 0.9f, 0.35f))).transform;
        }

        void LateUpdate()
        {
            if (_barRoot == null) return;
            var cam = Camera.main;
            if (cam != null) _barRoot.rotation = Quaternion.LookRotation(_barRoot.position - cam.transform.position);

            float t = Mathf.Clamp01(HP / MaxHP);
            _barFill.localScale = new Vector3(1.9f * t, 0.18f, 0.02f);
            _barFill.localPosition = new Vector3(-0.95f * (1f - t), 0f, -0.02f);
            var mr = _barFill.GetComponent<MeshRenderer>();
            if (mr != null) mr.sharedMaterial = MatFactory.Flat(Color.Lerp(
                new Color(0.95f, 0.25f, 0.2f), new Color(0.3f, 0.9f, 0.35f), t));
        }

        /// <summary>Applies damage with a per-source cooldown so one sword pass is one hit.</summary>
        public void TakeDamage(float amount, CarController attacker, object source = null, float sourceCooldown = 0f)
        {
            if (Dead || _car == null) return;
            if (_car.IsGhost || _car.IsInManoeuvre) return;   // untouchable while phased or dodging
            if (_car.ConsumeShield())
            {
                AudioManager.Play(SfxId.Shield, transform.position, 0.7f);
                return;
            }

            if (source != null && sourceCooldown > 0f)
            {
                float ready;
                if (_sourceCooldowns.TryGetValue(source, out ready) && Time.time < ready) return;
                _sourceCooldowns[source] = Time.time + sourceCooldown;
            }

            HP -= amount;
            FX.Burst(transform.position + Vector3.up * 1.2f, new Color(1f, 0.6f, 0.25f), 14, 5f, 0.4f, 0.4f);
            AudioManager.Play(SfxId.Bump, transform.position, 0.8f);

            if (HP <= 0f)
            {
                HP = 0f;
                Explode(attacker);
            }
        }

        void Explode(CarController killer)
        {
            Dead = true;
            FX.Burst(transform.position + Vector3.up, new Color(1f, 0.55f, 0.2f), 60, 12f, 1.1f, 0.8f);
            AudioManager.Play(SfxId.Explosion, transform.position);

            // Pop into chunks, then hide the wreck.
            for (int i = 0; i < 6; i++)
            {
                var chunk = Build.Part("Chunk", PrimitiveType.Cube, null,
                    transform.position + UnityEngine.Random.insideUnitSphere * 0.8f + Vector3.up,
                    Vector3.one * UnityEngine.Random.Range(0.3f, 0.6f),
                    MatFactory.Solid(_car.BodyColor, 0.4f),
                    UnityEngine.Random.insideUnitSphere * 90f, true);
                var crb = chunk.AddComponent<Rigidbody>();
                crb.AddForce(UnityEngine.Random.insideUnitSphere * 6f + Vector3.up * 6f, ForceMode.VelocityChange);
                UnityEngine.Object.Destroy(chunk, 3.5f);
            }

            _car.ControlsEnabled = false;
            _car.Input.Clear();
            _car.Body.isKinematic = true;
            foreach (var col in GetComponentsInChildren<Collider>()) col.enabled = false;
            foreach (var r in GetComponentsInChildren<MeshRenderer>()) r.enabled = false;
            if (_barRoot != null) _barRoot.gameObject.SetActive(false);

            if (OnDeath != null) OnDeath(this, killer);
        }
    }

    // =====================================================================================
    /// <summary>Straight-flying projectile used by bullets and arrows.</summary>
    public class DartProjectile : MonoBehaviour
    {
        public CarController Owner;
        public float Speed = 45f;
        public float Damage = 8f;
        public float Life = 2f;
        public float KnockForce = 2f;
        public bool IsArrow;

        System.Collections.IEnumerator SettleArrow()
        {
            var rest = transform.localRotation;
            for (float t=0; t<.46f; t+=Time.deltaTime)
            {
                transform.localRotation = rest * Quaternion.Euler(8f * Mathf.Sin(65*t) * Mathf.Exp(-9*t),0,0);
                yield return null;
            }
        }

        float _age;

        void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            if (_age > Life) { Destroy(gameObject); return; }
            transform.position += transform.forward * (Speed * dt);
        }

        void OnTriggerEnter(Collider other)
        {
            if (!enabled) return;
            var rb = other.attachedRigidbody;
            if (rb != null)
            {
                var car = rb.GetComponent<CarController>();
                if (car != null)
                {
                    if (car == Owner) return;
                    if (car.IsGhost || car.IsInManoeuvre) return;
                    var hp = rb.GetComponent<VehicleHealth>();
                    if (car.ConsumeShield()) ImpactFX.Deflect(car,transform.forward);
                    else
                    {
                        if (hp != null) hp.TakeDamage(Damage, Owner);
                        car.WeaponHit(IsArrow ? PowerUpType.Arrow : PowerUpType.Bullets, car.transform.position - transform.position);
                        car.ApplyKnock(transform.forward + Vector3.up * 0.15f, KnockForce);
                        ImpactFX.Sparks(transform.position, -transform.forward);
                        if (IsArrow)
                        {
                            // Keep the spent shaft at the actual impact for a brief vibration.
                            enabled = false;
                            GetComponent<Collider>().enabled = false;
                            var tracer = GetComponentInChildren<LineRenderer>();
                            if (tracer) tracer.enabled = false;
                            transform.SetParent(car.transform, true);
                            Destroy(gameObject, .48f);
                            StartCoroutine(SettleArrow());
                            return;
                        }
                    }
                    FX.Burst(transform.position, new Color(1f, 0.8f, 0.3f), 10, 4f, 0.3f, 0.3f);
                    Destroy(gameObject);
                    return;
                }
            }
            if (other.isTrigger) return;
            Destroy(gameObject);
        }
    }

    /// <summary>Fires a six-round burst of bullets from the vehicle's nose.</summary>
    public class BulletVolley : MonoBehaviour
    {
        CarController _car;
        int _remaining = 6;
        float _timer;

        public void Init(CarController car)
        {
            _car = car;
        }

        void Update()
        {
            if (_car == null) { Destroy(this); return; }
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = 0.18f;

            var go = new GameObject("Bullet");
            go.transform.position = _car.transform.position + _car.transform.forward * 2.6f + Vector3.up * 1.1f;
            go.transform.rotation = _car.transform.rotation;
            Model(go.transform);
            var col = go.AddComponent<SphereCollider>();
            col.radius = 0.35f;
            col.isTrigger = true;
            var dart = go.AddComponent<DartProjectile>();
            dart.Owner = _car;
            ImpactFX.Tracer(go.transform,new Color(1,.65f,.14f),.165f,3.4f);
            PowerUpVFX.BananaPop(go.transform.position);
            dart.Speed = 46f;
            dart.Damage = 8f;
            AudioManager.Play(SfxId.Click, _car.transform.position, 0.8f, 1.4f);

            if (--_remaining <= 0) Destroy(this);
        }

        internal static void Model(Transform root)
        {
            Build.Part("Slug", PrimitiveType.Sphere, root, Vector3.zero,
                new Vector3(0.3f, 0.3f, 0.45f), MatFactory.Glow(new Color(1f, 0.85f, 0.3f), 2f));
        }
    }

    /// <summary>Weapon helpers used by PowerUpUser for the battle powers.</summary>
    public static class BattleWeapons
    {
        internal static void ArrowModel(Transform root)
        {
            Build.Part("Shaft", PrimitiveType.Cylinder, root, Vector3.zero,
                new Vector3(0.12f, 0.9f, 0.12f), MatFactory.Solid(new Color(0.75f, 0.55f, 0.3f), 0.3f),
                new Vector3(90f, 0f, 0f));
            Build.Part("Head", PrimitiveType.Sphere, root, new Vector3(0f, 0f, 0.95f),
                new Vector3(0.28f, 0.28f, 0.5f), MatFactory.Solid(Palette.Chrome, 0.8f, 0.6f));
            Build.Part("Fletch", PrimitiveType.Cube, root, new Vector3(0f, 0f, -0.85f),
                new Vector3(0.4f, 0.06f, 0.35f), MatFactory.Solid(new Color(0.4f, 0.85f, 0.9f), 0.3f));
        }

        public static void FireArrow(CarController owner)
        {
            var go = new GameObject("Arrow");
            go.transform.position = owner.transform.position + owner.transform.forward * 2.8f + Vector3.up * 1.1f;
            go.transform.rotation = owner.transform.rotation;

            ArrowModel(go.transform);

            var col = go.AddComponent<SphereCollider>();
            col.radius = 0.4f;
            col.isTrigger = true;
            var dart = go.AddComponent<DartProjectile>();
            dart.Owner = owner;
            ImpactFX.Tracer(go.transform,new Color(.08f,.94f,.85f),.22f,4.3f);
            dart.Speed = 60f;
            dart.Damage = 25f;
            dart.KnockForce = 5f;
            dart.IsArrow = true;
            dart.Life = 2.5f;
            AudioManager.Play(SfxId.Drop, owner.transform.position, 0.9f, 1.6f);
        }

        public static void AttachSwordGuard(CarController owner)
        {
            var existing = owner.GetComponent<SwordGuard>();
            if (existing != null) { existing.Extend(); return; }
            owner.gameObject.AddComponent<SwordGuard>();
        }
    }

    /// <summary>
    /// Three blades orbit the vehicle: they carve nearby enemies and destroy incoming
    /// projectiles — the battle mode's defensive pick.
    /// </summary>
    public class SwordGuard : MonoBehaviour
    {
        public float Duration = 6f;
        CarController _car;
        Transform _pivot;
        float _life;

        void Start()
        {
            _car = GetComponent<CarController>();
            _life = Duration;
            _pivot = Build.Empty("SwordPivot", transform, new Vector3(0f, 1.2f, 0f)).transform;

            for (int i = 0; i < 3; i++)
            {
                float a = i / 3f * Mathf.PI * 2f;
                var arm = Build.Empty("Arm" + i, _pivot, Vector3.zero).transform;
                arm.localRotation = Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f);
                GameObject blade = Model(arm);
                var col = blade.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.size = new Vector3(1.4f, 1.6f, 1.15f);
                var b = blade.AddComponent<SwordBlade>();
                b.Owner = _car;
            }
            AudioManager.Play(SfxId.Shield, transform.position, 0.9f, 0.8f);
        }

        internal static GameObject Model(Transform arm)
        {
            var blade = Build.Part("Blade", PrimitiveType.Cube, arm,
                new Vector3(0f, 0f, 3.1f), new Vector3(0.18f, 0.5f, 1.6f),
                PowerHardware.Steel);
            Build.Part("Edge",PrimitiveType.Cube,arm,new Vector3(.105f,0,3.1f),
                new Vector3(.055f,.22f,1.62f),PowerHardware.Energy);
            Build.Part("Hilt",PrimitiveType.Cube,arm,new Vector3(0,0,2.32f),
                new Vector3(.57f,.62f,.26f),PowerHardware.Copper);
            Build.Part("Spine",PrimitiveType.Cube,arm,new Vector3(-.105f,0,3.04f),
                new Vector3(.085f,.43f,1.48f),PowerHardware.Graphite);
            return blade;
        }

        public void Extend() { _life = Duration; }

        void Update()
        {
            _life -= Time.deltaTime;
            if (_pivot != null) _pivot.Rotate(0f, 320f * Time.deltaTime, 0f, Space.Self);
            if (_life <= 0f)
            {
                if (_pivot != null) Destroy(_pivot.gameObject);
                Destroy(this);
            }
        }
    }

    public class SwordBlade : MonoBehaviour
    {
        public CarController Owner;

        void OnTriggerEnter(Collider other)
        {
            // Slice incoming projectiles out of the air.
            var dart = other.GetComponentInParent<DartProjectile>();
            if (dart != null && dart.Owner != Owner)
            {
                FX.Burst(other.transform.position, Palette.Chrome, 12, 5f, 0.3f, 0.3f);
                Destroy(dart.gameObject);
                return;
            }
            var rocket = other.GetComponentInParent<RocketProjectile>();
            if (rocket != null && rocket.Owner != Owner)
            {
                FX.Burst(other.transform.position, Palette.Chrome, 12, 5f, 0.3f, 0.3f);
                Destroy(rocket.gameObject);
                return;
            }

            var rb = other.attachedRigidbody;
            if (rb == null) return;
            var car = rb.GetComponent<CarController>();
            if (car == null || car == Owner) return;
            if (car.IsGhost || car.IsInManoeuvre) return;
            var hp = rb.GetComponent<VehicleHealth>();
            if (car.ConsumeShield()) { ImpactFX.Deflect(car, car.transform.position - transform.position); return; }
            if (hp != null) hp.TakeDamage(12f, Owner, this, 1.0f);
            ImpactFX.Sparks(transform.position, -transform.right);
            car.WeaponHit(PowerUpType.SwordGuard, car.transform.position - transform.position);
            car.ApplyKnock((car.transform.position - Owner.transform.position).normalized, 6f);
        }
    }

    // =====================================================================================
    /// <summary>Runs an arena battle: countdown, weapon drops, eliminations, results.</summary>
    public class BattleManager : MonoBehaviour
    {
        public static BattleManager Instance { get; private set; }

        public readonly List<RacerProgress> Fighters = new List<RacerProgress>();
        public bool Fighting { get; private set; }
        public float TimeLeft { get; private set; }
        public BattleArena Arena { get; private set; }

        public event Action<int> OnCountdownTick;
        public event Action OnBattleEnded;

        const float Duration = 150f;
        readonly List<RacerProgress> _eliminated = new List<RacerProgress>();

        /// <summary>Weapon boxes scattered around the arena — fighters scramble for them.</summary>
        public readonly List<PowerUpBox> Boxes = new List<PowerUpBox>();

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        public void Setup(BattleArena arena, List<RacerProgress> fighters)
        {
            Arena = arena;
            Fighters.Clear();
            Fighters.AddRange(fighters);
            _eliminated.Clear();
            Fighting = false;
            TimeLeft = Duration;

            foreach (var f in Fighters)
            {
                var hp = f.gameObject.AddComponent<VehicleHealth>();
                hp.Init(f.Car);
                hp.OnDeath = HandleDeath;
                f.Car.ControlsEnabled = false;
            }

            SpawnBoxes();
        }

        void SpawnBoxes()
        {
            Boxes.Clear();
            bool sky = Arena.Def.Vehicle == VehicleType.Plane;

            // One in the middle, four on an inner ring, four on an outer ring. Sky arenas stack
            // them at different altitudes so climbing and diving is part of the scramble.
            for (int i = 0; i < 9; i++)
            {
                Vector3 pos;
                if (i == 0)
                {
                    pos = Arena.Center;
                }
                else
                {
                    float ring = i <= 4 ? Arena.Radius * 0.38f : Arena.Radius * 0.72f;
                    float a = ((i - 1) % 4) / 4f * Mathf.PI * 2f + (i <= 4 ? 0f : Mathf.PI * 0.25f);
                    pos = Arena.Center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * ring;
                }

                pos.y = sky ? 5f + (i % 3) * 5.5f : 1.5f;

                var box = PowerUpManager.CreateBox(pos, Arena.Root);
                box.RespawnDelay = 4f;
                Boxes.Add(box);
            }
        }

        public void Begin() { StartCoroutine(CountdownRoutine()); }

        IEnumerator CountdownRoutine()
        {
            for (int i = 3; i >= 1; i--)
            {
                if (OnCountdownTick != null) OnCountdownTick(i);
                yield return new WaitForSeconds(1f);
            }
            if (OnCountdownTick != null) OnCountdownTick(0);
            foreach (var f in Fighters)
                if (!GetHealth(f).Dead) f.Car.ControlsEnabled = true;
            Fighting = true;
        }

        VehicleHealth GetHealth(RacerProgress f) { return f.GetComponent<VehicleHealth>(); }

        void Update()
        {
            if (!Fighting) return;

            TimeLeft -= Time.deltaTime;

            // Keep everyone inside the ring.
            foreach (var f in Fighters)
            {
                if (GetHealth(f).Dead) continue;
                Vector3 flat = f.transform.position - Arena.Center;
                flat.y = 0f;
                if (flat.magnitude > Arena.Radius - 2f)
                    f.Car.Body.AddForce(-flat.normalized * 10f, ForceMode.Acceleration);
            }

            if (TimeLeft <= 0f) EndBattle();
        }

        void HandleDeath(VehicleHealth victim, CarController killer)
        {
            var progress = victim.GetComponent<RacerProgress>();
            if (progress != null && !_eliminated.Contains(progress))
            {
                _eliminated.Add(progress);
                progress.FinishTime = Duration - TimeLeft;
            }

            int alive = 0;
            RacerProgress last = null;
            foreach (var f in Fighters)
                if (!GetHealth(f).Dead) { alive++; last = f; }

            if (alive <= 1)
            {
                if (last != null && !_eliminated.Contains(last))
                {
                    _eliminated.Add(last);
                    last.FinishTime = Duration - TimeLeft;
                }
                EndBattle();
            }
        }

        void EndBattle()
        {
            if (!Fighting) return;
            Fighting = false;

            // Anyone still alive ranks above the fallen, ordered by remaining health.
            var survivors = new List<RacerProgress>();
            foreach (var f in Fighters)
                if (!_eliminated.Contains(f)) survivors.Add(f);
            survivors.Sort((a, b) => GetHealth(b).HP.CompareTo(GetHealth(a).HP));

            var finalOrder = new List<RacerProgress>();
            finalOrder.AddRange(survivors);
            for (int i = _eliminated.Count - 1; i >= 0; i--) finalOrder.Add(_eliminated[i]);

            for (int i = 0; i < finalOrder.Count; i++)
            {
                finalOrder[i].Position = i + 1;
                if (finalOrder[i].FinishTime <= 0f) finalOrder[i].FinishTime = Duration;
                finalOrder[i].Finished = true;
                finalOrder[i].Car.ControlsEnabled = false;
            }

            FinalOrder = finalOrder;
            if (OnBattleEnded != null) OnBattleEnded();
        }

        public List<RacerProgress> FinalOrder { get; private set; }
    }
}
