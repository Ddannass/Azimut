using UnityEngine;
using System;
namespace Azimut {
    public sealed partial class Game {
        bool playback,playing;
        int selectedLeg=-1;
        double cursorTime;
        double BeginTime {get{return selectedLeg<=0?0:race.Splits[selectedLeg-1];}}
        double EndTime {get{return selectedLeg<0?race.Time:race.Splits[selectedLeg];}}
        void SelectLeg(int index){
            selectedLeg=index;playing=false;cursorTime=EndTime;
        }
        void PlaybackPanel(){
            GUILayout.Label("Повтор забега",title);
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("‹",button,GUILayout.Width(45)))SelectLeg(selectedLeg<0?race.Map.Count:selectedLeg-1);
            if(GUILayout.Button(selectedLeg<0?"Вся дистанция":selectedLeg==race.Map.Count?"Финиш":"КП "+(selectedLeg+1),button))SelectLeg(-1);
            if(GUILayout.Button("›",button,GUILayout.Width(45)))SelectLeg(selectedLeg==race.Map.Count?-1:selectedLeg+1);
            GUILayout.EndHorizontal();
            double actual=selectedLeg<0?race.Distance:race.SplitMetres[selectedLeg]-(selectedLeg==0?0:race.SplitMetres[selectedLeg-1]);
            double direct=selectedLeg<0?race.Map.Length:race.Map.Controls[selectedLeg].Distance(race.Map.Controls[selectedLeg+1]);
            GUILayout.Label((int)actual+" м по треку  ·  "+(int)direct+" м по прямой",text);
            GUILayout.Label("Время   "+Clock(cursorTime-BeginTime)+" / "+Clock(EndTime-BeginTime),text);
            if(previous!=null){
                double begin=selectedLeg<=0?0:previous.Splits[selectedLeg-1];
                double end=selectedLeg<0?previous.Time:previous.Splits[selectedLeg];
                var diff=EndTime-BeginTime-(end-begin);
                GUILayout.Label("Оранжевый — лучший прошлый забег\nРазница   "+diff.ToString("+0.0;-0.0;0.0")+" с",text);
            }
            float next=GUILayout.HorizontalSlider((float)cursorTime,(float)BeginTime,(float)EndTime);
            if(Math.Abs(next-cursorTime)>.001){playing=false;cursorTime=next;}
            if(GUILayout.Button(playing?"Пауза":"Повтор ×8",button,GUILayout.Height(42))){
                if(cursorTime>=EndTime-.01)cursorTime=BeginTime;
                playing=!playing;
            }
            if(GUILayout.Button("К результатам",button)){playback=playing=false;}
        }
        void TrackLine(Vector2 center,float size){
            if(playback&&previous!=null){
                int start=selectedLeg<=0?0:Math.Max(0,previous.TrackTimes.BinarySearch(previous.Splits[selectedLeg-1]));
                int finish=selectedLeg<0?previous.Track.Count-1:previous.TrackTimes.BinarySearch(previous.Splits[selectedLeg]);
                var oldPos=Paper(previous.Track[start],center,size);
                for(int i=start+1;i<=finish;i++){
                    var next=Paper(previous.Track[i],center,size);
                    if((next-oldPos).sqrMagnitude<3&&i!=finish)continue;
                    Line(oldPos,next,new Color(.96f,.39f,.015f,.86f),4);oldPos=next;
                }
            }
            int first=0,last=race.Track.Count-1;
            if(playback){
                first=Math.Max(0,race.TrackTimes.BinarySearch(BeginTime));
                int end=race.TrackTimes.BinarySearch(cursorTime);
                last=end<0?Math.Max(first,~end-1):end;
            }
            var from=Paper(race.Track[first],center,size);
            for(int k=first+1;k<=last;k++){
                var to=Paper(race.Track[k],center,size);
                if((to-from).sqrMagnitude<3&&k<last)continue;
                Line(from,to,new Color(.02f,.43f,.57f,.95f),3);from=to;
            }
            if(playback){
                Color old=GUI.color;GUI.color=new Color(.01f,.26f,.49f);
                GUI.DrawTexture(new Rect(from.x-5,from.y-5,10,10),Texture2D.whiteTexture);GUI.color=old;
            }
        }
        internal void CheckReplay(){ClearField();CheckResult();playback=true;SelectLeg(2);cursorTime=(BeginTime+EndTime)*.5;}
    }
}
