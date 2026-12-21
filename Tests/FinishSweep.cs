using Azimut;
using System;
class Sweep {
 static void Main(){
 int total=0;
 foreach(bool forest in new[]{true,false})
 foreach(int count in new[]{6,8,10,12})
 for(int seed=count==8?0:1;seed<=9999;seed++){
  var m=new Course(forest,count,seed,true);
  var end=m.Controls[count+1];
  if(m.Blocked(end,5)||end.Distance(m.Controls[0])<m.Size*.17||!m.OnRoad(end,1))throw new Exception(m.Code);
  total++;
 }
 Console.WriteLine(total+" separate finishes verified");
 }
}
