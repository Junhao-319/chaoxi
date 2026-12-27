using UnityEngine;
using UnityEditor;
using System.Linq;
using static UnityEngine.Mathf;
public static partial class Home3DShowcaseBuilder {
 static void ReflectedLight(Transform root){
    const int nx=258,ny=42,nz=174;
    const float res=7.5f;
    var origin=new Vector3(-22.2f,2.5f,5.8f);
    var grid=new Color[nx*ny*nz];
    // Separate the two wall axes to ignore the receiving wall's own footprint.
    void Stamp(Bounds b,float radius,int channel,float power){
        var lo=(b.min-origin-Vector3.one*radius)*res;
        var hi=(b.max-origin+Vector3.one*radius)*res;
        for(int z=Max(0,(int)lo.z);z<Min(nz,CeilToInt(hi.z));z++)
        for(int y=Max(0,(int)lo.y);y<Min(ny,CeilToInt(hi.y));y++)
        for(int x=Max(0,(int)lo.x);x<Min(nx,CeilToInt(hi.x));x++){
            Vector3 p=origin+new Vector3(x+.5f,y+.5f,z+.5f)/res;
            float u=1-Clamp01(Sqrt(b.SqrDistance(p))/radius);
            if(u<=0)continue;
            int k=x+nx*(y+ny*z);
            float weight=u*u*power;
            if(channel<0){
                grid[k].r=Max(grid[k].r,weight);grid[k].g=Max(grid[k].g,weight);
            }else if(channel<2)grid[k][channel]=Max(grid[k][channel],weight);
            else grid[k][channel]=Clamp01(grid[k][channel]+weight);
        }
    }
    Physics.SyncTransforms();
    int objects=0;
    foreach(var c in Object.FindObjectsByType<BoxCollider>()){
        if(c.gameObject.layer!=9||c.isTrigger||!c.enabled)continue;
        var b=c.bounds;
        if(b.max.y<2.85f||b.min.y>7.7f)continue;
        if(c.name=="Wall"){
            Stamp(b,1.22f,b.size.x<b.size.z?0:1,.65f);continue;
        }
        if(c.name=="Jamb"||b.size.x>4||b.size.z>4||b.size.y>3.1f||c.GetComponentInParent<Home3DInteractable>()?.action==Home3DInteractable.Kind.Door)continue;
        if(b.center.x< -22||b.center.x>12||b.center.z<6||b.center.z>28.7f)continue;
        Stamp(b,.95f,-1,.61f);objects++;
    }
    int windows=0;
    foreach(var mf in GameObject.Find("Cedar cottage").GetComponentsInChildren<MeshFilter>()){
        if(mf.name!="WarmWindowGlass")continue;
        var mesh=mf.sharedMesh;var v=mesh.vertices;var t=mesh.triangles;
        for(int i=0;i<t.Length;i+=3){
            var face=new Bounds(mf.transform.TransformPoint(v[t[i]]),Vector3.zero);
            face.Encapsulate(mf.transform.TransformPoint(v[t[i+1]]));face.Encapsulate(mf.transform.TransformPoint(v[t[i+2]]));
            if(face.center.y>6||face.size.y<.4f||Max(face.size.x,face.size.z)<.5f)continue;
            Stamp(face,4.35f,2,.227f);windows++;
        }
    }
    foreach(var l in Object.FindObjectsByType<Light>()){
        if(l.name!="Candlelight")continue;
        var p=l.transform.position;
        if(p.x< -22||p.x>12||p.z<6||p.z>28.7f)continue;
        Stamp(new Bounds(p,Vector3.one*.36f),Min(6.3f,l.range+1),3,Min(.85f,.28f+l.intensity*.103f));
    }
    var pixels=System.Array.ConvertAll(grid,c=>(Color32)c);
    string path=NaturalDir+"Room transport.asset";
    var field=AssetDatabase.LoadAssetAtPath<Texture3D>(path);
    if(!field){
        field=new Texture3D(nx,ny,nz,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        AssetDatabase.CreateAsset(field,path);
    }
    field.SetPixels32(pixels);field.Apply();EditorUtility.SetDirty(field);
    path=NaturalDir+"Room bounce.mat";
    var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
    if(!mat){mat=new Material(Shader.Find("Home/ReflectedLight"));AssetDatabase.CreateAsset(mat,path);}
    mat.SetTexture("_Field",field);EditorUtility.SetDirty(mat);
    foreach(var f in GameObject.Find("Cedar cottage").GetComponentsInChildren<MeshFilter>()){
        if(f.name!="Limewash"&&f.name!="Plaster")continue;
        var g=new GameObject("Reflected wash"){layer=13};
        g.transform.SetParent(root,false);
        g.transform.SetPositionAndRotation(f.transform.position,f.transform.rotation);
        g.transform.localScale=f.transform.lossyScale;
        g.AddComponent<MeshFilter>().sharedMesh=f.sharedMesh;
        var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=mat;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    Debug.Log($"LIGHT_FIELD objects={objects} windowFaces={windows}");
 }
}
