using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    // Shared geometry. Each finish is one mesh, including the fasteners and vents.
    internal static class PowerHardware
    {
        static Texture2D _brushed;

        internal static Material Steel
        {
            get
            {
                if (!_brushed)
                {
                    // Fine directional mill marks and broad, softer changes of finish.
                    const int size = 128;
                    _brushed = new Texture2D(size,size,TextureFormat.RGBA32,true)
                        { name = "Satin steel", filterMode = FilterMode.Trilinear };
                    var pixels = new Color32[size*size];
                    for (int y=0;y<size;y++)
                        for (int x=0;x<size;x++)
                        {
                            float brush = Mathf.PerlinNoise(x*.032f,y*.81f);
                            float value = .68f+.21f*brush+.075f*Mathf.Sin(y*.139f+x*.018f)
                                +.035f*Mathf.Cos(y*.32f-x*.033f);
                            pixels[y*size+x] = new Color(value,value,value,1);
                        }
                    _brushed.SetPixels32(pixels);
                    _brushed.Apply(true,true);
                }
                return MatFactory.BrushedSteel(_brushed);
            }
        }
        internal static Material Graphite => MatFactory.Solid(new Color(.115f,.15f,.19f), .53f, .48f);
        internal static Material Copper => MatFactory.Solid(new Color(.84f,.37f,.105f), .64f, .55f);
        internal static Material Energy => MatFactory.Glow(new Color(.105f,.86f,1f), 1.95f);

        internal static void Module(Transform root)
        {
            if (LookSettings.Level <= GraphicsLevel.Medium)
            {
                // Nearly thirty of these stand on a track: one piece each on phones that count every one of them.
                var one = Build.MeshObject("Cell", root, MeshKit.GetOrCreateShared("Hardware_Light", LightModule),
                    PaintedMesh.Material, false);
                Build.NoShadowRecursive(one);
                return;
            }
            Layer(root, "Casing", Graphite, Case);
            Layer(root, "Machined", Steel, Frame);
            Layer(root, "Contacts", Copper, Contacts);
            Layer(root, "Charge", Energy, Charge);
        }

        static void Layer(Transform root, string key, Material material, System.Action<Parts> build)
        {
            string name = "Hardware_" + key;
            var mesh = MeshKit.GetOrCreateShared(name, () =>
            {
                var part = new Parts();
                build(part);
                return part.Finish(name);
            });
            var go = Build.MeshObject(key, root, mesh, material, false);
            if (key != "Casing") Build.NoShadowRecursive(go);
        }

        // The same housing, frame, contacts and dial with a sixth of the triangles.
        static Mesh LightModule()
        {
            var p = new PaintedMesh();
            Color graphite = new Color(.115f,.15f,.19f), steel = new Color(.62f,.64f,.66f);
            void Chamfered(Vector3 at, float w, float h, float d, float cut)
            {
                var rim = new Vector2[8];
                for (int i = 0; i < 8; i++)
                {
                    // Clockwise from the top right, seen from the inspection face.
                    float sx = i < 4 ? 1 : -1, sy = i < 2 || i > 5 ? 1 : -1;
                    bool top = i == 0 || i == 3 || i == 4 || i == 7;
                    rim[i] = new Vector2(sx*(w*.5f-(top ? cut : 0)), sy*(h*.5f-(top ? 0 : cut)));
                }
                for (int i = 0; i < 8; i++)
                {
                    Vector2 a = rim[i], b = rim[(i+1)%8];
                    Vector3 fa = at+new Vector3(a.x,a.y,-d*.5f), fb = at+new Vector3(b.x,b.y,-d*.5f);
                    Vector3 depth = Vector3.forward*d;
                    p.Tri(at+Vector3.back*(d*.5f),fa,fb);
                    p.Quad(fa,fa+depth,fb+depth,fb);
                    p.Tri(at+Vector3.forward*(d*.5f),fb+depth,fa+depth);
                }
            }
            Vector3 On(float degrees, float r, float z, float lift = 0)
            {
                float a = degrees*Mathf.Deg2Rad;
                return new Vector3(Mathf.Cos(a)*r, Mathf.Sin(a)*r+lift, z);
            }
            void Arc(float from, float to, int steps, float inside, float outside, float z, float lift = 0)
            {
                float step = (to-from)/steps;
                for (int i = 0; i < steps; i++)
                {
                    float a = from+i*step, b = a+step;
                    if (inside > 0) p.Quad(On(b,inside,z,lift),On(b,outside,z,lift),On(a,outside,z,lift),On(a,inside,z,lift));
                    else p.Tri(new Vector3(0,lift,z),On(b,outside,z,lift),On(a,outside,z,lift));
                }
            }

            p.Use(graphite,.53f,.48f);
            Chamfered(Vector3.zero,1.45f,1.25f,.88f,.19f);
            Chamfered(Vector3.back*.45f,1.21f,1.05f,.08f,.13f);
            p.Use(new Color(.05f,.065f,.085f),.6f,.3f);
            Arc(0,360,18,0,.44f,-.50f);
            p.Use(steel,.66f,.86f);
            Arc(0,360,18,.43f,.487f,-.51f);
            for (int s = -1; s <= 1; s += 2)
            {
                p.Box(new Vector3(0,s*.60f,.01f), new Vector3(.96f,.116f,.87f));
                for (int h = -1; h <= 1; h += 2)
                    Chamfered(new Vector3(s*.553f,h*.424f,0),.39f,.435f,1.065f,.098f);
            }
            p.Use(new Color(.84f,.37f,.105f),.64f,.55f);
            for (int s = -1; s <= 1; s += 2)
                p.Box(new Vector3(s*.735f,0,-.10f), new Vector3(.10f,.62f,.74f));
            p.Use(new Color(.105f,.86f,1f),.5f,0,.9f);
            for (int q = 0; q < 4; q++) Arc(q*90+6,q*90+84,4,.352f,.42f,-.52f);
            for (int s = -1; s <= 1; s += 2)
                p.Box(new Vector3(s*.683f,0,-.50f), new Vector3(.06f,.36f,.06f));
            Arc(-53,178,8,.082f,.19f,-.52f,.125f);
            p.Quad(new Vector3(-.052f,.055f,-.52f),new Vector3(.051f,.055f,-.52f),
                new Vector3(.051f,-.116f,-.52f),new Vector3(-.052f,-.116f,-.52f));
            Arc(0,360,8,0,.062f,-.52f,-.229f);
            return p.Finish("Light cell");
        }

        /// <summary>Gold coin for the light looks, lying flat: a rim, a bright face with a raised middle, one material.</summary>
        internal static Mesh LightCoin()
        {
            return MeshKit.GetOrCreateShared("Coin_Light", () =>
            {
                const int steps = 14;
                var p = new PaintedMesh();
                Vector3 On(int i, float r, float y)
                {
                    float a = i*Mathf.PI*2/steps;
                    return new Vector3(Mathf.Cos(a)*r, y, Mathf.Sin(a)*r);
                }
                Color rim = new Color(.90f,.62f,.10f), face = new Color(1f,.80f,.16f);
                for (int i = 0; i < steps; i++)
                {
                    p.Use(rim,.75f,.55f,.10f);
                    p.Quad(On(i,.39f,-.05f),On(i,.39f,.05f),On(i+1,.39f,.05f),On(i+1,.39f,-.05f));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        int a = s > 0 ? i+1 : i, b = s > 0 ? i : i+1;
                        p.Use(rim,.75f,.55f,.10f);
                        p.Quad(On(a,.30f,s*.05f),On(a,.39f,s*.05f),On(b,.39f,s*.05f),On(b,.30f,s*.05f));
                        p.Use(face,.7f,.25f,.42f);
                        p.Tri(new Vector3(0,s*.075f,0),On(a,.30f,s*.045f),On(b,.30f,s*.045f));
                    }
                }
                return p.Finish("Light coin");
            });
        }

        // Local -Z is the inspection face. The housing has a raised lip and a
        // recessed cell with an insulated central socket.
        static void Case(Parts p)
        {
            p.Block(0,0,0, 1.45f,1.25f,.88f,.19f);
            p.Block(0,0,-.45f, 1.21f,1.05f,.08f,.13f);
            p.Ring(0,0,-.538f,.452f,0,32);
            for (int s = -1; s <= 1; s+=2)
            {
                p.Block(s*.7f,0,0,.16f,.78f,.75f,.045f);
                for (int k=-2;k<=2;k++) p.Block(s*.558f,k*.081f,-.516f,.127f,.039f,.026f,.009f);
                for (int h=-1;h<=1;h+=2)
                {
                    p.Ring(s*.563f,h*.433f,-.548f,.072f,0,16);
                    p.Ring(s*.563f,h*.433f,-.559f,.024f,0,6);
                }
                for (int k=-1;k<=1;k++)
                    p.Block(s*.781f,0,k*.12f,.036f,.48f,.065f,.014f);
            }
        }

        static void Frame(Parts p)
        {
            p.Ring(0,0,-.54f,.487f,.435f,32);
            for (int s=-1;s<=1;s+=2)
            {
                p.Block(0,s*.60f,.01f,.96f,.116f,.87f,.036f);
                p.Block(s*.557f,0,-.488f,.19f,.49f,.049f,.036f);
                for (int h=-1;h<=1;h+=2)
                {
                    p.Block(s*.553f,h*.424f,0,.39f,.435f,1.065f,.098f);
                    p.Ring(s*.563f,h*.433f,-.555f,.053f,.023f,6);
                    p.Ring(s*.563f,h*.433f,-.55f,.084f,.072f,16);
                }
            }
            for(int k=0;k<24;k++) p.Sector(k*15+2,k*15+9,.348f,.377f,-.545f);
        }

        static void Contacts(Parts p)
        {
            for(int s=-1;s<=1;s+=2)
            {
                p.Block(s*.68f,0,-.46f,.107f,.50f,.12f,.019f);
                p.Block(s*.794f,0,0,.024f,.71f,.09f,.008f);
                for(int k=-2;k<=2;k++)
                    p.Block(k*.112f,s*.558f,-.465f,.071f,.078f,.055f,.008f);
            }
        }

        static void Charge(Parts p)
        {
            for(int k=0;k<36;k++)
                if(k%9!=4) p.Sector(k*10,k*10+10,.379f,.431f,-.551f);
            for(int s=-1;s<=1;s+=2)
                p.Block(s*.683f,0,-.532f,.046f,.33f,.03f,.013f);
            // A single unlabelled reward. The readout never reveals the roll.
            for(int k=0;k<24;k++)
            {
                float a = -53f + k*9.625f;
                p.Sector(a,a+9.625f,.082f,.19f,-.56f,.125f);
            }
            p.Quad(new Vector3(.049f,.060f,-.56f), new Vector3(-.052f,-.015f,-.56f),
                new Vector3(.051f,-.075f,-.56f), new Vector3(.114f,-.027f,-.56f));
            p.Quad(new Vector3(-.052f,-.015f,-.56f),new Vector3(-.052f,-.116f,-.56f),
                new Vector3(.051f,-.116f,-.56f),new Vector3(.051f,-.075f,-.56f));
            p.Ring(0,-.229f,-.56f,.062f,0,16);
        }

        static Transform Turned(Transform parent, string key, Vector2[] profile, Material finish)
        {
            var mesh = MeshKit.GetOrCreateShared("Power_" + key, () => MeshKit.Lathe(profile, 24));
            return Build.MeshObject(key, parent, mesh, finish, false).transform;
        }

        internal static void Rocket(Transform root)
        {
            // Axial cross sections in metres. Colliders remain on the projectile root.
            var casing = Turned(root, "Airframe", new[] {
                new Vector2(-.68f,0), new Vector2(-.68f,.146f), new Vector2(-.54f,.203f),
                new Vector2(-.43f,.217f), new Vector2(.32f,.217f), new Vector2(.36f,.20f),
                new Vector2(.36f,0) }, Steel);
            casing.localRotation = Quaternion.Euler(0,-90,0);
            Turned(casing, "Radome", new[] {
                new Vector2(.35f,0), new Vector2(.35f,.209f), new Vector2(.46f,.203f),
                new Vector2(.62f,.162f), new Vector2(.8f,.074f), new Vector2(.855f,0) }, Graphite);
            Turned(casing, "Ferrule", new[] {new Vector2(.21f,.215f),new Vector2(.22f,.223f),
                new Vector2(.305f,.223f),new Vector2(.31f,.215f)}, Copper);
            Turned(casing, "Exhaust", new[] {new Vector2(-.77f,.11f), new Vector2(-.79f,.145f),
                new Vector2(-.75f,.163f), new Vector2(-.64f,.179f), new Vector2(-.61f,.19f),
                new Vector2(-.57f,.19f),new Vector2(-.57f,0)}, Graphite);
            Turned(casing, "Afterburner", new[] {new Vector2(-.774f,0),new Vector2(-.774f,.119f),
                new Vector2(-.73f,.13f)}, MatFactory.Glow(new Color(1f,.48f,.09f),2.2f));
            Layer(root,"Guidance", Graphite, p =>
            {
                for(int s=-1;s<=1;s+=2)
                {
                    p.Block(s*.215f,0,-.115f,.032f,.055f,.55f,.008f);
                    for (int i=0;i<4;i++) p.Block(s*.202f,.085f,-.28f+.05f*i,.019f,.039f,.029f,.005f);
                }
            });
            Layer(root,"Navigation", Energy, p =>
            {
                for(int s=-1;s<=1;s+=2) p.Block(s*.232f,0,.04f,.008f,.023f,.128f,.002f);
            });
            for(int i=0;i<4;i++)
            {
                var fin = Build.MeshObject("Stabilizer", root, PowerUpMeshes.RocketFin(), Graphite, false);
                fin.transform.localRotation = Quaternion.Euler(0,0,45+i*90);
                fin.transform.localScale = new Vector3(.87f,.87f,1);
            }
        }

        internal static void Magnet(Transform root)
        {
            Layer(root,"Bridge",Graphite,p =>
            {
                p.Block(0,0,0,1.38f,.276f,.40f,.06f);
                p.Block(0,0,-.19f,.42f,.41f,.15f,.07f);
                for(int s=-1;s<=1;s+=2)
                    p.Block(s*.53f,-.16f,0,.18f,.32f,.3f,.04f);
            });
            Layer(root,"Meter",Energy,p =>
            {
                for(int i=-1;i<=1;i++) p.Block(i*.082f,0,-.273f,.041f,.135f,.017f,.006f);
            });
            var coil = MeshKit.GetOrCreateShared("Power_inductor", () => MeshKit.Helix(.208f,.4f,7,112,.027f));
            for(int s=-1;s<=1;s+=2)
            {
                var spool = Turned(root,"Pole",new[] {new Vector2(-.26f,0),new Vector2(-.26f,.228f),
                    new Vector2(-.23f,.25f),new Vector2(-.2f,.25f),new Vector2(-.2f,.18f),
                    new Vector2(.2f,.18f),new Vector2(.2f,.25f),new Vector2(.23f,.25f),
                    new Vector2(.26f,.228f),new Vector2(.26f,0)}, Steel);
                spool.localPosition = new Vector3(s*.55f,0,0);
                var winding=Build.MeshObject("Winding",spool,coil,Copper,false);
                winding.transform.localRotation=Quaternion.Euler(0,0,-90);
                winding.transform.localPosition=Vector3.left*.2f;
            }
        }

        internal static Mesh Sweep()
        {
            return MeshKit.GetOrCreateShared("Power_range", () =>
            {
                var p=new Parts();
                for(int i=0;i<96;i++)
                {
                    float a=i*3.75f;
                    if(i%8<7) p.Sector(a,a+3.75f,.971f,1,0);
                    if(i%8==3) p.Sector(a,a+2.2f,.916f,.953f,0);
                }
                return p.Finish("Range");
            });
        }

        sealed class Parts
        {
            readonly List<Vector3> _verts = new List<Vector3>();
            readonly List<int> _indices = new List<int>();
            internal void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                int n=_verts.Count;
                _verts.Add(a); _verts.Add(b); _verts.Add(c);
                _indices.Add(n);
                _indices.Add(n+2);
                _indices.Add(n+1);
            }
            internal void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                Tri(a,b,c); Tri(a,c,d);
            }
            static Vector3 Polar(float degrees, float radius, float z)
            {
                float a=degrees*Mathf.Deg2Rad;
                return new Vector3(Mathf.Cos(a)*radius, Mathf.Sin(a)*radius,z);
            }
            internal void Sector(float start, float end, float inside, float outside, float z, float lift = 0)
            {
                Vector3 offset=Vector3.up*lift;
                Quad(offset+Polar(start,inside,z), offset+Polar(start,outside,z),
                    offset+Polar(end,outside,z), offset+Polar(end,inside,z));
            }
            internal void Ring(float x,float y,float z,float r,float hole,int count)
            {
                var origin=new Vector3(x,y,0);
                for(int i=0;i<count;i++)
                {
                    float a=i*360f/count, b=(i+1)*360f/count;
                    var v=origin+Polar(a,r,z);
                    var w=origin+Polar(b,r,z);
                    if(hole>0) Quad(origin+Polar(a,hole,z),v,w,origin+Polar(b,hole,z));
                    else Tri(origin+Vector3.forward*z,v,w);
                }
            }
            internal void Block(float x,float y,float z,float width,float height,float depth,float cut)
            {
                float w=width*.5f, h=height*.5f, t=depth*.5f;
                float bevel=Mathf.Min(cut*.39f,t*.43f);
                var rim=new[] {new Vector2(w,h-cut),new Vector2(w-cut,h),new Vector2(-w+cut,h),new Vector2(-w,h-cut),
                    new Vector2(-w,-h+cut),new Vector2(-w+cut,-h),new Vector2(w-cut,-h),new Vector2(w,-h+cut)};
                Vector3 Corner(int i,float dz,float inset)
                {
                    var q=rim[i%8];
                    return new Vector3(x+q.x-Mathf.Sign(q.x)*inset,y+q.y-Mathf.Sign(q.y)*inset,z+dz);
                }
                for(int i=0;i<8;i++)
                {
                    var a=Corner(i,-t,bevel); var b=Corner(i+1,-t,bevel);
                    var c=Corner(i,-t+bevel,0); var d=Corner(i+1,-t+bevel,0);
                    var e=Corner(i,t,0); var f=Corner(i+1,t,0);
                    Tri(new Vector3(x,y,z-t),a,b);
                    Quad(a,c,d,b); Quad(c,e,f,d);
                    Tri(new Vector3(x,y,z+t),f,e);
                }
            }
            internal Mesh Finish(string key)
            {
                var mesh=new Mesh { name=key };
                mesh.SetVertices(_verts);
                var uv = new Vector2[_verts.Count];
                for (int i=0;i<uv.Length;i++)
                {
                    var v=_verts[i];
                    uv[i]=new Vector2(v.x+v.z*.6f, v.y+v.z*.17f);
                }
                mesh.uv=uv;
                mesh.SetTriangles(_indices,0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
