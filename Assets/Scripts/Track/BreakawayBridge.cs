using UnityEngine;

namespace CartoonRacer
{
    /// <summary>Frangible left truss over a permanent load-bearing road. The
    /// broken lane is rubble, never a hole into the race underneath it.</summary>
    internal sealed class BreakawayBridge
    {
        const int Radius = 5;
        readonly WaypointTrack _road;
        readonly Transform[] _spans = new Transform[Radius*2+1];
        readonly Transform[] _plates = new Transform[Radius*2+1];
        readonly GameObject _arrows;
        readonly float _half;
        float _elapsed;
        internal readonly int Center;
        internal bool Broken { get; private set; }
        internal bool Settled => Broken && _elapsed >= 1.65f;
        internal int Crossings { get; private set; }
        internal int Contacts { get; private set; }
        int _crossed, _hit;

        internal BreakawayBridge(BuiltTrack track, int index)
        {
            Center = index;
            _road = track.Waypoints;
            _half = _road.Width * .5f;
            var root = Build.Empty("Breakaway truss",track.Root).transform;
            _arrows = Build.Empty("Diversion",root);
            // Every part that moves on its own is one mesh: the beams only differ in colour.
            void Steel(PaintedMesh m) => m.Use(new Color(.16f,.21f,.26f),.58f,.72f);
            void Edge(PaintedMesh m) => m.Use(new Color(.94f,.43f,.055f),.35f,.45f);
            void Plate(PaintedMesh m) => m.Use(new Color(.32f,.35f,.38f),.45f,.53f);
            void Amber(PaintedMesh m) => m.Use(new Color(1,.53f,.04f),.3f,0,1);
            void Dark(PaintedMesh m) => m.Use(new Color(.06f,.075f,.09f));
            void Beam(PaintedMesh into, Vector3 position, Vector3 size, System.Action<PaintedMesh> finish, float roll=0, float pitch=0)
            {
                finish(into);
                into.Box(position,size,Quaternion.Euler(pitch,0,roll));
            }
            for (int j=0; j<_spans.Length; j++)
            {
                int i = index + j-Radius;
                Vector3 here = _road.Point(i), next = _road.Point(i+1);
                float length = (next-here).magnitude;
                var anchor = Build.Empty("Hinge",root,(here+next)*.5f).transform;
                anchor.rotation = Quaternion.LookRotation(next-here);
                var span = new PaintedMesh();
                Beam(span,new Vector3(0,2.1f,0),new Vector3(.32f,4.2f,.29f),Steel);
                Beam(span,new Vector3(0,4.19f,0),new Vector3(.4f,.35f,length+.04f),Edge);
                Beam(span,new Vector3(0,2.14f,0),new Vector3(.25f,Mathf.Sqrt(length*length+14f),.21f),
                    Steel,0,(j%2==0 ? 1:-1)*Mathf.Atan2(length,3.74f)*Mathf.Rad2Deg);
                Beam(span,new Vector3(0,1,0),new Vector3(.4f,.25f,length),Edge);
                var deck = new PaintedMesh();
                Beam(deck,new Vector3(2.25f,0,0),new Vector3(4.5f,.09f,length-.04f),Plate);
                Beam(deck,new Vector3(4.36f,.05f,0),new Vector3(.23f,.03f,length-.04f),Edge);
                _plates[j] = deck.Place("Expansion joint",anchor).transform;
                _plates[j].localPosition = new Vector3(-_half,.085f,0);
                // Reflectors sit on the steel beams, so the wreckage
                // remains legible when the bridge is crossed after sunset.
                Beam(span,new Vector3(.14f,3.7f,0),new Vector3(.12f,.44f,.42f),Amber);
                if (j%2==0)
                {
                    var stud = new PaintedMesh();
                    Beam(stud,new Vector3(_half-.45f,.18f,0),new Vector3(.34f,.12f,.52f),Amber);
                    stud.Place("Stud",anchor);
                    Beam(span,new Vector3(.08f,4.49f,0),new Vector3(.27f,.29f,.35f),Amber);
                    var sign = new PaintedMesh();
                    Beam(sign,Vector3.zero,new Vector3(1.5f,1.85f,.14f),Dark);
                    for (int side=-1;side<=1;side+=2)
                        Beam(sign,new Vector3(0,side*.34f,-.10f),new Vector3(1.05f,.25f,.09f),Amber,-side*40);
                    var post = sign.Place("Right chevron",_arrows.transform).transform;
                    post.localPosition = _road.Point(i)-_road.Right(i)*2.8f+Vector3.up*1.25f;
                    post.rotation = Quaternion.LookRotation(_road.Forward(i));
                }
                _spans[j] = span.Place("Truss",anchor).transform;
                _spans[j].localPosition = new Vector3(-_half,.18f,0);
            }
            Reset();
        }

        internal void Reset()
        {
            Broken = false;
            _elapsed = 0;
            Crossings = Contacts = _hit = _crossed = 0;
            _arrows.SetActive(false);
            for (int i=0; i<_spans.Length; ++i)
                _spans[i].localRotation = _plates[i].localRotation = Quaternion.identity;
        }

        internal int Distance(int waypoint)
        {
            int delta = Center - waypoint;
            return delta > _road.Count/2 ? delta-_road.Count : delta < -_road.Count/2 ? delta+_road.Count : delta;
        }

        internal float Avoid(int waypoint, float target, float safeHalf)
        {
            int d = Distance(waypoint);
            if (!Broken || d < -Radius-2 || d > 33) return target;
            return Mathf.Lerp(target, Mathf.Max(target,safeHalf*.38f), Mathf.InverseLerp(33,14,d));
        }

        // Returns true on the first frame of the collapse. Arm on the next
        // lap and wait for an approaching pack, never drop onto a vehicle.
        internal bool Step(RaceManager race,float dt)
        {
            bool started = false;
            if (!Broken)
            {
                bool approaching = false;
                foreach (var r in race.Racers)
                {
                    if (!r || r.Finished || r.RoadIndex < 0) continue;
                    int d = Distance(r.RoadIndex);
                    if (d >= -Radius-1 && d <= 21) return false;
                    if (d > 21 && d <= 42) approaching = true;
                }
                if (!approaching && (race.Mode != RaceMode.Knockout ||
                    race.RaceTime - race.Track.World.ChangedAt < 9f)) return false;
                _arrows.SetActive(true);
                Broken = started = true;
                Vector3 origin = _road.Point(Center) - _road.Right(Center)*(_half-2f);
                AudioManager.Play(SfxId.Explosion,origin,.7f,.77f);
                if (!Weather.ReducedEffects && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                {
                    FX.Burst(origin+Vector3.up*2f,new Color(.71f,.61f,.5f),26,5f,.9f,1.2f);
                    FX.Burst(origin+Vector3.up,new Color(1,.55f,.16f),16,8f,.6f,.22f);
                }
            }
            if (!Settled)
            {
                _elapsed += dt;
                for (int j=0; j<_spans.Length; j++)
                {
                    float u = Mathf.Clamp01((_elapsed-j*.055f)/.84f);
                    float tilt = u*u + .042f*Mathf.Sin(16*u)*u*(1-u);
                    _spans[j].localRotation = Quaternion.Euler(0,0,-(64+j%4*7)*tilt);
                    _plates[j].localRotation = Quaternion.Euler(0,0,(j%2==0 ? 6f : 2f)*tilt);
                }
            }
            foreach (var r in race.Racers)
            {
                if (!r || r.Finished || r.RoadIndex < 0) continue;
                int bit = 1<<r.GridSlot;
                if (Mathf.Abs(Distance(r.RoadIndex)) > Radius)
                {
                    if (Mathf.Abs(Distance(r.RoadIndex)) > Radius + 5) _hit &= ~bit;
                    continue;
                }
                if ((_crossed & bit)==0) { _crossed |= bit; Crossings++; }
                if ((_hit & bit)!=0 || !r.Car.IsGrounded || r.Car.IsGhost || r.Car.Body.isKinematic) continue;
                float side = Vector3.Dot(r.transform.position-_road.Point(r.RoadIndex),_road.Right(r.RoadIndex));
                if (side > -_half + 4.7f) continue;
                _hit |= bit;
                Contacts++;
                if (r.Car.ConsumeShield()) continue;
                r.Car.ApplySlow(.85f,.66f);
                r.Car.Body.AddForce(Vector3.up*1.6f + _road.Right(r.RoadIndex)*2.4f,ForceMode.VelocityChange);
                AudioManager.Play(SfxId.Bump,r.transform.position);
            }
            return started;
        }
    }
}
