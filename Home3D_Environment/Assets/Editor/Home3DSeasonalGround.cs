using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

public static partial class Home3DShowcaseBuilder {
 static void SeasonalGround(Transform parent){
    var land=Terrain.activeTerrain;
    var seed=new System.Random(7123);
    float Next()=>(float)seed.NextDouble();
    string path=NaturalDir+"Leaf fall.mat";
    var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
    if(!mat){mat=new Material(Shader.Find("Home/LeafFall"));AssetDatabase.CreateAsset(mat,path);}
    var v=new List<Vector3>();var tri=new List<int>();var tags=new List<Vector4>();var colors=new List<Color32>();var uv=new List<Vector2>();
    int fallen=0;
    void Leaf(Vector3 foot,float scale,float yaw,float kind,float height){
        var forward=Rad(yaw);var side=Vector3.Cross(forward,U);
        float random=Next(),curl=Next()-.5f;
        Color color=kind==0?Color.Lerp(new Color(.554f,.131f,.025f),new Color(.974f,.682f,.193f),Next()):Color.Lerp(new Color(1,.532f,.576f),new Color(1,.906f,.821f),Next());
        for(int i=0;i<=6;i++)for(int j=-1;j<=1;j++){
            float f=i/6f;float w=kind==0?.32f:.53f;
            float width=w*Pow(Max(.001f,Sin(f*PI)),.744f)*(i%2==0?.84f:1);
            float up=.038f*Sin(PI*f)+.098f*Abs(j)*width+.115f*curl*j*f+.062f*Cos(f*PI*2);
            v.Add(foot+scale*(forward*(f-.5f)+side*(width*j)+U*up));
            colors.Add(color*(.78f+.22f*f));tags.Add(new Vector4(kind,random,height,yaw));uv.Add(new Vector2(j,f));
            int k=v.Count-1;
            if(j>-1&&i>0)tri.AddRange(new[]{k-4,k-1,k,k-4,k,k-3});
        }
        fallen++;
    }
    void Scatter(Vector3 center,float radius,int count,int kind){
        for(int k=0;k<count;k++){
            var p=center+Rad(Next()*6.283f)*radius*Sqrt(Next());
            if(Pond(p.x,p.z)<1.09f||p.x> -22.5f&&p.x<12.66f&&p.z>4.3f&&p.z<29.4f||p.x> -11.6f&&p.x<1.5f&&p.z> -2.1f&&p.z<6)continue;
            p.y=land.SampleHeight(p)+land.transform.position.y+.019f;
            if(Trail(p.x,p.z)<.85f||Abs(p.x-PathX(p.z))<.71f)continue;
            bool airborne=k%11==0;
            if(!airborne)p.y+=.014f+Next()*.024f;
            Leaf(p,(kind==0?.153f:.072f)*(.54f+.64f*Next()),Next()*6.283f,kind,airborne?(kind==0?3.1f:1.16f)+Next()*1.17f:0);
        }
    }
    foreach(var f in Object.FindObjectsByType<MeshRenderer>()){
        if(f.name!="Crown"||f.bounds.center.sqrMagnitude>2580)continue;
        Scatter(f.bounds.center,Clamp(f.bounds.extents.x*1.34f,3,7),176,0);
    }
    for(int i=0;i<10;i++){
        float z=-4.3f-1.46f*i;
        Scatter(new Vector3(PathX(z)+(i%2==0?-1:1)*1.39f,0,z),1.56f,55,0);
    }
    Scatter(new Vector3(-7,0,-3),2.92f,136,1);
    Scatter(new Vector3(-2.94f,0,-6),2.77f,91,1);
    Scatter(new Vector3(-14,0,3),2.66f,97,1);
    var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
    mesh.SetVertices(v);mesh.SetColors(colors);mesh.SetTriangles(tri,0);mesh.SetUVs(0,uv);mesh.SetUVs(1,tags);
    var b=mesh.bounds;b.Expand(10);mesh.bounds=b;
    var scatter=NaturalMesh(parent,mesh,mat,"Leaf litter");scatter.layer=12;
    scatter.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    Debug.Log("LEAF_FALL pieces="+fallen);
 }
}
