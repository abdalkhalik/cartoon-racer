using UnityEngine;

namespace CartoonRacer
{
    internal enum EventKind { Pursuit, Flood, Lava, Drag, Custom, Local, Pass, Split }

    internal sealed class EventRules
    {
        internal LanRace Link;
        internal StudioRoute Studio;
        internal int World = -1, Route;
        internal EventKind Kind;
        internal int Level, Opponents = 4, Laps = 1;
        internal bool Reverse, Boxes = true, Hazards = true;
        internal string Title => Studio!=null ? "My track" : Kind==EventKind.Split ? "Split screen" : Kind==EventKind.Pass ? PassRoutes.Names[Route] : Kind==EventKind.Local ? "Wi-Fi duel" : Kind == EventKind.Pursuit ? "Night pursuit" : Kind == EventKind.Lava ?
            "Lava rush" : Kind == EventKind.Flood ? "High water" : Kind == EventKind.Drag ?
            "300 m sprint" : Reverse ? "Reverse race" : "Custom race";
        internal string Hint => Kind==EventKind.Split ? "P1 arrows / P2 WASD. Touch either half to steer." : Kind==EventKind.Pass ? "Race to the last gate. No laps." : Kind==EventKind.Local ? "Fastest lap wins. Race the blue ghost." : Kind == EventKind.Pursuit ? "Beat both patrols to the line. Stay clear to lose heat." :
            Rising ? "Cross the finish before the course floods" : Kind == EventKind.Drag ?
            "Beat your rival to the striped gate" : "First across the line wins";
        internal bool Rising => Kind == EventKind.Flood || Kind == EventKind.Lava;
    }

    public partial class GameDirector
    {
        internal EventRules Rules { get; private set; }
        internal string EventClock { get; private set; }
        internal string EventVerdict { get; private set; }
        float danger, deadline, lastClock, floor, ceiling;
        Transform surge;
        readonly Renderer[] lamps = new Renderer[4];
        bool failed;
        internal void StartEvent(EventRules rules)
        {
            _returnLevel = CurrentLevel;
            _racePick = null;
            _cupRaceRecorded = false;
            Mode = RaceMode.Event;
            Rules = rules;
            CurrentLevel = rules.Level;
            Laps = rules.Laps;
            RebuildTrack();
            LaunchCurrentLevel();
        }

        void PrepareEvent(TrackDefinition def)
        {
            if (Rules.Studio!=null) Rules.Studio.Shape(def);
            else if (Rules.Kind==EventKind.Pass) PassRoutes.Shape(def,Rules.Route);
            if (Rules.World >= 0) Expedition.Shape(def, Rules.World);
            if (Rules.Kind == EventKind.Drag)
            {
                def.Name = "Launch strip";
                def.AuthoredStart = true;
                def.ControlPoints = new[] {
                    Vector3.zero,new Vector3(0,0,100),new Vector3(0,0,200),new Vector3(0,0,300),
                    new Vector3(0,0,390),new Vector3(70,0,460),new Vector3(140,0,390),
                    new Vector3(140,0,190),new Vector3(140,0,-95),new Vector3(70,0,-165),new Vector3(0,0,-95)
                };
            }
            if (Rules.Reverse)
            {
                def.ControlPoints = (Vector3[])def.ControlPoints.Clone();
                System.Array.Reverse(def.ControlPoints,1,def.ControlPoints.Length-1);
                // Authored one-way scenery triggers refer to indices on the original route.
                if (Rules.World < 0) def.Name += " (reverse)";
            }
        }

        void BeginEvent()
        {
            failed=false;
            lastClock=-1;
            danger=0;
            EventClock=Rules.Title;
            EventVerdict="";
            var road = Track.Waypoints;
            var root = Track.Root;
            if (Rules.Studio!=null)
            {
                if(!root.TryGetComponent<StudioFeatures>(out var studio))
                    studio=root.gameObject.AddComponent<StudioFeatures>();
                studio.Configure(Rules.Studio,road);
            }
            if (Rules.World >= 0)
            {
                if (root.TryGetComponent<Expedition>(out var tour)) tour.ResetCut();
                else root.gameObject.AddComponent<Expedition>().Dress(road, Rules.World);
            }
            if (Rules.Kind == EventKind.Pursuit)
            {
                int i=0;
                foreach (var r in _race.Racers)
                {
                    if (r.IsPlayer) continue;
                    r.RacerName="Patrol "+(i/2+1);
                    if (r.Car.Visual) r.Car.Visual.SetBodyColor(new Color(.055f,.09f,.16f));
                    foreach (int side in new[]{-1,1})
                    {
                        var beacon = Build.Part("Patrol light",PrimitiveType.Cube,r.transform,
                            new Vector3(side*.43f,1.36f,-1.12f),new Vector3(.46f,.135f,.25f),
                            MatFactory.Glow(side < 0 ? Color.red : new Color(.04f,.32f,1),5));
                        lamps[i++] = beacon.GetComponent<Renderer>();
                    }
                }
            }
            else if (Rules.Rising)
            {
                if (!surge)
                {
                    Bounds b = new Bounds(road.Point(0),Vector3.one);
                    foreach (var p in road.Points) b.Encapsulate(p);
                    floor=b.min.y-2;
                    ceiling=b.max.y+1;
                    var tint = Rules.Kind == EventKind.Lava ? new Color(1,.24f,.03f) : new Color(.03f,.52f,.85f);
                    surge = Build.Part("Flood",PrimitiveType.Cube,root,
                        new Vector3(b.center.x,floor,b.center.z),new Vector3(b.size.x+48,.1f,b.size.z+48),
                        MatFactory.Glass(tint,.63f)).transform;
                    Build.NoShadowRecursive(surge.gameObject);
                }
                deadline=road.TotalLength/17f+8;
                SetWater(0);
            }
            else if (Rules.Kind == EventKind.Drag && !root.Find("Sprint gate"))
            {
                var gate=Build.Empty("Sprint gate",root).transform;
                gate.position=road.Point(0)+Vector3.forward*300;
                for(int i=0;i<16;i++)
                    Build.Part("Flag",PrimitiveType.Cube,gate,new Vector3(i-7.5f,4,0),
                        new Vector3(1,.76f,.35f),i%2==0?Color.white:Color.black);
                foreach(int dir in new[]{-1,1})
                    Build.Part("Post",PrimitiveType.Cube,gate,new Vector3(dir*7.8f,2,0),new Vector3(.28f,4,.32f),Color.white);
            }
        }

        void SetWater(float fraction)
        {
            var p=surge.position;
            // Keep the racing line readable until the last seconds.
            p.y=Mathf.Lerp(floor,ceiling,Mathf.Pow(fraction,6));
            surge.position=p;
        }

        void TickEvent()
        {
            if (SplitDuel) { TickSplit(); return; }
            if (_race.PlayerProgress.Finished || failed || Time.deltaTime<=0) return;
            float t=_race.RaceTime;
            bool refresh = t-lastClock >= .12f;
            if (refresh) lastClock=t;
            if (Rules.Kind == EventKind.Pursuit)
            {
                bool close=false;
                foreach (var r in _race.Racers)
                    if (!r.IsPlayer && !r.Finished && (r.transform.position-PlayerCar.transform.position).sqrMagnitude<64) close=true;
                for(int i=0;i<lamps.Length;i++) if(lamps[i]) lamps[i].enabled=((int)(t*5)+i)%2==0;
                danger = Mathf.Clamp01(danger+Time.deltaTime*(close && t>4 ? .10f : -.07f));
                if(refresh) EventClock="Patrol heat   "+Mathf.RoundToInt(danger*100)+"%";
                failed = danger>=1;
            }
            else if (Rules.Rising)
            {
                SetWater(t/deadline);
                if(refresh) EventClock=Rules.Title+"   "+Mathf.CeilToInt(deadline-t)+"s";
                failed=t>=deadline;
            }
            else if(Rules.Kind==EventKind.Pass && refresh)
            {
                var wp=Track.Waypoints;
                int at=_race.PlayerProgress.PlaceOn(wp);
                if(at>Track.Definition.FinishPoint+2) at=0;
                int metres=Mathf.Max(0,Mathf.RoundToInt((Track.Definition.FinishPoint-at)*wp.TotalLength/wp.Points.Count));
                EventClock=Rules.Title+"  /  "+metres+" m";
            }
            else if(Rules.Kind==EventKind.Drag)
            {
                foreach(var r in _race.Racers)
                {
                    float m = r.transform.position.z - Track.Waypoints.Point(0).z;
                    if (r.IsPlayer && refresh) EventClock=Mathf.Max(0,Mathf.CeilToInt(300-m))+" m    /    "+t.ToString("0.0")+" s";
                    if(m>=300 && Mathf.Abs(r.transform.position.x-Track.Waypoints.Point(0).x)<10) _race.EventFinish(r);
                }
            }
            if(failed) _race.EventTimeout();
        }

        void SettleEvent(RaceReport report)
        {
            if(SplitDuel)
            {
                EventVerdict=_race.FinishOrder[0].IsPlayer ? "Player 1 wins" : "Player 2 wins";
                report.Points=default;
                StopSplit();
                return;
            }
            if (LocalDuel)
            {
                var link=Rules.Link;
                bool both=link.State==3 && report.PlayerFinished;
                EventVerdict=!both ? "Solo finish" : Mathf.Abs(link.TimeOnTrack-report.PlayerTime)<.005f ?
                    "Dead heat!" : report.PlayerTime<link.TimeOnTrack ? "Victory!" : "Rival wins";
                if(both)
                {
                    bool ahead=report.PlayerTime<=link.TimeOnTrack;
                    report.PlayerPlace=ahead?1:2;
                    var own=report.Order[0]; own.Place=report.PlayerPlace; report.Order[0]=own;
                    report.Order.Insert(ahead?1:0,new RaceFinishEntry {Place=ahead?2:1,Name="Wi-Fi rival",Time=link.TimeOnTrack});
                }
                report.Points=default;
                link.Dispose();
                return;
            }
            bool win = report.PlayerFinished && !failed && (Rules.Rising || report.PlayerPlace==1);
            EventVerdict = Rules.Kind==EventKind.Pursuit ? win ? "Escaped!" : "Caught by patrol" :
                Rules.Rising ? win ? "Made it to safety!" : "Time ran out" : win ? "Victory!" : "Try again";
            report.Points=default;
        }
    }
}
