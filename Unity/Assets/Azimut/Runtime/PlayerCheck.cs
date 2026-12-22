using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Azimut {
    public sealed class PlayerCheck : MonoBehaviour {
        Game game;
        int errors;
        public static void Begin(Game host){
            if(Application.isEditor||Array.IndexOf(Environment.GetCommandLineArgs(),"-azimutCheck")<0)return;
            Application.runInBackground=true;
            host.gameObject.AddComponent<PlayerCheck>().game=host;
        }
        void OnEnable(){Application.logMessageReceived+=Log;}
        void OnDisable(){Application.logMessageReceived-=Log;}
        void Log(string message,string trace,LogType kind){
            if(kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)errors++;
        }
        IEnumerator Start(){
            string folder=Path.Combine(Application.persistentDataPath,"Checks");
            Directory.CreateDirectory(folder);
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-checkDisplay")>=0){
                int width=Screen.width,height=Screen.height;
                var desktop=Screen.currentResolution;
                for(int i=0;i<2;i++){
                    game.ToggleDisplay();
                    for(int j=0;j<25;j++)yield return null;
                    if(Screen.fullScreen!=(i==0)||Screen.width!=(i==0?desktop.width:width)||Screen.height!=(i==0?desktop.height:height))errors++;
                    Debug.Log("Display test "+Screen.fullScreenMode+" "+Screen.width+"x"+Screen.height);
                    yield return new WaitForEndOfFrame();
                    var shot=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                    shot.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);shot.Apply();
                    File.WriteAllBytes(Path.Combine(folder,i==0?"FullScreen.png":"Window.png"),shot.EncodeToPNG());
                    Destroy(shot);
                }
                Debug.Log("Display errors "+errors);Application.Quit(errors==0?0:1);yield break;
            }

            for(int i=0;i<46;i++){
                string name=i==45?"TownMap":i==44?"District":i==43?"Steps":i==42?"Arcade":i==41?"Hillside":i==40?"ReliefMap":i==39?"Scree":i==38?"Thicket":i==37?"Deadwood":i==36?"FirClose":i==35?"BareTree":i==34?"AutumnTree":i==33?"Broadleaf":i==32?"Canopy":i==31?"Fern":i==30?"Boulder":i==29?"Stride":i==28?"Track":i==0?"Forest":i==1?"Sprint":i==2?"Flag":i==3?"Run":i==4?"Menu":i==5?"Clear":i==6?"Cloud":i==7?"Fog":i==8?"Rain":i==9?"Gate":i==10?"Result":i==11?"Ring":i==12?"Zigzag":i==13?"Parks":i==14?"Catalog":i==15?"Planner":new[]{"Autumn","Snow","Night","Spring","Options","Outfit","Mass","Replay","Import","Protocol","Network","Pad"}[i-16];
                if(i>=42)game.CheckTown(i-42);else if(i>=40)game.CheckRelief(i==40);else if(i>=38)game.CheckRough(i==39);else if(i==37)game.CheckDeadwood();else if(i==36)game.CheckFir();else if(i>=33)game.CheckBroadleaf(i-33);else if(i==32)game.CheckCanopy();else if(i==31)game.CheckFern();else if(i==30)game.CheckBoulder();else if(i==29)game.CheckStride();else if(i==28)game.CheckTrack();else if(i==27)game.CheckPad();else if(i==26)game.CheckPairPanel();else if(i==25)game.CheckProtocol();else if(i==24)game.CheckImport();else if(i==23)game.CheckReplay();else if(i==22)game.CheckField();else if(i==21)game.CheckKit();else if(i>=16)game.CheckSeason(i-16);else if(i==15)game.CheckPlan();else if(i==14)game.CheckCatalog();else if(i>10)game.CheckLayout(i==11?1:i==12?3:0);else if(i==9)game.CheckGate();else if(i==10)game.CheckResult();else if(i>=5)game.CheckSky(i-5);else if(i==4)game.CheckMenu();else if(i==3)game.CheckRun();else if(i==2)game.CheckFlag();else game.CheckCamera(i==0);
                for(int f=0;f<10;f++)yield return null;
                float start=Time.realtimeSinceStartup;
                int frames=i==3?180:60;
                for(int f=0;f<frames;f++)yield return null;
                if(i==3){Debug.Log("Azimut check distance "+game.Travel);if(game.Travel<3)errors++;}
                float fps=frames/Mathf.Max(.001f,Time.realtimeSinceStartup-start);
                yield return new WaitForEndOfFrame();
                var screen=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);

                screen.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
                screen.Apply();
                File.WriteAllBytes(Path.Combine(folder,name+".png"),screen.EncodeToPNG());
                int magenta=0,visible=0;
                foreach(var c in screen.GetPixels32()){if(c.r>230&&c.g<20&&c.b>230)magenta++;if(c.g>20)visible++;}
                if(visible<Screen.width*Screen.height/10||magenta>Screen.width*Screen.height/100)errors++;
                Destroy(screen);
                Debug.Log("Azimut check "+name+" "+Screen.width+"x"+Screen.height+" "+fps.ToString("0.0")+" fps");
            }

            Debug.Log("Azimut check completed. Errors: "+errors+"; Images: "+folder);
            Application.Quit(errors==0?0:1);
        }
    }
}
