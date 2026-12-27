using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
public static partial class Home3DShowcaseBuilder{
 static void GardenSpires(Transform parent){
    var terrain=Terrain.activeTerrain;
    var material=AssetDatabase.LoadAssetAtPath<Material>(MatDir+"/Flowers.mat");
    int stems=0;
    var rng=new System.Random(3382);
    float Next()=>(float)rng.NextDouble();
    var palette=new[]{new Color(.62f,.49f,.79f),new Color(.85f,.71f,.94f),new Color(.97f,.83f,.69f),new Color(.66f,.54f,.86f)};
    void Clump(float x,float z,float span,float depth,int index,bool across){
        var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        var p=new List<Vector3>();var tr=new List<int>();var colors=new List<Color>();var roots=new List<Vector4>();
        Vector4 anchor=Vector4.zero;
        void Add(Vector3 pt,Color color){p.Add(pt);colors.Add(color);roots.Add(anchor);}
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color shade){
            int i=p.Count;Add(a,shade*.77f);Add(b,shade*.81f);Add(c,shade);Add(d,shade);
            tr.AddRange(new[]{i,i+2,i+1,i,i+3,i+2});
        }
        for(int cl=0;cl<10;cl++){
            float along=(cl/9f-.5f)*span;var core=new Vector3(x,0,z)+(across?Vector3.right:Vector3.forward)*along;
            var hue=palette[(cl/3+index)%palette.Length];
            for(int k=0;k<6;k++){
                Vector3 at=core+Rad(Next()*6.28f)*Next()*depth;
                if(Pond(at.x,at.z)<1.1f||Abs(at.z-2)<1.36f||Trail(at.x,at.z)<1.55f||Abs(at.x-PathX(at.z))<1.32f)continue;
                at.y=terrain.SampleHeight(at)+terrain.transform.position.y-.025f;
                float h=.26f+.43f*Next()+.15f*Sin(cl*.35f);
                anchor=new Vector4(at.x,at.y,at.z,h);
                var green=new Color(.32f,.49f,.215f)*(.72f+.39f*Next());
                Vector3 bend=Rad(Next()*6.28f)*(.035f+.11f*Next());
                Vector3 Axis(float u)=>at+Vector3.up*(h*u)+bend*u*u;
                for(int j=0;j<5;j++){
                    float f=j*.2f;
                    var side=Rad(j*.4f)*.004f;
                    Quad(Axis(f)-side,Axis(f)+side,Axis(f+.2f)+side,Axis(f+.2f)-side,green);
                    var d=Rad(j*2.4f+k);
                    var origin=Axis(f*.48f);
                    var width=Vector3.Cross(d,Vector3.up)*.024f;
                    var mid=origin+d*.076f+Vector3.up*.073f;
                    var tip=mid+d*(.075f+Next()*.045f)-Vector3.up*.019f;
                    Quad(origin,mid-width,tip,mid+Vector3.up*.017f,green);
                    Quad(origin,mid+Vector3.up*.017f,tip,mid+width,green);
                }
                int count=13+(int)(10*Next());
                for(int j=0;j<count;j++){
                    float u=j/(float)count;
                    Vector3 a=Axis(.61f+.39f*u);
                    Vector3 d=Rad(j*2.39996f+k);
                    float radius=(1-.66f*u)*(.029f+Next()*.012f);
                    var wing=Vector3.Cross(d,Vector3.up)*radius*.55f;
                    var lip=a+d*radius+Vector3.up*radius*.21f;
                    var tip=a+d*radius*.58f+Vector3.up*radius*1.22f;
                    var color=Color.Lerp(hue,Color.white,u*.37f)*(.92f+.08f*Next());
                    Quad(a,lip-wing,tip,lip+wing,color);
                    Quad(a,lip+wing,lip+Vector3.up*.009f,lip-wing,color*.92f);
                }
                stems++;
            }
        }
        if(p.Count==0)return;
        mesh.SetVertices(p);mesh.SetUVs(1,roots);mesh.SetColors(colors);mesh.SetTriangles(tr,0);
        mesh.RecalculateNormals();var b=mesh.bounds;b.Expand(.68f);mesh.bounds=b;
        var bed=NaturalMesh(parent,mesh,material,"Lupine drift "+index);bed.layer=12;
        var lod=bed.AddComponent<LODGroup>();
        lod.SetLODs(new[]{new LOD(.105f,new Renderer[]{bed.GetComponent<Renderer>()})});lod.RecalculateBounds();
    }
    GardenBorders(parent);Clump(-8.34f,-3.152f,4.52f,.33f,0,true);Clump(-21.14f,4.51f,1.3f,.48f,1,true);
    Clump(-22.94f,11.64f,9.3f,.58f,2,false);Clump(13.32f,15.6f,5.1f,.61f,3,false);
    Clump(-2.31f,-7.1f,4.33f,.47f,4,false);Clump(1.55f,-9.86f,5.3f,.52f,5,false);
    Clump(-12.35f,30.28f,7.64f,.71f,6,true);Clump(-1.6f,30.69f,5.92f,.61f,7,true);
    Debug.Log("NATURAL spires="+stems);
 }
}


