using System;
using Azimut;
class RivalsTests {
    static void Main(){
        // A trunk between two otherwise open grid nodes must block the edge.
        var forest=Course.Decode("F08-0173DA");
        var start=new Point(100,100);
        var end=new Point(140,100);
        forest.RegisterStem(new Point(121,100),.35);
        if(!forest.CrossesStem(start,end)||!forest.CrossesStem(end,start)||
           forest.CrossesStem(new Point(100,101),new Point(140,101)))
            throw new Exception("Incorrect trunk intersection");
        forest.Controls[0]=start;
        forest.Controls[1]=end;
        var detour=new RaceLine(forest).Legs[0];
        if(detour==null||detour.Length<3)throw new Exception("Missing detour");
        for(int i=1;i<detour.Length;i++)
            if(forest.CrossesStem(detour[i-1],detour[i]))throw new Exception("Unsafe detour");
        foreach(var code in Course.Presets){
            var map=Course.Decode(code);
            var random=new Random(79);
            for(int n=0;n<5000;n++){
                var p=new Point(random.NextDouble()*map.Size,random.NextDouble()*map.Size);
                if(!map.NearControl(p,6)&&!map.Blocked(p,2))map.RegisterStem(p,.35);
            }
            var line=new RaceLine(map);
            foreach(var leg in line.Legs){
                if(leg==null)throw new Exception("No route "+code);
                for(int k=1;k<leg.Length;k++){
                    var a=leg[k-1];var b=leg[k];
                    int steps=(int)Math.Ceiling(a.Distance(b)*20);
                    for(int j=0;j<steps;j++){
                        double f=(double)j/steps;
                        if(map.AtStem(new Point(a.X+(b.X-a.X)*f,a.Z+(b.Z-a.Z)*f),.29))
                            throw new Exception("Tree on route "+code);
                    }
                }
            }
            for(int i=0;i<10;i++){
                var bot=new Rival(line,i,i%3,i%2==0);
                bot.Advance(bot.Delay);
                if(bot.Distance!=0)throw new Exception("Delay");
                for(double t=bot.Delay;t<4000&&bot.Finish==0;t+=.25){
                    bot.Advance(t);
                    if(bot.Failed||map.Blocked(bot.Position,.4))throw new Exception("Blocked "+code);
                }
                if(bot.Finish<=0||bot.Leg!=map.Controls.Length-1)throw new Exception("No finish");
            }
            Console.WriteLine(code+" 10 rivals passed");
        }
    }
}
