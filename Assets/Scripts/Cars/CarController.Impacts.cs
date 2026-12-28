using UnityEngine;

namespace CartoonRacer
{
    public partial class CarController
    {
        float _slideTime, _slideDuration, _gripLoss;
        float Slide => _slideTime <= 0 ? 0 : Mathf.SmoothStep(0, 1, _slideTime / _slideDuration);
        float ImpactGrip => Mathf.Min(SlipperyTimer > 0 ? 0.35f : 1f, 1 - _gripLoss * Slide);

        // A single off-centre impulse. Yaw is in radians/s, scrub is the fraction
        // of road speed lost on contact. Never prescribe a heading or turn count.
        internal void BreakTraction(Vector3 incoming, float yaw, float seconds, float scrub,
            float loss = 0.88f, float lift = 0)
        {
            if (!Body || Body.isKinematic || ShieldActive || IsGhost || IsInManoeuvre) return;
            Vector3 up = GroundNormal.sqrMagnitude > .5f && IsGrounded ? GroundNormal : Vector3.up;
            Vector3 travel = Vector3.ProjectOnPlane(Body.linearVelocity, up);
            float speed = travel.magnitude;
            float pace = Mathf.InverseLerp(1, 26, speed);
            float side = Vector3.Dot(incoming.normalized, transform.right);
            float turn = Vector3.Dot(Body.angularVelocity, up) - LateralSpeed / Mathf.Max(5, speed);
            // A rear hit pushes the tail away from the source. For a centred
            // hit the existing turn, front wheel angle and road camber decide.
            float bias = turn + Input.Steer * .65f - side * 1.4f + Vector3.Dot(up, transform.right);
            float sign = Mathf.Sign(bias);
            float scale = Mathf.Clamp(UpgradeEffects.Knock > 0 ? UpgradeEffects.Knock : 1, .65f, 1.25f);
            float kick = sign * yaw * pace * Mathf.Lerp(.78f, 1, Mathf.Clamp01(Mathf.Abs(bias))) * scale;
            if (Vehicle == VehicleType.Tank) kick *= .55f;
            if (OwnsDynamics)
            {
                // Custom controllers handle yaw and balance themselves.
                if (loss > .75f) ApplySlippery(seconds);
                if (Vehicle == VehicleType.Plane) return;
                kick *= .42f;
                lift *= .35f;
            }
            else
            {
                _slideDuration = _slideTime = seconds;
                _gripLoss = loss;
                Body.AddTorque(up * kick, ForceMode.VelocityChange);
            }
            Vector3 shove = -travel * scrub - Vector3.ProjectOnPlane(transform.right, up) * (kick * .36f);
            Body.AddForce(shove + up * lift, ForceMode.VelocityChange);
            if (lift > 0)
            {
                RecordHitLocal(shove.normalized, .7f);
                OnCrash?.Invoke(.7f);
            }
        }

        // The driver can catch the tail. As traction returns, resist rotation
        // relative to the actual velocity, including deflections off barriers.
        void RecoverSlide(float dt)
        {
            if (_slideTime <= 0) return;
            float slide = Slide;
            _slideTime = Mathf.Max(0, _slideTime - dt);
            if (!IsGrounded || ForwardSpeed < 2) return;
            float error = Mathf.Atan2(LateralSpeed, ForwardSpeed);
            float yaw = Vector3.Dot(Body.angularVelocity, GroundNormal);
            float steer = ControlsEnabled && !Frozen ? Input.Steer : 0;
            float catchRate = Mathf.Lerp(2.8f, 1.35f, slide);
            float correction = catchRate * catchRate * error - 2 * catchRate * yaw;
            // Classic steering already damps angular velocity directly.
            if (!UseTyreModel) correction = 10 * error;
            Body.AddTorque(GroundNormal * ((correction + 4.5f * steer) * slide), ForceMode.Acceleration);
        }

        internal void FreezeOnImpact(Vector3 incoming)
        {
            BreakTraction(incoming, 2.35f, 3.3f, .14f, .94f);
            ApplyFreeze(.78f);
            ApplySlow(3.35f, .55f);
        }

        internal void TouchIce(Vector3 offset)
        {
            if (IcyUntil <= Time.time)
                BreakTraction(offset, 2.25f, 2f, .22f, .78f);
            IcyUntil = Time.time + .25f;
            if (SlowTimer <= 0 || SlowMultiplier >= .66f) ApplySlow(1.3f, .66f);
        }
    }
}
