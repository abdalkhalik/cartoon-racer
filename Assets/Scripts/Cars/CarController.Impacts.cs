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

        // Steering rack and driveline response. Each hit has an attack followed by
        // a smooth release. Read the driver's live input every step, even at peak loss.
        float _impactLeft, _impactDuration, _steerLoss, _driveLoss, _impactSide;
        PowerUpType _impactKind;
        float ImpactLoad => _impactLeft <= 0 ? 0 : Mathf.SmoothStep(0, 1, _impactLeft / (_impactDuration * .72f));
        float SideLoad => _impactSide * ImpactLoad * Mathf.Min(1, _steerLoss * 2);

        internal void Disrupt(PowerUpType type, Vector3 incoming, float strength = 1)
        {
            if (!Body || Body.isKinematic || IsGhost || IsInManoeuvre || ShieldActive) return;
            // Seconds, maximum loss of steering authority, extra loss of engine power.
            (float seconds, float steering, float engine) = type switch
            {
                PowerUpType.Rocket => (1.85f, .62f, .8f),
                PowerUpType.Mine => (1.7f, .65f, .75f),
                PowerUpType.Shockwave => (1.48f, .59f, .52f),
                PowerUpType.Banana => (1.32f, .48f, .48f),
                PowerUpType.Freeze => (2.95f, .8f, .52f),
                PowerUpType.Giant => (2.05f, .68f, .75f),
                PowerUpType.Tornado => (1.1f, .48f, .5f),
                PowerUpType.Whirlpool => (1.85f, .53f, .58f),
                PowerUpType.Thundercloud => (1.65f, .58f, .75f),
                PowerUpType.FoamWall => (1.55f, .55f, .72f),
                PowerUpType.EMP => (2.15f,.28f,.85f),
                PowerUpType.Grapple => (1.1f,.39f,.45f),
                PowerUpType.Pulse => (1.42f,.52f,.38f),
                PowerUpType.Smoke => (1.75f,.28f,.12f),
                PowerUpType.Gravity => (1.7f,.44f,.63f),
                PowerUpType.Ignition => (1.42f,.45f,.54f),
                PowerUpType.WaterCannon => (1.32f,.57f,.42f),
                PowerUpType.Arrow => (.85f, .39f, .53f),
                PowerUpType.SwordGuard => (.75f, .35f, .45f),
                PowerUpType.GuidedMissile => (1.6f, .58f, .76f),
                PowerUpType.Bullets => (.26f, .16f, .22f),
                _ => (0f, 0f, 0f)
            };
            float force = Mathf.Clamp01(strength);
            if (seconds <= 0 || force <= 0 || _steerLoss * ImpactLoad > steering * force) return;
            _impactKind = type;
            _impactLeft = _impactDuration = seconds * Mathf.Lerp(.55f, 1, force);
            _steerLoss = steering * force;
            _driveLoss = engine * force;
            Vector3 offset = Vector3.ProjectOnPlane(incoming, Vector3.up);
            _impactSide = Mathf.Clamp(Vector3.Dot(offset, transform.right) / Mathf.Max(1, offset.magnitude), -1, 1);
        }

        float ImpactSteer(float steer)
        {
            if (Splashed > 0 && !IsPlayer)
                steer = Mathf.Clamp(.62f * steer + .24f * Mathf.Sin(6 * Splashed), -1, 1);
            if (_impactLeft <= 0) return steer;
            float loss = _steerLoss * ImpactLoad;
            // Preserve control at low speed, especially tank pivots. Let the driver
            // catch a sliding rear axle. On ice the front tyres slide as well.
            if (Vehicle != VehicleType.Plane)
            {
                loss *= Mathf.InverseLerp(1, 7, Mathf.Abs(ForwardSpeed));
                if (Vehicle == VehicleType.Car && _impactKind != PowerUpType.Freeze && steer * LateralSpeed > 0)
                    loss *= Mathf.Lerp(1, .34f, Mathf.InverseLerp(.5f, 5, Mathf.Abs(LateralSpeed)));
            }
            return steer * (1 - loss);
        }

        // Fragments and blades can catch a vehicle repeatedly. Leave time to
        // regain control between kicks without altering battle damage or shields.
        internal void WeaponHit(PowerUpType kind, Vector3 incoming)
        {
            if (!Body || Body.isKinematic || ShieldActive || IsGhost || IsInManoeuvre || _impactLeft > 0) return;
            bool bullet = kind == PowerUpType.Bullets;
            bool arrow = kind == PowerUpType.Arrow;
            BreakTraction(incoming, bullet ? .48f : arrow ? 1.48f : 1.85f, bullet ? .24f : .8f,
                bullet ? .065f : arrow ? .25f : .2f, bullet ? .26f : .72f, kind: kind);
        }

        // A single off-centre impulse. Yaw is in radians/s, scrub is the fraction
        // of road speed lost on contact. Never prescribe a heading or turn count.
        internal void BreakTraction(Vector3 incoming, float yaw, float seconds, float scrub,
            float loss = 0.88f, float lift = 0, PowerUpType kind = PowerUpType.None, float strength = 1)
        {
            if (!Body || Body.isKinematic || ShieldActive || IsGhost || IsInManoeuvre) return;
            if (kind != PowerUpType.None) Disrupt(kind, incoming, strength);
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
            if (kind != PowerUpType.None)
            {
                // Use the contact side continuously. A straight hit through the
                // centre of a level, straight-running vehicle produces no yaw.
                float offset = Vector3.Dot(Vector3.ProjectOnPlane(incoming, up), transform.right);
                float lever = Mathf.Clamp(offset / 1.05f, -1, 1);
                float load = Mathf.Clamp(turn * .42f + Input.Steer * .38f - lever * 1.05f, -1, 1);
                kick = load * yaw * Mathf.Sqrt(pace) * scale;
                if (kind == PowerUpType.Shockwave) kick *= .8f;
                // A square blow spends more energy slowing the chassis. Side
                // strikes spend more of it disturbing the direction of travel.
                if (kind == PowerUpType.Rocket || kind == PowerUpType.Mine)
                    scrub += .1f * (1 - Mathf.Abs(lever)) * strength;
            }
            if (Vehicle == VehicleType.Tank) kick *= kind == PowerUpType.FoamWall ? .67f : .55f;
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
                Vector3 torque = up * kick;
                if (Vehicle == VehicleType.Car && IsGrounded && kind != PowerUpType.None)
                {
                    // Upward force at the back lifts the tail. Corner hits also
                    // unload one wheel. Keep existing banking and ramp launches safe.
                    float pitch = Mathf.Clamp(Vector3.Dot(incoming, transform.forward), -1, 1);
                    float roll = Mathf.Clamp(Vector3.Dot(incoming, transform.right), -1, 1);
                    float tilt = Mathf.Min(1.45f, lift * .25f + .32f) * pace;
                    torque += (transform.right * pitch - transform.forward * roll) * tilt;
                }
                Body.AddTorque(torque, ForceMode.VelocityChange);
            }
            Vector3 shove = -travel * scrub - Vector3.ProjectOnPlane(transform.right, up) * (kick * .36f);
            Body.AddForce(shove + up * lift, ForceMode.VelocityChange);
            if (lift > 0)
            {
                RecordHitLocal(shove.normalized, .7f);
                Crumple(shove.normalized,.7f);
                OnCrash?.Invoke(.7f);
            }
        }

        // The driver can catch the tail. As traction returns, resist rotation
        // relative to the actual velocity, including deflections off barriers.
        void RecoverSlide(float dt)
        {
            if (_impactLeft > 0) _impactLeft = Mathf.Max(0, _impactLeft - dt);
            if (_filmTime > 0) _filmTime = Mathf.Max(0, _filmTime - dt);
            if (_slideTime <= 0) return;
            float slide = Slide;
            _slideTime = Mathf.Max(0, _slideTime - dt);
            if (!IsGrounded || ForwardSpeed < 2) return;
            float error = Mathf.Atan2(LateralSpeed, ForwardSpeed);
            float yaw = Vector3.Dot(Body.angularVelocity, GroundNormal);
            float steer = ControlsEnabled && !Frozen ? ImpactSteer(Input.Steer) : 0;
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
            if (_impactLeft > 0 && TyreFilm == PowerUpType.None && _impactKind == PowerUpType.Banana)
            {
                // A peel unweights one rear wheel. Keep the front available to catch it.
                bool loaded = (i == 2 ? 1 : -1) * _impactSide > 0;
                float weight = i < 2 ? .35f : loaded ? 0 : .17f;
                grip = Mathf.Lerp(grip, 1, weight * ImpactLoad);
            }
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
            if (Machine == MachineId.Snowmobile) return;
            BreakTraction(incoming, 1.85f, 3.85f, .42f, .97f, kind: PowerUpType.Freeze);
            CoatTyres(PowerUpType.Freeze, 3.85f);
            // All four tyres lose bite, but steering and braking remain live.
            ApplySlow(3.7f, .52f);
        }

        internal void TouchIce(Vector3 offset)
        {
            if (Machine == MachineId.Snowmobile) return;
            if (IcyUntil <= Time.time && TyreFilm != PowerUpType.Freeze)
            {
                BreakTraction(offset, 1.65f, 2.85f, .26f, .95f, kind: PowerUpType.Freeze);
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
