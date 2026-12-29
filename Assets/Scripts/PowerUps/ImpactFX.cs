using System.Collections;
using UnityEngine;

namespace CartoonRacer
{
    // The geometry is visual only. RaceField and the vehicle controllers own all contacts.
    internal static class ImpactFX
    {
        static readonly Color Ice = new Color(.26f,.86f,1f);
        static readonly Color Hot = new Color(1f,.52f,.1f);

        internal static LineRenderer Line(Transform root, Color tint, float width, int count)
        {
            var l = Build.Empty("Power streak", root).AddComponent<LineRenderer>();
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            l.receiveShadows = false;
            Set(l, tint, width, count);
            return l;
        }

        static void Set(LineRenderer l, Color tint, float width, int count)
        {
            l.useWorldSpace = false;
            l.positionCount = count;
            l.startWidth = width;
            l.endWidth = width * .14f;
            l.sharedMaterial = MatFactory.Glow(tint, 1.8f);
        }

        /// <summary>The short streaks of a hit. They are kept and used again: a hit in a full field needs a dozen at once.</summary>
        sealed class Streaks : MonoBehaviour
        {
            const int Most = 36;
            static Streaks _pool;
            readonly LineRenderer[] _lines = new LineRenderer[Most];
            readonly float[] _until = new float[Most];

            internal static Streaks Pool
            {
                get
                {
                    if (!_pool) _pool = new GameObject("CR_Streaks").AddComponent<Streaks>();
                    return _pool;
                }
            }

            internal void Fill(int count)
            {
                for (int i = 0; i < count; i++)
                    if (!_lines[i]) Make(i);
            }

            void Make(int i)
            {
                _lines[i] = Line(transform, Hot, .06f, 2);
                _lines[i].gameObject.SetActive(false);
            }

            internal LineRenderer Take(Color tint, float width, int count, float seconds)
            {
                int best = 0;
                for (int i = 0; i < Most; i++)
                {
                    if (!_lines[i] || !_lines[i].gameObject.activeSelf) { best = i; break; }
                    if (_until[i] < _until[best]) best = i;
                }
                if (!_lines[best]) Make(best);
                var l = _lines[best];
                Set(l, tint, width, count);
                l.gameObject.SetActive(true);
                _until[best] = Time.time + seconds;
                enabled = true;
                return l;
            }

            void LateUpdate()
            {
                bool any = false;
                for (int i = 0; i < Most; i++)
                {
                    if (!_lines[i] || !_lines[i].gameObject.activeSelf) continue;
                    if (Time.time >= _until[i]) _lines[i].gameObject.SetActive(false);
                    else any = true;
                }
                enabled = any;
            }
        }

        internal static void FillPool() => Streaks.Pool.Fill(16);

        internal static void Tracer(Transform projectile, Color color, float width, float length)
        {
            var l = Line(projectile,color,width,2);
            l.SetPosition(0,Vector3.zero);
            l.SetPosition(1,Vector3.back * length);
        }

        // A fan of hot fragments is kept at the point of impact rather than following the car.
        internal static void Sparks(Vector3 point, Vector3 normal)
        {
            FX.Burst(point,Hot,17,7,.38f,.43f);
            var up = Vector3.up;
            var side = Vector3.Cross(normal.normalized,up);
            for (int i=0; i<4; i++)
            {
                var spark = Streaks.Pool.Take(i%2==0 ? Hot : new Color(1,.91f,.48f), .065f, 3, .09f+i*.021f);
                Vector3 dir = normal.normalized * .65f + side * ((i-1.5f)*.68f) + up * (.28f + .25f * (i%3));
                spark.transform.SetPositionAndRotation(point, Quaternion.identity);
                spark.SetPosition(0,Vector3.zero);
                spark.SetPosition(1,dir*.7f);
                spark.SetPosition(2,dir*1.5f - up*.16f);
            }
        }

        internal static void Deflect(CarController car, Vector3 incoming)
        {
            Vector3 normal = incoming.sqrMagnitude > .01f ? -incoming.normalized : -car.transform.forward;
            var p = car.transform.position + Vector3.up + normal * 2.05f;
            PowerUpVFX.ShieldAbsorbSpark(p);
            Sparks(p,normal);
            car.StartCoroutine(Ripple(car,p,normal));
        }

        static IEnumerator Ripple(CarController car,Vector3 p,Vector3 normal)
        {
            var ring = RaceField.Ring(car.transform,1,Ice);
            ring.position = p;
            ring.rotation = Quaternion.FromToRotation(Vector3.up,normal);
            Object.Destroy(ring.gameObject,.29f);
            for (float t=0; t<.27f && ring; t+=Time.deltaTime)
            {
                ring.localScale = Vector3.one * (.32f + t*5.6f);
                yield return null;
            }
        }

        internal static IEnumerator Charge(CarController owner,PowerUpUser target,RaceAttack shot)
        {
            var beam = Line(owner.transform,Ice,.19f,14);
            beam.useWorldSpace = true;
            Object.Destroy(beam.gameObject,1);
            float start=shot.WarnedAt;
            while (beam && target && target.Charging(shot) && !shot.Cancelled)
            {
                float t=Mathf.Clamp01((Time.time-start)/.8f);
                for(int i=0;i<14;i++)
                {
                    float f=i/13f * t;
                    var p=Vector3.Lerp(owner.transform.position,target.transform.position,f);
                    p+=Vector3.up*(1.05f + Mathf.Sin(Mathf.PI*f)*2.6f);
                    p+=owner.transform.right*(Mathf.Sin(f*29-Time.time*19)*.21f);
                    beam.SetPosition(i,p);
                }
                beam.endWidth=.12f+.22f*t;
                yield return null;
            }
            if (beam) Object.Destroy(beam.gameObject);
        }

        internal static IEnumerator Discharge(CarController car,Vector3 source)
        {
            var bolt=Line(car.transform,new Color(.47f,.53f,1),.28f,16);
            var core=Line(bolt.transform,Color.white,.105f,16);
            bolt.useWorldSpace=core.useWorldSpace=true;
            Object.Destroy(bolt.gameObject,.46f);
            for (int s=-1;s<=1;s+=2)
                Sparks(car.transform.position + car.transform.right*(s*2.2f),car.transform.right*s);
            for (float t=0;t<.45f && bolt;t+=Time.deltaTime)
            {
                Vector3 end=car.transform.position+Vector3.up*.75f;
                for (int j=0;j<16;j++)
                {
                    float f=j/15f;
                    var zig = new Vector3(Mathf.Cos(j*27.4f+t*32), Mathf.Sin(j*14.4f), Mathf.Sin(j*61+t*26));
                    Vector3 p=Vector3.Lerp(source,end,f)+zig*(.78f*Mathf.Sin(Mathf.PI*f));
                    bolt.SetPosition(j,p);
                    core.SetPosition(j,p);
                }
                bolt.widthMultiplier=core.widthMultiplier=1-t/.45f;
                yield return null;
            }
        }

        internal static IEnumerator Transfer(CarController donor,CarController car)
        {
            var token=Build.Part("Stolen item",PrimitiveType.Cube,car.transform,Vector3.zero,
                Vector3.one*.7f,PowerHardware.Steel).transform;
            Build.Part("Band",PrimitiveType.Cube,token,Vector3.zero,new Vector3(1.06f,.34f,1.06f),PowerHardware.Energy);
            var trail=Line(token,Ice,.16f,7);
            trail.useWorldSpace=true;
            Object.Destroy(token.gameObject,.58f);
            for(float t=0; t<.55f && donor && token;t+=Time.deltaTime)
            {
                for(int i=0;i<7;i++)
                {
                    float f=Mathf.Clamp01((t-i*.031f)/.55f);
                    var p=Vector3.Lerp(donor.transform.position,car.transform.position,f)
                        + Vector3.up*(1.4f+2.75f*Mathf.Sin(Mathf.PI*f));
                    trail.SetPosition(i,p);
                    if(i==0) token.position=p;
                }
                token.Rotate(0,430*Time.deltaTime,240*Time.deltaTime);
                yield return null;
            }
            if(token) Object.Destroy(token.gameObject);
            PowerUpVFX.GhostActivatePop(car.transform.position+Vector3.up);
        }

        internal static void Skid(CarController car,Vector3 incoming)
        {
            if(car.Vehicle==VehicleType.Plane || car.Vehicle.IsWater()) return;
            Vector3 side=Vector3.Dot(incoming,car.transform.right)>0 ? -car.transform.right : car.transform.right;
            Vector3 p=car.transform.position+side*.93f-car.transform.forward*1.2f+Vector3.up*.24f;
            FX.Burst(p,new Color(.43f,.41f,.38f),21,4,.52f,.62f);
        }

        internal static void Spray(CarController car)
        {
            for (int side=-1;side<=1;side+=2)
            {
                var p=car.transform.position + car.transform.right * side * 1.25f;
                FX.Burst(p,new Color(.72f,.92f,1),34,6,.65f,.68f,1);
            }
        }

        internal static void Warp(CarController car)
        {
            // Draw only the last few metres, even for very long jumps through a bend.
            var t=car.transform;
            for(int i=0;i<7;i++)
            {
                float a = i * (2*Mathf.PI/7);
                var l=Streaks.Pool.Take(i%2==0 ? Ice : new Color(.54f,.42f,1f),.105f,2,.23f);
                l.transform.SetPositionAndRotation(t.position+Vector3.up,t.rotation);
                var edge=new Vector3(Mathf.Cos(a),Mathf.Sin(a)*.72f,0);
                l.SetPosition(0,edge*2.6f+Vector3.forward*3);
                l.SetPosition(1,edge*1.65f+Vector3.back*9);
            }
        }
    }

    public partial class PowerUpUser
    {
        // Reuse attached effects over the full race, including successive pickups.
        LineRenderer[] _jets, _fieldArcs;
        Transform _rime;
        static readonly Color JetBlue=new Color(.12f,.64f,1);
        static readonly Color Flux=new Color(.07f,.9f,1);
        void UpdatePowerVisuals()
        {
            if (!_car) return;
            if (_car.BoostTimer > 0 && _car.Visual)
            {
                var v=_car.Visual;
                if (_jets==null || !_jets[0])
                {
                    _jets=new LineRenderer[v.OnePipe?2:4];
                    for(int i=0;i<_jets.Length;i++)
                    {
                        var jet=ImpactFX.Line(v.EffectFrame,i%2==0?JetBlue:new Color(.92f,.98f,1),i%2==0?.39f:.18f,3);
                        var origin=v.FlameAt;
                        if(i>=2)origin.x=-origin.x;
                        jet.transform.localPosition=origin;
                        _jets[i]=jet;
                    }
                }
                float strength=Mathf.Min(1,_car.BoostTimer*3);
                for(int i=0;i<_jets.Length;i++)
                {
                    var l=_jets[i];
                    l.enabled=true;
                    float length=strength*(2.4f+.26f*Mathf.Sin(53*Time.time+i/2))*(i%2==0?1:.72f);
                    l.widthMultiplier=strength;
                    l.SetPosition(0,Vector3.zero);
                    l.SetPosition(1,Vector3.back*length*.45f);
                    l.SetPosition(2,Vector3.back*length + Vector3.up*.065f);
                }
            }
            else if (_jets!=null && _jets[0] && _jets[0].enabled)
                foreach(var l in _jets) l.enabled=false;

            if (_car.MagnetTimer>0)
            {
                if (_fieldArcs==null)
                {
                    _fieldArcs=new LineRenderer[3];
                    for(int i=0;i<3;i++)
                        _fieldArcs[i]=ImpactFX.Line(transform, Flux,.085f,22);
                }
                for(int i=0;i<3;i++)
                {
                    var l=_fieldArcs[i];
                    l.enabled=true;
                    float u=Mathf.Repeat(Time.time*1.15f+i/3f,1);
                    l.widthMultiplier=Mathf.Sin(u*Mathf.PI);
                    for(int j=0;j<22;j++)
                    {
                        float a=j*Mathf.PI/21;
                        float spread=1.5f+Mathf.Sin(a)*u*4.3f;
                        var p=new Vector3(Mathf.Cos(a)*spread,.9f+.34f*Mathf.Cos(2*a),
                            -1.45f-Mathf.Sin(a)*(1.2f+u*3.2f));
                        l.SetPosition(j,p);
                    }
                }
            }
            else if (_fieldArcs!=null && _fieldArcs[0].enabled)
                foreach(var l in _fieldArcs) l.enabled=false;

            bool ice=_car.Vehicle==VehicleType.Car && _car.TyreFilm==PowerUpType.Freeze;
            if (ice && !_rime)
            {
                _rime=Build.Empty("Wheel frost",transform).transform;
                var glass=PowerSurfaces.WheelIce;
                for(int i=0;i<4;i++)
                {
                    Vector3 wheel=transform.InverseTransformPoint(_car.WheelPoint[i]);
                    if (!_car.WheelGrounded[i]) wheel=new Vector3(i%2==0?-1:1,0,i<2?1.3f:-1.3f);
                    var frost=Build.MeshObject("Rime",_rime,PowerUpMeshes.IceShell(),glass,false);
                    frost.transform.localPosition=wheel+Vector3.up*.36f;
                    frost.transform.localScale=new Vector3(.22f,.43f,.28f);
                }
            }
            if (_rime && _rime.gameObject.activeSelf!=ice)
            {
                _rime.gameObject.SetActive(ice);
                if(!ice) PowerUpVFX.IceShatter(transform.position + Vector3.up*.34f);
            }
        }
    }
}
