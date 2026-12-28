using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    public sealed partial class CourseEvents
    {
        // Per-course geometry. All offsets follow the centre spline. No additional
        // colliders, lane changes or calls to the gameplay random number generator.
        enum Finish { Ford, Surf, Sand, Silt, Stubble, Cinder, Breaker }
        Material _shoal;
        readonly System.Collections.Generic.List<Mesh> _surfaces = new System.Collections.Generic.List<Mesh>();

        void OnDestroy()
        {
            foreach (var mesh in _surfaces) if (mesh) Destroy(mesh);
            if (_shoal) Destroy(_shoal);
        }

        Material ShallowWater(bool creek)
        {
            if (_shoal) return _shoal;
            _shoal = new Material(WaterSkyDecorator.GetWaterMaterial(_track.Definition));
            _shoal.name = creek ? "Creek shallows" : "Shore break";
            if (!_shoal.HasProperty("_RealWater")) return _shoal;
            _shoal.SetFloat("_RealWater", RealLook.ActiveFor(_track.Definition) ? 1f : 0f);
            _shoal.SetFloat("_WaveAmp", 0);
            _shoal.SetFloat("_RippleScale", creek ? .21f : .16f);
            _shoal.SetFloat("_RippleStrength", creek ? .36f : .42f);
            _shoal.SetFloat("_FoamStrength", creek ? .46f : .9f);
            _shoal.SetFloat("_FoamScale", .48f);
            _shoal.SetFloat("_ChocoAmount", 0);
            _shoal.SetFloat("_FresnelStrength", .59f);
            if (creek)
            {
                _shoal.SetColor("_ShallowColor", new Color(.29f,.38f,.27f));
                _shoal.SetColor("_DeepColor", new Color(.055f,.22f,.21f));
                _shoal.SetColor("_SkyTintColor",new Color(.65f,.76f,.72f));
                _shoal.SetColor("_BankMirror",new Color(.12f,.22f,.16f,.34f));
                _shoal.SetColor("_FoamColor", new Color(.79f,.84f,.7f));
                _shoal.SetFloat("_GlintIntensity",.82f);
                _shoal.SetFloat("_StormFactor",0);
            }
            return _shoal;
        }

        void Install(Transform root, SceneryMeshBuilder builder, string name)
        {
            var mesh = builder.ToMesh(name);
            _surfaces.Add(mesh);
            Build.MeshObject(name,root,mesh,MatFactory.Scenery(Color.white),false);
        }

        // Fasten individual boards to stringers. The end of the deck is the
        // point where the race event applies its launch impulse.
        void Ramp(Transform p, float rise)
        {
            var b = new SceneryMeshBuilder();
            var dark = new Color(.25f,.15f,.08f);
            var oak = new Color(.54f,.38f,.22f);
            var iron = new Color(.23f,.23f,.22f);
            var paint = new Color(.98f,.60f,.10f);
            b.Surface = RealLook.Planks;
            for (int i=0; i<12; ++i)
            {
                float t = (i+.5f)/12;
                float y = rise*t;
                float z = 4*t-4;
                var tone = Color.Lerp(oak,dark,.12f + .1f*Mathf.Sin(i*14f));
                GreenWorldMeshes.AddAxisBox(b,-5,5,y-.12f,y+.06f,z-.165f,z+.165f,dark,tone,tone);
            }
            for (int s=-1; s<=1; s+=2)
            {
                b.Surface = RealLook.RustMetal;
                GreenWorldMeshes.AddOrientedBeam(b,new Vector3(s*4.9f,0,-4),new Vector3(s*4.9f,rise,0),
                    .11f,.13f,iron,dark,Vector3.up);
                b.Surface = RealLook.None;
                for (int n=0; n<3; n++)
                {
                    float z = -1.12f*n;
                    float y = rise*(1+z*.25f)+.14f;
                    GreenWorldMeshes.AddOrientedBeam(b,new Vector3(0,y,z),new Vector3(1.56f*s,y-rise*.22f,z-.88f),
                        .15f,.012f,paint,paint,Vector3.up);
                    GreenWorldMeshes.AddAxisBox(b,4.76f*s-.1f,4.76f*s+.1f,y-.08f,y+.04f,z-.13f,z+.13f,iron,paint,paint);
                }
            }
            Install(p,b,"Launch deck");
        }

        void MineCart(Transform p,int site)
        {
            var b = new SceneryMeshBuilder();
            var dark = new Color(.135f,.14f,.15f);
            var iron = new Color(.34f,.31f,.28f);
            var oak = new Color(.50f,.32f,.18f);
            b.Surface = RealLook.Planks;
            for (int k=-6; k<=6; k++)
                GreenWorldMeshes.AddAxisBox(b,k*1.5f-.19f,k*1.5f+.19f,.014f,.06f,-1.39f,1.39f,dark,oak,oak);
            b.Surface = RealLook.TreadPlate;
            float span = _road.Width*.5f+1;
            for (int s=-1;s<=1;s+=2)
                GreenWorldMeshes.AddAxisBox(b,-span,span,.055f,.13f,s-.07f,s+.07f,dark,iron,iron);
            Install(Anchor("Rails",site),b,"Rails and sleepers");
            b = new SceneryMeshBuilder();
            b.Surface = RealLook.Planks;
            for (int n=0;n<4;n++)
            {
                float y = .64f + n*.30f, x=1.19f+n*.08f, z=.87f+n*.06f;
                GreenWorldMeshes.AddAxisBox(b,-x,x,y,y+.28f,-z,z,dark,oak,oak,true);
            }
            for (int s=-1;s<=1;s+=2)
            {
                b.Surface = RealLook.RustMetal;
                GreenWorldMeshes.AddAxisBox(b,-1.53f,1.53f,1.76f,1.9f,s*1.05f-.05f,s*1.05f+.05f,dark,iron,iron);
                for(int k=-1;k<=1;k+=2)
                {
                    var hub=new Vector3(k*.91f,.46f,s);
                    FoliageMeshes.AddSmoothCylinder(b,hub,hub+Vector3.forward*(.2f*s),.355f,.37f,14,dark,iron,true,true);
                    FoliageMeshes.AddSmoothCylinder(b,hub+Vector3.forward*(.21f*s),hub+Vector3.forward*(.27f*s),
                        .15f,.12f,10,dark,oak,true,true);
                    GreenWorldMeshes.AddOrientedBeam(b,new Vector3(1.05f*k,.65f,.92f*s),new Vector3(1.16f*k,1.84f,1.11f*s),
                        .078f,.054f,dark,iron,Vector3.forward);
                }
            }
            Install(p,b,"Ore hopper");
            for (int n=0;n<7;n++)
            {
                var ore = Build.MeshObject("Ore",p,SceneryMeshes.SmallRock(n%3),MatFactory.Scenery(Color.white),false);
                ore.transform.localPosition = new Vector3(Mathf.Sin(n*7.8f)*.8f,1.79f,Mathf.Cos(n*5f)*.62f);
                ore.transform.localScale = new Vector3(.72f,.56f,.71f);
                ore.transform.localRotation = Quaternion.Euler(0,n*137f,0);
            }
        }

        void Mist(Transform parent,bool snow,bool wind)
        {
            Color color = wind ? new Color(.77f,.92f,1,.44f) :
                snow ? new Color(.91f,.95f,1f,.50f) : new Color(.87f,.61f,.35f,.36f);
            var material = MatFactory.ParticleAlpha(wind ? FXTextures.SparkStreak : FXTextures.SoftPuff,
                color,1,true);
            for (int k=0; k<(wind ? 11 : 16); k++)
            {
                float t = k*2.39996f;
                var at = new Vector3(Mathf.Cos(t)*_road.Width*.28f, (wind ? 5f : 2.1f)+1.75f*Mathf.Sin(t),k*.82f-3f);
                var scale = wind ? new Vector3(.12f,5.5f,1) : new Vector3(11+2*Mathf.Sin(t),6.7f,1);
                var q=Build.Part("Drift",PrimitiveType.Quad,parent,at,scale,material,
                    new Vector3(0,Mathf.Sin(t)*32f,wind ? 84 : Mathf.Cos(t)*20));
                var mr=q.GetComponent<MeshRenderer>();
                mr.shadowCastingMode=ShadowCastingMode.Off;
                mr.receiveShadows=false;
            }
        }

        void GroundPatch(Transform root, int center, Finish finish, float left, float right)
        {
            bool breaker = finish == Finish.Breaker;
            bool wet = breaker || finish == Finish.Ford || finish == Finish.Surf;
            bool lava = finish == Finish.Cinder;
            bool mud = finish == Finish.Silt;
            int span = lava ? 18 : ForkSpan;
            int rows = breaker ? 17 : 4 * span + 1;
            int cols = breaker ? 37 : wet ? 17 : 9;
            var mesh = new Mesh { name = finish.ToString() };
            var vertices = new Vector3[rows*cols];
            var tint = new Color[vertices.Length];
            var uv = new Vector2[vertices.Length];
            var faces = new int[(cols-1)*(rows-1)*6];
            int tri = 0;
            for (int j=0; j<rows; j++)
            {
                float f = j/(rows-1f);
                float sample = center + (f*2-1)*span;
                int i = Mathf.FloorToInt(sample);
                var edge = Vector3.Lerp(_road.Right(i),_road.Right(i+1),sample-i).normalized;
                var origin = Vector3.Lerp(_road.Point(i),_road.Point(i+1),sample-i);
                float fade = Mathf.SmoothStep(0,1,Mathf.Min(f,1-f)*14f);
                float bend = .15f*Mathf.Sin(j*.37f) + .11f*Mathf.Sin(j*1.17f);
                for (int k=0; k<cols; k++)
                {
                    int v = j*cols+k;
                    float x = k/(cols-1f);
                    float n = Mathf.PerlinNoise(j*.22f+13f,k*.46f+7f);
                    float tex = Mathf.PerlinNoise(j*.77f+4f,k*1.62f);
                    float rim = Mathf.Min(1f,Mathf.Min(x,1f-x)*5f);
                    float depth = rim*fade;
                    float offset = Mathf.Lerp(left,right,x) + bend * (lava ? 1.7f : 1) + (tex-.5f)*.23f;
                    if (finish == Finish.Ford || mud)
                        offset += (.27f*Mathf.Sin(f*27f) + .14f*Mathf.Sin(f*58f)) * x;
                    float h = .065f + (tex-.5f)*.022f;
                    Color color;
                    if (wet)
                    {
                        h = .094f + .012f*Mathf.Sin(j*.85f+k*.9f) + .017f*n;
                        float foam = (1-depth)*(.52f+tex*.46f);
                        color = new Color(.06f+depth*(.45f+.32f*n),foam,0,0);
                    }
                    else if (lava)
                    {
                        float seam = Mathf.Pow(Mathf.Clamp01(1-Mathf.Abs(n-.53f)*8),2);
                        h += tex*.07f;
                        color = Color.Lerp(new Color(.14f,.032f,.014f),new Color(1,.59f,.14f),seam);
                    }
                    else
                    {
                        float track = Mathf.Pow(Mathf.Abs(Mathf.Cos(x*6.28f)),6);
                        Color dry = mud ? new Color(.39f,.32f,.23f) :
                            finish == Finish.Stubble ? new Color(.75f,.60f,.35f) : new Color(.90f,.78f,.56f);
                        color = dry * (.75f + n*.36f - track*.11f);
                        color.a = 1;
                        if (mud) h = .047f + .021f * n;
                    }
                    if (breaker)
                    {
                        float roll = Mathf.Exp(-Mathf.Pow((f-.55f+(n-.5f)*.12f)*5f,2f));
                        float crest = roll*rim;
                        vertices[v] = new Vector3(Mathf.Lerp(left,right,x),crest*(.69f+tex*.28f)-.19f,
                            (f-.5f)*8f+Mathf.Sin(x*14)*.29f);
                        color = new Color(.43f, Mathf.Clamp01(crest*(.84f+tex*.9f)),0,0);
                    }
                    else
                    {
                        // Sink the perimeter under the road for a feathered bank.
                        float fringe = Mathf.Min(fade,rim*2f);
                        vertices[v] = origin + edge*offset + Vector3.up*(h-(1-fringe)*.17f);
                    }
                    tint[v] = color;
                    uv[v] = new Vector2(offset*.34f,j*.45f);
                    if (j==0 || k==0) continue;
                    faces[tri++]=v-cols-1; faces[tri++]=v-1; faces[tri++]=v-cols;
                    faces[tri++]=v-cols; faces[tri++]=v-1; faces[tri++]=v;
                }
            }
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.colors = tint;
            mesh.triangles = faces;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            _surfaces.Add(mesh);
            int layer = mud ? RealLook.Mud : finish == Finish.Stubble ? RealLook.DirtRoad : RealLook.BeachSand;
            var mat = wet ? ShallowWater(finish == Finish.Ford) : lava ? RealLook.Glow(new Color(1f,.55f,.12f),2f)
                : RealLook.ActiveFor(_track.Definition) ? RealLook.Surface(layer) : MatFactory.Scenery(Color.white);
            // These are overlays on an existing driveable surface. "Sand" alone
            // identifies a solid island in TrackDecorator and the physics audit.
            var obj = Build.MeshObject("Surface overlay " + mesh.name,root,mesh,mat,false);
            obj.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
