#if UNITY_STANDALONE || UNITY_EDITOR
using System.Collections;
using System.Net;
using UnityEngine;
namespace CartoonRacer
{
    public partial class AutoShot
    {
        IEnumerator WifiAudit()
        {
            int errors=0,checks=0;
            for(int i=0;i<Levels.All.Length;i++)
            {
                var vehicle=Levels.All[i].Vehicle;
                var stock=Machines.DefaultFor(vehicle,0);
                foreach(var info in Machines.All)
                {
                    bool valid=LanRace.Valid(i,info.Id);
                    if(valid!=(Machines.Fits(info.Id,vehicle) && info.Price==0)) errors++;
                }
                if(LanRace.Valid(i,(MachineId)999) || !LanRace.Valid(i,stock)) errors++;
                using var host=new LanRace(null,3471,0,true,i,stock);
                using var guest=new LanRace(IPAddress.Loopback,3471,0,true);
                using var stranger=new LanRace(IPAddress.Loopback,3472,0,true);
                for(int sample=0;sample<32;sample++)
                {
                    int state=sample/8;
                    float time=sample*.1f;
                    stranger.Pump(time,state,Vector3.back,Quaternion.identity,time);
                    guest.Pump(time,state,Vector3.right,Quaternion.identity,time);
                    host.Pump(time,state,Vector3.forward,Quaternion.identity,time);
                    yield return null;
                }
                bool ok=host.State==3 && guest.State==3 && stranger.State<0 && guest.Course==i &&
                    guest.Ride==stock && host.Point==Vector3.right && guest.Point==Vector3.forward &&
                    host.TimeOnTrack>0 && guest.TimeOnTrack>0;
                guest.Dispose();
                host.Pump(14,3,Vector3.zero,Quaternion.identity,4);
                ok &= host.Closed;
                if(!ok) errors++;
                Debug.Log($"WIFI {(ok?"PASS":"FAIL")} {i} {vehicle} {stock}");
                checks++;
            }
            Debug.Log($"WIFI COMPLETE {checks} failures={errors}");
        }
    }
}
#endif
