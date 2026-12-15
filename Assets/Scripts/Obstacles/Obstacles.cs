using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>Slides a kinematic obstacle back and forth between two points.</summary>
    public class MovingObstacle : MonoBehaviour
    {
        public Vector3 PointA;
        public Vector3 PointB;
        public float Speed = 3.5f;
        public float Phase;
        public Vector3 SpinAxis = Vector3.zero;
        public float SpinSpeed;

        Rigidbody _rb;

        void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            if (_rb != null)
            {
                _rb.isKinematic = true;
                _rb.useGravity = false;
                _rb.interpolation = RigidbodyInterpolation.Interpolate;
            }
        }

        void FixedUpdate()
        {
            float t = Mathf.PingPong(Time.time * Speed * 0.2f + Phase, 1f);
            Vector3 pos = Vector3.Lerp(PointA, PointB, Mathf.SmoothStep(0f, 1f, t));

            Quaternion rot = transform.rotation;
            if (SpinSpeed != 0f && SpinAxis != Vector3.zero)
                rot = Quaternion.AngleAxis(Time.time * SpinSpeed, SpinAxis.normalized) * Quaternion.identity;

            if (_rb != null)
            {
                _rb.MovePosition(pos);
                if (SpinSpeed != 0f) _rb.MoveRotation(rot);
            }
            else
            {
                transform.position = pos;
                if (SpinSpeed != 0f) transform.rotation = rot;
            }
        }
    }

    /// <summary>Rotates an arm around a pivot — the spinning hammer.</summary>
    public class RotatingObstacle : MonoBehaviour
    {
        public float DegreesPerSecond = 70f;
        public Vector3 Axis = Vector3.up;

        Rigidbody _rb;
        float _angle;

        void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            if (_rb != null)
            {
                _rb.isKinematic = true;
                _rb.useGravity = false;
                _rb.interpolation = RigidbodyInterpolation.Interpolate;
            }
            _angle = Random.Range(0f, 360f);
        }

        void FixedUpdate()
        {
            _angle += DegreesPerSecond * Time.fixedDeltaTime;
            Quaternion rot = Quaternion.AngleAxis(_angle, Axis.normalized);
            if (_rb != null) _rb.MoveRotation(rot);
            else transform.rotation = rot;
        }
    }

    /// <summary>
    /// Cartoon wallop for the big moving hazards. These use trigger volumes rather than solid
    /// colliders on purpose: a swinging kinematic collider can pin a car against a wall and end its
    /// race, whereas a trigger always swats it clear and keeps the pack moving.
    /// </summary>
    public class HazardImpulse : MonoBehaviour
    {
        public float Force = 10f;

        // Off by default: a scenery hazard should shove you off line, not spin you out. Spinning
        // is reserved for weapons the player chose to fire, otherwise the pack never recovers.
        public bool Spin = false;
        public float SlowSeconds = 0.7f;
        public float SlowMultiplier = 0.6f;
        public float PerCarCooldown = 1.2f;

        readonly Dictionary<CarController, float> _cooldowns = new Dictionary<CarController, float>();

        void OnTriggerEnter(Collider other)
        {
            var rb = other.attachedRigidbody;
            if (rb == null) return;
            var car = rb.GetComponent<CarController>();
            if (car == null) return;

            float ready;
            if (_cooldowns.TryGetValue(car, out ready) && Time.time < ready) return;
            _cooldowns[car] = Time.time + PerCarCooldown;

            if (car.IsGhost) return;
            if (car.ConsumeShield()) return;

            Vector3 dir = car.transform.position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = car.transform.right;

            car.ApplyKnock(dir.normalized + Vector3.up * 0.3f, Force, Spin);
            if (SlowSeconds > 0f) car.ApplySlow(SlowSeconds, SlowMultiplier);

            FX.Burst(car.transform.position + Vector3.up * 0.9f, new Color(1f, 0.85f, 0.3f), 24, 6f, 0.55f, 0.5f);
            AudioManager.Play(SfxId.Bump, transform.position);
        }
    }

    /// <summary>Trigger volume that slows cars down — puddles, mud, conveyor sludge.</summary>
    public class SlowZone : MonoBehaviour
    {
        public float Multiplier = 0.55f;
        public float Duration = 1.2f;
        public bool Slippery = true;

        // Visual-only puddle feedback (Balanced and Best tiers; unused on Classic and non-puddle zones).
        public bool IsPuddle;
        public Color PuddleSplashColor = new Color(0.76f, 0.92f, 1.00f, 0.88f);
        public Color32 PuddleTrackColor = new Color32(20, 28, 38, 175);
        public bool PuddleIsIce;

        readonly Dictionary<CarController, WheelFX> _wheelFxCache = new Dictionary<CarController, WheelFX>();

        void OnTriggerStay(Collider other)
        {
            var rb = other.attachedRigidbody;
            if (rb == null) return;
            var car = rb.GetComponent<CarController>();
            if (car == null) return;

            car.ApplySlow(Duration, Multiplier);
            // Low grip, never a spin: re-applying a spin every frame while the car sits inside the
            // trigger would lock it into a pirouette it can never drive out of.
            if (Slippery) car.ApplySlippery(0.4f);

            if (IsPuddle && LookSettings.Current != LookTier.Classic)
            {
                WheelFX wfx;
                if (!_wheelFxCache.TryGetValue(car, out wfx))
                {
                    wfx = car.GetComponent<WheelFX>();
                    _wheelFxCache[car] = wfx;
                }
                if (wfx != null)
                    wfx.NotifyPuddleContact(PuddleSplashColor, PuddleTrackColor, PuddleIsIce);
            }
        }
    }

    /// <summary>Trigger pad that hands out a free boost — the classic arcade speed ramp.</summary>
    public class BoostPad : MonoBehaviour
    {
        public float BoostSeconds = 1.6f;

        void OnTriggerEnter(Collider other)
        {
            var rb = other.attachedRigidbody;
            if (rb == null) return;
            var car = rb.GetComponent<CarController>();
            if (car == null) return;

            car.AddBoost(BoostSeconds);
            FX.Burst(transform.position + Vector3.up * 0.4f, Palette.Boost, 26, 7f, 0.6f, 0.4f);
            AudioManager.Play(SfxId.Boost, transform.position, 0.6f);
        }
    }

    /// <summary>Trigger volume that shoves cars sideways, like a big industrial fan.</summary>
    public class FanZone : MonoBehaviour
    {
        public Vector3 PushDirection = Vector3.right;
        public float Force = 16f;

        void OnTriggerStay(Collider other)
        {
            var rb = other.attachedRigidbody;
            if (rb == null) return;
            var car = rb.GetComponent<CarController>();
            if (car == null) return;
            rb.AddForce(PushDirection.normalized * Force, ForceMode.Acceleration);
        }
    }

    /// <summary>Barrier that explodes into chunks when a car ploughs through it.</summary>
    public class BreakableBarrier : MonoBehaviour
    {
        public Color ChunkColor = new Color(0.9f, 0.6f, 0.3f);
        public Color AccentColor = new Color(0.9f, 0.25f, 0.2f);
        public float BarrierWidth = 4f;
        public bool UseCraftedFX;
        public float MinimumSpeed = 7f;
        public float SlowOnBreak = 0.7f;

        float _leanTime;

        void OnCollisionEnter(Collision collision)
        {
            var car = collision.rigidbody != null ? collision.rigidbody.GetComponent<CarController>() : null;
            if (car == null) return;
            if (collision.relativeVelocity.magnitude < MinimumSpeed) return;
            Break(car, collision.GetContact(0).point);
        }

        void OnCollisionStay(Collision collision)
        {
            var car = collision.rigidbody != null ? collision.rigidbody.GetComponent<CarController>() : null;
            if (car == null) return;

            // A car that has come to rest against the barrier can never build up the impact speed
            // again, so leaning on it would trap the car forever. Shoving for a moment breaks it.
            if (Mathf.Abs(car.Input.Throttle) < 0.1f) { _leanTime = 0f; return; }

            _leanTime += Time.fixedDeltaTime;
            if (_leanTime > 0.5f) Break(car, collision.GetContact(0).point);
        }

        void Break(CarController car, Vector3 point)
        {
            // Giant mode smashes through without losing any speed at all.
            if (car.GiantTimer <= 0f) car.ApplySlow(0.5f, SlowOnBreak);

            AudioManager.Play(SfxId.Break, point);

            if (UseCraftedFX && LookSettings.Current != LookTier.Classic)
            {
                Color dustCol = Color.Lerp(ChunkColor, new Color(0.84f, 0.79f, 0.70f), 0.55f);
                dustCol.a = 0.72f;
                FX.Burst(point + Vector3.up * 0.25f, dustCol, 14, 4.6f, 0.62f, 0.64f, 0.35f);
                HazardDebrisPool.SpawnBarrierDebris(
                    transform.position, transform.rotation, BarrierWidth,
                    ChunkColor, AccentColor, transform.position.y - 0.96f);
            }
            else
            {
                FX.Burst(point, ChunkColor, 30, 8f, 0.5f, 0.7f, 1.4f);
                SpawnChunks();
            }

            Destroy(gameObject);
        }

        void SpawnChunks()
        {
            for (int i = 0; i < 5; i++)
            {
                var chunk = Build.Part("Chunk", PrimitiveType.Cube, null,
                    transform.position + Random.insideUnitSphere * 0.6f + Vector3.up * 0.5f,
                    Vector3.one * Random.Range(0.35f, 0.7f), MatFactory.Solid(ChunkColor, 0.2f),
                    Random.insideUnitSphere * 90f, true);
                var rb = chunk.AddComponent<Rigidbody>();
                rb.AddForce(Random.insideUnitSphere * 5f + Vector3.up * 4f, ForceMode.VelocityChange);
                Destroy(chunk, 4f);
            }
        }
    }

    /// <summary>Drops a heavy object onto the road on a timer, then resets it.</summary>
    public class FallingObject : MonoBehaviour
    {
        public float Interval = 5f;
        public float DropHeight = 14f;
        public float FallSpeed = 22f;
        public Color WoodColor = new Color(0.75f, 0.55f, 0.30f);
        public bool UseCraftedFX;

        Vector3 _top;
        float _timer;
        bool _falling;

        void Start()
        {
            _top = transform.position + Vector3.up * DropHeight;
            transform.position = _top;
            _timer = Random.Range(0f, Interval);
        }

        void Update()
        {
            float dt = Time.deltaTime;

            if (!_falling)
            {
                _timer -= dt;
                // Hover and wobble menacingly before letting go.
                transform.position = _top + Vector3.up * Mathf.Sin(Time.time * 3f) * 0.35f;
                if (_timer <= 0f) _falling = true;
                return;
            }

            transform.position += Vector3.down * (FallSpeed * dt);
            if (transform.position.y <= _top.y - DropHeight)
            {
                if (UseCraftedFX && LookSettings.Current != LookTier.Classic)
                {
                    Vector3 groundPos = new Vector3(transform.position.x, _top.y - DropHeight - 1.38f, transform.position.z);
                    FX.LandingRing(groundPos, Vector3.up, new Color(0.84f, 0.78f, 0.68f, 0.82f));
                    HazardDebrisPool.SpawnCrateSplinters(groundPos, WoodColor);
                }
                else
                {
                    FX.Burst(transform.position, new Color(0.85f, 0.8f, 0.7f), 26, 7f, 0.7f, 0.6f);
                }
                AudioManager.Play(SfxId.Land, transform.position, 0.7f);
                _falling = false;
                _timer = Interval;
                transform.position = _top;
            }
        }
    }
}
