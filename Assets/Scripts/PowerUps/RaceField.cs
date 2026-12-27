using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    // Race-only effects live under the track and are removed with it, even on restart.
    public sealed class RaceField : MonoBehaviour
    {
        static readonly List<RaceField> Fields = new List<RaceField>();
        RaceAttack _shot;
        WaypointTrack _road;
        int _index;
        float _age, _life, _length, _left, _right, _travel;
        Vector3 _launch, _landing;
        Transform _spin;
        CarController _target;
        bool _spent, _wallContact;
        BoxCollider _foam;
        readonly Dictionary<CarController, Collider[]> _hulls = new Dictionary<CarController, Collider[]>();
        PowerUpType Type => _shot.Type;
        PowerUpUser Owner => _shot.Owner;

        static RaceField Create(RaceAttack shot, float life, GameObject go = null)
        {
            if (!go) go = new GameObject(shot.Type.ToString());
            var f = go.AddComponent<RaceField>();
            f._shot = shot;
            f._road = shot.Owner.Car.TrackRef;
            f._index = shot.Owner.Progress.RoadIndex;
            f._life = life;
            f.transform.SetParent(f._road.transform, true);
            Fields.Add(f);
            return f;
        }

        void OnDestroy() => Fields.Remove(this);

        void End()
        {
            _spent = true;
            Destroy(gameObject);
        }

        internal static Transform Ring(Transform parent, float radius, Color color)
        {
            var go = new GameObject("Ring");
            go.transform.SetParent(parent, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = 48;
            line.widthMultiplier = 0.21f;
            line.sharedMaterial = MatFactory.Glow(color, 1.8f);
            for (int i = 0; i < 48; i++)
            {
                float a = i * Mathf.PI / 24;
                line.SetPosition(i, new Vector3(radius * Mathf.Cos(a), 0.12f, radius * Mathf.Sin(a)));
            }
            return go.transform;
        }

        internal static int Offset(WaypointTrack road, int index, float meters)
        {
            int sign = meters < 0 ? -1 : 1;
            float left = Mathf.Abs(meters);
            for (int i = 0; i < road.Count; i++)
            {
                float d = Vector3.Distance(road.Point(index), road.Point(index + sign));
                if (left < d * 0.5f) break;
                index += sign;
                left -= d;
            }
            return road.Wrap(index);
        }

        public static void Moving(GameObject go, RaceAttack shot, CarController target, Transform spin)
        {
            var f = Create(shot, shot.Type == PowerUpType.Rocket ? 8 : 7, go);
            f._target = target;
            f._spin = spin;
            f._index = f._road.Wrap(f._index + 1);
        }

        public static void Peel(GameObject go, RaceAttack shot, int lane, bool forward)
        {
            var f = Create(shot, 14, go);
            f._index = Offset(f._road, f._index, forward ? 25 : -5);
            f._landing = f._road.PointOffset(f._index, lane * 3f) + Vector3.up * 0.18f;
            f._launch = forward ? shot.Owner.transform.position + Vector3.up : f._landing;
            f.transform.position = f._launch;
            f.transform.localScale *= 1.3f;
        }

        public static void Mine(GameObject go, RaceAttack shot)
        {
            var f = Create(shot, 16, go);
            f._spin = Ring(go.transform, 4.5f, new Color(1, 0.22f, 0.05f));
        }

        public static void Gate(RaceAttack shot)
        {
            var f = Create(shot, 1.5f);
            f.transform.SetPositionAndRotation(shot.Owner.transform.position, shot.Owner.transform.rotation);
            var ring = Ring(f.transform, 3.2f, Color.cyan);
            ring.localPosition = Vector3.up * 2;
            ring.localRotation = Quaternion.Euler(90, 0, 0);
        }

        public static void Wave(RaceAttack shot)
        {
            var f = Create(shot, 0.85f);
            f.transform.position = shot.Owner.transform.position;
            f._spin = Ring(f.transform, 2, new Color(0.8f, 0.36f, 1));
            AudioManager.Play(SfxId.Shockwave, f.transform.position);
        }

        void ClearRadius()
        {
            foreach (var f in Fields)
            {
                if (!f || f == this || (transform.position - f.transform.position).sqrMagnitude > 400) continue;
                switch (f.Type)
                {
                    case PowerUpType.Banana:
                    case PowerUpType.Oil:
                    case PowerUpType.Mine:
                    case PowerUpType.Rocket:
                        f._shot.Miss("cleared");
                        f.End();
                        break;
                }
            }
            foreach (var c in Physics.OverlapSphere(transform.position, 20, ~0, QueryTriggerInteraction.Collide))
            {
                if (c.TryGetComponent<BreakableBarrier>(out var crate)) crate.ClearByWave();
                if (c.TryGetComponent<FallingObject>(out var drop))
                {
                    FX.Burst(c.transform.position, drop.WoodColor, 18, 6, 0.5f, 0.7f);
                    Destroy(drop.gameObject);
                }
            }
        }

        internal static void Deploy(RaceAttack shot, RacerProgress source)
        {
            var kind = shot.Type;
            var f = Create(shot, kind == PowerUpType.Oil ? 14 : kind == PowerUpType.Freeze ? 8 :
                kind == PowerUpType.FoamWall ? 5 : 10);
            var road = f._road;
            f._index = Offset(road, source.RoadIndex, kind == PowerUpType.Whirlpool ? -12 : -3);
            f.transform.SetPositionAndRotation(road.Point(f._index), Quaternion.LookRotation(road.Forward(f._index)));
            switch (kind)
            {
                case PowerUpType.Whirlpool:
                    f.gameObject.AddComponent<WhirlpoolCurrent>().Shot = shot;
                    for (int i = 0; i < 6; i++)
                    {
                        var ring = Ring(f.transform, 14 - i * 2, i % 2 == 0 ? Color.cyan : Color.blue);
                        ring.localPosition = Vector3.up * (0.22f + 0.05f * i) + Vector3.right * (i % 2);
                    }
                    break;
                case PowerUpType.Thundercloud:
                    f.transform.position += Vector3.up * source.transform.position.y - Vector3.up * f.transform.position.y;
                    for (int i = -3; i <= 3; i++)
                    {
                        Build.Part("Cloud", PrimitiveType.Sphere, f.transform, new Vector3(3 * i, 4 + i % 2, 0),
                            new Vector3(7, 4, 6), MatFactory.Solid(new Color(0.35f, 0.32f, 0.58f)));
                        Build.Part("Flash", PrimitiveType.Cube, f.transform, new Vector3(i * 3, 1, 0),
                            new Vector3(0.25f, 3.4f, 0.25f), MatFactory.Glow(Color.yellow, 2), new Vector3(0, 0, -24));
                    }
                    break;
                case PowerUpType.FoamWall:
                    var box = f.gameObject.AddComponent<BoxCollider>();
                    box.size = new Vector3(road.Width, 4, 1.6f);
                    box.center = Vector3.up * 2;
                    f._foam = box;
                    foreach (var racer in PowerUpUser.ActiveRacers())
                    {
                        if (!racer || !racer.Car) continue;
                        f._hulls[racer.Car] = racer.Car.GetComponentsInChildren<Collider>();
                        f.FoamPass(racer.Car, racer == source || racer.Car.IsGhost || racer.Car.ShieldActive);
                    }
                    for (int i = 0; i < 3; i++)
                        Build.Part("Foam", PrimitiveType.Cube, f.transform, Vector3.up * (0.65f + i * 1.24f),
                            new Vector3(road.Width, 1.26f, 1.4f), MatFactory.Solid(i == 1 ? Color.white : Color.cyan));
                    break;
                default: f.Strip(source); break;
            }
        }

        void FoamPass(CarController car, bool allow)
        {
            if (!_hulls.TryGetValue(car, out var hull)) return;
            foreach (var c in hull)
                if (c && !c.isTrigger && c.enabled && Physics.GetIgnoreCollision(_foam, c) != allow)
                    Physics.IgnoreCollision(_foam, c, allow);
        }

        internal static bool PaintCrossesWall(Vector3 from, Vector3 displacement)
        {
            // Kinematic shots may move farther than a panel is thick between
            // physics ticks. Check the swept segment as well as trigger events.
            if (displacement.sqrMagnitude < 0.000001f) return false;
            var ray = new Ray(from, displacement.normalized);
            foreach (var f in Fields)
            {
                if (!f || f._spent || !f._foam) continue;
                if (f._foam.Raycast(ray, out _, displacement.magnitude + 0.42f)) return f.OpenFoam();
            }
            return false;
        }

        public bool OpenFoam()
        {
            if (Type != PowerUpType.FoamWall || _spent) return false;
            FX.Burst(transform.position + Vector3.up, Color.cyan, 25, 8, 0.6f, 1);
            _shot.Cancelled = !_wallContact;
            _shot.Miss("paint");
            End();
            return true;
        }

        void Strip(RacerProgress source)
        {
            bool ice = Type == PowerUpType.Freeze;
            _length = ice ? 45 : 40;
            float half = _road.Width * 0.5f;
            float width = ice ? _road.Width * 0.6f : Mathf.Min(_road.Width * 0.75f, _road.Width - 3.5f);
            _left = ice ? -width / 2 : Vector3.Dot(source.transform.position - transform.position,
                _road.Right(_index)) < 0 ? -half : half - width;
            _right = _left + width;
            var mat = MatFactory.Solid(ice ? new Color(0.52f, 0.91f, 1) : new Color(0.08f, 0.045f, 0.14f), 0.96f);
            float remaining = _length;
            for (int i = _index; remaining > 0 && i > _index - _road.Count; --i)
            {
                float center = (_left + _right) / 2;
                var a = _road.PointOffset(i, center);
                var b = _road.PointOffset(i - 1, center);
                float len = Mathf.Min(remaining, Vector3.Distance(a, b));
                if (len < 0.01f) continue;
                var dir = (b - a).normalized;
                var tile = Build.Part("Strip", PrimitiveType.Cube, transform, Vector3.zero, new Vector3(width, 0.07f, len + 0.42f), mat);
                tile.transform.SetPositionAndRotation(a + dir * (len / 2) + Vector3.up * 0.055f, Quaternion.LookRotation(dir));
                if (ice)
                {
                    foreach (float side in new[] { _left, _right })
                    {
                        var shard = Build.Part("Crystal", PrimitiveType.Cube, transform, Vector3.zero,
                            new Vector3(0.38f, 1.2f, 0.38f), MatFactory.Glow(Color.cyan, 1.3f), new Vector3(15, 30, 20));
                        shard.transform.position = _road.PointOffset(i, side) + Vector3.up * 0.32f;
                    }
                }
                remaining -= len;
            }
        }

        public static float LaneCost(CarController car, WaypointTrack road, int index, float lateral)
        {
            foreach (var f in Fields)
            {
                if (!f || f._road != road || f.Type != PowerUpType.Oil || !f.Owner || f.Owner.Car == car || f._spent) continue;
                float gap = Mathf.Repeat(road.DistanceAlong(f._index) - road.DistanceAlong(index), road.TotalLength);
                if (gap > f._length + 42 || lateral < f._left - 0.7f || lateral > f._right + 0.7f) continue;
                var ai = car.GetComponent<AICarController>();
                return ai && ai.DriftSkill >= 0.55f ? 12 : 0.15f;
            }
            return 0;
        }

        bool Inside(RacerProgress r)
        {
            int i = r.RoadIndex;
            float gap = Mathf.Repeat(_road.DistanceAlong(_index) - _road.DistanceAlong(i), _road.TotalLength);
            if (gap > _length) return false;
            float x = Vector3.Dot(r.transform.position - _road.Point(i), _road.Right(i));
            return x >= _left && x <= _right;
        }

        void Fly(float dt)
        {
            bool rocket = Type == PowerUpType.Rocket;
            if (_spin) _spin.Rotate(rocket ? Vector3.forward : Vector3.up, 550 * dt);
            float step = (rocket ? Mathf.Max(46, (_target ? _target.SpeedKmh / 3.6f : 0) + 14) : 40) * dt;
            var pos = transform.position;
            var goal = _target ? _target.transform.position + Vector3.up * 0.8f : pos;
            bool plane = Owner.Car.Vehicle == VehicleType.Plane;
            bool direct = _target && (plane || ((goal - pos).sqrMagnitude < 625 &&
                (!Physics.Linecast(pos, goal, out var hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                || hit.rigidbody == _target.Body)));
            if (direct)
            {
                transform.position = Vector3.MoveTowards(pos, goal, step);
                _index = _road.NearestIndex(transform.position, _index);
            }
            else
            {
                _travel += step;
                float d = Vector3.Distance(_road.Point(_index), _road.Point(_index + 1));
                for (int i = 0; i < _road.Count && _travel >= d; i++)
                {
                    _travel -= d;
                    _index = _road.Wrap(_index + 1);
                    d = Vector3.Distance(_road.Point(_index), _road.Point(_index + 1));
                }
                float side = rocket ? 0 : Mathf.Sin(3 * _age) * 1.45f;
                transform.position = Vector3.Lerp(_road.PointOffset(_index, side), _road.PointOffset(_index + 1, side),
                    _travel / Mathf.Max(0.01f, d)) + Vector3.up * (rocket ? 1.2f : 0.1f);
            }
            if (rocket && (transform.position - pos).sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(transform.position - pos);
        }

        void FixedUpdate()
        {
            if (_spent) return;
            if (!Owner || !Owner.OnRoad) { End(); return; }
            _age += Time.fixedDeltaTime;
            if (_age > _life) { if (_shot.Count == 0) _shot.Miss("expired"); End(); return; }
            switch (Type)
            {
                case PowerUpType.Whirlpool:
                    transform.Rotate(Vector3.up, 150 * Time.fixedDeltaTime);
                    return;
                case PowerUpType.Rocket:
                case PowerUpType.Tornado: Fly(Time.fixedDeltaTime); break;
                case PowerUpType.Mine:
                    _spin.gameObject.SetActive(_age >= 1 && Mathf.Repeat(_age, 0.43f) < 0.31f);
                    if (_age < 1) return;
                    break;
                case PowerUpType.Banana:
                    float t = Mathf.Clamp01(_age / 0.45f);
                    if (_launch != _landing)
                        transform.position = Vector3.Lerp(_launch, _landing, t) + Vector3.up * (14 * t * (1 - t));
                    if (t < 1 && _launch != _landing) return;
                    break;
                case PowerUpType.Shockwave:
                    transform.position = Owner.transform.position;
                    _spin.localScale = Vector3.one * Mathf.Lerp(1, 10, _age / 0.35f);
                    if (_age >= 0.35f)
                    {
                        PowerUpEffects.Shockwave(Owner.Car, 20, 0, true);
                        ClearRadius();
                        End();
                    }
                    break;
            }
            foreach (var r in PowerUpUser.ActiveRacers())
            {
                if (!r || r == Owner.Progress || r.Finished || !r.Car) continue;
                var user = r.GetComponent<PowerUpUser>();
                Vector3 delta = r.transform.position - transform.position;
                float dist = delta.magnitude;
                if (Type == PowerUpType.Oil || Type == PowerUpType.Freeze)
                {
                    if (!Inside(r) || r.Car.IsGhost || r.Car.IsInManoeuvre || r.Car.ShieldActive) continue;
                    if (Type == PowerUpType.Freeze) r.Car.IcyUntil = Time.time + 0.06f;
                    else if (_shot.Marked(user) && r.Car.SlipperyTimer > 0) r.Car.ApplySlippery(3);
                    else user.Warn(_shot);
                    continue;
                }
                if (Type == PowerUpType.FoamWall)
                {
                    FoamPass(r.Car, user.Protected || r.Car.IsGhost || r.Car.IsInManoeuvre || r.Car.ShieldActive);
                    float ahead = Vector3.Dot(-delta, transform.forward);
                    if (ahead >= -1 && ahead <= 3.5f && _shot.Marked(user)) _wallContact = true;
                    if (ahead >= -1 && ahead <= Mathf.Max(6, r.Car.ForwardSpeed * 0.9f)
                        && Mathf.Abs(Vector3.Dot(delta, transform.right)) <= _road.Width / 2) user.Warn(_shot);
                    continue;
                }
                if (_shot.Marked(user)) continue;
                switch (Type)
                {
                    case PowerUpType.Teleport:
                        if (dist < 3.5f && _shot.Mark(user)) PowerUpEffects.Teleport(r.Car, r);
                        break;
                    case PowerUpType.Thundercloud:
                        if (dist < 12.5f) user.Warn(_shot);
                        break;
                    case PowerUpType.Shockwave:
                        if (dist <= 20) user.Warn(_shot, Mathf.Lerp(1, 0.7f, (dist - 14) / 6));
                        break;
                    case PowerUpType.Tornado:
                        if (delta.y >= -2 && delta.y <= 15 && Vector3.ProjectOnPlane(delta, Vector3.up).sqrMagnitude < 16)
                            user.Warn(_shot);
                        if (_shot.Count >= 3) { End(); return; }
                        break;
                    case PowerUpType.Banana:
                        if (Vector3.ProjectOnPlane(delta, Vector3.up).sqrMagnitude <= 2.56f && Mathf.Abs(delta.y) < 2 && user.Warn(_shot))
                        { End(); return; }
                        break;
                    case PowerUpType.Mine:
                    case PowerUpType.Rocket:
                        bool rocket = Type == PowerUpType.Rocket;
                        if (dist > (rocket ? 2.2f : 4.5f) || r.Car.IsGhost) continue;
                        user.Warn(_shot);
                        foreach (var other in PowerUpUser.ActiveRacers())
                            if (other && other != r && other != Owner.Progress &&
                                Vector3.Distance(other.transform.position, transform.position) < (rocket ? 5 : 7))
                                other.GetComponent<PowerUpUser>().Warn(_shot, rocket ? 0.5f : 1);
                        FX.Burst(transform.position, new Color(1, 0.42f, 0.08f), 32, 8, 0.55f, 0.85f);
                        End();
                        return;
                }
            }
        }
    }
}
