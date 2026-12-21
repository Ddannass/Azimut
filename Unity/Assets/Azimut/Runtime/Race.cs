using System;
using System.IO;
using System.Collections.Generic;

namespace Azimut {
    // Metres. X east, Z north. Angles clockwise from north.
    public struct Point {
        public readonly double X, Z;
        public Point(double x, double z) { X=x; Z=z; }
        public double Distance(Point b) {
            double x=b.X-X, z=b.Z-Z;
            return Math.Sqrt(x*x+z*z);
        }
        public double Bearing(Point b) { return Math.Atan2(b.X-X,b.Z-Z)*180/Math.PI; }
    }

    public struct Obstacle {
        public readonly double X,Z,W,D,H;
        public Obstacle(double x,double z,double w,double d,double h) { X=x; Z=z; W=w; D=d; H=h; }
        public bool Contains(Point p,double padding) {
            return Math.Abs(X-p.X)<W*.5+padding && Math.Abs(Z-p.Z)<D*.5+padding;
        }
    }

    public sealed class Course {
        public readonly bool Forest;
        public readonly int Size;
        public readonly Point[] Controls;
        public readonly List<Obstacle> Obstacles=new List<Obstacle>();
        public readonly int[] Roads;
        public readonly int Seed;
        public readonly bool Separate;
        public int Count { get{return Controls.Length-2;} }
        public string Code { get{return (Forest?"F":"S")+Count.ToString("00")+"-"+Seed.ToString("0000")+(Separate?"D":"");} }
        public double Length { get{
            double length=0;
            for(int i=1;i<Controls.Length;i++)length+=Controls[i-1].Distance(Controls[i]);
            return length;
        }}
        public static Course Decode(string input){
            string code=(input??"").Trim().ToUpperInvariant();
            bool separate=code.Length==9&&code[8]=='D';
            if(separate)code=code.Substring(0,8);
            int count,seed;
            if(code.Length!=8||(code[0]!='S'&&code[0]!='F')||code[3]!='-'||
               !int.TryParse(code.Substring(1,2),out count)||!int.TryParse(code.Substring(4),out seed)||
               count<6||count>12||count%2!=0||seed<0||(seed==0&&count!=8))return null;
            var map=new Course(code[0]=='F',count,seed,separate);
            return map.Code==code+(separate?"D":"")?map:null;
        }
        Point[] Generate(int count){
            var random=new Random(Seed*31+(Forest?1:0));
            var points=new Point[count+2];
            double direction=random.Next(2)==0?1:-1;
            double offset=random.NextDouble()*Math.PI*2;
            // Keep each control in its own sector, alternating long and short legs.
            for(int i=0;i<=count;i++){
                double angle=offset+direction*(i+.36*(random.NextDouble()-.5))*2*Math.PI/(count+1);
                double radius=i==0?.39:.18+.26*random.NextDouble();
                points[i]=new Point(Math.Round(Size*(.5+radius*Math.Cos(angle))),Math.Round(Size*(.5+radius*Math.Sin(angle))));
            }
            points[count+1]=points[0];
            return points;
        }
        public Course(bool forest,int count=8,int seed=0,bool separate=false) {
            if(count<6||count>12||count%2!=0||seed<0||seed>9999||(seed==0&&count!=8))throw new ArgumentOutOfRangeException();
            Seed=seed;
            Forest=forest;
            Size=forest?1200:500;
            Roads=forest?new[]{160,390,600,805,1040}:new[]{50,150,250,350,450};
            Controls=seed!=0?Generate(count):forest?new[]{
                new Point(600,140),new Point(385,345),new Point(170,614),new Point(410,960),
                new Point(748,1065),new Point(975,868),new Point(810,625),new Point(1040,375),
                new Point(679,263),new Point(600,140)
            }:new[]{
                new Point(250,50),new Point(151,135),new Point(55,254),new Point(167,356),
                new Point(302,445),new Point(446,347),new Point(344,262),new Point(445,140),
                new Point(277,100),new Point(250,50)
            };
            var rng=new Random(731+Seed*17);
            if(forest) {
                for(int i=0;i<165;i++){
                    var p=new Point(rng.Next(12,Size-12),rng.Next(12,Size-12));
                    if(OnRoad(p,7)||NearControl(p,12)||Blocked(p,7))continue;
                    Obstacles.Add(new Obstacle(p.X,p.Z,4,4,1+rng.NextDouble()*3));
                }
            } else {
                for(int a=0;a<5;a++)for(int b=0;b<5;b++)
                    foreach(int x in new[]{24,76})foreach(int z in new[]{24,76}) {
                        var block=new Obstacle(a*100+x,b*100+z,rng.Next(24,33),rng.Next(24,33),rng.Next(8,21));
                        if(rng.NextDouble()>.18 && !Array.Exists(Controls,p=>block.Contains(p,7))) Obstacles.Add(block);
                    }
            }
            Separate=separate;
            if(separate)Controls[Count+1]=FinishSite();
        }
        // Choose a clear stretch of road after the map is built so switching
        // finish modes preserves all controls and buildings.
        Point FinishSite(){
            Point last=Controls[Count],best=last;
            double score=double.MaxValue;
            foreach(int z in Roads)for(int x=20;x<Size-19;x+=10){
                var p=new Point(x,z);
                if(p.Distance(Controls[0])<Size*.17||NearControl(p,Size*.074)||Blocked(p,5))continue;
                double cost=Math.Abs(last.Distance(p)-Size*.11);
                for(int i=1;i<=Count;i++){
                    var a=Controls[i-1];var b=Controls[i];
                    double dx=b.X-a.X,dz=b.Z-a.Z;
                    double u=Math.Max(0,Math.Min(1,((p.X-a.X)*dx+(p.Z-a.Z)*dz)/(dx*dx+dz*dz)));
                    if(p.Distance(new Point(a.X+u*dx,a.Z+u*dz))<Size*.05)cost+=Size*.25;
                }
                if(cost<score){score=cost;best=p;}
            }
            if(score==double.MaxValue)throw new InvalidOperationException("No clear finish");
            return best;
        }
        public bool NearControl(Point p,double radius) { foreach(var c in Controls)if(c.Distance(p)<radius)return true;return false; }
        public bool Blocked(Point p,double pad) {
            if(p.X<pad||p.Z<pad||p.X>Size-pad||p.Z>Size-pad)return true;
            foreach(var b in Obstacles)if(b.Contains(p,pad))return true;
            return false;
        }
        public double Trail(int t,double z) { return Forest?t+26*Math.Sin((z+Seed%300)/83+t*.13)+9*Math.Cos(z/36):t; }
        public bool OnRoad(Point p,double half) {
            foreach(int t in Roads)if(Math.Abs(p.Z-t)<half||Math.Abs(p.X-Trail(t,p.Z))<half)return true;
            return false;
        }
        public double Elevation(Point p) {
            if(!Forest)return 0;
            p=new Point(p.X+Seed%431,p.Z+(Seed*13)%517);
            return 9*Math.Sin(p.X/78)*Math.Cos(p.Z/92)+4*Math.Sin((p.X+p.Z)/44)+1.4*Math.Cos(p.Z/21);
        }
    }

    public enum PunchResult { TooFar, Wrong, Recorded, Finish, Closed }
    public sealed class Race {
        public readonly Course Map;
        public Point Position { get; private set; }
        public int Next { get; private set; }
        public double Time, Distance, Heading, Paper, Energy=100;
        public readonly List<double> Splits=new List<double>();
        public readonly List<Point> Track=new List<Point>();
        public readonly List<double> SplitMetres=new List<double>();
        const double JumpSpeed=3.65, Gravity=9.81;
        double vertical;
        public double Lift {get; private set;}
        public bool Airborne {get{return Lift>0||vertical>0;}}
        public bool Jump(){
            if(Finished||Airborne||Energy<5)return false;
            vertical=JumpSpeed;Energy-=5;return true;
        }
        public bool Finished { get {return Next==Map.Controls.Length;} }
        public bool InRange {get{return !Finished && Position.Distance(Map.Controls[Next])<=4;}}
        public double North {get{return Wrap(-Heading);}}
        public static double Wrap(double angle){return (angle%360+360)%360;}
        public Race(Course map){
            Map=map;Next=1;
            var s=map.Controls[0]; Position=new Point(s.X-2.7,s.Z+.4);
            Track.Add(Position);
            Heading=Wrap(Position.Bearing(map.Controls[1]));
        }
        public void Step(double dt,double forward,double right,bool sprint) {
            if(Finished||dt<=0||double.IsNaN(dt)||double.IsInfinity(dt))return;
            double a=Heading*Math.PI/180,n=Math.Max(1,Math.Sqrt(forward*forward+right*right));
            double dx=(Math.Sin(a)*forward+Math.Cos(a)*right)/n;
            double dz=(Math.Cos(a)*forward-Math.Sin(a)*right)/n;
            int steps=(int)Math.Ceiling(dt/.04);
            for(int i=0;i<steps;i++){
                double tick=dt/steps;
                Time+=tick;
                if(Airborne){
                    Lift+=vertical*tick-.5*Gravity*tick*tick;
                    vertical-=Gravity*tick;
                    if(Lift<=0){Lift=0;vertical=0;}
                }
                bool fast=sprint&&Energy>1&&(forward!=0||right!=0);
                Energy=Math.Min(100,Math.Max(0,Energy+tick*(fast?-5:sprint?0:3)));
                var p=Position;
                double slope=Map.Elevation(new Point(p.X+dx,p.Z+dz))-Map.Elevation(p);
                double factor=Map.OnRoad(p,Map.Forest?2:6)?1:Map.Forest?.86:.94;
                double d=tick*(fast?8.2:6.25)*factor*Math.Max(.42,Math.Min(1.15,1-2*slope));
                var x=new Point(p.X+d*dx,p.Z);
                if(Map.Blocked(x,.4))x=p;
                var z=new Point(x.X,x.Z+d*dz);
                Position=Map.Blocked(z,.4)?x:z;
                Distance+=Position.Distance(p);
                if(Position.Distance(Track[Track.Count-1])>=2)Track.Add(Position);
            }
        }
        // Only completed races can be archived. The header fixes the course format.
        public void SaveRun(Stream stream,int weather,bool gps,int runner){
            if(!Finished)throw new InvalidOperationException();
            var writer=new BinaryWriter(stream);
            writer.Write(0x415A0001);writer.Write(Map.Code);
            writer.Write(weather);writer.Write(gps);writer.Write(runner);
            for(int i=0;i<Splits.Count;i++){writer.Write(Splits[i]);writer.Write(SplitMetres[i]);}
            writer.Write(Track.Count);
            foreach(var p in Track){writer.Write((float)p.X);writer.Write((float)p.Z);}
            writer.Flush();
        }
        public static Race ReadRun(Stream stream,out int weather,out bool gps,out int runner){
            var reader=new BinaryReader(stream);
            if(reader.ReadInt32()!=0x415A0001)throw new InvalidDataException();
            var map=Course.Decode(reader.ReadString());
            weather=reader.ReadInt32();gps=reader.ReadBoolean();runner=reader.ReadInt32();
            if(map==null||weather<0||weather>4||runner<0||runner>3)throw new InvalidDataException();
            var r=new Race(map);
            for(int i=0;i<=map.Count;i++){
                double time=reader.ReadDouble(),distance=reader.ReadDouble();
                if(!(time>r.Time&&time<1e8&&distance>r.Distance&&distance<1e9))throw new InvalidDataException();
                r.Time=time;r.Distance=distance;r.Splits.Add(time);r.SplitMetres.Add(distance);
            }
            int count=reader.ReadInt32();
            if(count<2||count*8L!=stream.Length-stream.Position)throw new InvalidDataException();
            r.Track.Clear();
            for(int i=0;i<count;i++){
                var p=new Point(reader.ReadSingle(),reader.ReadSingle());
                if(!(p.X>=0&&p.X<=map.Size&&p.Z>=0&&p.Z<=map.Size))throw new InvalidDataException();
                r.Track.Add(p);
            }
            r.Next=map.Controls.Length;r.Position=r.Track[count-1];
            if(r.Position.Distance(map.Controls[r.Next-1])>4.01)throw new InvalidDataException();
            return r;
        }
        public PunchResult Punch(){
            if(Finished)return PunchResult.Closed;
            if(!InRange){
                for(int i=1;i<Map.Controls.Length;i++)
                    if(Position.Distance(Map.Controls[i])<=4)return PunchResult.Wrong;
                return PunchResult.TooFar;
            }
            Splits.Add(Time);SplitMetres.Add(Distance);Track.Add(Position);Next++;
            return Finished?PunchResult.Finish:PunchResult.Recorded;
        }
    }
}
