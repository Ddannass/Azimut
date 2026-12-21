using System;
using System.Net;
using System.Net.Sockets;
using System.IO;
using System.Text;
namespace Azimut {
    // Opt-in unicast to one explicitly chosen LAN address. No discovery, no server.
    public sealed class PairLink : IDisposable {
        readonly UdpClient socket;
        readonly string room;
        readonly int size;
        int sequence,last;
        public Point Peer;
        public double Yaw,Time;
        public bool Done;
        public static bool Private(string value){
            IPAddress ip;
            if(!IPAddress.TryParse(value,out ip)||ip.AddressFamily!=AddressFamily.InterNetwork||ip.ToString()!=value)return false;
            var a=ip.GetAddressBytes();
            return a[3]!=255&&(a[0]==10||a[0]==192&&a[1]==168||a[0]==172&&a[1]>=16&&a[1]<=31||value=="127.0.0.1");
        }
        public PairLink(string address,string match,int extent,int localPort=37645,int remotePort=37645){
            if(!Private(address)||match.Length>76)throw new ArgumentException();
            size=extent;room=match;
            var target=IPAddress.Parse(address);
            var bind=IPAddress.IsLoopback(target)?IPAddress.Loopback:IPAddress.Any;
            socket=new UdpClient(new IPEndPoint(bind,localPort));
            try{socket.Connect(target,remotePort);socket.Client.Blocking=false;}
            catch{socket.Close();throw;}
        }
        public void Send(Point p,double heading,double seconds,bool finished){
            using(var stream=new MemoryStream()){
                var w=new BinaryWriter(stream,Encoding.ASCII);
                w.Write(room);w.Write(++sequence);w.Write(p.X);w.Write(p.Z);w.Write(heading);w.Write(seconds);w.Write(finished);
                w.Flush();var data=stream.ToArray();socket.Send(data,data.Length);
            }
        }
        public bool Poll(){
            bool changed=false;
            for(int i=0;i<16&&socket.Available>0;i++){
                IPEndPoint source=null;
                byte[] data=socket.Receive(ref source);
                if(data.Length!=room.Length+38||data[0]!=room.Length)continue;
                using(var stream=new MemoryStream(data)){
                    var r=new BinaryReader(stream,Encoding.ASCII);
                    if(r.ReadString()!=room)continue;
                    int seq=r.ReadInt32();
                    double x=r.ReadDouble(),z=r.ReadDouble(),heading=r.ReadDouble(),time=r.ReadDouble();
                    bool done=r.ReadBoolean();
                    if(seq<=last||!(x>=0&&x<=size&&z>=0&&z<=size&&time>=0&&time<=86400&&Math.Abs(heading)<10000))continue;
                    Peer=new Point(x,z);Yaw=heading;Time=time;Done=done;changed=true;last=seq;
                }
            }
            return changed;
        }
        public void Dispose(){socket.Close();}
    }
}
