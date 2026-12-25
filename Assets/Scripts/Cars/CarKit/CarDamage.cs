using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Purely cosmetic three-stage crash damage for procedural kit cars. Listens to
    /// <see cref="CarController.OnCrash"/> and progressively tilts the front bumper (level 1),
    /// pops a hood corner and kills one headlight (level 2), and vents a single cheap looping
    /// smoke puff from under the hood (level 3). Resets cleanly on car respawn.
    /// </summary>
    public class CarDamage : MonoBehaviour
    {
        const float MinImpactStrength = 0.12f;
        const float CrashCooldown = 0.25f;
        const float Level1Threshold = 0.45f;
        const float Level2Threshold = 1.10f;
        const float Level3Threshold = 1.85f;

        public Transform FrontBumper;
        public Transform Hood;
        public MeshRenderer BrokenHeadlight;
        public Material HeadlightIntactMaterial;
        public Material HeadlightBrokenMaterial;
        public Vector3 SmokeAnchorLocalPos = new Vector3(0.14f, 1.32f, 1.24f);

        CarController _car;
        ParticleSystem _smoke;

        Vector3 _bumperBasePos;
        Quaternion _bumperBaseRot = Quaternion.identity;
        bool _bumperCached;

        Quaternion _hoodBaseRot = Quaternion.identity;
        bool _hoodCached;

        float _damage;
        int _level;
        float _lastCrashTime = -10f;

        public int Level { get { return _level; } }
        public float AccumulatedDamage { get { return _damage; } }

        /// <summary>Called by <see cref="CarKitBuilder"/> right after assembling the car parts.</summary>
        public void Configure(Transform frontBumper, Transform hood, MeshRenderer brokenHeadlight,
                              Material intactLightMat, Material brokenLightMat, Vector3 smokeLocalPos)
        {
            FrontBumper = frontBumper;
            Hood = hood;
            BrokenHeadlight = brokenHeadlight;
            HeadlightIntactMaterial = intactLightMat;
            HeadlightBrokenMaterial = brokenLightMat;
            SmokeAnchorLocalPos = smokeLocalPos;
            CacheBaseTransforms();
        }

        void Start()
        {
            CacheBaseTransforms();

            _car = GetComponentInParent<CarController>();
            if (_car != null)
            {
                _car.OnCrash += HandleCrash;
                _car.OnRespawned += ResetDamage;
            }
        }

        void OnDestroy()
        {
            if (_car != null)
            {
                _car.OnCrash -= HandleCrash;
                _car.OnRespawned -= ResetDamage;
            }
        }

        void HandleCrash(float strength)
        {
            if (LookSettings.Current == LookTier.Classic) return;
            if (strength < MinImpactStrength) return;
            float now = Time.time;
            if (now - _lastCrashTime < CrashCooldown) return;
            _lastCrashTime = now;

            _damage += Mathf.Clamp01(strength);

            int nextLevel = _level;
            if (_damage >= Level3Threshold) nextLevel = 3;
            else if (_damage >= Level2Threshold) nextLevel = 2;
            else if (_damage >= Level1Threshold) nextLevel = 1;

            if (nextLevel != _level)
                ApplyLevel(nextLevel);
        }

        public void ResetDamage()
        {
            _damage = 0f;
            if (_level != 0)
                ApplyLevel(0);
        }

        void CacheBaseTransforms()
        {
            if (!_bumperCached && FrontBumper != null)
            {
                _bumperBasePos = FrontBumper.localPosition;
                _bumperBaseRot = FrontBumper.localRotation;
                _bumperCached = true;
            }
            if (!_hoodCached && Hood != null)
            {
                _hoodBaseRot = Hood.localRotation;
                _hoodCached = true;
            }
        }

        void ApplyLevel(int level)
        {
            CacheBaseTransforms();
            _level = level;

            // Level 1+: front bumper tilts ~8 degrees and hangs slightly lower.
            if (FrontBumper != null)
            {
                if (level >= 1)
                {
                    FrontBumper.localPosition = _bumperBasePos + new Vector3(0.02f, -0.07f, 0.02f);
                    FrontBumper.localRotation = _bumperBaseRot * Quaternion.Euler(3f, 0f, -8f);
                }
                else
                {
                    FrontBumper.localPosition = _bumperBasePos;
                    FrontBumper.localRotation = _bumperBaseRot;
                }
            }

            // Level 2+: hood corner lifts ~6 degrees and one headlight goes dark.
            if (Hood != null)
            {
                Hood.localRotation = level >= 2
                    ? _hoodBaseRot * Quaternion.Euler(-6f, 0f, 3.5f)
                    : _hoodBaseRot;
            }

            if (BrokenHeadlight != null)
            {
                Material mat = level >= 2 ? HeadlightBrokenMaterial : HeadlightIntactMaterial;
                if (mat != null) BrokenHeadlight.sharedMaterial = mat;
            }

            // Level 3: one cheap looping smoke emitter from under the hood.
            if (level >= 3)
            {
                if (_smoke == null)
                    _smoke = CreateHoodSmoke();
                if (_smoke != null && !_smoke.isEmitting)
                    _smoke.Play();
            }
            else if (_smoke != null && _smoke.isEmitting)
            {
                _smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        ParticleSystem CreateHoodSmoke()
        {
            var ps = FX.Create(
                "FX_HoodSmoke",
                transform,
                SmokeAnchorLocalPos,
                new Color(0.56f, 0.56f, 0.62f, 0.60f),
                0.30f,
                1.35f,
                0.85f,
                9f,
                true,
                -0.25f);

            ps.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            var main = ps.main;
            main.maxParticles = 24;
            if (RealLook.Active) main.gravityModifier = -0.05f; // real smoke rises

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 16f;
            shape.radius = 0.14f;

            return ps;
        }
    }
}
