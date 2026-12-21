using UnityEngine;
using System;
using System.Collections.Generic;

namespace Azimut {
    public sealed partial class Game {
        bool editing,placingFinish;
        string planHint="";
        readonly List<Point> draft=new List<Point>();
        void StartPlan(){
            race.Paper=0;editing=true;placingFinish=false;draft.Clear();planHint="";planName="";
        }
        void ApplyPlan(Point end){
            var pins=new List<Point>(draft);pins.Add(end);
            var custom=race.Map.Plan(pins.ToArray());
            if(custom==null){planHint="Проверьте расстояния между точками";return;}
            if(!StoreMap(custom))return;beforeImport=null;
            SavePlan(custom,planName);
            editing=false;Load(custom);
        }
        void Pin(Point p){
            if(race.Map.Blocked(p,5)){planHint="Слишком близко к препятствию";return;}
            foreach(var q in draft)if(q.Distance(p)<20){planHint="Между точками нужно хотя бы 20 м";return;}
            if(placingFinish){ApplyPlan(p);return;}
            if(draft.Count>=31){planHint="Выберите финиш";return;}
            draft.Add(p);planHint="";
        }
        void PlanPanel(){
            GUILayout.Label(race.Map.Imported?"Импорт · "+race.Map.Size+" м":"Своя дистанция   /   "+race.Map.BaseCode,text);
            GUILayout.Label("Нажмите на карту справа. Сначала старт,\nзатем от 1 до 30 КП по порядку.",text);
            GUILayout.Label("Название",text);
            planName=GUILayout.TextField(planName,32,GUILayout.Height(29));
            string step=placingFinish?"Укажите финиш":draft.Count==0?"Укажите старт":draft.Count<31?"Укажите КП "+draft.Count:"Выберите финиш";
            GUILayout.Label(step,text);
            if(planHint!="")GUILayout.Label(planHint,text);
            if(draft.Count>0&&GUILayout.Button("Отменить точку",button)){
                if(placingFinish)placingFinish=false;else draft.RemoveAt(draft.Count-1);
                planHint="";
            }
            if(draft.Count>=2){
                if(GUILayout.Button("Сохранить с финишем на старте",button,GUILayout.Height(32)))ApplyPlan(draft[0]);
                if(GUILayout.Button("Поставить финиш на карте",button,GUILayout.Height(32))){placingFinish=true;planHint="";}
            }
            GUILayout.Space(10);
            if(GUILayout.Button("Закрыть редактор",button)){editing=false;if(beforeImport!=null){Load(beforeImport);beforeImport=null;}}
        }
        void PlanClick(Vector2 center,float size){
            var e=Event.current;
            if(e.type!=EventType.MouseDown||e.button!=0||size<=0)return;
            var d=(e.mousePosition-center)/size;
            if(Mathf.Abs(d.x)>.5f||Mathf.Abs(d.y)>.5f)return;
            e.Use();
            Pin(new Point(Math.Round((.5+d.x)*race.Map.Size),Math.Round((.5-d.y)*race.Map.Size)));
        }
        internal void CheckPlan(){
            catalog=false;StartPlan();
            for(int i=0;i<5;i++)Pin(race.Map.Controls[i]);
            if(draft.Count!=5)Debug.LogError("Course editor pin failed");
        }
    }
}
