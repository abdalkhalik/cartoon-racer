using UnityEngine;

namespace CartoonRacer
{
    public sealed partial class CourseEvents
    {
        Transform _flood;
        float _floodDepth, _front;
        int _snowHits;
        bool _moving;
        internal int StormHits {get;private set;}
        internal float StormPeak {get;private set;}
        internal static float FrontStrength(float age)
        {
            // The first bank arrives in three seconds. Lulls alternate with 18 second squalls.
            float crest=.5f-.5f*Mathf.Cos((age+3f)*Mathf.PI/9f);
            return Mathf.SmoothStep(0,1,age/3)*Mathf.SmoothStep(0,1,crest*1.19f);
        }

        void ResetStorm()
        {
            _front=StormPeak=_floodDepth=0;
            _snowHits=StormHits=0;
            _moving=false;
            if(_flood) _flood.gameObject.SetActive(false);
        }

        void RaiseRiver(float age)
        {
            _floodDepth=FrontStrength(age);
            StormPeak=Mathf.Max(StormPeak,_floodDepth);
            bool show=_floodDepth>.12f;
            if(_flood.gameObject.activeSelf!=show) _flood.gameObject.SetActive(show);
            if(show) _flood.localPosition=Vector3.up*(.02f+.24f*_floodDepth);
        }

        void BuildSnowFront()
        {
            for(int i=0;i<9;i++)
            {
                float size=.52f+.26f*(i%4);
                var boulder=Build.MeshObject("Ice",_weather,SceneryMeshes.SmallRock(i%3),
                    MatFactory.Solid(new Color(.72f,.87f,.96f),.6f,.12f),false);
                boulder.transform.localPosition=new Vector3((i-4)*_road.Width*.077f,.25f+(i%3)*.32f,(i*7%5)-.9f);
                boulder.transform.localScale=new Vector3(size*1.6f,size,size*1.18f);
                boulder.transform.localRotation=Quaternion.Euler(19*i,64*i,0);
            }
        }

        void StormFront(RaceManager race,RacerProgress last,float elapsed)
        {
            float strength=FrontStrength(elapsed);
            bool snow=_kind==Event.Snow;
            bool visible=snow ? elapsed<13 : strength>.12f;
            if(_weather.gameObject.activeSelf!=visible) _weather.gameObject.SetActive(visible);
            if(!visible || last.RoadIndex<0) return;
            StormPeak=Mathf.Max(StormPeak,strength);
            TriggerMask|=1;
            if(snow)
            {
                // Start 45 m behind the pack, then travel independently. A fast driver
                // or one staying on the clear right shoulder can escape the moving bank.
                float sampleLength=_road.TotalLength/_road.Count;
                if(!_moving) { _front=last.RoadIndex-45f/sampleLength; _moving=true; }
                _front+=Mathf.Lerp(26,38,Mathf.Clamp01(elapsed*.19f))*Time.fixedDeltaTime/sampleLength;
                int i=Mathf.FloorToInt(_front);
                Vector3 position=Vector3.Lerp(_road.Point(i),_road.Point(i+1),_front-i);
                _weather.SetPositionAndRotation(position-_road.Right(i)*(_road.Width*.17f),Quaternion.LookRotation(_road.Forward(i)));
                _weather.localScale=new Vector3(.93f,Mathf.Min(1.48f,.66f+elapsed*.15f),1);
                foreach(var r in race.Racers)
                {
                    if(!r || r.Finished || r.RoadIndex<0 || r.Car.Frozen || r.Car.IsGhost || r.Car.ShieldActive) continue;
                    int bit=1<<r.GridSlot;
                    if((_snowHits&bit)!=0) continue;
                    Vector3 delta=r.transform.position-position;
                    if(delta.sqrMagnitude>_road.Width*_road.Width ||
                       Mathf.Abs(Vector3.Dot(delta,_road.Forward(i)))>3.7f ||
                       Vector3.Dot(delta,_road.Right(i))>_road.Width*.17f) continue;
                    _snowHits|=bit;
                    r.Car.ApplySlow(1.15f,.64f);
                    r.Car.Body.AddForce(_road.Right(i)*1.9f,ForceMode.VelocityChange);
                    Steps++; StormHits++;
                }
                return;
            }
            var focus=race.PlayerProgress!=null && !race.PlayerProgress.Finished ? race.PlayerProgress : last;
            int ahead=focus.RoadIndex+7;
            float gust=Mathf.Sin(elapsed*.94f);
            _weather.SetPositionAndRotation(_road.Point(ahead)+_road.Right(ahead)*(gust*6),Quaternion.LookRotation(_road.Forward(ahead)));
            _weather.localScale=Vector3.one*Mathf.Lerp(.37f,Weather.ReducedEffects ? .65f : 1.08f,strength);
            foreach(var r in race.Racers)
            {
                if(!r || r.Finished || r.RoadIndex<0 || r.Car.Body.isKinematic ||
                   r.Car.Frozen || r.Car.IsGhost || r.Car.ShieldActive) continue;
                r.Car.Body.AddForce(_road.Right(r.RoadIndex)*(gust*2.34f*strength),ForceMode.Acceleration);
                Steps++; StormHits++;
            }
        }
    }
}
