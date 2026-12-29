using UnityEngine;

namespace CartoonRacer
{
    // Original, deterministic material maps for the track-bound powers.
    // These maps use no gameplay randomness, and are shared across casts.
    internal static class PowerSurfaces
    {
        static Texture2D _frost, _oil, _cloud;

        static Texture2D Map(string name, int w, int h, System.Func<float,float,Color> sample)
        {
            var tex = new Texture2D(w,h,TextureFormat.RGBA32,true)
                { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            var pixels = new Color32[w*h];
            for (int y=0;y<h;y++)
                for (int x=0;x<w;x++)
                    pixels[y*w+x] = sample((x+.5f)/w, (y+.5f)/h);
            tex.SetPixels32(pixels);
            tex.Apply(true,true);
            return tex;
        }

        static float Grain(float x, float y)
        {
            return .53f*Mathf.PerlinNoise(x,y) + .27f*Mathf.PerlinNoise(2.1f*x,2.1f*y)
                + .14f*Mathf.PerlinNoise(4.6f*x,4.6f*y) + .06f*Mathf.PerlinNoise(9*x,9*y);
        }

        internal static Material Track(bool frozen)
        {
            if (frozen && !_frost) _frost=Map("Cracked ice",128,384,Frost);
            if (!frozen && !_oil) _oil=Map("Oil film",128,384,Oil);
            return MatFactory.TransparentSurface(frozen ? _frost : _oil, Color.white,false,true,-2,.1f,.6f);
        }

        internal static Material WheelIce => MatFactory.TransparentSurface(Texture2D.whiteTexture,
            new Color(.41f,.86f,1,.68f),false,true,1);

        /// <summary>The flat swirls and the upright bands of the tornado, in the light of the place.</summary>
        internal static void Tornado(out Material disc, out Material band)
        {
            disc = MatFactory.TransparentSurface(FXTextures.VortexRing,
                new Color(0.53f, 0.60f, 0.68f, 0.38f) * PowerUpVFX.AirTint(), false, true, 2, 2.2f, 4.2f);
            band = MatFactory.TransparentSurface(Vortex,
                new Color(.86f,.9f,.96f,.86f) * PowerUpVFX.AirTint(), false, true, 1, 2.2f, 4.2f);
        }

        static float Edge(float x,float y,float n)
        {
            float d = Mathf.Min(Mathf.Min(x,1-x),Mathf.Min(y,1-y)*3);
            return Mathf.SmoothStep(0,1,Mathf.Clamp01((d-.044f+(n-.5f)*.23f)*22f));
        }

        static Color Oil(float x,float y)
        {
            float n = Grain(x*5+7, y*13);
            float flow = 43*n + 9*x + 11*y;
            var oil = new Color(.017f,.016f,.027f);
            float film = Mathf.SmoothStep(0,1,Mathf.Clamp01((n-.34f)*3.4f));
            var sheen = Color.Lerp(new Color(.06f,.22f,.24f),new Color(.47f,.14f,.30f),.5f+.5f*Mathf.Sin(flow));
            var c = Color.Lerp(oil,sheen,film*film);
            c.a = Edge(x,y,n)*.94f;
            return c;
        }

        static Color Frost(float x,float y)
        {
            float n=Grain(7*x,24*y);
            float u=x*5+n*.65f, v=y*18+n*.44f;
            float d1=9,d2=9;
            int a=Mathf.FloorToInt(u), b=Mathf.FloorToInt(v);
            for(int i=a-1;i<=a+1;i++)
                for(int j=b-1;j<=b+1;j++)
                {
                    float dx=i+Mathf.Repeat(Mathf.Sin(i*23+j*73)*1324f,1)-u;
                    float dy=j+Mathf.Repeat(Mathf.Sin(i*91+j*37)*4892f,1)-v;
                    float d=dx*dx+dy*dy;
                    if (d<d1) { d2=d1; d1=d; }
                    else if (d<d2) d2=d;
                }
            float seam=Mathf.Clamp01(1-(d2-d1)*14);
            var ice=Color.Lerp(new Color(.025f,.44f,.71f),new Color(.8f,.99f,1f),n*.88f+seam*.72f);
            ice.a=Edge(x,y,n)*(.72f+n*.19f+seam*.09f);
            return ice;
        }

        internal static GameObject Storm(Transform root)
        {
            if (!_cloud) _cloud=Map("Storm bank",192,96,(x,y) =>
            {
                float n=Grain(x*9, y*4.2f);
                float d=(x-.5f)*(x-.5f)*4+(y-.5f)*(y-.5f)*4;
                Color c=Color.Lerp(new Color(.085f,.125f,.18f),new Color(.63f,.72f,.81f),n*.66f+y*.28f);
                c.a=Mathf.Clamp01((n*1.55f-d)*2.1f);
                return c;
            });
            var smoke=MatFactory.TransparentSurface(_cloud,Color.white,false,true,1);
            for(int i=0;i<5;i++)
            {
                var card=Build.MeshObject("Cloud",root,FX.QuadMesh(),smoke,false);
                card.transform.localPosition=new Vector3((i-2)*3.6f,4.35f+Mathf.Cos(i*4)*.54f,Mathf.Sin(i*3)*1.4f);
                card.transform.localScale=new Vector3(12.5f,5.72f,1);
                card.transform.localRotation=Quaternion.Euler(0, i*33f-66, i%2==0 ? 4 : -4);
                Build.NoShadowRecursive(card);
            }
            var flash=Build.Empty("Discharge",root);
            for(int i=-1;i<=1;i++)
            {
                var arc = Bolt(flash.transform, 18, .082f);
                var glow = Bolt(flash.transform, 18, .22f, true);
                float x = i*5.75f;
                for(int k=0;k<18;k++)
                {
                    x += .48f * Mathf.Sin(23*i + k*28.59f)*Mathf.Cos(k*2.34f+3*i);
                    var point = new Vector3(x, 4.84f-k*.28f, -1.08f+.25f*Mathf.Cos(k*29+i));
                    arc.SetPosition(k, point);
                    glow.SetPosition(k, point);
                    if (k==6 || k==10)
                    {
                        var fork=Bolt(flash.transform,7,.035f);
                        for(int step=0;step<7;step++)
                        {
                            fork.SetPosition(step,point);
                            point += new Vector3((k==6 ? -.15f : .16f)+.19f*Mathf.Sin(i+step*23),-.135f,.06f);
                        }
                    }
                }
            }
            return flash;
        }

        static LineRenderer Bolt(Transform root,int count,float width,bool halo=false)
        {
            var line=Build.Empty("Arc",root).AddComponent<LineRenderer>();
            line.useWorldSpace=false;
            line.sharedMaterial=halo
                ? MatFactory.TransparentSurface(Texture2D.whiteTexture,new Color(.22f,.55f,1f,.22f),true,true,3)
                : MatFactory.Glow(new Color(.58f,.84f,1),2.25f);
            line.startWidth=width;
            line.endWidth=width*.17f;
            line.positionCount=count;
            return line;
        }

        static Texture2D _vortex;
        internal static Texture2D Vortex
        {
            get
            {
                if (!_vortex) _vortex=Map("Wind shear",192,64,(x,y) =>
                {
                    float n=Grain(x*5, y*4+x*7);
                    float t=Mathf.Sin(18*y-12*x+5*n);
                    var c=Color.Lerp(new Color(.27f,.31f,.35f), new Color(.93f,.94f,.96f),n+.32f*t);
                    c.a=Mathf.Clamp01(.37f+.55f*t+.52f*n)*Mathf.Sin(Mathf.PI*y);
                    return c;
                });
                return _vortex;
            }
        }

        internal static void Whirlpool(Transform root)
        {
            var tint = new Color(.58f,.88f,.98f,.7f);
            for(int j=0;j<3;j++)
            {
                var arm=Build.Empty("Current",root).AddComponent<LineRenderer>();
                arm.useWorldSpace=false;
                arm.sharedMaterial=MatFactory.TransparentSurface(FXTextures.WakeFoam,new Color(.7f,.93f,1f,.55f),false,true,1);
                arm.startWidth=1.35f;
                arm.endWidth=.32f;
                arm.positionCount=84;
                for(int i=0;i<84;i++)
                {
                    float a=i*.129f+j*2.0944f;
                    float r=1+i*.153f+.16f*Mathf.Cos(a*7);
                    arm.SetPosition(i,new Vector3(Mathf.Cos(a)*r,.32f+.15f*Mathf.Cos(a*3),Mathf.Sin(a)*r));
                }
            }
            var swirl=Build.MeshObject("Foam",root,FX.HorizontalQuadMesh(),
                MatFactory.TransparentSurface(FXTextures.VortexRing,tint,false,true,2),false);
            swirl.transform.localPosition=Vector3.up*.36f;
            swirl.transform.localScale=new Vector3(22,1,22);
            Build.NoShadowRecursive(swirl);
        }

        internal static void ImpactBarrier(Transform root,float width)
        {
            int count=Mathf.Max(3,Mathf.RoundToInt(width/2.65f));
            float pitch=width/count;
            var pad=MeshKit.GetOrCreateShared("FoamPad",()=>MeshKit.RoundedBox(Vector3.one,.10f,2));
            var bumper=MatFactory.Solid(new Color(.18f,.3f,.36f),.46f,.18f);
            var stripe=MatFactory.Solid(new Color(.93f,.52f,.10f),.55f,.12f);
            for(int j=0;j<count;j++)
            {
                float x=(j+.5f)*pitch-width*.5f;
                var panel=Build.Empty("Panel",root).transform;
                var block=Build.MeshObject("Absorber",panel,pad,bumper,false);
                block.transform.localPosition=new Vector3(x,1.91f,0);
                block.transform.localScale=new Vector3(pitch-.055f,3.72f,1.32f);
                for(int s=-1;s<=1;s+=2)
                {
                    Build.Part("Band",PrimitiveType.Cube,panel,new Vector3(x,1.9f+s*1.37f,0),
                        new Vector3(pitch-.04f,.31f,1.44f),PowerHardware.Graphite);
                    Build.Part("Reflector",PrimitiveType.Cube,panel,new Vector3(x,1.9f+s*1.37f,-.73f),
                        new Vector3(pitch*.72f,.058f,.035f),PowerHardware.Energy);
                    Build.Part("Marking",PrimitiveType.Cube,panel,new Vector3(x,1.9f+s*.42f,-.68f),
                        new Vector3(.3f,1.22f,.052f),stripe,Vector3.forward*(s*42));
                }
            }
        }
    }
}
