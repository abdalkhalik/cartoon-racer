using UnityEngine;

namespace CartoonRacer
{
    /// <summary>A rechargeable power cell. Its visible housing is independent of the pickup trigger.</summary>
    public class PowerUpBox : MonoBehaviour
    {
        public float RespawnDelay = 5f;
        public Transform Visual;
        public bool Available => _hiddenTimer <= 0f;
        float _hiddenTimer;
        float _phase;
        float _growT = 1f;
        static Camera _camera;
        Renderer _seen;

        void Awake()
        {
            _phase = Random.value * 10f;
        }

        void Update()
        {
            if (_hiddenTimer > 0f)
            {
                _hiddenTimer -= Time.deltaTime;
                if (_hiddenTimer > 0f) return;
                Visual.gameObject.SetActive(true);
                _growT = 0;
            }
            if (Visual == null) return;
            // Keep the charge indicator legible through a bend. Only the casing
            // turns. The trigger stays in its original orientation.
            if (!_camera || !_camera.isActiveAndEnabled) _camera = Camera.main;
            _phase += Time.deltaTime;
            if (!_seen) _seen = Visual.GetComponentInChildren<Renderer>();
            if (_growT >= 1f && _seen && !_seen.isVisible) return; // nobody looks at it
            if (_camera)
            {
                Vector3 away = transform.position - _camera.transform.position;
                away.y = 0;
                if (away.sqrMagnitude > .01f)
                    Visual.rotation = Quaternion.LookRotation(away) *
                        Quaternion.Euler(5f, -16f + 6f * Mathf.Sin(_phase * 1.1f), 0f);
            }
            Visual.localPosition = Vector3.up * (.074f * Mathf.Sin(_phase * 1.85f));
            if (_growT < 1)
            {
                _growT = Mathf.Min(1f, _growT + Time.deltaTime / .23f);
                Visual.localScale = Vector3.one * Mathf.SmoothStep(.05f,1f,_growT);
            }
        }

        void OnTriggerEnter(Collider other)
        {
            if (_hiddenTimer > 0f) return;
            var rb = other.attachedRigidbody;
            if (rb == null) return;
            var user = rb.GetComponent<PowerUpUser>();
            if (user == null) return;

            Color fxColor = Palette.Gold;
            if (!user.IsFull)
            {
                var progress = rb.GetComponent<RacerProgress>();
                PowerUpType rolled;

                // Arena battles roll from the combat arsenal; races keep the position-weighted table.
                if (BattleManager.Instance != null && BattleManager.Instance.Fighters.Count > 0)
                {
                    rolled = PowerUpTable.RollBattle();
                }
                else
                {
                    // The vehicle that drove through, not the one of the track: a relay has three on the same course.
                    var car = rb.GetComponent<CarController>();
                    VehicleType vehicle = car != null ? car.Vehicle : VehicleType.Car;
                    rolled = PowerUpTable.Roll(progress != null ? progress.Position : 1,
                                               RaceManager.Instance != null ? RaceManager.Instance.Racers.Count : 5,
                                               vehicle);
                }

                if (user.TryPickup(rolled))
                    fxColor = PowerUpUser.DisplayColor(rolled);
            }

            if (LookSettings.Current == LookTier.Classic)
                FX.Burst(transform.position, fxColor, 12, 5f, 0.26f, 0.20f);
            else
                PowerUpVFX.BoxCollectPop(transform.position, fxColor);

            AudioManager.Play(SfxId.Pickup, transform.position);
            _hiddenTimer = RespawnDelay;
            if (Visual != null) Visual.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Decides which power a car gets. Cars near the back are handed the spicier options, which is
    /// what keeps an arcade race close and entertaining.
    /// </summary>
    public static class PowerUpTable
    {
        static readonly PowerUpType[] Front =
        {
            PowerUpType.Banana, PowerUpType.Oil, PowerUpType.Shield,
            PowerUpType.Turbo, PowerUpType.Magnet, PowerUpType.Banana, PowerUpType.Mine
        };

        static readonly PowerUpType[] Middle =
        {
            PowerUpType.Turbo, PowerUpType.Rocket, PowerUpType.Shield, PowerUpType.Banana,
            PowerUpType.Oil, PowerUpType.Shockwave, PowerUpType.Magnet, PowerUpType.Freeze,
            PowerUpType.Mine, PowerUpType.Tornado, PowerUpType.Ghost
        };

        static readonly PowerUpType[] Back =
        {
            PowerUpType.Rocket, PowerUpType.Turbo, PowerUpType.Giant, PowerUpType.Teleport,
            PowerUpType.Freeze, PowerUpType.Shockwave, PowerUpType.Turbo, PowerUpType.Giant,
            PowerUpType.Tornado, PowerUpType.Ghost
        };

        static readonly PowerUpType[] Battle =
        {
            PowerUpType.Bullets, PowerUpType.Bullets, PowerUpType.Arrow, PowerUpType.Arrow,
            PowerUpType.Rocket, PowerUpType.GuidedMissile, PowerUpType.SwordGuard,
            PowerUpType.Shockwave, PowerUpType.Shield, PowerUpType.Freeze, PowerUpType.Turbo,
            PowerUpType.Mine, PowerUpType.Tornado, PowerUpType.Ghost
        };

        public static PowerUpType RollBattle()
        {
            return Battle[Random.Range(0, Battle.Length)];
        }

        public static PowerUpType Roll(int position, int fieldSize, VehicleType vehicle = VehicleType.Car)
        {
            if (fieldSize < 2) fieldSize = 2;
            float t = Mathf.Clamp01((position - 1) / (float)(fieldSize - 1));

            PowerUpType[] table;
            if (t < 0.34f) table = Front;
            else if (t < 0.7f) table = Middle;
            else table = Back;

            // Keep comeback and defensive draws. A single roll also chooses the new gadgets.
            int roll = Random.Range(0,table.Length*40);
            if (roll % 40 < 8)
            {
                var item = (PowerUpType)((int)PowerUpType.EMP + roll%40);
                if (item == PowerUpType.Ignition && (vehicle.IsWater() || vehicle == VehicleType.Plane))
                    item = PowerUpType.WaterCannon;
                return item;
            }
            return Suited(table[roll/40], vehicle);
        }

        /// <summary>The same kind of power in the form this vehicle can use.</summary>
        internal static PowerUpType Suited(PowerUpType power, VehicleType vehicle)
        {
            if (power == PowerUpType.Ignition && (vehicle == VehicleType.Plane || vehicle.IsWater()))
                return PowerUpType.WaterCannon;
            // Ground traps make no sense at flight height — swap them for air powers.
            if (vehicle == VehicleType.Plane)
            {
                if (power == PowerUpType.Banana) return PowerUpType.Freeze;
                if (power == PowerUpType.Oil || power == PowerUpType.Whirlpool) return PowerUpType.Thundercloud;
                if (power == PowerUpType.Mine) return PowerUpType.Tornado;   // twisters fly fine
            }
            else if (vehicle.IsWater())
            {
                // Peels and oil have nothing to stick to on open water.
                if (power == PowerUpType.Banana) return PowerUpType.Mine;     // floating mine
                if (power == PowerUpType.Oil) return PowerUpType.Whirlpool;
            }
            else
            {
                if (power == PowerUpType.Whirlpool) power = PowerUpType.Oil; // taken from a boat in the relay
                if (vehicle == VehicleType.Tank && power == PowerUpType.Oil) return PowerUpType.FoamWall;
            }
            return power;
        }
    }

    /// <summary>Spinning coin. Coins nudge your top speed up and get sucked in by the magnet power.</summary>
    public class Coin : MonoBehaviour
    {
        public int Value = 1;
        public float RespawnDelay = 8f;

        Transform _visual;
        Renderer _seen;
        float _hidden;
        float _phase;
        Transform _magnetTarget;
        CarController _collector;
        Vector3 _coinHome;
        LineRenderer _pull;

        void ReleaseCoin()
        {
            if (_pull) _pull.enabled = false;
            if (_collector || _magnetTarget || _pull) transform.position = _coinHome;
            _magnetTarget = null;
            _collector = null;
        }

        void Awake()
        {
            _visual = transform.childCount > 0 ? transform.GetChild(0) : transform;
            _phase = Random.value * 6f;
            _seen = _visual.GetComponentInChildren<Renderer>();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (_hidden > 0f)
            {
                _hidden -= dt;
                if (_hidden <= 0f && _visual != null) _visual.gameObject.SetActive(true);
                return;
            }

            _phase += dt;
            if (_visual != null && (!_seen || _seen.isVisible)) // two hundred of them: only those in the picture turn
                _visual.localRotation = Quaternion.Euler(90f, 0f, _phase * 180f);

            if (_pull && _pull.enabled && !_magnetTarget) ReleaseCoin();
            // Magnet power drags nearby coins toward the car holding it.
            if (_magnetTarget != null)
            {
                if (!_collector || _collector.MagnetTimer <= 0 ||
                    (_collector.transform.position-transform.position).sqrMagnitude > 42*42)
                {
                    ReleaseCoin();
                    return;
                }
                Vector3 goal = _magnetTarget.position + Vector3.up * .8f;
                float speed = 22 + _collector.Body.linearVelocity.magnitude;
                transform.position = Vector3.MoveTowards(transform.position, goal, speed * dt);
                for(int j=0;j<9;j++)
                {
                    float f=j/8f;
                    var p=Vector3.Lerp(transform.position,goal,f);
                    p.y+=Mathf.Sin(f*Mathf.PI)*Mathf.Min(1.8f,(goal-transform.position).magnitude*.22f);
                    _pull.SetPosition(j,p);
                }
                if ((transform.position-goal).sqrMagnitude < .85f)
                    Collect(_collector.GetComponent<PowerUpUser>());
            }
        }

        public void PullTowards(Transform target)
        {
            if (_hidden > 0 || _magnetTarget || !target) return;
            _coinHome = transform.position;
            _magnetTarget = target;
            _collector = target.GetComponent<CarController>();
            if (!_pull)
            {
                _pull = ImpactFX.Line(transform, new Color(.12f,.86f,1), .095f, 9);
                _pull.useWorldSpace = true;
            }
            _pull.enabled = true;
        }

        void OnTriggerEnter(Collider other)
        {
            if (_hidden > 0f) return;
            var rb = other.attachedRigidbody;
            if (rb == null) return;
            var user = rb.GetComponent<PowerUpUser>();
            Collect(user);
        }

        void Collect(PowerUpUser user)
        {
            if (!user || _hidden > 0) return;
            user.AddCoins(Value);
            FX.Burst(transform.position, Palette.Gold, 14, 4f, 0.3f, 0.4f);
            AudioManager.Play(SfxId.Coin, transform.position, 0.5f);

            _hidden = RespawnDelay;
            ReleaseCoin();
            if (_visual != null) _visual.gameObject.SetActive(false);
        }
    }
}
