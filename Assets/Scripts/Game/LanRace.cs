using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using UnityEngine;

namespace CartoonRacer
{
    // Two peers exchange ghost samples only. Each device owns its own physics, finish and save.
    // No discovery broadcasts. A listener exists only while the local race is open.
    internal sealed class LanRace : IDisposable
    {
        const int Port=36716, Protocol=0x43523731, Length=56;
        internal int Course {get;private set;}
        internal MachineId Ride {get;private set;}
        readonly bool hostSide;

        internal static bool Valid(int level, MachineId ride)
        {
            if(level<0 || level>=Levels.All.Length || Levels.All[level].Battle) return false;
            var info=Machines.Info(ride);
            return info.Id==ride && info.Price==0 && Machines.Fits(ride,Levels.All[level].Vehicle);
        }

        internal EventRules Rules() => new EventRules {
            Kind=EventKind.Local, Level=Course, Opponents=0, Boxes=false, Hazards=false, Link=this
        };
        readonly UdpClient client;
        IPEndPoint peer;
        readonly int room;
        int sent, received;
        float lastPacket, nextPacket;
        readonly MemoryStream packet = new MemoryStream(Length);
        readonly BinaryWriter writer;
        internal Vector3 Point {get;private set;}
        internal Quaternion Rotation {get;private set;} = Quaternion.identity;
        internal float TimeOnTrack {get;private set;}
        internal int State {get;private set;} = -1;
        internal bool Closed {get;private set;}

        internal static bool Local(IPAddress ip)
        {
            if (ip==null || ip.AddressFamily!=AddressFamily.InterNetwork) return false;
            byte[] a=ip.GetAddressBytes();
            return a[3]!=255 && (a[0]==10 || a[0]==192 && a[1]==168 ||
                a[0]==172 && a[1]>=16 && a[1]<=31 || IPAddress.IsLoopback(ip));
        }

        internal static string Address()
        {
            try
            {
                foreach(var ip in Dns.GetHostAddresses(Dns.GetHostName()))
                    if(Local(ip) && !IPAddress.IsLoopback(ip)) return ip.ToString();
            }
            catch(SocketException) {}
            return "See Wi-Fi settings";
        }

        internal LanRace(IPAddress host,int code,float now,bool loopbackOnly=false,
            int level=0,MachineId ride=MachineId.Roadster)
        {
            if (host!=null && !Local(host)) throw new ArgumentException("Local IPv4 only");
            if(code<1000 || code>9999 || host==null && !Valid(level,ride)) throw new ArgumentException("Invalid room or race");
            hostSide=host==null;
            Course=hostSide?level:-1;
            Ride=hostSide?ride:MachineId.Roadster;
            room=code;
            writer=new BinaryWriter(packet);
            client=new UdpClient(new IPEndPoint(loopbackOnly ? IPAddress.Loopback : IPAddress.Any, host==null ? Port : 0));
            client.Client.Blocking=false;
            if(host!=null) peer=new IPEndPoint(host,Port);
            lastPacket=now;
        }

        internal void Pump(float now,int state,Vector3 p,Quaternion q,float seconds)
        {
            if (Closed) return;
            try
            {
                for(int i=0;i<12 && client.Available>0;i++)
                {
                    IPEndPoint from=null;
                    byte[] bytes=client.Receive(ref from);
                    if(bytes.Length!=Length || !Local(from.Address) || peer!=null && !peer.Equals(from)) continue;
                    using var reader=new BinaryReader(new MemoryStream(bytes,false));
                    if(reader.ReadInt32()!=Protocol || reader.ReadInt32()!=room) continue;
                    int seq=reader.ReadInt32(), stage=reader.ReadInt32();
                    if(seq<=received || stage<0 || stage>3 || stage<State) continue;
                    int course=reader.ReadInt32();
                    var ride=(MachineId)reader.ReadInt32();
                    // Only a joining peer can send the empty lobby selection. Freeze the
                    // host choice on first contact and reject mismatches for the whole race.
                    if(hostSide && stage==0 && course==-1) { if(State>0) continue; }
                    else if (!Valid(course,ride) || Course>=0 && (Course!=course || Ride!=ride)) continue;
                    float t=reader.ReadSingle();
                    var pos=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                    var rot=new Quaternion(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                    float size=Quaternion.Dot(rot,rot);
                    if(!(t>=0 && t<86400 && pos.sqrMagnitude<100000000 && size>.95f && size<1.05f)) continue;
                    if(!hostSide && Course<0) { Course=course; Ride=ride; }
                    peer=from;
                    received=seq;
                    lastPacket=now;
                    Point=pos;
                    Rotation=rot.normalized;
                    TimeOnTrack=State==3?TimeOnTrack:t;
                    State=stage;
                }
                if(now-lastPacket>(State<2 ? 50 : 8)) { Dispose(); return; }
                if(peer==null || now<nextPacket) return;
                nextPacket=now+.05f;
                packet.Position=0;
                writer.Write(Protocol); writer.Write(room); writer.Write(++sent); writer.Write(state);
                writer.Write(Course); writer.Write((int)Ride);
                writer.Write(seconds);
                writer.Write(p.x); writer.Write(p.y); writer.Write(p.z);
                writer.Write(q.x); writer.Write(q.y); writer.Write(q.z); writer.Write(q.w);
                client.Send(packet.GetBuffer(),Length,peer);
            }
            catch(SocketException e)
            {
                if(e.SocketErrorCode!=SocketError.WouldBlock) Dispose();
            }
        }
        public void Dispose()
        {
            if(Closed) return;
            Closed=true;
            client.Close();
            writer.Dispose();
        }
    }
}
