using System.Net;
using UnityEngine;
using UnityEngine.UI;

namespace CartoonRacer
{
    public partial class MenuScreens
    {
        LanRace pending;
        Text lanStatus;
        void LocalRace()
        {
            OpenPage("Local Wi-Fi");
            Heading("Sunny Meadow    /    Two drivers    /    One lap",0,99,820,26,UiKit.Yellow);
            Heading("Host on one device. Enter its Wi-Fi address and room number on the other.",0,147,800,22,UiKit.White,72);
            var input=UiKit.Box("Room",page,Top,0,242,610,72);
            var bg=input.gameObject.AddComponent<Image>();
            bg.color=UiKit.White;
            var field=input.gameObject.AddComponent<InputField>();
            field.targetGraphic=bg;
            var area=UiKit.Stretch("Entry",input,14,6,14,6);
            field.textComponent=UiKit.Label("Text",area,"",26,UiKit.Ink);
            field.placeholder=UiKit.Label("Example",area,"192.168.1.20 / 1234",26,UiKit.Muted);
            field.characterLimit=24;
            lanStatus=Heading("Live ghost race. No collisions or weapons.",0,460,820,24,UiKit.White,102);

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
                    pending=new LanRace(address,code,Time.realtimeSinceStartup);
                    lanStatus.text=host ? "Waiting for driver two    /    "+LanRace.Address()+" / "+code : "Joining the host...";
                }
                catch(System.Net.Sockets.SocketException) { lanStatus.text="Wi-Fi unavailable. Check network access."; }
            }
            ActionButton("Host",-162,359,294,()=>Connect(true),UiKit.Yellow);
            ActionButton("Join",162,359,294,()=>Connect(false),UiKit.Sky);
        }

        void LobbyTick()
        {
            if(pending==null) return;
            pending.Pump(Time.realtimeSinceStartup,0,Vector3.zero,Quaternion.identity,0);
            if(pending.Closed) { lanStatus.text="No connection. Check both devices and try again."; pending=null; return; }
            if(pending.State<0) return;
            var match=pending;
            pending=null;
            PlayEvent(new EventRules{Kind=EventKind.Local,Level=0,Boxes=false,Hazards=false,Opponents=0,Link=match});
        }
    }
}
