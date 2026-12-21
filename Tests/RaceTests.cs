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
        foreach(int fps in new[]{5,15,30,60,120}){
            Race jump=new Race(new Course(false));
            Check(jump.Jump()&&!jump.Jump(),"Double jump");
            jump.Step(.37,1,0,false);
            Check(jump.Lift>.66&&jump.Lift<.69&&jump.Distance>0,"Apex");
            jump.Step(.39,1,0,false);
            Check(!jump.Airborne&&jump.Lift==0&&jump.Next==1&&jump.Jump(),"Ground and no automatic punch");
            Race pace=new Race(new Course(false));
            pace.Heading=0;
            for(int i=0;i<fps*10;i++)pace.Step(1.0/fps,1,0,false);
            Check(Math.Abs(pace.Distance-62.5)<.00001,"Road pace depends on FPS");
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
        foreach(bool forest in new[]{false,true})
        foreach(bool separate in new[]{false,true})
        foreach(int seed in new[]{0,3421}){
            int count=seed==0?8:forest?12:6;
            Race r=new Race(new Course(forest,count,seed,separate));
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
                r.SaveRun(file,4,true,2);file.Position=0;
                var replay=Race.ReadRun(file,out w,out help,out athlete);
                Check(replay.Finished&&replay.Map.Code==r.Map.Code&&replay.Track.Count==r.Track.Count&&
                      replay.Time==r.Time&&replay.Distance==r.Distance&&w==4&&help&&athlete==2,"Saved result");
                file.SetLength(file.Length-1);file.Position=0;
                try{Race.ReadRun(file,out w,out help,out athlete);Check(false,"Truncated archive");}
                catch(System.IO.InvalidDataException){}
            }
            Console.WriteLine("{0}: PASS, {2} controls + finish, {1:F0} m",forest?"Forest":"Sprint",r.Distance,count);
        }
    }
}

