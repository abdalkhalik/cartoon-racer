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

        Transform _classicVisual;
        Vector3 _classicBaseScale = Vector3.one;
        Transform _craftedVisual;
        Vector3 _craftedBaseScale = Vector3.one;
        Transform _underGlow;
        MeshRenderer _underGlowRend;
        Vector3 _underGlowBaseScale = Vector3.one;
        float _growT = 1f;
        float _glowK = 1f;
        LookTier _builtTier;
        bool _tierReady;

        void Awake()
        {
            if (Visual == null && transform.childCount > 0) Visual = transform.GetChild(0);
            if (Visual != null) _baseScale = Visual.localScale;
            _phase = Random.value * 10f;
        }

        void Start()
        {
            if (_classicVisual == null)
            {
                _classicVisual = Visual != null ? Visual : (transform.childCount > 0 ? transform.GetChild(0) : null);
                if (_classicVisual != null) _classicBaseScale = _classicVisual.localScale;
            }
            ApplyLookTier();
        }

        void ApplyLookTier()
        {
            _builtTier = LookSettings.Current;
            _tierReady = true;

            if (_builtTier == LookTier.Classic)
            {
                if (_craftedVisual != null) _craftedVisual.gameObject.SetActive(false);
                if (_underGlow != null) _underGlow.gameObject.SetActive(false);
                Visual = _classicVisual;
                _baseScale = _classicBaseScale;
                if (Visual != null) Visual.gameObject.SetActive(Available);
                return;
            }

            if (_craftedVisual == null) BuildCraftedVisual();
            if (_classicVisual != null) _classicVisual.gameObject.SetActive(false);

            Visual = _craftedVisual;
            _baseScale = _craftedBaseScale;
            if (Visual != null) Visual.gameObject.SetActive(Available);
            if (_underGlow != null) _underGlow.gameObject.SetActive(Available);
        }

        void BuildCraftedVisual()
        {
            float scaleRatio = 1f;
            if (_classicVisual != null)
            {
                var rend = _classicVisual.GetComponentInChildren<MeshRenderer>(true);
                if (rend != null)
                {
                    Vector3 sz = rend.bounds.size;
                    float maxDim = Mathf.Max(sz.x, Mathf.Max(sz.y, sz.z));
                    if (maxDim > 0.3f && maxDim < 4.0f)
                        scaleRatio = Mathf.Clamp(maxDim / 1.38f, 0.78f, 1.42f);
                }
            }

            var rootGo = new GameObject("CraftedBox");
            rootGo.transform.SetParent(transform, false);
            rootGo.transform.localPosition = Vector3.zero;
            rootGo.transform.localRotation = Quaternion.identity;
            _craftedBaseScale = Vector3.one * scaleRatio;
            rootGo.transform.localScale = _craftedBaseScale;
            _craftedVisual = rootGo.transform;

            // Glossy rounded golden cube; in the real look a painted tin box with brass corners.
            bool real = RealLook.Active;
            _glowK = real ? 0.35f : 1f;
            var cubeGo = Build.MeshObject("Cube", _craftedVisual,
                real ? RealHazardMeshes.ItemBox() : PowerUpMeshes.ItemBoxCube(),
                real ? RealLook.Surface() : MatFactory.Solid(new Color(1.00f, 0.77f, 0.14f), 0.92f, 0.18f), false);
            var cubeMr = cubeGo.GetComponent<MeshRenderer>();
            if (cubeMr != null) cubeMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;

            // Softly glowing question-free star on all six faces.
            var emblemGo = Build.MeshObject("Emblems", _craftedVisual, PowerUpMeshes.ItemBoxEmblems(),
                real ? MatFactory.Glow(new Color(1.00f, 0.90f, 0.62f), 1.05f)
                     : MatFactory.Glow(new Color(0.56f, 0.96f, 1.00f), 1.85f), false);
            var emblemMr = emblemGo.GetComponent<MeshRenderer>();
            if (emblemMr != null)
            {
                emblemMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                emblemMr.receiveShadows = false;
            }

            // Soft radial glow pool underneath the floating box.
            var glowGo = new GameObject("UnderGlow");
            glowGo.transform.SetParent(transform, false);
            var glowMf = glowGo.AddComponent<MeshFilter>();
            glowMf.sharedMesh = FX.HorizontalQuadMesh();
            _underGlowRend = glowGo.AddComponent<MeshRenderer>();
            _underGlowRend.sharedMaterial = MatFactory.TransparentSurface(
                FXTextures.SoftPuff, Color.white, true, true, -4, 1.4f, 3.0f);
            _underGlowRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _underGlowRend.receiveShadows = false;

            RaycastHit hit;
            if (Physics.Raycast(transform.position + Vector3.up * 0.25f, Vector3.down, out hit, 4.5f, ~0, QueryTriggerInteraction.Ignore))
            {
                glowGo.transform.position = hit.point + hit.normal * 0.06f;
                glowGo.transform.rotation = Quaternion.FromToRotation(Vector3.up, hit.normal);
            }
            else
            {
                glowGo.transform.localPosition = new Vector3(0f, -0.95f * scaleRatio, 0f);
                glowGo.transform.localRotation = Quaternion.identity;
            }

            float glowDiam = 2.40f * scaleRatio;
            _underGlowBaseScale = new Vector3(glowDiam, 1f, glowDiam);
            glowGo.transform.localScale = _underGlowBaseScale;
            _underGlow = glowGo.transform;
            PowerUpVFX.SetRendererColor(_underGlowRend, GlowColor(0.44f));
        }

        /// <summary>Light under the box: golden, or a faint warm white in the real look.</summary>
        Color GlowColor(float alpha)
        {
            return _glowK < 1f ? new Color(1.00f, 0.70f, 0.48f, alpha * 0.26f) : new Color(1.00f, 0.86f, 0.36f, alpha);
        }

        void Update()
        {
            if (_tierReady && LookSettings.Current != _builtTier)
                ApplyLookTier();

            float dt = Time.deltaTime;

            if (_hiddenTimer > 0f)
            {
                _hiddenTimer -= dt;
                if (_hiddenTimer <= 0f) Show();
                return;
            }

            _phase += dt;
            if (Visual == null) return;

            if (!_tierReady || _builtTier == LookTier.Classic)
            {
                Visual.localRotation = Quaternion.Euler(0f, _phase * 95f, Mathf.Sin(_phase * 2f) * 9f);
                Visual.localPosition = new Vector3(0f, Mathf.Sin(_phase * 2.2f) * 0.28f, 0f);
                _bounce = Mathf.Lerp(_bounce, 1f, 7f * dt);
                Visual.localScale = _baseScale * _bounce;
                return;
            }

            float bob = Mathf.Sin(_phase * 2.2f);
            Visual.localRotation = Quaternion.Euler(
                Mathf.Cos(_phase * 1.4f) * 5f,
                _phase * 72f,
                Mathf.Sin(_phase * 1.8f) * 8f);
            Visual.localPosition = new Vector3(0f, bob * 0.24f, 0f);

            float scaleMul = 1f;
            if (_growT < 1f)
            {
                _growT = Mathf.Min(1f, _growT + dt / 0.46f);
                // Smooth grow-back with a gentle cartoon overshoot that settles cleanly at 1.
                float s = _growT;
                float overshoot = Mathf.Sin(s * Mathf.PI) * 0.20f * (1f - s * 0.35f);
                float ease = 1f - (1f - s) * (1f - s) * (1f - s);
                scaleMul = Mathf.Max(0.03f, ease + overshoot);
            }
            Visual.localScale = _baseScale * scaleMul;

            if (_underGlow != null && _underGlowRend != null)
            {
                float glowPulse = (1f - bob * 0.10f) * scaleMul;
                _underGlow.localScale = _underGlowBaseScale * glowPulse;
                float camFade = PowerUpVFX.CameraProximityFade(_underGlow.position, 1.4f, 3.0f);
                float alpha = (0.40f + 0.08f * (1f - bob * 0.5f)) * scaleMul * camFade;
                PowerUpVFX.SetRendererColor(_underGlowRend, GlowColor(alpha));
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
                    VehicleType vehicle = RaceManager.Instance != null && RaceManager.Instance.Track != null
                        ? RaceManager.Instance.Track.Definition.Vehicle
                        : VehicleType.Car;
                    rolled = PowerUpTable.Roll(progress != null ? progress.Position : 1,
                                               RaceManager.Instance != null ? RaceManager.Instance.Racers.Count : 5,
                                               vehicle);
                }

                if (user.TryPickup(rolled))
                    fxColor = PowerUpUser.DisplayColor(rolled);
            }

            if (LookSettings.Current == LookTier.Classic)
                FX.Burst(transform.position, fxColor, 26, 6f, 0.45f, 0.5f);
            else
                PowerUpVFX.BoxCollectPop(transform.position, fxColor);

            AudioManager.Play(SfxId.Pickup, transform.position);
            Hide();
        }

        void Hide()
        {
            _hiddenTimer = RespawnDelay;
            if (Visual != null) Visual.gameObject.SetActive(false);
            if (_underGlow != null) _underGlow.gameObject.SetActive(false);
        }

        void Show()
        {
            if (Visual != null)
            {
                Visual.gameObject.SetActive(true);
                if (_builtTier == LookTier.Classic)
                {
                    _bounce = 1.6f;
                }
                else
                {
                    _growT = 0f;
                    Visual.localScale = _baseScale * 0.03f;
                    if (_underGlow != null)
                    {
                        _underGlow.gameObject.SetActive(true);
                        _underGlow.localScale = _underGlowBaseScale * 0.03f;
                    }
                }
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
                else if (rolled == PowerUpType.Oil) rolled = PowerUpType.Thundercloud;
                else if (rolled == PowerUpType.Mine) rolled = PowerUpType.Tornado;   // twisters fly fine
            }
            else if (vehicle.IsWater())
            {
                // Peels and oil have nothing to stick to on open water.
                if (rolled == PowerUpType.Banana) rolled = PowerUpType.Mine;          // floating mine
                else if (rolled == PowerUpType.Oil) rolled = PowerUpType.Whirlpool;
            }

            if (vehicle == VehicleType.Tank && rolled == PowerUpType.Oil) rolled = PowerUpType.FoamWall;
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
