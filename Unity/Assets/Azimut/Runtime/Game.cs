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
        AudioSource station;
        void MakeTone(){
            station=gameObject.AddComponent<AudioSource>();station.playOnAwake=false;
            if(!Camera.main.GetComponent<AudioListener>())Camera.main.gameObject.AddComponent<AudioListener>();
            int pos=0;
            station.clip=AudioClip.Create("Punch",6000,1,44100,false,samples=>{
                for(int i=0;i<samples.Length;i++,pos++)samples[i]=.125f*Mathf.Sin(pos*.322f)*Mathf.Clamp01(pos/80f)*Mathf.Clamp01((6000-pos)/550f);
            });
        }
        void Start(){
            Course.Resolve=RestoreMap;MakeTone();
            Application.targetFrameRate=60;
            eye=Camera.main;
            eye.nearClipPlane=.07f;eye.farClipPlane=235;eye.fieldOfView=73;
            eye.backgroundColor=new Color(.73f,.81f,.84f);
            eye.clearFlags=CameraClearFlags.SolidColor;
            RenderSettings.fog=true;
            RenderSettings.fogMode=FogMode.Linear;
            RenderSettings.fogStartDistance=35;RenderSettings.fogEndDistance=225;
            RenderSettings.fogColor=eye.backgroundColor;
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientLight=new Color(.54f,.59f,.65f);
            var sun=GameObject.Find("Sun").GetComponent<Light>();sun.shadowStrength=.74f;sun.intensity=.97f;sun.color=new Color(1,.944f,.825f);
            ReadOutfits();InitSky();SetupView();Load(new Course(true,8,173,true,1));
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
        readonly string[] names={"Алина","Марк","Вера","Илья"};
        bool gatePreview;
        internal void CheckBroadleaf(int mode){
            season=mode;
            var tree=land.ExampleTree;
            if(mode==0){
                var stem=new Point(tree.position.x,tree.position.z);
                if(!race.Map.AtStem(stem,0))Debug.LogError("Missing tree collider");
                var probe=new Race(race.Map);
                probe.Heading=probe.Position.Bearing(stem);
                double closest=probe.Position.Distance(stem);
                for(int i=0;i<600;i++){
                    probe.Step(1.0/60,1,0,true);
                    closest=Math.Min(closest,probe.Position.Distance(stem));
                    if(race.Map.AtStem(probe.Position,.2899)){Debug.LogError("Tree penetration");break;}
                }
                Debug.Log("Tree clearance in metres "+closest);
            }
            var target=tree.TransformPoint(new Vector3(0,2,.4f));
            var towardStart=land.World(race.Position)-tree.position;
            var pos=tree.position+towardStart.normalized*tree.localScale.y*3.9f;
            var ground=land.World(new Point(pos.x,pos.z));
            land.Meadow(ground,seconds);
            eye.transform.position=ground+Vector3.up*1.68f;
            eye.transform.LookAt(target);
        }
        internal void CheckFir(){
            season=0;
            var tree=land.ExampleFir;
            var dir=(land.World(race.Position)-tree.position).normalized;
            var pos=tree.position+dir*tree.localScale.y*7.5f;
            var ground=land.World(new Point(pos.x,pos.z));
            land.Meadow(ground,seconds);
            eye.transform.position=ground+Vector3.up*1.65f;
            eye.transform.LookAt(tree.TransformPoint(Vector3.up*7.2f));
        }
        internal void CheckCanopy(){
            eye.transform.position=land.World(race.Position)+Vector3.up*1.65f;
            eye.transform.rotation=Quaternion.Euler(-19,(float)race.Heading+29,0);
        }
        internal void CheckFern(){
            Load(new Course(true,8,173,true,1));
            var pos=land.FernLocation;
            athlete.gameObject.SetActive(false);
            eye.transform.position=pos+new Vector3(.35f,.83f,-1.47f);
            eye.transform.LookAt(pos+Vector3.up*.32f);
        }
        internal void CheckBoulder(){
            var b=race.Map.Obstacles[0];
            var point=land.World(new Point(b.X,b.Z));
            var pos=land.World(new Point(b.X-4,b.Z-3));
            land.Meadow(pos,seconds);
            eye.transform.position=pos+Vector3.up*1.7f;
            eye.transform.LookAt(point+Vector3.up*(float)b.H*.38f);
        }
        internal void CheckRelief(bool chart){
            if(chart){gatePreview=false;Load(Course.Decode("H08-0173DA"));CheckMenu();return;}
            gatePreview=true;running=false;athlete.gameObject.SetActive(false);
            var map=race.Map;
            double best=0;
            Point site=default(Point),target=default(Point);
            for(int j=60;j<map.Size-60;j+=8)for(int i=60;i<map.Size-60;i+=8){
                var p=new Point(i,j);
                if(map.Cover(p)!=0||map.Blocked(p,2))continue;
                for(int k=0;k<8;k++){
                    double a=k*Math.PI/4;
                    var q=new Point(i+52*Math.Cos(a),j+52*Math.Sin(a));
                    double drop=map.Elevation(p)-map.Elevation(q);
                    if(drop<=best||map.Cover(q)>1||map.CrossesStem(p,q))continue;
                    best=drop;site=p;target=q;
                }
            }
            if(best<5)Debug.LogError("No hillside found");
            Debug.Log("Hillside drop "+best+" m at "+site.X+","+site.Z);
            var pos=land.World(site);land.Meadow(pos,seconds);
            eye.transform.position=pos+Vector3.up*1.68f;
            eye.transform.LookAt(land.World(target)+Vector3.up*5);
        }
        internal void CheckTrack(){
            gatePreview=true;running=false;season=lightMode=weather=0;
            Load(new Course(true,8,173,true,1));
            var map=race.Map;
            // Look down the first main road toward the diagonal footpath.
            double x=40;
            for(;x<500;x++){
                double z=map.Across(175,x);
                if(90+.85*x+42*Math.Sin(x/78+map.Style)>=z)break;
            }
            x-=10;
            double y=map.Across(175,x);
            var origin=land.World(new Point(x,y));land.Meadow(origin,seconds);
            double end=map.Across(175,x+10);
            eye.transform.position=origin+Vector3.up*1.68f;
            eye.transform.LookAt(land.World(new Point(x+10,end)));
        }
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
            var line=new RaceLine(race.Map);
            foreach(var leg in line.Legs){
                if(leg==null){Debug.LogError("No route for results check");return;}
                foreach(var target in leg){
                    for(int step=0;step<6000;step++){
                        double remaining=race.Position.Distance(target);
                        if(remaining<.002)break;
                        race.Heading=race.Position.Bearing(target);
                        race.Step(System.Math.Min(.1,remaining/9),1,0,false);
                    }
                }
                if(race.InRange)race.Punch();
            }
            if(!race.Finished){Debug.LogError("Finish test failed");return;}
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
            "Утренний квартал","Часовая башня","Сквозной проход","Парковые аллеи","Бульварное кольцо","Городские петли"};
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
                string code=Course.Presets[i];if(!catalogForest)code=i==7?"U08-0173DA":"U"+code.Substring(1);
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
        void Load(bool forest){Load(new Course(forest,8,0,race!=null&&race.Map.Separate,race==null?1:race.Map.Style,!forest));}
        void Load(Course map){
            Disconnect();previous=null;splitPage=0;
            ClearField();
            warning="";entry=map.BaseCode;pitch=0;expanded=false;
            if(land!=null)land.Dispose();
            race=new Race(map);
            land=new Landscape(race.Map,Lit);
            Dress();
        }
        void Dress(){
            if(athlete)Destroy(athlete.gameObject);
            athlete=new GameObject("Runner").transform;
            int cut=look[runner,1],pattern=look[runner,2];
            Color kit=cloth[look[runner,5]],accent=cloth[look[runner,6]];
            Color hair=tonesHair[look[runner,4]],skin=tonesSkin[look[runner,3]];
            float width=look[runner,0]==0?.41f:.47f;
            Shirt(width,kit,accent,pattern);
            var tights=new Color(.067f,.11f,.17f);
            Body(PrimitiveType.Cylinder,new Vector3(0,1.586f,0),new Vector3(.135f,.068f,.135f),skin);
            Body(PrimitiveType.Sphere,new Vector3(0,.94f,0),new Vector3(.375f,.224f,.268f),tights);
            Body(PrimitiveType.Sphere,new Vector3(0,1.69f,.009f),new Vector3(.217f,.271f,.218f),skin);
            Hairstyle(cut,hair,kit,accent);
            for(int i=0;i<2;i++){
                float sign=i==0?-1:1;
                legs[i]=Limb(new Vector3(sign*.105f,.94f,0),.44f,.185f,tights);
                arms[i]=Limb(new Vector3(sign*(width*.5f+.009f),1.49f,0),.31f,.117f,skin);
                var knee=new Vector3(sign*.105f,.50f,0);
                knees[i]=Limb(knee,.426f,.121f,tights);
                knees[i].SetParent(legs[i],true);
                var elbow=new Vector3(sign*(width*.5f+.009f),1.18f,0);
                elbows[i]=Limb(elbow,.282f,.102f,skin);
                elbows[i].SetParent(arms[i],true);
                Body(PrimitiveType.Sphere,elbow-Vector3.up*.326f,new Vector3(.092f,.148f,.108f),skin).SetParent(elbows[i],true);
                var ankle=knee-Vector3.up*.414f;
                Color shoe=cloth[look[runner,7]];
                Body(PrimitiveType.Sphere,ankle+Vector3.forward*.052f,new Vector3(.121f,.101f,.274f),shoe).SetParent(knees[i],true);
                Body(PrimitiveType.Sphere,ankle+new Vector3(0,-.041f,.058f),new Vector3(.131f,.052f,.284f),Color.white).SetParent(knees[i],true);
                Body(PrimitiveType.Sphere,ankle+new Vector3(0,-.059f,.058f),new Vector3(.128f,.03f,.28f),tights).SetParent(knees[i],true);
                Body(PrimitiveType.Sphere,ankle+new Vector3(0,.012f,-.024f),new Vector3(.12f,.122f,.138f),shoe).SetParent(knees[i],true);
                for(int l=0;l<4;l++)Body(PrimitiveType.Cube,ankle+new Vector3(0,.049f,.035f+l*.015f),new Vector3(.065f,.007f,.007f),Color.white).SetParent(knees[i],true);
                var sock=Garment("Gaiter",knee,cloth[4],new Vector3(.045f,-.399f,.05f),new Vector3(.052f,-.287f,.056f),new Vector3(.068f,-.16f,.076f),new Vector3(.066f,-.115f,.071f));
                sock.SetParent(knees[i],true);
                for(int j=0;j<2;j++)Body(PrimitiveType.Cylinder,knee-Vector3.up*(.12f+.031f*j),new Vector3(.14f,j==0?.011f:.004f,.154f),j==0?kit:accent).SetParent(knees[i],true);
                if(i==0){
                    var wrist=elbow-Vector3.up*.25f;
                    Body(PrimitiveType.Cylinder,wrist,new Vector3(.093f,.019f,.098f),tights).SetParent(elbows[i],true);
                    Body(PrimitiveType.Cube,wrist-Vector3.right*.045f,new Vector3(.022f,.051f,.048f),accent).SetParent(elbows[i],true);
                }
                Body(PrimitiveType.Sphere,knee,new Vector3(.13f,.138f,.14f),tights).SetParent(knees[i],true);
                Body(PrimitiveType.Sphere,elbow,new Vector3(.097f,.1f,.103f),skin).SetParent(elbows[i],true);
                Body(PrimitiveType.Sphere,new Vector3(sign*.104f,1.69f,0),new Vector3(.048f,.07f,.04f),skin);

                var sleeve=Body(PrimitiveType.Capsule,new Vector3(sign*(width*.5f+.009f),1.39f,0),new Vector3(.152f,.136f,.15f),pattern==2?accent:kit);
                sleeve.SetParent(arms[i],true);
                Body(PrimitiveType.Cylinder,elbow+Vector3.up*.106f,new Vector3(.146f,.014f,.15f),pattern==2?kit:accent).SetParent(arms[i],true);
            }
            upper=new GameObject("Spine").transform;
            upper.SetParent(athlete,false);upper.localPosition=Vector3.up*.96f;
            for(int n=athlete.childCount-1;n>=0;n--){
                var part=athlete.GetChild(n);
                if(part!=upper&&(part.localPosition.y>1.03f||part.name=="Jersey"))part.SetParent(upper,true);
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
        void Pose(float phase,float stride){
            athlete.position+=Vector3.up*(stride*(.032f*Mathf.Cos(2*phase)-.012f));
            float swing=Mathf.Sin(phase)*stride;
            upper.localRotation=Quaternion.Euler(2+10*stride,8*swing,2.2f*swing);
            if(tail)tail.localRotation=Quaternion.Euler(stride*(24+13*Mathf.Sin(2*phase)),0,swing*17);
            float lift=(float)race.Lift;
            for(int i=0;i<2;i++){
                float sign=i==0?-1:1;
                float kick=Mathf.Max(0,Mathf.Cos(phase-.65f))*stride;
                legs[i].localRotation=Quaternion.Euler(32*swing-13*stride+lift*(i==0?-49:18),0,-sign*2*stride);
                knees[i].localRotation=Quaternion.Euler(5+11*stride+71*kick+lift*35,0,0);
                arms[i].localRotation=Quaternion.Euler(6+22*stride-35*swing,sign*10,sign*6);
                elbows[i].localRotation=Quaternion.Euler(-19-69*stride+9*swing,sign*11,0);
                phase+=Mathf.PI;swing=-swing;
            }
        }
        internal void CheckStride(){
            gatePreview=true;running=false;wardrobe=false;runner=0;
            Dress();
            var pos=athlete.position;
            Pose(.89f,1);
            eye.transform.position=pos+athlete.rotation*new Vector3(-2.04f,1.1f,-1.34f);
            eye.transform.LookAt(pos+Vector3.up*.94f);
        }
        void Place(){
            var p=land.World(race.Position)+Vector3.up*(float)race.Lift;
            land.Meadow(p,seconds);
            var rot=Quaternion.Euler(0,(float)race.Heading,0);
            athlete.gameObject.SetActive(third||!running);
            athlete.SetPositionAndRotation(p,rot);
            float phase=(float)race.Distance*1.74f;
            float stride=running?runBlend:0;
            Pose(phase,stride);
            if(wardrobe){
                var view=rot*Quaternion.Euler(0,24,0);
                eye.transform.SetPositionAndRotation(p+Vector3.up*1.14f-view*Vector3.forward*1.76f- view*Vector3.right*.68f,view*Quaternion.Euler(6,0,0));return;
            }
            bool chase=third||!running;
            float back=0;
            if(chase)for(float t=.25f;t<=4;t+=.25f){
                var pos=p-rot*Vector3.forward*t;
                if(race.Map.Blocked(new Point(pos.x,pos.z),.2)||race.Map.AtStem(new Point(pos.x,pos.z),.16))break;
                back=t;
            }
            eye.transform.SetPositionAndRotation(p+Vector3.up*(1.68f+.29f*back)-rot*Vector3.forward*back,
                Quaternion.Euler(pitch+back*3,(float)race.Heading,0));
        }
        static int Held(KeyCode a,KeyCode b){return Input.GetKey(a)||Input.GetKey(b)?1:0;}
        void Lock(bool active){
            ResetPad();active=active&&!panel;
            Cursor.lockState=active?CursorLockMode.Locked:CursorLockMode.None;
            Cursor.visible=!active;
        }
        int splitPage;
        void OnApplicationFocus(bool focus){if(!focus&&running){paused=true;Lock(false);}}
        int windowWidth=1280,windowHeight=720;
        internal void ToggleDisplay(){
            if(Screen.fullScreen){
                Screen.SetResolution(windowWidth,windowHeight,FullScreenMode.Windowed);
            }else{
                windowWidth=Screen.width;windowHeight=Screen.height;
                var desktop=Screen.currentResolution;
                Screen.SetResolution(desktop.width,desktop.height,FullScreenMode.FullScreenWindow);
            }
        }
        void Update(){
            if(!Application.isEditor&&Input.GetKeyDown(KeyCode.F11))ToggleDisplay();
            PollPair();Conditions();
            if(playback&&playing){
                cursorTime=Math.Min(EndTime,cursorTime+Time.unscaledDeltaTime*8);
                if(cursorTime>=EndTime)playing=false;
            }
            if(!running)return;
            if(Input.GetKeyDown(KeyCode.P)||Input.GetKeyDown(KeyCode.Escape)){
                paused=!paused;Lock(!paused);
            }
            if(paused)return;
            float dt=Mathf.Min(Time.unscaledDeltaTime,1f);
            if(countdown>0){countdown=Mathf.Max(0,countdown-dt);return;}
            if(Input.GetKeyDown(KeyCode.F2)){panel=!panel;Lock(true);}
            if(Input.GetKeyDown(KeyCode.V))third=!third;
            if(Input.GetKeyDown(KeyCode.H))ChangeMap();
            if(Input.GetKeyDown(KeyCode.M))expanded=!expanded;
            if(Input.GetKeyDown(KeyCode.R))autoRun=!autoRun;
            if(Input.GetKeyDown(KeyCode.C))race.Paper=0;
            race.Paper=Race.Wrap(race.Paper+dt*117*(padMap+(Input.GetKey(KeyCode.X)?1:0)-(Input.GetKey(KeyCode.Z)?1:0)));
            race.Heading=Race.Wrap(race.Heading+(panel?0:Input.GetAxisRaw("Mouse X")*2.6f)+
                dt*110*(padTurn+(Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.LeftArrow)?1:0)));
            pitch=Mathf.Clamp(pitch-(panel?0:Input.GetAxisRaw("Mouse Y")*2.3f),-58,58);
            int reverse=padForward<0?1:Held(KeyCode.S,KeyCode.DownArrow);
            if(reverse!=0)autoRun=false;
            if(Input.GetKeyDown(KeyCode.Space))race.Jump();
            double previous=race.Distance;
            race.Step(dt,(autoRun||padForward>0?1:Held(KeyCode.W,KeyCode.UpArrow))-reverse,
                padSide+(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),Held(KeyCode.LeftShift,KeyCode.RightShift)!=0);
            MoveField();
            speed=dt>0?(float)(race.Distance-previous)/dt:0;
            runBlend=Mathf.MoveTowards(runBlend,race.Distance>previous?1:0,dt*9);
            bool mark=padPunch||Input.GetKeyDown(KeyCode.E);ResetPad();
            if(mark){
                int code=race.Next+30;
                PunchResult result=race.Punch();
                if(result==PunchResult.Recorded||result==PunchResult.Finish)station.Play();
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
            var center=expanded?new Vector2(Screen.width/2f,Screen.height*.48f):new Vector2(Screen.width-span/2-18,mapMode==0?span/2+14:Screen.height-span/2-18);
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
                TrackLine(center,s);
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
                var names=new[]{"Луг","Лес","Подлесок","Чаща","Осыпь"};
                var shades=new Color32[]{new Color32(255,215,94,255),new Color32(250,248,241,255),new Color32(171,219,147,255),new Color32(74,169,96,255),new Color32(250,248,241,255)};
                var oldColor=GUI.color;
                for(int k=0;k<5;k++){
                    float x=left+8+span*k/5;
                    GUI.color=shades[k];GUI.DrawTexture(new Rect(x,top+11,15,15),Texture2D.whiteTexture);
                    if(k==4){
                        GUI.color=Color.black;
                        for(int dot=0;dot<5;dot++)GUI.DrawTexture(new Rect(x+2+(dot%2)*7+(dot==4?3:0),top+13+(dot/2)*4,3,2),Texture2D.whiteTexture);
                    }
                    GUI.color=oldColor;GUI.Label(new Rect(x+19,top+6,span/5-20,28),names[k],text);
                }
            }
            if(gps&&running)Arrow(Paper(race.Position,center,s),race.Heading+race.Paper,new Color(1,.27f,0),12);
        }
        string result="";
        void Record(){
            string key="best."+race.Map.Code+"."+weather+"."+gps+(season==0&&lightMode==0?"":"."+season+"."+lightMode);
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
                var menuTint=GUI.color;GUI.color=new Color(.025f,.075f,.09f,.76f);
                GUI.DrawTexture(new Rect(22,12,400,554),Texture2D.whiteTexture);GUI.color=menuTint;
                GUILayout.BeginArea(new Rect(42,22,360,534));
                GUILayout.BeginHorizontal();
                GUILayout.Label("АЗИМУТ",title);
                if(!Application.isEditor&&GUILayout.Button(Screen.fullScreen?"В окно · F11":"На весь экран · F11",button,GUILayout.Width(182),GUILayout.Height(32)))ToggleDisplay();
                GUILayout.EndHorizontal();
                if(pairPanel)PairPanel();
                else if(library)LibraryPanel();
                else if(importing)ImportPanel();
                else if(wardrobe)WardrobePanel();
                else if(options)OptionsPanel();
                else if(editing)PlanPanel();
                else if(catalog)Catalog();
                else if(history)HistoryPanel();
                else if(playback)PlaybackPanel();
                else if(showRanking)Ranking();
                else if(race.Finished){
                    GUILayout.Label("Финиш   "+Clock(race.Time)+"   "+(int)race.Distance+" м",text);
                    GUILayout.Label((race.Map.Custom?"Своя · "+race.Map.Count+" КП":race.Map.Code)+"   ·   "+(int)race.Map.Length+" м по прямой",text);
                    GUILayout.Label(result+(peerNotice==""?"":" · "+peerNotice),text);
                    GUILayout.Label("Бирюзовая линия — ваш путь",text);
                    int pageCount=(race.Splits.Count+10)/11;
                    if(splitPage>=pageCount)splitPage=0;
                    if(pageCount>1&&GUILayout.Button("Перегоны   "+(splitPage+1)+" / "+pageCount+"   ›",button))splitPage=(splitPage+1)%pageCount;
                    int first=splitPage*11;
                    double last=first==0?0:race.Splits[first-1],metres=first==0?0:race.SplitMetres[first-1];
                    for(int i=first;i<Math.Min(first+11,race.Splits.Count);i++){
                        GUILayout.Label((i==race.Map.Count?"Финиш":"КП "+(31+i))+"    "+Clock(race.Splits[i]-last)+"     "+(int)(race.SplitMetres[i]-metres)+" м",text,GUILayout.Height(23));
                        metres=race.SplitMetres[i];
                        last=race.Splits[i];
                    }
                    GUILayout.BeginHorizontal();
                    if(race.TrackTimes.Count>0&&GUILayout.Button("Повтор",button)){playback=true;SelectLeg(-1);}
                    if(field.Length>0&&GUILayout.Button("Протокол",button))showRanking=true;
                    GUILayout.EndHorizontal();
                    if(GUILayout.Button("К выбору дистанции",button)){Disconnect();ClearField();race=new Race(race.Map);Place();}
                }else{
                    if(!paused){
                        GUILayout.BeginHorizontal();
                        if(GUILayout.Button("Готовые",button,GUILayout.Height(35))){catalogForest=race.Map.Forest;catalog=true;}
                        if(GUILayout.Button("Мои трассы",button,GUILayout.Height(35)))OpenLibrary();
                        if(GUILayout.Button(race.Map.Forest?"Классика · лес   ›":"Спринт · город   ›",button,GUILayout.Height(35)))Load(!race.Map.Forest);
                        GUILayout.EndHorizontal();
                        var map=race.Map;
                        if(map.Custom){
                            if(GUILayout.Button(map.Imported?"К встроенной карте":"Вернуться к исходной карте",button))Load(map.Imported?new Course(map.Forest):Course.Decode(map.BaseCode));
                        }else{
                        GUILayout.BeginHorizontal();
                        if(GUILayout.Button(map.Forest?(map.Rugged?"Рельеф · сложный":"Рельеф · плавный"):(map.Terraces?"Город · террасы":"Город · равнина"),button))
                            Load(new Course(map.Forest,map.Count,map.Seed,map.Separate,map.Style,!(map.Rugged||map.Terraces)));
                        if(GUILayout.Button("Схема · "+map.Layout+"   ›",button))
                            Load(new Course(map.Forest,map.Count,map.Seed,map.Separate,(map.Style+1)%4,map.Rugged||map.Terraces));GUILayout.EndHorizontal();
                        GUILayout.BeginHorizontal();
                        if(GUILayout.Button(map.Count+" КП   ›",button))Load(new Course(map.Forest,map.Count==12?6:map.Count+2,Math.Max(1,map.Seed),map.Separate,map.Style,map.Rugged||map.Terraces));
                        if(GUILayout.Button("Новая дистанция",button))Load(new Course(map.Forest,map.Count,1+(map.Seed+UnityEngine.Random.Range(0,9998))%9999,map.Separate,map.Style,map.Rugged||map.Terraces));
                        GUILayout.EndHorizontal();
                        if(GUILayout.Button(map.Separate?"Старт и финиш в разных местах   ›":"Старт и финиш в одном месте   ›",button))
                            Load(new Course(map.Forest,map.Count,map.Seed,!map.Separate,map.Style,map.Rugged||map.Terraces));
                        GUILayout.BeginHorizontal();
                        entry=GUILayout.TextField(entry,10,GUILayout.Width(125),GUILayout.Height(26));
                        if(GUILayout.Button("Открыть по коду",button)){
                            var selected=Course.Decode(entry);
                            if(selected==null)warning="Пример кода   F12-3421";else Load(selected);
                        }
                        GUILayout.EndHorizontal();
                        }
                        GUILayout.BeginHorizontal();
                        if(GUILayout.Button("Редактор · 1–30 КП",button)){page=0;StartPlan();}
                        if(GUILayout.Button("Импорт карты",button)){importMessage="";importing=true;}
                        GUILayout.EndHorizontal();
                        GUILayout.Label(warning!=""?warning:(race.Map.Custom?"Своя · "+race.Map.Count+" КП":race.Map.Code)+"   ·   "+(race.Map.Length/1000).ToString("0.00")+" км по прямой",text);
                        if(GUILayout.Button("Бегун · "+names[runner]+"   ›",button,GUILayout.Height(32))){
                            wardrobe=true;Place();
                        }
                        if(GUILayout.Button("Условия и старт · "+seasons[season]+" · "+lighting[lightMode]+" ›",button))options=true;
                        GUILayout.BeginHorizontal();
                        if(GUILayout.Button("Мои забеги",button))OpenHistory();
                        if(GUILayout.Button(gps?"С GPS":"Карта и компас",button))gps=!gps;
                        GUILayout.EndHorizontal();
                        GUILayout.BeginHorizontal();
                        if(GUILayout.Button(third?"От третьего лица":"От первого лица",button))third=!third;
                        if(!map.Custom&&!map.Imported&&GUILayout.Button(pairEnabled?"Сеть · вкл":"Сеть · 2 ПК",button))pairPanel=true;
                        GUILayout.EndHorizontal();
                    }
                    GUILayout.Label("WASD / стрелки — бег   ·   Shift — быстрее\nМышь — обзор   ·   R — автобег\nZ / X — вращать карту   ·   C — север\nM — увеличить   ·   V — камера\nПробел — прыжок   ·   E — отметка до 4 м\nP — пауза   ·   F2 — кнопки",text);
                    if(GUILayout.Button(paused?"Продолжить":"На старт",button,GUILayout.Height(39))){
                        if(!paused){splitPage=0;StartField();JoinPair();race.Paper=0;autoRun=false;expanded=false;pitch=0;noticeUntil=0;}
                        paused=false;running=true;Lock(true);Place();
                    }
                    if(paused&&GUILayout.Button("Прервать забег",button)){Disconnect();ClearField();paused=running=false;race=new Race(race.Map);Place();}
                }
                GUILayout.EndArea();GUI.matrix=Matrix4x4.identity;
                if(editing||!pairPanel&&!library&&!importing&&!wardrobe&&!options&&!catalog&&!history&&!paused&&Screen.width>420*scale+Screen.height*.6f)DrawChart();
                return;
            }
            if(countdown>0)GUI.Box(new Rect(Screen.width/2-85,Screen.height/2-24,170,48),"Старт через "+Mathf.CeilToInt(countdown));
            if(peerNotice!="")GUI.Box(new Rect(15,148,275,32),peerNotice);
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
            if(mapMode!=2||expanded)DrawChart();
            if(panel&&countdown<=0)Pad();
            if(race.InRange||noticeUntil>Time.time)
                GUI.Box(new Rect(middle-145,120,290,38),race.InRange?"E (У) — отметиться":notice);
        }
    }
}
