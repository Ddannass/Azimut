using System;
using System.Collections.Generic;
using Azimut;

class RaceTests {
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    // 2 m grid, then run each leg through the same simulation used in play mode.
    static void RunLeg(Race r){
        Point dest=r.Map.Controls[r.Next],start=r.Position;
        int n=r.Map.Size/2+1;
        Func<Point,int> key=p=>(int)Math.Round(p.Z/2)*n+(int)Math.Round(p.X/2);
        Func<int,Point> loc=k=>new Point((k%n)*2,(k/n)*2);
        int a=key(start),b=key(dest);
        int[] prev=new int[n*n];prev[a]=-1;
        Queue<int> queue=new Queue<int>();queue.Enqueue(a);
        int[] offsets={1,-1,n,-n};
        while(queue.Count>0&&prev[b]==0){
            int k=queue.Dequeue();
            foreach(int d in offsets){
                int j=k+d;
                if(j<=0||j>=n*n||prev[j]!=0||r.Map.Blocked(loc(j),1.2))continue;
                prev[j]=k;queue.Enqueue(j);
            }
        }
        Check(prev[b]!=0,"Unreachable");
        Stack<Point> way=new Stack<Point>();
        for(int k=b;k!=a;k=prev[k])way.Push(loc(k));
        foreach(Point p in way){
            int limit=100;
            while(r.Position.Distance(p)>.25&&limit-->0){
                r.Heading=r.Position.Bearing(p);
                r.Step(.03,1,0,false);
            }
            Check(limit>0,"Blocked");
        }
    }
    static void Main(){
        foreach(bool forest in new[]{true,false}){
            var original=Course.Decode(forest?"F08-0173DA":"S10-0825DC");
            var list=original.Controls;
            Check(original.Plan(new[]{list[0],list[0],list[0]})==null,"Duplicate custom point");
            Check(original.Plan(new[]{list[0],new Point(0,0),list[0]})==null,"Invalid custom point");
            foreach(bool separateEnd in new[]{true,false}){
                var plan=original.Plan(new[]{list[0],list[1],list[2],separateEnd?list[3]:list[0]});
                Check(plan!=null&&plan.Custom&&plan.Separate==separateEnd&&plan.Count==2,"Custom finish");
                var run=new Race(Course.Decode(plan.Code));
                for(int k=1;k<=3;k++){RunLeg(run);run.Punch();}
                Check(run.Finished,"Custom race");
                using(var stream=new System.IO.MemoryStream()){
                    int w,who;bool gps;
                    run.SaveRun(stream,1,false,0);stream.Position=0;
                    var stored=Race.ReadRun(stream,out w,out gps,out who);
                    Check(stored.Map.Code==plan.Code&&stored.Finished,"Custom review");
                }
            }
        }
        Console.WriteLine("4 custom courses and replays: PASS");
        var testMask=new byte[65536];testMask[128*256+128]=4;testMask[0]=3;
        var imported=new Course("IF"+new string('A',32),512,testMask,new byte[]{1,2});
        Course.Resolve=key=>key==imported.BaseCode?imported:null;
        Check(imported.Blocked(new Point(257,257),0)&&imported.Cover(new Point(1,1))==3,"Raster mask");
        var pins=new List<Point>();
        for(int i=0;i<31;i++)pins.Add(new Point(40+32*(i%10),40+48*(i/10)));
        pins.Add(pins[0]);var testPlan=imported.Plan(pins.ToArray());
        var marathon=new Race(Course.Decode(testPlan.Code));
        for(int i=0;i<31;i++){RunLeg(marathon);marathon.Punch();}
        Check(marathon.Finished&&marathon.Map.Count==30,"30 controls");
        Console.WriteLine("Raster and 30 controls: PASS");Course.Resolve=null;
        var codes=new HashSet<string>();
        foreach(string code in Course.Presets){
            Check(codes.Add(code),"Duplicate preset");
            var run=new Race(Course.Decode(code));
            if(run.Map.Forest){
                var hilly=Course.Decode("H"+code.Substring(1));
                Check(hilly!=null&&hilly.Rugged&&!run.Map.Rugged,"Terrain version");
                var again=Course.Decode(hilly.Code);
                for(int cp=0;cp<hilly.Controls.Length;cp++)
                    Check(hilly.Controls[cp].Distance(run.Map.Controls[cp])==0,"Control moved");
                double lo=999,hi=-999;
                for(int x=0;x<1200;x+=10)for(int z=0;z<1200;z+=10){
                    double a=hilly.Elevation(new Point(x,z)),d=hilly.Elevation(new Point(x+2,z+2));
                    double b=hilly.Elevation(new Point(x+2,z)),c=hilly.Elevation(new Point(x,z+2));
                    var left=new Point(x+.5,z+.5);var right=new Point(x+1.5,z+1.5);
                    Check(Math.Abs(hilly.Elevation(left)-(.5*a+.25*b+.25*c))<1e-6,"Lower facet");
                    Check(Math.Abs(hilly.Elevation(right)-(.5*d+.25*b+.25*c))<1e-6,"Upper facet");
                    Check(again.Elevation(left)==hilly.Elevation(left),"Relief code mismatch");
                    lo=Math.Min(lo,a);hi=Math.Max(hi,a);
                }
                Console.WriteLine("{0} relief range {1:F1} m",hilly.Code,hi-lo);
            }
            int rough=0;
            var terrain=run.Map;
            var copy=Course.Decode(code);
            for(int x=5;x<terrain.Size;x+=7)for(int z=5;z<terrain.Size;z+=7){
                var location=new Point(x,z);
                bool stones=terrain.Scree(location);
                Check(stones==copy.Scree(location),"Unstable scree "+code);
                if(!stones)continue;
                rough++;
                Check(terrain.Forest&&terrain.RoadKind(location)==0,"Scree on road or sprint "+code);
                int cover=terrain.Cover(location);
                double normal=cover==0?.97:cover==1?.86:cover==2?.67:.43;
                Check(Math.Abs(terrain.Pace(location)-normal*.85)<1e-8,"Scree pace "+code);
            }
            Check(terrain.Forest?rough>0:rough==0,"Missing or unexpected scree "+code);
            for(int leg=1;leg<run.Map.Controls.Length;leg++){
                RunLeg(run);
                Check(run.InRange,"Preset out of reach");
                run.Punch();
            }
            Check(run.Finished,"Preset finish");
            Console.WriteLine("{0} PASS {1:F0} m",code,run.Map.Length);
        }
        foreach(int fps in new[]{5,15,30,60,120}){
            var flat=new Course(false);
            var sprint=new Race(flat);sprint.Heading=0;
            for(int j=0;j<fps;j++)sprint.Step(1.0/fps,1,0,true);
            Check(Math.Abs(sprint.Distance-9.84)<.00001,"Sprint multiplier");
            foreach(double offset in new[]{0.0,.22,-.22}){
                flat.ClearStems();
                var test=new Race(flat);test.Heading=0;
                var origin=test.Position;
                var tree=new Point(origin.X+offset,origin.Z+2);
                flat.RegisterStem(tree,.21);
                test.Jump();
                for(int j=0;j<fps;j++){
                    test.Step(1.0/fps,1,0,true);
                    Check(test.Position.Distance(tree)>=.49999,"Tree penetration");
                }
                if(offset==0){
                    Check(Math.Abs(test.Distance-1.5)<.00001,"Direct hit");
                    test.Step(.2,-1,0,false);
                    Check(test.Position.Distance(tree)>1,"Reverse from trunk");
                }else Check(test.Position.Z>tree.Z+2,"Slide around tree");
            }
            foreach(bool leap in new[]{false,true}){
                flat.ClearStems();
                var runner=new Race(flat);runner.Heading=0;
                var start=runner.Position;
                for(int n=-10;n<=10;n++)
                    flat.RegisterStem(new Point(start.X+n*.23,start.Z+3.5),.22,.47);
                if(leap)runner.Jump();
                for(int frame=0;frame<fps;frame++)runner.Step(1.0/fps,1,0,true);
                Check(leap?runner.Position.Z>start.Z+7:Math.Abs(runner.Distance-2.99)<.001,"Log crossing");
            }
            flat.ClearStems();
            Race jump=new Race(new Course(false));
            Check(jump.Jump()&&!jump.Jump(),"Double jump");
            jump.Step(.37,1,0,false);
            Check(jump.Lift>.66&&jump.Lift<.69&&jump.Distance>0,"Apex");
            jump.Step(.39,1,0,false);
            Check(!jump.Airborne&&jump.Lift==0&&jump.Next==1&&jump.Jump(),"Ground and no automatic punch");
            Race pace=new Race(new Course(false));
            pace.Heading=0;
            for(int i=0;i<fps*10;i++)pace.Step(1.0/fps,1,0,false);
            Check(Math.Abs(pace.Distance-75)<.00001,"Road pace depends on FPS");
            Check(Math.Abs(pace.Time-10)<.00001,"Timer drift");
            Console.WriteLine("{0} FPS / 10 s: {1:F2} m",fps,pace.Distance);
        }
        foreach(string bad in new[]{"","X08-0001","F12-0000","S07-1234","F08-12345"})Check(Course.Decode(bad)==null,"Invalid code");
        foreach(bool separate in new[]{false,true})
        foreach(bool forest in new[]{false,true})
        foreach(int count in new[]{6,8,10,12})
        for(int seed=1;seed<=100;seed++){
            var map=new Course(forest,count,seed,separate);
            Check((map.Controls[0].Distance(map.Controls[count+1])>80)==separate,"Finish location");
            var copy=Course.Decode(map.Code);
            Check(copy!=null&&copy.Length==map.Length&&copy.Count==count&&copy.Forest==forest,"Replay");
            foreach(var p in map.Controls)Check(!map.Blocked(p,4),"Blocked control");
        }
        Console.WriteLine("1600 generated courses: PASS");
        foreach(int style in new[]{1,2,3})
        foreach(int count in new[]{6,8,10,12})
        foreach(int seed in new[]{173,825}){
            var m=new Course(true,count,seed,true,style);
            var replay=Course.Decode(m.Code);
            Check(replay!=null&&replay.Style==style&&m.Length==replay.Length,"Layout code");
            Check(m.RoadKind(m.Controls[count+1])>0,"Separate finish");
            for(int i=1;i<=count;i++)Check(!m.Blocked(m.Controls[i],4),"Blocked new course");
            for(int x=5;x<1200;x+=17)for(int z=5;z<1200;z+=19){
                var p=new Point(x,z);
                Check(m.Cover(p)==replay.Cover(p)&&m.Pace(p)==replay.Pace(p),"Terrain replay");
                if(m.RoadKind(p)==0&&m.Cover(p)==3)Check(m.Pace(p)<.5,"Thicket speed");
            }
        }
        Console.WriteLine("24 new forest layouts and terrain replay: PASS");
        foreach(bool forest in new[]{false,true})
        foreach(bool separate in new[]{false,true})
        foreach(int variant in new[]{0,1,2,3,4}){
            int seed=variant==0?0:3421,style=Math.Max(0,variant-1);
            int count=seed==0?8:forest?12:6;
            Race r=new Race(new Course(forest,count,seed,separate,style));
            if(forest&&style>0){
                for(int i=1;i<=count;i++){
                    var pin=r.Map.Controls[i];
                    Check(!r.Map.Blocked(pin,4),"Blocked flag");
                    string clue=r.Map.Descriptions[i];
                    Check(!string.IsNullOrEmpty(clue),"Missing clue");
                    if(clue.StartsWith("Валун"))Check(r.Map.Blocked(new Point(pin.X+7,pin.Z),0),"Missing rock");
                    if(clue=="Дорога"||clue=="Тропа")Check(r.Map.RoadKind(pin)>0,"Missing path");
                }
                int[] cells=new int[6];
                for(int x=0;x<1200;x+=5)for(int z=0;z<1200;z+=5){
                    var point=new Point(x,z);
                    int kind=r.Map.RoadKind(point);
                    cells[kind==0?r.Map.Cover(point):kind==1?4:5]++;
                }
                foreach(int n in cells)Check(n>0,"Missing cover or path");
                Check(r.Map.RoadKind(r.Map.Controls[count+1])>0||!separate,"Finish off road");
            }
            if(!forest&&style>0){
                int alleys=0;
                for(int x=0;x<500;x+=2)for(int z=0;z<500;z+=2){
                    var point=new Point(x,z);
                    if(r.Map.RoadKind(point)==4){Check(!r.Map.Blocked(point,.4),"Blocked park");alleys++;}
                }
                Check(alleys>0,"No park");
            }
            Check(r.Punch()==(separate?PunchResult.TooFar:PunchResult.Wrong),"Premature finish");
            r.Paper=73;
            for(int i=0;i<8;i++){r.Heading=i*45;Check(r.North==Race.Wrap(-45*i)&&r.Paper==73,"Compass");}
            for(int i=1;i<r.Map.Controls.Length;i++){
                RunLeg(r);
                Check(r.InRange&&r.Next==i&&!r.Finished,"Manual only");
                Check(r.Punch()==(i==count+1?PunchResult.Finish:PunchResult.Recorded),"Order");
                Check(r.Paper==73,"Map moved");
            }
            Check(r.Punch()==PunchResult.Closed&&r.Splits.Count==count+1,"Duplicate");
            Check(r.Track.Count>100&&r.SplitMetres.Count==count+1&&r.SplitMetres[count]==r.Distance,"Track and leg distances");
            using(var file=new System.IO.MemoryStream()){
                int w,athlete;bool help;
                r.Season=2;r.Lighting=1;
                r.SaveRun(file,4,true,2);file.Position=0;
                var replay=Race.ReadRun(file,out w,out help,out athlete);
                Check(replay.Finished&&replay.Map.Code==r.Map.Code&&replay.Track.Count==r.Track.Count&&
                      replay.Time==r.Time&&replay.Distance==r.Distance&&w==4&&help&&athlete==2,"Saved result");
                Check(replay.TrackTimes.Count==r.Track.Count && replay.TrackTimes[0]==0 && replay.Season==2&&replay.Lighting==1,"Conditions and stamps");
                foreach(double split in replay.Splits) Check(replay.TrackTimes.BinarySearch(split)>=0,"Missing leg timing");
                using(var legacy=new System.IO.MemoryStream()){
                    var writer=new System.IO.BinaryWriter(legacy);
                    writer.Write(0x415A0001);writer.Write(r.Map.Code);
                    writer.Write(0);writer.Write(false);writer.Write(0);
                    for(int i=0;i<r.Splits.Count;i++){writer.Write(r.Splits[i]);writer.Write(r.SplitMetres[i]);}
                    writer.Write(r.Track.Count);
                    foreach(var p in r.Track){writer.Write((float)p.X);writer.Write((float)p.Z);}
                    writer.Flush();legacy.Position=0;
                    var old=Race.ReadRun(legacy,out w,out help,out athlete);
                    Check(old.Finished&&old.TrackTimes.Count==0&&old.Time==r.Time,"Legacy run");
                }
                file.SetLength(file.Length-1);file.Position=0;
                try{Race.ReadRun(file,out w,out help,out athlete);Check(false,"Truncated archive");}
                catch(System.IO.InvalidDataException){}
            }
            Console.WriteLine("{0}: PASS, {2} controls + finish, {1:F0} m",forest?"Forest":"Sprint",r.Distance,count);
        }
    }
}

