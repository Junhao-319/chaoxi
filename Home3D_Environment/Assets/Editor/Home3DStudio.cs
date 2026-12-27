using UnityEngine;
using static UnityEngine.Mathf;
using UnityEditor;
using System.IO;
using System.Linq;
using System.Collections.Generic;
public static partial class Home3DShowcaseBuilder {
    const string Studio="Assets/FieldStudio/";
    static readonly Dictionary<string,Material> surfaces=new();
        static Texture2D FieldTexture(string path,bool normal=false,bool linear=false){
        string source=Studio+path+".jpg";
        var ti=(TextureImporter)AssetImporter.GetAtPath(source);
        if(normal&&ti.textureType!=TextureImporterType.NormalMap||linear&&ti.sRGBTexture){
            if(normal)ti.textureType=TextureImporterType.NormalMap;
            ti.sRGBTexture=false;ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(source);
    }
    static void Bowl(Vector3 p){
        var vertices=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
        Vector2[] shape={new(0,0),new(.072f,.002f),new(.086f,.014f),new(.126f,.023f),new(.155f,.045f),new(.172f,.076f),new(.185f,.118f),new(.182f,.124f),new(.174f,.119f),new(.161f,.078f),new(.14f,.052f),new(.101f,.032f),new(.054f,.023f),new(0,.021f)};
        for(int j=0;j<shape.Length;j++)for(int i=0;i<=72;i++){
            var d=Rad(i*UnityEngine.Mathf.PI/36);
            vertices.Add(p+d*shape[j].x+U*shape[j].y);uv.Add(new Vector2(i/72f,j/13f));
            int k=vertices.Count-1;
            if(i*j>0)tris.AddRange(new[]{k-74,k-1,k,k-74,k,k-73});
        }
        var mesh=new Mesh();mesh.SetVertices(vertices);mesh.SetTriangles(tris,0);mesh.SetUVs(0,uv);
        mesh.RecalculateNormals();mesh.RecalculateTangents();SaveMesh(mesh,porcelain);
        for(int i=0;i<64;i++)Rod(p+U*.113f+Rad(i*PI/32)*.184f,p+U*.113f+Rad((i+1)*PI/32)*.184f,.005f,bronze);
    }
    static void Nursery(){
        Begin("South perennial border");
        void Cluster(string species,float x,float z,float h,int index){
            string folder=Studio+species+"/";
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(folder+"model.fbx");
            var model=UnityEngine.Object.Instantiate(prefab);
            var entries=model.GetComponentsInChildren<MeshRenderer>();
            var pair=entries[index%entries.Length];
            var b=pair.bounds;
            var root=new GameObject(species+" variant "+index%entries.Length).transform;
            pair.transform.SetParent(root,true);
            if(pair.gameObject!=model)UnityEngine.Object.DestroyImmediate(model);
            pair.transform.position-=new Vector3(b.center.x,b.min.y,b.center.z);
            root.localScale=Vector3.one*(h/Mathf.Max(.01f,b.size.y));
            root.rotation=Quaternion.Euler(0,137.5f*index,0);
            root.position=Ground(x,z)+U*1.985f;
            root.SetParent(group.transform,true);
            var m=Surface(species);
            pair.sharedMaterials=pair.sharedMaterials.Select(_=>m).ToArray();
            var lod=root.gameObject.AddComponent<LODGroup>();
            lod.SetLODs(new[]{new LOD(.014f,new Renderer[]{pair})});lod.RecalculateBounds();
            if(index==0)Debug.Log($"BOTANY {species} meshCandidates={entries.Length} size={pair.bounds.size}");
        }
        for(int k=0;k<3;k++){
            float x=k==0?-3.32f:k==1?2.39f:14.35f;
            float z=k==0?-12.07f:k==1?-10.36f:5.1f;
            for(int i=0;i<6;i++){
                float t=i*2.4f;
                Cluster(k==0?"flower_gazania":k==1?"flower_ursinia":"shrub_sorrel_01",x+Sin(t)*.84f,z+Cos(t)*.57f,.25f+.066f*Cos(i),i);
            }
        }
        for(int i=0;i<4;i++)Cluster("flower_heliophila",1.57f+.37f*i,-13.86f+.45f*Sin(i*2),.41f,i);
        for(int i=0;i<10;i++)Cluster("dandelion_01",-3.8f+Sin(i*1.1f),-15-i*.43f,.142f+.045f*Cos(i),i);
        Cluster("tree_stump_01",-5.61f,-15.21f,.74f,0);
        Block(Ground(-5.61f,-15.21f)+U*.44f,V(.61f,.87f,.61f));
    }
    static Material Surface(string name){
        if(surfaces.TryGetValue(name,out var found)&&found)return found;
        var saved=AssetDatabase.LoadAssetAtPath<Material>(Studio+name+"/Surface.mat");
        if(saved)return saved;
        string folder=Studio+name+"/";
        string Find(string stem)=>Directory.GetFiles(folder,"*"+stem+"*.jpg").FirstOrDefault();
        Texture2D Texture(string file,bool normal=false){
            if(normal){
                var ti=(TextureImporter)AssetImporter.GetAtPath(file);
                if(ti.textureType!=TextureImporterType.NormalMap){
                    ti.textureType=TextureImporterType.NormalMap;ti.sRGBTexture=false;ti.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(file);
        }
        var mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name,enableInstancing=true};
        mat.mainTexture=Texture(Find("_diff_"));
        if(File.Exists(folder+"cutout.png")){
            var color=new Texture2D(2,2);color.LoadImage(File.ReadAllBytes(Find("_diff_")));
            var opacity=new Texture2D(2,2);opacity.LoadImage(File.ReadAllBytes(folder+"cutout.png"));
            var channels=color.GetPixels32();var coverage=opacity.GetPixels32();
            for(int j=0;j<channels.Length;j++)channels[j].a=coverage[j].r;
            var packed=new Texture2D(color.width,color.height,TextureFormat.RGBA32,true);
            packed.SetPixels32(channels);packed.Apply();EditorUtility.CompressTexture(packed,TextureFormat.BC7,TextureCompressionQuality.Normal);
            AssetDatabase.CreateAsset(packed,folder+"Leaves.asset");mat.mainTexture=packed;
            mat.SetFloat("_AlphaClip",1);mat.SetFloat("_Cutoff",.38f);mat.SetFloat("_Cull",0);
            mat.EnableKeyword("_ALPHATEST_ON");mat.renderQueue=2450;
        }
        mat.SetTexture("_BumpMap",Texture(Find("_nor_gl_"),true));
        mat.EnableKeyword("_NORMALMAP");
        var arm=Find("_arm_");var tex=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
        tex.LoadImage(File.ReadAllBytes(arm??Find("_rough_")));
        var px=tex.GetPixels32();
        for(int i=0;i<px.Length;i++){
            var c=px[i];
            px[i]=new Color32(arm==null?(byte)0:c.b,arm==null?(byte)255:c.r,0,(byte)(255-c.g));
        }
        var mask=new Texture2D(tex.width,tex.height,TextureFormat.RGBA32,true,true);
        mask.SetPixels32(px);mask.Apply();
        if(mask.width%4==0&&mask.height%4==0)EditorUtility.CompressTexture(mask,TextureFormat.BC7,TextureCompressionQuality.Normal);
        UnityEngine.Object.DestroyImmediate(tex);
        AssetDatabase.CreateAsset(mask,folder+"ORM.asset");
        mat.SetTexture("_MetallicGlossMap",mask);mat.SetFloat("_Smoothness",.86f);
        mat.SetTexture("_OcclusionMap",mask);mat.EnableKeyword("_OCCLUSIONMAP");mat.EnableKeyword("_METALLICSPECGLOSSMAP");
        AssetDatabase.CreateAsset(mat,folder+"Surface.mat");
        surfaces[name]=mat;return mat;
    }
    static GameObject Piece(string name,Vector3 floor,float width,float yaw=0,float height=0){
        string path=Studio+name+"/model.fbx";
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if(!prefab)throw new FileNotFoundException(path);
        var root=new GameObject("PH "+name).transform;
        var model=UnityEngine.Object.Instantiate(prefab,root);
        var renderers=model.GetComponentsInChildren<MeshRenderer>();
        var mat=Surface(name);
        var b=renderers[0].bounds;
        foreach(var r in renderers){
            b.Encapsulate(r.bounds);r.sharedMaterials=r.sharedMaterials.Select(_=>mat).ToArray();
            r.receiveShadows=true;
        }
        model.transform.position-=new Vector3(b.center.x,b.min.y,b.center.z);
        root.SetParent(group.transform,false);root.localPosition=floor;
        root.localRotation=Quaternion.Euler(0,yaw,0);
        float s=width/b.size.x;root.localScale=V(s,height>0?height/b.size.y:s,s);
        if(Vector3.Scale(root.localScale,b.size).magnitude>4)throw new System.Exception("Furniture bounds "+name);
        Debug.Log("FITTED "+name+" "+Vector3.Scale(root.localScale,b.size).ToString("F3"));
        return root.gameObject;
    }
}
