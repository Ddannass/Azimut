using System;
using Azimut;
class TownTests{
    static void Check(bool ok,string s){if(!ok)throw new Exception(s);}
    static void Main(){
        int total=0;
        foreach(var preset in Course.Presets){
            if(preset[0]!='S')continue;
            var map=Course.Decode(preset=="S08-0901B"?"U08-0173DA":"U"+preset.Substring(1));
            Check(map.Terraces&&Course.Decode(map.Code).Terraces,"Town version");
            Check(!Course.Decode(preset).Terraces,"Legacy");
            foreach(var p in map.Controls)Check(!map.Blocked(p,1),"Control "+preset);
            foreach(var g in map.Gates){
                Check(!map.Blocked(g,.4)&&map.Blocked(new Point(g.X+5,g.Z),.4),"Arch");
                if(!map.Stairs(new Point(g.X,g.Z+17)))continue;
                var copy=Course.Decode(map.Code);
                copy.Controls[0]=new Point(g.X+2.7,g.Z-7.4);
                var runner=new Race(copy);runner.Heading=0;
                for(int i=0;i<420;i++)runner.Step(1.0/60,1,0,false);
                Check(runner.Position.Z>g.Z+21,"Climb "+preset);
                Check(Math.Abs(map.Elevation(runner.Position)-map.Elevation(g)-3.2)<.01,"Height");
                total++;
            }
            var line=new RaceLine(map);
            var player=new Race(map);
            foreach(var leg in line.Legs){
                Check(leg!=null,"Missing leg "+map.Code);
                foreach(var target in leg){
                    for(int step=0;step<5000;step++){
                        var remaining=player.Position.Distance(target);
                        if(remaining<.002)break;
                        player.Heading=player.Position.Bearing(target);
                        player.Step(Math.Min(.05,remaining/9),1,0,false);
                    }
                    Check(player.Position.Distance(target)<.01,"Player stuck "+map.Code);
                }
                Check(player.InRange,"Missed control "+map.Code);
                player.Punch();
            }
            Check(player.Finished,"No player finish "+map.Code);
            var rival=new Rival(line,0,1,true);
            rival.Advance(4000);
            Check(!rival.Failed&&rival.Finish>0,"Finish "+preset);
            Console.WriteLine(map.Code+" arcs "+map.Gates.Count+" finish "+rival.Finish);
        }
        Console.WriteLine(total+" climbs passed");
        int fails=0;
        for(int i=1;i<=200;i++){
            var m=new Course(false,6+i%4*2,i,true,i%4,true);
            var line=new RaceLine(m);
            if(Array.Exists(line.Legs,l=>l==null)){fails++;if(fails<6)Console.WriteLine("No path "+m.Code);}
        }
        Console.WriteLine("200 towns failures "+fails);
        Check(fails==0,"Unreachable controls");
    }
}
