using UnityEngine;
using System.Collections.Generic;

namespace Azimut {
    public sealed partial class Landscape {
        // Recycle a 7 by 7 patch of 8 metre cells around the runner.
        readonly Mesh[] plots=new Mesh[49];
        readonly Vector2Int[] keys=new Vector2Int[49];
        readonly List<Vector3> stems=new List<Vector3>(12000);
        readonly List<Color32> tones=new List<Color32>(12000);
        readonly List<int> indices=new List<int>(12000);
        Material blades;
        int cellX=-999,cellZ=-999;
        public void Meadow(Vector3 player,float clock){
            if(!course.Forest)return;
            if(!blades){
                var shader=Resources.Load<Shader>("Meadow");
                if(!shader||!shader.isSupported){Debug.LogError("Meadow unavailable");return;}
                blades=Keep(new Material(shader));
            }
            blades.SetFloat("_Wind",clock);
            int x=Mathf.FloorToInt(player.x/8),z=Mathf.FloorToInt(player.z/8);
            if(x==cellX&&z==cellZ)return;
            cellX=x;cellZ=z;
            for(int j=z-3;j<=z+3;j++)for(int i=x-3;i<=x+3;i++){
                int k=(i+7)%7+7*((j+7)%7);
                var key=new Vector2Int(i,j);
                if(plots[k]&&keys[k]==key)continue;
                if(!plots[k]){
                    plots[k]=Keep(new Mesh());plots[k].MarkDynamic();
                    AddMesh(plots[k],blades);
                }
                keys[k]=key;Grow(plots[k],i,j);
            }
        }
        // Five arching fronds with paired, tapered leaflets on each stem.
        void Fern(Vector3 foot,float size,float angle){
            for(int f=0;f<5;f++){
                float a=angle+f*2.4f;
                var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                var side=new Vector3(-dir.z,0,dir.x);
                float span=size*(.72f+.07f*f);
                var prev=foot;
                for(int k=1;k<=8;k++){
                    float t=k*.125f;
                    var mid=foot+span*(dir*t+Vector3.up*(1.85f*t-1.25f*t*t));
                    Color32 green=Color.Lerp(RGB(42,73,30),RGB(151,181,70),t);
                    green.a=(byte)(t*170);
                    stems.Add(prev-side*.009f);stems.Add(prev+side*.009f);stems.Add(mid+dir*.024f);
                    tones.Add(green);tones.Add(green);tones.Add(green);
                    if(k>1)for(int sign=-1;sign<=1;sign+=2){
                        stems.Add(prev);stems.Add(mid);
                        stems.Add(mid+span*(side*(sign*.24f*Mathf.Sin(t*2.95f))+dir*.11f+Vector3.up*.034f));
                        tones.Add(green);tones.Add(green);tones.Add(green);
                    }
                    prev=mid;
                }
            }
        }
        // Low stone with a dark skirt. Alpha zero keeps it still in the wind.
        void Gravel(Vector3 center,float size,float angle){
            var axis=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*size;
            var side=Vector3.Cross(axis,Vector3.up)*.7f;
            var peak=center+Vector3.up*size*.53f+side*.21f;
            Color32 top=Color.Lerp(RGB(107,90,73),RGB(189,175,148),Mathf.Repeat(angle,1));
            top.a=0;
            Color32 low=new Color32(68,54,38,0);
            center-=Vector3.up*.016f;
            for(int n=0;n<4;n++){
                stems.Add(center+axis);stems.Add(peak);stems.Add(center+side);
                tones.Add(low);tones.Add(top);tones.Add(low);
                var swap=axis;axis=side;side=-swap;
            }
        }
        void Grow(Mesh m,int i,int j){
            m.Clear();stems.Clear();tones.Clear();
            if(i<0||j<0||i*8>=course.Size||j*8>=course.Size)return;
            var rng=new System.Random((i*193939+j*31513)^course.Seed);
            for(int n=0;n<530;n++){
                float x=i*8+(float)rng.NextDouble()*8,z=j*8+(float)rng.NextDouble()*8;
                var point=new Point(x,z);
                if(course.NearControl(point,1))continue;
                int road=course.RoadKind(point);
                if(road!=0){
                    if(course.Imported)continue;
                    float dist=(float)course.TrackOffset(point);
                    if(n%4==0||dist>1.8f&&n%2==0)
                        Gravel(World(point),.035f+.055f*Mathf.Repeat(x*71+z*13,1),x*19+z);
                    if(road!=1||dist>.34f||n%3!=0)continue;
                }
                int zone=course.Cover(point);
                float patch=Mathf.PerlinNoise(x*.22f,z*.22f);
                if(zone==1&&patch<.30f||zone!=0&&rng.NextDouble()>.74)continue;
                var foot=World(point)-Vector3.up*.034f;
                if(road==0&&zone>0&&patch>.48f&&n%15==0){
                    Fern(foot,.38f+patch*.47f,x+z);continue;
                }
                bool dry=rng.Next(9)==0;
                Color leaf=dry?RGB(187,157,86):zone==0?RGB(158,174,64):zone==1?RGB(116,142,58):RGB(78,123,52);
                float height=(.16f+.28f*patch)*(zone==1?.88f:zone==3?1.55f:1);
                if(road!=0)height*=.42f;
                leaf*=.8f+(float)rng.NextDouble()*.38f;
                Color32 baseTone=leaf*.48f;baseTone.a=0;
                Color32 tipTone=leaf*1.14f;tipTone.a=255;
                for(int b=0;b<8;b++){
                    float a=(float)rng.NextDouble()*6.2832f;
                    var outwards=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    var w=new Vector3(-outwards.z,0,outwards.x)*(.008f+.013f*patch);
                    float h=height*(.45f+(float)rng.NextDouble()*.78f);
                    var rootPos=foot+outwards*.073f;
                    stems.Add(rootPos-w);stems.Add(rootPos+w);
                    stems.Add(rootPos+Vector3.up*h+outwards*(height*.64f));
                    tones.Add(baseTone);tones.Add(baseTone);tones.Add(tipTone);
                }
            }
            if(stems.Count==0)return;
            while(indices.Count<stems.Count)indices.Add(indices.Count);
            m.SetVertices(stems);m.SetColors(tones);m.SetTriangles(indices,0,stems.Count,0);
        }
        Texture2D BarkGrain(bool birch){
            const int n=256;
            var tex=Keep(new Texture2D(n,n,TextureFormat.RGBA32,true));
            var pixels=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                float bend=4*Mathf.PerlinNoise(x*.03f,y*.018f);
                float ridge=Mathf.PerlinNoise((x+bend)*.25f,y*.021f);
                float fleck=Mathf.PerlinNoise(x*.049f,y*.55f);
                float value=birch?(fleck>.69f?.23f:.71f+.26f*ridge):(.16f+.64f*ridge+.19f*fleck);
                pixels[y*n+x]=new Color(value,value,value,1);
            }
            tex.SetPixels32(pixels);tex.Apply(true,true);return tex;
        }
        Texture2D Shrub(){
            const int n=256;
            var t=Keep(new Texture2D(n,n,TextureFormat.RGBA32,true));
            var rgba=new Color32[n*n];
            var rng=new System.Random(307);
            for(int shoot=0;shoot<38;shoot++){
                float angle=(float)rng.NextDouble()*1.25f-.625f;
                float height=rng.Next(110,243);
                float origin=rng.Next(75,181);
                for(int y=0;y<height;y++){
                    float cx=origin+angle*y*(.38f+.5f*y/height);
                    if(cx<3||cx>252)continue;
                    rgba[y*n+(int)cx]=RGB(90,83,42);
                    if(y<height*.21f||y%8!=0)continue;
                    float a=angle+(rng.Next(2)==0?1:-1)*rng.Next(46,114)*.01f;
                    float dx=Mathf.Sin(a),dy=Mathf.Cos(a);
                    float v=.56f+.43f*y/height;
                    Color c=Color.Lerp(new Color(.29f,.42f,.16f),new Color(.72f,.80f,.32f),(float)rng.NextDouble())*v;
                    for(int k=0;k<17;k++){
                        float w=4.3f*Mathf.Sin(Mathf.PI*k/17);
                        for(float j=-w;j<=w;j+=.65f){
                            int xx=(int)(cx+dx*k+j*dy),yy=(int)(y+dy*k-j*dx);
                            if(xx<1||xx>=255||yy<1||yy>=255)continue;
                            Color shade=c*(j<0?.84f:1.04f);shade.a=1;rgba[yy*n+xx]=shade;
                        }
                    }
                }
            }
            t.SetPixels32(rgba);t.wrapMode=TextureWrapMode.Clamp;t.Apply(true,true);return t;
        }
        Mesh Boulder(){
            var m=Keep(Object.Instantiate(ball));
            var v=m.vertices;
            for(int i=0;i<v.Length;i++){
                var p=v[i];
                float noise=Mathf.PerlinNoise(3*p.x+2*p.z+8,4*p.y+p.x+5);
                p*=.72f+noise*.43f;
                p.y=Mathf.Min(p.y,.31f+.18f*p.x-.07f*p.z);
                p.x+=.12f*p.y;v[i]=p;
            }
            m.vertices=v;m.RecalculateNormals();m.RecalculateBounds();return m;
        }
    }
}
