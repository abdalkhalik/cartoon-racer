using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>The GP conveyors and river use local road coordinates, including under bridges.</summary>
    public sealed class VariantFeatures : MonoBehaviour
    {
        const int HalfSpan = 6; // 12 three-metre samples per belt
        const float Lane = 4f;
        BuiltTrack _track;
        readonly List<int> _belts = new List<int>();
        readonly List<Transform> _markers = new List<Transform>();
        /// <summary>Groups of the track just built that never move; the builder joins them with the scenery.</summary>
        internal static readonly List<GameObject> Still = new List<GameObject>();
        internal int PushSteps { get; private set; }
        internal int ReverseSteps { get; private set; }
        internal int BeltCount => _belts.Count;

        internal static void BuildFor(BuiltTrack track)
        {
            var def = track.Definition;
            Still.Clear();
            if (def.Vehicle == VehicleType.Plane && def.Theme == TrackTheme.RobotFactory)
                TowerGates(track);
            if (def.Name != "Robot Factory" && !def.NightFactory && !def.RiverCurrent) return;
            var flow = track.Root.gameObject.AddComponent<VariantFeatures>();
            flow._track = track;
            if (!def.RiverCurrent)
            {
                // Three straight runs, away from the crossing and grid.
                var p = def.ControlPoints;
                foreach (int index in new[] { 76, 94, 112 })
                    flow.AddBelt(track.Waypoints.NearestIndex(p[index]));
            }
        }

        static void TowerGates(BuiltTrack track)
        {
            var wp = track.Waypoints;
            var root = Build.Empty("Factory towers", track.Root).transform;
            Still.Add(root.gameObject);
            var steel = MatFactory.Solid(new Color(.16f, .24f, .32f), .4f);
            var orange = MatFactory.Solid(new Color(1f, .37f, .08f), .3f);
            var lamp = MatFactory.Solid(new Color(1f, .85f, .44f), .2f);
            for (int i = wp.Count / 8; i < wp.Count; i += wp.Count / 5)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 center = wp.Point(i) + wp.Right(i) * (side * (wp.Width * .5f + 14f));
                    // Keep the tower outside both sides of a nearby hairpin.
                    if (!TrackDecorator.ClearOfRoad(wp.Points, center, wp.Width * .5f + 9f)) continue;
                    var tower = Build.Empty("Cooling stack", root, center).transform;
                    Build.Part("Stack", PrimitiveType.Cylinder, tower, Vector3.down * 11f,
                        new Vector3(7f, 31f, 7f), steel);
                    Build.Part("Rim", PrimitiveType.Cylinder, tower, Vector3.up * 19f,
                        new Vector3(7.2f, 1.2f, 7.2f), orange);
                    Build.Part("Beacon", PrimitiveType.Sphere, tower, Vector3.up * 20.6f,
                        Vector3.one * 1.3f, lamp);
                }
            }
        }

        void AddBelt(int center)
        {
            var wp = _track.Waypoints;
            var surface = MatFactory.Solid(new Color(.06f, .16f, .23f), .32f);
            var tint = ReverseBelt(_belts.Count) ? new Color(1f, .38f, .08f) : new Color(.14f, 1f, .86f);
            _belts.Add(center);
            var root = Build.Empty("Express conveyor", transform).transform;
            var bed = Build.Empty("Bed", root);
            Still.Add(bed);
            for (int i = center - HalfSpan; i < center + HalfSpan; i++)
            {
                Vector3 a = wp.Point(i), b = wp.Point(i + 1);
                Build.Part("Tread", PrimitiveType.Cube, bed.transform, (a + b) * .5f + Vector3.up * .048f,
                    new Vector3(2 * Lane, .04f, Vector3.Distance(a, b) + .05f), surface,
                    Quaternion.LookRotation(b - a).eulerAngles);
            }
            for (int i = 0; i < 5; i++)
            {
                var chevron = new PaintedMesh().Use(tint, .25f);
                for (int side = -1; side <= 1; side += 2)
                    chevron.Box(Vector3.right * (side * 1.2f), new Vector3(2.9f, .04f, .5f), Quaternion.Euler(0, side * 30f, 0));
                _markers.Add(chevron.Place("Arrow", root).transform);
            }
            MoveArrows(0);
        }

        bool ReverseBelt(int index) => !_track.Definition.NightFactory && index == 1;

        void MoveArrows(float seconds)
        {
            var wp = _track.Waypoints;
            for (int i = 0; i < _markers.Count; i++)
            {
                float direction = ReverseBelt(i / 5) ? -1 : 1;
                float phase = Mathf.Repeat(i % 5 * .2f + direction * seconds * (_track.Definition.NightFactory ? .28f : .18f), 1f);
                float step = (phase * 2 - 1) * (HalfSpan - .45f);
                int k = _belts[i / 5] + Mathf.FloorToInt(step);
                Vector3 a = wp.Point(k), b = wp.Point(k + 1);
                _markers[i].SetPositionAndRotation(
                    Vector3.Lerp(a, b, step - Mathf.Floor(step)) + Vector3.up * .13f,
                    Quaternion.LookRotation((b - a) * direction));
            }
        }

        void FixedUpdate()
        {
            var race = RaceManager.Instance;
            if (race == null || race.Track != _track || race.State != RaceState.Racing) return;
            if (_belts.Count > 0) MoveArrows(race.RaceTime);
            var wp = _track.Waypoints;
            foreach (var racer in race.Racers)
            {
                if (racer == null || racer.Finished || racer.RoadIndex < 0) continue;
                var car = racer.Car;
                if (car == null || car.Body.isKinematic || car.Frozen) continue;
                int i = racer.RoadIndex;
                float side = Mathf.Abs(Vector3.Dot(car.transform.position - wp.Point(i), wp.Right(i)));
                float accel;
                if (_track.Definition.RiverCurrent)
                {
                    // Strongest down the middle, easing into still water at the banks.
                    if (side >= wp.Width * .5f || car.transform.position.y > 2.5f) continue;
                    accel = Mathf.Lerp(2.8f, 0f, side / (wp.Width * .5f));
                }
                else
                {
                    if (!car.IsGrounded || side > Lane) continue;
                    int belt = _belts.Count;
                    for (int j = 0; j < _belts.Count; j++)
                        if (Mathf.Abs(i - _belts[j]) < HalfSpan) { belt = j; break; }
                    if (belt == _belts.Count) continue;
                    accel = _track.Definition.NightFactory ? 7f : 4f;
                    if (ReverseBelt(belt))
                    {
                        if (car.SpeedKmh < 24f) continue;
                        accel = -3f;
                        ReverseSteps++;
                    }
                }
                car.Body.AddForce(wp.Forward(i) * accel, ForceMode.Acceleration);
                PushSteps++;
            }
        }
    }
}
