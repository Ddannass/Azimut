using System;
using Azimut;
class RivalsTests {
    static void Main(){
        foreach(var code in Course.Presets){
            var map=Course.Decode(code);
            var line=new RaceLine(map);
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
