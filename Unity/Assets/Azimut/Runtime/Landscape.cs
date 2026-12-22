using UnityEngine;
using System.Collections.Generic;

namespace Azimut {
    public sealed partial class Landscape {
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
            course=map; lit=shader;random=new System.Random(614+map.Seed);
            root=new GameObject("Azimut terrain").transform;
            cube=Primitive(PrimitiveType.Cube);
            ball=Primitive(PrimitiveType.Sphere);
            Ground();
            course.ClearStems();
            if(course.Forest)canopyDensity=new byte[pixels*pixels];
            Populate();
            if(canopyDensity!=null){
                canopyMap=Keep(new Texture2D(pixels,pixels,TextureFormat.R8,false,true));
                canopyMap.wrapMode=TextureWrapMode.Clamp;
                canopyMap.SetPixelData(canopyDensity,0);
                canopyMap.Apply(false,true);
                canopyDensity=null;
                BindCanopy(floorMaterial);
            }
            soilTexture.SetPixels32(soil);
            soilTexture.Apply();
            soil=null;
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
        Material floorMaterial;
        float lastRain=-1;
        public void Wet(float rain){
            if(Mathf.Abs(lastRain-rain)<.005f)return;
            lastRain=rain;
            floorMaterial.color=Color.Lerp(Color.white,new Color(.68f,.73f,.78f),rain);
            floorMaterial.SetFloat("_Smoothness",rain*.49f);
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
        void Stamp(Mesh mesh,Color color,Vector3 position,Vector3 size){ Stamp(mesh,Paint(color),position,size,0); }
        void Stamp(Mesh mesh,Material mat,Vector3 position,Vector3 size,float yaw){
            if(!groups.ContainsKey(mat))groups[mat]=new List<CombineInstance>();
            var group=groups[mat];
            group.Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.TRS(position,Quaternion.Euler(0,yaw,0),size)});
            if(group.Count>=128)FlushGroup(mat,group);
        }
        void FlushGroup(Material mat,List<CombineInstance> group){
            if(group.Count==0)return;
            var mesh=Keep(new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32});
            mesh.CombineMeshes(group.ToArray());group.Clear();AddMesh(mesh,mat);
        }
        void Flush(){foreach(var g in groups)FlushGroup(g.Key,g.Value);}
        Texture2D soilTexture;
        Color32[] soil;
        // Bake diffuse occlusion into the ground only, independent of sun direction.
        byte[] canopyDensity;
        Texture2D canopyMap;
        void BindCanopy(Material mat){
            mat.SetTexture("_CanopyMap",canopyMap);
            mat.SetFloat("_WoodScale",1f/course.Size);
        }
        void CrownShade(Point p,float radius){
            if(canopyDensity==null)return;
            float scale=(float)pixels/course.Size;
            float x=(float)p.X*scale-.5f,z=(float)p.Z*scale-.5f,r=radius*scale;
            for(int j=Mathf.Max(0,Mathf.FloorToInt(z-r));j<=z+r&&j<pixels;j++)
            for(int i=Mathf.Max(0,Mathf.FloorToInt(x-r));i<=x+r&&i<pixels;i++){
                float t=1-((i-x)*(i-x)+(j-z)*(j-z))/(r*r);
                if(t<=0)continue;
                int k=j*pixels+i;
                canopyDensity[k]+=(byte)((255-canopyDensity[k])*.76f*t*t);
            }
        }
        void RootShadow(Point p,float radius){
            float scale=(float)pixels/course.Size;
            float x=(float)p.X*scale-.5f,z=(float)p.Z*scale-.5f,r=radius*scale;
            for(int j=Mathf.Max(0,Mathf.FloorToInt(z-r));j<=z+r&&j<pixels;j++)
            for(int i=Mathf.Max(0,Mathf.FloorToInt(x-r));i<=x+r&&i<pixels;i++){
                float t=1-((i-x)*(i-x)+(j-z)*(j-z))/(r*r);
                if(t<=0)continue;
                int k=j*pixels+i;
                Color c=soil[k];
                float alpha=c.a;c*=1-.36f*t*t;c.a=alpha;soil[k]=c;
            }
        }
        Vector3[] floorGrid;
        int floorCells;
        void Ground(){
            int n=course.TerrainCells;
            var verts=new Vector3[(n+1)*(n+1)];
            var uv=new Vector2[verts.Length];var tris=new int[n*n*6];int t=0;
            for(int j=0;j<=n;j++)for(int i=0;i<=n;i++){
                int k=j*(n+1)+i;
                uv[k]=new Vector2((float)i/n,(float)j/n);
                verts[k]=World(new Point((double)i*course.Size/n,(double)j*course.Size/n));
                if(j==n||i==n)continue;
                tris[t++]=k;tris[t++]=k+n+1;tris[t++]=k+1;
                tris[t++]=k+1;tris[t++]=k+n+1;tris[t++]=k+n+2;
            }
            floorGrid=verts;floorCells=n;
            var terrain=Keep(new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32});
            terrain.vertices=verts;terrain.triangles=tris;terrain.uv=uv;terrain.RecalculateNormals();terrain.RecalculateTangents();
            var ground=Keep(new Texture2D(pixels,pixels,TextureFormat.RGBA32,true));
            Chart=Keep(new Texture2D(pixels,pixels,TextureFormat.RGBA32,true));
            var map=new Color32[pixels*pixels];soil=new Color32[map.Length];
            int[] heights=new int[map.Length];
            for(int j=0;j<pixels;j++)for(int i=0;i<pixels;i++){
                int k=j*pixels+i;
                var p=new Point((i+.5)*course.Size/pixels,(j+.5)*course.Size/pixels);
                int road=course.RoadKind(p),cover=course.Cover(p);
                bool path=road!=0;
                heights[k]=(int)System.Math.Floor(course.Elevation(p)/3);
                bool contour=(i>0&&heights[k-1]!=heights[k])||(j>0&&heights[k-pixels]!=heights[k]);
                var ink=course.Forest?RGB(250,248,241):RGB(250,220,137);
                if(cover==0)ink=RGB(255,215,94);
                if(cover==2)ink=RGB(171,219,147);
                if(cover==3)ink=RGB(74,169,96);
                if(contour)ink=RGB(186,119,60);
                if(path&&road!=3)ink=course.Forest?RGB(67,56,41):RGB(243,212,190);
                if(course.Park(p)&&!path)ink=RGB(202,226,162);
                if(road==4)ink=RGB(162,122,82);
                if(course.Terraces){
                    if(path)ink=RGB(233,202,166);
                    if(contour)ink=RGB(180,105,47);
                    if(course.Stairs(p))ink=j%3==0?RGB(57,49,42):RGB(243,215,181);
                }
                bool rubble=course.Scree(p);
                if(rubble&&!contour){
                    int dx=i%6-((j/6*17+i/6*11)&3),dy=j%6-((i/6*13+j/6*7)&3);
                    if(dx>=0&&dy>=0&&dx+dy<=1)ink=RGB(33,32,29);
                }
                map[k]=ink;
                Color c=path?(course.Forest?RGB(148,117,84):RGB(102,106,108)):RGB(83,95,54);
                if(road==4)c=RGB(176,143,98);
                else if(course.Park(p)&&!path)c=RGB(102,131,62);
                float patches=Mathf.PerlinNoise(i*.035f,j*.035f);
                if(course.Forest){
                    float moss=Mathf.PerlinNoise(i*.013f,j*.013f);
                    float grit=Mathf.PerlinNoise(i*.29f,j*.29f);
                    if(!path)c=Color.Lerp(RGB(94,71,48),RGB(78,100,54),Mathf.SmoothStep(0,1,(moss-.27f)*2.3f));
                    if(!path&&cover==0)c=Color.Lerp(RGB(79,106,52),RGB(134,126,69),moss);
                    if(!path&&cover>1)c=Color.Lerp(c,RGB(51,85,40),cover==2?.45f:.76f);
                    if(!course.Imported&&course.OnRoad(p,3.5)){
                        float offset=(float)course.TrackOffset(p);
                        bool narrow=road==2||road==3;
                        if(narrow)offset=Mathf.Max(0,offset-1.5f);
                        float edge=offset+(grit-.5f)*.61f;
                        Color verge=Color.Lerp(RGB(83,83,44),RGB(113,92,55),patches);
                        Color dust=Color.Lerp(RGB(126,91,60),RGB(173,138,95),patches);
                        if(narrow){
                            c=Color.Lerp(dust,verge,Mathf.SmoothStep(0,1,(edge-.47f)/.92f));
                        }else if(path){
                            // Two worn strips with a mossy median on broad forest tracks.
                            float median=1-Mathf.SmoothStep(0,1,offset/.85f);
                            c=Color.Lerp(dust,RGB(94,103,54),median*(.34f+.58f*moss));
                            c=Color.Lerp(c,verge,Mathf.SmoothStep(0,1,(edge-1.56f)/1.04f));
                        }else c=Color.Lerp(c,verge,.38f);
                    }
                    c*=path?.89f+.22f*grit:.80f+.40f*grit;
                }
                c*=.59f+.52f*patches+.27f*(float)random.NextDouble();
                if(course.Terraces)c=(course.Park(p)&&!path?(Color)RGB(107,128,73):
                    path?(Color)RGB(174,158,138):RGB(208,194,168))*(.9f+.16f*patches);
                if(rubble)c=Color.Lerp(c,RGB(115,106,94),.76f);
                c.a=course.Forest?(path?1:rubble?.5f:cover==0?0:.5f):1;
                if(course.Terraces)c.a=course.Park(p)&&!path?0:1;
                soil[k]=c;
            }
            foreach(var gate in course.Gates){
                int x=(int)(gate.X*pixels/course.Size),z=(int)(gate.Z*pixels/course.Size);
                for(int u=-7;u<=7;u++)for(int v=-8;v<=8;v++)
                    map[(z+v)*pixels+x+u]=Mathf.Abs(v)==8&&(u+8)%4<2?RGB(38,35,34):RGB(194,182,168);
            }
            foreach(var b in course.Obstacles){
                if(course.Imported)break;
                int cx=(int)(b.X*pixels/course.Size),cy=(int)(b.Z*pixels/course.Size);
                int w=Mathf.Min(cx,pixels-1-cx,Mathf.Max(3,(int)(b.W*.5*pixels/course.Size))),d=Mathf.Max(3,(int)(b.D*.5*pixels/course.Size));
                for(int y=-d;y<=d;y++)for(int x=-w;x<=w;x++){
                    if(course.Forest&&x*x+y*y>w*w)continue;
                    map[(cy+y)*pixels+cx+x]=course.Forest||Mathf.Abs(x)==w||Mathf.Abs(y)==d?RGB(35,38,38):RGB(157,157,157);
                }
            }
            if(course.Forest&&!course.Imported)DownhillMarks(map);
            if(course.Imported)ImageConversion.LoadImage(Chart,course.Picture);
            else {Chart.SetPixels32(map);Chart.Apply();}
            soilTexture=ground;
            if(course.Forest){
                floorMaterial=ScanMaterial(false);
                floorMaterial.mainTexture=ground;
                AddMesh(terrain,floorMaterial);return;
            }
            if(course.Terraces){
                floorMaterial=ScanMaterial(false);
                floorMaterial.mainTexture=ground;
                floorMaterial.SetFloat("_Town",1);
                floorMaterial.SetTexture("_Dust",Masonry(false));
                AddMesh(terrain,floorMaterial);return;
            }
            var floor=Keep(new Material(lit));floor.mainTexture=ground;floor.SetFloat("_Smoothness",0);floor.SetTexture("_DetailAlbedoMap",Resources.Load<Texture2D>("Earth"));
            floor.SetTextureScale("_DetailAlbedoMap",Vector2.one*(course.Size/7f));
            floor.EnableKeyword("_DETAIL_MULX2");
            floorMaterial=floor;AddMesh(terrain,floor);
        }

        void DownhillMarks(Color32[] map){
            var brown=RGB(186,119,60);
            double step=(double)course.Size/pixels;
            int marks=0;
            for(int y=30;y<pixels-24;y+=54)for(int x=30;x<pixels-24;x+=54){
                int best=-1;
                double score=0,dx=0,dz=0;
                for(int j=y-17;j<=y+17;j++)for(int i=x-17;i<=x+17;i++){
                    var ink=map[j*pixels+i];if(ink.r!=brown.r||ink.g!=brown.g||ink.b!=brown.b)continue;
                    double u=(i+.5)*step,v=(j+.5)*step;
                    double a=course.Elevation(new Point(u-2,v))-course.Elevation(new Point(u+2,v));
                    double b=course.Elevation(new Point(u,v-2))-course.Elevation(new Point(u,v+2));
                    double slope=System.Math.Sqrt(a*a+b*b);
                    if(slope<.22||slope>1.35||slope<=score)continue;
                    if(course.OnRoad(new Point(u,v),8))continue;
                    dx=a/slope;dz=b/slope;score=slope;best=j*pixels+i;
                }
                if(best<0)continue;
                int startX=best%pixels,startY=best/pixels;
                double h=course.Elevation(new Point((startX+.5)*step,(startY+.5)*step));
                int endX=startX+(int)System.Math.Round(dx*5),endY=startY+(int)System.Math.Round(dz*5);
                if(course.Elevation(new Point((endX+.5)*step,(endY+.5)*step))>=h)continue;
                for(int t=1;t<=10;t++){
                    int i=startX+(int)System.Math.Round(dx*t*.5),j=startY+(int)System.Math.Round(dz*t*.5);
                    map[j*pixels+i]=brown;
                }
                marks++;
            }
            if(course.Rugged)Debug.Log("Downhill marks "+marks);
        }
        Material ScanMaterial(bool stone){
            var mat=Keep(new Material(Resources.Load<Shader>("ScannedGround")));
            mat.SetFloat("_Size",course.Size);
            mat.SetFloat("_Stone",stone?1:0);
            string[] names={"_Duff","_Dust","_Grass"};
            string[] ids={stone?"boulder_01":"forest_floor","forest_ground_04","grass_path_2"};
            for(int i=0;i<(stone?1:3);i++){
                string suffix=stone?"_1k":"";
                mat.SetTexture(names[i],Resources.Load<Texture2D>(ids[i]+"_diff"+suffix));
                mat.SetTexture(names[i]+"N",Resources.Load<Texture2D>(ids[i]+"_nor_gl"+suffix));
            }
            return mat;
        }
        Mesh FoliageMesh(bool tree=false){
            var m=Keep(new Mesh());
            var verts=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            for(int i=0;i<2;i++){
                var a=Quaternion.Euler(0,i*90,0)*Vector3.right*.5f;
                int j=verts.Count;
                verts.Add(-a);verts.Add(-a+Vector3.up);verts.Add(a+Vector3.up);verts.Add(a);
                uv.Add(Vector2.zero);uv.Add(Vector2.up);uv.Add(Vector2.one);uv.Add(Vector2.right);
                triangles.AddRange(new[]{j,j+1,j+2,j,j+2,j+3});
            }
            if(tree){
                // Bend complete foliage panels out from the trunk, preserving alpha edges.
                for(int i=0;i<4;i++){
                    var rot=Quaternion.Euler(0,45+i*90,0);
                    var side=rot*Vector3.right*.39f;
                    var outward=rot*Vector3.forward;
                    for(int row=0;row<=5;row++){
                        float v=row*.2f;
                        var center=Vector3.up*v*(.91f+.02f*i)+outward*(v<.3f?0:.14f*Mathf.Sin((v-.3f)*4.48f));
                        int j=verts.Count;
                        verts.Add(center-side);verts.Add(center+side);
                        uv.Add(new Vector2(0,v));uv.Add(new Vector2(1,v));
                        if(row>0)triangles.AddRange(new[]{j-2,j,j+1,j-2,j+1,j-1});
                    }
                }
            }
            m.SetVertices(verts);m.SetUVs(0,uv);m.SetTriangles(triangles,0);
            var normals=new Vector3[verts.Count];for(int i=0;i<verts.Count;i++)normals[i]=tree?(Vector3.up+verts[i]*1.3f).normalized:Vector3.up;
            m.normals=normals;return m;
        }
        Mesh Timber(bool fir=false){
            var vertices=new List<Vector3>();
            var faces=new List<int>();
            var barkUV=new List<Vector2>();
            System.Action<Vector3,Vector3,float,float,int> stem=(a,b,r,t,n)=>{
                int offset=vertices.Count;
                var axis=(b-a).normalized;
                var side=Vector3.Cross(axis,Vector3.forward).normalized;
                var up=Vector3.Cross(axis,side);
                for(int i=0;i<=n;i++){
                    float angle=2*Mathf.PI*i/n;
                    var d=side*Mathf.Cos(angle)+up*Mathf.Sin(angle);
                    vertices.Add(a+r*d);vertices.Add(b+t*d);
                    barkUV.Add(new Vector2((float)i/n,0));
                    barkUV.Add(new Vector2((float)i/n,(b-a).magnitude*5));
                    if(i==n)break;
                    int j=offset+i*2,k=j+2;
                    faces.AddRange(new[]{j,k,j+1,k,k+1,j+1});
                }
            };
            stem(Vector3.down*.03f,Vector3.up*(fir?.88f:.71f),.015f,.004f,7);
            for(int i=0;i<4;i++){
                var d=Quaternion.Euler(0,137*i,0)*Vector3.right;
                stem(Vector3.up*.021f,d*.052f-Vector3.up*.016f,.009f,.001f,4);
                if(fir)continue;
                var fork=Vector3.up*(.24f+.071f*i);
                stem(fork,fork+d*.105f+Vector3.up*.126f,.007f,.001f,4);
            }
            var m=Keep(new Mesh());m.SetVertices(vertices);m.SetUVs(0,barkUV);m.SetTriangles(faces,0);m.RecalculateNormals();return m;
        }
        // Four orthographic views baked from the CC0 Fir Tree 01 branch meshes.
        // Each half bends down and twists around the trunk toward its tips.
        Mesh Conifer(int form){
            var mesh=Keep(new Mesh());
            var verts=new List<Vector3>();var uv=new List<Vector2>();
            var normals=new List<Vector3>();var triangles=new List<int>();
            float lower=.16f+form*.083f;
            for(int panel=0;panel<4;panel++){
                int view=(panel+form)%4;
                for(int row=0;row<=8;row++){
                    float v=row/8f;
                    var turn=Quaternion.Euler(0,90*panel+form*9+panel*6+Mathf.Sin(v*6+panel)*2,0);
                    var across=turn*Vector3.right;var front=turn*Vector3.forward;
                    for(int col=0;col<=4;col++){
                        float x=(col-2)*.5f;
                        float bend=Mathf.Abs(x)*(1-v*.7f);
                        float y=Mathf.Lerp(lower,1-.032f*panel,v)-bend*(.054f+.019f*panel);
                        float spread=.012f+.062f*Mathf.Sin(v*Mathf.PI);
                        var radial=across*x*.52f+front*(spread-bend*.055f);
                        int k=verts.Count;
                        verts.Add(Vector3.up*y+radial);
                        normals.Add((Vector3.up+radial*.29f).normalized);
                        uv.Add(new Vector2((view%2+.004f+col*.248f)*.5f,(1-view/2+.004f+v*.992f)*.5f));
                        if(row>0&&col>0)triangles.AddRange(new[]{k-6,k-1,k,k-6,k,k-5});
                    }
                }
            }
            mesh.SetVertices(verts);mesh.SetNormals(normals);mesh.SetUVs(0,uv);
            mesh.SetTriangles(triangles,0);return mesh;
        }
        // Atlas rows 0..2 are depth slices on Z, X and Y. Row 3 holds the distant views.
        Mesh BroadCrown(bool near){
            var v=new List<Vector3>();var uv=new List<Vector2>();
            var normals=new List<Vector3>();var tris=new List<int>();
            for(int axis=near?0:3;axis<(near?3:4);axis++)for(int col=0;col<4;col++){
                int start=v.Count;
                for(int corner=0;corner<4;corner++){
                    float u=corner==0||corner==3?0:1,t=corner<2?0:1;
                    float a=(u-.5f)*512,b=(t-.5f)*512,d=col-1.5f;
                    Vector3 p;
                    if(axis==0)p=new Vector3(a/150,b/150,d*1.14f);
                    else if(axis==1)p=new Vector3(d*.8f,b/150,a/108);
                    else if(axis==2)p=new Vector3(a/150,d*.8f,b/108);
                    else p=Quaternion.Euler(0,-45*col,0)*new Vector3(a/78,(t*512-8)/109,0);
                    if(near)p+=new Vector3(-.15f,3,.75f);
                    v.Add(p);uv.Add(new Vector2((col+u)*.25f,(3-axis+t)*.25f));
                    normals.Add((Vector3.up*3+new Vector3(p.x,0,p.z-.75f)).normalized);
                }
                tris.AddRange(new[]{start,start+1,start+2,start,start+2,start+3});
            }
            var m=Keep(new Mesh());m.SetVertices(v);m.SetNormals(normals);m.SetUVs(0,uv);m.SetTriangles(tris,0);
            return m;
        }
        Renderer TreePart(Transform parent,Mesh mesh,Material mat,string label){
            var part=new GameObject(label);part.transform.SetParent(parent,false);
            part.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=part.AddComponent<MeshRenderer>();renderer.sharedMaterial=mat;
            return renderer;
        }
        GameObject BroadTemplate(Material leaves){
            var tree=new GameObject("Broadleaf");tree.transform.SetParent(root,false);
            var bark=Keep(new Material(lit));bark.mainTexture=Resources.Load<Texture2D>("BroadTrunk");
            var twig=Keep(new Material(lit));twig.mainTexture=Resources.Load<Texture2D>("BroadBranch");
            bark.SetFloat("_Smoothness",.07f);twig.SetFloat("_Smoothness",.07f);
            var trunk=TreePart(tree.transform,Resources.Load<GameObject>("BroadTrunk").GetComponentInChildren<MeshFilter>().sharedMesh,bark,"Trunk");
            var branch=TreePart(tree.transform,Resources.Load<GameObject>("BroadBranch").GetComponentInChildren<MeshFilter>().sharedMesh,twig,"Boughs");
            var foliage=TreePart(tree.transform,BroadCrown(true),leaves,"Leaves");
            var distant=TreePart(tree.transform,BroadCrown(false),leaves,"Distant");
            var lod=tree.AddComponent<LODGroup>();
            lod.SetLODs(new[]{new LOD(.46f,new[]{trunk,branch,foliage}),new LOD(.008f,new[]{distant})});
            lod.localReferencePoint=Vector3.up*2.2f;lod.size=4.6f;
            tree.SetActive(false);return tree;
        }
        Material needles;
        public Transform ExampleFir {get;private set;}
        Mesh NeedleLayers(){
            var v=new List<Vector3>();var uv=new List<Vector2>();
            var normals=new List<Vector3>();var tris=new List<int>();
            for(int i=0;i<16;i++){
                int start=v.Count;
                for(int corner=0;corner<4;corner++){
                    float u=corner==0||corner==3?0:1,t=corner<2?0:1;
                    float x=(u-.5f)*512/70,y=12.3f+(t-.5f)*512/37,d=(i%4-1.5f)*1.75f;
                    var p=i<4?new Vector3(x,y,d):i<8?new Vector3(d,y,x):
                        new Vector3(x,12.3f+(i-11.5f)*1.72f,(t-.5f)*512/70);
                    v.Add(p);uv.Add(new Vector2((i%4+u)*.25f,(3-i/4+t)*.25f));
                    normals.Add(new Vector3(p.x,5,p.z).normalized);
                }
                tris.AddRange(new[]{start,start+1,start+2,start,start+2,start+3});
            }
            var mesh=Keep(new Mesh());mesh.SetVertices(v);mesh.SetNormals(normals);
            mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);return mesh;
        }
        GameObject FirTemplate(Mesh layers,Mesh far,Material bark){
            var tree=new GameObject("Fir crown");tree.transform.SetParent(root,false);
            var branch=TreePart(tree.transform,Resources.Load<GameObject>("SpruceBranch").GetComponentInChildren<MeshFilter>().sharedMesh,bark,"Branches");
            var close=TreePart(tree.transform,layers,needles,"Needles");
            var distant=TreePart(tree.transform,far,foliage[0],"Distant");
            distant.transform.localScale=new Vector3(15,18.8f,15);
            var lod=tree.AddComponent<LODGroup>();
            lod.SetLODs(new[]{new LOD(.54f,new[]{branch,close}),new LOD(.008f,new[]{distant})});
            lod.localReferencePoint=Vector3.up*10;lod.size=18.8f;
            tree.SetActive(false);return tree;
        }
        public Transform ExampleTree {get;private set;}
        void Populate(){
            var firStem=Timber(true);
            var firBark=Paint(RGB(218,215,203));firBark.mainTexture=Resources.Load<Texture2D>("FirBark");
            var pale=Paint(RGB(217,215,200));
            pale.mainTexture=BarkGrain(true);
            Mesh boulder=null,nearRock=null;Material rock=null;
            if(course.Forest&&!course.Imported){
                var scan=Resources.Load<GameObject>("BoulderScan");
                boulder=scan.GetComponentInChildren<MeshFilter>().sharedMesh;
                rock=ScanMaterial(true);
                nearRock=Resources.Load<GameObject>("BoulderNear").GetComponentInChildren<MeshFilter>().sharedMesh;
            }
            var grass=FoliageMesh();
            var firs=new[]{Conifer(0),Conifer(1),Conifer(2),Conifer(3)};
            var leaves=foliage;
            for(int i=0;i<4;i++){
                var source=Resources.Load<Material>("Cutout");var mat=Keep(source?new Material(source):new Material(lit));leaves[i]=mat;
                if(i==0)mat.color=RGB(115,152,138);
                if(i==1)mat.color=RGB(180,181,163);
                mat.mainTexture=i==0?Resources.Load<Texture2D>("FirViews"):i==1?Resources.Load<Texture2D>("BroadViews"):i==3?Shrub():Resources.Load<Texture2D>("Flora"+i);
                mat.SetFloat("_Cull",0);mat.SetFloat("_AlphaClip",1);
                mat.SetFloat("_Cutoff",.42f);mat.SetFloat("_Smoothness",0);
                mat.SetOverrideTag("RenderType","TransparentCutout");
                mat.EnableKeyword("_ALPHATEST_ON");mat.renderQueue=2450;
            }
            var broad=BroadTemplate(leaves[1]);
            var birch=Object.Instantiate(broad,root,false);
            birch.name="Birch";
            birch.transform.Find("Trunk").GetComponent<Renderer>().sharedMaterial=pale;
            needles=Keep(new Material(leaves[0]));
            needles.mainTexture=Resources.Load<Texture2D>("SpruceNeedles");
            needles.SetFloat("_Cutoff",.32f);
            var layers=NeedleLayers();
            var evergreens=new GameObject[4];
            for(int f=0;f<4;f++)evergreens[f]=FirTemplate(layers,firs[f],firBark);
            var walls=new[]{RGB(193,133,102),RGB(209,199,179),RGB(157,171,168),RGB(226,192,137)};
            if(course.Terraces)OldTown();
            foreach(var b in course.Obstacles){
                var pos=World(new Point(b.X,b.Z));
                float h=(float)b.H,w=(float)b.W,d=(float)b.D;
                if(course.Imported){
                    Stamp(cube,RGB(165,153,139),pos+Vector3.up*h*.5f,new Vector3(w,h,d));continue;
                }
                if(course.Forest){
                    RootShadow(new Point(b.X,b.Z),w*.92f);
                    var stone=new GameObject("Boulder");
                    stone.transform.SetParent(root,false);
                    stone.transform.SetPositionAndRotation(pos+Vector3.up*h*.33f,Quaternion.Euler(0,(float)(b.X*17+b.Z)%360,0));
                    stone.transform.localScale=new Vector3(w,h*1.24f,d);
                    var group=stone.AddComponent<LODGroup>();
                    var levels=new LOD[2];
                    for(int level=0;level<2;level++){
                        var child=new GameObject(level==0?"Scan":"Distant");
                        child.transform.SetParent(stone.transform,false);
                        child.AddComponent<MeshFilter>().sharedMesh=level==0?nearRock:boulder;
                        var renderer=child.AddComponent<MeshRenderer>();
                        renderer.sharedMaterial=level==0?rock:Paint(RGB(123,112,98));
                        levels[level]=new LOD(level==0?.14f:0f,new Renderer[]{renderer});
                    }
                    group.SetLODs(levels);group.RecalculateBounds();
                    continue;
                }
                if(course.Terraces&&b.H<5)continue;
                if(course.Terraces)Facade(pos,w,h,d);
                else Stamp(cube,walls[(int)(b.X+b.Z+b.H)%4],pos+Vector3.up*h/2,new Vector3(w,h,d));
                Stamp(cube,RGB(65,72,77),pos+Vector3.up*h,new Vector3(w+.6f,.55f,d+.6f));
                Stamp(cube,RGB(93,92,87),pos+Vector3.up*.3f,new Vector3(w+.24f,.6f,d+.24f));
                for(float floor=3.45f;floor<h-.3f;floor+=3)
                    Stamp(cube,RGB(225,219,200),pos+Vector3.up*floor,new Vector3(w+.31f,.18f,d+.31f));
                for(int side=-1;side<=1;side+=2)
                    for(int axis=0;axis<2;axis++){
                        float span=axis==0?w:d,depth=axis==0?d:w;
                        int bays=(int)(span/4);
                        for(int bay=0;bay<bays;bay++)
                            for(float y=2;y<h-1;y+=3){
                                float u=(bay+.5f)*span/bays-span/2;
                                bool door=y==2&&bay==bays/2&&(!course.Terraces||axis==0);
                                var normal=axis==0?Vector3.forward:Vector3.right;
                                var face=pos+normal*side*depth*.5f+(axis==0?Vector3.right:Vector3.forward)*u+Vector3.up*(door?1.38f:y);
                                var frame=axis==0?new Vector3(2.28f,1.86f,.24f):new Vector3(.24f,1.86f,2.28f);
                                if(door)frame.y=2.76f;
                                Stamp(cube,RGB(229,224,208),face,frame);
                                var glass=frame*.88f;
                                Stamp(cube,door?RGB(46,57,62):(bay+(int)y)%3==0?RGB(89,120,135):RGB(58,83,98),face+normal*side*.09f,glass);
                                if(axis==0)glass.x=.075f;else glass.z=.075f;
                                Stamp(cube,RGB(220,215,201),face+normal*side*.16f,glass);
                                if(door)Stamp(cube,RGB(61,74,79),face+Vector3.up*1.48f+normal*side*.55f,axis==0?new Vector3(3,.19f,1.4f):new Vector3(1.4f,.19f,3));
                            }
                    }
            }
            int sectors=course.Imported?Mathf.Clamp(course.Size/120,2,13):course.Forest?10:4;
            for(int i=0;i<sectors;i++)for(int j=0;j<sectors;j++){
                for(int k=0;k<(course.Forest?(course.Style==0?135:215):45);k++){
                    var p=new Point((i+random.NextDouble())*course.Size/sectors,(j+random.NextDouble())*course.Size/sectors);
                    if(course.Terraces&&(course.RoadKind(p)!=0||System.Math.Abs(p.X-50-100*System.Math.Round((p.X-50)/100))<7||!course.Park(p)))continue;
                    if(course.NearControl(p,6)||course.OnRoad(p,course.Forest?3:7)||course.Blocked(p,2))continue;

                    int zone=course.Cover(p);
                    if(zone==0||zone==1&&!course.Park(p)&&course.Style!=0&&random.Next(100)<48)continue;
                    int kind=random.Next(100);kind=kind<53?0:kind<79?1:2;
                    if(course.Park(p))kind=1+kind%2;
                    float h=random.Next(75,181)*.1f;var pos=World(p);
                    float yaw=random.Next(90);

                    course.RegisterStem(p,kind==1?h*.022:h*.015);
                    RootShadow(p,1.3f+h*.14f);
                    float width=h*(kind==0?.43f:.68f)+h*.19f*Mathf.Repeat(yaw*.618f,1);
                    CrownShade(p,width*.66f);
                    if(kind!=0){
                        var tree=Object.Instantiate(kind==1?broad:birch,root,false);
                        tree.transform.SetPositionAndRotation(pos-Vector3.up*.11f,Quaternion.Euler(0,yaw*4,0));
                        float radius=width*(kind==1?.195f:.143f);
                        tree.transform.localScale=new Vector3(radius,h*.19f,radius);
                        tree.SetActive(true);
                        if(kind==1&&(!ExampleTree||Vector3.SqrMagnitude(pos-World(course.Controls[0]))<Vector3.SqrMagnitude(ExampleTree.position-World(course.Controls[0]))))ExampleTree=tree.transform;
                    }else{
                        Stamp(firStem,firBark,pos,Vector3.one*h,yaw*4);
                            var fir=Object.Instantiate(evergreens[(int)(p.X*37+p.Z*71)%4],root,false);
                            fir.transform.SetPositionAndRotation(pos,Quaternion.Euler(0,yaw*4,0));
                            fir.transform.localScale=new Vector3(width/15,h/18.8f,width/15);
                            fir.SetActive(true);
                            var start=World(course.Controls[0]);
                            if(!ExampleFir||(pos-start).sqrMagnitude<(ExampleFir.position-start).sqrMagnitude)ExampleFir=fir.transform;
                    }
                    if(course.Forest){
                        for(int g=0;g<(zone==3?6:3);g++){
                            var q=new Point(p.X+random.Next(-5,6),p.Z+random.Next(-5,6));
                            if(course.OnRoad(q,2)||course.NearControl(q,3))continue;
                            float height=random.Next(22,79)*.01f*(zone==3?2.45f:zone==2?1.6f:1);
                            int turn=random.Next(90);
                            if(course.Imported||zone==1)Stamp(grass,leaves[3],World(q)-Vector3.up*.08f,new Vector3(zone>1?2.3f:1.3f,height,zone>1?2.3f:1.3f),turn);
                        }
                    }
                }
                Flush();
            }
            if(course.Forest&&!course.Imported){
                Deadwood();
                RoughGround(rock,leaves[1],firBark);
            }
            var white=FlagHalf(true);
            var orange=FlagHalf(false);
            var pole=Primitive(PrimitiveType.Cylinder);
            for(int i=1;i<course.Controls.Length;i++){
                var pos=World(course.Controls[i]);
                if(i==course.Controls.Length-1&&course.Separate){
                    for(int side=-1;side<=1;side+=2)
                        Stamp(pole,RGB(56,58,56),pos+new Vector3(side*2.35f,1.53f,0),new Vector3(.105f,1.85f,.105f));
                    for(int x=0;x<16;x++)for(int y=0;y<2;y++)
                        Stamp(cube,(x+y)%2==0?Color.white:(Color)RGB(28,36,39),pos+new Vector3((x-7.5f)*.30f,2.96f+y*.30f,0),new Vector3(.301f,.301f,.08f));
                }
                Stamp(pole,RGB(56,58,56),pos+Vector3.up*.71f,new Vector3(.038f,.75f,.038f));
                Stamp(white,Color.white,pos,Vector3.one);
                Stamp(orange,RGB(255,108,5),pos,Vector3.one);
                Stamp(cube,RGB(41,43,47),pos+Vector3.up*1.48f,new Vector3(.26f,.09f,.16f));
                Stamp(cube,RGB(219,42,18),pos+Vector3.up*1.54f,new Vector3(.24f,.048f,.15f));
                Stamp(pole,Color.black,pos+Vector3.up*1.568f,new Vector3(.065f,.005f,.065f));
            }
        }
        // Three open cloth panels with a white upper-left triangle viewed from outside.
        Mesh FlagHalf(bool white){
            const float side=.49f;
            var mesh=Keep(new Mesh());
            var verts=new List<Vector3>();var indices=new List<int>();
            for(int i=0;i<3;i++){
                Vector3 a=Quaternion.Euler(0,120*i-60,0)*Vector3.forward*(side/Mathf.Sqrt(3))+Vector3.up*.82f;
                Vector3 b=Quaternion.Euler(0,120*i+60,0)*Vector3.forward*(side/Mathf.Sqrt(3))+Vector3.up*.82f;
                Vector3 c=b+Vector3.up*side,d=a+Vector3.up*side;
                int k=verts.Count;
                verts.AddRange(white?new[]{b,c,d}:new[]{a,b,d});
                indices.AddRange(new[]{k,k+1,k+2,k+2,k+1,k});
            }
            mesh.SetVertices(verts);mesh.SetTriangles(indices,0);
            var normals=new Vector3[9];
            for(int j=0;j<9;j++)normals[j]=(Quaternion.Euler(0,120*(j/3),0)*Vector3.forward+Vector3.up*1.6f).normalized;
            mesh.normals=normals;
            return mesh;
        }
    }
}
