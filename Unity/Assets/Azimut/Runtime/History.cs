using System;
using System.IO;
using UnityEngine;
namespace Azimut {
    public sealed partial class Game {
        bool history;
        int page;
        string[] files=new string[0];
        string fileNotice="";
        string RunFolder {get{return Path.Combine(Application.persistentDataPath,"Runs");}}
        Race previous;
        void PreviousRun(string path){
            previous=null;
            string suffix="_"+race.Map.BaseCode+(race.Map.Custom?"-custom":"")+".azrun";
            try{
                foreach(string file in Directory.EnumerateFiles(RunFolder,"*"+suffix)){
                    if(string.CompareOrdinal(Path.GetFileName(file),Path.GetFileName(path))>=0)continue;
                    try{
                        int mode,who;bool assisted;Race old;
                        using(var stream=File.OpenRead(file))old=Race.ReadRun(stream,out mode,out assisted,out who);
                        if(assisted!=gps||mode!=weather||old.Season!=season||old.Lighting!=lightMode||
                           old.Map.Code!=race.Map.Code||old.TrackTimes.Count==0)continue;
                        if(previous==null||old.Time<previous.Time)previous=old;
                    }catch(Exception e){Debug.LogWarning(e.Message);}
                }
            }catch(Exception e){Debug.LogWarning(e.Message);}
        }
        void Archive(){
            race.Season=season;race.Lighting=lightMode;
            try{
                Directory.CreateDirectory(RunFolder);
                string name=DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff")+"_"+race.Map.BaseCode+(race.Map.Custom?"-custom":"")+".azrun";
                string file=Path.Combine(RunFolder,name);
                using(var stream=File.Open(file+".tmp",FileMode.CreateNew,FileAccess.Write))
                    race.SaveRun(stream,weather,gps,runner);
                File.Move(file+".tmp",file);PreviousRun(file);
            }catch(Exception e){
                result="Не удалось сохранить забег";Debug.LogWarning(e.Message);
            }
        }
        void OpenHistory(){
            history=true;page=0;fileNotice="";files=new string[0];
            try{
                if(Directory.Exists(RunFolder))files=Directory.GetFiles(RunFolder,"*.azrun");
                Array.Sort(files,StringComparer.Ordinal);Array.Reverse(files);
            }catch(Exception e){fileNotice="Папка недоступна";Debug.LogWarning(e.Message);}
        }
        void Review(string path){
            int mode,who;bool assisted;Race saved;
            try{
                using(var stream=File.OpenRead(path))saved=Race.ReadRun(stream,out mode,out assisted,out who);
            }catch(Exception e){fileNotice="Не удалось открыть забег";Debug.LogWarning(e.Message);return;}
            history=false;season=saved.Season;lightMode=saved.Lighting;weather=mode;gps=assisted;runner=who;
            Load(saved.Map);race=saved;Place();PreviousRun(path);
            result=skies[mode]+"  ·  "+(gps?"GPS":"Компас")+"  ·  "+names[who].Split(' ')[0];
        }
        void HistoryPanel(){
            GUILayout.Label("Мои забеги   ·   "+files.Length,text);
            if(files.Length==0)GUILayout.Label("Здесь появятся пройденные дистанции.",text);
            if(fileNotice!="")GUILayout.Label(fileNotice,text);
            int start=page*7;
            for(int i=start;i<Math.Min(files.Length,start+7);i++){
                string name=Path.GetFileNameWithoutExtension(files[i]);
                string label=name.Length>=24?name.Substring(0,10)+"   "+name.Substring(11,5).Replace('-',':')+"    "+name.Substring(24):name;
                if(GUILayout.Button(label,button,GUILayout.Height(39)))Review(files[i]);
            }
            GUILayout.BeginHorizontal();
            if(page>0&&GUILayout.Button("Новее",button))page--;
            if(start+7<files.Length&&GUILayout.Button("Старее",button))page++;
            GUILayout.EndHorizontal();
            if(GUILayout.Button("Закрыть",button,GUILayout.Height(38)))history=false;
        }
    }
}
