using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Bouncy third-person chase camera: sits behind the car, leans out in corners, widens its FOV
    /// with speed, and shakes on impacts. Also handles the pre-race fly-around of the start grid.
    /// </summary>
    public class CameraFollow : MonoBehaviour
    {
        public Transform Target;
        public Vector3 Offset = new Vector3(0f, 3.4f, -8.2f);
        public float FollowLag = 6.5f;
        public float RotationLag = 7.5f;
        public float LookAheadHeight = 1.6f;
        public float BaseFov = 62f;
        public float SpeedFov = 16f;

        [Header("Scenery collision")]
        public float CollisionRadius = 0.3f;
        public float CollisionMargin = 0.15f;
        public float MinCollisionDistance = 0.35f;
        public float CollisionReturnSpeed = 5f;

        readonly RaycastHit[] _castHits = new RaycastHit[24];

        CarController _car;
        Camera _cam;
        float _shake;
        float _shakeDecay = 2.4f;
        Vector3 _velocity;
        Vector3 _followPos;
        float _armFraction = 1f;
        bool _followInitialized;
        bool _orbiting;
        float _orbitAngle;
        Vector3 _orbitCenter;
        float _orbitRadius = 16f;
        float _orbitHeight = 7f;

        void Awake()
        {
            _cam = GetComponent<Camera>();
            if (_cam == null) _cam = GetComponentInChildren<Camera>();
        }

        public void SetTarget(Transform target)
        {
            Target = target;
            _car = target != null ? target.GetComponentInParent<CarController>() : null;
            _orbiting = false;
            if (target != null) SnapBehindTarget();
        }

        /// <summary>Slow orbit used on the menus and while the results screen is up.</summary>
        public void StartOrbit(Vector3 center, float radius = 16f, float height = 7f)
        {
            _orbiting = true;
            _followInitialized = false;
            _orbitCenter = center;
            _orbitRadius = radius;
            _orbitHeight = height;
        }

        public void SnapBehindTarget()
        {
            if (Target == null) return;
            Vector3 desiredPos = Target.TransformPoint(Offset);
            if (desiredPos.y < Target.position.y + 1.2f) desiredPos.y = Target.position.y + 1.2f;

            _followPos = desiredPos;
            _velocity = Vector3.zero;
            _followInitialized = true;

            Vector3 origin = Target.position + Vector3.up * LookAheadHeight;
            _armFraction = ComputeAllowedArmFraction(origin, _followPos);
            transform.position = Vector3.Lerp(origin, _followPos, _armFraction);

            Vector3 lookDir = origin - transform.position;
            if (lookDir.sqrMagnitude < 0.0001f) lookDir = Target.forward;
            transform.rotation = Quaternion.LookRotation(lookDir, Vector3.up);
        }

        public void Shake(float amount)
        {
            _shake = Mathf.Clamp01(Mathf.Max(_shake, amount));
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (_orbiting || Target == null)
            {
                OrbitUpdate(dt);
                return;
            }

            if (!_followInitialized)
            {
                _followPos = transform.position;
                _velocity = Vector3.zero;
                _armFraction = 1f;
                _followInitialized = true;
            }

            float speedFactor = _car != null ? _car.SpeedFactor : 0f;
            float drift = _car != null && _car.IsDrifting ? _car.Input.Steer : 0f;

            // Pull the camera back and sideways when going fast or sliding.
            Vector3 desiredOffset = Offset;
            desiredOffset.z -= speedFactor * 1.8f;
            desiredOffset.x += drift * 1.6f;
            desiredOffset.y += speedFactor * 0.4f;

            Vector3 desiredPos = Target.TransformPoint(desiredOffset);
            if (desiredPos.y < Target.position.y + 1.2f) desiredPos.y = Target.position.y + 1.2f;

            _followPos = Vector3.SmoothDamp(_followPos, desiredPos, ref _velocity, 1f / Mathf.Max(0.01f, FollowLag));

            // Keep the race chase camera out of solid scenery (walls, boulders, rocks, trees).
            Vector3 origin = Target.position + Vector3.up * LookAheadHeight;
            float allowedFraction = ComputeAllowedArmFraction(origin, _followPos);
            if (allowedFraction < _armFraction)
            {
                // Blocked: pull in immediately so the camera never sits inside scenery.
                _armFraction = allowedFraction;
            }
            else if (allowedFraction > _armFraction)
            {
                // Clear: ease back out smoothly.
                float ease = 1f - Mathf.Exp(-CollisionReturnSpeed * dt);
                _armFraction = Mathf.Lerp(_armFraction, allowedFraction, ease);
                if (allowedFraction - _armFraction < 0.001f) _armFraction = allowedFraction;
            }

            transform.position = Vector3.Lerp(origin, _followPos, _armFraction);

            Vector3 lookPoint = origin + Target.forward * (2f + speedFactor * 5f);
            Vector3 lookDir = lookPoint - transform.position;
            if (lookDir.sqrMagnitude > 0.0001f)
            {
                Quaternion desiredRot = Quaternion.LookRotation(lookDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, RotationLag * dt);
            }

            if (_shake > 0.001f)
            {
                transform.position += Random.insideUnitSphere * (_shake * 0.35f);
                transform.rotation = transform.rotation * Quaternion.Euler(Random.insideUnitSphere * (_shake * 2.2f));
                _shake = Mathf.MoveTowards(_shake, 0f, _shakeDecay * dt);
            }

            if (_cam != null)
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, BaseFov + speedFactor * SpeedFov, 3f * dt);
        }

        float ComputeAllowedArmFraction(Vector3 origin, Vector3 desiredPos)
        {
            Vector3 toCam = desiredPos - origin;
            float desiredDist = toCam.magnitude;
            if (desiredDist <= 0.001f) return 1f;

            Vector3 dir = toCam / desiredDist;
            int hitCount = Physics.SphereCastNonAlloc(
                origin, CollisionRadius, dir, _castHits, desiredDist, ~0, QueryTriggerInteraction.Ignore);

            float closestDist = desiredDist;
            bool blocked = false;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = _castHits[i];
                if (IsIgnoredSceneryHit(hit.collider, hit.rigidbody)) continue;

                if (hit.distance < closestDist)
                {
                    closestDist = hit.distance;
                    blocked = true;
                }
            }

            if (!blocked) return 1f;

            float minDist = Mathf.Min(MinCollisionDistance, desiredDist);
            float safeDist = Mathf.Clamp(closestDist - CollisionMargin, minDist, desiredDist);
            return Mathf.Clamp01(safeDist / desiredDist);
        }

        bool IsIgnoredSceneryHit(Collider col, Rigidbody rb)
        {
            if (col == null) return true;
            Transform t = col.transform;
            if (Target != null && (t == Target || t.IsChildOf(Target))) return true;
            if (rb != null && rb.TryGetComponent(out CarController _)) return true;
            if (col.TryGetComponent(out CarController _)) return true;
            return false;
        }

        void OrbitUpdate(float dt)
        {
            _orbitAngle += dt * 9f;
            float rad = _orbitAngle * Mathf.Deg2Rad;
            Vector3 pos = _orbitCenter + new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad)) * _orbitRadius + Vector3.up * _orbitHeight;
            transform.position = Vector3.Lerp(transform.position, pos, 2.5f * dt);
            Quaternion rot = Quaternion.LookRotation(_orbitCenter + Vector3.up * 1.2f - transform.position, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, rot, 2.5f * dt);
            if (_cam != null) _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, BaseFov, 2f * dt);
        }
    }
}
