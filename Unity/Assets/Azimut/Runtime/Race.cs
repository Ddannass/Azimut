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
        public static readonly string[] Presets={
            "F06-0128A","F08-0173DA","F08-0632B","F10-0825DC","F12-3421DB","F12-0619C",
            "S06-0155DA","S08-0901B","S08-0013DC","S10-0825DC","S10-1628A","S12-2531DB"
        };
        public static Func<string,Course> Resolve;
        public readonly byte[] Mask,Picture;
        public bool Imported {get{return Mask!=null;}}
        public Course(string id,int size,byte[] mask,byte[] image){
            originalMap=id;Size=size;Forest=id.StartsWith("IF");Mask=mask;Picture=image;
            Roads=new int[0];Seed=614;
            var centre=new Point(size/2,size/2);
            Controls=new[]{centre,new Point(size/2,size/2+20),centre};Descriptions=new string[3];
            double step=size/256.0;
            for(int y=0;y<256;y++)for(int x=0;x<256;x++){
                if(mask[y*256+x]!=4)continue;
                int start=x;
                while(x<255&&mask[y*256+x+1]==4)x++;
                Obstacles.Add(new Obstacle((start+x+1)*step*.5,(y+.5)*step,(x-start+1)*step,step,6));
            }
        }
        int Cell(double v){return Math.Max(0,Math.Min(255,(int)(v*256/Size)));}
        int Pixel(Point p){return Mask[Cell(p.Z)*256+Cell(p.X)];}
        public readonly bool Forest;
        public readonly int Size;
        public Point[] Controls {get;private set;}
        public readonly List<Obstacle> Obstacles=new List<Obstacle>();
        public readonly int[] Roads;
        public readonly int Seed;
        public bool Separate {get;private set;}
        public readonly int Style;
        public string[] Descriptions {get;private set;}
        public string Layout {get{return new[]{"Исходная","Кольцо","Две петли","Зигзаг"}[Style];}}
        public int Count { get{return Controls.Length-2;} }
        string originalMap,planCode;
        public bool Custom {get{return planCode!=null;}}
        public string Code {get{return planCode??BaseCode;}}
        public readonly bool Terraces;
        public string BaseCode { get{return originalMap??(Terraces?"U":Rugged?"H":Forest?"F":"S")+Count.ToString("00")+"-"+Seed.ToString("0000")+(Separate?"D":"")+(Style==0?"":"ABC"[Style-1].ToString());} }
        public Course Plan(Point[] points){
            if(points==null||points.Length<3||points.Length>32)return null;
            string full=BaseCode+"~";
            bool shared=points[0].Distance(points[points.Length-1])==0;
            for(int i=0;i<points.Length;i++){
                var p=points[i];
                if(p.X!=Math.Round(p.X)||p.Z!=Math.Round(p.Z)||Blocked(p,5))return null;
                if(i!=points.Length-1||!shared)
                    for(int j=0;j<i;j++)if(p.Distance(points[j])<20)return null;
                full+=((int)p.X).ToString("0000")+((int)p.Z).ToString("0000");
            }
            var m=(Course)MemberwiseClone();
            m.originalMap=BaseCode;m.planCode=full;m.Separate=!shared;
            m.Controls=(Point[])points.Clone();m.Descriptions=new string[points.Length];
            return m;
        }
        public double Length { get{
            double length=0;
            for(int i=1;i<Controls.Length;i++)length+=Controls[i-1].Distance(Controls[i]);
            return length;
        }}
        public static Course Decode(string input){
            string code=(input??"").Trim().ToUpperInvariant();
            int separator=code.IndexOf('~');
            if(separator>=0){
                int length=code.Length-separator-1;
                if(separator>34||length<24||length>256||length%8!=0)return null;
                var source=Decode(code.Substring(0,separator));
                if(source==null)return null;
                var points=new Point[length/8];
                for(int i=0;i<points.Length;i++){
                    int x,z,start=separator+1+i*8;
                    if(!int.TryParse(code.Substring(start,4),out x)||!int.TryParse(code.Substring(start+4,4),out z))return null;
                    points[i]=new Point(x,z);
                }
                var custom=source.Plan(points);
                return custom!=null&&custom.Code==code?custom:null;
            }
            if(code.Length==34&&(code.StartsWith("IF")||code.StartsWith("IS")))return Resolve==null?null:Resolve(code);
            string original=code;
            int style=code.Length>=9?"ABC".IndexOf(code[code.Length-1])+1:0;
            if(style>0)code=code.Substring(0,code.Length-1);
            bool separate=code.Length==9&&code[8]=='D';
            if(separate)code=code.Substring(0,8);
            int count,seed;
            if(code.Length!=8||"SFHU".IndexOf(code[0])<0||code[3]!='-'||
               !int.TryParse(code.Substring(1,2),out count)||!int.TryParse(code.Substring(4),out seed)||
               count<6||count>12||count%2!=0||seed<0||(seed==0&&count!=8))return null;
            var map=new Course(code[0]=='F'||code[0]=='H',count,seed,separate,style,code[0]=='H'||code[0]=='U');
            return map.Code==original?map:null;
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
                double x=radius*Math.Cos(angle),z=radius*Math.Sin(angle);
                if(Style==1){
                    radius=(i%3==1?.22:.36)+random.NextDouble()*.07;
                    x=radius*Math.Cos(angle);z=radius*Math.Sin(angle);
                }
                if(Style==2){
                    double a=(i+.23)*2*Math.PI/(count+1);
                    x=.40*Math.Sin(a);z=.31*Math.Sin(2*a);
                }
                if(Style==3){
                    double a=(double)i/count;
                    x=.39*Math.Cos(a*2*Math.PI);
                    z=(i<=count/2?1:-1)*(.13+.20*(i%2)+.07*random.NextDouble());
                }
                if(Style>=2){
                    double turn=offset;
                    double u=x*Math.Cos(turn)-z*Math.Sin(turn);
                    z=x*Math.Sin(turn)+z*Math.Cos(turn);x=u*direction;
                    double fit=Math.Max(1,Math.Max(Math.Abs(x),Math.Abs(z))/.436);
                    x/=fit;z/=fit;
                }
                points[i]=new Point(Math.Round(Size*(.5+x)),Math.Round(Size*(.5+z)));
            }
            points[count+1]=points[0];
            return points;
        }
        public Course(bool forest,int count=8,int seed=0,bool separate=false,int style=0,bool rugged=false) {
            if(style<0||style>3)throw new ArgumentOutOfRangeException();Style=style;
            if(count<6||count>12||count%2!=0||seed<0||seed>9999||(seed==0&&count!=8))throw new ArgumentOutOfRangeException();
            Seed=seed;
            Forest=forest;
            Terraces=!forest&&rugged;
            Size=forest?1200:500;
            if(forest&&rugged)BuildRelief();
            Roads=forest?new[]{160,390,600,805,1040}:new[]{50,150,250,350,450};
            if(Style!=0){
                if(Forest)Roads=Style==3?new[]{243,925}:new[]{175,560,1010};
                Network();
            }
            Controls=seed!=0||Style!=0?Generate(count):forest?new[]{
                new Point(600,140),new Point(385,345),new Point(170,614),new Point(410,960),
                new Point(748,1065),new Point(975,868),new Point(810,625),new Point(1040,375),
                new Point(679,263),new Point(600,140)
            }:new[]{
                new Point(250,50),new Point(151,135),new Point(55,254),new Point(167,356),
                new Point(302,445),new Point(446,347),new Point(344,262),new Point(445,140),
                new Point(277,100),new Point(250,50)
            };
            Descriptions=new string[count+2];
            if(Style>0&&Forest)SetFeatures();
            var rng=new Random(731+Seed*17);
            if(forest) {
                for(int i=0;i<165;i++){
                    var p=new Point(rng.Next(12,Size-12),rng.Next(12,Size-12));
                    if(OnRoad(p,7)||NearControl(p,12)||Blocked(p,7))continue;
                    Obstacles.Add(new Obstacle(p.X,p.Z,4,4,1+rng.NextDouble()*3));
                }
            } else if(Terraces){
                TownBlocks(rng);
            } else {
                for(int a=0;a<5;a++)for(int b=0;b<5;b++)
                    foreach(int x in new[]{24,76})foreach(int z in new[]{24,76}) {
                        var block=new Obstacle(a*100+x,b*100+z,rng.Next(24,33),rng.Next(24,33),rng.Next(8,21));
                        if(rng.NextDouble()>.18 && !Park(new Point(block.X,block.Z)) && !Array.Exists(Controls,p=>block.Contains(p,7))) Obstacles.Add(block);
                    }
            }
            Separate=separate;
            if(separate)Controls[Count+1]=FinishSite();
        }
        public bool Stairs(Point p){
            return Terraces&&Math.Abs(p.Z-100*Math.Round(p.Z/100))<=4&&p.Z>=96&&p.Z<=404&&
                Math.Abs(p.X-50-200*Math.Round((p.X-50)/200))<4;
        }
        public readonly List<Point> Gates=new List<Point>();
        void TownBlocks(Random rng){
            // Introductory sprint begins just below the clock tower.
            if(Seed==173&&Style==1&&Count==8){
                Controls[0]=Controls[Count+1]=new Point(250,59);
                Controls[1]=new Point(250,110);
                Controls[2]=new Point(176,143);
                Controls[3]=new Point(100,211);
                Controls[4]=new Point(150,338);
                Controls[5]=new Point(314,411);
                Controls[6]=new Point(448,351);
                Controls[7]=new Point(354,237);
                Controls[8]=new Point(343,112);
                Descriptions[1]="Верх лестницы";
            }
            for(int i=0;i<Controls.Length;i++){
                var p=Controls[i];
                int row=(int)Math.Round(p.Z/100);
                if(row>=1&&row<=4&&Math.Abs(p.Z-row*100)<10)
                    Controls[i]=new Point(p.X,row*100+(p.Z<row*100?-11:11));
            }
            for(int row=1;row<=4;row++){
                int z=row*100;
                for(int col=0;col<=5;col++){
                    double l=col==0?0:col*100-46,r=col==5?500:col*100+46;
                    if(col==1+(row+Seed)%4){
                        double gap=col*100;
                        Obstacles.Add(new Obstacle((l+gap-3)*.5,z,gap-3-l,8,4.1));
                        Obstacles.Add(new Obstacle((gap+3+r)*.5,z,r-gap-3,8,4.1));
                    }else Obstacles.Add(new Obstacle((l+r)*.5,z,r-l,8,4.1));
                }
                for(int col=0;col<5;col++){
                    if((row+col+Seed)%2==0&&col!=2)continue;
                    int x=50+col*100;
                    var gate=new Point(x,z-17);
                    if(NearControl(gate,20))continue;
                    Gates.Add(gate);
                    foreach(int side in new[]{-1,1})Obstacles.Add(new Obstacle(x+side*9.5,z-17,12,8,11));
                }
            }
            for(int i=0;i<5;i++)for(int j=0;j<5;j++){
                int district=(i+2*j+Seed)%3;
                foreach(int side in new[]{-1,1})foreach(int end in new[]{-1,1}){
                    double x=50+i*100+side*27,z=50+j*100+end*(end>0?14:22);
                    if(Park(new Point(x,z)))continue;
                    double width=district==0?28:rng.Next(17,29),depth=end>0?18:rng.Next(18,26);
                    if(district==2&&end>0&&side==1)continue;
                    var b=new Obstacle(x,z,width,depth,district==0?10:district==1?16:7);
                    if(!Array.Exists(Controls,p=>b.Contains(p,7))){
                        if(district==1&&end<0){
                            double strip=(width-5)*.5;
                            foreach(int half in new[]{-1,1})
                                Obstacles.Add(new Obstacle(x+half*(strip+5)*.5,z,strip,depth,16));
                        }else Obstacles.Add(b);
                    }
                    if(district==2&&end<0){
                        var wing=new Obstacle(x+side*9,z+depth*.5+10,7,20,7);
                        if(!Array.Exists(Controls,p=>wing.Contains(p,7)))Obstacles.Add(wing);
                    }
                }
            }
        }
        bool Boundary(Point p){
            int zone=Cover(p);
            for(int i=0;i<4;i++){
                double a=i*Math.PI*.5;
                int next=Cover(new Point(p.X+5*Math.Cos(a),p.Z+5*Math.Sin(a)));
                if((next==0)!=(zone==0))return true;
            }
            return false;
        }
        void SetFeatures(){
            for(int i=1;i<=Count;i++){
                Point origin=Controls[i];
                int choice=(i+Seed)%3;
                for(int radius=0;radius<=48&&Descriptions[i]==null;radius+=3){
                    for(int j=0;j<24;j++){
                        double a=j*Math.PI/12;
                        var p=new Point(Math.Round(origin.X+radius*Math.Cos(a)),Math.Round(origin.Z+radius*Math.Sin(a)));
                        if(Blocked(p,24))continue;
                        bool close=false;
                        for(int k=0;k<=Count;k++)if(k!=i&&p.Distance(Controls[k])<82){close=true;break;}
                        if(close)continue;
                        if(choice==0){
                            if(!Boundary(p)||OnRoad(p,4))continue;
                            Descriptions[i]="Край поляны";
                        }else if(choice==1){
                            if(RoadKind(p)==0)continue;
                            Descriptions[i]=RoadKind(p)==1?"Дорога":"Тропа";
                        }else{
                            var rock=new Point(p.X+7,p.Z);
                            if(OnRoad(rock,6)||Blocked(rock,6))continue;
                            Obstacles.Add(new Obstacle(rock.X,rock.Z,4,4,2.7));
                            Descriptions[i]="Валун, западная сторона";
                        }
                        Controls[i]=p;break;
                    }
                }
                if(Descriptions[i]==null){
                    int kind=RoadKind(origin);
                    Descriptions[i]=kind==1?"Дорога":kind>1?"Тропа":Scree(origin)?"Каменистый участок":new[]{"Луг","Лес","Подлесок","Чаща"}[Cover(origin)];
                }
            }
        }
        // Choose a clear stretch of road after the map is built so switching
        // finish modes preserves all controls and buildings.
        Point FinishSite(){
            Point last=Controls[Count],best=last;
            double score=double.MaxValue;
            foreach(int z in Roads)for(int x=20;x<Size-19;x+=10){
                var p=new Point(x,Across(z,x));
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
        // Visual stems are registered at placement, separately from map obstacles.
        // Each movement substep is shorter than 0.46 m. Pad cells for that sweep.
        struct Stem {
            public double Height;
            public Point Center;
            public double Radius;
        }
        readonly Dictionary<int,List<Stem>> woodland=new Dictionary<int,List<Stem>>();
        int CellKey(Point p){return (int)Math.Floor(p.X/4)+4096*(int)Math.Floor(p.Z/4);}
        public void ClearStems(){woodland.Clear();}
        public void RegisterStem(Point center,double radius,double height=double.PositiveInfinity){
            var stem=new Stem{Center=center,Radius=radius,Height=height};
            double span=radius+1.1;
            for(int x=(int)Math.Floor((center.X-span)/4);x<=(int)Math.Floor((center.X+span)/4);x++)
                for(int z=(int)Math.Floor((center.Z-span)/4);z<=(int)Math.Floor((center.Z+span)/4);z++){
                    int key=x+4096*z;
                    List<Stem> cell;
                    if(!woodland.TryGetValue(key,out cell))woodland[key]=cell=new List<Stem>();
                    cell.Add(stem);
                }
        }
        public bool AtStem(Point p,double padding){
            List<Stem> cell;
            if(!woodland.TryGetValue(CellKey(p),out cell))return false;
            foreach(var tree in cell)if(p.Distance(tree.Center)<tree.Radius+padding)return true;
            return false;
        }
        // Midpoints spaced at most 1.5 m apart cover the entire segment with
        // the existing 1.1 m cell margin (0.75 m half-step + 0.30 m body).
        public bool CrossesStem(Point a,Point b){
            if(woodland.Count==0)return false;
            double x=b.X-a.X,z=b.Z-a.Z,len2=x*x+z*z;
            if(len2<1e-12)return AtStem(a,.30);
            int count=Math.Max(1,(int)Math.Ceiling(Math.Sqrt(len2)/1.5));
            int last=int.MinValue;
            for(int i=0;i<count;i++){
                double f=(i+.5)/count;
                int key=CellKey(new Point(a.X+x*f,a.Z+z*f));
                if(key==last)continue;
                last=key;
                List<Stem> cell;
                if(!woodland.TryGetValue(key,out cell))continue;
                foreach(var tree in cell){
                    double dx=tree.Center.X-a.X,dz=tree.Center.Z-a.Z;
                    double t=Math.Max(0,Math.Min(1,(dx*x+dz*z)/len2));
                    dx-=t*x;dz-=t*z;
                    double r=tree.Radius+.30;
                    if(dx*dx+dz*dz<r*r)return true;
                }
            }
            return false;
        }
        // Sweep to first contact, then slide the remainder along the tangent.
        internal Point AvoidStems(Point start,Point end,double lift=0){
            List<Stem> cell;
            if(!woodland.TryGetValue(CellKey(start),out cell))return end;
            var p=start;
            for(int pass=0;pass<3;pass++){
                double x=end.X-p.X,z=end.Z-p.Z,len2=x*x+z*z;
                if(len2<1e-14)return p;
                double first=1;
                Point center=default(Point);
                foreach(var tree in cell){
                    if(lift>=tree.Height)continue;
                    double a=p.X-tree.Center.X,b=p.Z-tree.Center.Z,r=tree.Radius+.29;
                    double dot=a*x+b*z;
                    if(dot>=-1e-10)continue; // Ignore roundoff after projecting onto the tangent.
                    double disc=dot*dot-len2*(a*a+b*b-r*r);
                    if(disc<=0)continue;
                    double t=Math.Max(0,(-dot-Math.Sqrt(disc))/len2);
                    if(t<first){first=t;center=tree.Center;}
                }
                if(first>=1)return end;
                p=new Point(p.X+first*x,p.Z+first*z);
                double nx=p.X-center.X,nz=p.Z-center.Z;
                double into=(x*nx+z*nz)/(nx*nx+nz*nz);
                end=new Point(p.X+(1-first)*(x-into*nx),p.Z+(1-first)*(z-into*nz));
            }
            return p;
        }
        public bool Blocked(Point p,double pad) {
            if(p.X<pad||p.Z<pad||p.X>Size-pad||p.Z>Size-pad)return true;
            if(Imported){
                int maxX=Cell(p.X+pad),maxY=Cell(p.Z+pad);
                for(int y=Cell(p.Z-pad);y<=maxY;y++)for(int x=Cell(p.X-pad);x<=maxX;x++)
                    if(Mask[y*256+x]==4)return true;
                return false;
            }
            foreach(var b in Obstacles)if(b.Contains(p,pad))return true;
            return false;
        }
        // Cover is shared by the paper map, scenery and running speed.
        // 0 open, 1 runnable, 2 undergrowth, 3 dense.
        readonly double[] canopy=new double[48*48];
        byte[] tracks;
        double Noise(double x,double z){
            int i=(int)x,j=(int)z,k=j*48+i;
            x-=i;z-=j;x=x*x*(3-2*x);z=z*z*(3-2*z);
            return (canopy[k]*(1-x)+canopy[k+1]*x)*(1-z)+(canopy[k+48]*(1-x)+canopy[k+49]*x)*z;
        }
        public int Cover(Point p){
            if(Imported)return Math.Min(3,Pixel(p));
            if(!Forest||Style==0)return 1;
            double x=Math.Max(0,Math.Min(Size,p.X)),z=Math.Max(0,Math.Min(Size,p.Z));
            double f=.66*Noise(x/125,z/125)+.25*Noise(14+x/49,z/49)+.09*Noise(x/27,z/27);
            f+=Style==1?-.056:Style==3?.052:0;
            return f<.32?0:f<.56?1:f<.68?2:3;
        }
        // Each metre stores a biased distance to the closest trail edge.
        // The high bits record the path type and the dash phase on the chart.
        void Mark(double x,double z,int type){
            int cx=(int)Math.Round(x),cz=(int)Math.Round(z);
            for(int j=Math.Max(0,cz-9);j<=Math.Min(Size,cz+9);j++)
                for(int i=Math.Max(0,cx-9);i<=Math.Min(Size,cx+9);i++){
                    double dx=i-x,dz=j-z;
                    int d=(int)Math.Round(Math.Sqrt(dx*dx+dz*dz)*2)+(type==1?0:3);
                    int k=j*(Size+1)+i;
                    if(d<(tracks[k]&31))tracks[k]=(byte)(d+32*type);
                }
        }
        internal double Across(int t,double x){
            if(!Forest||Style==0)return t;
            return t+65*Math.Sin(x/155+t+Seed%73)+18*Math.Sin(x/48+t*.3);
        }
        void Network(){
            var rng=new Random(Seed*239+Style*953);
            for(int i=0;i<canopy.Length;i++)canopy[i]=rng.NextDouble();
            if(!Forest)return;
            tracks=new byte[(Size+1)*(Size+1)];
            for(int i=0;i<tracks.Length;i++)tracks[i]=31;
            for(int t=0;t<=Size*2;t++){
                double v=t*.5;
                foreach(int axis in Roads)Mark(v,Across(axis,v),1);
                Mark(288+82*Math.Sin(v/137+Seed%11)+.16*v,v,1);
                Mark(1010-68*Math.Cos(v/100+Style)-.21*v,v,1);
                double a=v*Math.PI/600;
                int dash=t%20<13?2:3;
                double radius=204+34*Math.Cos(3*a+Seed%17)+21*Math.Sin(5*a);
                Mark(600+radius*Math.Cos(a)*1.48,600+radius*Math.Sin(a),dash);
                double z=90+.85*v+42*Math.Sin(v/78+Style);
                Mark(v,z,dash);
                if(Style!=3)Mark(v,Size-z+27*Math.Sin(v/39),dash);
                if(Style==2){
                    Mark(228+153*Math.Cos(a),862+118*Math.Sin(a),dash);
                    Mark(948+138*Math.Cos(a),282+149*Math.Sin(a),dash);
                }
            }
        }
        int Sample(Point p){
            int x=(int)Math.Round(p.X),z=(int)Math.Round(p.Z);
            return x<0||z<0||x>Size||z>Size?31:tracks[z*(Size+1)+x];
        }
        // One pedestrian park per east-west band, between the main streets.
        public bool Park(Point p){
            if(Forest||Style==0)return false;
            int x=(int)Math.Round(p.X/100),z=(int)Math.Round(p.Z/100);
            if(x<1||x>4||z<1||z>4)return false;
            int column=1+((z*z+z*3+Seed+Style*7)%17)%4;
            return column==x||(Style==3&&z%2==0&&x==1+(column+1)%4);
        }
        bool Alley(Point p,double half){
            if(!Park(p))return false;
            double x=p.X-100*Math.Round(p.X/100),z=p.Z-100*Math.Round(p.Z/100);
            double width=half*.31;
            int row=(int)Math.Round(p.Z/100),col=(int)Math.Round(p.X/100);
            int kind=(row+Seed+(col%2)*2)%4;
            if(kind==0)return Math.Abs(x-z)<width*1.41||Math.Abs(Math.Sqrt(x*x+z*z)-26)<width;
            if(kind==1)return Math.Abs(z-16*Math.Sin(x*.07))<width*1.35 ||
                (z>0&&Math.Abs(x+z*.43)<width);
            if(kind==2)return Math.Abs(x+.46*z-8)<width ||
                Math.Abs(z+14)<width||Math.Abs(z-21)<width;
            return Math.Abs(x+z)<width*1.41||(z>0&&Math.Abs(x-z*.72)<width*1.24);
        }
        public int RoadKind(Point p){
            if(Imported)return Pixel(p)==5?1:0;
            if(Terraces){
                int row=(int)Math.Round(p.Z/100);
                if(row>=1&&row<=4&&Math.Abs(p.Z-row*100)<14&&Math.Abs(p.X-100*(1+(row+Seed)%4))<3)return 1;
            }
            if(Terraces&&(Math.Abs(p.X-50-100*Math.Round((p.X-50)/100))<=4||
                Math.Abs(p.Z-50-100*Math.Round((p.Z-50)/100))<=4))return 1;
            if(Terraces)return Alley(p,6)?4:0;
            if(!Forest&&Alley(p,6))return 4;
            if(tracks==null)return OnRoad(p,Forest?2:6)?1:0;
            int v=Sample(p);return (v&31)<=5?v>>5:0;
        }
        // Visual distance only. Pace and chart use the original discrete network.
        public double TrackOffset(Point p){
            if(tracks!=null){
                int x=(int)p.X,z=(int)p.Z;
                double u=p.X-x,v=p.Z-z;
                int a=Sample(new Point(x,z))&31,b=Sample(new Point(x+1,z))&31;
                int c=Sample(new Point(x,z+1))&31,d=Sample(new Point(x+1,z+1))&31;
                return .5*((a+(b-a)*u)*(1-v)+(c+(d-c)*u)*v);
            }
            double distance=99;
            foreach(int t in Roads)distance=Math.Min(distance,Math.Min(Math.Abs(p.Z-t),Math.Abs(p.X-Trail(t,p.Z))));
            return distance;
        }
        // One deterministic outcrop per eligible 100 m square. Keep its outline
        // inside that square so map rasterization and movement share a cheap lookup.
        public bool Scree(Point p){
            if(!Forest||Imported||p.X<0||p.Z<0||p.X>=Size||p.Z>=Size)return false;
            int i=(int)p.X/100,j=(int)p.Z/100;
            uint hash=unchecked((uint)(Seed*1597334677+i*73856093+j*19349663));
            hash=unchecked((hash^(hash>>16))*2246822519u);
            hash^=hash>>13;
            if((hash&3)==0)return false;
            double x=p.X-100*i-30-((hash>>2)%41),z=p.Z-100*j-30-((hash>>8)%41);
            if(Math.Abs(x)>27||Math.Abs(z)>27)return false;
            double u=(hash&16384)==0?x:z,v=(hash&16384)==0?z:x;
            v+=u*((hash&32768)==0?.46:-.46)+2*Math.Sin(u*.31);
            u/=15+((hash>>16)%10);v/=8+((hash>>21)%7);
            return u*u+v*v<1+.12*Math.Sin(x*.83+z*.51)&&!OnRoad(p,3);
        }
        public double Pace(Point p){
            int path=RoadKind(p);
            if(path!=0)return path==1||path==4?1:.95;
            if(!Forest)return .94;
            int cover=Cover(p);
            double basePace=cover==0?.97:cover==1?.86:cover==2?.67:.43;
            return Scree(p)?basePace*.85:basePace;
        }

        public double Trail(int t,double z) { return Forest?t+26*Math.Sin((z+Seed%300)/83+t*.13)+9*Math.Cos(z/36):t; }
        public bool OnRoad(Point p,double half) {
            if(Imported)return Pixel(p)==5;
            if(!Forest&&Alley(p,half))return true;
            if(tracks!=null)return (Sample(p)&31)<=2*half+1;
            foreach(int t in Roads)if(Math.Abs(p.Z-t)<half||Math.Abs(p.X-Trail(t,p.Z))<half)return true;
            return false;
        }
        float[] relief;
        public bool Rugged {get{return relief!=null;}}
        public int TerrainCells {get{return Terraces?250:Rugged?Size/2:Forest?240:50;}}
        void BuildRelief(){
            int n=Size/2;
            relief=new float[(n+1)*(n+1)];
            for(int j=0;j<=n;j++)for(int i=0;i<=n;i++)
                relief[j*(n+1)+i]=(float)(1.38*BaseHeight(new Point(2*i,2*j)));
            var rng=new Random(Seed^194071);
            for(int k=0;k<196;k++){
                double cx=rng.Next(20,Size-20),cz=rng.Next(20,Size-20);
                double angle=rng.NextDouble()*Math.PI,c=Math.Cos(angle),s=Math.Sin(angle);
                bool gully=k<32;
                double length=gully?rng.Next(74,146):rng.Next(26,66);
                double width=gully?rng.Next(18,34):length*(.55+.45*rng.NextDouble());
                double height=gully?-.31*width:width*(.16+.15*rng.NextDouble())*(k%3==0?-1:1);
                double radius=length+width;
                for(int j=Math.Max(0,(int)((cz-radius)/2));j<=n&&2*j<=cz+radius;j++)
                for(int i=Math.Max(0,(int)((cx-radius)/2));i<=n&&2*i<=cx+radius;i++){
                    double x=2*i-cx,z=2*j-cz,u=(x*c+z*s)/length;
                    if(Math.Abs(u)>=1)continue;
                    double v=(z*c-x*s)/width+(gully?.39*Math.Sin(4*u):0);
                    double f=1-u*u-v*v;
                    if(f>0)relief[j*(n+1)+i]+=(float)(height*f*f);
                }
            }
        }
        public double Elevation(Point p){
            if(Terraces){
                int row=Math.Max(1,Math.Min(4,(int)Math.Round(p.Z/100)));
                return 3.2*(row-1+Math.Max(0,Math.Min(1,(p.Z-row*100+4)/8)));
            }
            if(!Rugged)return BaseHeight(p);
            int n=TerrainCells;
            double x=Math.Min(n,Math.Max(0,p.X*.5)),z=Math.Min(n,Math.Max(0,p.Z*.5));
            int i=Math.Min(n-1,(int)x),j=Math.Min(n-1,(int)z),k=j*(n+1)+i;
            x-=i;z-=j;
            double a=relief[k],b=relief[k+1],c=relief[k+n+1],d=relief[k+n+2];
            return x+z<=1?a+(b-a)*x+(c-a)*z:d+(c-d)*(1-x)+(b-d)*(1-z);
        }
        double BaseHeight(Point p) {
            if(!Forest||Imported)return 0;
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
        public readonly List<double> TrackTimes=new List<double>();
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
            Track.Add(Position);TrackTimes.Add(0);
            Heading=Wrap(Position.Bearing(map.Controls[1]));
        }
        public const double PaceMultiplier=1.2;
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
                double factor=Map.Pace(p);
                double d=tick*PaceMultiplier*(fast?8.2:6.25)*factor*Math.Max(.42,Math.Min(1.15,1-2*slope));
                var x=new Point(p.X+d*dx,p.Z);
                if(Map.Blocked(x,.4))x=p;
                var z=new Point(x.X,x.Z+d*dz);
                var next=Map.AvoidStems(p,Map.Blocked(z,.4)?x:z,Lift);
                Position=Map.Blocked(next,.4)?p:next;
                Distance+=Position.Distance(p);
                if(Position.Distance(Track[Track.Count-1])>=2||Time-TrackTimes[TrackTimes.Count-1]>=1){Track.Add(Position);TrackTimes.Add(Time);}
            }
        }
        // Only completed races can be archived. The header fixes the course format.
        public int Season,Lighting;
        public void SaveRun(Stream stream,int weather,bool gps,int runner){
            if(!Finished)throw new InvalidOperationException();
            var writer=new BinaryWriter(stream);
            writer.Write(TrackTimes.Count==Track.Count?0x415A0003:0x415A0002);writer.Write(Map.Code);
            writer.Write(weather);writer.Write(gps);writer.Write(runner);writer.Write(Season);writer.Write(Lighting);
            for(int i=0;i<Splits.Count;i++){writer.Write(Splits[i]);writer.Write(SplitMetres[i]);}
            writer.Write(Track.Count);
            for(int i=0;i<Track.Count;i++){writer.Write((float)Track[i].X);writer.Write((float)Track[i].Z);if(TrackTimes.Count==Track.Count)writer.Write(TrackTimes[i]);}
            writer.Flush();
        }
        public static Race ReadRun(Stream stream,out int weather,out bool gps,out int runner){
            var reader=new BinaryReader(stream);
            int version=reader.ReadInt32();
            if(version<0x415A0001||version>0x415A0003)throw new InvalidDataException();
            var map=Course.Decode(reader.ReadString());
            weather=reader.ReadInt32();gps=reader.ReadBoolean();runner=reader.ReadInt32();
            if(map==null||weather<0||weather>4||runner<0||runner>3)throw new InvalidDataException();
            var r=new Race(map);
            if(version>=0x415A0002){r.Season=reader.ReadInt32();r.Lighting=reader.ReadInt32();if(r.Season<0||r.Season>3||r.Lighting<0||r.Lighting>2)throw new InvalidDataException();}
            for(int i=0;i<=map.Count;i++){
                double time=reader.ReadDouble(),distance=reader.ReadDouble();
                if(!(time>r.Time&&time<1e8&&distance>r.Distance&&distance<1e9))throw new InvalidDataException();
                r.Time=time;r.Distance=distance;r.Splits.Add(time);r.SplitMetres.Add(distance);
            }
            int count=reader.ReadInt32();
            if(count<2||count*(version==0x415A0003?16L:8L)!=stream.Length-stream.Position)throw new InvalidDataException();
            r.Track.Clear();r.TrackTimes.Clear();
            for(int i=0;i<count;i++){
                var p=new Point(reader.ReadSingle(),reader.ReadSingle());
                if(!(p.X>=0&&p.X<=map.Size&&p.Z>=0&&p.Z<=map.Size))throw new InvalidDataException();
                r.Track.Add(p);
                if(version==0x415A0003){
                    double when=reader.ReadDouble();
                    if(!(when>=(i==0?0:r.TrackTimes[i-1])&&when<=r.Time))throw new InvalidDataException();
                    r.TrackTimes.Add(when);
                }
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
            Splits.Add(Time);SplitMetres.Add(Distance);Track.Add(Position);TrackTimes.Add(Time);Next++;
            return Finished?PunchResult.Finish:PunchResult.Recorded;
        }
    }
}
