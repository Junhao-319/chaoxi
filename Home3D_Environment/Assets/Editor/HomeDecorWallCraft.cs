using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using UObj=UnityEngine.Object;

public static partial class Home3DShowcaseBuilder {
 const string H3Dir="Assets/FieldStudio/DecorWallH3/";
 static Material H3Finish(string name,Color c,float gloss){
    var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};m.SetColor("_BaseColor",c);m.SetFloat("_Smoothness",gloss);m.SetFloat("_Metallic",0);
    AssetDatabase.CreateAsset(m,H3Dir+name+".mat");hm[name]=m;return m;
 }
 static Material H3Oak(string n,Color tint){
    const int size=256;var px=new Color32[size*size];
    for(int y=0;y<size;y++)for(int x=0;x<size;x++){
        float u=x/(float)size,v=y/(float)size,distort=.006f*Sin(v*11)+.004f*PerlinNoise(u*3,v*4);
        float grain=.034f*(PerlinNoise((u+distort)*97,v*3.6f)-.5f)+.018f*(PerlinNoise((u+distort)*22,v*2.0f)-.5f)+.007f*(PerlinNoise(u*128,v*28)-.5f);
        px[x+y*size]=(Color32)HC(tint.r+grain,tint.g+grain*.91f,tint.b+grain*.83f);
    }
    var tex=new Texture2D(size,size,TextureFormat.RGBA32,true,false){name=n+" fine oak",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=4};tex.SetPixels32(px);tex.Apply(true);AssetDatabase.CreateAsset(tex,H3Dir+n+" grain.asset");
    var m=H3Finish(n,Color.white,.33f);m.SetTexture("_BaseMap",tex);m.SetTextureScale("_BaseMap",new Vector2(3,1.4f));return m;
 }
 static void H3Mats(){
    foreach(var folder in new[]{DecorHDir,H2Dir})foreach(var m in AssetDatabase.FindAssets("t:Material",new[]{folder.TrimEnd('/')}).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<Material>))if(m)hm[m.name]=m;
    H3Oak("Honey oak",HC(.74f,.624f,.49f));H3Oak("Smoked oak",HC(.57f,.44f,.33f));
    H3Finish("Art paper",HC(.94f,.856f,.741f),.22f);H3Finish("Art cream",HC(.95f,.897f,.813f),.21f);
    H3Finish("Art rose",HC(.79f,.47f,.40f),.24f);H3Finish("Art sage",HC(.55f,.66f,.44f),.22f);
    H3Finish("Art ink",HC(.28f,.43f,.34f),.24f);H3Finish("Art blue",HC(.37f,.57f,.62f),.27f);
    H3Finish("Art gold",HC(.77f,.59f,.32f),.38f);H3Finish("Art plum",HC(.49f,.32f,.37f),.23f);
 }
 static void H3ReplaceWood(){
    int n=0;foreach(var r in UObj.FindObjectsByType<MeshRenderer>()){
        if(!r.enabled)continue;var ms=r.sharedMaterials;bool changed=false;
        for(int i=0;i<ms.Length;i++){
            if(!ms[i])continue;var path=AssetDatabase.GetAssetPath(ms[i]);
            if(!path.StartsWith(H2Dir))continue;
            if(ms[i].name is "Honey oak" or "Smoked oak"){ms[i]=hm[ms[i].name];changed=true;}
        }
        if(changed){r.sharedMaterials=ms;n++;}
    }hlog.Add("Replaced repetitive striped grain with subtle longitudinal grain on "+n+" existing H2 renderers");
 }
 static bool H3Wall(Vector3 guess,Vector3 inward,out Vector3 p,out Quaternion q){
    var hits=Physics.RaycastAll(guess+inward*.75f,-inward,1.35f,1<<9,QueryTriggerInteraction.Ignore);
    foreach(var hit in hits.OrderBy(x=>x.distance)){
        if(hit.collider.transform.root.name!="Cedar cottage"||hit.collider.name!="Wall")continue;
        if(Vector3.Dot(hit.normal,inward)<.9f)continue;
        p=hit.point+inward*.009f;q=Quaternion.LookRotation(inward,Vector3.up);return true;
    }
    p=default;q=default;hlog.Add("Skipped invalid wall anchor "+V3i(guess));return false;
 }
 static void H3Box(HGroup g,string m,Vector3 p,Quaternion q,Vector3 local,Vector3 size,float radius=.009f){
    g.Put(m,CraftFBox(size,radius),p+q*local,q,Vector3.one);
 }
 static void H3Rod(HGroup g,string m,Vector3 p,Quaternion q,Vector3 a,Vector3 b,float r=.004f)=>g.Rod(m,p+q*a,p+q*b,r,10);
 static void H3Relief(HGroup g,string mat,Vector3 p,Quaternion q,Vector2 center,float rx,float ry,float angle,float h=.006f){
    const int n=22;var v=new List<Vector3>();var tri=new List<int>();var uv=new List<Vector2>();
    var rot=Quaternion.Euler(0,0,angle);
    for(int side=0;side<2;side++){
        v.Add(new Vector3(center.x,center.y,.061f+(side==0?h:0)));uv.Add(center);
        for(int i=0;i<n;i++){float a=2*PI*i/n;Vector3 d=rot*HP(rx*Cos(a),ry*Sin(a),0);v.Add(HP(center.x+d.x,center.y+d.y,.061f+(side==0?h*.3f:0)));uv.Add(center+new Vector2(d.x,d.y));}
        int off=side*(n+1);for(int i=0;i<n;i++){int a=off+1+i,b=off+1+(i+1)%n;tri.AddRange(side==0?new[]{off,a,b}:new[]{off,b,a});}
    }
    for(int i=0;i<n;i++){int a=i+1,b=(i+1)%n+1;tri.AddRange(new[]{a,a+n+1,b+n+1,a,b+n+1,b});}
    var mesh=new Mesh();mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);mesh.RecalculateNormals();mesh.RecalculateTangents();g.Put(mat,mesh,p,q,Vector3.one);
 }
 static void H3Frame(HGroup g,Vector3 guess,Vector3 inward,float w,float h,int motif){
    if(!H3Wall(guess,inward,out var p,out var q))return;
    if(Physics.OverlapBox(p+inward*.052f,new Vector3(w*.49f,h*.49f,.035f),q,1<<9,QueryTriggerInteraction.Ignore).Any(c=>c.name!="Wall")){hlog.Add("Skipped frame intersection "+V3i(p));return;}
    H3Box(g,"Smoked oak",p,q,HP(0,0,.020f),HP(w,h,.037f),.009f);
    H3Box(g,"Art cream",p,q,HP(0,0,.044f),HP(w-.075f,h-.075f,.023f),.006f);
    H3Box(g,"Art paper",p,q,HP(0,0,.057f),HP(w-.15f,h-.15f,.010f),.003f);
    foreach(int s in new[]{-1,1}){
        H3Box(g,"Honey oak",p,q,HP(s*(w*.5f-.016f),0,.043f),HP(.032f,h,.037f),.005f);
        H3Box(g,"Honey oak",p,q,HP(0,s*(h*.5f-.016f),.043f),HP(w-.064f,.032f,.037f),.005f);
    }
    float X=w*.34f,Y=h*.34f;
    if(motif%4==0||motif%4==1){
        // Individually shaped pressed botanicals, each branch arcs in a different direction.
        for(int i=0;i<3;i++){
            float tx=(i-1)*X*.57f,ty=Y*(.80f+.18f*Sin(motif+i));Vector3 a=HP(0,-Y,.066f);
            for(int j=1;j<=6;j++){
                float t=j/6f;var b=HP(tx*t+.035f*Sin(t*PI*(i+1))*w,Lerp(-Y,ty,t),.066f);
                H3Rod(g,"Art ink",p,q,a,b,.0027f);a=b;
                if(j==2||j==4){float s=(i+j)%2==0?1:-1;H3Relief(g,"Art sage",p,q,new Vector2(b.x+s*w*.071f,b.y+.013f),w*.070f,h*.036f,s*37,.006f);}
            }
            if(motif%4==0){for(int k=0;k<5;k++){float an=k*2*PI/5;H3Relief(g,i==1?"Art rose":"Art cream",p,q,new Vector2(tx+Cos(an)*w*.050f,ty+Sin(an)*h*.041f),w*.040f,h*.030f,k*72,.008f);}H3Relief(g,"Art gold",p,q,new Vector2(tx,ty),w*.027f,h*.023f,0,.01f);}
            else{H3Relief(g,"Art plum",p,q,new Vector2(tx,ty),w*.055f,h*.056f,i*19,.009f);}
        }
    }else if(motif%4==2){
        // Original miniature tidal relief: moon, soft waves and two curved leaf/fish-like forms, no copied motif.
        H3Relief(g,"Art gold",p,q,new Vector2(X*.46f,Y*.53f),w*.070f,w*.070f,0,.007f);
        for(int k=0;k<3;k++){
            Vector3 a=HP(-X,-Y*.65f+k*h*.105f,.066f+k*.0006f);
            for(int j=1;j<=18;j++){float t=j/18f;var b=HP(Lerp(-X,X,t),-Y*.65f+k*h*.105f+h*.034f*Sin(2*PI*t+k*.9f),a.z);H3Rod(g,k==1?"Art sage":"Art blue",p,q,a,b,.006f);a=b;}
        }
        H3Relief(g,"Art blue",p,q,new Vector2(-X*.25f,Y*.17f),w*.116f,h*.042f,12,.010f);
        H3Relief(g,"Art sage",p,q,new Vector2(-X*.62f,Y*.20f),w*.052f,h*.029f,55,.007f);
    }else{
        // Soft pinned notes with an original small pressed leaf, not fake rendered script.
        for(int i=0;i<3;i++){
            float x=(i-1)*X*.40f,y=Sin(i*2.1f)*Y*.34f;
            H3Box(g,i==1?"Art sage":"Art cream",p,q,HP(x,y,.066f),HP(w*.23f,h*.43f,.004f),.001f);
            H3Relief(g,"Art gold",p,q,new Vector2(x,y+h*.175f),.008f,.008f,0,.009f);
            for(int j=0;j<3;j++)H3Rod(g,"Art ink",p,q,HP(x-w*.08f,y-h*.06f-j*.023f,.071f),HP(x+w*(j==2?.04f:.08f),y-h*.06f-j*.023f,.071f),.0014f);
        }
        H3Relief(g,"Art sage",p,q,new Vector2(X*.54f,Y*.85f),w*.081f,h*.03f,-18,.008f);
    }
    hlog.Add($"Frame {g.Name} wall {V3i(p)} size {w:F2}x{h:F2} motif {motif}");
 }
 static void H3Photo(HGroup g,Vector3 baseP,Vector3 facing,float w,float h,int motif){
    var q=Quaternion.LookRotation(facing,Vector3.up)*Quaternion.Euler(-9,0,0);
    var p=baseP+q*HP(0,h*.5f+.01f,0);
    H3Box(g,"Honey oak",p,q,HP(0,0,0),HP(w,h,.027f),.006f);
    H3Box(g,"Art cream",p,q,HP(0,0,.016f),HP(w-.032f,h-.032f,.009f),.002f);
    H3Box(g,"Art paper",p,q,HP(0,0,.023f),HP(w-.055f,h-.055f,.004f),.001f);
    // A hinged backing strut makes it stand on a real existing surface, not float.
    var back=p+q*HP(0,-h*.04f,-.018f);var foot=baseP-facing*.078f+Vector3.up*.007f;
    g.Rod("Smoked oak",back,foot,.013f,12);
    g.Box("Smoked oak",foot,HP(.055f,.012f,.034f),.003f);
    var a=p-q*HP(0,0,.035f);
    if(motif%2==0){
        for(int i=0;i<3;i++){
            float dx=(i-1)*w*.18f,dy=h*.15f+.018f*Sin(i+motif);
            H3Rod(g,"Art ink",a,q,HP(0,-h*.24f,.0655f),HP(dx,dy,.0655f),.0017f);
            H3Relief(g,i==1?"Art rose":"Art sage",a,q,new Vector2(dx,dy),w*.077f,h*.055f,i*37,.003f);
        }
    }else{
        H3Relief(g,"Art gold",a,q,new Vector2(w*.11f,h*.15f),w*.09f,w*.09f,0,.004f);
        for(int i=0;i<3;i++)for(int j=1;j<9;j++){
            float y=-h*.20f+i*h*.065f;float x1=Lerp(-w*.31f,w*.31f,(j-1)/8f),x2=Lerp(-w*.31f,w*.31f,j/8f);
            H3Rod(g,"Art blue",a,q,HP(x1,y+h*.016f*Sin(j-1),.065f),HP(x2,y+h*.016f*Sin(j),.065f),.0018f);
        }
    }
    hlog.Add("Supported tabletop frame "+g.Name+" base="+V3i(baseP)+" size="+w+"x"+h);
 }
 static void H3Shelf(HGroup g,Vector3 guess,Vector3 inward,float width,int style){
    if(!H3Wall(guess,inward,out var p,out var q))return;
    if(Physics.OverlapBox(p+inward*.18f,new Vector3(width*.5f,.16f,.14f),q,1<<9,QueryTriggerInteraction.Ignore).Any(c=>c.name!="Wall")){hlog.Add("Skipped shelf collision "+V3i(p));return;}
    H3Box(g,"Honey oak",p,q,HP(0,0,.155f),HP(width,.043f,.29f),.009f);
    foreach(int s in new[]{-1,1}){
        H3Rod(g,"Aged brass",p,q,HP(s*width*.34f,-.14f,.018f),HP(s*width*.34f,-.017f,.205f),.010f);
        H3Rod(g,"Aged brass",p,q,HP(s*width*.34f,-.14f,.018f),HP(s*width*.34f,-.022f,.018f),.011f);
    }
    if(style==0){
        for(int i=0;i<3;i++){
            var pt=p+q*HP((i-1)*width*.235f,.025f,.135f);float rr=.048f+.007f*i,hh=.14f+.035f*i;
            g.Spin(i==1?"Art sage":"Warm ceramic",pt,(0,0),(rr,0),(rr,hh),(rr*.91f,hh+.009f),(0,hh+.009f));
            g.Spin("Honey oak",pt+Vector3.up*(hh+.010f),(0,0),(rr*1.01f,0),(rr*1.01f,.017f),(0,.019f));
        }
    }else{
        HSpool(g,"Cream linen",p+q*HP(-width*.16f,.061f,.14f),.25f,.19f,.066f);
        HSpool(g,"Rose linen",p+q*HP(-width*.16f,.119f,.14f),.23f,.17f,.053f);
        HVase(g,p+q*HP(width*.29f,.026f,.15f),.42f);
    }
    hlog.Add("Supported wall shelf "+g.Name+" "+V3i(p)+" width="+width.ToString("F2"));
 }
 static Mesh H3Drape(float width,float length,float drop){
    const int w=27,h=42;var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();
    for(int side=0;side<2;side++)for(int j=0;j<=h;j++)for(int i=0;i<=w;i++){
        float x=(i/(float)w-.5f)*width,s=j/(float)h,curl=Pow(Clamp01((s-.44f)/.56f),1.55f);
        float y=-drop*curl+.012f*Sin(i*.42f+s*.8f)*(.4f+curl)+.004f*Sin(s*10+x*7)-(side==0?0:.006f);
        v.Add(HP(x,y,length*(s-.5f)-.14f*curl));uv.Add(new Vector2(x,s*length));
        int k=v.Count-1;if(i*j>0)t.AddRange(side==0?new[]{k-w-2,k-1,k,k-w-2,k,k-w-1}:new[]{k-w-2,k,k-1,k-w-2,k-w-1,k});
    }
    int n=(w+1)*(h+1);void Edge(int a,int b){t.AddRange(new[]{a,b,b+n,a,b+n,a+n});}
    for(int i=0;i<w;i++){Edge(i,i+1);Edge(h*(w+1)+i+1,h*(w+1)+i);}
    for(int j=0;j<h;j++){Edge((j+1)*(w+1),j*(w+1));Edge(j*(w+1)+w,(j+1)*(w+1)+w);}
    var m=new Mesh();m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateTangents();return m;
 }
 static void H3RefineChairs(){
    int n=0;
    foreach(var f in UObj.FindObjectsByType<MeshFilter>()){
        string p=InteriorPath(f.transform);if(!(p.Contains("PH dining_chair_02/model")||p.Contains("H dining side chair/model"))||!f.TryGetComponent<MeshRenderer>(out var r)||!r.enabled||!f.sharedMesh)continue;
        var mesh=H2CopyMesh(f,out var world);var fabric=new List<int>();var wood=new List<int>();
        // The seat skirt's lower seam is below the former arbitrary top-seat height; upholstered
        // triangles stay whole along the skirt, so only the real lower legs receive timber.
        for(int s=0;s<mesh.subMeshCount;s++){
            var tri=mesh.GetTriangles(s);for(int i=0;i<tri.Length;i+=3){float maxY=Max(world[tri[i]].y,Max(world[tri[i+1]].y,world[tri[i+2]].y));
                (maxY<2.956f?wood:fabric).AddRange(new[]{tri[i],tri[i+1],tri[i+2]});
            }
        }
        mesh.name="Chair edge refined "+n;mesh.subMeshCount=2;mesh.SetTriangles(fabric,0,false);mesh.SetTriangles(wood,1,false);
        AssetDatabase.CreateAsset(mesh,H3Dir+mesh.name+".asset");f.sharedMesh=mesh;r.sharedMaterials=new[]{hm["Ivory upholstery"],hm["Honey oak"]};n++;
    }
    hlog.Add("Refined chair upholstery skirts and lower wood leg material on "+n+" meshes");
    var old=hroot.Find("H2 quiet sofa/Ochre woven");if(old)old.GetComponent<MeshRenderer>().enabled=false;
    var g=new HGroup("H3 mended double-sided throw");
    g.Put("Ochre woven",H3Drape(.37f,.96f,.41f),HP(-4.5575f,3.37f,12.931f),Quaternion.Euler(0,-90,0),Vector3.one);g.Save();
 }
 static void H3ArtAndDecor(){
    var g=new HGroup("H3 living cottage gallery");
    H3Frame(g,HP(-6.24f,5.03f,17.34f),Vector3.back,1.40f,.91f,2);
    H3Frame(g,HP(-4.76f,4.95f,17.34f),Vector3.back,.62f,.84f,0);
    H3Frame(g,HP(-3.76f,4.43f,17.34f),Vector3.back,.61f,.68f,1);
    H3Frame(g,HP(-13.505f,4.95f,11.45f),Vector3.right,1.67f,.84f,2);
    H3Frame(g,HP(3.505f,5.53f,15.82f),Vector3.left,.86f,.71f,3);
    H3Photo(g,HP(-1.70f,3.455f,11.62f),Vector3.left,.247f,.306f,0);
    H3Photo(g,HP(-1.19f,3.304f,6.84f),Vector3.forward,.24f,.29f,1);
    g.Save();
    g=new HGroup("H3 bedroom personal botanical gallery");
    H3Frame(g,HP(-16.01f,4.69f,17.34f),Vector3.forward,.73f,.99f,0);
    H3Frame(g,HP(-15.13f,4.54f,17.34f),Vector3.forward,.61f,.72f,1);
    H3Frame(g,HP(-7.835f,4.57f,26.77f),Vector3.left,.70f,.84f,2);
    H3Photo(g,HP(-15.82f,3.179f,27.294f),Vector3.back,.193f,.242f,1);
    g.Save();
    g=new HGroup("H3 study pinboard and botanical");
    H3Frame(g,HP(-7.835f,4.48f,19.41f),Vector3.right,1.10f,.82f,3);
    H3Frame(g,HP(-3.26f,4.71f,28.68f),Vector3.back,.65f,.88f,1);
    H3Frame(g,HP(.14f,4.67f,28.68f),Vector3.back,.65f,.88f,2);
    H3Photo(g,HP(-3.80f,3.425f,23.17f),Vector3.back,.19f,.24f,0);
    g.Save();
    g=new HGroup("H3 kitchen herb and ceramics");
    H3Frame(g,HP(10.65f,4.65f,28.68f),Vector3.back,.93f,.84f,0);
    H3Shelf(g,HP(8.94f,4.42f,17.34f),Vector3.forward,.93f,0);
    g.Save();
    g=new HGroup("H3 bathroom and laundry details");
    H3Frame(g,HP(-22.01f,4.53f,15.8f),Vector3.right,.66f,.88f,1);
    H3Shelf(g,HP(-13.505f,4.59f,14.60f),Vector3.left,.83f,1);
    H3Frame(g,HP(3.505f,4.62f,14.33f),Vector3.right,.91f,.73f,3);
    H3Frame(g,HP(3.505f,4.28f,6.55f),Vector3.right,.42f,.59f,2);
    g.Save();
 }
 public static void ApplyDecorWallH3(){
    var dir=InteriorReviewDirectory();var scene=EditorSceneManager.OpenScene(ScenePath);
    if(!GameObject.Find("Interior decor H")||AssetDatabase.IsValidFolder(H3Dir.TrimEnd('/')))throw new Exception("H2 source missing or H3 already exists");
    AssetDatabase.CreateFolder("Assets/FieldStudio","DecorWallH3");hroot=GameObject.Find("Interior decor H").transform;hm=new();hlog=new();
    H3Mats();H3ReplaceWood();H3RefineChairs();Physics.SyncTransforms();H3ArtAndDecor();
    Physics.SyncTransforms();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("H3 scene save failed");
    File.WriteAllLines(Path.Combine(dir,"H3-Changes.tsv"),hlog);InteriorCollisionAudit(dir,"AfterH3");
    Debug.Log("DECOR_H3 wall composition and fine detail "+hlog.Count);
 }
}


