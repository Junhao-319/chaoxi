using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using static UnityEngine.Mathf;
public static partial class Home3DShowcaseBuilder {
 static Texture2D NaturalMap(string key,int n,System.Func<float,float,Color> sample){
    var path=NaturalDir+key+".asset";
    var saved=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    if(saved)return saved;
    var t=new Texture2D(n,n,TextureFormat.RGBA32,true){name=key,anisoLevel=6,filterMode=FilterMode.Trilinear};
    var pixels=new Color32[n*n];
    for(int j=0;j<n;j++)for(int i=0;i<n;i++){
        var c=sample((i+.5f)/n,(j+.5f)/n);c.a=1;pixels[j*n+i]=c;
    }
    t.SetPixels32(pixels);t.Apply();EditorUtility.CompressTexture(t,TextureFormat.BC7,TextureCompressionQuality.Normal);
    AssetDatabase.CreateAsset(t,path);return t;
 }
 static void QuietSurfaces(Material plaster,Material rug,Material baseMat){
    Texture2D Read(Material m){
        var t=new Texture2D(2,2);
        t.LoadImage(System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(m.mainTexture)));return t;
    }
    var chalk=Read(plaster);
    plaster.mainTexture=NaturalMap("Brushed lime",1024,(x,y)=>{
        float lum=chalk.GetPixelBilinear(x,y).grayscale;
        return new Color(.893f,.853f,.774f)*(.88f+.225f*lum);
    });
    plaster.color=new Color(.94f,.97f,1);plaster.SetFloat("_BumpScale",.2f);
    Object.DestroyImmediate(chalk);
    var couch=Read(baseMat);
    baseMat.mainTexture=NaturalMap("Saddle and oak",2048,(u,v)=>{
        var c=couch.GetPixelBilinear(u,v);
        float tone=Pow(c.grayscale,.67f);
        return Color.Lerp(new Color(.74f,.84f,.74f)*tone,c*1.28f,.42f);
    });
    baseMat.color=new Color(1.16f,1.13f,1.05f);
    Object.DestroyImmediate(couch);
    var weave=Read(rug);
    rug.mainTexture=NaturalMap("Madder and sage",1024,(u,v)=>{
        float x=Abs(u-.5f)*2.48f,y=Abs(v-.5f)*3.51f;
        float edge=Min(1.24f-x,1.755f-y);
        var flax=new Color(.868f,.774f,.622f);
        var ink=new Color(.222f,.32f,.305f);
        var madder=new Color(.64f,.356f,.229f);
        var moss=new Color(.392f,.486f,.408f);
        float diamond=Abs(Repeat(x+.185f,.37f)-.185f)+Abs(Repeat(y+.227f,.454f)-.227f)*.815f;
        Color c=diamond<.033f?madder:diamond<.093f?flax:diamond<.117f?moss:diamond<.141f?ink:diamond<.157f?moss:flax;
        if(edge<.218f){
            float along=1.24f-x<1.755f-y?y:x;
            float motif=Abs(Repeat(along+.071f,.142f)-.071f)+Abs(edge-.115f);
            c=edge<.019f||edge>.202f?ink:edge<.035f||edge>.188f?flax:edge<.05f||edge>.176f?madder:motif<.016f?madder:motif<.052f?flax:ink;
        }
        float thread=weave.GetPixelBilinear(3*u,4*v).r;
        return Color.Lerp(c,flax,.16f)*(.79f+.33f*thread+.053f*Sin(1580*v)+.08f*PerlinNoise(u*23,v*43));
    });
    Object.DestroyImmediate(weave);rug.color=Color.white;rug.mainTextureScale=Vector2.one;
    foreach(var m in new[]{plaster,rug,baseMat})EditorUtility.SetDirty(m);
 }
 static void FinishTrim(Transform root,Material brass,Material oak,Material rug,Material linen){
    var lists=new Dictionary<Material,List<CombineInstance>>();
    void Strip(Material m,Vector3 center,Vector3 size,Quaternion rotation){
        if(!lists.TryGetValue(m,out var list))lists[m]=list=new();
        var mesh=MillPanel(size,.0036f);
        list.Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.TRS(center,rotation,Vector3.one)});
    }
    var trim=Finish("white_oak_veneer","Sage beading",new Color(.57f,.81f,.77f),.33f,.28f);
    int windows=0;
    foreach(var c in Object.FindObjectsByType<BoxCollider>()){
        if(c.transform.root.name!="Cedar cottage"||c.name!="Window"&&c.name!="Wall")continue;
        var b=c.bounds;
        bool vertical=b.size.z>b.size.x;
        var q=Quaternion.Euler(0,vertical?90:0,0);
        float width=Max(b.size.x,b.size.z);
        Vector3 At(float x,float y,float z)=>new Vector3(b.center.x,b.min.y+y,b.center.z)+q*new Vector3(x,0,z);
        if(c.name=="Window"){
            windows++;
            float side=vertical?(b.center.x< -5?1:-1):(b.center.z<16?1:-1);
            foreach(float h in new[]{.91f,2.463f+HeaderLift})
                Strip(oak,At(0,h,side*.072f),new Vector3(width-.12f,.042f,.052f),q);
            foreach(int sign in new[]{-1,1}){
                Strip(oak,At(sign*(width*.5f-.14f),1.69f+HeaderLift*.5f,side*.07f),new Vector3(.04f,1.53f+HeaderLift,.056f),q);
                Strip(brass,At(.035f,1.31f+sign*.047f,side*.147f),new Vector3(.021f,.024f,.077f),q);
            }
            Strip(brass,At(.035f,1.31f,side*.188f),new Vector3(.022f,.154f,.025f),q);
        }else if(width>.47f&&b.size.y>2){
            int n=Max(1,RoundToInt(width/.62f));
            for(int j=1;j<n;j++){
                var size=new Vector3(.034f,.478f,.418f);
                Strip(trim,At(width*(j/(float)n-.5f),.39f,0),size,q);
            }
        }
    }
    foreach(var pair in lists){
        var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        mesh.CombineMeshes(pair.Value.ToArray());
        foreach(var item in pair.Value)Object.DestroyImmediate(item.mesh);
        NaturalMesh(root,mesh,pair.Key,"Profiles "+pair.Key.name);
    }
    void Kilim(string key,float x,float z,float w,float d,Color ground,Color border){
        var mat=Finish("quatrefoil_jacquard_fabric",key,Color.white,.137f,.93f);
        mat.mainTexture=NaturalMap(key+" weave",1024,(u,v)=>{
            float dx=Min(u,1-u)*w,dz=Min(v,1-v)*d;
            float edge=Min(dx,dz);
            float yarn=PerlinNoise(u*71,v*291);
            float nap=.82f+.22f*yarn+.064f*Sin(v*1875)+.032f*Cos(u*2144);
            float thread=Abs(Repeat(edge,.058f)-.029f);
            var dye=Color.Lerp(ground,border,.075f+.075f*Cos(87*v));
            var wheat=new Color(.884f,.799f,.63f);
            if(edge<.192f)dye=edge<.018f||thread<.005f?wheat:border;
            if(edge>.062f&&edge<.12f&&Abs(Repeat(dx<dz?dz:dx,.084f)-.042f)+Abs(edge-.091f)<.029f)dye=wheat;
            return dye*nap;
        });
        EditorUtility.SetDirty(mat);
        var pad=MillPanel(new Vector3(w,.024f,d),.011f);
        pad.uv=pad.vertices.Select(p=>new Vector2(.5f+p.x/w,.5f+p.z/d)).ToArray();
        pad.RecalculateTangents();
        NaturalMesh(root,pad,mat,key+" carpet").transform.position=new Vector3(x,2.604f,z);
    }
    Kilim("Indigo",-10.08f,11.52f,2.49f,3.78f,new Color(.38f,.47f,.504f),new Color(.209f,.303f,.346f));
    Kilim("Ochre",-16.35f,19.63f,3.39f,2.12f,new Color(.795f,.633f,.468f),new Color(.54f,.321f,.23f));
    Kilim("Biscuit",6.58f,23.66f,2.295f,3.195f,new Color(.81f,.706f,.535f),new Color(.319f,.394f,.345f));
    Kilim("Mist",-15.389f,11.31f,.922f,2.56f,new Color(.653f,.753f,.718f),new Color(.344f,.473f,.487f));
    var pile=MillPanel(new Vector3(2.48f,.034f,3.51f),.015f);
    pile.uv=pile.vertices.Select(p=>new Vector2(.5f+p.x/2.48f,.5f+p.z/3.51f)).ToArray();
    pile.RecalculateTangents();
    NaturalMesh(root,pile,rug,"Bound carpet").transform.position=new Vector3(-5.03f,2.611f,11.89f);
    var threads=new List<CombineInstance>();
    for(int j=0;j<140;j++)foreach(int side in new[]{1,-1}){
        float end=.052f+.011f*Sin(j*7);
        var mesh=new Mesh();
        mesh.vertices=new[]{new Vector3(-.005f,0,-end),new Vector3(.005f,0,-end),new Vector3(.004f,0,end),new Vector3(-.004f,0,end),new Vector3(0,.004f,-end),new Vector3(0,.004f,end)};
        mesh.triangles=new[]{0,3,5,0,5,4,4,5,2,4,2,1};mesh.uv=mesh.vertices.Select(p=>new Vector2(p.x,p.z)).ToArray();mesh.RecalculateNormals();mesh.RecalculateTangents();
        threads.Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.TRS(new Vector3(-6.23f+j*.01725f,2.596f,11.89f+1.79f*side),Quaternion.Euler(0,6*Sin(j*2),0),Vector3.one)});
    }
    var fringe=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
    fringe.CombineMeshes(threads.ToArray());
    foreach(var item in threads)Object.DestroyImmediate(item.mesh);
    NaturalMesh(root,fringe,linen,"Cotton edging");
    Debug.Log("NATURAL windows="+windows);
 }
}


