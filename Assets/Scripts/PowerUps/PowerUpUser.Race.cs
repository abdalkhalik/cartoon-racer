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
            if (type >= PowerUpType.EMP) { FireGadget(shot); return true; }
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
                    if (target)
                    {
                        var victim = target.GetComponent<PowerUpUser>();
                        if (victim.Warn(shot)) StartCoroutine(ImpactFX.Charge(_car, victim, shot));
                    }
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

        // A pair of short-lived tracks, reused for later hits. Trail geometry
        // follows each rear tyre's ground contact instead of the car centre.
        TrailRenderer[] _filmTracks;
        PowerUpType _trackFilm;

        void LateUpdate()
        {
            UpdatePowerVisuals();
            var film = _car ? _car.TyreFilm : PowerUpType.None;
            if (film == PowerUpType.None && _trackFilm == PowerUpType.None) return;
            if (!_car || _car.Vehicle != VehicleType.Car) return;
            if (_filmTracks == null)
            {
                _filmTracks = new TrailRenderer[2];
                for (int i = 0; i < 2; i++)
                {
                    var track = Build.Empty("Tyre residue", transform).AddComponent<TrailRenderer>();
                    _filmTracks[i] = track;
                    track.emitting = false;
                    track.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    track.receiveShadows = false;
                    track.minVertexDistance = .16f;
                    track.alignment = LineAlignment.TransformZ;
                    track.textureMode = LineTextureMode.Tile;
                }
            }
            bool ice = film == PowerUpType.Freeze;
            for (int i = 0; i < 2; i++)
            {
                var track = _filmTracks[i];
                int wheel = i + 2;
                if (film == PowerUpType.None || !_car.WheelGrounded[wheel] || _car.SpeedKmh < 5)
                {
                    track.emitting = false;
                    continue;
                }
                var normal = _car.WheelNormal[wheel];
                var point = _car.WheelPoint[wheel] + normal * .14f;
                if (!track.emitting || _trackFilm != film || (track.transform.position - point).sqrMagnitude > 36)
                {
                    track.Clear();
                    track.time = ice ? .94f : .85f;
                    track.startWidth = ice ? .46f : .39f;
                    track.endWidth = ice ? .18f : .22f;
                    track.sharedMaterial = MatFactory.SkidMark(Texture2D.whiteTexture);
                    track.startColor = ice ? new Color(.58f,.94f,1,.93f) : new Color(.045f,.025f,.08f,.95f);
                    track.endColor = ice ? new Color(.34f,.83f,1,0) : new Color(.18f,.08f,.21f,0);
                }
                track.transform.SetPositionAndRotation(point, Quaternion.LookRotation(normal, transform.forward));
                track.emitting = true;
            }
            _trackFilm = film;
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
                var other = r.GetComponent<PowerUpUser>();
                if (_car.GiantTimer > 0 && _giant != null && !_giant.Marked(other)
                    && offset.z > 0 && offset.z < 15 && Mathf.Abs(offset.x) < 3.5f)
                    other.Approach(PowerUpType.Giant);
                float size = _car.GiantTimer > 0 ? 1.35f : 1;
                if (Mathf.Abs(offset.y) > 2.5f || Mathf.Abs(offset.z) > 4 * size || Mathf.Abs(offset.x) > 2.2f * size) continue;
                if (_car.IsGhost && !_stole && other.HasPower && !IsFull && !r.Car.IsInManoeuvre)
                {
                    if (r.Car.ConsumeShield())
                    {
                        ImpactFX.Deflect(r.Car, r.transform.position - transform.position);
                        _stole = true;
                        continue;
                    }
                    if (!TryPickup(PowerUpTable.Suited(other.Held, _car.Vehicle))) continue;
                    _stole = true;
                    StartCoroutine(ImpactFX.Transfer(r.Car, _car));
                    other.SpendRound();
                    other.OnPowerChanged?.Invoke(other.Held);
                    other.OnChanged?.Invoke(other.Held, other._next);
                }
                if (_car.GiantTimer > 0 && _giant != null)
                    other.TouchSurface(_giant, r.transform.position - transform.position);
            }
        }

        internal void TakePaintHit(Vector3 incoming)
        {
            if (!OnRoad || _progress.Finished || Busy || _car.IsGhost || _car.IsInManoeuvre ||
                _car.Body.isKinematic || _car.ConsumeShield()) return;
            // A paint shell bypasses the normal item toast. Count it only after shield and dodge checks.
            var race = RaceManager.Instance;
            if (race && race.Mode == RaceMode.Boss && race.Duel?.Rival == _progress)
                race.Duel.Hit(race.RaceTime);
            _safeUntil = Time.time + 2.5f;
            Vector3 lateral = Vector3.ProjectOnPlane(incoming, Vector3.up).normalized;
            if (lateral.sqrMagnitude < 0.01f) lateral = transform.forward;
            _car.ApplyKnock(lateral + Vector3.up * 0.25f, 6);
            _car.BreakTraction(lateral, 1.85f, 1.25f, .12f);
            _car.ApplySlow(1.6f, 0.5f);
        }

        // The approach cue is advisory only. Never reserve a hit on a prediction.
        float _approachUntil;
        PowerUpType _approaching;
        internal bool Charging(RaceAttack shot) => _pending == shot;
        internal PowerUpType Incoming => _pending != null ? _pending.Type :
            Time.time < _approachUntil ? _approaching : PowerUpType.None;
        internal PowerUpType LastImpact { get; private set; }
        internal float ImpactStart { get; private set; }

        internal void Approach(PowerUpType kind)
        {
            if (!_car.IsPlayer || Busy || _car.IsGhost || _car.IsInManoeuvre) return;
            if (Time.time >= _approachUntil) AudioManager.Play(SfxId.CountdownBeep, transform.position);
            _approachUntil = Time.time + .15f;
            _approaching = kind;
        }

        internal bool TouchSurface(RaceAttack shot, Vector3 delta, float strength = 1)
        {
            if (shot.Owner == this || shot.Cancelled || !shot.Owner || !OnRoad || _progress.Finished ||
                _car.Body.isKinematic || Busy || _car.IsGhost || _car.IsInManoeuvre || !shot.Mark(this)) return false;
            _approachUntil = 0;
            if (Block(shot, delta)) return false;
            // Resolve contact now. A delayed hit can land long after leaving the patch.
            LandHit(shot, strength, delta, 0);
            return true;
        }

        bool Block(RaceAttack shot, Vector3 delta)
        {
            if (!_car.ConsumeShield()) return false;
            ImpactFX.Deflect(_car, delta);
            shot.Miss("shield");
            return true;
        }

        // Only lock-on attacks have a reserved victim. Travelling hazards use Approach.
        internal bool Warn(RaceAttack shot)
        {
            if (shot.Owner == this || !OnRoad || _progress.Finished) return false;
            if (Busy || _car.IsGhost || _car.IsInManoeuvre)
            {
                shot.Miss(Busy ? "protected" : "evaded");
                return false;
            }
            if (!shot.Mark(this)) return false;
            _pending = shot;
            StartCoroutine(Resolve(shot));
            return true;
        }

        IEnumerator Resolve(RaceAttack shot)
        {
            if (!_warning) _warning = RaceField.Ring(transform, 2.6f, new Color(1, 0.03f, 0.02f));
            _warning.gameObject.SetActive(true);
            if (shot.WarnedAt < 0) // a relay switch goes on with the same warning
            {
                shot.WarnedAt = Time.time;
                AudioManager.Play(SfxId.CountdownBeep, transform.position);
            }
            float start = shot.WarnedAt;
            do
            {
                _warning.position = transform.position + Vector3.up * 0.12f;
                _warning.rotation = Quaternion.FromToRotation(Vector3.up, _car.GroundNormal);
                _warning.localScale = Vector3.one * (1 + 0.08f * Mathf.Sin(Time.time * 23));
                shot.Dodged |= _car.IsGhost || _car.IsInManoeuvre;
                yield return null;
            } while (Time.time - start < 0.8f && OnRoad && !shot.Cancelled);
            _warning.gameObject.SetActive(false);
            _pending = null;
            if (!OnRoad || !shot.Owner || _progress.Finished || shot.Cancelled) { shot.Miss("cancelled"); yield break; }
            if (shot.Dodged || _car.IsGhost || _car.IsInManoeuvre) { shot.Miss("evaded"); yield break; }
            Vector3 incoming = transform.position - shot.Owner.transform.position;
            if (shot.Type >= PowerUpType.EMP && !shot.Owner.InReach(this,shot.Type,true))
            { shot.Miss("escaped"); yield break; }
            if (Block(shot, incoming)) yield break;
            LandHit(shot, 1, incoming, Time.time - start);
        }

        void LandHit(RaceAttack shot, float strength, Vector3 incoming, float warning)
        {
            _safeUntil = Time.time + 2.5f;
            LastImpact = shot.Type;
            ImpactStart = Time.time;
            shot.Hit(this, warning);
            ApplyRaceHit(shot, strength, incoming);
            if (_car.IsPlayer || shot.Owner.Car.IsPlayer)
            {
                Haptics.Thump(0.55f);
                GameDirector.Instance.ShowRaceHit(shot.Owner.Progress, _progress, shot.Type);
            }
        }

        internal void ApplyRaceHit(RaceAttack shot, float strength, Vector3 incoming = default)
        {
            if (incoming == Vector3.zero) incoming = transform.position - shot.Owner.transform.position;
            if (shot.Type >= PowerUpType.EMP) { ReceiveGadget(shot,incoming); return; }
            switch (shot.Type)
            {
                case PowerUpType.Freeze:
                    _car.FreezeOnImpact(incoming);
                    PowerUpEffects.FreezeFlash(_car);
                    RaceField.Deploy(shot, _progress);
                    return;
                case PowerUpType.Tornado:
                    StartCoroutine(Lift(incoming));
                    return;
                case PowerUpType.Rocket:
                    _car.ApplySlow(2.86f * strength, 1 - 0.65f * strength);
                    _car.BreakTraction(incoming, 4.4f * strength, 2.05f * strength, .41f * strength, .95f, 4.45f * strength, shot.Type, strength);
                    ImpactFX.Skid(_car, incoming);
                    break;
                case PowerUpType.Banana:
                    PowerUpVFX.BananaPop(transform.position + Vector3.up * .3f);
                    ImpactFX.Skid(_car, incoming);
                    _car.ApplySlow(2.8f, .45f);
                    _car.BreakTraction(incoming, 4.8f, 1.5f, .34f, .97f, kind: shot.Type);
                    break;
                case PowerUpType.Shockwave:
                    _car.BreakTraction(incoming, 3.6f * strength, 1.85f, .34f * strength, .91f, 2.5f * strength, shot.Type, strength);
                    if (!_car.OwnsDynamics)
                        _car.Body.AddForce(Vector3.ProjectOnPlane(incoming, Vector3.up).normalized * (6.5f * strength), ForceMode.VelocityChange);
                    ImpactFX.Skid(_car, incoming);
                    _car.ApplySlow(3.4f, Mathf.Lerp(1, .42f, strength));
                    break;
                case PowerUpType.Mine:
                    _car.ApplySlow(3.32f * strength, Mathf.Lerp(1, .46f, strength));
                    _car.BreakTraction(incoming, 4.25f * strength, 2, .41f * strength, .94f, 5.75f * strength, shot.Type, strength);
                    ImpactFX.Skid(_car, incoming);
                    break;
                case PowerUpType.Oil:
                    _car.ApplySlow(4.15f, .53f);
                    _car.OilOnImpact(incoming);
                    break;
                case PowerUpType.Giant:
                    _car.ApplySlow(3.5f, 0.5f);
                    _car.BreakTraction(incoming, 2.15f, 1.7f, .53f, .68f, kind: shot.Type);
                    _car.SquashedUntil = Time.time + 1.2f;
                    PowerUpVFX.GiantThud(transform.position, Vector3.up, new Color(.48f,.38f,.25f));
                    break;
                case PowerUpType.Thundercloud:
                    _car.ApplySlow(3.25f, 0.45f);
                    _car.BreakTraction(incoming, 3.1f, 1.8f, .39f, .85f, kind: shot.Type);
                    _car.ShakenUntil = Time.time + 1.5f;
                    StartCoroutine(ImpactFX.Discharge(_car, transform.position - incoming + Vector3.up * 5));
                    break;
                case PowerUpType.Whirlpool:
                    _car.BreakTraction(incoming, 4.35f, 2.2f, .33f, .93f, kind: shot.Type);
                    _car.ApplySlow(3, 0.4f);
                    _car.CatchCurrent();
                    ImpactFX.Spray(_car);
                    break;
                case PowerUpType.FoamWall:
                    _car.ApplySlow(2.8f, 0.35f);
                    _car.BreakTraction(incoming, 2.5f, 1.5f, .53f, .73f, kind: shot.Type);
                    break;
            }
            FX.Burst(transform.position + Vector3.up, DisplayColor(shot.Type), 26, 6, 0.5f, 0.7f);
        }

        IEnumerator Lift(Vector3 incoming)
        {
            var road = _car.TrackRef;
            // Subtract the carry that would otherwise turn a 35 m setback into a three-second stop.
            float setback = Mathf.Clamp(35 - 0.82f * Mathf.Abs(_car.ForwardSpeed), 10, 35);
            int destination = RaceField.Offset(road, _progress.RoadIndex, -setback);
            var start = transform.position;
            var end = road.Point(destination) + Vector3.up * (1.1f + RaceField.Rise(road, destination));
            var rotation = Quaternion.LookRotation(road.Forward(destination));
            float speed = _car.Body.linearVelocity.magnitude * 0.4f;
            var drift = Vector3.ProjectOnPlane(_car.Body.linearVelocity, Vector3.up);
            var orbit = rotation * Vector3.right * Mathf.Clamp(incoming.magnitude, .65f, 1.9f);
            // The vortex carries the car to a safe section of road. Integrate
            // angular momentum separately so the entry angle and speed matter.
            float offset = Vector3.SignedAngle(rotation * Vector3.forward, transform.forward, Vector3.up);
            float side = Vector3.Dot(incoming, transform.right);
            float yaw = _car.Body.angularVelocity.y * Mathf.Rad2Deg -
                Mathf.Sign(side) * Mathf.Lerp(85, 420, Mathf.Clamp01(speed / 13));
            _car.Body.detectCollisions = false;
            _car.Body.isKinematic = true;
            for (float t = 0; t < 1 && OnRoad; t += Time.fixedDeltaTime / 1.3f)
            {
                float carry = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.23f, 1, t));
                var sweep = Quaternion.AngleAxis(390 * t, Vector3.up) * orbit;
                _car.Body.MovePosition(Vector3.Lerp(start, end, carry)
                    + (sweep + drift * .14f) * Mathf.Sin(t * Mathf.PI) + Vector3.up * (20 * t * (1 - t)));
                float rate = Mathf.Lerp(1.4f, 12, Mathf.SmoothStep(0, 1, t));
                yaw -= rate * (rate * offset + 2 * yaw) * Time.fixedDeltaTime;
                offset += yaw * Time.fixedDeltaTime;
                _car.Body.MoveRotation(rotation * Quaternion.AngleAxis(offset, Vector3.up));
                yield return new WaitForFixedUpdate();
            }
            if (!_car.Body) yield break;
            _car.Body.isKinematic = false;
            _car.Body.detectCollisions = true;
            // Preserve a little of the lateral entry motion through touchdown.
            // Keep a safe alignment on the road and never force an aircraft down.
            float lateral = Mathf.Clamp(Vector3.Dot(drift, rotation * Vector3.right) * .22f - side, -3, 3);
            float bank = _car.Vehicle == VehicleType.Car ? lateral * 1.8f : 0;
            _car.Teleport(end, rotation * Quaternion.Euler(0, 0, bank));
            PowerUpVFX.GiantThud(end - Vector3.up, Vector3.up, new Color(.46f,.4f,.32f), .75f);
            // Forced backward travel isn't a stalled engine. Measure the next
            // movement window from the landing, and keep the plane's safe launch speed.
            _progress.StallAnchor = end;
            _progress.StalledTime = 0f;
            if (_car.Vehicle != VehicleType.Plane)
            {
                _car.Body.linearVelocity = rotation * new Vector3(lateral, _car.Vehicle == VehicleType.Car ? -2.8f : 0, speed);
                _car.Disrupt(PowerUpType.Tornado, incoming);
            }
        }
    }
}
