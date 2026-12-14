using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Drives an AI competitor. It follows the waypoint racing line, brakes for corners, dodges
    /// obstacles, occasionally goes for the player, uses its power-ups — and makes small mistakes
    /// on purpose so it feels like a rival rather than a robot.
    /// </summary>
    [RequireComponent(typeof(CarController))]
    public class AICarController : MonoBehaviour
    {
        public WaypointTrack Track;
        public AIPersonality Personality = AIPersonality.Beginner;

        [Header("Driving")]
        public float SteerGain = 2.1f;
        public float LookAheadBase = 4f;
        public float LookAheadSpeed = 0.42f;
        public float AvoidDistance = 9f;

        [Header("Personality (filled in by ApplyPersonality)")]
        public float SpeedScale = 1f;
        public float Aggression = 0.3f;
        public float MistakeChance = 0.1f;
        public float DriftSkill = 0.5f;
        public float PowerEagerness = 0.5f;

        CarController _car;
        PowerUpUser _power;
        RacerProgress _progress;
        Transform _playerTransform;

        int _waypoint;
        float _lateralBias;
        float _biasTimer;
        float _mistakeTimer;
        float _mistakeSteer;
        float _stuckTimer;
        float _reverseTimer;
        float _powerTimer;
        float _rubberBand = 1f;
        float _rubberTimer;

        float _altSeed;
        bool _initialized;
        float _elapsedTime;

        float Clock { get { return Application.isPlaying ? Time.time : _elapsedTime; } }

        void Awake()
        {
            Init();
        }

        /// <summary>Caches component references and random phase. Safe to call in edit mode.</summary>
        public void Init()
        {
            if (_initialized) return;
            _initialized = true;
            _car = GetComponent<CarController>();
            _power = GetComponent<PowerUpUser>();
            _progress = GetComponent<RacerProgress>();
            _altSeed = Random.value * 6f;
        }

        /// <summary>Seeds Unity's RNG and refreshes the AI's random phase for deterministic audits.</summary>
        public void Init(int seed)
        {
            Random.InitState(seed);
            _initialized = false;
            Init();
        }

        public void ApplyPersonality(AIPersonality personality)
        {
            if (!_initialized) Init();
            Personality = personality;
            if (_progress != null) _progress.Personality = personality;

            switch (personality)
            {
                case AIPersonality.Speedy:
                    SpeedScale = 1.06f; Aggression = 0.30f; MistakeChance = 0.06f;
                    DriftSkill = 0.85f; PowerEagerness = 0.8f; LookAheadBase = 5f;
                    break;
                case AIPersonality.Aggressive:
                    SpeedScale = 1.01f; Aggression = 1.00f; MistakeChance = 0.14f;
                    DriftSkill = 0.6f; PowerEagerness = 0.95f; LookAheadBase = 4f;
                    break;
                case AIPersonality.Defensive:
                    SpeedScale = 0.97f; Aggression = 0.12f; MistakeChance = 0.08f;
                    DriftSkill = 0.5f; PowerEagerness = 0.35f; LookAheadBase = 4.5f;
                    break;
                default: // Beginner
                    SpeedScale = 0.88f; Aggression = 0.10f; MistakeChance = 0.30f;
                    DriftSkill = 0.25f; PowerEagerness = 0.25f; LookAheadBase = 3.5f;
                    break;
            }
        }

        public void Bind(WaypointTrack track, Transform player)
        {
            Track = track;
            _playerTransform = player;
            if (track != null) _waypoint = track.NearestIndex(transform.position);
        }

        public bool BattleMode;
        RacerProgress _battleTarget;
        float _retargetTimer;

        void Update()
        {
            Tick(Time.deltaTime);
        }

        /// <summary>Advances AI decision-making by one step. Exposed for headless editor audits.</summary>
        public void Tick(float dt)
        {
            if (!_initialized) Init();
            if (_car == null) return;
            if (!Application.isPlaying) _elapsedTime += dt;

            if (BattleMode)
            {
                BattleUpdate(dt);
                return;
            }

            if (Track == null || Track.Count == 0) return;
            if (!_car.ControlsEnabled)
            {
                _car.Input.Clear();
                return;
            }

            _waypoint = Track.NearestIndex(transform.position, _waypoint, 20);

            UpdateBias(dt);
            UpdateRubberBand(dt);
            UpdateMistakes(dt);

            int lookAhead = Mathf.RoundToInt(LookAheadBase + _car.SpeedKmh * LookAheadSpeed * 0.1f);
            lookAhead = Mathf.Clamp(lookAhead, 2, 18);
            int targetIndex = _waypoint + lookAhead;

            Vector3 target = Track.PointOffset(targetIndex, _lateralBias);
            target = ApplyChase(target);

            Vector3 local = transform.InverseTransformPoint(target);
            float steer = Mathf.Clamp(local.x / Mathf.Max(3f, Mathf.Abs(local.z)) * SteerGain, -1f, 1f);
            steer += _mistakeSteer;
            steer += Avoidance();
            steer = Mathf.Clamp(steer, -1f, 1f);

            float cornerFactor = Track.SpeedFactor(targetIndex);
            float desired = _car.TopSpeed * cornerFactor * SpeedScale * _rubberBand;
            float throttle = _car.ForwardSpeed < desired ? 1f : -0.55f;

            // Beginners lift off randomly; everyone eases off when very wide of the line.
            if (_mistakeTimer > 0f && Personality == AIPersonality.Beginner) throttle *= 0.35f;

            bool drift = Mathf.Abs(steer) > 0.62f && _car.SpeedKmh > 45f && Random.value < DriftSkill;

            HandleStuck(dt, ref throttle, ref steer);

            // Plane throttle means climb/dive — AI planes just drift gently around cruise height,
            // and never pull the air brake.
            if (_car.Vehicle == VehicleType.Plane)
            {
                throttle = Mathf.Sin(Clock * 0.5f + _altSeed) * 0.3f;
                drift = false;
            }

            _car.Input = new CarInput
            {
                Throttle = Mathf.Clamp(throttle, -1f, 1f),
                Steer = steer,
                Handbrake = drift,
                UsePower = false,
                Fire = WantsToShoot()
            };

            if (!drift && _car.DriftCharge > 0.5f) _car.ReleaseDriftBoost();

            UpdatePowerUse(dt);
        }

        /// <summary>Arena brain: hunt the nearest living enemy and use whatever weapon arrives.</summary>
        void BattleUpdate(float dt)
        {
            if (!_car.ControlsEnabled)
            {
                _car.Input.Clear();
                return;
            }

            _retargetTimer -= dt;
            if (_retargetTimer <= 0f || _battleTarget == null || IsDead(_battleTarget))
            {
                _retargetTimer = 1f;
                _battleTarget = NearestEnemy();
            }

            float steer = 0f;
            float throttle = 1f;

            // Unarmed fighters race for the nearest weapon box; armed ones hunt.
            Vector3? goal = null;
            if (_power != null && !_power.HasPower)
            {
                var box = NearestAvailableBox();
                if (box != null) goal = box.transform.position;
            }
            if (goal == null && _battleTarget != null) goal = _battleTarget.transform.position;

            if (goal.HasValue)
            {
                Vector3 local = transform.InverseTransformPoint(goal.Value);
                steer = Mathf.Clamp(local.x / Mathf.Max(3f, Mathf.Abs(local.z)) * SteerGain, -1f, 1f);
                if (local.z < 0f) steer = local.x >= 0f ? 1f : -1f;   // goal behind: swing round

                if (_car.Vehicle == VehicleType.Plane)
                    throttle = Mathf.Clamp((goal.Value.y - transform.position.y) * 0.6f, -1f, 1f);
                else if (_battleTarget != null && goal.Value == _battleTarget.transform.position
                         && local.magnitude < 7f)
                    throttle = 0.45f;   // don't ram past the target at full tilt
            }

            steer += Avoidance();
            steer = Mathf.Clamp(steer, -1f, 1f);
            if (_car.Vehicle != VehicleType.Plane) HandleStuck(dt, ref throttle, ref steer);

            _car.Input = new CarInput
            {
                Throttle = Mathf.Clamp(throttle, -1f, 1f),
                Steer = steer,
                Handbrake = false,
                UsePower = false,
                Fire = WantsToShoot()
            };

            UpdatePowerUse(dt);
        }

        /// <summary>Tank rivals hold the trigger whenever something is lined up in front.</summary>
        bool WantsToShoot()
        {
            if (_car.Vehicle != VehicleType.Tank) return false;
            var gun = GetComponent<TankGun>();
            if (gun == null || !gun.Ready) return false;
            return _power != null && _power.FindTargetAhead(gun.Range) != null;
        }

        PowerUpBox NearestAvailableBox()
        {
            if (BattleManager.Instance == null) return null;
            PowerUpBox best = null;
            float bestDist = float.MaxValue;
            var boxes = BattleManager.Instance.Boxes;
            for (int i = 0; i < boxes.Count; i++)
            {
                var box = boxes[i];
                if (box == null || !box.Available) continue;
                float d = (box.transform.position - transform.position).sqrMagnitude;
                if (d < bestDist) { bestDist = d; best = box; }
            }
            return best;
        }

        RacerProgress NearestEnemy()
        {
            RacerProgress best = null;
            float bestDist = float.MaxValue;
            var fighters = PowerUpUser.ActiveRacers();
            for (int i = 0; i < fighters.Count; i++)
            {
                var f = fighters[i];
                if (f == null || f.Car == _car || IsDead(f)) continue;
                float d = (f.transform.position - transform.position).sqrMagnitude;
                if (d < bestDist) { bestDist = d; best = f; }
            }
            return best;
        }

        static bool IsDead(RacerProgress f)
        {
            var health = f.GetComponent<VehicleHealth>();
            return health != null && health.Dead;
        }

        // -------------------------------------------------------------------------------
        void UpdateBias(float dt)
        {
            // Wander gently across the road so the pack does not drive in a single file.
            _biasTimer -= dt;
            if (_biasTimer <= 0f)
            {
                _biasTimer = Random.Range(2.5f, 6f);
                float range = Track.Width * 0.28f;
                _lateralBias = Random.Range(-range, range);
            }
        }

        void UpdateRubberBand(float dt)
        {
            _rubberTimer -= dt;
            if (_rubberTimer > 0f || _playerTransform == null || RaceManager.Instance == null) return;
            _rubberTimer = 1f;

            var player = RaceManager.Instance.PlayerProgress;
            if (player == null || _progress == null) { _rubberBand = 1f; return; }

            // Mild catch-up so the pack stays close without feeling scripted.
            float delta = player.SortKey - _progress.SortKey;
            if (delta > 220f) _rubberBand = 1.09f;
            else if (delta < -220f) _rubberBand = 0.94f;
            else _rubberBand = 1f;
        }

        void UpdateMistakes(float dt)
        {
            if (_mistakeTimer > 0f)
            {
                _mistakeTimer -= dt;
                _mistakeSteer = Mathf.Sin(Clock * 7f) * 0.25f * MistakeChance * 3f;
                if (_mistakeTimer <= 0f) _mistakeSteer = 0f;
                return;
            }

            if (Random.value < MistakeChance * dt * 0.6f)
                _mistakeTimer = Random.Range(0.4f, 1.1f);
        }

        Vector3 ApplyChase(Vector3 target)
        {
            if (_playerTransform == null || Aggression < 0.4f) return target;

            Vector3 toPlayer = _playerTransform.position - transform.position;
            float dist = toPlayer.magnitude;
            if (dist > 22f) return target;

            // Only nudge toward the player when they are roughly ahead — no reversing to ram.
            float ahead = Vector3.Dot(toPlayer.normalized, transform.forward);
            if (ahead < 0.25f) return target;

            float weight = Mathf.Clamp01((22f - dist) / 22f) * Aggression * 0.55f;
            return Vector3.Lerp(target, _playerTransform.position, weight);
        }

        float Avoidance()
        {
            float dist = AvoidDistance + _car.SpeedKmh * 0.06f;
            Vector3 origin = transform.position + Vector3.up * 0.8f + transform.forward * 2.2f;
            float steer = 0f;

            steer += Probe(origin, transform.forward - transform.right * 0.35f, dist) * 0.75f;
            steer -= Probe(origin, transform.forward + transform.right * 0.35f, dist) * 0.75f;
            float centre = Probe(origin, transform.forward, dist * 0.8f);
            if (centre > 0f) steer += (Random.value > 0.5f ? 1f : -1f) * centre * 0.55f;

            return Mathf.Clamp(steer, -0.8f, 0.8f);
        }

        /// <summary>Returns 0..1 for how urgently something in that direction should be avoided.</summary>
        float Probe(Vector3 origin, Vector3 dir, float distance)
        {
            RaycastHit hit;
            if (!Physics.Raycast(origin, dir.normalized, out hit, distance, ~0, QueryTriggerInteraction.Ignore))
                return 0f;
            if (hit.rigidbody != null && hit.rigidbody == _car.Body) return 0f;
            // Ignore the road itself — only near-vertical surfaces count as things to dodge.
            if (Vector3.Dot(hit.normal, Vector3.up) > 0.6f) return 0f;
            return 1f - Mathf.Clamp01(hit.distance / distance);
        }

        void HandleStuck(float dt, ref float throttle, ref float steer)
        {
            if (_reverseTimer > 0f)
            {
                _reverseTimer -= dt;
                throttle = -1f;
                steer = _escapeSteer;
                return;
            }

            if (_car.SpeedKmh < 5f) _stuckTimer += dt;
            else { _stuckTimer = 0f; _stuckAttempts = 0; }

            if (_stuckTimer > 1.4f)
            {
                _stuckTimer = 0f;
                _stuckAttempts++;

                // Back up and peel away from whichever side is more open.
                _escapeSteer = Probe(transform.position + Vector3.up * 0.8f, transform.right, 6f) >
                               Probe(transform.position + Vector3.up * 0.8f, -transform.right, 6f) ? 1f : -1f;
                _reverseTimer = 1.2f;

                // Three failed attempts in a row means something is really wedged: pop back
                // to the last checkpoint rather than sit there for the rest of the race.
                if (_stuckAttempts >= 3)
                {
                    _stuckAttempts = 0;
                    _reverseTimer = 0f;
                    _car.RespawnAtLastSafePoint();
                }
            }
        }

        int _stuckAttempts;
        float _escapeSteer = 1f;

        void UpdatePowerUse(float dt)
        {
            if (_power == null || !_power.HasPower) return;
            _powerTimer -= dt;
            if (_powerTimer > 0f) return;
            _powerTimer = Mathf.Lerp(2.5f, 0.4f, PowerEagerness);

            if (_power.ShouldAIUseNow(this)) _power.TryUse();
        }

        public Transform PlayerTransform { get { return _playerTransform; } }
        public CarController Car { get { return _car; } }
        public int CurrentWaypoint { get { return _waypoint; } }
    }
}
