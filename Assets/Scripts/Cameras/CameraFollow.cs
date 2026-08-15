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

        CarController _car;
        Camera _cam;
        float _shake;
        float _shakeDecay = 2.4f;
        Vector3 _velocity;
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
            _orbitCenter = center;
            _orbitRadius = radius;
            _orbitHeight = height;
        }

        public void SnapBehindTarget()
        {
            if (Target == null) return;
            transform.position = Target.TransformPoint(Offset);
            transform.rotation = Quaternion.LookRotation(Target.position + Vector3.up * LookAheadHeight - transform.position);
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

            float speedFactor = _car != null ? _car.SpeedFactor : 0f;
            float drift = _car != null && _car.IsDrifting ? _car.Input.Steer : 0f;

            // Pull the camera back and sideways when going fast or sliding.
            Vector3 desiredOffset = Offset;
            desiredOffset.z -= speedFactor * 1.8f;
            desiredOffset.x += drift * 1.6f;
            desiredOffset.y += speedFactor * 0.4f;

            Vector3 desiredPos = Target.TransformPoint(desiredOffset);

            // Never clip through the ground.
            RaycastHit hit;
            if (Physics.Raycast(Target.position + Vector3.up, (desiredPos - (Target.position + Vector3.up)).normalized,
                    out hit, Vector3.Distance(desiredPos, Target.position + Vector3.up), ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.rigidbody == null) desiredPos = hit.point + hit.normal * 0.5f;
            }
            if (desiredPos.y < Target.position.y + 1.2f) desiredPos.y = Target.position.y + 1.2f;

            transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref _velocity, 1f / Mathf.Max(0.01f, FollowLag));

            Vector3 lookPoint = Target.position + Vector3.up * LookAheadHeight + Target.forward * (2f + speedFactor * 5f);
            Quaternion desiredRot = Quaternion.LookRotation(lookPoint - transform.position, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, RotationLag * dt);

            if (_shake > 0.001f)
            {
                transform.position += Random.insideUnitSphere * (_shake * 0.35f);
                transform.rotation = transform.rotation * Quaternion.Euler(Random.insideUnitSphere * (_shake * 2.2f));
                _shake = Mathf.MoveTowards(_shake, 0f, _shakeDecay * dt);
            }

            if (_cam != null)
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, BaseFov + speedFactor * SpeedFov, 3f * dt);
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
