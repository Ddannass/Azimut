using UnityEngine;
using System;
namespace Azimut {
    public sealed partial class Game {
        bool mass,showRanking;
        int fieldSize,level=1;
        float countdown;
        readonly int[] sizes={0,3,6,10};
        readonly string[] levels={"Новички","Любители","Элита"};
        readonly string[] fieldNames={"Даша","Роман","Алина","Олег","Юля","Павел","Мила","Игорь","Саша","Яна"};
        sealed class Opponent {
            public Rival run;
            public Transform body,spine;
            public readonly Transform[] joints=new Transform[8];
        }
        Opponent[] field=new Opponent[0];
        void ClearField(){
            foreach(var bot in field)if(bot.body)Destroy(bot.body.gameObject);
            field=new Opponent[0];countdown=0;showRanking=false;
        }
        void StartField(){
            ClearField();
            countdown=mass?3:0;
            if(fieldSize==0||race.Map.Imported)return;
            var line=new RaceLine(race.Map);
            field=new Opponent[sizes[fieldSize]];
            for(int i=0;i<field.Length;i++){
                var bot=new Opponent();
                bot.run=new Rival(line,i,level,mass);
                bot.body=Instantiate(athlete);
                bot.spine=bot.body.Find("Spine");
                var shirt=bot.spine.Find("Jersey");
                shirt.GetComponent<Renderer>().sharedMaterial=land.RacePrint(shirt.GetComponent<MeshFilter>().sharedMesh,cloth[(i+1)%8],cloth[(i+3)%8],1+i%2,11+i,i+1);
                var hairMat=land.Paint(tonesHair[i%4]);
                shirt.localScale*=1f+.027f*(i%3);
                foreach(var visual in bot.body.GetComponentsInChildren<Renderer>(true)){
                    if(visual.sharedMaterial==land.Paint(tonesHair[look[runner,4]]))visual.sharedMaterial=hairMat;
                }
                for(int j=0;j<2;j++){
                    bot.joints[j]=bot.body.GetChild(legs[j].GetSiblingIndex());
                    bot.joints[2+j]=bot.spine.GetChild(arms[j].GetSiblingIndex());
                    bot.joints[4+j]=bot.joints[j].GetChild(knees[j].GetSiblingIndex());
                    bot.joints[6+j]=bot.joints[2+j].GetChild(elbows[j].GetSiblingIndex());
                }
                field[i]=bot;
            }
            MoveField();
        }
        void MoveField(){
            for(int i=0;i<field.Length;i++){
                var b=field[i];var r=b.run;
                r.Advance(race.Time);
                bool active=!r.Failed&&race.Time>=r.Delay&&r.Finish==0;
                b.body.gameObject.SetActive(active);
                if(!active)continue;
                double heading=r.Elapsed==0?race.Heading:r.Heading;
                var rotation=Quaternion.Euler(0,(float)heading,0);
                var p=r.Position;
                float lane=((i%2==0?1:-1)*(.46f+i*.21f));
                var offset=rotation*Vector3.right*lane;
                var side=new Point(p.X+offset.x,p.Z+offset.z);
                if(!race.Map.Blocked(side,.45)&&!race.Map.CrossesStem(p,side))p=side;
                b.body.SetPositionAndRotation(land.World(p),rotation);
                b.spine.localRotation=Quaternion.Euler(r.Elapsed>0?10:2,8*Mathf.Sin((float)r.Distance*1.98f+i),0);
                for(int j=0;j<2;j++){
                    float a=(float)r.Distance*1.98f+i+j*Mathf.PI;
                    float swing=Mathf.Sin(a);
                    b.joints[j].localRotation=Quaternion.Euler(swing*34-12,0,0);
                    b.joints[2+j].localRotation=Quaternion.Euler(33-swing*38,0,0);
                    b.joints[4+j].localRotation=Quaternion.Euler(15+66*Mathf.Max(0,Mathf.Cos(a-.63f)),0,0);
                    b.joints[6+j].localRotation=Quaternion.Euler(-80,0,0);
                }
            }
        }
        void FieldControls(){
            GUILayout.Space(8);
            if(race.Map.Imported){GUILayout.Label("Своя карта · одиночный забег",text);return;}
            if(!pairEnabled&&GUILayout.Button(mass?"Массовый старт":"Раздельный старт",button,GUILayout.Height(32)))mass=!mass;
            GUILayout.BeginHorizontal();
            if(GUILayout.Button(fieldSize==0?"Без ИИ":"Соперников · "+sizes[fieldSize],button,GUILayout.Height(32)))fieldSize=(fieldSize+1)%4;
            if(GUILayout.Button(levels[level],button,GUILayout.Height(32)))level=(level+1)%3;
            GUILayout.EndHorizontal();
        }
        void Ranking(){
            GUILayout.Label("На момент вашего финиша",text);
            var order=new int[field.Length+1];
            for(int i=0;i<order.Length;i++)order[i]=i;
            Func<int,double> time=i=>i==field.Length?race.Time:field[i].run.Finish>0?field[i].run.Finish:double.MaxValue;
            Array.Sort(order,(x,y)=>time(x).CompareTo(time(y)));
            int rank=1;
            foreach(int i in order){
                if(i==field.Length){GUILayout.Label(rank+++".   Вы      "+Clock(race.Time),text);continue;}
                var r=field[i].run;
                string status=r.Failed?"Нет пути":r.Finish>0?Clock(r.Finish):race.Time<r.Delay?"Ожидает":"КП "+r.Leg+" / "+race.Map.Count;
                GUILayout.Label((r.Finish>0?rank+++".   ":"·   ")+fieldNames[i]+"     "+status,text);
            }
            if(GUILayout.Button("Мои перегоны",button))showRanking=false;
        }
        internal void CheckProtocol(){
            editing=false;beforeImport=null;CheckResult();
            fieldSize=2;level=2;mass=true;StartField();countdown=0;
            showRanking=true;
        }
        internal void CheckField(){
            wardrobe=options=false;season=0;lightMode=0;mapMode=1;weather=0;
            Load(Course.Decode("F08-0173DA"));mass=true;fieldSize=3;level=1;
            running=true;third=true;autoRun=false;StartField();countdown=0;Place();
        }
    }
}
