using UnityEngine;
using System.Collections.Generic;

namespace Azimut {
    public sealed partial class Landscape {
        Material brick,stone;
        readonly Color32 trim=RGB(223,206,174),iron=RGB(48,57,58),tile=RGB(140,72,48);
        Texture2D Masonry(bool red){
            var t=Keep(new Texture2D(256,256,TextureFormat.RGBA32,true));
            var random=new System.Random(445);
            var pixels=new Color32[65536];
            int height=red?16:32,width=red?32:64;
            for(int y=0;y<256;y++)for(int x=0;x<256;x++){
                int a=(x+width/2*((y/height)%2))%256;
                int u=a%width,v=y%height;
                float patch=Mathf.PerlinNoise(a/width*2.7f,y/height*1.73f);
                float factor=.74f+.39f*patch+.15f*(float)random.NextDouble();
                Color c=red?RGB(177,101,70):RGB(178,173,164);
                if(u==0||v==0)c=red?RGB(190,166,135):RGB(99,95,88);
                if(u==1||v==1)factor*=1.11f;
                c*=factor;c.a=1;pixels[y*256+x]=c;
            }
            t.SetPixels32(pixels);t.anisoLevel=4;t.Apply(true,true);return t;
        }
        readonly Dictionary<Vector3,Mesh> blocks=new Dictionary<Vector3,Mesh>();
        void Block(Vector3 center,Vector3 size,Material mat){
            Mesh mesh;
            if(!blocks.TryGetValue(size,out mesh)){
                mesh=Keep(Object.Instantiate(cube));blocks[size]=mesh;
                var verts=mesh.vertices;var uv=mesh.uv;var normals=mesh.normals;
                for(int i=0;i<verts.Length;i++){
                    var n=normals[i];
                    uv[i]=Vector2.Scale(uv[i],new Vector2(Mathf.Abs(n.x)>.5f?size.z:size.x,Mathf.Abs(n.y)>.5f?size.z:size.y))*.38f;
                }
                mesh.uv=uv;
            }
            Stamp(mesh,mat,center,size,0);
        }
        Mesh roof;
        void Roof(Vector3 basePos,float width,float depth,float rise,Color colour){
            if(!roof){
                roof=Keep(Object.Instantiate(cube));var v=roof.vertices;
                for(int i=0;i<v.Length;i++)if(v[i].y>0){v[i].x*=.54f;v[i].z*=.025f;}
                roof.vertices=v;roof.RecalculateNormals();
            }
            Stamp(roof,colour,basePos+Vector3.up*(rise*.5f),new Vector3(width,rise,depth));
        }
        Mesh Rotated(Mesh source,Quaternion turn){
            var m=Keep(Object.Instantiate(source));var v=m.vertices;
            for(int i=0;i<v.Length;i++)v[i]=turn*v[i];
            m.vertices=v;m.RecalculateNormals();m.RecalculateBounds();return m;
        }
        void ClockTower(Vector3 center){
            var basePos=center+Vector3.up*11;
            Block(basePos+Vector3.up*3,new Vector3(6,6,6),brick);
            for(int k=0;k<2;k++)
                Stamp(cube,trim,basePos+Vector3.up*(.38f+5.23f*k),new Vector3(6.6f,.37f,6.6f));
            Roof(basePos+Vector3.up*6,7.2f,7.2f,4.7f,RGB(49,87,83));
            var disc=Rotated(Primitive(PrimitiveType.Cylinder),Quaternion.Euler(90,0,0));
            for(int side=-1;side<=1;side+=2){
                var middle=basePos+new Vector3(0,3,side*3.1f);
                Stamp(disc,iron,middle,new Vector3(4.4f,4.4f,.12f));
                Stamp(disc,trim,middle+Vector3.forward*side*.11f,new Vector3(4.03f,4.03f,.06f));
                for(int i=0;i<12;i++){
                    float a=i*Mathf.PI/6;
                    Stamp(cube,iron,middle+new Vector3(1.71f*Mathf.Sin(a),1.71f*Mathf.Cos(a),side*.19f),new Vector3(.14f,.17f,.08f));
                }
                Stamp(cube,iron,middle+new Vector3(0,.71f,side*.21f),new Vector3(.11f,1.52f,.09f));
                Stamp(cube,iron,middle+new Vector3(.48f,0,side*.21f),new Vector3(1.07f,.14f,.09f));
            }
        }
        void Facade(Vector3 pos,float w,float h,float d){
            int style=(int)(pos.x*.17f+pos.z*.31f+course.Seed)%4;
            var paint=style==1?RGB(210,162,100):style==2?RGB(167,189,175):RGB(220,204,173);
            Block(pos+Vector3.up*h*.5f,new Vector3(w,h,d),style==0||h==11?brick:Paint(paint));
            if(h<=11)Roof(pos+Vector3.up*(h+.29f),w+.85f,d+.85f,h==11?1.9f:2.8f,style==2?iron:tile);
            for(int s=-1;s<=1;s+=2){
                for(int t=-1;t<=1;t+=2)
                    Stamp(cube,trim,pos+new Vector3(s*(w*.5f-.16f),h*.5f,t*d*.5f),new Vector3(.38f,h,.27f));
                Stamp(cube,tile,pos+new Vector3(0,h+.25f,s*d*.5f),new Vector3(w+.55f,.34f,.45f));
                if(h<11){
                    var chimney=pos+new Vector3(s*w*.28f,h+2.25f,0);
                    Block(chimney,new Vector3(.88f,2.9f,.88f),brick);
                    Stamp(cube,iron,chimney+Vector3.up*1.48f,new Vector3(1,.16f,1));
                }
                for(int bay=0;bay<(int)(w/4);bay++){
                    float x=(bay+.5f)*w/(int)(w/4)-w*.5f;
                    if(h==11&&bay==(int)(w/4)/2)continue;
                    for(float y=2;y<h-1;y+=3){
                        var sill=pos+new Vector3(x,y-.97f,s*(d*.5f+.21f));
                        Stamp(cube,trim,sill,new Vector3(2.56f,.13f,.46f));
                        if(y<3||style!=1)continue;
                        Stamp(cube,trim,sill+Vector3.forward*s*.42f,new Vector3(2.9f,.16f,1.04f));
                        var rail=sill+Vector3.forward*s*.91f;
                        Stamp(cube,iron,rail+Vector3.up*.86f,new Vector3(2.84f,.07f,.07f));
                        for(int k=-5;k<=5;k++)
                            Stamp(cube,iron,rail+new Vector3(k*.27f,.43f,0),new Vector3(.035f,.86f,.035f));
                    }
                }
            }
        }
        Mesh Arch(){
            var m=Keep(new Mesh());var v=new List<Vector3>();var tri=new List<int>();var uv=new List<Vector2>();
            for(int i=0;i<32;i++){
                float a=i*Mathf.PI/32,b=(i+1)*Mathf.PI/32;
                var p=new Vector3(3.5f*Mathf.Cos(a),3.1f+3.5f*Mathf.Sin(a),0);
                var q=new Vector3(3.5f*Mathf.Cos(b),3.1f+3.5f*Mathf.Sin(b),0);
                int k=v.Count;
                foreach(float s in new[]{-4f,4f}){
                    foreach(var u in new[]{p,q,new Vector3(p.x,7,0),new Vector3(q.x,7,0)}){
                        v.Add(u+Vector3.forward*s);uv.Add(new Vector2(u.x,u.y)*.4f);
                    }
                }
                foreach(int l in new[]{0,1,2,1,3,2,4,6,5,5,6,7})tri.Add(k+l);
                k=v.Count;
                v.Add(p-Vector3.forward*4);v.Add(q-Vector3.forward*4);v.Add(p+Vector3.forward*4);v.Add(q+Vector3.forward*4);
                uv.AddRange(new[]{new Vector2(a,0),new Vector2(b,0),new Vector2(a,3),new Vector2(b,3)});
                foreach(int l in new[]{0,2,1,1,2,3})tri.Add(k+l);
            }
            m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(tri,0);m.RecalculateNormals();return m;
        }
        void OldTown(){
            brick=Keep(new Material(lit));brick.mainTexture=Masonry(true);brick.SetFloat("_Smoothness",.08f);
            stone=Keep(new Material(lit));stone.mainTexture=Masonry(false);stone.SetFloat("_Smoothness",.13f);
            foreach(var wall in course.Obstacles){
                if(wall.H>=5)continue;
                var pos=World(new Point(wall.X,wall.Z));
                Block(pos+Vector3.up*.45f,new Vector3((float)wall.W,4.14f,8),stone);
                Stamp(cube,trim,pos+Vector3.up*2.57f,new Vector3((float)wall.W,.23f,8.28f));
            }
            for(int row=1;row<=4;row++)for(int col=0;col<5;col+=2){
                var foot=World(new Point(50+100*col,100*row-4));
                for(int k=0;k<20;k++){
                    var p=foot+new Vector3(0,k*.16f,.2f+k*.4f);
                    Block(p,new Vector3(8,.32f,.4f),stone);
                    Stamp(cube,trim,p+new Vector3(0,.134f,-.2f),new Vector3(8,.054f,.055f));
                }
                for(int s=-1;s<=1;s+=2){
                    for(int j=0;j<=5;j++)
                        Stamp(cube,iron,foot+new Vector3(s*3.94f,j*.64f+.5f,j*1.6f),new Vector3(.08f,1,.08f));
                    var bar=Keep(Object.Instantiate(cube));var v=bar.vertices;
                    for(int j=0;j<v.Length;j++)v[j]=Quaternion.Euler(-21.8f,0,0)*Vector3.Scale(v[j],new Vector3(.09f,.09f,8.62f));
                    bar.vertices=v;bar.RecalculateNormals();bar.RecalculateBounds();
                    Stamp(bar,iron,foot+new Vector3(s*3.94f,2.6f,4),Vector3.one);
                }
            }
            var arch=Arch();
            var landmark=course.Gates.Find(p=>course.Stairs(new Point(p.X,p.Z+17)));
            foreach(var gate in course.Gates){
                var pos=World(gate);
                if(gate.X==landmark.X&&gate.Z==landmark.Z)ClockTower(pos);
                else Roof(pos+Vector3.up*11.3f,7.6f,8.85f,1.9f,tile);
                Stamp(arch,stone,pos,Vector3.one,0);
                Block(pos+Vector3.up*9,new Vector3(7,4,8),brick);
                Stamp(cube,iron,pos+Vector3.up*11,new Vector3(7,.55f,8.6f));
                for(int s=-1;s<=1;s+=2){
                    var face=pos+Vector3.forward*s*4.12f;
                    Stamp(cube,trim,face+Vector3.up*7,new Vector3(7.2f,.25f,.42f));
                    for(int i=-1;i<=1;i++){
                        var window=face+new Vector3(i*2.13f,8.87f,0);
                        Stamp(cube,trim,window,new Vector3(1.59f,2.35f,.2f));
                        Stamp(cube,iron,window+Vector3.forward*s*.07f,new Vector3(1.34f,2.1f,.2f));
                        Stamp(cube,trim,window+Vector3.forward*s*.16f,new Vector3(.07f,2.1f,.08f));
                    }
                    for(int k=0;k<25;k++){
                        float a=(k+.5f)*Mathf.PI/25;
                        var voussoir=Keep(Object.Instantiate(cube));var v=voussoir.vertices;
                        for(int j=0;j<v.Length;j++)v[j]=Quaternion.Euler(0,0,a*Mathf.Rad2Deg)*Vector3.Scale(v[j],new Vector3(k==12?.64f:.43f,.45f,.34f));
                        voussoir.vertices=v;voussoir.RecalculateNormals();voussoir.RecalculateBounds();
                        Stamp(voussoir,trim,face+new Vector3(3.7f*Mathf.Cos(a),3.1f+3.7f*Mathf.Sin(a),0),Vector3.one);
                    }
                    for(int side=-1;side<=1;side+=2){
                        var basePos=face+Vector3.right*side*3.72f;
                        Stamp(cube,trim,basePos+Vector3.up*1.55f,new Vector3(.44f,3.1f,.46f));
                        Stamp(cube,trim,basePos+Vector3.up*3.1f,new Vector3(.77f,.24f,.68f));
                    }
                }
            }
            Flush();
        }
    }
    public sealed partial class Game {
        internal void CheckTown(int mode){
            if(mode==0){
                Load(Course.Decode("U08-0173DA"));
                running=false;gatePreview=true;season=weather=lightMode=0;
                athlete.gameObject.SetActive(false);
            }
            if(mode==3){gatePreview=false;CheckMenu();return;}
            var map=race.Map;
            var gate=map.Gates.Find(p=>map.Stairs(new Point(p.X,p.Z+17)));
            if(gate.X==0){Debug.LogError("No stair gate");return;}
            var origin=land.World(gate);
            var camera=mode==0?origin+new Vector3(-3,1.68f,-24):mode==1?origin+new Vector3(.5f,1.68f,6):origin+new Vector3(1,20,43);
            var aim=mode==0?origin+Vector3.up*7:mode==1?origin+new Vector3(0,2,17):origin+new Vector3(0,2,-18);
            eye.transform.position=camera;eye.transform.LookAt(aim);
            Debug.Log("Town arches "+map.Gates.Count+" gate "+gate.X+" "+gate.Z);
        }
    }
}
