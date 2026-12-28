using UnityEngine;

namespace CartoonRacer
{
    public partial class CarController
    {
        float _slideTime, _slideDuration, _gripLoss;
        PowerUpType _film;
        float _filmTime, _filmDuration;
        internal PowerUpType TyreFilm => _filmTime > 0 ? _film : PowerUpType.None;
        internal float FilmRemaining => _filmTime <= 0 ? 0 : _filmTime / _filmDuration;
        // Keep the loss of grip while coated. Blend back during the final second.
        float FilmWeight => Mathf.SmoothStep(0, 1, _filmTime);
        float Slide => _slideTime <= 0 ? 0 : Mathf.Max(FilmWeight,
            Mathf.SmoothStep(0, 1, _slideTime / _slideDuration));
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
            if (_filmTime > 0) _filmTime = Mathf.Max(0, _filmTime - dt);
            if (_slideTime <= 0) return;
            float slide = Slide;
            _slideTime = Mathf.Max(0, _slideTime - dt);
            if (!IsGrounded || ForwardSpeed < 2) return;
            float error = Mathf.Atan2(LateralSpeed, ForwardSpeed);
            float yaw = Vector3.Dot(Body.angularVelocity, GroundNormal);
            float steer = ControlsEnabled && !Frozen ? Input.Steer : 0;
            float catchRate = Mathf.Lerp(2.8f, 1.35f, slide);
            // Oil lets the rear step out. Ice offers little turn-in at either axle.
            bool ice = TyreFilm == PowerUpType.Freeze;
            float film = FilmWeight;
            catchRate = Mathf.Lerp(catchRate, ice ? 1.05f : 1.16f, film);
            float correction = catchRate * catchRate * error - 2 * catchRate * yaw;
            // Classic steering already damps angular velocity directly.
            if (!UseTyreModel) correction = Mathf.Lerp(10, 5, film) * error;
            Body.AddTorque(GroundNormal * ((correction + Mathf.Lerp(4.5f, ice ? 1.25f : 4f, film) * steer) * slide), ForceMode.Acceleration);
        }

        // Ice affects all four tyres. On oil the front tyres still have some
        // authority to catch a sliding rear axle.
        float WheelImpactGrip(int i)
        {
            float grip = ImpactGrip;
            return i < 2 && TyreFilm == PowerUpType.Oil ? Mathf.Lerp(grip, .24f, FilmWeight) : grip;
        }

        void CoatTyres(PowerUpType kind, float duration)
        {
            _film = kind;
            _filmTime = _filmDuration = duration;
        }

        internal void OilOnImpact(Vector3 offset)
        {
            BreakTraction(offset, 3.85f, 3.05f, .28f, .95f);
            CoatTyres(PowerUpType.Oil, 3.05f);
        }

        internal void FreezeOnImpact(Vector3 incoming)
        {
            BreakTraction(incoming, 1.55f, 3.85f, .18f, .95f);
            CoatTyres(PowerUpType.Freeze, 3.85f);
            ApplyFreeze(.36f);
            ApplySlow(3.7f, .52f);
        }

        internal void TouchIce(Vector3 offset)
        {
            if (IcyUntil <= Time.time && TyreFilm != PowerUpType.Freeze)
            {
                BreakTraction(offset, 1.65f, 2.85f, .19f, .94f);
                CoatTyres(PowerUpType.Freeze, 2.85f);
            }
            IcyUntil = Time.time + .2f;
            HoldFilm(PowerUpType.Freeze);
        }

        internal void HoldFilm(PowerUpType kind)
        {
            if (TyreFilm != kind) return;
            float tail = kind == PowerUpType.Freeze ? 2.1f : 1.35f;
            _filmTime = Mathf.Max(_filmTime, tail);
            if (!OwnsDynamics) _slideTime = Mathf.Max(_slideTime, tail);
            else ApplySlippery(tail);
            if (kind == PowerUpType.Freeze && (SlowTimer <= 0 || SlowMultiplier >= .64f))
                ApplySlow(1.55f, .64f);
        }
    }
}
