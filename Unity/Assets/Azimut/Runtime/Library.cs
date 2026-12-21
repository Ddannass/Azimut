using System;
using UnityEngine;
namespace Azimut {
    public sealed partial class Game {
        bool library,confirmPlan;
        int libraryPage,selectedPlan=-1;
        string planName="",libraryTitle="",libraryNote="";
        int PlanCount { get{return PlayerPrefs.GetInt("plan.count",0);} }
        void SavePlan(Course map,string caption){
            int slot=PlanCount;
            PlayerPrefs.SetString("plan."+slot,map.Code);
            PlayerPrefs.SetString("caption."+slot,string.IsNullOrWhiteSpace(caption)?"Дистанция "+(slot+1):caption.Trim());
            PlayerPrefs.SetInt("plan.count",slot+1);PlayerPrefs.Save();
        }
        void OpenLibrary(){
            library=true;libraryPage=0;selectedPlan=-1;confirmPlan=false;
            libraryTitle="";libraryNote="";
        }
        void RemovePlan(int slot){
            int total=PlanCount;
            if(slot<0||slot>=total)return;
            for(int i=slot;i<total-1;i++){
                PlayerPrefs.SetString("plan."+i,PlayerPrefs.GetString("plan."+(i+1)));
                PlayerPrefs.SetString("caption."+i,Caption(i+1));
            }
            PlayerPrefs.DeleteKey("plan."+(total-1));PlayerPrefs.DeleteKey("caption."+(total-1));
            PlayerPrefs.SetInt("plan.count",total-1);PlayerPrefs.Save();OpenLibrary();
        }
        string Caption(int n){return PlayerPrefs.GetString("caption."+n,"Дистанция "+(n+1));}
        void LibraryPanel(){
            GUILayout.Label("Мои дистанции   ·   "+PlanCount,text);
            if(selectedPlan>=0){
                libraryTitle=GUILayout.TextField(libraryTitle,32,GUILayout.Height(30));
                if(confirmPlan){
                    GUILayout.Label("Убрать из списка? Забеги сохранятся.",text);
                    if(GUILayout.Button("Да, убрать",button))RemovePlan(selectedPlan);
                    if(GUILayout.Button("Отмена",button))confirmPlan=false;
                    return;
                }
                if(GUILayout.Button("Сохранить название",button)&&libraryTitle.Trim().Length>0){
                    PlayerPrefs.SetString("caption."+selectedPlan,libraryTitle.Trim());PlayerPrefs.Save();OpenLibrary();
                }
                if(GUILayout.Button("Убрать из списка",button))confirmPlan=true;
                if(GUILayout.Button("Назад",button))OpenLibrary();
                return;
            }
            GUILayout.Label("Название текущей дистанции",text);
            libraryTitle=GUILayout.TextField(libraryTitle,32,GUILayout.Height(28));
            if(GUILayout.Button("Сохранить текущую",button,GUILayout.Height(32))){
                SavePlan(race.Map,libraryTitle);libraryPage=0;libraryTitle="";libraryNote="Сохранено";
            }
            if(libraryNote!="")GUILayout.Label(libraryNote,text);
            int total=PlanCount;
            for(int n=total-1-libraryPage*6;n>=Math.Max(0,total-6-libraryPage*6);n--){
                GUILayout.BeginHorizontal();
                if(GUILayout.Button(Caption(n),button,GUILayout.Height(36))){
                    var map=Course.Decode(PlayerPrefs.GetString("plan."+n,""));
                    if(map!=null){Load(map);library=false;}else libraryNote="Карта не найдена или повреждена";
                }
                if(GUILayout.Button("…",button,GUILayout.Width(43),GUILayout.Height(36))){
                    selectedPlan=n;libraryTitle=Caption(n);
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.BeginHorizontal();
            if(libraryPage>0&&GUILayout.Button("Новее",button))libraryPage--;
            if(total>(libraryPage+1)*6&&GUILayout.Button("Старее",button))libraryPage++;
            GUILayout.EndHorizontal();
            if(GUILayout.Button("Закрыть",button,GUILayout.Height(33)))library=false;
        }
    }
}
