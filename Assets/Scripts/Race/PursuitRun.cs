using UnityEngine;

namespace CartoonRacer
{
    // One chase per race. The race clock owns all deadlines, including ram cooldowns.
    internal sealed class PursuitRun
    {
        internal const float Lead = 4f;
        internal const string Brief = "4 second head start. Escape before time or health runs out.";
        // Seconds including the lead. Allow roughly 18 percent over a five-driver run.
        static readonly int[] CupSeconds = {
            140,150,205,155,260,200,155,185,205,365,265,225,205,260,
            240,240,195,190,320,340,300,430,280,390,290,385,300,245
        };
        internal static int CupLimit(int level) => CupSeconds[level];
        readonly RaceManager race;
        readonly int limit;
        readonly float[] nextHit;
        readonly int[] inflicted;
        internal int Health { get; private set; } = 100;
        internal float HitAt { get; private set; } = -10;
        internal bool Released { get; private set; }
        internal float Remaining => Mathf.Max(0,limit-race.RaceTime);
        internal bool Failed => Health<=0 || Remaining<=0 && (!race.PlayerProgress.Finished || race.PlayerProgress.FinishTime>=limit);
        internal string Verdict => Health<=0 ? "Wrecked!" :
            Failed ? "Time ran out" : "Escaped!";
        internal int Limit => limit;

        internal PursuitRun(RaceManager manager,int level)
        {
            race=manager;
            limit=race.Mode==RaceMode.Cup && (uint)level<CupSeconds.Length ?
                CupLimit(level) : 130;
            nextHit=new float[manager.Racers.Count];
            inflicted=new int[nextHit.Length];
            foreach(var r in manager.Racers)
            {
                if (r.IsPlayer) continue;
                r.Car.Patrol=this;
                r.Car.PatrolSlot=r.GridSlot;
                if (r.Car.TryGetComponent<AICarController>(out var ai))
                {
                    ai.MistakeChance=0;
                    ai.SpeedScale=Mathf.Max(ai.SpeedScale,1.04f);
                }
            }
        }

        internal void Step()
        {
            if (Released || race.RaceTime<Lead) return;
            Released=true;
            foreach (var r in race.Racers)
            {
                if (r.IsPlayer) continue;
                r.StalledTime=0;
                r.StallAnchor=r.transform.position;
                r.Car.ControlsEnabled=true;
            }
        }

        // A fresh closing impact, not a near miss, wall scrape or repeated physics
        // callback while two vehicles are touching. Let the shield absorb a hit.
        internal void Contact(CarController player,CarController attacker,Collision collision)
        {
            if (player!=race.PlayerProgress.Car || attacker.Patrol!=this || collision.contactCount==0) return;
            Vector3 normal=collision.GetContact(0).normal;
            float closing=Mathf.Abs(Vector3.Dot(collision.relativeVelocity,normal));
            if (Vector3.Dot(attacker.Body.linearVelocity,normal)<.25f &&
                Vector3.Dot(attacker.transform.forward,normal)<.35f) return;
            Impact(attacker.PatrolSlot,closing,player.ShieldActive);
        }

        internal void Impact(int slot,float closing,bool shield)
        {
            float now=race.RaceTime;
            if (!Released || race.State!=RaceState.Racing || race.PlayerProgress.Finished ||
                Failed || shield || closing<1.45f || now<nextHit[slot] || now-HitAt<.45f) return;
            nextHit[slot]=now+1.5f;
            HitAt=now;
            int damage=Mathf.Min(Health,Mathf.Clamp(Mathf.RoundToInt(9+closing*1.6f),12,32));
            Health-=damage;
            inflicted[slot]+=damage;
        }

        // No points for driving past the player. Order the patrols by damage dealt,
        // then distance to the target. A failed escape is last even while leading.
        internal float Score(RacerProgress racer)
        {
            if(racer.IsPlayer) return Failed ? -1000000 : 1000000;
            return inflicted[racer.GridSlot]*10000 -
                Mathf.Min(9999,Vector3.Distance(racer.transform.position,race.PlayerProgress.transform.position));
        }

        // Keep the road planner's corner speed and obstacle avoidance. Close the gap
        // on straights, aim for the driver's projected lane, then fall back after a pass.
        internal void Intercept(CarController patrol,WaypointTrack road,int index,float safe,
                                ref float speed,ref float lateral)
        {
            var driver=race.PlayerProgress;
            if(!Released || driver.Finished || Failed) return;
            Vector3 delta=driver.transform.position-patrol.transform.position;
            float distance=delta.magnitude;
            int at=driver.PlaceOn(road);
            int ahead=road.Wrap(at-index);
            bool passed=ahead>road.Count/2 || ahead==0 && Vector3.Dot(delta,road.Forward(index))<0;
            patrol.PatrolPace=passed ? 1 : Mathf.Lerp(1.07f,1.20f,Mathf.InverseLerp(8,80,distance));
            if(passed)
            {
                speed=Mathf.Min(speed,Mathf.Max(4,driver.Car.ForwardSpeed*.58f));
                lateral=(patrol.PatrolSlot%2==0 ? -1:1)*safe*.62f;
                return;
            }
            if(speed>patrol.TopSpeed*.83f) speed*=patrol.PatrolPace;
            if(distance>60) return;
            Vector3 right=road.Right(at);
            float offset=Vector3.Dot(driver.transform.position-road.Point(at),right);
            float lead=patrol.PatrolSlot%2==0?.55f:.17f;
            float predict=Mathf.Clamp(Vector3.Dot(driver.Car.Body.linearVelocity,right)*lead,-2.5f,2.5f);
            float flank=(patrol.PatrolSlot%2==0?-1:1)*Mathf.InverseLerp(7,28,distance)*1.8f;
            lateral=Mathf.Lerp(lateral,Mathf.Clamp(offset+predict+flank,-safe,safe),Mathf.InverseLerp(60,16,distance));
        }
    }
}
