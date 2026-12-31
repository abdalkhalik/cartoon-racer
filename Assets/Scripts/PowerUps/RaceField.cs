using System.Collections;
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
        const float VortexRadius = 2.65f; // funnel at chassis height plus half a car
        float _age, _life, _length, _left, _right, _travel;
        Vector3 _launch, _landing;
        Transform _spin;
        ParticleSystem _smoke;
        CarController _target, _carried;
        const float ChargeSeconds = .35f;
        float _front, _lastFront;
        bool _released;
        bool _spent, _wallContact;
        HashSet<CarController> _passed;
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

        Mesh _strip;
        GameObject _flash;

        /// <summary>The driving surface at this point of the course.</summary>
        static Vector3 Ground(WaypointTrack road, int i, float side) => road.PointOffset(i, side) + Vector3.up * Rise(road, i);

        internal static float Rise(WaypointTrack road, int i)
        {
            BuiltTrack track = GameDirector.Instance ? GameDirector.Instance.Track : null;
            return track != null && track.Waypoints == road ? RelayCourse.DeckRise(track, i) : 0;
        }

        /// <summary>A relay racer goes on in another vehicle: what they fired stays theirs, and what chases them follows.</summary>
        internal static void Handover(PowerUpUser old, PowerUpUser next)
        {
            foreach (var f in Fields)
            {
                if (!f || f._spent) continue;
                f._shot.Handover(old, next);
                f.fire?.Handover(old, next);
                if (f._target == old.Car) f._target = next.Car;
                if (f._carried == old.Car) f._carried = null;
            }
        }

        void OnDestroy()
        {
            Fields.Remove(this);
            if (_strip != null) Build.SafeDestroy(_strip);
        }

        void End()
        {
            _spent = true;
            if (_smoke)
            {
                _smoke.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                _smoke.transform.SetParent(_road.transform, true);
                Destroy(_smoke.gameObject, 1);
            }
            Destroy(gameObject);
        }

        internal static Transform Ring(Transform parent, float radius, Color color)
        {
            var go = Build.Empty("Range", parent);
            var rim = Build.MeshObject("Segments",go.transform,PowerHardware.Sweep(),MatFactory.Glow(color,1.35f),false);
            rim.transform.localPosition=Vector3.up*.12f;
            rim.transform.localScale=Vector3.one*radius;
            rim.transform.localRotation=Quaternion.Euler(90,0,0);
            Build.NoShadowRecursive(rim);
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

        public static void Moving(GameObject go, RaceAttack shot, CarController target, Transform spin, ParticleSystem smoke = null)
        {
            var f = Create(shot, shot.Type == PowerUpType.Rocket ? 8 : 7, go);
            if (shot.Type == PowerUpType.Tornado)
                Ring(go.transform, VortexRadius, new Color(.3f, .88f, 1f));
            f._target = target;
            f._spin = spin;
            f._smoke = smoke;
            f._index = f._road.Wrap(f._index + 1);
        }

        public static void Peel(GameObject go, RaceAttack shot, int lane, bool forward)
        {
            var f = Create(shot, 14, go);
            f._index = Offset(f._road, f._index, forward ? 25 : -5);
            f._landing = Ground(f._road, f._index, lane * 3f) + Vector3.up * 0.18f;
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
            var f = Create(shot, ChargeSeconds + PowerUpVFX.WaveSeconds + .05f);
            f.transform.position = shot.Owner.transform.position;
            f._spin = Ring(f.transform, 2, new Color(.18f, .76f, 1f));
            AudioManager.Play(SfxId.Shockwave, f.transform.position);
        }

        // A barrier has a solid collider. Use the actual hull contact, including
        // grazing hits and shield blocks, instead of a timer based on road distance.
        void OnCollisionEnter(Collision collision)
        {
            if (!_foam || _spent || !collision.rigidbody || !Owner || !Owner.OnRoad) return;
            var user = collision.rigidbody.GetComponent<PowerUpUser>();
            if (!user || user == Owner || collision.contactCount == 0) return;
            var point = collision.GetContact(0).point;
            bool shield = user.Car.ShieldActive;
            if (!user.TouchSurface(_shot, user.transform.position - point))
            {
                if (shield && !user.Car.ShieldActive) _passed.Add(user.Car);
                return;
            }
            _wallContact = true;
            if (transform.childCount == 0) return;
            float x = transform.InverseTransformPoint(point).x / _foam.size.x + .5f;
            int j = Mathf.Clamp((int)(x * transform.childCount), 0, transform.childCount-1);
            StartCoroutine(Compress(transform.GetChild(j)));
            ImpactFX.Sparks(point, -transform.forward);
        }

        static IEnumerator Compress(Transform panel)
        {
            for (float t = 0; t < .6f && panel; t += Time.deltaTime)
            {
                float c = Mathf.SmoothStep(0,1,t/.1f) * Mathf.SmoothStep(0,1,(.6f-t)/.5f);
                panel.localScale = new Vector3(1,1-.04f*c,1-.65f*c);
                panel.localPosition = new Vector3(0,.08f*c,.36f*c);
                yield return null;
            }
            if (panel) { panel.localScale = Vector3.one; panel.localPosition = Vector3.zero; }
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

        internal static RaceField Deploy(RaceAttack shot, RacerProgress source)
        {
            var kind = shot.Type;
            var f = Create(shot, kind == PowerUpType.Oil ? 14 : kind == PowerUpType.Freeze ? 8 :
                kind == PowerUpType.FoamWall ? 5 : 10);
            var road = f._road;
            f._index = Offset(road, source.RoadIndex, kind == PowerUpType.Whirlpool ? -12 : -3);
            // Just after the switch to a boat that place is still under the pier.
            for (int i = 0; kind == PowerUpType.Whirlpool && i < road.Count && Rise(road, f._index) > 0; i++) f._index = road.Wrap(f._index + 1);
            f.transform.SetPositionAndRotation(road.Point(f._index), Quaternion.LookRotation(road.Forward(f._index)));
            switch (kind)
            {
                case PowerUpType.Whirlpool:
                    f.gameObject.AddComponent<WhirlpoolCurrent>().Shot = shot;
                    PowerSurfaces.Whirlpool(f.transform);
                    break;
                case PowerUpType.Thundercloud:
                    f.transform.position += Vector3.up * source.transform.position.y - Vector3.up * f.transform.position.y;
                    f._flash = PowerSurfaces.Storm(f.transform);
                    break;
                case PowerUpType.FoamWall:
                    var box = f.gameObject.AddComponent<BoxCollider>();
                    box.size = new Vector3(road.Width, 4, 1.6f);
                    box.center = Vector3.up * 2;
                    f._foam = box;
                    f._passed = new HashSet<CarController>();
                    foreach (var racer in PowerUpUser.ActiveRacers())
                    {
                        if (!racer || !racer.Car) continue;
                        f._hulls[racer.Car] = racer.Car.GetComponentsInChildren<Collider>();
                        f.FoamPass(racer.Car, racer == source || racer.Car.IsGhost);
                    }
                    PowerSurfaces.ImpactBarrier(f.transform, road.Width);
                    break;
                default: f.Strip(source); break;
            }
            return f;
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
            // One connected surface with UVs along the actual field instead of one box per road sample.
            var verts = new List<Vector3>();
            var uv = new List<Vector2>();
            var tris = new List<int>();
            void Row(int i,int next,float t,float distance)
            {
                Vector3 Point(float side) => transform.InverseTransformPoint(
                    Vector3.Lerp(Ground(_road,i,side), Ground(_road,next,side),t) + Vector3.up*.105f);
                int n=verts.Count;
                verts.Add(Point(_left));
                verts.Add(Point(_right));
                uv.Add(new Vector2(0,distance/_length));
                uv.Add(new Vector2(1,distance/_length));
                if(n==0) return;
                tris.Add(n-2); tris.Add(n-1); tris.Add(n);
                tris.Add(n-1); tris.Add(n+1); tris.Add(n);
            }
            Row(_index,_index,0,0);
            float remaining = _length;
            for(int i=_index; remaining>0 && i>_index-_road.Count;i--)
            {
                float mid=(_left+_right)*.5f;
                float len=Vector3.Distance(_road.PointOffset(i,mid),_road.PointOffset(i-1,mid));
                if(len<.01f) continue;
                float step=Mathf.Min(remaining,len);
                remaining-=step;
                Row(i,i-1,step/len,_length-remaining);
            }
            _strip = new Mesh { name = "Road film" };
            _strip.SetVertices(verts);
            _strip.SetUVs(0,uv);
            _strip.SetTriangles(tris,0);
            _strip.RecalculateNormals();
            var film = Build.MeshObject("Surface",transform,_strip,PowerSurfaces.Track(ice),false);
            Build.NoShadowRecursive(film);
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

        RaceAttack fire;
        internal static void LightOil(RaceAttack source)
        {
            // The strip reuses the road film footprint. A driver only burns while over the flames.
            var slick = Deploy(new RaceAttack(source.Owner, PowerUpType.Oil), source.Owner.Progress);
            slick.fire = source;
            slick._life = 5;
            float mid = (slick._left + slick._right)*.5f;
            for (int i = 0; i < 10; i++)
            {
                int k = Offset(slick._road, slick._index, -i*4);
                var at = Ground(slick._road,k,mid+(i%2==0?-1:1));
                FX.Flames(slick.transform,slick.transform.InverseTransformPoint(at),new Color(1,.24f,.03f)).Play();
            }
        }

        internal void TouchStrip(RacerProgress r, PowerUpUser user)
        {
            var car = r.Car;
            if (r == Owner.Progress || _spent || !Inside(r) || car.IsGhost || car.IsInManoeuvre ||
                car.ShieldActive || car.Body.isKinematic) return;
            if (fire != null)
            {
                if (_age >= .45f) user.TouchSurface(fire,r.transform.position-transform.position);
                else user.Approach(PowerUpType.Ignition);
                return;
            }
            if (Type == PowerUpType.Oil && _shot.Marked(user))
            {
                car.HoldFilm(Type);
                return;
            }
            if (user.Busy) return;
            Vector3 offset = r.transform.position - _road.PointOffset(r.RoadIndex, (_left + _right) * .5f);
            if (Type == PowerUpType.Freeze) car.TouchIce(offset);
            else if (user.TouchSurface(_shot, offset) && AutoShot.RaceAudit)
                Debug.Log($"CONTACT oil grip={car.TyreFilm == PowerUpType.Oil}");
        }

        bool Inside(RacerProgress r)
        {
            int i = r.RoadIndex;
            float gap = Mathf.Repeat(_road.DistanceAlong(_index) - _road.DistanceAlong(i), _road.TotalLength);
            if (gap > _length) return false;
            float x = Vector3.Dot(r.transform.position - _road.Point(i), _road.Right(i));
            return x >= _left && x <= _right;
        }

        internal static float TornadoRadius(float height) =>
            Mathf.Lerp(VortexRadius, 5.7f, Mathf.InverseLerp(2, 15, height));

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
                transform.position = Vector3.Lerp(Ground(_road, _index, side), Ground(_road, _index + 1, side),
                    _travel / Mathf.Max(0.01f, d)) + Vector3.up * (rocket ? 1.2f : 0.1f);
            }
            if (rocket && (transform.position - pos).sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(transform.position - pos);
        }

        void FixedUpdate()
        {
            if (_spent) return;
            if (!Owner || !Owner.OnRoad) { End(); return; }
            // Keep the visible funnel and its collision centre together during
            // capture. Resume along the course from the release point.
            if (_carried)
            {
                if (_carried.Body.isKinematic)
                {
                    var p = _carried.transform.position;
                    _index = _road.NearestIndex(p, _index);
                    p.y = _road.Point(_index).y + Rise(_road, _index) + .1f;
                    transform.position = Vector3.Lerp(transform.position, p, .48f);
                    _spin.Rotate(Vector3.up, 620 * Time.fixedDeltaTime);
                    _age += Time.fixedDeltaTime;
                    return;
                }
                _carried = null;
                _travel = 0;
                if (_shot.Count >= 3) { End(); return; }
            }
            Vector3 previous = transform.position;
            _age += Time.fixedDeltaTime;
            if (_flash)
            {
                float t = Mathf.Repeat(_age,1.35f);
                bool lit = t<.17f || (t>.29f && t<.38f);
                if (_flash.activeSelf != lit) _flash.SetActive(lit);
            }
            if (_age > _life) { if (_shot.Count == 0) _shot.Miss("expired"); End(); return; }
            switch (Type)
            {
                case PowerUpType.Whirlpool:
                    transform.Rotate(Vector3.up, 68 * Time.fixedDeltaTime);
                    return;
                case PowerUpType.Rocket:
                case PowerUpType.Tornado: Fly(Time.fixedDeltaTime); break;
                case PowerUpType.Mine:
                    _spin.gameObject.SetActive(_age >= 1 && Mathf.Repeat(_age, 0.43f) < 0.31f);
                    // Give an approaching player the cue even while the mine arms.
                    if (_age < 1)
                    {
                        var player = RaceManager.Instance.PlayerProgress;
                        if (player && player != Owner.Progress)
                        {
                            var toMine = transform.position - player.transform.position;
                            if (toMine.sqrMagnitude < 32*32 && Vector3.Dot(toMine, player.Car.Body.linearVelocity)>0
                                && Mathf.Abs(Vector3.Dot(toMine, player.transform.right)) < 5)
                                player.GetComponent<PowerUpUser>().Approach(Type);
                        }
                        return;
                    }
                    break;
                case PowerUpType.Banana:
                    float t = Mathf.Clamp01(_age / 0.45f);
                    if (_launch != _landing)
                        transform.position = Vector3.Lerp(_launch, _landing, t) + Vector3.up * (14 * t * (1 - t));
                    if (t < 1 && _launch != _landing) return;
                    break;
                case PowerUpType.Shockwave:
                    if (!_released)
                    {
                        transform.position = Owner.transform.position;
                        _spin.localScale = Vector3.one * Mathf.Lerp(1, .5f, _age / ChargeSeconds);
                        if (_age >= ChargeSeconds)
                        {
                            _released = true;
                            _spin.gameObject.SetActive(false);
                            PowerUpEffects.Shockwave(Owner.Car, 20, 0, true);
                            ClearRadius();
                        }
                    }
                    _lastFront = _front;
                    if (_released) _front = PowerUpVFX.WaveRadius(
                        (_age - ChargeSeconds) / PowerUpVFX.WaveSeconds, 20);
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
                    TouchStrip(r, user);
                    continue;
                }
                if (Type == PowerUpType.FoamWall)
                {
                    // Shielded tanks contact the wall once to consume the shield,
                    // then pass through for the rest of this wall's lifetime.
                    FoamPass(r.Car, user.Protected || r.Car.IsGhost || r.Car.IsInManoeuvre ||
                        _passed.Contains(r.Car));
                }
                if (_shot.Marked(user)) continue;
                if (r.Car.IsPlayer && dist < 42 && Type != PowerUpType.Teleport && Type != PowerUpType.Shockwave
                    && Type != PowerUpType.Tornado && Vector3.Dot(delta, r.Car.Body.linearVelocity -
                        (transform.position - previous) / Time.fixedDeltaTime) < 0
                    && Mathf.Abs(Vector3.Dot(delta, r.transform.right)) < (Type == PowerUpType.FoamWall ? _road.Width / 2 : 5))
                    user.Approach(Type);
                switch (Type)
                {
                    case PowerUpType.Teleport:
                        if (dist < 3.5f && _shot.Mark(user)) PowerUpEffects.Teleport(r.Car, r);
                        break;
                    case PowerUpType.Thundercloud:
                        if (dist < 12.5f) user.TouchSurface(_shot, delta);
                        break;
                    case PowerUpType.Shockwave:
                        if (dist <= 20 && !_released) user.Approach(Type);
                        if (_released && dist <= _front && dist >= _lastFront - 1.2f)
                            user.TouchSurface(_shot, delta, Mathf.Lerp(1, .7f, (dist - 14) / 6));
                        break;
                    case PowerUpType.Tornado:
                        // Include the wider upper cone for aircraft and high jumps.
                        if (delta.y < -1.5f || delta.y > 16) break;
                        float radius = TornadoRadius(delta.y);
                        Vector3 offsetXZ = Vector3.ProjectOnPlane(delta, Vector3.up);
                        if (offsetXZ.sqrMagnitude <= radius * radius)
                        {
                            if (user.TouchSurface(_shot, delta))
                            {
                                _carried = r.Car;
                                if (AutoShot.RaceAudit) Debug.Log($"CONTACT tornado distance={offsetXZ.magnitude:F3} radius={radius:F3} lifting={r.Car.Body.isKinematic}");
                                return;
                            }
                        }
                        else if (r.Car.IsPlayer)
                        {
                            Vector3 closing = Vector3.ProjectOnPlane((transform.position - previous) /
                                Time.fixedDeltaTime - r.Car.Body.linearVelocity, Vector3.up);
                            float eta = Vector3.Dot(offsetXZ, closing) / Mathf.Max(.01f, closing.sqrMagnitude);
                            if (eta > 0 && eta <= .85f && (offsetXZ - closing * eta).sqrMagnitude < (radius + .8f) * (radius + .8f))
                                user.Approach(Type);
                        }
                        if (_shot.Count >= 3) { End(); return; }
                        break;
                    case PowerUpType.Banana:
                        if (Vector3.ProjectOnPlane(delta, Vector3.up).sqrMagnitude <= 2.56f && Mathf.Abs(delta.y) < 2 && user.TouchSurface(_shot, delta))
                        { End(); return; }
                        break;
                    case PowerUpType.Mine:
                    case PowerUpType.Rocket:
                        bool rocket = Type == PowerUpType.Rocket;
                        if (dist > (rocket ? 2.2f : 4.5f) || r.Car.IsGhost) continue;
                        if (r.Car.IsInManoeuvre || user.Busy || r.Car.Body.isKinematic) continue;
                        bool landed = user.TouchSurface(_shot, delta);
                        if (!_shot.Marked(user)) continue;
                        if (landed)
                        {
                            foreach (var other in PowerUpUser.ActiveRacers())
                                if (other && other != r && other != Owner.Progress &&
                                    Vector3.Distance(other.transform.position, transform.position) < (rocket ? 5 : 7))
                                    other.GetComponent<PowerUpUser>().TouchSurface(_shot,
                                        other.transform.position - transform.position, rocket ? .5f : .8f);
                            Vector3 centre = transform.position + Vector3.up * (rocket ? 0 : .42f);
                            PowerUpVFX.Explosion(centre, rocket ? 1.52f : 2.08f);
                            if (!rocket) PowerUpVFX.GiantThud(centre, Vector3.up, new Color(.48f,.35f,.22f), 1.4f);
                            AudioManager.Play(SfxId.Explosion, centre);
                        }
                        End();
                        return;
                }
            }
            if (Type == PowerUpType.Shockwave && _front >= 20) End();
        }
    }
}
