using System;
using System.Threading;
using Azimut;
class TestPair {
    static void Main(){
        if(PairLink.Private("8.8.8.8")||PairLink.Private("192.168.1.255")||!PairLink.Private("192.168.1.7"))throw new Exception();
        using(var a=new PairLink("127.0.0.1","F08-0173DA-4272",1200,37651,37652))
        using(var b=new PairLink("127.0.0.1","F08-0173DA-4272",1200,37652,37651)){
            for(int i=0;i<20;i++){
                a.Send(new Point(i,2),123,i+1,i==19);b.Send(new Point(42,i),78,i+3,false);
                Thread.Sleep(10);
                if(!a.Poll()||!b.Poll()||a.Peer.Z!=i||b.Peer.X!=i||b.Yaw!=123||b.Done!=(i==19))throw new Exception("Position or finish");
            }
            a.Send(new Point(double.NaN,22),0,17,false);Thread.Sleep(10);
            if(b.Poll())throw new Exception("Invalid");
        }
        using(var a=new PairLink("127.0.0.1","left",1200,37651,37652))
        using(var b=new PairLink("127.0.0.1","diff",1200,37652,37651)){
            a.Send(new Point(20,20),0,1,false);Thread.Sleep(10);
            if(b.Poll())throw new Exception("Wrong room");
        }
        Console.WriteLine("Loopback pair positions, finish and isolation PASS");
    }
}
