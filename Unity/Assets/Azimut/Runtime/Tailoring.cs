using UnityEngine;
using System.Collections.Generic;
namespace Azimut {
    public sealed partial class Landscape {
        readonly Texture2D[] prints=new Texture2D[12];
        readonly Material[] shirts=new Material[12];
        public Material RacePrint(Mesh mesh,Color kit,Color accent,int pattern,int number,int slot=0){
            var jerseyPrint=prints[slot];var jerseyMaterial=shirts[slot];
            if(!jerseyPrint){
                jerseyPrint=prints[slot]=Keep(new Texture2D(256,320,TextureFormat.RGBA32,true));
                jerseyPrint.wrapMode=TextureWrapMode.Clamp;
                jerseyMaterial=shirts[slot]=Keep(new Material(lit));
                jerseyMaterial.mainTexture=jerseyPrint;
                jerseyMaterial.SetFloat("_Smoothness",.13f);
                var v=mesh.vertices;var uv=new Vector2[v.Length];
                for(int i=0;i<v.Length;i++)uv[i]=new Vector2(.5f+v[i].x/.44f,(v[i].y-.96f)/.6f);
                mesh.uv=uv;
            }
            Color navy=new Color(.054f,.095f,.16f);
            var pixels=new Color32[256*320];
            int[] digits={0x7b6f,0x2492,0x73e7,0x73cf,0x5bc9,0x79cf,0x79ef,0x7249,0x7bef,0x7bcf};
            for(int y=0;y<320;y++)for(int x=0;x<256;x++){
                float edge=Mathf.Abs(x-128);
                float seam=67+.16f*(y-120)+9*Mathf.Sin(y*.035f);
                Color c=kit;
                if(pattern!=0){
                    if(edge>seam)c=navy;
                    if(Mathf.Abs(edge-seam)<4)c=accent;
                    float line=y-edge*.45f;
                    if(line>210)c=accent;
                    if(line>223)c=navy;
                    if(pattern==1&&line>41&&line<70)c=accent;
                    if(pattern==2&&line>40&&line<104&&line%14<6)c=Color.Lerp(kit,accent,.65f);
                }
                if(y<18)c=navy;
                if(x>=60&&x<196&&y>=132&&y<222){
                    c=y>201||y<139?navy:Color.white;
                    if(y>=202&&y<207)c=kit;
                    int u=x-74,v=y-146;
                    if(u>=0&&u<108&&v>=0&&v<50&&u%36<30){
                        int d=u<36?1:u<72?number/10:number%10;
                        if((digits[d]&(1<<(14-((4-v/10)*3+(u%36)/10))))!=0)c=navy;
                    }
                    if(y>210&&y<218&&x>94&&x<162&&x%9<6)c=Color.white;
                }
                pixels[y*256+x]=c*(.96f+.035f*Mathf.Sin(x*.41f+y*.12f));
            }
            jerseyPrint.SetPixels32(pixels);jerseyPrint.Apply();return jerseyMaterial;
        }
        readonly Dictionary<string,Mesh> tailoring=new Dictionary<string,Mesh>();
        // Cross sections in local metres. The pivot stays at the anatomical joint.
        public Mesh Shape(string id,params Vector3[] sections){
            Mesh known;
            if(tailoring.TryGetValue(id,out known))return known;
            const int around=20;
            var v=new List<Vector3>();var triangles=new List<int>();
            for(int j=0;j<sections.Length;j++){
                var row=sections[j];
                for(int i=0;i<around;i++){
                    float a=2*Mathf.PI*i/around;
                    v.Add(new Vector3(row.x*Mathf.Cos(a),row.y,row.z*Mathf.Sin(a)));
                    if(j==0)continue;
                    int l=(j-1)*around+i,r=(j-1)*around+(i+1)%around;
                    triangles.AddRange(new[]{l,l+around,r,r,l+around,r+around});
                }
            }
            var m=Keep(new Mesh());m.SetVertices(v);m.SetTriangles(triangles,0);m.RecalculateNormals();
            tailoring.Add(id,m);return m;
        }
    }
    public sealed partial class Game {
        Transform Garment(string id,Vector3 position,Color color,params Vector3[] sections){
            var o=new GameObject(id);o.transform.SetParent(athlete,false);o.transform.localPosition=position;
            o.AddComponent<MeshFilter>().sharedMesh=land.Shape(id,sections);
            o.AddComponent<MeshRenderer>().sharedMaterial=land.Paint(color);
            return o.transform;
        }
        void Shirt(float width,Color kit,Color accent,int pattern){
            var torso=Garment("Jersey",Vector3.zero,kit,new Vector3(0,.965f,0),new Vector3(.186f,.98f,.127f),
                new Vector3(.184f,1.055f,.132f),new Vector3(.156f,1.15f,.118f),new Vector3(.17f,1.25f,.131f),
                new Vector3(.192f,1.37f,.143f),new Vector3(.208f,1.465f,.126f),new Vector3(.18f,1.507f,.106f),
                new Vector3(.091f,1.55f,.09f),new Vector3(0,1.552f,0));
            torso.localScale=new Vector3(width/.41f,1,1);
            Body(PrimitiveType.Cylinder,new Vector3(0,1.552f,0),new Vector3(.166f,.016f,.169f),accent);
            torso.GetComponent<Renderer>().sharedMaterial=land.RacePrint(torso.GetComponent<MeshFilter>().sharedMesh,kit,accent,pattern,runner+1);
            Body(PrimitiveType.Cylinder,new Vector3(0,.989f,0),new Vector3(.384f*width/.41f,.021f,.27f),cloth[4]);
            Body(PrimitiveType.Cube,new Vector3(0,.987f,-.139f),new Vector3(.16f,.059f,.033f),cloth[4]);
            Body(PrimitiveType.Cube,new Vector3(0,.999f,-.158f),new Vector3(.137f,.006f,.004f),accent);
        }
        Transform upper,tail;
        void Hairstyle(int cut,Color hair,Color kit,Color accent){
            tail=null;
            Body(PrimitiveType.Sphere,new Vector3(0,1.724f,-.038f),new Vector3(.232f,.252f,.221f),hair);
            Body(PrimitiveType.Cylinder,new Vector3(0,1.737f,-.012f),new Vector3(.242f,.023f,.27f),kit);
            Body(PrimitiveType.Cylinder,new Vector3(0,1.753f,-.012f),new Vector3(.244f,.004f,.272f),accent);
            for(int i=-5;i<=5;i++){
                float t=i*.18f;
                var lockOfHair=Body(PrimitiveType.Sphere,new Vector3(t*.079f,1.791f-.033f*t*t,-.03f),
                    new Vector3(.069f,.113f,.184f),Color.Lerp(hair,Color.black,.13f*(i%2==0?1:0)));
                lockOfHair.localRotation=Quaternion.Euler(-16,-t*27,0);
            }
            if(cut==1)return;
            var tie=new Vector3(0,cut==0?1.755f:1.799f,-.114f);
            Body(PrimitiveType.Sphere,tie,new Vector3(.098f,.09f,.092f),accent);
            tail=new GameObject("Hair tie").transform;tail.SetParent(athlete,false);tail.localPosition=tie;
            for(int i=-3;i<=3;i++){
                var strand=Body(PrimitiveType.Sphere,tie+new Vector3(i*.012f,cut==0?-.098f:.014f,cut==0?-.055f:-.036f),
                    new Vector3(.066f,cut==0?.282f-.013f*Mathf.Abs(i):.124f,.094f),Color.Lerp(hair,Color.black,(i+3)*.035f));
                strand.localRotation=Quaternion.Euler(cut==0?21:40,i*12,i*3);
                strand.SetParent(tail,true);
            }
        }
        Transform Limb(Vector3 pivot,float length,float width,Color color){
            var joint=new GameObject("Joint").transform;
            joint.SetParent(athlete,false);joint.localPosition=pivot;
            float radius=width*.5f;
            bool lower=length<.30f||length>.4f&&length<.43f;
            var part=Garment("Limb"+length,pivot,color,
                new Vector3(0,-length-radius*.65f,0),
                new Vector3(radius*.69f,-length,radius*.81f),
                new Vector3(radius*(lower?.64f:.84f),-length*.79f,radius*.82f),
                new Vector3(radius*1.04f,-length*.37f,radius*1.16f),
                new Vector3(radius*(lower?.91f:1.08f),0,radius),
                new Vector3(0,radius*.75f,0));
            part.SetParent(joint,true);return joint;
        }
    }
}
