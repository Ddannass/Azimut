using UnityEngine;
using System;

namespace Azimut {
    public sealed class Game : MonoBehaviour {
        public Shader Lit;
        Race race;
        Landscape land;
        Camera eye;
        Transform athlete;
        readonly Transform[] legs=new Transform[2],arms=new Transform[2];
        bool running,paused,third,gps,expanded,autoRun;
        float pitch,noticeUntil,runBlend,speed;
        string notice="";
        GUIStyle text,title,button;
        static readonly Color Ink=new Color(.64f,.03f,.42f);
        void Start(){
            Application.targetFrameRate=60;
            eye=Camera.main;
            eye.nearClipPlane=.07f;eye.farClipPlane=235;eye.fieldOfView=73;
            eye.backgroundColor=new Color(.73f,.81f,.84f);
            eye.clearFlags=CameraClearFlags.SolidColor;
            RenderSettings.fog=true;
            RenderSettings.fogMode=FogMode.Linear;
            RenderSettings.fogStartDistance=35;RenderSettings.fogEndDistance=225;
            RenderSettings.fogColor=eye.backgroundColor;
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.54f,.59f,.65f);
            var sun=GameObject.Find("Sun").GetComponent<Light>();sun.shadowStrength=.74f;sun.intensity=.97f;sun.color=new Color(1,.944f,.825f);
            Load(true);
            PlayerCheck.Begin(this);
        }
        internal void CheckFlag(){
            third=false;pitch=14;
            race.Heading=race.Position.Bearing(race.Map.Controls[0]);
            race.Energy=62;Place();
        }
        internal void CheckCamera(bool forest){
            if(race.Map.Forest!=forest)Load(forest);
            third=forest;running=true;expanded=false;paused=false;
            Place();
        }
        int runner;
        readonly string[] names={"Алина · коралл","Марк · лазурь","Вера · лайм","Илья · золото"};
        readonly Color[] shirts={new Color(.98f,.15f,.03f),new Color(.03f,.52f,.87f),new Color(.59f,.86f,.08f),new Color(1,.62f,.04f)};
        internal void CheckMenu(){running=false;autoRun=false;Place();}
        internal void CheckRun(){
            Load(new Course(true,12,3421));CheckCamera(true);autoRun=true;
        }
        internal double Travel {get{return race.Distance;}}
        string entry="",warning="";
        void Load(bool forest){Load(new Course(forest));}
        void Load(Course map){
            warning="";entry=map.Code;pitch=0;expanded=false;
            if(land!=null)land.Dispose();
            race=new Race(map);
            land=new Landscape(race.Map,Lit);
            Dress();
        }
        void Dress(){
            if(athlete)Destroy(athlete.gameObject);
            athlete=new GameObject("Runner").transform;
            var kit=shirts[runner];
            Color hair=runner==2?new Color(.73f,.46f,.19f):new Color(.17f,.09f,.055f);
            Color skin=runner==1?new Color(.49f,.26f,.16f):new Color(.83f,.54f,.36f);
            float width=runner%2==0?.41f:.47f;
            Body(PrimitiveType.Capsule,new Vector3(0,1.24f,0),new Vector3(width,.36f,.31f),kit);
            Body(PrimitiveType.Sphere,new Vector3(0,.96f,0),new Vector3(.42f,.31f,.33f),new Color(.06f,.11f,.17f));
            Body(PrimitiveType.Sphere,new Vector3(0,1.7f,0),new Vector3(.26f,.32f,.27f),skin);
            Body(PrimitiveType.Sphere,new Vector3(0,1.77f,-.025f),new Vector3(.28f,.22f,.28f),hair);
            Body(PrimitiveType.Sphere,new Vector3(0,1.745f,0),new Vector3(.293f,.065f,.303f),kit);
            if(runner%2==0)Body(PrimitiveType.Sphere,new Vector3(0,runner==0?1.64f:1.82f,-.17f),new Vector3(.12f,runner==0?.32f:.14f,.145f),hair);
            Body(PrimitiveType.Cube,new Vector3(0,1.31f,-.151f),new Vector3(.215f,.15f,.016f),Color.white);
            for(int i=0;i<2;i++){
                float sign=i==0?-1:1;
                legs[i]=Limb(new Vector3(sign*.105f,.94f,0),.9f,.17f);
                arms[i]=Limb(new Vector3(sign*.265f,1.49f,0),.62f,.12f);
                var shoe=Body(PrimitiveType.Sphere,new Vector3(sign*.105f,.068f,.048f),new Vector3(.177f,.135f,.32f),kit);
                shoe.SetParent(legs[i],true);
                var sleeve=Body(PrimitiveType.Capsule,new Vector3(sign*.265f,1.39f,0),new Vector3(.15f,.155f,.15f),kit);
                sleeve.SetParent(arms[i],true);
            }
            Place();
        }
        Transform Body(PrimitiveType type,Vector3 position,Vector3 scale,Color color){
            var obj=GameObject.CreatePrimitive(type);
            obj.transform.SetParent(athlete,false);obj.transform.localPosition=position;
            obj.transform.localScale=scale;obj.GetComponent<Renderer>().sharedMaterial=land.Paint(color);
            Destroy(obj.GetComponent<Collider>());
            return obj.transform;
        }
        Transform Limb(Vector3 pivot,float length,float width){
            var joint=new GameObject("Joint").transform;
            joint.SetParent(athlete,false);joint.localPosition=pivot;
            var part=Body(PrimitiveType.Capsule,pivot-Vector3.up*length/2,new Vector3(width,length/2,width),new Color(.06f,.11f,.17f));
            part.SetParent(joint,true);return joint;
        }
        void Place(){
            var p=land.World(race.Position)+Vector3.up*(float)race.Lift;
            var rot=Quaternion.Euler(0,(float)race.Heading,0);
            athlete.gameObject.SetActive(third||!running);
            athlete.SetPositionAndRotation(p,rot);
            float swing=running?Mathf.Sin((float)race.Distance*2.35f)*34*runBlend:0;
            for(int i=0;i<2;i++){
                float tuck=(float)race.Lift*(i==0?-54f:32f);
                legs[i].localRotation=Quaternion.Euler(swing+tuck,0,0);
                arms[i].localRotation=Quaternion.Euler(-swing-15-tuck,0,0);swing=-swing;
            }
            bool chase=third||!running;
            float back=0;
            if(chase)for(float t=.25f;t<=4;t+=.25f){
                var pos=p-rot*Vector3.forward*t;
                if(race.Map.Blocked(new Point(pos.x,pos.z),.2))break;
                back=t;
            }
            eye.transform.SetPositionAndRotation(p+Vector3.up*(1.68f+.29f*back)-rot*Vector3.forward*back,
                Quaternion.Euler(pitch+back*3,(float)race.Heading,0));
        }
        static int Held(KeyCode a,KeyCode b){return Input.GetKey(a)||Input.GetKey(b)?1:0;}
        void Lock(bool active){
            Cursor.lockState=active?CursorLockMode.Locked:CursorLockMode.None;
            Cursor.visible=!active;
        }
        void OnApplicationFocus(bool focus){if(!focus&&running){paused=true;Lock(false);}}
        void Update(){
            if(!running)return;
            if(Input.GetKeyDown(KeyCode.P)||Input.GetKeyDown(KeyCode.Escape)){
                paused=!paused;Lock(!paused);
            }
            if(paused)return;
            float dt=Mathf.Min(Time.unscaledDeltaTime,1f);
            if(Input.GetKeyDown(KeyCode.V))third=!third;
            if(Input.GetKeyDown(KeyCode.M))expanded=!expanded;
            if(Input.GetKeyDown(KeyCode.R))autoRun=!autoRun;
            if(Input.GetKeyDown(KeyCode.C))race.Paper=0;
            race.Paper=Race.Wrap(race.Paper+dt*117*((Input.GetKey(KeyCode.X)?1:0)-(Input.GetKey(KeyCode.Z)?1:0)));
            race.Heading=Race.Wrap(race.Heading+Input.GetAxisRaw("Mouse X")*2.6f+
                dt*110*((Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.LeftArrow)?1:0)));
            pitch=Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*2.3f,-58,58);
            int reverse=Held(KeyCode.S,KeyCode.DownArrow);
            if(reverse!=0)autoRun=false;
            if(Input.GetKeyDown(KeyCode.Space))race.Jump();
            double previous=race.Distance;
            race.Step(dt,(autoRun?1:Held(KeyCode.W,KeyCode.UpArrow))-reverse,
                (Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),Held(KeyCode.LeftShift,KeyCode.RightShift)!=0);
            speed=dt>0?(float)(race.Distance-previous)/dt:0;
            runBlend=Mathf.MoveTowards(runBlend,race.Distance>previous?1:0,dt*9);
            if(Input.GetKeyDown(KeyCode.E)){
                int code=race.Next+30;
                PunchResult result=race.Punch();
                notice=result==PunchResult.Recorded?"КП "+code+" отмечен":result==PunchResult.Wrong?"Другой пункт":"Подойдите на 4 м";
                noticeUntil=Time.time+2;
                if(race.Finished){running=false;Lock(false);}
            }
            Place();
        }
        static void Line(Vector2 a,Vector2 b,Color color,float width){
            var matrix=GUI.matrix;var old=GUI.color;
            var d=b-a;GUI.color=color;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,a);
            GUI.DrawTexture(new Rect(a.x,a.y-width/2,d.magnitude,width),Texture2D.whiteTexture);
            GUI.matrix=matrix;GUI.color=old;
        }
        static Vector2 Dir(double angle){
            float a=(float)angle*Mathf.Deg2Rad;return new Vector2(Mathf.Sin(a),-Mathf.Cos(a));
        }
        void Arrow(Vector2 a,double heading,Color color,float size){
            Vector2 v=Dir(heading),b=a+v*size;
            Line(a-v*size,b,color,3);
            Line(b,b-Dir(heading+26)*size*.55f,color,3);
            Line(b,b-Dir(heading-26)*size*.55f,color,3);
        }
        Vector2 Paper(Point p,Vector2 center,float size){
            var d=new Vector3((float)(p.X/race.Map.Size-.5), (float)(.5-p.Z/race.Map.Size),0);
            return center+(Vector2)(Quaternion.Euler(0,0,(float)race.Paper)*d)*size;
        }
        void DrawChart(){
            float span=expanded?Mathf.Min(Screen.width*.92f,Screen.height*.8f):Mathf.Min(Screen.width*.37f,Screen.height*.56f);
            var center=expanded?new Vector2(Screen.width/2f,Screen.height*.55f):new Vector2(Screen.width-span/2-18,Screen.height-span/2-18);
            var axis=Dir(race.Paper);
            float s=span/(Mathf.Abs(axis.x)+Mathf.Abs(axis.y));
            var prev=GUI.matrix;
            GUIUtility.RotateAroundPivot((float)race.Paper,center);
            GUI.DrawTexture(new Rect(center.x-s/2,center.y-s/2,s,s),land.Chart);

            GUI.matrix=prev;
            Point[] list=race.Map.Controls;
            float r=s*.02f;
            for(int i=1;i<list.Length;i++){
                var a=Paper(list[i-1],center,s);var b=Paper(list[i],center,s);var f=(b-a).normalized;
                Line(a+f*r,b-f*r,Ink,2);
                bool end=i==list.Length-1;
                for(int j=0;j<24;j++){
                    var u=Dir(j*15);var v=Dir((j+1)*15);
                    Line(b+u*r,b+v*r,Ink,2);
                    if(end)Line(b+u*r*.65f,b+v*r*.65f,Ink,1.5f);
                }
                if(end){
                    double angle=list[0].Bearing(list[1])+race.Paper;
                    for(int j=0;j<3;j++)Line(b+Dir(angle+j*120)*r*2.4f,b+Dir(angle+(j+1)*120)*r*2.4f,Ink,2);
                }else{
                    var old=text.normal.textColor;text.normal.textColor=Ink;
                    GUI.Label(new Rect(b.x+r,b.y-r-15,50,26),i.ToString(),text);text.normal.textColor=old;
                }
            }
            if(gps&&running)Arrow(Paper(race.Position,center,s),race.Heading+race.Paper,new Color(1,.27f,0),12);
        }
        string Clock(double t){return ((int)t/60)+":"+((int)t%60).ToString("00");}
        void OnGUI(){
            if(land==null)return;
            if(text==null){
                text=new GUIStyle(GUI.skin.label){fontSize=16};text.normal.textColor=Color.white;
                title=new GUIStyle(text){fontSize=28,fontStyle=FontStyle.Bold};
                button=new GUIStyle(GUI.skin.button){fontSize=16};
            }
            GUI.backgroundColor=new Color(.06f,.16f,.19f,.96f);
            if(!running||paused){
                float scale=Mathf.Min(1,Screen.height/580f);
                GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
                GUI.Box(new Rect(22,12,400,554),"");
                GUILayout.BeginArea(new Rect(42,22,360,534));
                GUILayout.Label("АЗИМУТ  /  UNITY",title);
                if(race.Finished){
                    GUILayout.Label("Финиш   "+Clock(race.Time)+"   "+(int)race.Distance+" м",text);
                    double last=0;
                    for(int i=0;i<race.Splits.Count;i++){
                        GUILayout.Label((i==race.Map.Count?"Финиш":"КП "+(31+i))+"    "+Clock(race.Splits[i]-last),text);
                        last=race.Splits[i];
                    }
                    if(GUILayout.Button("К выбору дистанции",button)){race=new Race(race.Map);Place();}
                }else{
                    if(!paused){
                        if(GUILayout.Button(race.Map.Forest?"Классика · лес   ›":"Спринт · город   ›",button,GUILayout.Height(46)))Load(!race.Map.Forest);
                        var map=race.Map;
                        GUILayout.BeginHorizontal();
                        if(GUILayout.Button(map.Count+" КП   ›",button))Load(new Course(map.Forest,map.Count==12?6:map.Count+2,Math.Max(1,map.Seed)));
                        if(GUILayout.Button("Новая дистанция",button))Load(new Course(map.Forest,map.Count,1+(map.Seed+UnityEngine.Random.Range(0,9998))%9999));
                        GUILayout.EndHorizontal();
                        GUILayout.BeginHorizontal();
                        entry=GUILayout.TextField(entry,8,GUILayout.Width(116),GUILayout.Height(26));
                        if(GUILayout.Button("Открыть по коду",button)){
                            var selected=Course.Decode(entry);
                            if(selected==null)warning="Пример кода   F12-3421";else Load(selected);
                        }
                        GUILayout.EndHorizontal();
                        GUILayout.Label(warning!=""?warning:race.Map.Code+"   ·   "+(race.Map.Length/1000).ToString("0.00")+" км по прямой",text);
                        if(GUILayout.Button("Бегун · "+names[runner]+"   ›",button,GUILayout.Height(32))){
                            runner=(runner+1)%names.Length;Dress();
                        }
                        if(GUILayout.Button(gps?"С GPS":"Карта и компас",button))gps=!gps;
                        if(GUILayout.Button(third?"От третьего лица":"От первого лица",button))third=!third;
                    }
                    GUILayout.Label("WASD / стрелки — бег   ·   Shift — быстрее\nМышь — обзор   ·   R — автобег\nZ / X — вращать карту   ·   C — север\nM — увеличить   ·   V — камера\nПробел — прыжок   ·   E — отметка до 4 м\nP — пауза",text);
                    if(GUILayout.Button(paused?"Продолжить":"На старт",button,GUILayout.Height(48))){
                        if(!paused){autoRun=false;expanded=false;pitch=0;noticeUntil=0;}
                        paused=false;running=true;Lock(true);Place();
                    }
                    if(paused&&GUILayout.Button("Прервать забег",button)){paused=running=false;race=new Race(race.Map);Place();}
                }
                GUILayout.EndArea();GUI.matrix=Matrix4x4.identity;
                if(!paused&&!race.Finished&&Screen.width>420*scale+Screen.height*.6f)DrawChart();
                return;
            }
            GUI.Box(new Rect(15,15,275,104),"");
            GUI.Label(new Rect(26,22,260,90),Clock(race.Time)+"   ·   "+(int)race.Distance+" м  ·  "+speed.ToString("0.0")+" м/с\n"+
                (race.Next==race.Map.Count+1?"Финиш":"КП "+race.Next+" / "+race.Map.Count+"   ·   код "+(30+race.Next))+"   ·   "+(int)race.Heading+"°",text);
            GUI.Label(new Rect(26,76,58,28),"Силы",text);
            Color saved=GUI.color;
            float fraction=Mathf.Clamp01((float)race.Energy/100f);
            GUI.color=new Color(.06f,.11f,.12f,.95f);
            GUI.DrawTexture(new Rect(84,84,188,12),Texture2D.whiteTexture);
            GUI.color=fraction<.2f?new Color(1,.35f,.22f):fraction<.45f?new Color(1,.76f,.27f):new Color(.74f,.95f,.4f);
            if(fraction>0)GUI.DrawTexture(new Rect(86,86,184*fraction,8),Texture2D.whiteTexture);
            GUI.color=saved;
            float middle=Screen.width/2f;
            GUI.Box(new Rect(middle-95,15,190,92),"");
            Arrow(new Vector2(middle-44,47),race.North,Color.red,23);
            Arrow(new Vector2(middle+44,47),race.Paper,Color.cyan,23);
            GUI.Label(new Rect(middle-80,75,180,28),"Компас       Карта",text);
            for(int i=1;i<race.Map.Controls.Length;i++){
                var cp=race.Map.Controls[i];
                float distance=(float)cp.Distance(race.Position);
                if(distance>12)continue;
                var screen=eye.WorldToScreenPoint(land.World(cp)+Vector3.up*1.95f);
                if(screen.z>.1f)GUI.Box(new Rect(screen.x-22,Screen.height-screen.y-14,44,28),
                    i==race.Map.Controls.Length-1?"Ф":(30+i).ToString());
            }
            DrawChart();
            if(race.InRange||noticeUntil>Time.time)
                GUI.Box(new Rect(middle-145,120,290,38),race.InRange?"E (У) — отметиться":notice);
        }
    }
}

