using UnityEngine;
using System.Collections.Generic;

namespace Azimut {
    public sealed partial class Landscape {
        public Vector3 BushView,RockView;
        public int BushCount,StoneCount;

        Mesh Fragment(int form){
            var v=new List<Vector3>();var uv=new List<Vector2>();var faces=new List<int>();
            var rng=new System.Random(771+form);
            for(int ring=0;ring<2;ring++)for(int k=0;k<7;k++){
                float angle=k*2*Mathf.PI/7;
                float r=(ring==0?.52f:.37f)*(.72f+.42f*(float)rng.NextDouble());
                float x=r*Mathf.Cos(angle),z=r*Mathf.Sin(angle);
                float y=ring==0?-.14f:.24f+.19f*x+.12f*(float)rng.NextDouble();
                v.Add(new Vector3(x,y,z));uv.Add(new Vector2(.48f+x*.65f,.5f+z*.65f));
                if(ring==1){
                    int j=(k+1)%7;
                    faces.AddRange(new[]{k,k+7,j,j,k+7,j+7,k+7,14,j+7});
                }
            }
            v.Add(new Vector3(.06f,.43f,-.04f));uv.Add(new Vector2(.52f,.47f));
            // Project each face along its dominant axis, including steep sides.
            var verts=new List<Vector3>();uv.Clear();
            for(int f=0;f<faces.Count;f+=3){
                var a=v[faces[f]];
                var normal=Vector3.Cross(v[faces[f+1]]-a,v[faces[f+2]]-a);
                float x=Mathf.Abs(normal.x),y=Mathf.Abs(normal.y),z=Mathf.Abs(normal.z);
                for(int s=0;s<3;s++){
                    var point=v[faces[f+s]];
                    var pair=y>=x&&y>=z?new Vector2(point.x,point.z):
                        x>z?new Vector2(point.z,point.y):new Vector2(point.x,point.y);
                    verts.Add(point);uv.Add(Vector2.one*.5f+pair*.73f);
                    faces[f+s]=f+s;
                }
            }
            var m=Keep(new Mesh());m.SetVertices(verts);m.SetUVs(0,uv);m.SetTriangles(faces,0);
            m.RecalculateNormals();m.RecalculateTangents();return m;
        }
        Mesh BrushStems(){
            var limbs=new TimberForm();
            for(int i=0;i<6;i++){
                var d=Quaternion.Euler(0,137*i,0)*Vector3.right;
                var tip=d*(.13f+i*.049f)+Vector3.up*(.8f-.06f*i);
                limbs.Limb(Vector3.down*.04f,tip,.023f,.006f,4,0);
                limbs.Limb(tip*.56f,tip*.77f+Vector3.up*.21f,.012f,.004f,3,0);
            }
            limbs.Finish(this);return limbs.Bark;
        }
        void RoughGround(Material rock,Material leaves,Material bark){
            var stone=new[]{Fragment(0),Fragment(1),Fragment(2),Fragment(3)};
            var shoots=BrushStems();var crown=BroadCrown(true);
            var rng=new System.Random(course.Seed^39851);
            var start=World(course.Controls[0]);
            float bestBush=float.MaxValue,bestRock=float.MaxValue;
            for(int i=0;i<course.Size;i+=100)for(int j=0;j<course.Size;j+=100){
                for(int k=0;k<1150;k++){
                    float x=i+100*(float)rng.NextDouble(),z=j+100*(float)rng.NextDouble();
                    var p=new Point(x,z);
                    bool rockField=course.Scree(p);
                    int cover=course.Cover(p);
                    bool thicket=k<100&&cover>=2;
                    if(!rockField&&!thicket)continue;
                    if(course.Blocked(p,.75)||course.OnRoad(p,3)||course.NearControl(p,4)||course.AtStem(p,.4))continue;
                    var pos=Surface(x,z);float yaw=rng.Next(360);
                    float distance=(pos-start).sqrMagnitude;
                    if(rockField){
                        for(int n=0;n<6;n++){
                            float dx=n==0?0:(float)rng.NextDouble()*3-1.5f;
                            float dz=n==0?0:(float)rng.NextDouble()*3-1.5f;
                            var q=new Point(x+dx,z+dz);
                            if(!course.Scree(q)||course.NearControl(q,3))continue;
                            float size=n==0?.53f+.64f*(float)rng.NextDouble():.11f+.35f*(float)rng.NextDouble();
                            var scale=new Vector3(size,size*(.37f+.32f*(float)rng.NextDouble()),size*(.55f+.51f*(float)rng.NextDouble()));
                            Stamp(stone[rng.Next(4)],rock,Surface(x+dx,z+dz),scale,rng.Next(360));
                            StoneCount++;
                            if(n==0)RootShadow(q,size*1.35f);
                        }
                        if(cover<2&&distance<bestRock&&course.Scree(new Point(x+4,z+3))&&course.Scree(new Point(x-4,z-3))){
                            bestRock=distance;RockView=pos;
                        }
                    }else if(thicket){
                        int count=cover==3?6:3;
                        for(int n=0;n<count;n++){
                            float bx=x+(float)rng.NextDouble()*3-1.5f,bz=z+(float)rng.NextDouble()*3-1.5f;
                            var q=new Point(bx,bz);
                            if(course.Cover(q)<2||course.OnRoad(q,3)||course.NearControl(q,3)||course.Blocked(q,.6)||course.AtStem(q,.32))continue;
                            var rootPos=Surface(bx,bz);
                            float h=(.92f+.56f*(float)rng.NextDouble())*(cover==3?1.32f:1);
                            var rot=yaw+n*137;
                            Stamp(shoots,bark,rootPos,Vector3.one*h,rot);
                            for(int l=0;l<3;l++){
                                var offset=Quaternion.Euler(0,rot+l*120,0)*Vector3.right*.29f;
                                var scale=new Vector3(.235f,l==0?.235f:.166f,.21f)*h;
                                var pivot=Quaternion.Euler(0,rot+120*l,0)*new Vector3(.15f*scale.x,-.94f*scale.y,-.75f*scale.z);
                                Stamp(crown,leaves,rootPos+offset*h+pivot,scale,rot+120*l);
                            }
                            RootShadow(q,h*1.15f);BushCount++;
                            if(cover==3&&n>=3&&h>1.6f&&distance<bestBush){
                                bestBush=distance;BushView=rootPos;
                            }
                        }
                    }
                }
                Flush();
            }
        }
    }
    public sealed partial class Game {
        internal void CheckRough(bool rock){
            var target=rock?land.RockView:land.BushView;
            if(target==Vector3.zero){Debug.LogError("Missing rough terrain sample");return;}
            var p=new Point(target.x,target.z);
            if(rock?!race.Map.Scree(p):race.Map.Cover(p)<2)Debug.LogError("Terrain mismatch");
            var pos=target+new Vector3(-2,0,-3.3f);
            for(int i=0;i<16;i++){
                var candidate=target+Quaternion.Euler(0,22.5f*i,0)*Vector3.forward*(rock?3.7f:3.1f);
                var view=new Point(candidate.x,candidate.z);
                if(race.Map.Blocked(view,1)||race.Map.CrossesStem(view,p))continue;
                bool clear=true;
                for(int j=0;j<7;j++){
                    var w=Vector3.Lerp(candidate,target,j/7f);
                    var sample=new Point(w.x,w.z);
                    if(race.Map.AtStem(sample,.76)||race.Map.Blocked(sample,.6)){clear=false;break;}
                }
                if(clear){pos=candidate;break;}
            }
            var ground=land.World(new Point(pos.x,pos.z));
            land.Meadow(ground,seconds);
            eye.transform.position=ground+Vector3.up*1.64f;
            eye.transform.LookAt(target+Vector3.up*(rock?.15f:.74f));
            Debug.Log("Rough terrain bushes "+land.BushCount+" stones "+land.StoneCount+" pace "+race.Map.Pace(p));
        }
    }
}
