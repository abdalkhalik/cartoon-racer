using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// A floating, spinning question box. Driving through it hands the car a power-up and hides the
    /// box for a few seconds before it pops back in with a little bounce.
    /// </summary>
    public class PowerUpBox : MonoBehaviour
    {
        public float RespawnDelay = 5f;
        public Transform Visual;

        float _hiddenTimer;
        float _bounce = 1f;

        /// <summary>False while collected and waiting to respawn.</summary>
        public bool Available { get { return _hiddenTimer <= 0f; } }
        Vector3 _baseScale = Vector3.one;
        float _phase;

        void Awake()
        {
            if (Visual == null && transform.childCount > 0) Visual = transform.GetChild(0);
            if (Visual != null) _baseScale = Visual.localScale;
            _phase = Random.value * 10f;
        }

        void Update()
        {
            float dt = Time.deltaTime;

            if (_hiddenTimer > 0f)
            {
                _hiddenTimer -= dt;
                if (_hiddenTimer <= 0f) Show();
                return;
            }

            _phase += dt;
            if (Visual != null)
            {
                Visual.localRotation = Quaternion.Euler(0f, _phase * 95f, Mathf.Sin(_phase * 2f) * 9f);
                Visual.localPosition = new Vector3(0f, Mathf.Sin(_phase * 2.2f) * 0.28f, 0f);
                _bounce = Mathf.Lerp(_bounce, 1f, 7f * dt);
                Visual.localScale = _baseScale * _bounce;
            }
        }

        void OnTriggerEnter(Collider other)
        {
            if (_hiddenTimer > 0f) return;
            var rb = other.attachedRigidbody;
            if (rb == null) return;
            var user = rb.GetComponent<PowerUpUser>();
            if (user == null || user.HasPower) return;

            var progress = rb.GetComponent<RacerProgress>();

            // Arena battles roll from the combat arsenal; races keep the position-weighted table.
            if (BattleManager.Instance != null && BattleManager.Instance.Fighters.Count > 0)
            {
                user.Grant(PowerUpTable.RollBattle());
            }
            else
            {
                VehicleType vehicle = RaceManager.Instance != null && RaceManager.Instance.Track != null
                    ? RaceManager.Instance.Track.Definition.Vehicle
                    : VehicleType.Car;
                user.Grant(PowerUpTable.Roll(progress != null ? progress.Position : 1,
                                             RaceManager.Instance != null ? RaceManager.Instance.Racers.Count : 5,
                                             vehicle));
            }

            FX.Burst(transform.position, PowerUpUser.DisplayColor(user.Held), 26, 6f, 0.45f, 0.5f);
            AudioManager.Play(SfxId.Pickup, transform.position);
            Hide();
        }

        void Hide()
        {
            _hiddenTimer = RespawnDelay;
            if (Visual != null) Visual.gameObject.SetActive(false);
        }

        void Show()
        {
            if (Visual != null)
            {
                Visual.gameObject.SetActive(true);
                _bounce = 1.6f;
            }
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

            PowerUpType rolled = table[Random.Range(0, table.Length)];

            // Ground traps make no sense at flight height — swap them for air powers.
            if (vehicle == VehicleType.Plane)
            {
                if (rolled == PowerUpType.Banana) rolled = PowerUpType.Freeze;
                else if (rolled == PowerUpType.Oil) rolled = Random.value > 0.5f ? PowerUpType.Shockwave : PowerUpType.Turbo;
                else if (rolled == PowerUpType.Mine) rolled = PowerUpType.Tornado;   // twisters fly fine
            }
            else if (vehicle.IsWater())
            {
                // Peels and oil have nothing to stick to on open water.
                if (rolled == PowerUpType.Banana) rolled = PowerUpType.Mine;          // floating mine
                else if (rolled == PowerUpType.Oil) rolled = Random.value > 0.5f ? PowerUpType.Tornado : PowerUpType.Freeze;
            }

            return rolled;
        }
    }

    /// <summary>Spinning coin. Coins nudge your top speed up and get sucked in by the magnet power.</summary>
    public class Coin : MonoBehaviour
    {
        public int Value = 1;
        public float RespawnDelay = 8f;

        Transform _visual;
        float _hidden;
        float _phase;
        Transform _magnetTarget;

        void Awake()
        {
            _visual = transform.childCount > 0 ? transform.GetChild(0) : transform;
            _phase = Random.value * 6f;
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
            if (_visual != null)
                _visual.localRotation = Quaternion.Euler(90f, 0f, _phase * 180f);

            // Magnet power drags nearby coins toward the car holding it.
            if (_magnetTarget != null)
            {
                transform.position = Vector3.MoveTowards(transform.position, _magnetTarget.position + Vector3.up * 0.8f, 22f * dt);
                if (Vector3.Distance(transform.position, _magnetTarget.position) < 1.6f) _magnetTarget = null;
            }
        }

        public void PullTowards(Transform target)
        {
            if (_hidden <= 0f) _magnetTarget = target;
        }

        void OnTriggerEnter(Collider other)
        {
            if (_hidden > 0f) return;
            var rb = other.attachedRigidbody;
            if (rb == null) return;
            var user = rb.GetComponent<PowerUpUser>();
            if (user == null) return;

            user.AddCoins(Value);
            FX.Burst(transform.position, Palette.Gold, 14, 4f, 0.3f, 0.4f);
            AudioManager.Play(SfxId.Coin, transform.position, 0.5f);

            _hidden = RespawnDelay;
            _magnetTarget = null;
            if (_visual != null) _visual.gameObject.SetActive(false);
        }
    }
}
