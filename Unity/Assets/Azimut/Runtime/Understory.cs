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
                for(int i=0;i<4;i++)fernTypes[i]=Resources.Load<GameObject>("Fern"+i).GetComponentInChildren<MeshFilter>().sharedMesh;
                int[] variants={3,4,5,11,12,15};
                for(int i=0;i<variants.Length;i++)tuftTypes[i]=Resources.Load<GameObject>("Tuft"+variants[i]).GetComponentInChildren<MeshFilter>().sharedMesh;
                fernMaterial=Keep(new Material(Resources.Load<Shader>("Fern")));
                grassMaterial=Keep(new Material(fernMaterial));
                BindCanopy(blades);BindCanopy(fernMaterial);BindCanopy(grassMaterial);
                grassMaterial.SetFloat("_Grass",1);
                grassMaterial.mainTexture=Resources.Load<Texture2D>("GrassColor");
                grassMaterial.SetTexture("_Mask",Resources.Load<Texture2D>("GrassMask"));
                fernMaterial.mainTexture=Resources.Load<Texture2D>("FernColor");
                fernMaterial.SetTexture("_Mask",Resources.Load<Texture2D>("FernMask"));
            }
            blades.SetFloat("_Wind",clock);
            fernMaterial.SetFloat("_Wind",clock);
            grassMaterial.SetFloat("_Wind",clock);
            int x=Mathf.FloorToInt(player.x/8),z=Mathf.FloorToInt(player.z/8);
            if(x==cellX&&z==cellZ)return;
            cellX=x;cellZ=z;nearest=float.MaxValue;
            for(int j=z-3;j<=z+3;j++)for(int i=x-3;i<=x+3;i++){
                int k=(i+7)%7+7*((j+7)%7);
                var key=new Vector2Int(i,j);
                if(plots[k]&&keys[k]==key)continue;
                if(!plots[k]){
                    plots[k]=Keep(new Mesh());plots[k].MarkDynamic();
                    AddMesh(plots[k],blades);
                    fernPlots[k]=Keep(new Mesh());fernPlots[k].MarkDynamic();
                    AddMesh(fernPlots[k],fernMaterial);
                    tuftPlots[k]=Keep(new Mesh());tuftPlots[k].MarkDynamic();
                    AddMesh(tuftPlots[k],grassMaterial);
                }
                keys[k]=key;ferns.Clear();tufts.Clear();Grow(plots[k],i,j);
                tuftPlots[k].Clear();
                if(tufts.Count>0)tuftPlots[k].CombineMeshes(tufts.ToArray());
                fernPlots[k].Clear();
                if(ferns.Count>0)fernPlots[k].CombineMeshes(ferns.ToArray());
                foreach(var fern in ferns){
                    Vector3 pos=fern.transform.GetColumn(3);
                    float d=(pos-player).sqrMagnitude;
                    if(fern.mesh==fernTypes[0]&&d<nearest){nearest=d;FernLocation=pos;}
                }
            }
        }
        readonly Mesh[] fernPlots=new Mesh[49],fernTypes=new Mesh[4];
        readonly List<CombineInstance> ferns=new List<CombineInstance>(16);
        readonly Mesh[] tuftPlots=new Mesh[49],tuftTypes=new Mesh[6];
        readonly List<CombineInstance> tufts=new List<CombineInstance>(150);
        Material fernMaterial,grassMaterial;
        public Vector3 FernLocation {get;private set;}
        float nearest;
        void Fern(Vector3 foot,float size,float angle){
            if(ferns.Count>=16)return;
            var instance=new CombineInstance();
            int type=(int)Mathf.Repeat(foot.x*19+foot.z*71,4);
            instance.mesh=fernTypes[type];
            instance.transform=Matrix4x4.TRS(foot+Vector3.up*.03f,Quaternion.Euler(0,angle*57,0),Vector3.one*(size*2.7f));
            ferns.Add(instance);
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
        // Follow the same diagonal as the rendered terrain, even on steep slopes.
        Vector3 Surface(float x,float z){
            float u=Mathf.Clamp(x*floorCells/course.Size,0,floorCells);
            float v=Mathf.Clamp(z*floorCells/course.Size,0,floorCells);
            int i=Mathf.Min((int)u,floorCells-1),j=Mathf.Min((int)v,floorCells-1);
            int stride=floorCells+1,k=j*stride+i;
            u-=i;v-=j;
            float a=floorGrid[k].y,b=floorGrid[k+1].y,c=floorGrid[k+stride].y,d=floorGrid[k+stride+1].y;
            float y=u+v<=1?a+(b-a)*u+(c-a)*v:d+(c-d)*(1-u)+(b-d)*(1-v);
            return new Vector3(x,y,z);
        }
        void Triangle(Vector3 a,Vector3 b,Vector3 c,Color32 root,Color32 tip){
            stems.Add(a);stems.Add(b);stems.Add(c);
            tones.Add(root);tones.Add(root);tones.Add(tip);
        }
        void Litter(Vector3 p,float seed,float lush){
            var dir=new Vector3(Mathf.Cos(seed),0,Mathf.Sin(seed));
            var side=Vector3.Cross(dir,Vector3.up);
            float f=Mathf.Repeat(seed*.371f,1);
            Color32 dry=Color.Lerp(RGB(109,86,54),RGB(180,147,87),f);dry.a=0;
            var mid=p+Vector3.up*.009f;
            float size=.028f+f*.027f;
            var a=mid-dir*size;var b=mid+dir*size*1.25f+Vector3.up*.009f;
            var ridge=mid+Vector3.up*.006f;
            var vein=new Color32(144,112,62,0);
            if(f>.32f)for(int i=-1;i<=1;i+=2){
                var edge=mid+i*side*size*.49f;
                var baseEdge=edge-dir*size*.64f;
                var tipEdge=edge+dir*size*.38f;
                Triangle(a,baseEdge,ridge,dry,vein);
                Triangle(baseEdge,tipEdge,ridge,dry,vein);
                Triangle(b,tipEdge,ridge,dry,vein);
            }
            if(f<.065f){
                var start=mid;
                var bark=new Color32(69,45,27,0);
                var light=new Color32(121,89,54,0);
                for(int k=0;k<4;k++){
                    var end=start+dir*.14f+side*(k==2?.048f:-.018f);
                    end=Surface(end.x,end.z)+Vector3.up*.015f;
                    var width=side*(.018f-.003f*k);
                    var high=Vector3.up*(.018f-.003f*k);
                    for(int s=-1;s<=1;s+=2){
                        Triangle(start+s*width,end+s*width,start+high,bark,light);
                        Triangle(start+high,end+high,end+s*width,light,bark);
                    }
                    if(k==2)Triangle(start+width,start+high,start+side*.12f+dir*.10f,bark,light);
                    start=end;
                }
            }
            if(lush<.38f)return;
            Color32 low=new Color32(88,86,42,0);
            for(int i=0;i<10;i++){
                var offset=dir*(.016f*i)+side*(.06f*f);
                var foot=Surface(p.x+offset.x,p.z+offset.z)-Vector3.up*.008f;
                float h=(.072f+.24f*Mathf.Repeat(f+i*.618f,1))*lush;
                var bend=dir*h*.32f;
                var knee=foot+Vector3.up*(h*.62f)+bend*.5f;
                var blade=side*(.002f+.004f*f);
                var green=new Color32(116,(byte)(122+lush*37),61,70);
                Triangle(foot-blade,foot+blade,knee+blade,low,green);
                Triangle(knee+blade,knee-blade,foot-blade,green,low);
                Triangle(knee-blade,knee+blade,foot+Vector3.up*h+bend*1.7f,green,new Color32(163,166,69,255));
                dir=side*.675f-dir*.738f;side=Vector3.Cross(dir,Vector3.up);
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
                if(road==0&&!course.Imported&&zone>0&&n%2==0)
                    Litter(Surface(x,z),x*17+z*11,patch);
                if(zone==1&&patch<.30f||zone!=0&&rng.NextDouble()>.74)continue;
                var foot=World(point)-Vector3.up*.034f;
                if(road==0&&zone>0&&patch>.48f&&n%15==0&&!course.NearControl(point,2)&&!course.Blocked(point,.6)){
                    Fern(foot,.38f+patch*.47f,x+z);continue;
                }
                // Keep both tall clumps and short shoots across the whole cell.
                if(tufts.Count>=150||n%3!=0)continue;
                int type=(int)Mathf.Repeat(x*37+z*13,6);
                if(road!=0||n%12==0)type=3+type%3;
                float scale=(1.12f+.94f*patch)*(zone==1?.88f:1);
                var shape=new Vector3(2.7f,road==0?1.12f:.42f,2.7f)*scale;
                if(type>=3)shape*=1.72f;
                tufts.Add(new CombineInstance{mesh=tuftTypes[type],transform=Matrix4x4.TRS(
                    foot+Vector3.up*.025f,Quaternion.Euler(0,x*113+z*73,0),shape)});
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
