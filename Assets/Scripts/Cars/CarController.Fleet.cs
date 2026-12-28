using UnityEngine;

namespace CartoonRacer
{
    public partial class CarController
    {
        public string TrickName => Machine == MachineId.TukTuk ? "Horn" :
            Machine == MachineId.IceVan ? "Scoops" : Machine == MachineId.Quffa ? "Spin" : null;
        public float TrickCooldown { get; private set; }
        public float Splashed { get; private set; }
        float _swerve, _lane, _landTime, _riverSpin;
        RacerProgress _progress;
        bool _fleetReady;
        internal bool SkimmingLand => _landTime > 0;
        internal void EnterSandBank() => _landTime = .12f;

        void Start()
        {
            if (Machine != MachineId.MonsterTruck) return;
            var chassis = GetComponentsInChildren<Collider>();
            foreach (var obstacle in FindObjectsByType<Crushable>())
                foreach (var other in obstacle.GetComponentsInChildren<Collider>())
                    foreach (var part in chassis) Physics.IgnoreCollision(part, other);
        }

        void ResetFleet()
        {
            _swerve = _landTime = _riverSpin = Splashed = 0;
        }

        void StepFleet(float dt)
        {
            if (!_fleetReady)
            {
                _progress = GetComponent<RacerProgress>();
                _fleetReady = true;
            }
            TrickCooldown = Mathf.Max(0, TrickCooldown - dt);
            Splashed = Mathf.Max(0, Splashed - dt);
            _landTime = Mathf.Max(0, _landTime - dt);
            if (_riverSpin > 0)
            {
                _riverSpin = Mathf.Max(0, _riverSpin - dt);
                if (_riverSpin == 0 && TryGetComponent<StuntTracker>(out var stunts)) stunts.RiverSpin();
            }
            var race = RaceManager.Instance;
            if (!race || race.State != RaceState.Racing || !TrackRef || !ControlsEnabled ||
                Frozen || !_progress || _progress.Finished)
            {
                if (_swerve > 0) ResetFleet();
                return;
            }
            if (_swerve > 0)
            {
                _swerve = Mathf.Max(0, _swerve - dt);
                int i = _progress.RoadIndex;
                var right = TrackRef.Right(i);
                float x = Vector3.Dot(transform.position - TrackRef.Point(i), right);
                float target = Mathf.Clamp((_lane - x) * 4, -4, 4);
                float a = (target - Vector3.Dot(Body.linearVelocity, right)) * 6;
                float room = TrackRef.Width * .5f - 2.2f;
                if (room > 0 && (Mathf.Abs(x) < room || x * a < 0))
                    Body.AddForce(right * Mathf.Clamp(a, -14, 14), ForceMode.Acceleration);
            }
        }

        public bool UseTrick()
        {
            var race = RaceManager.Instance;
            if (TrickCooldown > 0 || !ControlsEnabled || Frozen || !race || race.State != RaceState.Racing ||
                !TrackRef || !_progress || _progress.Finished || Time.timeScale == 0) return false;
            switch (Machine)
            {
                case MachineId.TukTuk:
                    TrickCooldown = 12;
                    AudioManager.Play(SfxId.Horn, transform.position);
                    foreach (var r in race.Racers)
                    {
                        if (!r || r.Finished || !r.Car || r.Car == this || r.Car.IsGhost || r.Car.TrackRef != TrackRef) continue;
                        Vector3 diff = r.transform.position - transform.position;
                        float gap = Vector3.Dot(diff,transform.forward);
                        if (gap <= 0 || gap > 18 || (diff - gap * transform.forward).sqrMagnitude > 6.25f ||
                            Vector3.Dot(r.transform.forward, transform.forward) < .6f || r.Car.ConsumeShield()) continue;
                        float x = Vector3.Dot(r.transform.position - TrackRef.Point(r.RoadIndex), TrackRef.Right(r.RoadIndex));
                        float limit = Mathf.Max(0, TrackRef.Width * .5f - 2.7f);
                        float sign = Vector3.Dot(diff, transform.right) >= 0 ? 1 : -1;
                        if (Mathf.Abs(x + sign * 3) > limit) sign = -sign;
                        r.Car._lane = Mathf.Clamp(x + sign * 3, -limit, limit);
                        r.Car._swerve = 1.5f;
                    }
                    return true;
                case MachineId.Quffa:
                    if (ForwardSpeed < 4 || WaterContact < .15f) return false;
                    TrickCooldown = 5;
                    _riverSpin = .95f;
                    AudioManager.Play(SfxId.Drop, transform.position);
                    return true;
                case MachineId.IceVan:
                    TrickCooldown = 10;
                    AudioManager.Play(SfxId.Drop, transform.position);
                    for (int j = -1; j <= 1; j++) StartCoroutine(Scoop(j, race, TrackRef));
                    return true;
                default: return false;
            }
        }

        System.Collections.IEnumerator Scoop(int lane, RaceManager race, WaypointTrack track)
        {
            Vector3 origin = transform.position + transform.up * 1.64f - transform.forward * 2.58f;
            Vector3 velocity = -transform.forward * 14 + transform.right * (lane * 4.2f) + transform.up * 3;
            var color = lane == 0 ? new Color(1,.91f,.66f) : lane > 0 ? new Color(.5f,.98f,.82f) : new Color(1,.43f,.57f);
            var scoop = Build.Part("Scoop",PrimitiveType.Sphere,transform.parent,Vector3.zero,Vector3.one*.65f,color);
            scoop.transform.position = origin;
            ImpactFX.Tracer(scoop.transform,color,.25f,.9f);
            Destroy(scoop,1.05f);
            Vector3 prev = origin;
            for (float t = 0; t < 1 && race && scoop; t += Time.deltaTime)
            {
                var point = origin + velocity * t + Physics.gravity * (.5f*t*t);
                scoop.transform.position = point;
                foreach (var r in race.Racers)
                {
                    if (!r || r.Finished || !r.Car || r.Car == this || r.Car.TrackRef != track || r.Car.IsGhost) continue;
                    var a = r.transform.InverseTransformPoint(prev);
                    var b = r.transform.InverseTransformPoint(point);
                    var box = new Bounds(Vector3.up, new Vector3(2.7f,2.6f,4.6f));
                    if (!box.Contains(b) && (!box.IntersectRay(new Ray(a,b-a),out float d) || d > (b-a).magnitude)) continue;
                    if (!r.Car.ConsumeShield())
                    {
                        r.Car.Splashed = 2;
                        AudioManager.Play(SfxId.Drop,point);
                    }
                    Destroy(scoop);
                    yield break;
                }
                prev = point;
                yield return null;
            }
            if (scoop) Destroy(scoop);
        }

        void RollOver(CarController other)
        {
            if (!other || other.Vehicle != VehicleType.Car || !other.Body || other.Body.mass >= 1000 ||
                other.IsGhost || IsGhost || other.SquashedUntil > Time.time || other.ConsumeShield()) return;
            other.SquashedUntil = Time.time + .8f;
            other.ApplySlow(.8f,.6f);
            other.Body.linearVelocity -= other.transform.forward * (Mathf.Max(0,other.ForwardSpeed) * .4f);
        }
    }
}
