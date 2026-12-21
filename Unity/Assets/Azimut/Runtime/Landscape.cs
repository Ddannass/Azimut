using UnityEngine;
using System.Collections.Generic;

namespace Azimut {
    public sealed class Landscape {
        readonly Course course;
        readonly Transform root;
        readonly List<UnityEngine.Object> owned=new List<UnityEngine.Object>();
        readonly Dictionary<Color,Material> palette=new Dictionary<Color,Material>();
        readonly Dictionary<Material,List<CombineInstance>> groups=new Dictionary<Material,List<CombineInstance>>();
        readonly Mesh cube,ball;
        readonly Shader lit;
        readonly System.Random random=new System.Random(614);
        public Texture2D Chart {get; private set;}
        readonly int pixels=1024;
        public Landscape(Course map,Shader shader){
            course=map; lit=shader;
            root=new GameObject("Azimut terrain").transform;
            cube=Primitive(PrimitiveType.Cube);
            ball=Primitive(PrimitiveType.Sphere);
            Ground();
            Populate();
            Flush();
        }
        T Keep<T>(T resource) where T:UnityEngine.Object {owned.Add(resource);return resource;}
        static Mesh Primitive(PrimitiveType type){
            var obj=GameObject.CreatePrimitive(type);
            obj.SetActive(false);
            var mesh=obj.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(obj);
            return mesh;
        }
        public void Dispose(){
            root.gameObject.SetActive(false); Object.Destroy(root.gameObject);
            foreach(var o in owned)Object.Destroy(o);
        }
        public Vector3 World(Point p){
            return new Vector3((float)p.X,(float)course.Elevation(p),(float)p.Z);
        }
        public Material Paint(Color c){
            Material mat;
            if(!palette.TryGetValue(c,out mat)){
                mat=Keep(new Material(lit));mat.color=c;
                mat.SetFloat("_Smoothness",.08f); palette[c]=mat;
            }
            return mat;
        }
        static Color32 RGB(byte r,byte g,byte b){return new Color32(r,g,b,255);}
        void AddMesh(Mesh mesh,Material mat){
            var o=new GameObject("Scenery");
            o.transform.SetParent(root,false);
            o.AddComponent<MeshFilter>().sharedMesh=mesh;
            o.AddComponent<MeshRenderer>().sharedMaterial=mat;
        }
        void Stamp(Mesh mesh,Color color,Vector3 position,Vector3 size){
            var mat=Paint(color);
            if(!groups.ContainsKey(mat))groups[mat]=new List<CombineInstance>();
            var group=groups[mat];
            group.Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.TRS(position,Quaternion.identity,size)});
            if(group.Count>=128)FlushGroup(mat,group);
        }
        void FlushGroup(Material mat,List<CombineInstance> group){
            if(group.Count==0)return;
            var mesh=Keep(new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32});
            mesh.CombineMeshes(group.ToArray());group.Clear();AddMesh(mesh,mat);
        }
        void Flush(){foreach(var g in groups)FlushGroup(g.Key,g.Value);}
        void Ground(){
            int n=course.Forest?240:50;
            var verts=new Vector3[(n+1)*(n+1)];
            var uv=new Vector2[verts.Length];var tris=new int[n*n*6];int t=0;
            for(int j=0;j<=n;j++)for(int i=0;i<=n;i++){
                int k=j*(n+1)+i;
                uv[k]=new Vector2((float)i/n,(float)j/n);
                verts[k]=World(new Point(uv[k].x*course.Size,uv[k].y*course.Size));
                if(j==n||i==n)continue;
                tris[t++]=k;tris[t++]=k+n+1;tris[t++]=k+1;
                tris[t++]=k+1;tris[t++]=k+n+1;tris[t++]=k+n+2;
            }
            var terrain=Keep(new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32});
            terrain.vertices=verts;terrain.triangles=tris;terrain.uv=uv;terrain.RecalculateNormals();
            var ground=Keep(new Texture2D(pixels,pixels,TextureFormat.RGBA32,true));
            Chart=Keep(new Texture2D(pixels,pixels,TextureFormat.RGBA32,true));
            var map=new Color32[pixels*pixels];var soil=new Color32[map.Length];
            int[] heights=new int[map.Length];
            for(int j=0;j<pixels;j++)for(int i=0;i<pixels;i++){
                int k=j*pixels+i;
                var p=new Point((i+.5)*course.Size/pixels,(j+.5)*course.Size/pixels);
                bool path=course.OnRoad(p,course.Forest?2:6);
                heights[k]=(int)System.Math.Floor(course.Elevation(p)/3);
                bool contour=(i>0&&heights[k-1]!=heights[k])||(j>0&&heights[k-pixels]!=heights[k]);
                var ink=course.Forest?RGB(250,248,241):RGB(250,220,137);
                if(contour)ink=RGB(186,119,60);
                if(path)ink=course.Forest?RGB(67,56,41):RGB(243,212,190);
                map[k]=ink;
                Color c=path?(course.Forest?RGB(157,122,76):RGB(102,106,108)):RGB(103,130,68);
                soil[k]=c*(.87f+.22f*(float)random.NextDouble());
            }
            foreach(var b in course.Obstacles){
                int cx=(int)(b.X*pixels/course.Size),cy=(int)(b.Z*pixels/course.Size);
                int w=Mathf.Max(3,(int)(b.W*.5*pixels/course.Size)),d=Mathf.Max(3,(int)(b.D*.5*pixels/course.Size));
                for(int y=-d;y<=d;y++)for(int x=-w;x<=w;x++){
                    if(course.Forest&&x*x+y*y>w*w)continue;
                    map[(cy+y)*pixels+cx+x]=course.Forest||Mathf.Abs(x)==w||Mathf.Abs(y)==d?RGB(35,38,38):RGB(157,157,157);
                }
            }
            Chart.SetPixels32(map);Chart.Apply();ground.SetPixels32(soil);ground.Apply();
            var floor=Keep(new Material(lit));floor.mainTexture=ground;floor.SetFloat("_Smoothness",0);AddMesh(terrain,floor);
        }
        Mesh Crown(){
            var m=Keep(new Mesh());var v=new Vector3[10];var t=new int[24];
            v[0]=Vector3.up;
            for(int i=0;i<9;i++)v[i+1]=new Vector3(Mathf.Sin(i*Mathf.PI/4),0,Mathf.Cos(i*Mathf.PI/4));
            for(int i=0;i<8;i++){t[i*3]=0;t[i*3+1]=i+1;t[i*3+2]=i+2;}
            m.vertices=v;m.triangles=t;m.RecalculateNormals();return m;
        }
        void Populate(){
            var crown=Crown();
            foreach(var b in course.Obstacles){
                var pos=World(new Point(b.X,b.Z));
                float h=(float)b.H,w=(float)b.W,d=(float)b.D;
                if(course.Forest){
                    Stamp(ball,RGB(102,100,92),pos+Vector3.up*h*.32f,new Vector3(w,h*1.35f,d));continue;
                }
                Stamp(cube,RGB(213,188,153),pos+Vector3.up*h/2,new Vector3(w,h,d));
                Stamp(cube,RGB(65,72,77),pos+Vector3.up*h,new Vector3(w+.6f,.55f,d+.6f));
                for(int side=-1;side<=1;side+=2)
                    for(float y=2;y<h-1;y+=3){
                        for(float x=2;x<w-1;x+=4)Stamp(cube,RGB(59,89,101),pos+new Vector3(x-w/2,y,side*d/2),new Vector3(2,1.55f,.15f));
                        for(float z=2;z<d-1;z+=4)Stamp(cube,RGB(59,89,101),pos+new Vector3(side*w/2,y,z-d/2),new Vector3(.15f,1.55f,2));
                    }
            }
            int sectors=course.Forest?10:4;
            for(int i=0;i<sectors;i++)for(int j=0;j<sectors;j++){
                for(int k=0;k<(course.Forest?135:45);k++){
                    var p=new Point((i+random.NextDouble())*course.Size/sectors,(j+random.NextDouble())*course.Size/sectors);
                    if(course.NearControl(p,6)||course.OnRoad(p,course.Forest?3:7)||course.Blocked(p,2))continue;
                    float h=random.Next(8,17);var pos=World(p);
                    Stamp(cube,RGB(82,56,35),pos+Vector3.up*h*.32f,new Vector3(.31f,h*.75f,.31f));
                    for(int layer=0;layer<3;layer++){
                        float w=h*(.23f-.042f*layer);
                        Stamp(crown,layer==0?RGB(32,74,45):RGB(52,102,57),pos+Vector3.up*h*(.24f+.19f*layer),new Vector3(w,h*.42f,w));
                    }
                }
                Flush();
            }
            for(int i=1;i<course.Controls.Length;i++){
                var pos=World(course.Controls[i]);
                Stamp(cube,Color.black,pos+Vector3.up*.83f,new Vector3(.06f,1.66f,.06f));
                Stamp(cube,Color.white,pos+Vector3.up*1.26f,new Vector3(.72f,.34f,.72f));
                Stamp(cube,RGB(255,77,0),pos+Vector3.up*.92f,new Vector3(.72f,.34f,.72f));
                Stamp(cube,RGB(223,35,22),pos+Vector3.up*1.56f,new Vector3(.25f,.14f,.22f));
            }
        }
    }
}
