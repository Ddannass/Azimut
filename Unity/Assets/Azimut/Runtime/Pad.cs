using UnityEngine;
namespace Azimut {
    public sealed partial class Game {
        bool panel,padPunch;
        int padTurn,padForward,padSide,padMap;
        void ResetPad(){padTurn=padForward=padSide=padMap=0;padPunch=false;}
        void Pad(){
            float y=Screen.height-204;
            if(GUI.Button(new Rect(15,y,128,40),autoRun?"Стоп":"Автобег",button))autoRun=!autoRun;
            if(GUI.Button(new Rect(148,y,74,40),"Пауза",button)){paused=true;ResetPad();Lock(false);}
            if(GUI.RepeatButton(new Rect(15,y+45,65,48),"↶",button))padTurn=-1;
            if(GUI.RepeatButton(new Rect(85,y+45,65,48),"↑",button))padForward=1;
            if(GUI.RepeatButton(new Rect(155,y+45,65,48),"↷",button))padTurn=1;
            if(GUI.RepeatButton(new Rect(15,y+98,65,48),"←",button))padSide=-1;
            if(GUI.RepeatButton(new Rect(85,y+98,65,48),"↓",button))padForward=-1;
            if(GUI.RepeatButton(new Rect(155,y+98,65,48),"→",button))padSide=1;
            if(GUI.RepeatButton(new Rect(15,y+151,48,38),"−",button))padMap=-1;
            if(GUI.Button(new Rect(68,y+151,99,38),"Карта",button))expanded=!expanded;
            if(GUI.RepeatButton(new Rect(172,y+151,48,38),"+",button))padMap=1;
            if(race.InRange&&GUI.Button(new Rect(15,y-50,205,44),"Отметиться",button))padPunch=true;
        }
        internal void CheckPad(){pairPanel=false;panel=true;CheckCamera(false);}
    }
}
