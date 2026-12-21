using UnityEngine;
using System.Collections.Generic;
namespace Azimut {
    public sealed partial class Landscape {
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
            if(pattern==1)for(int j=0;j<2;j++){
                float h=1.026f+j*.059f;
                Body(PrimitiveType.Cylinder,new Vector3(0,h,0),new Vector3((.38f-j*.012f)*width/.41f,.013f,.271f),accent);
            }
            Body(PrimitiveType.Cube,new Vector3(0,1.32f,-.142f),new Vector3(.193f,.124f,.009f),Color.white);
            for(int i=0;i<2;i++)Body(PrimitiveType.Cube,new Vector3(.056f-i*.035f,1.32f,-.149f),new Vector3(.014f,.081f,.005f),Color.black);
            Body(PrimitiveType.Cube,new Vector3(-.043f,1.32f,-.149f),new Vector3(.053f,.081f,.005f),Color.black);
            Body(PrimitiveType.Cube,new Vector3(-.043f,1.32f,-.153f),new Vector3(.025f,.055f,.005f),Color.white);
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
