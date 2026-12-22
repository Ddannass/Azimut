using UnityEngine;
using System.Collections.Generic;

namespace Azimut {
    public sealed partial class Landscape {
        public Vector3 LogBase,LogDirection;
        public int LogCount;
        // Two shared meshes per form, for bark and exposed end grain.
        sealed class TimberForm {
            readonly List<Vector3> v=new List<Vector3>();
            readonly List<Vector2> uv=new List<Vector2>();
            readonly List<int> faces=new List<int>();
            readonly List<Vector3> cut=new List<Vector3>();
            readonly List<Vector2> grain=new List<Vector2>();
            readonly List<int> ends=new List<int>();
            public Mesh Bark,Wood;
            public void Limb(Vector3 a,Vector3 b,float ra,float rb,int sides,float split){
                var axis=(b-a).normalized;
                var right=Vector3.Cross(axis,Vector3.forward).normalized;
                var up=Vector3.Cross(axis,right);
                int start=v.Count;
                for(int i=0;i<=sides;i++){
                    float t=(float)i/sides,angle=t*Mathf.PI*2;
                    var dir=right*Mathf.Cos(angle)+up*Mathf.Sin(angle);
                    float wobble=1+.07f*Mathf.Sin(angle*5)+.035f*Mathf.Cos(angle*3);
                    float chip=split*Mathf.Pow(Mathf.Abs(Mathf.Sin(angle*7+.35f)),6);
                    v.Add(a+dir*ra*wobble);v.Add(b+dir*rb*wobble+axis*chip);
                    uv.Add(new Vector2(t,0));uv.Add(new Vector2(t,((b-a).magnitude+chip)/1.35f));
                    if(i==sides)continue;
                    int j=start+i*2;
                    faces.AddRange(new[]{j,j+2,j+1,j+2,j+3,j+1});
                }
                for(int cap=0;cap<2;cap++){
                    int center=cut.Count;
                    cut.Add(cap==0?a:b);grain.Add(Vector2.one*.5f);
                    for(int i=0;i<=sides;i++){
                        float angle=i*Mathf.PI*2/sides;
                        cut.Add(v[start+2*i+cap]);
                        grain.Add(Vector2.one*.5f+.49f*new Vector2(Mathf.Cos(angle),Mathf.Sin(angle)));
                        if(i==0)continue;
                        ends.Add(center);ends.Add(center+i+1-cap);ends.Add(center+i+cap);
                    }
                }
            }
            public void Finish(Landscape owner){
                Bark=owner.Keep(new Mesh());Bark.SetVertices(v);Bark.SetUVs(0,uv);Bark.SetTriangles(faces,0);Bark.RecalculateNormals();
                Wood=owner.Keep(new Mesh());Wood.SetVertices(cut);Wood.SetUVs(0,grain);Wood.SetTriangles(ends,0);Wood.RecalculateNormals();
            }
        }
        void Deadwood(){
            var bark=Keep(new Material(lit));bark.mainTexture=Resources.Load<Texture2D>("FirBark");
            bark.color=RGB(173,162,136);bark.SetFloat("_Smoothness",.04f);
            var wood=Keep(new Material(lit));wood.SetFloat("_Smoothness",.06f);
            var rings=Keep(new Texture2D(128,128,TextureFormat.RGBA32,true));
            for(int y=0;y<128;y++)for(int x=0;x<128;x++){
                float r=new Vector2(x-60,y-65).magnitude+3*Mathf.PerlinNoise(x*.047f,y*.047f);
                float hue=.46f+.22f*Mathf.Sin(r*1.52f)+.29f*Mathf.PerlinNoise(x*.4f,y*.4f);
                rings.SetPixel(x,y,Color.Lerp(RGB(102,61,34),RGB(214,176,112),r>59?.16f:hue));
            }
            rings.Apply(true,true);wood.mainTexture=rings;
            var forms=new TimberForm[4];
            for(int k=0;k<4;k++){
                var form=forms[k]=new TimberForm();
                form.Limb(Vector3.down*.14f,Vector3.up*.39f,.39f,.265f,19,.14f);
                for(int j=0;j<6;j++){
                    var d=Quaternion.Euler(0,60*j+13*k,0)*Vector3.right;
                    form.Limb(Vector3.up*.12f,d*(.63f+.08f*(j%3))-Vector3.up*.1f,.14f,.045f,7,0);
                }
                float length=3.6f+k*.68f;
                form.Limb(new Vector3(.69f,.21f,0),new Vector3(length,.135f,0),.235f,.12f,17,.11f);
                for(int j=0;j<6;j++){
                    float t=.17f+j*.14f;
                    var p=new Vector3(Mathf.Lerp(.69f,length,t),.21f-.075f*t,0);
                    form.Limb(p,p+new Vector3(.22f,.13f+.09f*((j+k)%3),(j%2==0?1:-1)*.34f),.056f,.025f,7,.035f);
                }
                form.Finish(this);
            }
            var rng=new System.Random(course.Seed^17039);
            float nearest=float.MaxValue;
            for(int i=0;i<course.Size;i+=64)for(int j=0;j<course.Size;j+=64){
                for(int attempt=0;attempt<14;attempt++){
                    int k=rng.Next(4);
                    float yaw=rng.Next(360),length=3.6f+k*.68f;
                    var dir=Quaternion.Euler(0,yaw,0)*Vector3.right;
                    var basePos=Surface(i+64*(float)rng.NextDouble(),j+64*(float)rng.NextDouble());
                    if(course.Cover(new Point(basePos.x,basePos.z))==0)continue;
                    bool clear=true;
                    int steps=Mathf.CeilToInt(length/.24f);
                    for(int n=0;n<=steps;n++){
                        var w=basePos+dir*(n*length/steps);
                        var p=new Point(w.x,w.z);
                        if(course.Blocked(p,1)||course.OnRoad(p,4)||course.NearControl(p,8)||course.AtStem(p,.95)||
                            Mathf.Abs(Surface(w.x,w.z).y-basePos.y)>.068f){clear=false;break;}
                    }
                    if(!clear)continue;
                    Stamp(forms[k].Bark,bark,basePos,Vector3.one,yaw);
                    Stamp(forms[k].Wood,wood,basePos,Vector3.one,yaw);
                    for(int n=0;n<=steps;n++){
                        float distance=n*length/steps;
                        if(n>0&&distance<.58f)continue;
                        var w=basePos+dir*distance;
                        var p=new Point(w.x,w.z);
                        course.RegisterStem(p,n==0?.33:Mathf.Lerp(.26f,.14f,distance/length),n==0?.53:Mathf.Lerp(.49f,.29f,distance/length));
                        if(n%4==0)RootShadow(p,1.3f);
                    }
                    LogCount++;
                    float d=(basePos-World(course.Controls[0])).sqrMagnitude;
                    if(d<nearest){nearest=d;LogBase=basePos;LogDirection=dir;}
                }
                Flush();
            }
        }
    }
    public sealed partial class Game {
        internal void CheckDeadwood(){
            if(land.LogCount==0){Debug.LogError("No deadwood");return;}
            var target=land.LogBase+land.LogDirection*1.54f;
            var pos=target+Vector3.Cross(land.LogDirection,Vector3.up)*3.25f-land.LogDirection*2.15f;
            var ground=land.World(new Point(pos.x,pos.z));
            land.Meadow(ground,seconds);
            eye.transform.position=ground+Vector3.up*1.29f;
            eye.transform.LookAt(target+Vector3.up*.33f);
            Debug.Log("Deadwood pairs "+land.LogCount);
        }
    }
}
