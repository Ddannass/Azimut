using UnityEngine;
namespace Azimut {
    public sealed partial class Game {
        readonly string[] skies={"Ясно","Облачно","Туман","Дождь","Переменная"};
        readonly Vector3[] states={Vector3.zero,new Vector3(.78f,.15f,0),new Vector3(.88f,1,0),new Vector3(1,.45f,1)};
        readonly int[] cycle={0,1,3,1,2,0};
        Material sky;
        Light daylight;
        int weather;
        float rain,seconds;
        void InitSky(){
            daylight=GameObject.Find("Sun").GetComponent<Light>();
            var shader=Resources.Load<Shader>("Atmosphere");
            if(shader&&shader.isSupported){
                sky=new Material(shader);
                RenderSettings.skybox=sky;eye.clearFlags=CameraClearFlags.Skybox;
            }else Debug.LogError("Atmosphere shader missing");
        }
        void OnDestroy(){Disconnect();if(sky)Destroy(sky);}
        void Conditions(){
            float time=(float)race.Time;
            Vector3 state;
            if(weather==4){
                float stage=time/55;
                int index=(int)stage%cycle.Length;
                float mix=Mathf.SmoothStep(0,1,(stage%1-.6f)/.4f);
                state=Vector3.Lerp(states[cycle[index]],states[cycle[(index+1)%cycle.Length]],mix);
            }else state=states[weather];
            if(!paused)seconds+=Time.unscaledDeltaTime;
            rain=state.z;
            daylight.intensity=Mathf.Lerp(1.08f,.23f,state.x);
            daylight.shadowStrength=Mathf.Lerp(.74f,.22f,state.x);
            RenderSettings.fogStartDistance=Mathf.Lerp(38,1,state.y);
            RenderSettings.fogEndDistance=Mathf.Lerp(eye.farClipPlane-10,53,state.y);
            var haze=Color.Lerp(new Color(.79f,.88f,.95f),new Color(.57f,.63f,.67f),state.x);

            var ambient=Color.Lerp(new Color(.52f,.58f,.67f),new Color(.53f,.57f,.62f),state.x);
            EnvironmentLight(state.x,ref haze,ref ambient);
            if(race.Map.Forest&&lightMode!=2){
                float clear=1-state.x;
                daylight.shadowStrength+=.12f*clear;
                RenderSettings.fogStartDistance=Mathf.Lerp(12,1,state.y);
                RenderSettings.fogEndDistance=Mathf.Lerp(eye.farClipPlane*.83f,53,state.y);
                if(lightMode==0){
                    daylight.transform.rotation=Quaternion.Euler(34+14*state.x,-48,0);
                    daylight.color=Color.Lerp(new Color(1,.903f,.77f),Color.white,state.x);
                    ambient=Color.Lerp(new Color(.43f,.52f,.63f),ambient,state.x);
                    haze=Color.Lerp(new Color(.67f,.77f,.82f),haze,state.x);
                }
            }
            RenderSettings.ambientSkyColor=ambient;
            RenderSettings.ambientEquatorColor=ambient*new Color(.92f,.89f,.83f);
            RenderSettings.ambientGroundColor=ambient*new Color(.68f,.57f,.45f);
            RenderSettings.fogColor=eye.backgroundColor=haze;
            if(sky){
                sky.SetFloat("_Cover",state.x);sky.SetFloat("_Clock",seconds);
                sky.SetColor("_Haze",haze);
                sky.SetVector("_SunDir",-daylight.transform.forward);
            }
            land.Wet(season==2?0:rain);
        }
        void Rain(){
            if(rain<=0||Event.current.type!=EventType.Repaint)return;
            for(int i=1;i<=200*rain;i++){
                float depth=.45f+(i*37%101)*.009f;
                if(season==2){
                    float sy=Mathf.Repeat(i*.3191f+seconds*.23f*depth,1);
                    float sx=Mathf.Repeat(i*.756177f+.025f*Mathf.Sin(seconds+i)+seconds*.025f+(float)race.Heading*.008f,1);
                    var old=GUI.color;GUI.color=new Color(1,1,1,.75f);
                    GUI.DrawTexture(new Rect(sx*Screen.width,sy*Screen.height,depth*3,depth*3),Texture2D.whiteTexture);
                    GUI.color=old;continue;
                }
                float y=Mathf.Repeat(i*.3191f+seconds*depth*1.94f,1.05f)-.05f;
                float x=Mathf.Repeat(i*.756177f-y*.093f+(float)race.Heading*.008f,1);
                var a=new Vector2(x*Screen.width,y*Screen.height);
                Line(a,a+new Vector2(-2,14)*depth*Screen.height/720,new Color(.83f,.92f,1,.19f*depth),1);
            }
        }
        internal void CheckSky(int mode){
            weather=mode;running=true;autoRun=false;third=false;pitch=-9;Place();
        }
    }
}
