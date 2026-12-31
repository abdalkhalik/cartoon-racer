using UnityEngine;

namespace CartoonRacer
{
    // Tour entries intentionally sit outside the campaign index and cup tables.
    internal sealed class Expedition : MonoBehaviour
    {
        internal static readonly string[] Names = { "Rainforest Ruins", "Midnight Highway",
            "Pirate Island", "Arctic Expedition", "Space Station", "Dinosaur Valley",
            "Storm Airport", "Mountain Pass" };
        static readonly int[] Templates = { 15,23,6,19,4,17,8,22 };
        internal static EventRules Route(int id,bool reverse) => new EventRules {
            World=id,Level=Templates[id],Kind=EventKind.Custom,Reverse=reverse,Laps=1,Hazards=false
        };

        // x,z in metres. Long approaches on either side of point zero allow reverse grids.
        static readonly int[][] Shapes = {
            new[]{0,0,0,112,58,183,180,173,231,230,323,212,380,100,291,43,220,56,166,-36,239,-145,132,-219,26,-172,0,-106},
            new[]{0,0,0,255,40,342,142,337,186,239,151,54,215,-30,343,-36,380,-137,290,-224,91,-205,0,-134},
            new[]{0,0,0,152,87,233,223,273,330,201,277,122,369,14,309,-102,167,-97,90,-184,1,-115},
            new[]{0,0,0,146,92,252,228,254,341,176,311,66,212,31,185,-68,305,-146,305,-253,138,-295,18,-228,0,-117},
            new[]{0,0,0,135,95,230,200,206,252,95,384,88,464,0,384,-88,252,-95,200,-206,95,-230,0,-135},
            new[]{0,0,0,144,75,244,176,236,239,113,360,184,453,95,428,-32,318,-89,192,-35,108,-151,29,-174,0,-95},
            new[]{0,0,0,260,94,392,307,346,395,187,525,65,447,-166,227,-229,105,-377,0,-282},
            new[]{0,0,0,155,85,246,179,212,156,86,245,49,353,138,432,62,399,-55,250,-83,193,-191,73,-216,0,-110}
        };

        internal static void Shape(TrackDefinition d,int id)
        {
            d.Name=Names[id];
            d.AuthoredStart=true;
            d.HasOverpass=false;
            d.Width=Mathf.Max(d.Width,id == 6 ? 32 : 19);
            var coords=Shapes[id];
            d.ControlPoints=new Vector3[coords.Length/2];
            for(int i=0;i<d.ControlPoints.Length;i++)
            {
                float a=2*Mathf.PI*i/d.ControlPoints.Length;
                float y=id==6 ? 14+10*Mathf.Sin(2*a) : id==7 ? 16*(1-Mathf.Cos(a)) :
                    id==0 || id==5 ? 5*(1-Mathf.Cos(2*a)) : 0;
                d.ControlPoints[i]=new Vector3(coords[i*2],y,coords[i*2+1]);
            }
        }

        WaypointTrack lane;
        int apex;
        float inside;
        readonly int[] usedLap = new int[5];

        internal void Dress(WaypointTrack road,int id)
        {
            lane=road;
            var dark=MatFactory.Solid(new Color(.17f,.22f,.26f),.55f,.5f);
            var stone=MatFactory.Solid(new Color(.72f,.61f,.41f));
            var ice=MatFactory.Solid(new Color(.65f,.91f,1),.92f,.27f);
            var beacon=MatFactory.Glow(new Color(.08f,1,.6f),2);
            // Locate a bend by signed heading change, recomputed when direction changes.
            float max=0;
            for(int k=42;k<road.Count-42;k++)
            {
                float a=Vector3.SignedAngle(road.Forward(k-6),road.Forward(k+6),Vector3.up);
                if(Mathf.Abs(a)<=max) continue;
                max=Mathf.Abs(a); apex=k; inside=Mathf.Sign(a);
            }
            for(int i=-9;i<=9;i+=3)
            {
                int j=apex+i;
                var marker=Build.Empty("Inside line",transform).transform;
                marker.position=road.PointOffset(j,inside*road.Width*.32f);
                marker.rotation=Quaternion.LookRotation(road.Forward(j));
                for(int s=-1;s<=1;s+=2)
                    Build.Part("Chevron",PrimitiveType.Cube,marker,new Vector3(s*.73f,.14f,0),
                        new Vector3(.34f,.093f,2),beacon,new Vector3(0,-s*51,0));
            }
            for(int j=0;j<4;j++)
            {
                int k=(2*j+1)*road.Count/8;
                int side=j%2==0?1:-1;
                var site=Build.Empty(Names[id],transform).transform;
                site.position=road.PointOffset(k,(road.Width*.5f+9)*side);
                site.rotation=Quaternion.LookRotation(road.Forward(k));
                void Part(float x,float y,float z,float w,float h,float l,Material mat,float tilt=0,PrimitiveType shape=PrimitiveType.Cube)
                    => Build.Part("Landmark",shape,site,new Vector3(x,y,z),new Vector3(w,h,l),mat,new Vector3(0,0,tilt));
                switch(id)
                {
                    case 0:
                        for(int n=0;n<5;n++) Part(0,1.6f*n,0,11-n*1.6f,1.65f,13-n*1.6f,stone);
                        Part(0,8,0,2,3,2,dark); Part(0,10,0,4,.8f,4,stone); break;
                    case 1:
                        Part(0,5,0,.5f,13,.5f,dark); Part(-side*8,11,0,17,3,.6f,dark);
                        for(int n=0;n<6;n++) Part(-side*(n*2+3),11,-.35f,.62f,1.9f,.16f,beacon,30); break;
                    case 2:
                        Part(0,1,0,6,4,15,stone,0,PrimitiveType.Sphere);
                        Part(0,7,0,.46f,14,.46f,dark);
                        for(int n=0;n<3;n++) Part(0,4+n*3,0,1.7f,3.2f,11-n*2,n==2?dark:ice,4,PrimitiveType.Sphere);
                        Part(0,14,1.6f,.15f,2,3.2f,dark); break;
                    case 3:
                        for(int n=-2;n<=2;n++) Part(n,2,n*3,2,14-Mathf.Abs(n)*3,3,ice,n*13,PrimitiveType.Cylinder);
                        break;
                    case 4:
                        for(int n=0;n<16;n++)
                        {
                            float a=n*Mathf.PI/8;
                            Part(6*Mathf.Cos(a),7+6*Mathf.Sin(a),0,.87f,2.55f,1,n%4==0?beacon:dark,n*22.5f);
                        }
                        break;
                    case 5:
                        // Fossil ribs and vertebrae.
                        for(int n=-4;n<=4;n++)
                        {
                            float h=7-.25f*n*n;
                            Part(0,h,n*1.5f,1.1f,1,1.6f,stone,0,PrimitiveType.Sphere);
                            for(int s=-1;s<=1;s+=2) Part(2*s,h*.47f,n*1.5f,.73f,h*1.29f,.84f,stone,23*s,PrimitiveType.Sphere);
                        }
                        break;
                    case 6:
                        Part(0,-13,0,4,18,4,dark,0,PrimitiveType.Cylinder);
                        Part(0,6,0,9,3,9,ice); Part(0,8,0,10,.6f,10,dark);
                        Part(0,10,0,.4f,5,.4f,dark); Part(0,13,0,.83f,1,.83f,beacon); break;
                    case 7:
                        for(int s=-1;s<=1;s+=2) Part(0,5,4*s,1,15,1,dark,0,PrimitiveType.Cylinder);
                        Part(0,12,0,1,1,11,dark); Part(0,9,0,5,4,6,stone); Part(0,10,0,5.2f,1.6f,6.2f,dark); break;
                }
            }
            Build.NoShadowRecursive(transform.Find("Inside line").gameObject);
        }

        void FixedUpdate()
        {
            var rm=RaceManager.Instance;
            if (!rm || rm.State!=RaceState.Racing || rm.Track?.Waypoints!=lane) return;
            foreach(var r in rm.Racers)
            {
                if (r.Finished || usedLap[r.GridSlot]==r.Lap || Mathf.Abs(r.RoadIndex-apex)>6) continue;
                float side=Vector3.Dot(r.transform.position-lane.Point(r.RoadIndex),lane.Right(r.RoadIndex))*inside;
                if(side < lane.Width*.21f || side>lane.Width*.5f) continue;
                usedLap[r.GridSlot]=r.Lap;
                r.Car.AddBoost(.8f);
            }
        }
        internal void ResetCut() => System.Array.Clear(usedLap,0,usedLap.Length);
    }
}
