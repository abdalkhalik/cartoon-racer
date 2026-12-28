using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>World events use the race clock. Decorations are non-solid, with effects
    /// sampled in road space so they cannot trap a driver or act on another road.</summary>
    public sealed class CourseEvents : MonoBehaviour
    {
        enum Event { None, Jump, Hops, Wave, Tree, Cart, Wind, Corn, Tide, Ford, Lava, Snow, Dust, Lights }

        Event _kind;
        BuiltTrack _track;
        WaypointTrack _road;
        Transform[] _props;
        GameObject _cover;
        Transform _foam;
        internal bool LowTide => _cover != null && !_cover.activeSelf;

        internal void ResetWorld()
        {
            _lap = LapMask = TriggerMask = Steps = Choices = 0;
            _lapStart = 0;
            _caught = false;
            if (_cover)
            {
                _cover.SetActive(true);
                _cover.transform.position = Vector3.up*.16f;
                _foam.gameObject.SetActive(false);
            }
            if (_weather) _weather.gameObject.SetActive(false);
            if (_kind == Event.Lights && _track.Definition.StreetLights)
                _track.Definition.StreetLights.SetActive(true);
            if (_kind == Event.Lava) _props[0].position = Vector3.up*-.32f;
        }
        Transform _weather;
        float _lapStart;
        bool _caught;
        const int ForkSpan = 16;
        int _lap;
        internal int[] Signs { get; private set; }
        internal string Caption { get; private set; }
        internal bool Friendly => _kind == Event.Jump || _kind == Event.Hops || Fork;
        bool Fork => _kind == Event.Corn || _kind == Event.Tide || _kind == Event.Ford;
        internal int Steps { get; private set; }
        internal int Choices { get; private set; }
        internal int LapMask { get; private set; }
        internal int TriggerMask { get; private set; }

        // Sample indices on the authored 3 m paths. Jump landings use straight sections.
        internal static void BuildFor(BuiltTrack track)
        {
            Event kind;
            int[] sites;
            string label;
            switch (track.Definition.Name)
            {
                case "Red Mesa": kind = Event.Jump; sites = new[] { 788 }; label = "LEAP"; break;
                case "Tigris Riverside": kind = Event.Hops; sites = new[] { 99, 439 }; label = "HOP"; break;
                case "Thunder Bay": kind = Event.Wave; sites = new[] { 68, 194, 536 }; label = "WAVE"; break;
                case "Sky Meadow": kind = Event.Wind; sites = new[] { 79, 406 }; label = "GUST"; break;
                case "Pine Hollow": kind = Event.Tree; sites = new[] { 190, 523 }; label = "TREE"; break;
                case "Deep Delve": kind = Event.Cart; sites = new[] { 104, 433 }; label = "CART"; break;
                case "Harvest Fields": kind = Event.Corn; sites = new[] { 153 }; label = "CORN"; break;
                case "Candy Bay": kind = Event.Tide; sites = new[] { 533 }; label = "TIDE"; break;
                case "Palm Cove": kind = Event.Tide; sites = new[] { 597 }; label = "TIDE"; break;
                case "Croc Creek": kind = Event.Ford; sites = new[] { 369 }; label = "FORK"; break;
                case "Ember Ridge": kind = Event.Lava; sites = new[] { 237 }; label = "LAVA"; break;
                case "Frost Peak": kind = Event.Snow; sites = new int[0]; label = "SNOW"; break;
                case "Sun Dunes": kind = Event.Dust; sites = new int[0]; label = "SAND"; break;
                case "Neon Downtown": kind = Event.Lights; sites = new int[0]; label = "NIGHT"; break;
                default: return;
            }
            var e = track.Root.gameObject.AddComponent<CourseEvents>();
            e._track = track;
            e._road = track.Waypoints;
            e._kind = kind;
            e.Signs = sites;
            e.Caption = label;
            e.CreateVisuals();
        }

        // Bias the planner ahead of the exposed sand. Airboats can skim the bank.
        internal float TideLine(int waypoint, float target, float safeHalf, CarController car)
        {
            if (_kind != Event.Tide || car.Machine == MachineId.Airboat) return target;
            int distance = Signs[0] - waypoint;
            if (distance > ForkSpan + 23 || distance < -ForkSpan) return target;
            float blend = Mathf.InverseLerp(ForkSpan+23,ForkSpan+2,distance)
                * Mathf.InverseLerp(-ForkSpan,-ForkSpan+6,distance);
            bool inside = car.Vehicle.IsWater() != LowTide;
            return Mathf.Lerp(target,safeHalf*(inside ? -.48f : .48f),blend*.84f);
        }

        internal bool Reserved(int i)
        {
            foreach (int center in Signs)
                if (Mathf.Abs(center - i) <= (Fork ? ForkSpan + 4 : 10)) return true;
            return false;
        }

        Transform Anchor(string label, int i)
        {
            var root = Build.Empty(label, transform, _road.Point(i)).transform;
            root.rotation = Quaternion.LookRotation(_road.Forward(i));
            return root;
        }

        static void Box(Transform root, Vector3 at, Vector3 size, Material mat, float tilt = 0)
        {
            Build.Part("Panel", PrimitiveType.Cube, root, at, size, mat, Vector3.right * tilt);
        }

        void CreateVisuals()
        {
            var def = _track.Definition;
            float half = _road.Width * .5f;
            var warm = MatFactory.Glow(new Color(1f, .45f, .07f), 1.6f);
            var ice = MatFactory.Glow(new Color(.55f, .94f, 1f), 1.35f);
            var wood = MatFactory.Solid(new Color(.45f, .24f, .12f));
            var steel = MatFactory.Solid(new Color(.19f, .23f, .29f));
            _props = new Transform[Signs.Length];
            for (int j = 0; j < Signs.Length; j++)
            {
                int i = Signs[j];
                var p = _props[j] = Anchor(Caption, i);
                switch (_kind)
                {
                    case Event.Tree:
                        p.position -= _road.Right(i) * (half + .7f);
                        Build.Part("Falling timber", PrimitiveType.Cylinder, p, Vector3.up * 3.4f,
                            new Vector3(.72f, 3.4f, .72f), wood);
                        var pine = MatFactory.Solid(new Color(.1f, .42f, .19f));
                        for (int k = 0; k < 3; k++)
                            Build.Part("Needles", PrimitiveType.Sphere, p, Vector3.up * (5 + k),
                                new Vector3(2.5f - k * .6f, 2f, 2.5f - k * .6f), pine);
                        break;
                    case Event.Cart:
                        var rails = Anchor("Rails", i);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            Box(rails, Vector3.forward * side + Vector3.up * .07f, new Vector3(half * 2, .06f, .2f), steel);
                            for (int k = -1; k <= 1; k += 2)
                                Build.Part("Wheel", PrimitiveType.Cylinder, p, new Vector3(k * .85f, .42f, side),
                                    new Vector3(.8f, .16f, .8f), steel, Vector3.right * 90);
                        }
                        Box(p, Vector3.up * 1.2f, new Vector3(3f, 1.4f, 2.2f), wood);
                        Box(p, Vector3.up * 1.75f, new Vector3(3.1f, .2f, 2.3f), warm);
                        Build.Part("Ore", PrimitiveType.Sphere, p, Vector3.up * 1.88f, new Vector3(2.8f, 1f, 2f), steel);
                        break;
                    case Event.Jump:
                    case Event.Hops:
                        float height = _kind == Event.Jump ? .85f : .42f;
                        Box(p, Vector3.up * (height * .5f) - Vector3.forward * 2, new Vector3(10, .14f, 4.1f),
                            wood, -Mathf.Atan(height / 4) * Mathf.Rad2Deg);
                        Box(p, Vector3.up * height, new Vector3(10, .1f, .28f), warm);
                        if (_kind == Event.Hops)
                            for (int side = -1; side <= 1; side += 2)
                                Box(p, new Vector3(side * (half + .5f), .6f, 2), new Vector3(.3f, 1.3f, 14), wood);
                        break;
                    case Event.Wave:
                        Build.Part("Breaker", PrimitiveType.Sphere, p, Vector3.zero,
                            new Vector3(half * 1.8f, 1.7f, 5f), MatFactory.Solid(new Color(.08f, .6f, .83f)));
                        Box(p, Vector3.up * .77f, new Vector3(half * 1.35f, .15f, .48f), ice);
                        break;
                    case Event.Wind:
                        for (int k = 0; k < 4; k++)
                            Box(p, new Vector3(0, 3 + k * 1.5f, k * 4 - 6), new Vector3(3, .1f, .14f), ice);
                        break;
                    case Event.Lava:
                        p.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                        Strip(p, i, 18, -half - 1f, -half + 1.75f, warm);
                        Strip(p, i, 18, half - 1.75f, half + 1f, warm);
                        p.position = Vector3.down * .32f;
                        break;
                    default:
                        BuildFork(p, i);
                        break;
                }
            }

            if (_kind == Event.Snow || _kind == Event.Dust)
            {
                bool snow = _kind == Event.Snow;
                _weather = Build.Empty(Caption, transform).transform;
                var haze = MatFactory.Glass(snow ? new Color(.85f,.95f,1f) : new Color(.98f,.63f,.24f), snow ? .78f : .27f);
                for (int k = 0; k < 9; k++)
                    Build.Part("Billow", PrimitiveType.Sphere, _weather,
                        new Vector3((k % 3 - 1) * half * .62f, 1 + k / 3, (k / 3) * 5),
                        new Vector3(half, 5 + k % 3, 7), haze);
                _weather.gameObject.SetActive(false);
            }
            if (_kind == Event.Lights && def.StreetLights == null)
            {
                var lights = def.StreetLights = Build.Empty("Street fixtures", transform);
                for (int i = 6; i < _road.Count; i += 20)
                {
                    Vector3 post = _road.Point(i) + _road.Right(i) * ((i % 40 == 6 ? 1 : -1) * (half + 2.8f));
                    Box(transform, post + Vector3.up * 3, new Vector3(.18f, 6, .18f), steel);
                    Box(lights.transform, post + Vector3.up * 6, new Vector3(1.5f,.4f,1.5f), warm);
                }
                StaticBatchingUtility.Combine(lights);
            }
        }

        void Strip(Transform root, int index, int span, float left, float right, Material mat)
        {
            var points = new List<Vector3>();
            var rights = new List<Vector3>();
            for (int k = index - span; k <= index + span; k++)
            {
                points.Add(_road.Point(k));
                rights.Add(_road.Right(k));
            }
            Build.MeshObject("Lane", root, TrackBuilder.OpenRibbon(points, rights, left, right, .085f, 5), mat, false);
        }

        // The alternate line hugs the inside of a long left bend. Both branches stay
        // inside the guardrails and the original gate span. The outer lane stays dry.
        void BuildFork(Transform p, int i)
        {
            p.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            float half = _road.Width * .5f;
            var sand = MatFactory.Solid(new Color(.96f, .74f, .39f));
            var river = MatFactory.Solid(new Color(.12f, .59f, .79f), .85f);
            var crop = MatFactory.Solid(new Color(.61f, .73f, .17f));
            var line = MatFactory.Glow(new Color(1f, .87f, .24f), 1.4f);
            Strip(p, i, ForkSpan, -half, -.25f, _kind == Event.Ford ? river : sand);
            Strip(p, i, ForkSpan, -.25f, .05f, line);
            if (_kind == Event.Tide)
            {
                _cover = Build.Empty("High tide", transform, Vector3.up * .16f);
                Strip(_cover.transform, i, ForkSpan, -half, -.25f, river);
                _foam = Build.Empty("Foam line",transform).transform;
                var surf = MatFactory.Glow(new Color(.74f,.94f,.96f),1.1f);
                var buoy = MatFactory.Solid(new Color(1,.36f,.04f));
                for (int k=-ForkSpan; k<=ForkSpan; ++k)
                {
                    int m = i+k;
                    var marker = Build.Empty("Shore", _foam, _road.Point(m)).transform;
                    marker.rotation = Quaternion.LookRotation(_road.Forward(m));
                    Box(marker,new Vector3(-.58f,.24f,0),new Vector3(.44f,.22f,2.85f),surf);
                    if (k%4 != 0) continue;
                    Box(marker,new Vector3(-.58f,.62f,0),new Vector3(.38f,.93f,.38f),buoy);
                    Box(marker,new Vector3(-.58f,1.12f,0),new Vector3(.41f,.19f,.41f),surf);
                }
                StaticBatchingUtility.Combine(_foam.gameObject);
                _foam.gameObject.SetActive(false);
            }
            for (int k = -ForkSpan + 2; k < ForkSpan; k += 3)
            {
                int m = i + k;
                Box(p, _road.Point(m) + Vector3.up * .3f, new Vector3(.28f, .55f, .28f), line);
                if (_kind == Event.Corn)
                    for (int s = 0; s < 4; s++)
                    {
                        var stem = _road.Point(m) - _road.Right(m) * (half - .4f - s * 1.6f);
                        Box(p, stem + Vector3.up * .62f, new Vector3(.16f, 1.3f, .16f), crop, 10);
                        Box(p, stem + Vector3.up * 1.3f, new Vector3(.25f,.34f,.2f), sand, 10);
                    }
            }
            StaticBatchingUtility.Combine(p.gameObject);
        }

        // Exercise both branches with the same local waypoint search and gate
        // rule used by RaceManager, independently of the AI's racing line.
        internal int CheckBranches()
        {
            if (!Fork) return 0;
            int a = Signs[0] - ForkSpan, b = Signs[0] + ForkSpan;
            float inner = 0, outer = 0;
            for (int side = -1; side <= 1; side += 2)
            {
                int last = a - 1, gates = 0, expected = 0;
                Vector3 prev = _road.Point(last);
                foreach (var cp in _track.Checkpoints)
                    if (cp.WaypointIndex >= a && cp.WaypointIndex <= b + 1) expected++;
                for (int i = a; i <= b + 1; i++)
                {
                    float fade = Mathf.Clamp01(Mathf.Min(i - a + 1, b + 1 - i) * .2f);
                    Vector3 v = _road.Point(i) + _road.Right(i) * (side * _road.Width * .25f * fade);
                    int next = _road.NearestIndex(v, last, RacerProgress.Reach);
                    if (next < last || next > last + 2) throw new System.InvalidOperationException("Discontinuous fork");
                    foreach (var cp in _track.Checkpoints)
                        if (RaceManager.CameBy(_road, last, next - last, cp.WaypointIndex)) gates++;
                    if (side < 0) inner += Vector3.Distance(v, prev);
                    else outer += Vector3.Distance(v, prev);
                    last = next;
                    prev = v;
                }
                if (last != b + 1 || gates != expected) throw new System.InvalidOperationException("Missed fork gate");
            }
            if (inner >= outer) throw new System.InvalidOperationException("Inside route is longer");
            return 2;
        }

        void FixedUpdate()
        {
            var race = RaceManager.Instance;
            if (race == null || race.Track != _track || race.State != RaceState.Racing) return;
            int lap = _track.World?.Stage ?? 1;
            RacerProgress last = null;
            foreach (var r in race.Racers)
            {
                if (r == null) continue;
                if (!r.Finished && (last == null || r.Position > last.Position)) last = r;
            }
            if (last == null) return;
            float now = race.RaceTime;
            if (lap != _lap)
            {
                _lap = lap;
                _lapStart = now;
                LapMask |= 1 << (lap - 1);
                if (_kind == Event.Lights)
                {
                    _track.Definition.StreetLights.SetActive(lap != 2);
                    if (!_track.Definition.StreetLights.activeSelf) TriggerMask |= 1;
                }
                if (_cover && lap == 2) _foam.gameObject.SetActive(true);
                if (_kind == Event.Lava)
                {
                    _props[0].position = Vector3.up * (-.32f + (lap - 1) * .51f);
                    if (lap >= 2) TriggerMask |= 1;
                }
            }

            if (_cover && lap >= 2 && _cover.activeSelf)
            {
                float ebb = Mathf.SmoothStep(0,1,(now-_lapStart)/2.4f);
                _cover.transform.position = Vector3.up * Mathf.Lerp(.16f,-.12f,ebb);
                if (ebb >= 1f)
                {
                    _cover.SetActive(false);
                    TriggerMask |= 1;
                }
            }
            if (_kind == Event.Lights) return;
            if (_kind == Event.Snow || _kind == Event.Dust)
            {
                if (lap == (_track.World?.Stages ?? race.TotalLaps)) Weather(race, last, now - _lapStart);
                return;
            }
            for (int j = 0; j < Signs.Length; j++)
            {
                int center = Signs[j];
                float phase = Mathf.Repeat(now * .15f + j * .43f, 1f);
                float lateral = 0;
                var p = _props[j];
                switch (_kind)
                {
                    case Event.Tree:
                        float fall = Mathf.SmoothStep(0,1, (phase - .18f) * 6f) * Mathf.SmoothStep(0,1,(.83f - phase) * 5f);
                        p.rotation = Quaternion.LookRotation(_road.Forward(center)) * Quaternion.Euler(0,0,-86f * fall);
                        if (fall < .92f) continue;
                        break;
                    case Event.Cart:
                        lateral = Mathf.Cos(phase * 2 * Mathf.PI) * (_road.Width * .5f + 2f);
                        p.position = _road.Point(center) + _road.Right(center) * lateral;
                        break;
                    case Event.Wind:
                        p.position = _road.Point(center) + _road.Right(center) * (Mathf.Repeat(now * 8, 18) - 9) * (j == 0 ? 1 : -1);
                        break;
                    case Event.Wave:
                        p.position = _road.Point(center) + Vector3.up * (.15f + .22f * Mathf.Sin(now * 2 + j));
                        break;
                }
                if (_kind != Event.Tide && _kind != Event.Lava) TriggerMask |= 1 << j;
                foreach (var r in race.Racers)
                {
                    if (r == null || r.Finished || r.RoadIndex < 0 || r.Car == null || r.Car.Frozen || r.Car.Body.isKinematic) continue;
                    int delta = r.RoadIndex - center;
                    if (Mathf.Abs(delta) > 18) continue;
                    float side = Vector3.Dot(r.transform.position - _road.Point(r.RoadIndex), _road.Right(r.RoadIndex));
                    if (Act(r, delta, side, lateral, j)) Steps++;
                }
            }
        }

        bool Act(RacerProgress racer, int delta, float side, float cart, int j)
        {
            var car = racer.Car;
            int dist = Mathf.Abs(delta);
            if (Fork)
            {
                if (dist > ForkSpan || side > -.25f) return false;
                if (car.LandAirboat && (_kind == Event.Ford || _kind == Event.Tide))
                {
                    if (_kind == Event.Ford || !LowTide) car.EnterFord();
                    Choices++;
                    return true;
                }
                if (_kind == Event.Tide && (car.Vehicle.IsWater() ? !LowTide : LowTide)) { Choices++; return true; }
                if (car.IsGhost) return false;
                if (_kind == Event.Tide && car.Machine == MachineId.Airboat)
                {
                    car.EnterSandBank();
                    return true;
                }
                if (_kind == Event.Tide) car.ApplySlow(.25f, .52f);
                else if (car.SpeedKmh > 22f) car.Body.AddForce(-_road.Forward(racer.RoadIndex) * (_kind == Event.Corn ? 3f : 2f), ForceMode.Acceleration);
                return true;
            }
            switch (_kind)
            {
                case Event.Jump:
                case Event.Hops:
                case Event.Wave:
                    if (delta != 0 || car.SpeedKmh < 25 || Mathf.Abs(side) > (_kind == Event.Wave ? 9 : 5)) return false;
                    float vy = car.Body.linearVelocity.y;
                    if (vy > 2f) return false;
                    float speed = _kind == Event.Jump ? 6.4f : _kind == Event.Wave ? 4.4f : 3.7f;
                    car.Body.AddForce(Vector3.up * (speed - vy), ForceMode.VelocityChange);
                    break;
                case Event.Wind:
                    if (dist > 9) return false;
                    car.Body.AddForce(_road.Right(racer.RoadIndex) * (j == 0 ? 1.9f : -1.9f), ForceMode.Acceleration);
                    break;
                case Event.Lava:
                    if (_lap < 2 || Mathf.Abs(side) < _road.Width * .5f - 1.75f || car.IsGhost || !car.IsGrounded) return false;
                    car.ApplySlow(.35f, .8f);
                    break;
                case Event.Tree:
                    if (dist > 1 || side > 1.6f || car.IsGhost || !car.IsGrounded) return false;
                    car.ApplySlow(.65f, .7f);
                    break;
                case Event.Cart:
                    if (dist > 1 || Mathf.Abs(side - cart) > 2.4f || car.IsGhost || !car.IsGrounded) return false;
                    car.ApplySlow(.8f, .66f);
                    break;
            }
            return true;
        }

        void Weather(RaceManager race, RacerProgress last, float elapsed)
        {
            if (_kind == Event.Snow)
            {
                bool visible = elapsed < 11.2f;
                if (_weather.gameObject.activeSelf != visible) _weather.gameObject.SetActive(visible);
                if (!visible || last.RoadIndex < 0) return;
                float q = last.RoadIndex - Mathf.Max(0, 10f - elapsed) * 2.4f;
                int i = Mathf.FloorToInt(q);
                _weather.SetPositionAndRotation(Vector3.Lerp(_road.Point(i), _road.Point(i + 1), q - i),
                    Quaternion.LookRotation(_road.Forward(i)));
                if (!_caught && elapsed >= 10f)
                {
                    _caught = true;
                    TriggerMask |= 1;
                    if (!last.Car.IsGhost) last.Car.ApplySlow(1.1f, .66f);
                    Steps++;
                }
                return;
            }
            if (!_weather.gameObject.activeSelf) _weather.gameObject.SetActive(true);
            TriggerMask |= 1;
            var focus = race.PlayerProgress != null && !race.PlayerProgress.Finished ? race.PlayerProgress : last;
            int ahead = focus.RoadIndex + 4;
            _weather.SetPositionAndRotation(_road.Point(ahead) + _road.Right(ahead) * (Mathf.Sin(elapsed) * 5),
                Quaternion.LookRotation(_road.Forward(ahead)));
            foreach (var r in race.Racers)
            {
                if (r == null || r.Finished || r.RoadIndex < 0 || r.Car == null || r.Car.Body.isKinematic || r.Car.Frozen) continue;
                r.Car.Body.AddForce(_road.Right(r.RoadIndex) * (Mathf.Sin(elapsed * 1.4f) * 1.7f), ForceMode.Acceleration);
                Steps++;
            }
        }
    }
}
