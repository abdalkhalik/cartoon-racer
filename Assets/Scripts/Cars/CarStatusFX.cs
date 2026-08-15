using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// All the sizzle attached to a car: exhaust puffs, boost flames, drift sparks, the shield
    /// bubble, giant mode, the frozen block of ice, and the looping engine tone.
    /// </summary>
    [RequireComponent(typeof(CarController))]
    public class CarStatusFX : MonoBehaviour
    {
        CarController _car;
        ParticleSystem _exhaustL, _exhaustR, _flamesL, _flamesR, _sparksL, _sparksR;
        Transform _shieldBubble;
        Transform _iceBlock;
        AudioSource _engine;
        Vector3 _baseScale = Vector3.one;
        float _shieldPhase;

        static AudioClip _engineClip;

        void Awake()
        {
            _car = GetComponent<CarController>();
            _baseScale = transform.localScale;
        }

        void Start()
        {
            var visualRoot = _car.Visual != null ? _car.Visual.transform : transform;

            _exhaustL = FX.Exhaust(visualRoot, new Vector3(-0.48f, 0.58f, -2.3f));
            _exhaustR = FX.Exhaust(visualRoot, new Vector3(0.48f, 0.58f, -2.3f));

            _flamesL = FX.Flames(visualRoot, new Vector3(-0.48f, 0.58f, -2.4f), Palette.Boost);
            _flamesR = FX.Flames(visualRoot, new Vector3(0.48f, 0.58f, -2.4f), Palette.Boost);
            _flamesL.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            _flamesR.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            _sparksL = FX.Sparks(visualRoot, new Vector3(-0.92f, 0.2f, -1.34f), new Color(1f, 0.8f, 0.3f));
            _sparksR = FX.Sparks(visualRoot, new Vector3(0.92f, 0.2f, -1.34f), new Color(1f, 0.8f, 0.3f));

            // Shield bubble.
            var bubble = Build.Part("ShieldBubble", PrimitiveType.Sphere, visualRoot,
                new Vector3(0f, 1.1f, 0f), new Vector3(4.4f, 3.2f, 5.6f),
                MatFactory.Glass(Palette.Shield, 0.28f));
            _shieldBubble = bubble.transform;
            _shieldBubble.gameObject.SetActive(false);

            // Frozen block.
            var ice = Build.Part("IceBlock", PrimitiveType.Cube, visualRoot,
                new Vector3(0f, 1.2f, 0f), new Vector3(2.6f, 2.6f, 5.0f),
                MatFactory.Glass(new Color(0.7f, 0.95f, 1f), 0.45f));
            _iceBlock = ice.transform;
            _iceBlock.gameObject.SetActive(false);

            SetupEngineAudio();

            _car.OnLanded += HandleLanded;
            _car.OnCrash += HandleCrash;
        }

        void OnDestroy()
        {
            if (_car != null)
            {
                _car.OnLanded -= HandleLanded;
                _car.OnCrash -= HandleCrash;
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            bool boosting = _car.BoostTimer > 0f;

            Toggle(_flamesL, boosting);
            Toggle(_flamesR, boosting);
            Toggle(_sparksL, _car.IsDrifting);
            Toggle(_sparksR, _car.IsDrifting);
            Toggle(_exhaustL, _car.SpeedFactor > 0.02f);
            Toggle(_exhaustR, _car.SpeedFactor > 0.02f);

            if (_shieldBubble != null)
            {
                bool on = _car.ShieldActive;
                if (_shieldBubble.gameObject.activeSelf != on) _shieldBubble.gameObject.SetActive(on);
                if (on)
                {
                    _shieldPhase += dt * 4f;
                    float pulse = 1f + Mathf.Sin(_shieldPhase) * 0.05f;
                    _shieldBubble.localScale = new Vector3(4.4f, 3.2f, 5.6f) * pulse;
                    _shieldBubble.localRotation = Quaternion.Euler(0f, _shieldPhase * 30f, 0f);
                }
            }

            if (_iceBlock != null)
            {
                bool frozen = _car.Frozen;
                if (_iceBlock.gameObject.activeSelf != frozen) _iceBlock.gameObject.SetActive(frozen);
            }

            // Giant mode grows the whole car, collider and all.
            float targetScale = _car.GiantTimer > 0f ? 1.7f : 1f;
            transform.localScale = Vector3.Lerp(transform.localScale, _baseScale * targetScale, 4f * dt);

            if (_engine != null)
            {
                float target = 0.55f + _car.SpeedFactor * 1.55f + (boosting ? 0.35f : 0f);
                _engine.pitch = Mathf.Lerp(_engine.pitch, target, 6f * dt);
                _engine.volume = Mathf.Lerp(_engine.volume, _car.ControlsEnabled ? 0.16f : 0.05f, 3f * dt);
            }
        }

        static void Toggle(ParticleSystem ps, bool on)
        {
            if (ps == null) return;
            if (on && !ps.isEmitting) ps.Play();
            else if (!on && ps.isEmitting) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        void HandleLanded()
        {
            FX.Burst(transform.position + Vector3.down * 0.1f, new Color(0.9f, 0.88f, 0.75f), 18, 4f, 0.6f, 0.5f);
            AudioManager.Play(SfxId.Land, transform.position, 0.5f);
            if (_car.IsPlayer) ShakeCamera(0.25f);
        }

        void HandleCrash(float strength)
        {
            if (strength < 0.15f) return;
            FX.Burst(transform.position + Vector3.up * 0.9f, new Color(1f, 0.9f, 0.4f), 16, 5f, 0.5f, 0.4f);
            AudioManager.Play(SfxId.Bump, transform.position, Mathf.Clamp01(strength));
            if (_car.IsPlayer) ShakeCamera(strength * 0.8f);
        }

        void ShakeCamera(float amount)
        {
            var cam = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
            if (cam != null) cam.Shake(amount);
        }

        void SetupEngineAudio()
        {
            if (_engineClip == null) _engineClip = BuildEngineClip();
            _engine = gameObject.AddComponent<AudioSource>();
            _engine.clip = _engineClip;
            _engine.loop = true;
            _engine.volume = 0.12f;
            _engine.spatialBlend = _car.IsPlayer ? 0f : 0.85f;
            _engine.minDistance = 6f;
            _engine.maxDistance = 70f;
            _engine.playOnAwake = false;
            _engine.Play();
        }

        /// <summary>A short buzzy loop that is pitched up and down to fake an engine.</summary>
        static AudioClip BuildEngineClip()
        {
            const int rate = 44100;
            const float seconds = 0.5f;
            int count = Mathf.RoundToInt(rate * seconds);
            var data = new float[count];

            // 88 Hz saw + a fifth above, so the loop point is seamless.
            float baseHz = 88f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                float saw = Mathf.Repeat(t * baseHz, 1f) * 2f - 1f;
                float saw2 = Mathf.Repeat(t * baseHz * 1.5f, 1f) * 2f - 1f;
                data[i] = (saw * 0.6f + saw2 * 0.3f) * 0.5f;
            }

            var clip = AudioClip.Create("engine", count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
