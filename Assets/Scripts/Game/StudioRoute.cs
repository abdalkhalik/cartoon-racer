using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    // A route is eight independent 90 m sections. Forward distance always increases.
    // Even eight consecutive bends cannot intersect the return spline behind the finish.
    internal sealed class StudioRoute
    {
        internal const string Keys="SLRJB";
        internal const int Count=8;
        internal static readonly string[] Labels={"Straight","Left","Right","Jump","Bridge"};
        internal static readonly int[] Themes={0,16,19};
        internal string Parts="SLJRBLSR";
        internal int Theme;
        internal int Level => Themes[Theme];
        internal EventRules Race() => new EventRules {
            Kind=EventKind.Pass, Level=Level, Studio=new StudioRoute{Theme=Theme,Parts=Parts},
            Opponents=3, Boxes=false, Hazards=false
        };

        // Versioned code with one check symbol for typing errors.
        internal string Code
        {
            get
            {
                int n=Theme;
                foreach(char c in Parts) n=(n*7+Keys.IndexOf(c)+1)%31;
                return "CR8-"+(Theme+1)+Parts.Substring(0,4)+"-"+Parts.Substring(4)+"-"+"23456789ABCDEFGHJKLMNPQRSTUVWXY"[n];
            }
        }

        internal static bool TryRead(string value,out StudioRoute route)
        {
            route=null;
            if(string.IsNullOrEmpty(value) || value.Length>32) return false;
            string raw=value.Trim().ToUpperInvariant().Replace("-","");
            if(raw.Length!=13 || !raw.StartsWith("CR8",System.StringComparison.Ordinal)) return false;
            int theme=raw[3]-'1';
            if(theme<0 || theme>=Themes.Length) return false;
            string pieces=raw.Substring(4,Count);
            foreach(char c in pieces) if(Keys.IndexOf(c)<0) return false;
            var test=new StudioRoute{Parts=pieces,Theme=theme};
            if(test.Code.Replace("-","")!=raw) return false;
            route=test;
            return true;
        }

        internal void Put(int index,char c)
        {
            var pieces=Parts.ToCharArray();
            pieces[index]=c;
            Parts=new string(pieces);
        }

        internal const int Steps=6;
        internal Vector3[] Path()
        {
            var points=new Vector3[Count*Steps+1];
            float x=0;
            for(int j=0;j<Count;j++)
            {
                char c=Parts[j];
                float dx=c=='L'?-38:c=='R'?38:0;
                for(int k=0;k<=Steps;k++)
                {
                    float q=(float)k/Steps;
                    float y=c=='B'?6f*Mathf.SmoothStep(0,1,Mathf.Min(q,1-q)*3):
                        c=='J'?2.1f*Mathf.SmoothStep(0,1,Mathf.Min(q,1-q)*2):0;
                    points[j*Steps+k]=new Vector3(x+Mathf.SmoothStep(0,dx,q),2+y,75+(j*Steps+k)*15);
                }
                x+=dx;
            }
            return points;
        }

        internal void Shape(TrackDefinition def)
        {
            var road=new List<Vector3>{new Vector3(0,2,0),new Vector3(0,2,42)};
            var path=Path();
            road.AddRange(path);
            var end=path[path.Length-1];
            float east=0;
            foreach(var p in path) east=Mathf.Max(east,p.x);
            def.FinishControl=road.Count;
            road.Add(end+Vector3.forward*54);
            road.Add(end+Vector3.forward*128);
            road.Add(end+new Vector3(72,0,187));
            road.Add(new Vector3(east+160,2,927));
            road.Add(new Vector3(east+180,2,467));
            road.Add(new Vector3(east+148,2,-74));
            road.Add(new Vector3(68,2,-141));
            road.Add(new Vector3(0,2,-72));
            def.AuthoredStart=true;
            def.HasOverpass=false;
            def.Name="My track";
            def.Width=18;
            def.ControlPoints=road.ToArray();
        }
    }

    internal sealed class StudioFeatures : MonoBehaviour
    {
        readonly List<int> jumps=new List<int>();
        readonly int[] used=new int[8];
        internal int Launches {get; private set;}
        internal int Bridges {get; private set;}

        internal void Configure(StudioRoute plan, WaypointTrack road)
        {
            System.Array.Clear(used,0,used.Length);
            Launches=0;
            if(jumps.Count!=0 || Bridges!=0) return;
            var path=plan.Path();
            for(int i=0;i<StudioRoute.Count;i++)
            {
                char tile=plan.Parts[i];
                if(tile!='B' && tile!='J') continue;
                Vector3 mid=path[i*StudioRoute.Steps+3];
                var part=new PaintedMesh();
                if(tile=='J')
                {
                    jumps.Add(road.NearestIndex(mid));
                    for(int k=0;k<3;k++) for(int side=-1;side<=1;side+=2)
                    {
                        part.Use(new Color(1,.62f,.04f),.28f,0,1);
                        part.Box(new Vector3(side*2,.12f-k*.14f,-k*2.35f),new Vector3(4.5f,.08f,.94f),Quaternion.Euler(-4,side*26,0));
                    }
                    part.Place("Launch chevrons",transform).transform.localPosition=mid;
                    continue;
                }
                Bridges++;
                for(int side=-1;side<=1;side+=2)
                {
                    float x=side*9.6f;
                    part.Use(new Color(.15f,.23f,.31f),.53f,.72f);
                    part.Box(new Vector3(x,-.48f,0),new Vector3(1.2f,1.1f,30),Quaternion.identity);
                    for(int k=-1;k<=1;k+=2)
                        part.Box(new Vector3(x,-5,k*12),new Vector3(1.4f,10,2.5f),Quaternion.identity);
                    part.Use(new Color(.88f,.29f,.08f),.4f,.55f);
                    for(int k=0;k<=6;k++)
                    {
                        part.Box(new Vector3(x,2.2f,k*5-15),new Vector3(.45f,4.5f,.42f),Quaternion.identity);
                        if(k<6) part.Box(new Vector3(x,2.15f,k*5-12.5f),new Vector3(.28f,.32f,6.64f),Quaternion.Euler(k%2==0?40:-40,0,0));
                    }
                    part.Box(new Vector3(x,4.45f,0),new Vector3(.61f,.48f,30.6f),Quaternion.identity);
                    part.Use(new Color(1,.78f,.23f),.4f,0,1);
                    for(int k=-1;k<=1;k+=2) part.Box(new Vector3(x,4.9f,15*k),new Vector3(.34f,.5f,.34f),Quaternion.identity);
                }
                part.Place("Steel span",transform).transform.localPosition=mid;
            }
        }

        void FixedUpdate()
        {
            var rm=RaceManager.Instance;
            if(!rm || rm.State!=RaceState.Racing || rm.Track.Root!=transform) return;
            foreach(var r in rm.Racers)
            {
                int slot=r.GridSlot;
                if((uint)slot>=used.Length || r.Finished || r.Car.Frozen || r.Car.Body.isKinematic) continue;
                for(int i=0;i<jumps.Count;i++)
                {
                    if((used[slot] & (1<<i))!=0 || Mathf.Abs(r.RoadIndex-jumps[i])>1 || r.Car.SpeedKmh<24) continue;
                    used[slot]|=1<<i;
                    var b=r.Car.Body;
                    b.AddForce(Vector3.up*Mathf.Max(0,5.8f-b.linearVelocity.y),ForceMode.VelocityChange);
                    Launches++;
                }
            }
        }
    }
}
