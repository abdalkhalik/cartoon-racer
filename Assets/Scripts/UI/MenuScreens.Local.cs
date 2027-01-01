using System.Net;
using UnityEngine;
using UnityEngine.UI;

namespace CartoonRacer
{
    public partial class MenuScreens
    {
        LanRace pending;
        Text lanStatus;
        int hostTrack;
        MachineId hostRide=MachineId.Roadster;
        void LocalRace()
        {
            OpenPage("Local Wi-Fi");
            if(!Levels.IsUnlocked(hostTrack)) { hostTrack=0; hostRide=MachineId.Roadster; }
            void Step(int delta)
            {
                do hostTrack=(hostTrack+delta+Levels.All.Length)%Levels.All.Length;
                while(Levels.All[hostTrack].Battle || !Levels.IsUnlocked(hostTrack));
                hostRide=Machines.DefaultFor(Levels.All[hostTrack].Vehicle,0);
                LocalRace();
            }
            void CycleRide()
            {
                var family=Machines.Info(hostRide).Family;
                int position=Machines.IndexInFamily(hostRide);
                for(int i=1;i<=Machines.CountIn(family);i++)
                {
                    var next=Machines.At(family,position+i);
                    if(!LanRace.Valid(hostTrack,next.Id)) continue;
                    hostRide=next.Id;
                    LocalRace();
                    break;
                }
            }
            ActionButton("<",-370,95,90,()=>Step(-1),UiKit.White);
            ActionButton(">",370,95,90,()=>Step(1),UiKit.White);
            Heading(Levels.All[hostTrack].Name,0,98,590,31,UiKit.Yellow);
            string ride=Machines.Info(hostRide).Name;
            if(Levels.All[hostTrack].Vehicle==VehicleType.Car)
                ActionButton(ride+"   >",0,176,420,CycleRide,UiKit.Sky);
            else Heading(ride,0,174,700,26,UiKit.Sky);
            Heading("Host picks the track. Join with address / room.",0,244,820,22,UiKit.White);
            var input=UiKit.Box("Room",page,Top,0,306,610,63);
            var bg=input.gameObject.AddComponent<Image>();
            bg.color=UiKit.White;
            var field=input.gameObject.AddComponent<InputField>();
            field.targetGraphic=bg;
            var area=UiKit.Stretch("Entry",input,14,6,14,6);
            field.textComponent=UiKit.Label("Text",area,"",26,UiKit.Ink);
            field.placeholder=UiKit.Label("Example",area,"192.168.1.20 / 1234",26,UiKit.Muted);
            field.characterLimit=24;
            lanStatus=Heading("Live ghost race. No collisions or weapons.",0,478,820,24,UiKit.White,90);

            void Connect(bool host)
            {
                pending?.Dispose();
                pending=null;
                IPAddress address=null;
                int code=Random.Range(1000,10000);
                if(!host)
                {
                    string[] parts=field.text.Split('/');
                    if(parts.Length!=2 || !IPAddress.TryParse(parts[0].Trim(),out address) ||
                        !LanRace.Local(address) || !int.TryParse(parts[1].Trim(),out code) || code<1000 || code>9999)
                    { lanStatus.text="Use the host address, then / and its four digits."; return; }
                }
                try
                {
                    pending=new LanRace(address,code,Time.realtimeSinceStartup,level:hostTrack,ride:hostRide);
                    lanStatus.text=host ? "Waiting for driver two    /    "+LanRace.Address()+" / "+code : "Joining the host...";
                }
                catch(System.Net.Sockets.SocketException) { lanStatus.text="Wi-Fi unavailable. Check network access."; }
            }
            ActionButton("Host",-162,390,294,()=>Connect(true),UiKit.Yellow);
            ActionButton("Join",162,390,294,()=>Connect(false),UiKit.Sky);
        }

        void LobbyTick()
        {
            if(pending==null) return;
            pending.Pump(Time.realtimeSinceStartup,0,Vector3.zero,Quaternion.identity,0);
            if(pending.Closed) { lanStatus.text="No connection. Check both devices and try again."; pending=null; return; }
            if(pending.State<0) return;
            var match=pending;
            pending=null;
            PlayEvent(match.Rules());
        }
    }
}
