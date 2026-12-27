using UnityEngine;
using UnityEditor;
using System.Linq;
using System.Collections.Generic;
using static UnityEngine.Mathf;
public static partial class Home3DShowcaseBuilder {
 static Mesh DownPillow(int variant){
    const int w=64,h=44;
    var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();
    for(int side=0;side<2;side++)
    for(int j=0;j<=h;j++)for(int i=0;i<=w;i++){
        float x=i*2f/w-1,z=j*2f/h-1;
        float r=Min(1-Abs(x),1-Abs(z));
        float tension=Pow(Max(0,(1-x*x)*(1-z*z)),.48f);
        float crease=Sin(29*x+variant+6*z)*Cos(18*z+variant)+.39f*Sin(62*z+4*x);
        float height=.144f*tension+.014f*crease*tension*Exp(-3*r);
        height-=.017f*Exp(-Pow((r-.061f)*38,2))*Clamp01(r*45);
        float px=x*(.411f-.035f*z*z+.007f*Sin(13*z+variant));
        float pz=z*(.292f-.022f*x*x+.007f*Sin(18*x+variant));
        v.Add(new Vector3(px,(side==0?height:-height)+.018f*Sin(4*x+variant)*z+.008f*crease*(1-tension),pz));
        uv.Add(new Vector2(px,pz)*1.83f);
        int k=v.Count-1;
        if(i*j>0)t.AddRange(side==0?new[]{k-w-2,k-1,k,k-w-2,k,k-w-1}:new[]{k-w-2,k,k-1,k-w-2,k-w-1,k});
    }
    var mesh=new Mesh();mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateTangents();return mesh;
 }
 static void Bedding(Transform root){
    var room=GameObject.Find("Cottage • bedroom");
    var cotton=Finish("rough_linen","Cloud flax",new Color(1.52f,1.36f,1.19f),.123f,.77f);
    var sage=Finish("poly_wool_herringbone","Moss coverlet",new Color(.746f,1.088f,.935f),.145f,.84f);
    var stripe=Finish("wool_boucle","Piped cotton",new Color(1.44f,1.315f,1.06f),.132f,.67f);
    foreach(var r in room.GetComponentsInChildren<MeshRenderer>()){
        if(r.name=="Flax"&&r.bounds.size.x<1&&r.bounds.center.z>27)r.enabled=false;
        if(r.name=="Saffron"&&r.bounds.size.y>.45f)r.sharedMaterial=sage;
    }
    for(int i=0;i<2;i++){
        var a=NaturalMesh(root,DownPillow(i+2),cotton,"Feather pillow "+i);
        a.transform.SetPositionAndRotation(new Vector3(-18.55f+.8f*i,3.401f,27.264f+.027f*i),Quaternion.Euler(-19+4*i,i==0?-5:4,i==0?3:-2));
    }
    var accent=NaturalMesh(root,DownPillow(6),stripe,"Breakfast cushion");
    accent.transform.SetPositionAndRotation(new Vector3(-18.205f,3.492f,27.013f),Quaternion.Euler(-52,6,-4));
    accent.transform.localScale=new Vector3(.79f,.695f,.609f);
    var old=GameObject.Find("Studio • tailored rooms");
    foreach(var f in old.GetComponentsInChildren<MeshFilter>()){
        bool runner=f.name=="Herringbone runner";
        if(!runner&&f.name!="Washed linen quilt")continue;
        f.GetComponent<MeshRenderer>().enabled=false;
        var mesh=Object.Instantiate(f.sharedMesh);
        var v=mesh.vertices;var uv=mesh.uv;
        for(int i=0;i<v.Length;i++){
            var st=uv[i]/(runner?2.95f:1.72f);
            float x=st.x,z=st.y;
            float top=Clamp01((.92f-Abs(x))/.173f)*Clamp01((z+1.14f)/.21f);
            float s=z+.18f*x+.036f*Sin(6*x);
            float roll=.062f*Exp(-Pow((s-.223f)*14,2))-.016f*Exp(-Pow((s-.125f)*26,2));
            float puff=.038f*PerlinNoise(x*3+7,z*4+3)+.017f*Sin(x*8+z*4)*Sin(z*6-2*x);
            float wrinkle=.006f*Sin(36*x+z*13+2*Sin(9*z))+.003f*Sin(52*z+7*x);
            v[i].y+=top*(puff+roll+wrinkle+.012f)+(1-top)*.018f*Sin(9*z+4*x);
            v[i].x+=Sign(x)*Max(0,Abs(x)-.85f)*(.095f+.041f*Sin(18*z+3*x));
            if(runner){v[i].z+=.021f*Sin(6*x)+.044f*x;v[i].y+=.018f;}
        }
        mesh.vertices=v;mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
        var g=NaturalMesh(root,mesh,runner?sage:cotton,runner?"Woven throw":"Down duvet");
        g.transform.SetPositionAndRotation(f.transform.position,f.transform.rotation);
        g.transform.localScale=f.transform.lossyScale;
        g.GetComponent<MeshRenderer>().sharedMaterials=new[]{runner?sage:cotton,stripe};
    }
 }
}
