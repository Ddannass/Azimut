using UnityEngine;
namespace Azimut {
    public sealed partial class Landscape {
        readonly Material[] foliage=new Material[4];
        readonly Texture[] sources=new Texture[5];
        readonly RenderTexture[] variants=new RenderTexture[5];
        Material seasonPass;
        int activeSeason=-1;
        public void SetSeason(int mode){
            if(activeSeason==mode)return;
            if(activeSeason<0){
                for(int i=0;i<4;i++)sources[i]=foliage[i].mainTexture;
                sources[4]=floorMaterial.mainTexture;
            }
            activeSeason=mode;
            if(course.Forest)floorMaterial.SetFloat("_Season",mode);
            foliage[0].color=mode==2?RGB(172,182,193):RGB(115,152,138);
            if(needles)needles.color=foliage[0].color;
            if(mode!=0&&!seasonPass)seasonPass=Keep(new Material(Resources.Load<Shader>("Season")));
            for(int i=0;i<5;i++){
                var mat=i==4?floorMaterial:foliage[i];
                var src=sources[i];
                if(i==1&&mode==2){mat.mainTexture=Resources.Load<Texture2D>("BroadWinter");continue;}
                if(mode==0){mat.mainTexture=src;continue;}
                if(!variants[i]){
                    var rt=Keep(new RenderTexture(src.width,src.height,0,RenderTextureFormat.ARGB32));
                    rt.useMipMap=true;rt.autoGenerateMips=true;rt.filterMode=FilterMode.Trilinear;
                    rt.wrapMode=src.wrapMode;rt.Create();variants[i]=rt;
                }
                seasonPass.SetFloat("_Kind",i);seasonPass.SetFloat("_Season",mode);
                var old=RenderTexture.active;
                Graphics.Blit(src,variants[i],seasonPass);
                RenderTexture.active=old;mat.mainTexture=variants[i];
            }
            if(grassMaterial)grassMaterial.SetFloat("_Season",mode);
            if(fernMaterial)fernMaterial.SetFloat("_Season",mode);
            if(blades)blades.SetFloat("_Season",mode);
        }
    }
    public sealed partial class Game {
        int season,lightMode,quality=1,mapMode=1;
        bool options;
        Light lamp;
        readonly string[] seasons={"Лето","Осень","Зима","Весна"};
        readonly string[] lighting={"День","Закат","Ночь"};
        readonly string[] qualityNames={"Экономное","Стандарт","Высокое"};
        readonly string[] mapNames={"Справа вверху","Справа внизу","По запросу"};
        void SetupView(){
            lamp=new GameObject("Headlamp").AddComponent<Light>();
            lamp.type=LightType.Spot;lamp.spotAngle=72;lamp.innerSpotAngle=32;
            lamp.color=new Color(1,.96f,.86f);lamp.range=49;lamp.intensity=16;
            lamp.renderMode=LightRenderMode.ForcePixel;lamp.enabled=false;
            lamp.transform.SetParent(eye.transform,false);
            quality=Mathf.Clamp(PlayerPrefs.GetInt("detail",1),0,2);
            mapMode=Mathf.Clamp(PlayerPrefs.GetInt("chart",1),0,2);
            Detail();
        }
        void Detail(){
            eye.farClipPlane=quality==0?148:quality==1?235:320;
            daylight.shadows=quality==0?LightShadows.Hard:LightShadows.Soft;
            eye.allowMSAA=quality!=0;
        }
        void EnvironmentLight(float cloud,ref Color haze,ref Color ambient){
            land.SetSeason(season);
            lamp.enabled=lightMode==2;
            if(lamp.enabled){
                lamp.transform.position=athlete.position+Vector3.up*1.72f+eye.transform.forward*.21f;
                lamp.transform.rotation=eye.transform.rotation*Quaternion.Euler(6,0,0);
            }
            daylight.transform.rotation=Quaternion.Euler(lightMode==1?16:48,lightMode==1?-62:-38,0);
            daylight.color=new Color(1,.944f,.825f);
            if(lightMode==1){
                daylight.color=new Color(1,.65f,.38f);
                daylight.intensity*=1.24f;
                haze=Color.Lerp(new Color(1,.68f,.47f),new Color(.65f,.5f,.5f),cloud);
                ambient=new Color(.49f,.42f,.47f);
            }else if(lightMode==2){
                daylight.color=new Color(.48f,.65f,1);
                daylight.intensity=.12f;
                ambient=new Color(.115f,.15f,.23f);
                haze=new Color(.055f,.09f,.16f);
            }
            if(sky)sky.SetFloat("_TimeOfDay",lightMode);
        }
        void OptionsPanel(){
            GUILayout.Label("Условия и изображение",text);
            if(GUILayout.Button("Погода · "+skies[weather]+"   ›",button,GUILayout.Height(43)))weather=(weather+1)%5;
            if(GUILayout.Button("Сезон · "+seasons[season]+"   ›",button,GUILayout.Height(43)))season=(season+1)%4;
            if(GUILayout.Button("Свет · "+lighting[lightMode]+"   ›",button,GUILayout.Height(43)))lightMode=(lightMode+1)%3;
            if(GUILayout.Button("Качество · "+qualityNames[quality]+"   ›",button,GUILayout.Height(43))){
                quality=(quality+1)%3;Detail();PlayerPrefs.SetInt("detail",quality);
            }
            if(GUILayout.Button("Карта · "+mapNames[mapMode]+"   ›",button,GUILayout.Height(43)))ChangeMap();
            FieldControls();
            GUILayout.Label("H — положение карты, M — открыть крупно.\nНочью фонарь включается автоматически.\nЗимой вместо дождя идёт снег.",text);
            if(GUILayout.Button("Готово",button,GUILayout.Height(43))){PlayerPrefs.Save();options=false;}
        }
        void ChangeMap(){
            mapMode=(mapMode+1)%3;PlayerPrefs.SetInt("chart",mapMode);
        }
        internal void CheckSeason(int index){
            editing=catalog=options=false;
            if(index==0)Load(new Course(true,12,3421,true,2));
            season=index==0?1:index<3?2:index==3?3:0;
            lightMode=index==0?1:index==2?2:0;
            weather=index==1?3:0;mapMode=2;third=false;
            pitch=0;running=true;autoRun=false;Place();
            if(index==4){options=true;running=false;}
        }
    }
}
