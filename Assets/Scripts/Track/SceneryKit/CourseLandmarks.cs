using UnityEngine;
using System.Collections.Generic;

namespace CartoonRacer
{
    // Original mechanical and architectural details using the existing CC0 surface atlas.
    // Each landmark is one cached mesh. It never gets a collider or writes to Unity's RNG.
    internal sealed class CourseLandmarks
    {
        enum Design { Mill, Beacon, Lookout, Derrick, Balloon, Chalet, Confection }
        static Design Choose(TrackDefinition d)
        {
            if(d.Vehicle==VehicleType.Plane) return Design.Balloon;
            if(d.Vehicle.IsWater() || d.Theme==TrackTheme.Beach || d.Theme==TrackTheme.Riverside) return Design.Beacon;
            switch(d.Theme)
            {
                case TrackTheme.SunnyMeadow: case TrackTheme.Farm: return Design.Mill;
                case TrackTheme.Forest: case TrackTheme.Glacier: return Design.Chalet;
                case TrackTheme.CandyCanyon: return Design.Confection;
                case TrackTheme.Dunes: case TrackTheme.Mesa: case TrackTheme.Swamp: return Design.Lookout;
                default: return Design.Derrick;
            }
        }

        internal static void Place(BuiltTrack track,Transform root,List<Vector3> centers,List<Vector3> rights)
        {
            var d=track.Definition;
            var kind=Choose(d);
            bool sky=kind==Design.Balloon;
            bool water=d.Vehicle.IsWater();
            var mesh=SceneryMeshes.GetOrCreate("Landmark_"+kind,()=>new CourseLandmarks().BuildModel(kind));
            float radius=Mathf.Max(mesh.bounds.extents.x,mesh.bounds.extents.z)*1.45f;
            var placed=new List<Vector3>(3);
            int length=d.FinishPoint>0?d.FinishPoint:centers.Count;
            int count=length<320?2:3;
            for(int slot=0;slot<count;slot++)
            {
                int start=slot==0?Mathf.Min(29,length/6):slot*length/count;
                for(int trial=0;trial<22;trial++)
                {
                    int i=(start+trial/2*5)%length;
                    int side=(slot+trial)%2==0?1:-1;
                    float offset=d.Width*.5f+radius+(sky?18:water?7:4)+trial%3*4;
                    Vector3 p=centers[i]+rights[i]*offset*side;
                    float margin=d.Width*.5f+radius+2.5f;
                    if(!TrackDecorator.ClearOfRoad(centers,p,margin) ||
                        track.ShortcutPoints!=null && !TrackDecorator.ClearOfRoad(track.ShortcutPoints,p,margin)) continue;
                    if(sky) p.y+=5+slot*6;
                    else if(water) p.y=-.55f;
                    else
                    {
                        p.y=TrackTerrain.SampleHeight(p.x,p.z);
                        if(trial<18 && Mathf.Abs(p.y-centers[i].y)>8) continue;
                    }
                    bool near=false;
                    foreach(var prev in placed) if((prev-p).sqrMagnitude<90*90) near=true;
                    if(near) continue;
                    var obj=Build.MeshObject("Landmark "+kind,root,mesh,MatFactory.Scenery(Color.white),false);
                    var aim=centers[(i+length-9)%length]-p;
                    aim.y=0;
                    obj.transform.SetPositionAndRotation(p,Quaternion.LookRotation(aim));
                    SceneryChunks.Add(obj);
                    placed.Add(p);
                    break;
                }
            }
#if UNITY_STANDALONE || UNITY_EDITOR
            if(AutoShot.Active) Debug.Log($"LANDMARK {d.Name} {kind} count={placed.Count} tris={mesh.GetIndexCount(0)/3}");
#endif
        }

        readonly SceneryMeshBuilder mesh=new SceneryMeshBuilder();
        static readonly Color Steel=new Color(.18f,.24f,.29f), Sand=new Color(.89f,.64f,.36f),
            Red=new Color(.84f,.17f,.09f), Cream=new Color(1,.92f,.74f),
            Amber=new Color(1,.65f,.14f), Wood=new Color(.49f,.26f,.12f),
            Glass=new Color(.11f,.33f,.43f), Blue=new Color(.04f,.48f,.65f);
        const int Iron=RealLook.PaintedSteel, Board=RealLook.Planks;
        void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint)
            => mesh.AddFlatQuad(a,b,c,d,tint*.84f,tint*.84f,tint,tint);
        void Beam(Vector3 a,Vector3 b,float width,float depth,Color color,int surface=Iron)
        {
            Vector3 delta=b-a;
            Vector3 side=Vector3.Cross(Vector3.forward,delta).normalized*(width*.5f);
            Vector3 outwards=Vector3.Cross(delta,side).normalized*(depth*.5f);
            mesh.Surface=surface;
            Face(a+side+outwards,a-side+outwards,b-side+outwards,b+side+outwards,color);
            Face(a-side-outwards,a+side-outwards,b+side-outwards,b-side-outwards,color);
            Face(a+side-outwards,a+side+outwards,b+side+outwards,b+side-outwards,color);
            Face(a-side+outwards,a-side-outwards,b-side-outwards,b-side+outwards,color);
            Face(b+side+outwards,b-side+outwards,b-side-outwards,b+side-outwards,color);
            Face(a+side-outwards,a-side-outwards,a-side+outwards,a+side+outwards,color);
        }
        void Box(float x,float y,float z,float w,float h,float depth,Color c,int surface=Iron)
            => Beam(new Vector3(x,y-h*.5f,z),new Vector3(x,y+h*.5f,z),w,depth,c,surface);
        void Ring(float low,float high,float bottom,float top,Color color,int surface,Color? stripes=null)
        {
            mesh.Surface=surface;
            for(int k=0;k<16;k++)
            {
                float a=k*Mathf.PI/8,b=(k+1)*Mathf.PI/8;
                Vector3 u=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a)),v=new Vector3(Mathf.Sin(b),0,Mathf.Cos(b));
                Face(u*bottom+Vector3.up*low,v*bottom+Vector3.up*low,v*top+Vector3.up*high,
                    u*top+Vector3.up*high,k%2==0 && stripes.HasValue?stripes.Value:color);
            }
        }
        void Rail(float y,float radius,Color color)
        {
            Ring(y,y+.19f,radius,radius,color,Iron);
            Ring(y+1,y+1.12f,radius,radius,color,Iron);
            for(int k=0;k<12;k++)
                Box(Mathf.Sin(k*Mathf.PI/6)*radius,y+.52f,Mathf.Cos(k*Mathf.PI/6)*radius,.11f,1.12f,.11f,color);
        }

        Mesh BuildModel(Design kind)
        {
            mesh.SurfaceTint=.26f;
            switch(kind)
            {
                case Design.Beacon:
                    Ring(-6,1.7f,4.2f,3.6f,Steel,RealLook.StoneBlock);
                    for(int k=0;k<5;k++) Ring(1.7f+3*k,4.7f+3*k,3.2f-.28f*k,2.92f-.28f*k,
                        k%2==1?Red:Cream,RealLook.Plaster);
                    Ring(16.7f,17.25f,1.85f,2.8f,Steel,Iron);
                    Rail(17.25f,2.76f,Steel);
                    Ring(17.25f,19.9f,1.62f,1.62f,Amber,0,Cream);
                    for(int k=0;k<8;k++) Box(1.64f*Mathf.Sin(k*Mathf.PI/4),18.55f,1.64f*Mathf.Cos(k*Mathf.PI/4),.16f,2.7f,.16f,Steel);
                    Ring(19.9f,21.7f,2.21f,.01f,Red,Iron);
                    for(int i=0;i<3;i++) Box(0,4+5*i,3.03f-.46f*i,.74f,1.34f,.24f,Glass,0);
                    break;
                case Design.Mill:
                case Design.Confection:
                    bool sweet=kind==Design.Confection;
                    Ring(-5,2,4.9f,4.25f,sweet?Sand:Steel,sweet?RealLook.Biscuit:RealLook.StoneBlock);
                    Ring(2,13,4.25f,2.5f,Cream,sweet?RealLook.Icing:RealLook.Plaster,sweet?Red:Cream);
                    Ring(13,17,3.26f,.01f,Red,sweet?RealLook.HardCandy:RealLook.RoofTile);
                    Box(0,3,4.04f,1.6f,3,.4f,Wood,Board);
                    for(int s=-1;s<=1;s+=2) Box(2*s,7,2.7f,.86f,1.24f,.32f,Glass,0);
                    var hub=new Vector3(0,11.6f,4.8f);
                    for(int i=0;i<4;i++)
                    {
                        var q=Quaternion.Euler(0,0,31+90*i);
                        var dir=q*Vector3.up;
                        var side=q*Vector3.right;
                        Beam(hub,hub+dir*9,.34f,.35f,Wood,Board);
                        Beam(hub+dir*2+side*.8f,hub+dir*9+side*.8f,1.4f,.15f,sweet?Blue:Cream,RealLook.Linen);
                        for(int k=3;k<=9;k+=2)
                            Beam(hub+dir*k+Vector3.forward*.14f,hub+dir*k+side*1.6f+Vector3.forward*.14f,.09f,.12f,Wood,Board);
                    }
                    Box(0,11.6f,4,.94f,.94f,2.5f,Steel);
                    break;
                case Design.Balloon:
                    for(int i=0;i<10;i++)
                    {
                        float Radius(int step)=>.35f+6*Mathf.Sin(step*Mathf.PI*.098f);
                        Ring(4+i*1.5f,5.5f+i*1.5f,Radius(i),Radius(i+1),i==3?Red:Blue,RealLook.Linen,Cream);
                    }
                    Ring(19,19.2f,.86f,.01f,Red,RealLook.Linen);
                    Box(0,.5f,0,2.2f,1.4f,1.8f,Wood,Board);
                    for(int s=-1;s<=1;s+=2) Beam(new Vector3(s,1,0),new Vector3(s*1.8f,5.4f,0),.12f,.14f,Steel);
                    break;
                case Design.Chalet:
                    Box(0,0,0,11,9,7,Wood,Board);
                    Box(0,-1,0,11.7f,5,7.7f,Steel,RealLook.StoneBlock);
                    for(int s=-1;s<=1;s+=2)
                    {
                        Beam(new Vector3(6.8f*s,3.7f,0),new Vector3(0,8.7f,0),.55f,9,Red,RealLook.RoofTile);
                        for(int i=0;i<2;i++)
                        {
                            Box((2.3f+i*2)*s,3,3.57f,1.42f,1.79f,.14f,Cream,Board);
                            Box((2.3f+i*2)*s,3,3.66f,1.11f,1.5f,.1f,Amber,0);
                        }
                    }
                    mesh.Surface=Board;
                    for(int side=-1;side<=1;side+=2)
                        mesh.AddFlatTriangle(new Vector3(-5.5f*side,4.5f,3.5f*side),new Vector3(5.5f*side,4.5f,3.5f*side),
                            new Vector3(0,8.6f,3.5f*side),Wood,Wood,Wood);
                    Box(0,2.26f,3.68f,1.8f,4.5f,.3f,Blue,Board);
                    Box(3.35f,7,-1.6f,1.2f,5,1.22f,Steel,RealLook.StoneBlock);
                    break;
                default:
                    bool yard=kind==Design.Derrick;
                    int finish=yard?RealLook.RustMetal:Board;
                    for(int side=-1;side<=1;side+=2) for(int front=-1;front<=1;front+=2)
                    {
                        Beam(new Vector3(4.2f*side,-5,front*2.3f),new Vector3(2*side,14,front*2.3f),.48f,.45f,Steel,finish);
                        for(int i=0;i<3;i++) Beam(new Vector3((3.6f-.5f*i)*side,i*4,front*2.3f),
                            new Vector3((-3.1f+.5f*i)*side,i*4+4,front*2.3f),.26f,.23f,Wood,finish);
                    }
                    Box(0,13,0,6.9f,.6f,6.8f,Steel,finish);
                    Box(0,14.6f,0,5.4f,2.9f,5.1f,yard?Amber:Sand,yard?RealLook.Corrugated:Board);
                    Box(0,15,2.59f,4.6f,1.12f,.26f,Glass,0);
                    Ring(16,18.65f,4.6f,.04f,yard?Steel:Red,Iron);
                    Box(0,19.6f,0,.14f,4,.14f,Steel);
                    Box(1.35f,21,0,2.72f,1.16f,.11f,Red,RealLook.Linen);
                    break;
            }
            return mesh.ToMesh("Course "+kind);
        }
    }
}
