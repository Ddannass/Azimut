using UnityEngine;
using System;

namespace Azimut {
    public sealed partial class Game : MonoBehaviour {
        public Shader Lit;
        Race race;
        Landscape land;
        Camera eye;
        Transform athlete;
        readonly Transform[] knees=new Transform[2],elbows=new Transform[2];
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
            InitSky();Load(new Course(true,8,173,true,1));
            PlayerCheck.Begin(this);
        }
        internal void CheckFlag(){
            third=false;pitch=14;
            race.Heading=race.Position.Bearing(race.Map.Controls[0]);
            race.Energy=62;Place();
        }
        internal void CheckCamera(bool forest){
            if(race.Map.Forest!=forest)Load(new Course(forest));
            third=forest;running=true;expanded=false;paused=false;
            Place();
        }
        int runner;
        readonly string[] names={"Алина · коралл","Марк · лазурь","Вера · лайм","Илья · золото"};
        readonly Color[] shirts={new Color(.98f,.15f,.03f),new Color(.03f,.52f,.87f),new Color(.59f,.86f,.08f),new Color(1,.62f,.04f)};
        bool gatePreview;
        internal void CheckGate(){
            gatePreview=true;
            weather=0;third=false;pitch=0;
            var target=race.Map.Controls[race.Map.Count+1];
            var point=land.World(target);land.Meadow(point,seconds);
            eye.transform.SetPositionAndRotation(point+new Vector3(0,1.7f,-6),Quaternion.identity);
            running=false;
        }
        internal void CheckResult(){
            gatePreview=false;
            Load(new Course(true,6,1));weather=0;
            for(int i=0;i<12000&&!race.Finished;i++){
                if(race.InRange)race.Punch();
                else{
                    race.Heading=race.Position.Bearing(race.Map.Controls[race.Next])+17*Math.Sin(race.Time*.19);
                    race.Step(.1,1,0,false);
                }
            }
            if(!race.Finished)Debug.LogError("Finish test failed");
            running=false;result="Тестовый забег";Place();
            using(var memory=new System.IO.MemoryStream()){
                race.SaveRun(memory,weather,gps,runner);memory.Position=0;
                race=Race.ReadRun(memory,out weather,out gps,out runner);
            }
        }
        internal void CheckLayout(int style){
            Load(new Course(style!=0,style==1?8:10,style==1?173:825,true,style==0?3:style));CheckMenu();
        }
        bool catalog,catalogForest;
        readonly string[] titles={"Первая просека","Луговое кольцо","Двойной след","Лесной зигзаг","Две долины","Северная чаща",
            "Утренний квартал","Дворы","Сквозной проход","Парковые аллеи","Бульварное кольцо","Городские петли"};
        internal void CheckCatalog(){catalog=true;catalogForest=true;running=false;}
        void Catalog(){
            GUILayout.Label("Готовые дистанции   /   12",text);
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("Классика",button,GUILayout.Height(34)))catalogForest=true;
            if(GUILayout.Button("Спринт",button,GUILayout.Height(34)))catalogForest=false;
            GUILayout.EndHorizontal();
            GUILayout.Label(catalogForest?"Лес   ·   6 маршрутов":"Город   ·   6 маршрутов",text);
            int start=catalogForest?0:6;
            for(int i=start;i<start+6;i++){
                string code=Course.Presets[i];
                string count=int.Parse(code.Substring(1,2))+" КП";
                string end=code.Contains("D")?"отдельный финиш":"финиш на старте";
                if(GUILayout.Button(titles[i]+"\n"+count+"   ·   "+end,button,GUILayout.Height(52))){
                    catalog=false;Load(Course.Decode(code));
                }
            }
            if(GUILayout.Button("Назад",button,GUILayout.Height(31)))catalog=false;
        }
        internal void CheckMenu(){running=false;autoRun=false;Place();}
        internal void CheckRun(){
            Load(new Course(true,12,3421,true,2));CheckCamera(true);autoRun=true;
        }
        internal double Travel {get{return race.Distance;}}
        string entry="",warning="";
        void Load(bool forest){Load(new Course(forest,8,0,race!=null&&race.Map.Separate,race==null?1:race.Map.Style));}
        void Load(Course map){
            warning="";entry=map.BaseCode;pitch=0;expanded=false;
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
                legs[i]=Limb(new Vector3(sign*.105f,.94f,0),.44f,.166f);
                arms[i]=Limb(new Vector3(sign*.265f,1.49f,0),.31f,.117f);
                var knee=new Vector3(sign*.105f,.50f,0);
                knees[i]=Limb(knee,.426f,.128f);
                knees[i].SetParent(legs[i],true);
                var elbow=new Vector3(sign*.265f,1.18f,0);
                elbows[i]=Limb(elbow,.282f,.102f);
                elbows[i].SetParent(arms[i],true);
                Body(PrimitiveType.Sphere,elbow-Vector3.up*.326f,new Vector3(.092f,.148f,.108f),skin).SetParent(elbows[i],true);
                var shoe=Body(PrimitiveType.Sphere,new Vector3(sign*.105f,.068f,.048f),new Vector3(.177f,.135f,.32f),kit);
                shoe.SetParent(knees[i],true);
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
            land.Meadow(p,seconds);
            var rot=Quaternion.Euler(0,(float)race.Heading,0);
            athlete.gameObject.SetActive(third||!running);
            athlete.SetPositionAndRotation(p,rot);
            float phase=(float)race.Distance*1.74f;
            float stride=running?runBlend:0;
            athlete.position+=Vector3.up*(stride*.036f*Mathf.Cos(2*phase));
            for(int i=0;i<2;i++){
                float lift=(float)race.Lift;
                float swing=Mathf.Sin(phase)*stride;
                float kick=Mathf.Max(0,Mathf.Cos(phase-.65f))*stride;
                legs[i].localRotation=Quaternion.Euler(32*swing-13*stride+lift*(i==0?-49:18),0,0);
                knees[i].localRotation=Quaternion.Euler(5+11*stride+71*kick+lift*35,0,0);
                arms[i].localRotation=Quaternion.Euler(5+34*stride-36*swing,0,0);
                elbows[i].localRotation=Quaternion.Euler(-14-68*stride,0,0);
                phase+=Mathf.PI;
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
            Conditions();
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
                if(race.Finished){running=false;race.Paper=0;Lock(false);Record();Archive();}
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
            var center=expanded?new Vector2(Screen.width/2f,Screen.height*.48f):new Vector2(Screen.width-span/2-18,Screen.height-span/2-18);
            if(race.Finished||(!running&&!paused)){
                float available=Screen.width-440*Mathf.Min(1,Screen.height/580f);
                span=Mathf.Min(available-26,Screen.height*.84f);
                center=new Vector2(Screen.width-available*.5f,Screen.height*.47f);
            }
            var axis=Dir(race.Paper);
            float s=span/(Mathf.Abs(axis.x)+Mathf.Abs(axis.y));
            var prev=GUI.matrix;
            GUIUtility.RotateAroundPivot((float)race.Paper,center);
            GUI.DrawTexture(new Rect(center.x-s/2,center.y-s/2,s,s),land.Chart);

            GUI.matrix=prev;
            if(editing)PlanClick(center,s);
            Point[] list=editing?draft.ToArray():race.Map.Controls;
            if(race.Finished&&Event.current.type==EventType.Repaint){
                var from=Paper(race.Track[0],center,s);
                for(int k=1;k<race.Track.Count;k++){
                    var to=Paper(race.Track[k],center,s);
                    if((to-from).sqrMagnitude<3&&k<race.Track.Count-1)continue;
                    Line(from,to,new Color(.02f,.43f,.57f,.9f),3);from=to;
                }
            }
            float r=s*.02f;
            if(editing&&list.Length>0){
                var start=Paper(list[0],center,s);
                double angle=list.Length>1?list[0].Bearing(list[1]):0;
                for(int j=0;j<3;j++)Line(start+Dir(angle+j*120)*r*1.6f,start+Dir(angle+(j+1)*120)*r*1.6f,Ink,2);
            }
            for(int i=1;i<list.Length;i++){
                var a=Paper(list[i-1],center,s);var b=Paper(list[i],center,s);var f=(b-a).normalized;
                Line(a+f*r,b-f*r,Ink,2);
                bool end=!editing&&i==list.Length-1;
                for(int j=0;j<24;j++){
                    var u=Dir(j*15);var v=Dir((j+1)*15);
                    Line(b+u*r,b+v*r,Ink,2);
                    if(end)Line(b+u*r*.65f,b+v*r*.65f,Ink,1.5f);
                }
                if(end){
                    b=Paper(list[0],center,s);
                    double angle=list[0].Bearing(list[1])+race.Paper;
                    for(int j=0;j<3;j++)Line(b+Dir(angle+j*120)*r*2.4f,b+Dir(angle+(j+1)*120)*r*2.4f,Ink,2);
                }else{
                    var old=text.normal.textColor;text.normal.textColor=Ink;
                    GUI.Label(new Rect(b.x+r,b.y-r-15,50,26),i.ToString(),text);text.normal.textColor=old;
                }
            }
            if(race.Map.Forest&&race.Map.Style>0&&(!running||expanded)){
                float top=center.y+span*.5f+3;
                float left=center.x-span*.5f;
                GUI.Box(new Rect(left,top,span,38),"");
                var names=new[]{"Луг","Лес","Подлесок","Чаща"};
                var shades=new Color32[]{new Color32(255,215,94,255),new Color32(250,248,241,255),new Color32(171,219,147,255),new Color32(74,169,96,255)};
                var oldColor=GUI.color;
                for(int k=0;k<4;k++){
                    float x=left+8+span*k/4;
                    GUI.color=shades[k];GUI.DrawTexture(new Rect(x,top+11,15,15),Texture2D.whiteTexture);
                    GUI.color=oldColor;GUI.Label(new Rect(x+19,top+6,span/4-24,28),names[k],text);
                }
            }
            if(gps&&running)Arrow(Paper(race.Position,center,s),race.Heading+race.Paper,new Color(1,.27f,0),12);
        }
        string result="";
        void Record(){
            string key="best."+race.Map.Code+"."+weather+"."+gps;
            float best=PlayerPrefs.GetFloat(key,0);
            if(best<=0||race.Time<best){
                best=(float)race.Time;PlayerPrefs.SetFloat(key,best);PlayerPrefs.Save();
                result="Личный рекорд   "+Clock(best);
            }else result="Лучшее время   "+Clock(best);
        }
        string Clock(double t){return ((int)t/60)+":"+((int)t%60).ToString("00");}
        void OnGUI(){
            if(land==null||gatePreview)return;
            if(text==null){
                text=new GUIStyle(GUI.skin.label){fontSize=16};text.normal.textColor=Color.white;
                title=new GUIStyle(text){fontSize=28,fontStyle=FontStyle.Bold};
                button=new GUIStyle(GUI.skin.button){fontSize=16};
            }
            Rain();
            GUI.backgroundColor=new Color(.06f,.16f,.19f,.96f);
            if(!running||paused){
                float scale=Mathf.Min(1,Screen.height/580f);
                GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
                GUI.Box(new Rect(22,12,400,554),"");
                GUILayout.BeginArea(new Rect(42,22,360,534));
                GUILayout.Label("АЗИМУТ  /  UNITY",title);
                if(editing)PlanPanel();
                else if(catalog)Catalog();
                else if(history)HistoryPanel();
                else if(race.Finished){
                    GUILayout.Label("Финиш   "+Clock(race.Time)+"   "+(int)race.Distance+" м",text);
                    GUILayout.Label((race.Map.Custom?"Своя · "+race.Map.Count+" КП":race.Map.Code)+"   ·   "+(int)race.Map.Length+" м по прямой",text);
                    GUILayout.Label(result,text);
                    GUILayout.Label("Бирюзовая линия — ваш путь",text);
                    double last=0,metres=0;
                    for(int i=0;i<race.Splits.Count;i++){
                        GUILayout.Label((i==race.Map.Count?"Финиш":"КП "+(31+i))+"    "+Clock(race.Splits[i]-last)+"     "+(int)(race.SplitMetres[i]-metres)+" м",text,GUILayout.Height(23));
                        metres=race.SplitMetres[i];
                        last=race.Splits[i];
                    }
                    if(GUILayout.Button("К выбору дистанции",button)){race=new Race(race.Map);Place();}
                }else{
                    if(!paused){
                        GUILayout.BeginHorizontal();
                        if(GUILayout.Button("Готовые · 12",button,GUILayout.Height(35))){catalogForest=race.Map.Forest;catalog=true;}
                        if(GUILayout.Button(race.Map.Forest?"Классика · лес   ›":"Спринт · город   ›",button,GUILayout.Height(35)))Load(!race.Map.Forest);
                        GUILayout.EndHorizontal();
                        var map=race.Map;
                        if(map.Custom){
                            if(GUILayout.Button("Вернуться к исходной карте",button))Load(Course.Decode(map.BaseCode));
                        }else{
                        if(GUILayout.Button("Схема · "+map.Layout+"   ›",button))
                            Load(new Course(map.Forest,map.Count,map.Seed,map.Separate,(map.Style+1)%4));
                        GUILayout.BeginHorizontal();
                        if(GUILayout.Button(map.Count+" КП   ›",button))Load(new Course(map.Forest,map.Count==12?6:map.Count+2,Math.Max(1,map.Seed),map.Separate,map.Style));
                        if(GUILayout.Button("Новая дистанция",button))Load(new Course(map.Forest,map.Count,1+(map.Seed+UnityEngine.Random.Range(0,9998))%9999,map.Separate,map.Style));
                        GUILayout.EndHorizontal();
                        if(GUILayout.Button(map.Separate?"Старт и финиш в разных местах   ›":"Старт и финиш в одном месте   ›",button))
                            Load(new Course(map.Forest,map.Count,map.Seed,!map.Separate,map.Style));
                        GUILayout.BeginHorizontal();
                        entry=GUILayout.TextField(entry,10,GUILayout.Width(125),GUILayout.Height(26));
                        if(GUILayout.Button("Открыть по коду",button)){
                            var selected=Course.Decode(entry);
                            if(selected==null)warning="Пример кода   F12-3421";else Load(selected);
                        }
                        GUILayout.EndHorizontal();
                        }
                        if(GUILayout.Button("Своя дистанция   ·   Редактор",button)){page=0;StartPlan();}
                        GUILayout.Label(warning!=""?warning:(race.Map.Custom?"Своя · "+race.Map.Count+" КП":race.Map.Code)+"   ·   "+(race.Map.Length/1000).ToString("0.00")+" км по прямой",text);
                        if(GUILayout.Button("Бегун · "+names[runner]+"   ›",button,GUILayout.Height(32))){
                            runner=(runner+1)%names.Length;Dress();
                        }
                        if(GUILayout.Button("Погода · "+skies[weather]+"   ›",button))weather=(weather+1)%skies.Length;
                        GUILayout.BeginHorizontal();
                        if(GUILayout.Button("Мои забеги",button))OpenHistory();
                        if(GUILayout.Button(gps?"С GPS":"Карта и компас",button))gps=!gps;
                        GUILayout.EndHorizontal();
                        if(GUILayout.Button(third?"От третьего лица":"От первого лица",button))third=!third;
                    }
                    GUILayout.Label("WASD / стрелки — бег   ·   Shift — быстрее\nМышь — обзор   ·   R — автобег\nZ / X — вращать карту   ·   C — север\nM — увеличить   ·   V — камера\nПробел — прыжок   ·   E — отметка до 4 м\nP — пауза",text);
                    if(GUILayout.Button(paused?"Продолжить":"На старт",button,GUILayout.Height(39))){
                        if(!paused){race.Paper=0;autoRun=false;expanded=false;pitch=0;noticeUntil=0;}
                        paused=false;running=true;Lock(true);Place();
                    }
                    if(paused&&GUILayout.Button("Прервать забег",button)){paused=running=false;race=new Race(race.Map);Place();}
                }
                GUILayout.EndArea();GUI.matrix=Matrix4x4.identity;
                if(editing||!catalog&&!history&&!paused&&Screen.width>420*scale+Screen.height*.6f)DrawChart();
                return;
            }
            string clue=race.Map.Descriptions[race.Next];
            GUI.Box(new Rect(15,15,275,clue==null?104:127),"");
            if(clue!=null)GUI.Label(new Rect(26,107,260,27),clue,text);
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

