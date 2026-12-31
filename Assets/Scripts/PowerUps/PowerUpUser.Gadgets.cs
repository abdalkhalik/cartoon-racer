using System.Collections;
using UnityEngine;

namespace CartoonRacer
{
    public partial class PowerUpUser
    {
        bool InReach(PowerUpUser other,PowerUpType p,bool impact)
        {
            if (!other || other == this || other.Progress.Finished || other.Car.TrackRef != _car.TrackRef) return false;
            if (p==PowerUpType.Theft && (!other.HasPower || (impact && IsFull))) return false;
            float reach=p==PowerUpType.Pulse ? 18 : p==PowerUpType.WaterCannon ? 34 : p==PowerUpType.Grapple ? 54 : 42;
            float limit=reach+(impact?9:0);
            if ((other.transform.position-transform.position).sqrMagnitude > limit*limit) return false;
            var road=_car.TrackRef;
            float forward=RoadGap(road,_progress,other.Progress);
            float behind=road.TotalLength-forward;
            if (p==PowerUpType.Smoke) return behind < limit;
            if (p==PowerUpType.Grapple || p==PowerUpType.WaterCannon) return forward < limit;
            return Mathf.Min(forward,behind)<limit;
        }

        PowerUpUser GadgetTarget(PowerUpType p)
        {
            PowerUpUser best=null;
            float nearest=float.PositiveInfinity;
            foreach(var r in ActiveRacers())
            {
                if(!r || r==_progress || r.Finished || !r.Car || r.Car.IsGhost || r.Car.IsInManoeuvre) continue;
                float d=(r.transform.position-transform.position).sqrMagnitude;
                if(d>=nearest || !r.TryGetComponent<PowerUpUser>(out var other) || other.Busy || !InReach(other,p,false)) continue;
                best=other; nearest=d;
            }
            return best;
        }

        bool CanFireGadget(PowerUpType type) => type==PowerUpType.Ignition || GadgetTarget(type);

        void FireGadget(RaceAttack shot)
        {
            var type=shot.Type;
            AudioManager.Play(SfxId.Shockwave,transform.position);
            if(type==PowerUpType.Ignition) { RaceField.LightOil(shot); return; }
            var other=GadgetTarget(type);
            if(!other || !other.Warn(shot)) {shot.Miss("no lock");return;}
            StartCoroutine(Link(other,shot));
        }

        IEnumerator Link(PowerUpUser target,RaceAttack shot)
        {
            var tint=DisplayColor(shot.Type);
            var line=ImpactFX.Line(transform,tint,shot.Type==PowerUpType.WaterCannon?.34f:.095f,10);
            line.useWorldSpace=true;
            while (target && target._pending==shot && !shot.Cancelled && OnRoad)
            {
                Vector3 a=transform.position+Vector3.up, b=target.transform.position+Vector3.up;
                for (int i=0;i<10;i++)
                {
                    float u=i/9f;
                    float arc=4*u*(1-u);
                    float h=shot.Type==PowerUpType.EMP ? Mathf.Sin(Time.time*58+i*3.4f)*.55f :
                        shot.Type==PowerUpType.WaterCannon ? 1.25f : -.33f;
                    line.SetPosition(i,Vector3.Lerp(a,b,u)+Vector3.up*(arc*h));
                }
                yield return null;
            }
            if(line) Destroy(line.gameObject);
        }

        void ReceiveGadget(RaceAttack shot,Vector3 delta)
        {
            var type=shot.Type;
            var source=shot.Owner;
            var n=Vector3.ProjectOnPlane(delta,Vector3.up).normalized;
            FX.Burst(transform.position+Vector3.up,DisplayColor(type),18,4,.37f,.48f);
            _car.Disrupt(type,delta);
            switch(type)
            {
                case PowerUpType.EMP:
                    _car.BoostTimer=0;
                    _car.ApplySlow(1.65f,.43f);
                    StartCoroutine(ImpactFX.Discharge(_car,source.transform.position));
                    break;
                case PowerUpType.Grapple:
                    _car.ApplyKnock(-n,5);
                    source.Car.AddBoost(.7f);
                    _car.ApplySlow(.86f,.72f);
                    break;
                case PowerUpType.Pulse:
                    _car.ApplyKnock(n,6);
                    _car.BreakTraction(delta,1.45f,.75f,.15f,kind:type);
                    break;
                case PowerUpType.Smoke:
                    _car.Obscure(1.8f);
                    FX.Burst(transform.position+Vector3.up,Color.gray,28,2.3f,1.7f,1.1f);
                    break;
                case PowerUpType.Gravity:
                    _car.ApplyKnock(Vector3.down,4);
                    _car.ApplySlow(1.65f,.48f);
                    if (_car.Visual) _car.Visual.Jolt(Vector3.down,1);
                    break;
                case PowerUpType.Ignition:
                    _car.ApplySlow(1.15f,.61f);
                    _car.BreakTraction(delta,1.65f,.77f,.2f,kind:type);
                    ImpactFX.Sparks(transform.position,Vector3.up);
                    break;
                case PowerUpType.WaterCannon:
                    _car.BreakTraction(delta,2.1f,1.13f,.26f,kind:type);
                    _car.Obscure(.85f);
                    ImpactFX.Spray(_car);
                    break;
                case PowerUpType.Theft:
                    if (!HasPower || !source.TryPickup(PowerUpTable.Suited(Held,source.Car.Vehicle))) return;
                    SpendRound();
                    OnPowerChanged?.Invoke(Held);
                    OnChanged?.Invoke(Held,_next);
                    StartCoroutine(ImpactFX.Transfer(_car,source.Car));
                    break;
            }
        }
    }
}
