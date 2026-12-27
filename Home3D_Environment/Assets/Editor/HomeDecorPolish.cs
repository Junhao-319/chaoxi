using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using Unity.Collections;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using UObj=UnityEngine.Object;

public static partial class Home3DShowcaseBuilder {
 const string H2Dir="Assets/FieldStudio/DecorPolishH2/";
 static Material H2M(string name,Color tint,float smooth,int family,int scheme=0,float metallic=0){
    var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};
    m.SetFloat("_Metallic",metallic);m.SetFloat("_Smoothness",smooth);m.DisableKeyword("_METALLICSPECGLOSSMAP");
    if(family==0)m.SetColor("_BaseColor",tint);
    else{
        const int s=256;var pixels=new Color32[s*s];
        for(int y=0;y<s;y++)for(int x=0;x<s;x++){
            float u=x/(float)s,v=y/(float)s;float a=0;
            if(family==1){ // micro lime plaster, no broad dirt or heavily distressed map
                a=.025f*(PerlinNoise(u*37.5f,v*38.5f)-.5f)+.009f*Sin(x*2.43f+y*1.78f);
            }else if(family==2){ // tactile cross-weave, restrained texture contrast
                float strand=Sin(2*PI*x/4)*Sin(2*PI*y/4);
                a=.046f*strand+.012f*Sin(y*1.59f)+.014f*(PerlinNoise(u*20,v*20)-.5f);
            }else if(family==3){ // subtle oak grain, not the former large stripes
                float wav=.016f*Sin(v*PI*4)+.009f*Sin(v*PI*12);
                a=.024f*Sin((u+wav)*PI*2*18)+.012f*Sin((u+wav)*PI*2*46)+.055f*(PerlinNoise(u*18,v*2)-.5f)+.018f*(PerlinNoise(u*41,v*4)-.5f);
            }else if(family==4){ // authentic woven rug field; motifs are woven color, not screen decal
                float weft=.025f*Sin(x*PI*.5f)*Sin(y*PI*.5f);
                float warp=.010f*Sin(x*PI*.5f);
                float design=0;
                if(scheme==0){float wave=Abs(Sin(PI*2*u));float h=Abs(Sin(PI*2*(v+.24f*wave)));design=SmoothStep(.80f,.98f,h)*.042f;}
                if(scheme==1){design=(SmoothStep(.94f,1,Abs(Sin(4*PI*u)))+SmoothStep(.94f,1,Abs(Sin(4*PI*v))))*.027f;}
                if(scheme==2){float tu=Abs((u*4)%1-.5f),tv=Abs((v*4)%1-.5f);design=(tu+tv<.16f?.055f:0);}
                if(scheme==3){design=SmoothStep(.92f,1,Abs(Sin(6*PI*(u+v))))*.049f;}
                a=weft+warp+design+.014f*(PerlinNoise(u*17,v*19)-.5f);
            }
            pixels[x+y*s]=(Color32)HC(Clamp01(tint.r+a),Clamp01(tint.g+a*.9f),Clamp01(tint.b+a*.8f));
        }
        var tex=new Texture2D(s,s,TextureFormat.RGBA32,true,false){name=name+" woven or finish",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=4};
        tex.SetPixels32(pixels);tex.Apply(true);AssetDatabase.CreateAsset(tex,H2Dir+name+" color.asset");
        m.SetTexture("_BaseMap",tex);m.SetColor("_BaseColor",Color.white);
        m.SetTextureScale("_BaseMap",family==1?Vector2.one*2:family==2?Vector2.one*3:family==3?new Vector2(1.5f,.9f):Vector2.one*1.45f);
    }
    AssetDatabase.CreateAsset(m,H2Dir+name+".mat");hm[name]=m;return m;
 }
 static void H2Materials(){
    H2M("Ivory plaster",HC(.945f,.877f,.786f),.19f,1);
    H2M("Ceiling milk",HC(.96f,.927f,.875f),.16f,1);
    H2M("Honey oak",HC(.75f,.635f,.49f),.31f,3);
    H2M("Smoked oak",HC(.58f,.435f,.32f),.31f,3);
    H2M("Milk paint",HC(.90f,.839f,.743f),.30f,1);
    H2M("Pale sage",HC(.72f,.780f,.626f),.32f,1);
    H2M("Little moss",HC(.59f,.67f,.48f),.32f,1);
    H2M("Oat fabric",HC(.84f,.735f,.600f),.21f,2);
    H2M("Cream linen",HC(.88f,.797f,.690f),.20f,2);
    H2M("Rose linen",HC(.83f,.591f,.494f),.17f,2);
    H2M("Sage cloth",HC(.675f,.724f,.53f),.18f,2);
    H2M("Ochre woven",HC(.81f,.65f,.465f),.17f,2);
    H2M("Wool main",HC(.75f,.63f,.50f),.14f,4,0);
    H2M("Wool border",HC(.55f,.61f,.43f),.14f,4,1);
    H2M("Wool rose",HC(.75f,.55f,.46f),.14f,4,2);
    H2M("Sleep rug",HC(.81f,.70f,.60f),.14f,4,2);
    H2M("Study rug",HC(.70f,.72f,.55f),.14f,4,1);
    H2M("Laundry rug",HC(.75f,.66f,.52f),.14f,4,3);
    H2M("Bath rug",HC(.70f,.735f,.57f),.14f,4,1);
    H2M("Patio rug",HC(.68f,.558f,.40f),.14f,4,3);
    H2M("Porcelain sage",HC(.72f,.79f,.69f),.59f,0);
    H2M("Chrome steel",HC(.42f,.44f,.41f),.57f,0,0,.78f);
    H2M("Matte black",HC(.27f,.24f,.20f),.39f,0,0,.30f);
    H2M("Olive painted",HC(.66f,.72f,.54f),.32f,1);
    H2M("Clean ceiling beam",HC(.69f,.555f,.42f),.32f,3);
    H2M("Ivory upholstery",HC(.85f,.75f,.63f),.22f,2);
    var oldFloor=AssetDatabase.LoadAssetAtPath<Material>(DecorHDir+"Floor oak.mat");
    var floor=new Material(oldFloor){name="Floor oak"};floor.SetColor("_BaseColor",HC(1.03f,.94f,.81f));floor.SetFloat("_Smoothness",.29f);floor.SetFloat("_BumpScale",.35f);AssetDatabase.CreateAsset(floor,H2Dir+"Floor oak.mat");hm["Floor oak"]=floor;
    var oldStone=AssetDatabase.LoadAssetAtPath<Material>(DecorHDir+"Soft limestone.mat");
    var stone=new Material(oldStone){name="Soft limestone"};stone.SetColor("_BaseColor",HC(1.84f,1.70f,1.51f));stone.SetFloat("_BumpScale",.20f);AssetDatabase.CreateAsset(stone,H2Dir+"Soft limestone.mat");hm["Soft limestone"]=stone;
    foreach(var key in new[]{"Aged brass","Warm ceramic","White ceramic","Dark clay","Milled edge","Light wicker","Leaf sage","Petal tea"})hm[key]=AssetDatabase.LoadAssetAtPath<Material>(DecorHDir+key+".mat");
 }
 static void H2MaterialPass(){
    int count=0;
    foreach(var r in UObj.FindObjectsByType<MeshRenderer>()){
        if(!r.enabled)continue;var a=r.sharedMaterials;bool changed=false;
        for(int i=0;i<a.Length;i++){
            if(!a[i]||!AssetDatabase.GetAssetPath(a[i]).StartsWith(DecorHDir)||!hm.ContainsKey(a[i].name))continue;
            var name=a[i].name;
            string p=InteriorPath(r.transform);
            if(name=="Wool main"){
                if(p.Contains("Sleep and reading"))name="Sleep rug";
                else if(p.Contains("Study and creative"))name="Study rug";
                else if(p.Contains("Bathroom spa"))name="Bath rug";
                else if(p.Contains("Laundry folding"))name="Laundry rug";
                else if(p.Contains("Waterside tea"))name="Patio rug";
            }
            // Ceiling material is distinct, not the old wall-lime texture reused on a horizontal surface.
            if(p.Contains("Lift roof")&&name=="Ivory plaster")name="Ceiling milk";
            a[i]=hm[name];changed=true;
        }
        if(changed){r.sharedMaterials=a;count++;}
        string route=InteriorPath(r.transform);
        if(route=="Estate • fitted joinery/Joinery Enamel")HReplace(r,"Porcelain sage");
        if(route.Contains("Window linen")&&r.sharedMaterial&&r.sharedMaterial.name=="Oat linen")HReplace(r,"Cream linen");
        if(route.Contains("vintage_cabinet_01")&&r.sharedMaterial&&r.sharedMaterial.name.StartsWith("vintage_cabinet_01"))HReplace(r,"Milk paint");
        if(route.Contains("Collection • painted_wooden_cabinet")&&r.sharedMaterial)HReplace(r,"Milk paint");
        if(route.Contains("Collection • painted_wooden_cabinet_02")&&r.sharedMaterial)HReplace(r,"Pale sage");
    }
    hlog.Add("Material corrections on "+count+" existing renderers; actual clean matte paint, woven rugs, oak, porcelain");
 }
 // Preserve geometry/UV/tangent data even for source model imported as non-readable.
 static Mesh H2CopyMesh(MeshFilter f,out Vector3[] world){
    var src=f.sharedMesh;
    using var data=MeshUtility.AcquireReadOnlyMeshData(src);var d=data[0];int n=src.vertexCount;
    using var verts=new NativeArray<Vector3>(n,Allocator.Temp);d.GetVertices(verts);
    var m=new Mesh(){indexFormat=n>65530?IndexFormat.UInt32:IndexFormat.UInt16};m.vertices=verts.ToArray();
    if(src.HasVertexAttribute(VertexAttribute.Normal)){using var ns=new NativeArray<Vector3>(n,Allocator.Temp);d.GetNormals(ns);m.normals=ns.ToArray();}
    if(src.HasVertexAttribute(VertexAttribute.Tangent)){using var ts=new NativeArray<Vector4>(n,Allocator.Temp);d.GetTangents(ts);m.tangents=ts.ToArray();}
    if(src.HasVertexAttribute(VertexAttribute.TexCoord0)){using var uv=new NativeArray<Vector2>(n,Allocator.Temp);d.GetUVs(0,uv);m.uv=uv.ToArray();}
    world=verts.ToArray();for(int i=0;i<n;i++)world[i]=f.transform.TransformPoint(world[i]);
    m.subMeshCount=src.subMeshCount;
    for(int s=0;s<src.subMeshCount;s++){using var idx=new NativeArray<int>((int)src.GetIndexCount(s),Allocator.Temp);d.GetIndices(idx,s);m.SetTriangles(idx.ToArray(),s,false);}
    m.RecalculateBounds();return m;
 }
 static void H2Cut(MeshFilter f,Func<Vector3,string> classify,bool remove=false){
    if(!f||!f.sharedMesh||!f.TryGetComponent<MeshRenderer>(out var r)||!r.enabled)return;
    var old=r.sharedMaterials;var copy=H2CopyMesh(f,out var v);var bucket=new Dictionary<Material,List<int>>();int changes=0;
    for(int s=0;s<copy.subMeshCount;s++){
        var tris=copy.GetTriangles(s);var original=old[Min(s,old.Length-1)];
        for(int i=0;i<tris.Length;i+=3){
            var p=(v[tris[i]]+v[tris[i+1]]+v[tris[i+2]])/3;var name=classify(p);
            if(name=="CUT"){changes++;continue;}
            var mat=name!=null?hm[name]:original;if(mat!=original)changes++;
            if(!bucket.TryGetValue(mat,out var list))bucket[mat]=list=new List<int>();
            list.AddRange(new[]{tris[i],tris[i+1],tris[i+2]});
        }
    }
    if(changes==0){UObj.DestroyImmediate(copy);return;}
    if(bucket.Count==0){r.enabled=false;UObj.DestroyImmediate(copy);return;}
    copy.name="H2 exact mesh "+hlog.Count;copy.subMeshCount=bucket.Count;int k=0;
    foreach(var t in bucket.Values)copy.SetTriangles(t,k++,false);
    copy.RecalculateBounds();AssetDatabase.CreateAsset(copy,H2Dir+copy.name+".asset");f.sharedMesh=copy;r.sharedMaterials=bucket.Keys.ToArray();
    hlog.Add("Submesh refinement "+InteriorPath(f.transform)+" tris "+changes);
 }
 static void H2FurniturePass(){
    foreach(var f in UObj.FindObjectsByType<MeshFilter>()){
        if(!f.TryGetComponent<MeshRenderer>(out var r)||!r.enabled||!r.sharedMaterial)continue;
        var path=InteriorPath(f.transform);
        if(path.StartsWith("Studio • house in use/Cedar ")&&r.name.EndsWith("Cotton towels"))H2Cut(f,p=>p.y<2.648f?"CUT":null);
        if(path.Contains("PH dining_chair_02/model")||path.Contains("H dining side chair/model")){
            H2Cut(f,p=>p.y>3.035f?"Ivory upholstery":"Honey oak");
        }
        if(path.Contains("mid_century_lounge_chair/model")){
            var t=f.transform;while(t.parent&&t.parent.name.StartsWith("PH ")==false)t=t.parent;
            H2Cut(f,p=>p.y<2.92f?"Chrome steel":p.y<3.08f?"Honey oak":"Oat fabric");
        }
        if(path.Contains("Fitted • painted_wooden_bench")||path.Contains("Collection • painted_wooden_bench")){
            if(r.sharedMaterial.name=="Honey oak")H2Cut(f,p=>p.y<2.93f?"Smoked oak":null);
        }
    }
    var doc=GameObject.Find("Interior decor H").transform.Find("Living conversation");
    foreach(var r in doc.GetComponentsInChildren<MeshRenderer>()){
        if(r.name=="Oat fabric"||r.name=="Rose linen"||r.name=="Sage cloth"||r.name=="Ochre woven")r.enabled=false;
        if(r.name=="Cream linen")H2Cut(r.GetComponent<MeshFilter>(),p=>p.y>3.20f&&p.x>-4.55f&&p.x<-3.75f?"CUT":null);
    }
    // Refined upholstered construction: restrained wrinkle lines at stitched seams, not the repeated waffle surface.
    var g=new HGroup("H2 quiet sofa");
    float x=-4.3475f,z=11.886f;
    g.Box("Oat fabric",HP(x,2.917f,z),HP(1.02f,.275f,2.46f),.075f);
    g.Box("Oat fabric",HP(x+.365f,3.34f,z),HP(.29f,.82f,2.42f),.115f);
    foreach(int a in new[]{-1,1})g.Box("Oat fabric",HP(x,3.174f,z+a*1.114f),HP(1.015f,.40f,.24f),.110f);
    var q=Quaternion.LookRotation(Vector3.up,-Vector3.right);
    for(int i=0;i<3;i++){
        var c=HP(x+.12f,3.397f,z+(i-1)*.733f);
        g.Put("Oat fabric",H2SoftPillow(i+1),c,q*Quaternion.Euler(-4,0,0),HP(.97f,.84f,.98f));
    }
    g.Put("Rose linen",H2SoftPillow(12),HP(x-.095f,3.397f,z-.75f),q*Quaternion.Euler(0,0,10),HP(.56f,.72f,.75f));
    g.Put("Sage cloth",H2SoftPillow(7),HP(x-.14f,3.36f,z-.40f),q*Quaternion.Euler(0,0,-12),HP(.48f,.66f,.64f));
    g.Put("Cream linen",H2SoftPillow(4),HP(x-.10f,3.39f,z+.74f),q*Quaternion.Euler(0,0,-11),HP(.53f,.72f,.69f));
    HThrow(g,"Ochre woven",HP(x-.21f,3.37f,z+1.045f),.39f,.96f,.43f,-90,4);
    g.Save();
 }
 static Mesh H2SoftPillow(int seed){
    const int w=32,h=24;var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();
    for(int side=0;side<2;side++)for(int j=0;j<=h;j++)for(int i=0;i<=w;i++){
        float x=i*2f/w-1,z=j*2f/h-1,r=Min(1-Abs(x),1-Abs(z));
        float ten=Pow(Max(0,(1-x*x)*(1-z*z)),.49f);
        float folds=.0032f*Sin(18*x+seed+2*z)*Cos(12*z+seed)*Exp(-6*r)+.0019f*Sin(31*z+4*x+seed)*Exp(-3*r);
        var p=HP(x*(.408f-.024f*z*z+.0027f*Sin(8*z+seed)),(side==0?1:-1)*(.133f*ten+.012f)+folds+.007f*Sin(3*x+seed)*z,z*(.285f-.016f*x*x+.0027f*Sin(9*x+seed)));
        v.Add(p);uv.Add(new Vector2(p.x,p.z)*1.85f);
        int k=v.Count-1;if(i*j>0)t.AddRange(side==0?new[]{k-w-2,k-1,k,k-w-2,k,k-w-1}:new[]{k-w-2,k,k-1,k-w-2,k-w-1,k});
    }
    // Close the two surfaces around their stitched actual perimeter.
    int layer=(w+1)*(h+1);
    void Edge(int a,int b){t.AddRange(new[]{a,b,b+layer,a,b+layer,a+layer});}
    for(int i=0;i<w;i++){Edge(i,i+1);Edge(h*(w+1)+i+1,h*(w+1)+i);}
    for(int j=0;j<h;j++){Edge((j+1)*(w+1),j*(w+1));Edge(j*(w+1)+w,(j+1)*(w+1)+w);}
    var m=new Mesh();m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();return m;
 }
 static float H2SeatY(Transform t,float x,float z,float low,float high){
    float best=low;
    foreach(var f in t.GetComponentsInChildren<MeshFilter>()){
        if(!f.sharedMesh||!f.TryGetComponent<MeshRenderer>(out var r)||!r.enabled)continue;
        var src=f.sharedMesh;using var data=MeshUtility.AcquireReadOnlyMeshData(src);var d=data[0];
        using var v=new NativeArray<Vector3>(src.vertexCount,Allocator.Temp);d.GetVertices(v);
        var wv=v.ToArray();for(int k=0;k<wv.Length;k++)wv[k]=f.transform.TransformPoint(wv[k]);
        for(int s=0;s<src.subMeshCount;s++){
            using var idx=new NativeArray<int>((int)src.GetIndexCount(s),Allocator.Temp);d.GetIndices(idx,s);
            for(int i=0;i<idx.Length;i+=3){
                var a=wv[idx[i]];var u=wv[idx[i+1]]-a;var w=wv[idx[i+2]]-a;
                if(a.y>high+.02f||a.y<low-.10f)continue;
                float den=u.x*w.z-w.x*u.z;if(Abs(den)<.000001f)continue;
                float cx=x-a.x,cz=z-a.z,b=(cx*w.z-w.x*cz)/den,c=(u.x*cz-cx*u.z)/den;
                if(b<0||c<0||b+c>1)continue;float hit=a.y+b*u.y+c*w.y;
                if(hit>=low&&hit<=high)best=Max(best,hit);
            }
        }
    }
    return best;
 }
 static void H2FunctionalFurniture(){
    var g=new HGroup("H2 living entry divider");
    // Low two-sided open shelving defines the quiet library without walling off the living room.
    float x=-1.70f,z=11.04f;
    g.Box("Honey oak",HP(x,3.424f,z),HP(.47f,.058f,1.77f),.016f);
    foreach(int s in new[]{-1,1}){
        g.Box("Milk paint",HP(x,3.036f,z+s*.843f),HP(.44f,.77f,.058f),.018f);
        foreach(int side in new[]{-1,1})g.Box("Smoked oak",HP(x+side*.145f,2.67f,z+s*.76f),HP(.054f,.16f,.054f),.009f);
    }
    foreach(float y in new[]{2.81f,3.10f})g.Box("Honey oak",HP(x,y,z),HP(.42f,.046f,1.69f),.013f);
    g.Box("Pale sage",HP(x,3.05f,z),HP(.40f,.60f,.046f),.006f);
    // Actual bound books, individual page blocks and cloth covers, deliberately arranged by height.
    for(int i=0;i<9;i++){
        float zz=z-.77f+i*.075f,ht=.17f+.067f*(.5f+.5f*Sin(i*1.7f));var p=HP(x-.03f,2.835f+ht*.5f,zz);
        string mat=i%3==0?"Rose linen":i%3==1?"Sage cloth":"Smoked oak";
        g.Box("Cream linen",p,HP(.23f,ht,.058f),.002f);
        foreach(int s in new[]{-1,1})g.Box(mat,p+HP(0,0,s*.030f),HP(.24f,ht+.01f,.004f),.001f);
        g.Box(mat,p+HP(-.117f,0,0),HP(.012f,ht+.012f,.071f),.003f);
    }
    for(int i=0;i<2;i++){
        float zz=z+.34f+i*.35f;
        g.Box("Light wicker",HP(x,3.155f,zz),HP(.34f,.11f,.26f),.026f);
        g.Box("Oat fabric",HP(x,3.219f,zz),HP(.28f,.022f,.21f),.009f);
        g.Rod("Aged brass",HP(x-.178f,3.158f,zz-.067f),HP(x-.178f,3.158f,zz+.067f),.007f,10);
    }
    HVase(g,HP(x,3.455f,z-.48f),.67f);
    g.Save();HCollision("H2 open shelf divider",HP(x,3.035f,z),HP(.47f,.88f,1.77f));
    var b=new HGroup("H2 bedroom window seat");
    x=-14.49f;z=27.91f;
    b.Box("Milk paint",HP(x,2.80f,z),HP(1.65f,.39f,.55f),.031f);
    b.Box("Honey oak",HP(x,3.011f,z),HP(1.72f,.06f,.59f),.022f);
    foreach(int s in new[]{-1,1}){
        b.Box("Pale sage",HP(x+s*.415f,2.785f,z-.282f),HP(.77f,.29f,.036f),.012f);
        b.Rod("Aged brass",HP(x+s*.415f-.08f,2.818f,z-.31f),HP(x+s*.415f+.08f,2.818f,z-.31f),.010f,12);
    }
    b.Box("Oat fabric",HP(x,3.105f,z),HP(1.59f,.128f,.53f),.053f);
    b.Put("Rose linen",H2SoftPillow(8),HP(x-.52f,3.263f,z+.10f),Quaternion.Euler(57,0,8),HP(.56f,.63f,.61f));
    b.Put("Sage cloth",H2SoftPillow(10),HP(x+.52f,3.254f,z+.10f),Quaternion.Euler(53,0,-7),HP(.55f,.62f,.61f));
    // Actual existing bed-end bench seat height sampled from original mesh; remove buried H1 pad and fit it correctly.
    var bench=HNearest("Studio • crafted furnishings","Fitted • painted_wooden_bench",-18.15f,24.60f);
    if(bench){
        float y=H2SeatY(bench,-18.15f,24.60f,3.0f,3.52f);hlog.Add("Bed-end original measured seat top "+y.ToString("F4"));
        var old=GameObject.Find("Interior decor H").transform.Find("Sleep and reading");
        foreach(var f in old.GetComponentsInChildren<MeshFilter>())if(f.name=="Oat fabric"||f.name=="Rose linen")H2Cut(f,p=>Abs(p.x+18.15f)<.77f&&Abs(p.z-24.60f)<.34f&&p.y>3.02f&&p.y<3.42f?"CUT":null);
        b.Box("Oat fabric",HP(-18.15f,y+.051f,24.60f),HP(1.28f,.104f,.42f),.043f);
        b.Put("Rose linen",H2SoftPillow(13),HP(-18.57f,y+.118f,24.64f),Quaternion.Euler(8,15,5),HP(.46f,.47f,.49f));
    }
    b.Save();HCollision("H2 fitted bedroom window seat",HP(x,2.918f,z),HP(1.70f,.66f,.56f));
    var seat=hroot.Find("H2 fitted bedroom window seat");var a=seat.gameObject.AddComponent<Home3DInteractable>();a.action=Home3DInteractable.Kind.Chair;a.prompt="在窗边坐一会儿";
    hlog.Add("New fitted window seat has chair interaction");
 }
 public static void ApplyDecorPolishH2(){
    var dir=InteriorReviewDirectory();var scene=EditorSceneManager.OpenScene(ScenePath);
    if(!GameObject.Find("Interior decor H")||AssetDatabase.IsValidFolder(H2Dir.TrimEnd('/')))throw new Exception("Missing H1 or H2 already exists");
    AssetDatabase.CreateFolder("Assets/FieldStudio","DecorPolishH2");hroot=GameObject.Find("Interior decor H").transform;hm=new();hlog=new();
    H2Materials();H2MaterialPass();H2FurniturePass();H2FunctionalFurniture();
    Physics.SyncTransforms();H2ContactBake();H2ReflectedLight();
    AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("H2 scene save failed");
    File.WriteAllLines(Path.Combine(dir,"H2-Changes.tsv"),hlog);InteriorCollisionAudit(dir,"AfterH2");
    Debug.Log("DECOR_H2 visual corrections applied "+hlog.Count);
 }
}


