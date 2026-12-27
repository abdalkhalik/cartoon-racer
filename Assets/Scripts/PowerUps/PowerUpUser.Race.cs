using System.Collections;
using UnityEngine;

namespace CartoonRacer
{
    public partial class PowerUpUser
    {
        internal bool OnRoad => _car && _car.TrackRef && RaceManager.Instance &&
            RaceManager.Instance.State == RaceState.Racing;
        internal CarController Car => _car;
        internal RacerProgress Progress => _progress;
        internal bool Warned => _pending != null;
        internal bool Protected => Time.time < _safeUntil;

        float _safeUntil;
        RaceAttack _pending;
        Transform _warning;
        RaceAttack _giant;
        bool _stole;

        internal static float RoadGap(WaypointTrack road, RacerProgress from, RacerProgress to)
        {
            float Position(RacerProgress r)
            {
                int i = r.RoadIndex;
                return road.DistanceAlong(i) + Vector3.Dot(r.transform.position - road.Point(i), road.Forward(i));
            }
            return Mathf.Repeat(Position(to) - Position(from), road.TotalLength);
        }

        CarController Ahead(float min, float max, bool attack)
        {
            CarController closest = null;
            foreach (var r in ActiveRacers())
            {
                if (!r || r == _progress || r.Finished || !r.Car || r.Car.TrackRef != _car.TrackRef) continue;
                float gap = RoadGap(_car.TrackRef, _progress, r);
                if (gap <= min || gap > max) continue;
                if (attack && (r.Car.IsGhost || r.GetComponent<PowerUpUser>().Busy)) continue;
                max = gap;
                closest = r.Car;
            }
            return closest;
        }

        internal bool Busy => Protected || Warned;
        bool CanPlaceFoam()
        {
            // Drop into a clear gap while a pursuer is reloading. Leave space
            // for the wall to form behind us without overlapping either hull.
            foreach (var r in ActiveRacers())
            {
                if (!r || r == _progress || r.Finished || r.Car.IsGhost || r.Car.ShieldActive) continue;
                float gap = RoadGap(_car.TrackRef, r, _progress);
                if (gap < 7 || gap > 21 || r.GetComponent<PowerUpUser>().Busy || r.Car.IsInManoeuvre) continue;
                var gun = r.GetComponent<TankGun>();
                if (!gun || gun.ReloadFraction < 0.2f || gun.ReloadFraction > 0.5f) continue;
                if (r.Car.ForwardSpeed > 7 && gap < 3 + r.Car.ForwardSpeed * 0.85f) return true;
            }
            return false;
        }

        bool CloseBehind(float range)
        {
            foreach (var r in ActiveRacers())
                if (r && r != _progress && !r.Finished && RoadGap(_car.TrackRef, r, _progress) < range
                    && !r.GetComponent<PowerUpUser>().Busy) return true;
            return false;
        }

        bool UseRacePower(PowerUpType type, bool forward)
        {
            if (!OnRoad) return false;
            if (type == PowerUpType.Ghost) _stole = false;
            if (type == PowerUpType.Shield || type == PowerUpType.Turbo ||
                type == PowerUpType.Ghost || type == PowerUpType.Magnet) return false;
            var shot = new RaceAttack(this, type);
            switch (type)
            {
                case PowerUpType.Giant:
                    _giant = shot;
                    return false;
                case PowerUpType.Rocket:
                    PowerUpEffects.FireRocket(_car, FindTargetAhead(120), race: shot);
                    AudioManager.Play(SfxId.Rocket, transform.position);
                    break;
                case PowerUpType.Tornado:
                    PowerUpEffects.FireTornado(_car, shot);
                    AudioManager.Play(SfxId.Shockwave, transform.position);
                    break;
                case PowerUpType.Freeze:
                    var target = FindTargetAhead();
                    if (target) target.GetComponent<PowerUpUser>().Warn(shot);
                    else shot.Miss("no-target");
                    AudioManager.Play(SfxId.Freeze, transform.position);
                    break;
                case PowerUpType.Shockwave:
                    RaceField.Wave(shot);
                    break;
                case PowerUpType.Teleport:
                    RaceField.Gate(shot);
                    PowerUpEffects.Teleport(_car, _progress);
                    AudioManager.Play(SfxId.Teleport, transform.position);
                    break;
                case PowerUpType.Banana:
                    for (int i = -1; i <= 1; i++) PowerUpEffects.DropTrap(_car, type, shot, i, forward);
                    AudioManager.Play(SfxId.Drop, transform.position);
                    break;
                case PowerUpType.Mine:
                    PowerUpEffects.DropMine(_car, shot);
                    AudioManager.Play(SfxId.Drop, transform.position);
                    break;
                case PowerUpType.Oil:
                case PowerUpType.Whirlpool:
                case PowerUpType.Thundercloud:
                case PowerUpType.FoamWall:
                    RaceField.Deploy(shot, _progress);
                    AudioManager.Play(SfxId.Drop, transform.position);
                    break;
                default: return false;
            }
            return true;
        }

        void FixedUpdate()
        {
            if (!OnRoad || _progress.Finished) return;
            _car.MagnetDraft = _car.MagnetTimer > 0 && Ahead(6, 40, false);
            if (!(_car.IsGhost && !_stole) && _car.GiantTimer <= 0) return;
            foreach (var r in ActiveRacers())
            {
                if (!r || r == _progress || r.Finished || r.Car.IsGhost) continue;
                var offset = transform.InverseTransformPoint(r.transform.position);
                float size = _car.GiantTimer > 0 ? 1.35f : 1;
                if (Mathf.Abs(offset.y) > 2.5f || Mathf.Abs(offset.z) > 4 * size || Mathf.Abs(offset.x) > 2.2f * size) continue;
                var other = r.GetComponent<PowerUpUser>();
                if (_car.IsGhost && !_stole && other.HasPower && !IsFull && !r.Car.IsInManoeuvre)
                {
                    if (r.Car.ConsumeShield() || !TryPickup(other.Held)) continue;
                    _stole = true;
                    other.SpendRound();
                    other.OnPowerChanged?.Invoke(other.Held);
                    other.OnChanged?.Invoke(other.Held, other._next);
                }
                if (_car.GiantTimer > 0 && _giant != null) other.Warn(_giant);
            }
        }

        internal void TakePaintHit(Vector3 incoming)
        {
            if (!OnRoad || _progress.Finished || Busy || _car.IsGhost || _car.IsInManoeuvre ||
                _car.Body.isKinematic || _car.ConsumeShield()) return;
            _safeUntil = Time.time + 2.5f;
            Vector3 lateral = Vector3.ProjectOnPlane(incoming, Vector3.up).normalized;
            if (lateral.sqrMagnitude < 0.01f) lateral = transform.forward;
            _car.ApplyKnock(lateral + Vector3.up * 0.25f, 6);
            _car.RaceSpin(0.9f, false);
            _car.ApplySlow(1.6f, 0.5f);
        }

        internal bool Warn(RaceAttack shot, float strength = 1)
        {
            if (shot.Owner == this || !OnRoad || _progress.Finished) return false;
            if (Busy || _car.IsGhost || _car.IsInManoeuvre)
            {
                shot.Miss(Busy ? "protected" : "evaded");
                return false;
            }
            if (!shot.Mark(this)) return false;
            _pending = shot;
            StartCoroutine(Resolve(shot, strength));
            return true;
        }

        IEnumerator Resolve(RaceAttack shot, float strength)
        {
            if (!_warning) _warning = RaceField.Ring(transform, 2.6f, new Color(1, 0.03f, 0.02f));
            _warning.gameObject.SetActive(true);
            AudioManager.Play(SfxId.CountdownBeep, transform.position);
            float start = Time.time;
            bool dodged = false;
            do
            {
                _warning.position = transform.position + Vector3.up * 0.12f;
                _warning.rotation = Quaternion.FromToRotation(Vector3.up, _car.GroundNormal);
                _warning.localScale = Vector3.one * (1 + 0.08f * Mathf.Sin(Time.time * 23));
                dodged |= _car.IsGhost || _car.IsInManoeuvre;
                yield return null;
            } while (Time.time - start < 0.8f && OnRoad && !shot.Cancelled);
            _warning.gameObject.SetActive(false);
            _pending = null;
            if (!OnRoad || !shot.Owner || _progress.Finished || shot.Cancelled) { shot.Miss("cancelled"); yield break; }
            if (dodged || _car.IsGhost || _car.IsInManoeuvre) { shot.Miss("evaded"); yield break; }
            if (_car.ConsumeShield()) { shot.Miss("shield"); yield break; }
            _safeUntil = Time.time + 2.5f;
            shot.Hit(this, Time.time - start);
            ApplyRaceHit(shot, strength);
            if (_car.IsPlayer || shot.Owner.Car.IsPlayer)
            {
                Haptics.Thump(0.55f);
                GameDirector.Instance.ShowRaceHit(shot.Owner.Progress, _progress, shot.Type);
            }
        }

        internal void ApplyRaceHit(RaceAttack shot, float strength)
        {
            switch (shot.Type)
            {
                case PowerUpType.Freeze:
                    _car.ApplyFreeze(1.5f);
                    PowerUpEffects.FreezeFlash(_car);
                    RaceField.Deploy(shot, _progress);
                    return;
                case PowerUpType.Tornado:
                    StartCoroutine(Lift());
                    return;
                case PowerUpType.Rocket:
                    _car.ApplySlow(2.95f * strength, 1 - 0.65f * strength);
                    _car.RaceSpin(1.2f * strength, true);
                    break;
                case PowerUpType.Banana:
                    _car.ApplySlow(3.15f, 0.45f);
                    _car.RaceSpin(1.4f, false);
                    break;
                case PowerUpType.Shockwave:
                    _car.ApplyKnock(Vector3.up + 0.25f * (transform.position - shot.Owner.transform.position).normalized, 6 * strength);
                    _car.RaceSpin(1.1f, false);
                    _car.ApplySlow(3.4f, 0.45f);
                    break;
                case PowerUpType.Mine: _car.ApplySlow(3.65f, 0.5f); break;
                case PowerUpType.Oil:
                    _car.ApplySlow(4.15f, 0.6f);
                    _car.ApplySlippery(3);
                    break;
                case PowerUpType.Giant:
                    _car.ApplySlow(3.5f, 0.5f);
                    _car.SquashedUntil = Time.time + 1.2f;
                    break;
                case PowerUpType.Thundercloud:
                    _car.ApplySlow(3.25f, 0.45f);
                    _car.ShakenUntil = Time.time + 1.5f;
                    break;
                case PowerUpType.Whirlpool:
                    _car.RaceSpin(1.2f, false);
                    _car.ApplySlow(3, 0.4f);
                    break;
                case PowerUpType.FoamWall: _car.ApplySlow(2.8f, 0.35f); break;
            }
            FX.Burst(transform.position + Vector3.up, DisplayColor(shot.Type), 26, 6, 0.5f, 0.7f);
        }

        IEnumerator Lift()
        {
            var road = _car.TrackRef;
            // Subtract the carry that would otherwise turn a 35 m setback into a three-second stop.
            float setback = Mathf.Clamp(35 - 0.82f * Mathf.Abs(_car.ForwardSpeed), 10, 35);
            int destination = RaceField.Offset(road, _progress.RoadIndex, -setback);
            var start = transform.position;
            var end = road.Point(destination) + Vector3.up * 1.1f;
            var rotation = Quaternion.LookRotation(road.Forward(destination));
            float speed = _car.Body.linearVelocity.magnitude * 0.4f;
            _car.Body.detectCollisions = false;
            _car.Body.isKinematic = true;
            for (float t = 0; t < 1 && OnRoad; t += Time.fixedDeltaTime / 1.3f)
            {
                _car.Body.MovePosition(Vector3.Lerp(start, end, t) + Vector3.up * (20 * t * (1 - t)));
                _car.Body.MoveRotation(rotation * Quaternion.Euler(0, 720 * t, 0));
                yield return new WaitForFixedUpdate();
            }
            if (!_car.Body) yield break;
            _car.Body.isKinematic = false;
            _car.Body.detectCollisions = true;
            _car.Teleport(end, rotation);
            // Forced backward travel isn't a stalled engine. Measure the next
            // movement window from the landing, and keep the plane's safe launch speed.
            _progress.StallAnchor = end;
            _progress.StalledTime = 0f;
            if (_car.Vehicle != VehicleType.Plane)
                _car.Body.linearVelocity = rotation * Vector3.forward * speed;
        }
    }
}
