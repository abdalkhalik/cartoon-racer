using System;
using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// The power-up slots bolted to every car. Holds a current and a next item, promotes next to
    /// current when fired, and tells the AI whether now is a sensible moment to press the button.
    /// </summary>
    [RequireComponent(typeof(CarController))]
    public partial class PowerUpUser : MonoBehaviour
    {
        public PowerUpType Held = PowerUpType.None;
        public int Rounds;      // shots left on the current power (arena dumb-fire weapons get 5)
        public int Coins;

        public event Action<PowerUpType> OnPowerChanged;
        public event Action<PowerUpType, PowerUpType> OnChanged;
        public event Action<PowerUpType> OnPowerUsed;
        public event Action<int> OnCoinsChanged;

        public PowerUpType Current { get { return Held; } }
        public PowerUpType Next { get { return _next; } }
        public int NextRounds { get { return _nextRounds; } }
        public bool HasPower { get { return Held != PowerUpType.None; } }
        public bool HasNext { get { return _next != PowerUpType.None; } }
        public bool IsFull { get { return Held != PowerUpType.None && _next != PowerUpType.None; } }

        PowerUpType _next = PowerUpType.None;
        int _nextRounds;

        internal void InheritRelay(PowerUpUser previous)
        {
            Held = PowerUpTable.Suited(previous.Held, _car.Vehicle); // no oil in the hands of a boat
            Rounds = previous.Rounds;
            _next = PowerUpTable.Suited(previous.Next, _car.Vehicle);
            _nextRounds = previous.NextRounds;
            AddCoins(previous.Coins); // with the speed they are worth
            _safeUntil = previous._safeUntil;
            CarController before = previous._car;
            _car.ShieldTimer = before.ShieldTimer;
            _car.MagnetTimer = before.MagnetTimer;
            _car.BoostTimer = before.BoostTimer;

            RaceField.Handover(previous, this);
            foreach (RacerProgress r in ActiveRacers())
            {
                if (!r || !r.TryGetComponent<PowerUpUser>(out var user)) continue;
                user._giant?.Handover(previous, this);
                RaceAttack aimed = user._pending;
                if (aimed == null || user == previous) continue;
                aimed.Handover(previous, this);
                if (aimed.Owner == this) StartCoroutine(ImpactFX.Charge(_car, user, aimed));
            }
            RaceAttack coming = previous._pending;
            if (coming == null) return;
            // Somebody has them in the sights: the warning goes on for the new vehicle.
            coming.Handover(previous, this);
            _pending = coming;
            StartCoroutine(Resolve(coming));
            if (_pending == coming && coming.Owner) coming.Owner.StartCoroutine(ImpactFX.Charge(coming.Owner.Car, this, coming));
        }
        CarController _car;
        RacerProgress _progress;

        void Awake()
        {
            _car = GetComponent<CarController>();
            _progress = GetComponent<RacerProgress>();
        }

        /// <summary>
        /// Fills current if empty, else fills next if empty, else does nothing and returns false.
        /// </summary>
        public bool TryPickup(PowerUpType type)
        {
            if (type == PowerUpType.None) return false;
            if (Held == PowerUpType.None)
            {
                Held = type;
                Rounds = RoundsFor(type);
                if (OnPowerChanged != null) OnPowerChanged(Held);
                if (OnChanged != null) OnChanged(Held, _next);
                return true;
            }
            if (_next == PowerUpType.None)
            {
                _next = type;
                _nextRounds = RoundsFor(type);
                if (OnChanged != null) OnChanged(Held, _next);
                return true;
            }
            return false;
        }

        public void Grant(PowerUpType type)
        {
            if (type == PowerUpType.None) return;

            bool showcaseOverride = AutoShot.Active;
#if UNITY_STANDALONE || UNITY_EDITOR
            if (PromoShot.Active) showcaseOverride = true;
#endif
            if (showcaseOverride)
            {
                Held = type;
                Rounds = RoundsFor(type);
                if (OnPowerChanged != null) OnPowerChanged(Held);
                if (OnChanged != null) OnChanged(Held, _next);
                return;
            }

            TryPickup(type);
        }

        /// <summary>
        /// In the arena, weapons you have to aim yourself come with 5 rounds; anything that
        /// homes, self-targets or is an area blast stays single-use. Races stay single-use too.
        /// </summary>
        static int RoundsFor(PowerUpType type)
        {
            bool fighting = BattleManager.Instance != null && BattleManager.Instance.Fighting;
            if (!fighting) return 1;
            switch (type)
            {
                case PowerUpType.Bullets:
                case PowerUpType.Arrow:
                case PowerUpType.Mine:
                case PowerUpType.Tornado:
                    return 5;
                default:
                    return 1;
            }
        }

        public void AddCoins(int amount)
        {
            // Capture the car's own base speed on the first coin, so the bonus stacks on top of
            // per-car tuning instead of resetting everyone to one hardcoded value.
            if (_baseTopSpeed <= 0f) _baseTopSpeed = _car.TopSpeed;

            Coins += amount;
            if (OnCoinsChanged != null) OnCoinsChanged(Coins);
            // Coins are worth a sliver of top speed, so collecting them actually matters.
            _car.TopSpeed = Mathf.Min(_baseTopSpeed + 6f, _baseTopSpeed + Coins * 0.08f);
        }

        float _baseTopSpeed;

        /// <summary>The competitor list for the current mode — race or battle.</summary>
        public static List<RacerProgress> ActiveRacers()
        {
            if (BattleManager.Instance != null && BattleManager.Instance.Fighters.Count > 0)
                return BattleManager.Instance.Fighters;
            if (RaceManager.Instance != null) return RaceManager.Instance.Competitors;
            return _empty;
        }
        static readonly List<RacerProgress> _empty = new List<RacerProgress>();

        public bool TryUse(bool throwForward = false)
        {
            if (!HasPower || _car == null) return false;

            bool racing = RaceManager.Instance != null && RaceManager.Instance.State == RaceState.Racing;
            bool fighting = BattleManager.Instance != null && BattleManager.Instance.Fighting;
            if (!racing && !fighting) return false;

            if (racing && Held >= PowerUpType.EMP && !CanFireGadget(Held))
            {
                if (_car.IsPlayer) GameDirector.Instance.GetComponent<UIManager>()?.Toast(
                    Held == PowerUpType.Theft ? "Need a rival carrying an item" : "No rival in range",ControlArt.Amber);
                return false;
            }
            PowerUpType type = Held;
            SpendRound();
            if (!racing || !UseRacePower(type, throwForward)) Activate(type);

            if (OnPowerUsed != null) OnPowerUsed(type);
            if (OnPowerChanged != null) OnPowerChanged(Held);
            if (OnChanged != null) OnChanged(Held, _next);
            return true;
        }

        void SpendRound()
        {
            if (--Rounds > 0) return;
            Held = _next;
            Rounds = _nextRounds;
            _next = PowerUpType.None;
            _nextRounds = 0;
        }

        void Activate(PowerUpType type)
        {
            switch (type)
            {
                case PowerUpType.Turbo:
                    _car.AddBoost(2.4f);
                    PowerUpEffects.SpawnBoostFlames(_car);
                    AudioManager.Play(SfxId.Boost, transform.position);
                    break;

                case PowerUpType.Shield:
                    _car.ShieldTimer = 7f;
                    AudioManager.Play(SfxId.Shield, transform.position);
                    break;

                case PowerUpType.Rocket:
                    PowerUpEffects.FireRocket(_car, FindTargetAhead());
                    AudioManager.Play(SfxId.Rocket, transform.position);
                    break;

                case PowerUpType.Banana:
                    PowerUpEffects.DropTrap(_car, PowerUpType.Banana);
                    AudioManager.Play(SfxId.Drop, transform.position);
                    break;

                case PowerUpType.Oil:
                    PowerUpEffects.DropTrap(_car, PowerUpType.Oil);
                    AudioManager.Play(SfxId.Drop, transform.position);
                    break;

                case PowerUpType.Shockwave:
                    PowerUpEffects.Shockwave(_car, 14f, 9f);
                    AudioManager.Play(SfxId.Shockwave, transform.position);
                    break;

                case PowerUpType.Freeze:
                    {
                        var victim = FindTargetAhead();
                        if (victim != null && !victim.IsInManoeuvre && !victim.ConsumeShield())
                            victim.FreezeOnImpact(victim.transform.position - transform.position);
                        PowerUpEffects.FreezeFlash(victim != null ? victim : _car);
                        AudioManager.Play(SfxId.Freeze, transform.position);
                    }
                    break;

                case PowerUpType.Magnet:
                    _car.MagnetTimer = 7f;
                    AudioManager.Play(SfxId.Magnet, transform.position);
                    break;

                case PowerUpType.Giant:
                    _car.GiantTimer = 7f;
                    AudioManager.Play(SfxId.Giant, transform.position);
                    break;

                case PowerUpType.Teleport:
                    PowerUpEffects.Teleport(_car, _progress);
                    AudioManager.Play(SfxId.Teleport, transform.position);
                    break;

                case PowerUpType.Mine:
                    PowerUpEffects.DropMine(_car);
                    AudioManager.Play(SfxId.Drop, transform.position);
                    break;

                case PowerUpType.Tornado:
                    PowerUpEffects.FireTornado(_car);
                    AudioManager.Play(SfxId.Shockwave, transform.position, 0.8f);
                    break;

                case PowerUpType.Ghost:
                    _car.ApplyGhost(4.5f);
                    if (LookSettings.Current == LookTier.Classic)
                        FX.Burst(transform.position + Vector3.up, new Color(0.8f, 0.9f, 1f), 30, 6f, 0.6f, 0.7f);
                    else
                        PowerUpVFX.GhostActivatePop(transform.position + Vector3.up);
                    AudioManager.Play(SfxId.Teleport, transform.position, 0.7f);
                    break;

                case PowerUpType.Bullets:
                    var volley = gameObject.AddComponent<BulletVolley>();
                    volley.Init(_car);
                    break;

                case PowerUpType.GuidedMissile:
                    PowerUpEffects.FireRocket(_car, FindTargetAhead(90f), 30f, 260f, 30f);
                    AudioManager.Play(SfxId.Rocket, transform.position);
                    break;

                case PowerUpType.Arrow:
                    BattleWeapons.FireArrow(_car);
                    break;

                case PowerUpType.SwordGuard:
                    BattleWeapons.AttachSwordGuard(_car);
                    break;
            }
        }

        /// <summary>Nearest opponent in front of us — the natural victim for rockets and freezes.</summary>
        public CarController FindTargetAhead(float maxDistance = 70f)
        {
            if (ActiveRacers().Count == 0) return null;

            if (OnRoad) return Ahead(0, maxDistance, true);
            CarController best = null;
            float bestScore = float.MaxValue;
            var racers = ActiveRacers();

            for (int i = 0; i < racers.Count; i++)
            {
                var other = racers[i];
                if (other == null || other.Car == null || other.Car == _car) continue;

                // Eliminated fighters stay in the list (their wreck is left where it died), so
                // without this every weapon in the game would happily target a corpse.
                var health = other.Car.GetComponent<VehicleHealth>();
                if (health != null && health.Dead) continue;

                Vector3 to = other.transform.position - transform.position;
                float dist = to.magnitude;
                if (dist > maxDistance || dist < 1f) continue;
                if (Vector3.Dot(to / dist, transform.forward) < 0.35f) continue;   // must be ahead

                if (dist < bestScore) { bestScore = dist; best = other.Car; }
            }
            return best;
        }

        /// <summary>Simple heuristics so AI power use looks intentional.</summary>
        public bool ShouldAIUseNow(AICarController ai)
        {
            if (Held >= PowerUpType.EMP) return OnRoad && CanFireGadget(Held);
            switch (Held)
            {
                case PowerUpType.Giant:
                    if (OnRoad) return AnyoneWithin(4.2f);
                    goto case PowerUpType.Turbo;
                case PowerUpType.Turbo:
                    // Save the speed powers for a straight.
                    return _car.SpeedFactor > 0.55f && Mathf.Abs(_car.Input.Steer) < 0.3f;

                case PowerUpType.Shield:
                    return _progress != null && _progress.Position > 1 && UnityEngine.Random.value < 0.5f;

                case PowerUpType.Rocket:
                case PowerUpType.Freeze:
                    return FindTargetAhead(OnRoad && Held == PowerUpType.Rocket ? 120 : 55) != null;

                case PowerUpType.Shockwave:
                    return AnyoneWithin(OnRoad ? 18 : 11);

                case PowerUpType.Banana:
                case PowerUpType.Oil:
                case PowerUpType.Mine:
                case PowerUpType.Whirlpool:
                case PowerUpType.Thundercloud:
                case PowerUpType.FoamWall:
                    if (OnRoad && Held == PowerUpType.FoamWall) return CanPlaceFoam();
                    if (OnRoad) return CloseBehind(Held == PowerUpType.Mine ? 100 : 65);
                    return AnyoneBehind(26f) ||
                           (BattleManager.Instance != null && BattleManager.Instance.Fighting && AnyoneWithin(16f));

                case PowerUpType.Tornado:
                    return FindTargetAhead(OnRoad ? 85 : 45) != null;

                case PowerUpType.Ghost:
                    // Escape button: pop it when rivals are breathing down our neck.
                    return AnyoneWithin(9f) && _progress != null && _progress.Position > 1;

                case PowerUpType.Magnet:
                    return true;

                case PowerUpType.Teleport:
                    return _progress != null && _progress.Position >= 3;

                case PowerUpType.Bullets:
                case PowerUpType.Arrow:
                case PowerUpType.GuidedMissile:
                    return FindTargetAhead(50f) != null;

                case PowerUpType.SwordGuard:
                    return AnyoneWithin(13f);
            }
            return false;
        }

        bool AnyoneWithin(float radius)
        {
            var racers = ActiveRacers();
            for (int i = 0; i < racers.Count; i++)
            {
                if (racers[i] == null || racers[i].Car == _car) continue;
                if (Vector3.Distance(racers[i].transform.position, transform.position) < radius) return true;
            }
            return false;
        }

        bool AnyoneBehind(float radius)
        {
            var racers = ActiveRacers();
            for (int i = 0; i < racers.Count; i++)
            {
                if (racers[i] == null || racers[i].Car == _car) continue;
                Vector3 to = racers[i].transform.position - transform.position;
                if (to.magnitude < radius && Vector3.Dot(to.normalized, transform.forward) < -0.3f) return true;
            }
            return false;
        }

        public static string DisplayName(PowerUpType type)
        {
            switch (type)
            {
                case PowerUpType.Turbo: return "Turbo";
                case PowerUpType.EMP: return "EMP";
                case PowerUpType.Grapple: return "Grapple";
                case PowerUpType.Pulse: return "Magnetic pulse";
                case PowerUpType.Smoke: return "Smoke";
                case PowerUpType.Gravity: return "Gravity well";
                case PowerUpType.Ignition: return "Oil ignition";
                case PowerUpType.WaterCannon: return "Water cannon";
                case PowerUpType.Theft: return "Power theft";
                case PowerUpType.Shield: return "Shield";
                case PowerUpType.Rocket: return "Rocket";
                case PowerUpType.Banana: return "Banana";
                case PowerUpType.Whirlpool: return "Whirlpool";
                case PowerUpType.Thundercloud: return "Storm";
                case PowerUpType.FoamWall: return "Foam wall";
                case PowerUpType.Oil: return "Oil slick";
                case PowerUpType.Shockwave: return "Shockwave";
                case PowerUpType.Freeze: return "Freeze";
                case PowerUpType.Magnet: return "Magnet";
                case PowerUpType.Giant: return "Giant";
                case PowerUpType.Teleport: return "Warp";
                case PowerUpType.Mine: return "Mine";
                case PowerUpType.Tornado: return "Tornado";
                case PowerUpType.Ghost: return "Ghost";
                case PowerUpType.Bullets: return "Bullets";
                case PowerUpType.GuidedMissile: return "Missile";
                case PowerUpType.Arrow: return "Arrow";
                case PowerUpType.SwordGuard: return "Swords";
                default: return "";
            }
        }

        public static Color DisplayColor(PowerUpType type)
        {
            switch (type)
            {
                case PowerUpType.Turbo: return Palette.Boost;
                case PowerUpType.EMP: return new Color(.27f,.61f,1);
                case PowerUpType.Grapple: return new Color(1,.56f,.21f);
                case PowerUpType.Pulse: return new Color(.12f,.9f,.76f);
                case PowerUpType.Smoke: return new Color(.54f,.61f,.73f);
                case PowerUpType.Gravity: return new Color(.67f,.32f,1);
                case PowerUpType.Ignition: return new Color(1,.27f,.04f);
                case PowerUpType.WaterCannon: return new Color(.04f,.83f,1);
                case PowerUpType.Theft: return new Color(1,.36f,.59f);
                case PowerUpType.Shield: return Palette.Shield;
                case PowerUpType.Rocket: return new Color(1f, 0.35f, 0.25f);
                case PowerUpType.Banana: return new Color(1f, 0.87f, 0.20f);
                case PowerUpType.Whirlpool: return Color.cyan;
                case PowerUpType.Thundercloud: return new Color(0.65f, 0.48f, 1f);
                case PowerUpType.FoamWall: return new Color(0.32f, 0.94f, 0.9f);
                case PowerUpType.Oil: return new Color(0.25f, 0.22f, 0.28f);
                case PowerUpType.Shockwave: return new Color(0.75f, 0.45f, 1f);
                case PowerUpType.Freeze: return new Color(0.6f, 0.95f, 1f);
                case PowerUpType.Magnet: return new Color(1f, 0.45f, 0.55f);
                case PowerUpType.Giant: return new Color(0.55f, 1f, 0.45f);
                case PowerUpType.Teleport: return new Color(0.45f, 0.8f, 1f);
                case PowerUpType.Mine: return new Color(0.95f, 0.42f, 0.18f);
                case PowerUpType.Tornado: return new Color(0.72f, 0.80f, 0.92f);
                case PowerUpType.Ghost: return new Color(0.80f, 0.90f, 1f);
                case PowerUpType.Bullets: return new Color(1f, 0.72f, 0.2f);
                case PowerUpType.GuidedMissile: return new Color(0.9f, 0.2f, 0.3f);
                case PowerUpType.Arrow: return new Color(0.35f, 0.85f, 0.8f);
                case PowerUpType.SwordGuard: return new Color(0.8f, 0.83f, 0.9f);
                default: return Color.white;
            }
        }
    }
}
