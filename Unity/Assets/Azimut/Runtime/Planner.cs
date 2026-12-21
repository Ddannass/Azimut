using UnityEngine;
using System;
using System.Collections.Generic;

namespace Azimut {
    public sealed partial class Game {
        bool editing,placingFinish;
        string planHint="";
        readonly List<Point> draft=new List<Point>();
        void StartPlan(){
            race.Paper=0;editing=true;placingFinish=false;draft.Clear();planHint="";
        }
        void ApplyPlan(Point end){
            var pins=new List<Point>(draft);pins.Add(end);
            var custom=race.Map.Plan(pins.ToArray());
            if(custom==null){planHint="Проверьте расстояния между точками";return;}
            int next=PlayerPrefs.GetInt("plan.count",0);
            PlayerPrefs.SetString("plan."+next,custom.Code);
            PlayerPrefs.SetInt("plan.count",next+1);PlayerPrefs.Save();
            editing=false;Load(custom);
        }
        void Pin(Point p){
            if(race.Map.Blocked(p,5)){planHint="Слишком близко к препятствию";return;}
            foreach(var q in draft)if(q.Distance(p)<20){planHint="Между точками нужно хотя бы 20 м";return;}
            if(placingFinish){ApplyPlan(p);return;}
            if(draft.Count>=13){planHint="Выберите финиш";return;}
            draft.Add(p);planHint="";
        }
        void PlanPanel(){
            GUILayout.Label("Своя дистанция   /   "+race.Map.BaseCode,text);
            GUILayout.Label("Нажмите на карту справа. Сначала старт,\nзатем от 1 до 12 КП по порядку.",text);
            string step=placingFinish?"Укажите финиш":draft.Count==0?"Укажите старт":draft.Count<13?"Укажите КП "+draft.Count:"Выберите финиш";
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
            if(GUILayout.Button("Закрыть редактор",button))editing=false;
            int total=PlayerPrefs.GetInt("plan.count",0);
            if(total>0){
                GUILayout.Label("Сохранённые дистанции",text);
                for(int n=total-1-page*4;n>=Math.Max(0,total-4-page*4);n--){
                    string code=PlayerPrefs.GetString("plan."+n,"");
                    var parts=code.Split('~');
                    if(parts.Length!=2)continue;
                    if(GUILayout.Button("№ "+(n+1)+"    "+parts[0]+"    "+(parts[1].Length/8-2)+" КП",button)){
                        var saved=Course.Decode(code);
                        if(saved!=null){editing=false;Load(saved);}else planHint="Запись повреждена";
                    }
                }
                GUILayout.BeginHorizontal();
                if(page>0&&GUILayout.Button("Новее",button))page--;
                if(total>(page+1)*4&&GUILayout.Button("Старее",button))page++;
                GUILayout.EndHorizontal();
            }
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
