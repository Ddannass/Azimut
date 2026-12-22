using System;
using System.Collections.Generic;

namespace Azimut {
    // All runners share the walkable grid. Each leg starts and ends at a station.
    public sealed class RaceLine {
        public readonly Course Map;
        public readonly Point[][] Legs;
        readonly int width;
        readonly bool[] closed;
        readonly int[] queue,back;
        int Key(Point p){return (int)Math.Round(p.Z/2)*width+(int)Math.Round(p.X/2);}
        Point At(int k){return new Point(2*(k%width),2*(k/width));}
        public RaceLine(Course map){
            Map=map;width=map.Size/2+1;
            closed=new bool[width*width];queue=new int[closed.Length];back=new int[closed.Length];
            foreach(var b in map.Obstacles){
                for(int x=Math.Max(0,(int)((b.X-b.W*.5-2)/2));x<width&&x*2<=b.X+b.W*.5+2;x++)
                    for(int z=Math.Max(0,(int)((b.Z-b.D*.5-2)/2));z<width&&z*2<=b.Z+b.D*.5+2;z++)
                        if(b.Contains(new Point(x*2,z*2),1.25))closed[z*width+x]=true;
            }
            Legs=new Point[map.Controls.Length-1][];
            for(int i=0;i<Legs.Length;i++)Legs[i]=Route(map.Controls[i],map.Controls[i+1]);
        }
        bool Clear(Point a,Point b){
            double dx=b.X-a.X,dz=b.Z-a.Z;
            foreach(var o in Map.Obstacles){
                double lo=0,hi=1;
                if(Cross(a.X-o.X,dx,o.W*.5+.8,ref lo,ref hi)&&
                   Cross(a.Z-o.Z,dz,o.D*.5+.8,ref lo,ref hi))return false;
            }
            return !Map.CrossesStem(a,b);
        }
        static bool Cross(double a,double d,double r,ref double lo,ref double hi){
            if(Math.Abs(d)<1e-8)return Math.Abs(a)<r;
            double near=(-r-a)/d,far=(r-a)/d;
            lo=Math.Max(lo,Math.Min(near,far));hi=Math.Min(hi,Math.Max(near,far));
            return hi>=lo;
        }
        Point[] Route(Point from,Point to){
            if(Clear(from,to))return new[]{from,to};
            int start=Key(from),goal=Key(to),head=0,tail=0;
            Array.Clear(back,0,back.Length);
            queue[tail++]=start;back[start]=-1;
            int[] offsets={1,-1,width,-width};
            while(head<tail&&back[goal]==0){
                int current=queue[head++];
                foreach(int d in offsets){
                    int j=current+d;
                    if(j<=width||j>=closed.Length-width||j%width==0||j%width==width-1||closed[j]||back[j]!=0)continue;
                    if(Map.CrossesStem(At(current),At(j)))continue;
                    back[j]=current;queue[tail++]=j;
                }
            }
            if(back[goal]==0)return null;
            var raw=new List<Point>();raw.Add(to);
            for(int k=goal;k!=start;k=back[k])raw.Add(At(k));
            raw.Add(At(start));raw.Add(from);raw.Reverse();
            var path=new List<Point>();int i=0;path.Add(from);
            while(i<raw.Count-1){
                int j=i+1;
                if(!Clear(raw[i],raw[j]))return null;
                int end=raw.Count-1;
                while(j<end){
                    int next=Math.Min(end,i+2*(j-i));
                    if(Clear(raw[i],raw[next]))j=next;
                    else {end=next-1;break;}
                }
                while(j<end){
                    int next=(j+end+1)/2;
                    if(Clear(raw[i],raw[next]))j=next;
                    else end=next-1;
                }
                path.Add(raw[j]);i=j;
            }
            return path.ToArray();
        }
    }

    public sealed class Rival {
        readonly RaceLine route;
        readonly double speed;
        public readonly double Delay;
        public int Leg,Waypoint=1;
        public Point Position;
        public double Heading,Distance,Elapsed,Finish;
        public bool Failed;
        public Rival(RaceLine line,int index,int level,bool mass){
            route=line;Position=line.Map.Controls[0];Delay=mass?0:(index+1)*10;
            speed=Race.PaceMultiplier*new[]{3.35,4.35,5.25}[level]*(.92+.016*((index*7+3)%11));
        }
        public void Advance(double time){
            if(Failed||Finish>0)return;
            double left=time-Delay-Elapsed;
            while(left>1e-7){
                var path=route.Legs[Leg];
                if(path==null){Failed=true;return;}
                var dest=path[Waypoint];
                double length=Position.Distance(dest);
                if(length<.0001){
                    Position=dest;
                    if(++Waypoint==path.Length){
                        Waypoint=1;
                        if(++Leg==route.Legs.Length){Finish=Elapsed;return;}
                    }
                    continue;
                }
                Heading=Position.Bearing(dest);
                var map=route.Map;
                double gradient=(map.Elevation(dest)-map.Elevation(Position))/length;
                double v=speed*map.Pace(Position)*Math.Max(.5,Math.Min(1.12,1-gradient*2));
                double dt=Math.Min(.12,Math.Min(left,length/v));
                double t=v*dt/length;
                Position=new Point(Position.X+(dest.X-Position.X)*t,Position.Z+(dest.Z-Position.Z)*t);
                Distance+=v*dt;Elapsed+=dt;left-=dt;
            }
        }
    }
}
