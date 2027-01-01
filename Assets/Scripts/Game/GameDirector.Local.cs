using UnityEngine;

namespace CartoonRacer
{
    public partial class GameDirector
    {
        internal bool LocalDuel => Mode==RaceMode.Event && Rules?.Kind==EventKind.Local;
        Transform peer;
        float waitingSince, bothSince;
        bool started;
        void StartLink()
        {
            waitingSince=bothSince=-1;
            started=false;
            peer=Build.Empty("Wi-Fi rival",Track.Root).transform;
            var v=MachineVisuals.Create(peer,Color.cyan,Track.Definition.Vehicle,Rules.Link.Ride);
            foreach(var c in peer.GetComponentsInChildren<Collider>()) c.enabled=false;
            var mat=MatFactory.GhostBody(new Color(.16f,.8f,1,.48f));
            foreach(var mesh in v.GetComponentsInChildren<Renderer>()) mesh.sharedMaterial=mat;
            peer.gameObject.SetActive(false);
            PlayerCar.ControlsEnabled=false;
            EventClock="Waiting for the other car";
        }

        void LinkTick()
        {
            var link=Rules.Link;
            float now=Time.realtimeSinceStartup;
            var player=_race.PlayerProgress;
            var t=PlayerCar.transform;
            link.Pump(now,player.Finished?3:started?2:1,t.position,t.rotation,player.Finished?player.FinishTime:_race.RaceTime);
            if(!started && (link.State>=1 || link.Closed))
            {
                started=true;
                _race.BeginCountdown();
            }
            if(link.State>=1 && !link.Closed)
            {
                bool snap=!peer.gameObject.activeSelf || (peer.position-link.Point).sqrMagnitude>100;
                float blend=snap?1:1-Mathf.Exp(-18*Time.unscaledDeltaTime);
                peer.SetPositionAndRotation(Vector3.Lerp(peer.position,link.Point,blend),Quaternion.Slerp(peer.rotation,link.Rotation,blend));
                peer.gameObject.SetActive((peer.position-t.position).sqrMagnitude>3);
            }
            if(link.Closed) peer.gameObject.SetActive(false);
            if(now-lastClock>.25f)
            {
                EventClock=link.Closed?"Disconnected   /   Solo":link.State==3?"Rival   "+link.TimeOnTrack.ToString("0.00")+"s":
                    player.Finished?"Waiting for finish":started?"Wi-Fi   /   One lap":"Waiting for driver";
                lastClock=now;
            }
            if(!player.Finished) return;
            if(waitingSince<0) waitingSince=now;
            if(link.State==3 && bothSince<0) bothSince=now;
            // Keep transmitting our finish for a second to tolerate dropped final packets.
            if(link.Closed || now-waitingSince>45 || bothSince>=0 && now-bothSince>1)
                _race.CompleteDeferredFinish();
        }
    }
}
