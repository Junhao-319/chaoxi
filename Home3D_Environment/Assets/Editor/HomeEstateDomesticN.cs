using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.Collections;
using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using UObj=UnityEngine.Object;
using K=Home3DInteractable.Kind;

public static partial class Home3DShowcaseBuilder{
 const string NDir="Assets/FieldStudio/EstateDomesticN2/";
 static MeshRenderer NRenderer(string root,string material){
    return GameObject.Find(root).GetComponentsInChildren<MeshRenderer>().Single(r=>r.enabled&&r.sharedMaterial&&r.sharedMaterial.name==material);
 }
 static Material NStock(string label){var m=AssetDatabase.LoadAssetAtPath<Material>("Assets/FieldStudio/LifeCraftI/"+label+".mat");if(!m)throw new IOException("Missing real furniture finish "+label);return m;}
 static MeshRenderer NPart(Transform root,string name,Mesh source,Vector3 p,Quaternion rotation,Material mat){
    source.name=name;AssetDatabase.CreateAsset(source,NDir+CraftFSafe(name)+".asset");var g=new GameObject(name){layer=13};g.transform.SetParent(root,false);g.transform.SetPositionAndRotation(p,rotation);g.AddComponent<MeshFilter>().sharedMesh=source;var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=mat;return r;
 }
 static MeshRenderer NFace(Transform parent,MeshRenderer original,Vector3 normal,string name,Material material){
    var bounds=original.bounds;var right=Vector3.Cross(Vector3.up,-normal);var nAbs=new Vector3(Mathf.Abs(normal.x),Mathf.Abs(normal.y),Mathf.Abs(normal.z));var sideAbs=new Vector3(Mathf.Abs(right.x),0,Mathf.Abs(right.z));
    Vector3 center=bounds.center+normal*(Vector3.Dot(bounds.extents,nAbs)+.0012f);float half=Vector3.Dot(bounds.extents,sideAbs)*.994f,height=bounds.extents.y*.994f;
    var mesh=new Mesh();mesh.vertices=new[]{-right*half-Vector3.up*height,right*half-Vector3.up*height,right*half+Vector3.up*height,-right*half+Vector3.up*height};mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};mesh.triangles=new[]{0,2,1,0,3,2};mesh.RecalculateNormals();mesh.RecalculateBounds();
    var r=NPart(parent,name,mesh,center,Quaternion.identity,material);r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;return r;
 }
 static IEnumerable<MeshFilter> NInteriorMeshes(Bounds b){
    return UObj.FindObjectsByType<MeshFilter>().Where(f=>f.sharedMesh&&f.GetComponent<MeshRenderer>() is MeshRenderer r&&r.enabled&&r.bounds.Intersects(b)&&new[]{"Cottage","Life interior","Interior decor","Studio","Estate","Workshop","J entry"}.Any(s=>f.transform.root.name.StartsWith(s)));
 }
 static void NTriangles(MeshFilter f,Action<Vector3,Vector3,Vector3> visit){
    using var all=UnityEditor.MeshUtility.AcquireReadOnlyMeshData(f.sharedMesh);var md=all[0];using var points=new NativeArray<Vector3>(md.vertexCount,Allocator.Temp);md.GetVertices(points);
    for(int sub=0;sub<md.subMeshCount;sub++){
      using var indices=new NativeArray<int>(md.GetSubMesh(sub).indexCount,Allocator.Temp);md.GetIndices(indices,sub,true);
      for(int i=0;i+2<indices.Length;i+=3)visit(f.transform.TransformPoint(points[indices[i]]),f.transform.TransformPoint(points[indices[i+1]]),f.transform.TransformPoint(points[indices[i+2]]));
    }
 }
 static float NSupport(float x,float z,float expected,out string owner){
    float best=float.MaxValue,y=0;string part="";var b=new Bounds(new Vector3(x,expected,z),new Vector3(.015f,.4f,.015f));
    foreach(var f in NInteriorMeshes(b))NTriangles(f,(a,c,d)=>{
      var normal=Vector3.Cross(c-a,d-a);if(normal.y<.00000001f)return;
      float ux=c.x-a.x,uz=c.z-a.z,vx=d.x-a.x,vz=d.z-a.z,qx=x-a.x,qz=z-a.z;float den=ux*vz-uz*vx;if(Mathf.Abs(den)<1e-10f)return;
      float s=(qx*vz-qz*vx)/den,t=(ux*qz-uz*qx)/den;if(s<-.0001f||t<-.0001f||s+t>1.0001f)return;
      float height=a.y+s*(c.y-a.y)+t*(d.y-a.y),gap=Mathf.Abs(height-expected);
      if(gap<best&&gap<.15f){best=gap;y=height;part=InteriorPath(f.transform);}
    });
    owner=part;if(part=="")throw new IOException("No actual supporting tabletop at "+x+","+z+" expected "+expected);return y;
 }
 static bool NTriBox(Vector3 aa,Vector3 bb,Vector3 cc,Bounds box){
    var a=aa-box.center;var b=bb-box.center;var c=cc-box.center;var ext=box.extents;
    bool Axis(Vector3 axis){if(axis.sqrMagnitude<1e-14f)return true;float p0=Vector3.Dot(a,axis),p1=Vector3.Dot(b,axis),p2=Vector3.Dot(c,axis),r=Vector3.Dot(ext,new Vector3(Mathf.Abs(axis.x),Mathf.Abs(axis.y),Mathf.Abs(axis.z)));return Mathf.Min(p0,p1,p2)<=r&&Mathf.Max(p0,p1,p2)>=-r;}
    var e=new[]{b-a,c-b,a-c};if(!Axis(Vector3.right)||!Axis(Vector3.up)||!Axis(Vector3.forward)||!Axis(Vector3.Cross(e[0],e[1])))return false;
    foreach(var edge in e)if(!Axis(Vector3.Cross(edge,Vector3.right))||!Axis(Vector3.Cross(edge,Vector3.up))||!Axis(Vector3.Cross(edge,Vector3.forward)))return false;return true;
 }
 static bool NVolumeClear(Bounds box,out string obstruction){
    foreach(var f in NInteriorMeshes(box)){
      bool hit=false;NTriangles(f,(a,b,c)=>{if(!hit&&NTriBox(a,b,c,box))hit=true;});if(hit){obstruction=InteriorPath(f.transform);return false;}
    }
    obstruction="";return true;
 }
 static Home3DInteractable NTrigger(Transform root,string name,K kind,Vector3 position,Vector3 size,string prompt){
    var node=new GameObject(name){layer=10};node.transform.SetParent(root,false);node.transform.position=position;var box=node.AddComponent<BoxCollider>();box.isTrigger=true;box.size=size;
    var a=node.AddComponent<Home3DInteractable>();a.action=kind;a.prompt=prompt;return a;
 }
 static Bounds NWorldBounds(Transform t){var rr=t.GetComponentsInChildren<Renderer>().Where(x=>x.enabled).ToArray();if(rr.Length==0)throw new IOException("Missing real asset geometry "+t.name);var b=rr[0].bounds;foreach(var r in rr)b.Encapsulate(r.bounds);return b;}
 static void NRadio(Transform root,Bounds screen,HomeDomesticUse runtime,List<string> report,out Home3DInteractable use){
    float scale=screen.size.y/.984f;float expected=screen.min.y-.1415f*scale;float x=0,z=0,height=0,wide=.82f;string support="";bool found=false;var attempts=new List<string>();
    foreach(int side in new[]{-1,1}){
      if(found)break;
      foreach(float outward in new[]{.125f,.15f,.174f,.19f,.21f}){
        if(found)break;
        foreach(float depth in new[]{.095f,.055f,.135f,.015f,-.045f}){
          float px=screen.center.x+depth,pz=(side<0?screen.min.z:screen.max.z)+side*outward*scale;
          try{
             float h=NSupport(px,pz,expected,out string part);bool corners=true;
             foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})if(Mathf.Abs(NSupport(px+i*.083f,pz+j*.074f,h,out _)-h)>.018f)corners=false;
             var candidate=new Bounds(new Vector3(px+.018f,h+.102f,pz),new Vector3(.244f,.19f,.20f*wide+.007f));
             string obstruction="";if(!corners||!NVolumeClear(candidate,out obstruction)){attempts.Add($"{px:F3},{pz:F3} support={part} corner={corners} obstruction={obstruction}");continue;}
             x=px;z=pz;height=h;support=part;found=true;break;
          }catch(IOException error){attempts.Add($"{px:F3},{pz:F3} {error.Message}");}
        }
      }
    }
    if(!found){foreach(var attempt in attempts.Take(12))Debug.Log("Radio rejected actual candidate: "+attempt);throw new IOException("No four-corner supported nonintersecting tabletop radio position");}
    var g=new GameObject("N walnut tabletop radio");g.transform.SetParent(root,false);g.transform.position=new Vector3(x,height,z);runtime.radio=g.transform;
    var walnut=NStock("Walnut edge");var brass=NStock("Brushed brass");var rubber=NStock("Dark rubber");var sage=NStock("Sage lacquer");
    void Box(string name,Vector3 at,Vector3 dim,float bevel,Material mat)=>NPart(g.transform,name,CraftFBox(dim,bevel),g.transform.position+at,Quaternion.identity,mat);
    void Spin(string name,Vector3 at,Material mat,params(float,float)[] profile)=>NPart(g.transform,name,CraftFSpin(24,profile),g.transform.position+at,Quaternion.Euler(0,0,-90),mat);
    Box("N radio real wooden enclosure",new Vector3(0,.093f,0),new Vector3(.182f,.186f,.20f),.014f,walnut);
    Box("N inset pale radio front",new Vector3(.092f,.094f,0),new Vector3(.013f,.155f,.181f),.008f,sage);
    Spin("N recessed speaker cone",new Vector3(.101f,.094f,-.023f),rubber,(0,0),(.054f,0),(.063f,.004f),(.056f,.009f),(.025f,.015f),(0,.012f));
    for(int i=-4;i<=4;i++){float z0=i*.011f;float h=2*Mathf.Sqrt(.047f*.047f-z0*z0);Box("N acoustic grille wire "+(i+4),new Vector3(.115f,.094f,z0-.023f),new Vector3(.0028f,h,.0037f),.0007f,brass);}
    Spin("N volume selector",new Vector3(.105f,.127f,.064f),walnut,(0,0),(.018f,0),(.019f,.007f),(.017f,.013f),(0,.015f));
    Spin("N sound selector",new Vector3(.105f,.064f,.064f),brass,(0,0),(.013f,0),(.014f,.006f),(.012f,.013f),(0,.015f));
    var lit=new Material(brass){name="N radio power indicator"};lit.EnableKeyword("_EMISSION");lit.SetColor("_EmissionColor",Color.black);AssetDatabase.CreateAsset(lit,NDir+lit.name+".mat");
    runtime.radioIndicator=NPart(g.transform,"N power lamp",CraftFSpin(16,(0,0),(.006f,0),(.007f,.004f),(0,.006f)),g.transform.position+new Vector3(.108f,.153f,.057f),Quaternion.Euler(0,0,-90),lit);
    g.transform.localScale=new Vector3(1,1,wide);
    use=NTrigger(root,"N radio control",K.Sound,g.transform.position+new Vector3(.13f,.095f,0),new Vector3(.036f,.19f,.184f*wide),"切换音响 · 溪流 / 细雨 / 林风");
    report.Add($"Radio actual supporting top {support} height={height:F4}; real visible volume no triangle intersection; width=.164 m, height=.186 m with real four-corner support; real cone, 9 grille wires, two knobs and LED");
 }
 static void NCook(Transform root,HomeDomesticUse runtime,List<string> report,out Home3DInteractable use){
    var pot=UObj.FindObjectsByType<Transform>().Single(t=>t.name.Contains("Fitted")&&t.name.EndsWith("brass_pot_01")&&Mathf.Abs(t.position.x-11.09f)<.75f&&Mathf.Abs(t.position.z-25.335f)<.9f);var pb=NWorldBounds(pot);
    var stove=UObj.FindObjectsByType<Transform>().Single(t=>t.name.Contains("Fitted")&&t.name.EndsWith("electric_stove"));var sb=NWorldBounds(stove);
    float x=11.34f,z=26.26f,top=NSupport(x,z,3.5155f,out var counter);
    if(!NVolumeClear(new Bounds(new Vector3(x,top+.071f,z),new Vector3(.19f,.126f,.19f)),out var obstruction))throw new IOException("Prep cup cannot fit actual counter "+obstruction);
    var cup=new GameObject("N two-berry preparation cup");cup.transform.SetParent(root,false);cup.transform.position=new Vector3(x,top,z);runtime.ingredientCup=cup;
    var ceramic=NStock("Off-white porcelain");var red=NStock("Tomato flesh");var brown=NStock("Oak joinery");
    NPart(cup.transform,"N genuine hollow berry bowl",CraftFSpin(30,(0,0),(.032f,0),(.065f,.013f),(.085f,.062f),(.081f,.067f),(.073f,.059f),(.055f,.018f),(0,.015f)),cup.transform.position,Quaternion.identity,ceramic);
    var berryMesh=UObj.Instantiate(Resources.GetBuiltinResource<Mesh>("Sphere.fbx"));berryMesh.name="N actual harvested raspberry berry";AssetDatabase.CreateAsset(berryMesh,NDir+berryMesh.name+".asset");
    for(int i=0;i<6;i++){var a=new GameObject("Prepared berry "+i){layer=13};a.transform.SetParent(cup.transform,false);float angle=i*2.39996f;a.transform.localPosition=new Vector3(Mathf.Cos(angle)*.028f,.032f+.012f*(i%2),Mathf.Sin(angle)*.028f);a.transform.localScale=Vector3.one*.030f;a.AddComponent<MeshFilter>().sharedMesh=berryMesh;a.AddComponent<MeshRenderer>().sharedMaterial=red;}
    var jar=new GameObject("N served berry preserve");jar.transform.SetParent(root,false);jar.transform.position=cup.transform.position;runtime.servedJar=jar;
    NPart(jar.transform,"N open handmade preserve crock",CraftFSpin(36,(0,0),(.052f,0),(.068f,.009f),(.073f,.073f),(.065f,.10f),(.071f,.104f),(.062f,.108f),(.055f,.099f),(.061f,.073f),(.055f,.017f),(0,.012f)),jar.transform.position,Quaternion.identity,ceramic);
    var berry=new Material(red){name="N actual reduced berry preserve"};berry.color=new Color(.29f,.035f,.052f);berry.SetFloat("_Smoothness",.43f);AssetDatabase.CreateAsset(berry,NDir+berry.name+".mat");
    runtime.mealSurface=NPart(jar.transform,"N real preserve meniscus",CraftFSpin(32,(0,.076f),(.041f,.077f),(.059f,.081f),(.059f,.078f),(0,.077f)),jar.transform.position,Quaternion.identity,berry);
    cup.SetActive(false);jar.SetActive(false);
    var steam=new GameObject("N steam rising from actual pot lid split");steam.transform.SetParent(root,false);steam.transform.position=new Vector3(pb.center.x+.055f,pb.max.y-.04f,pb.center.z);steam.transform.rotation=Quaternion.Euler(-90,0,0);
    var ps=steam.AddComponent<ParticleSystem>();ps.Stop();var main=ps.main;main.playOnAwake=false;main.startLifetime=new ParticleSystem.MinMaxCurve(.8f,1.6f);main.startSpeed=.17f;main.startSize=new ParticleSystem.MinMaxCurve(.08f,.16f);
    var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.radius=.026f;shape.angle=12;var emission=ps.emission;emission.rateOverTime=12;var size=ps.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,.22f,1,1));var noise=ps.noise;noise.enabled=true;noise.strength=.07f;
    var steamMat=new Material(Shader.Find("Home/Flame")){name="N gentle real cooking steam"};steamMat.SetColor("_Tint",new Color(.69f,.72f,.73f,.093f));AssetDatabase.CreateAsset(steamMat,NDir+steamMat.name+".mat");steam.GetComponent<ParticleSystemRenderer>().sharedMaterial=steamMat;runtime.cookingSteam=ps;
    use=NTrigger(root,"N fruit cooking station",K.Cook,new Vector3(sb.min.x-.038f,pb.center.y-.08f,pb.center.z),new Vector3(.049f,.43f,Mathf.Min(.52f,sb.size.z*.84f)),"准备红莓 · 清洗 / 熬煮 / 盛出");
    report.Add($"Kitchen real counter {counter} support y={top:F4}; two alternate real supported vessels (ingredient / finished preserve); actual existing stove bounds={sb}, original covered pot bounds={pb}; steam at actual lid seam, no fake plate");
 }
 static void NSeparateEntryRail(List<string> note){
    var h=GameObject.Find("Interior decor H").transform.Find("Welcoming entry");var rail=h.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled&&(r.name=="Honey oak"||r.name=="Aged brass")).ToArray();
    if(rail.Length!=2)throw new IOException("Original entry rail parts no longer match");var first=rail[0].bounds;foreach(var r in rail)first.Encapsulate(r.bounds);
    if(first.min.x< -8.80f||first.max.x> -7.55f||first.min.y<3.9f||first.max.y>4.24f)throw new IOException("Unexpected rail geometry extent");
    foreach(var r in rail)r.transform.position+=Vector3.left*.19f;
    var end=rail[0].bounds;foreach(var r in rail)end.Encapsulate(r.bounds);
    var mirror=UObj.FindObjectsByType<Transform>().Single(t=>t.name.Contains("Fitted")&&t.name.EndsWith("ornate_mirror_01"));var mirrorBounds=NWorldBounds(mirror);
    float gap=mirrorBounds.min.x-end.max.x;if(gap<.035f)throw new IOException("Entry rail and mirror still overlap in elevation: "+gap);
    var j=GameObject.Find("Life interior I").transform.Find("J entry craft and storage");int moved=0,parts=0;
    foreach(var f in j.GetComponentsInChildren<MeshFilter>()){
      var old=f.sharedMesh;if(!old||!old.isReadable)continue;var verts=old.vertices;int count=0;
      for(int i=0;i<verts.Length;i++){
        var p=f.transform.TransformPoint(verts[i]);if(p.x< -8.59f||p.x> -7.72f||p.y<3.42f||p.y>4.27f||p.z<6.33f||p.z>6.71f)continue;
        verts[i]=f.transform.InverseTransformPoint(p+Vector3.left*.19f);count++;
      }
      if(count==0)continue;var clone=UObj.Instantiate(old);clone.name="N entry supported rail articles "+parts;clone.vertices=verts;clone.RecalculateBounds();AssetDatabase.CreateAsset(clone,NDir+clone.name+".asset");f.sharedMesh=clone;parts++;moved+=count;
    }
    if(parts<3||moved<300)throw new IOException("Actual bag/scarf pieces not selected");
    note.Add($"Real entry rail projected separation from mirror after .19m shift={gap:F3}m; both rail/hardware renderers and their original canvas bag/scarf meshes shifted together ({moved} vertices in {parts} saved parts), no old meshes overwritten.");
 }
 public static void ApplyEstateDomesticN(){
    string dir=InteriorReviewDirectory();var scene=EditorSceneManager.OpenScene(ScenePath);if(AssetDatabase.IsValidFolder(NDir.TrimEnd('/')))throw new IOException("N already applied");AssetDatabase.CreateFolder("Assets/FieldStudio","EstateDomesticN2");
    var report=new List<string>();NSeparateEntryRail(report);var root=new GameObject("N real home devices and kitchen routines").transform;var runtime=Camera.main.gameObject.AddComponent<HomeDomesticUse>();Camera.main.gameObject.AddComponent<Home3DPhotoMode>();
    var tv=NRenderer("Cottage • media","Midnight TV");var desk=NRenderer("Cottage • writing nook","Midnight TV");var display=new Material(Shader.Find("Home/House display")){name="N actual powered screen"};AssetDatabase.CreateAsset(display,NDir+display.name+".mat");
    runtime.television=NFace(root,tv,Vector3.right,"N television actual display face",display);runtime.deskMonitor=NFace(root,desk,Vector3.back,"N working desktop display face",display);
    var tb=runtime.television.bounds;var db=runtime.deskMonitor.bounds;
    var tvUse=NTrigger(root,"N television controls",K.Television,tb.center+Vector3.right*.10f,new Vector3(.045f,tb.size.y*.94f,tb.size.z*.96f),"切换电视 · 庭院 / 山谷 / 关闭");
    var deskUse=UObj.FindObjectsByType<Home3DInteractable>().Single(a=>a.action==K.Book&&a.prompt=="读日记"&&a.transform.root.name=="Cottage • writing nook");deskUse.action=K.Desk;deskUse.prompt="书桌手帐 · 翻页与写字";EditorUtility.SetDirty(deskUse);
    runtime.deskEye=db.center+Vector3.back*1.14f+Vector3.up*.13f;runtime.deskLook=db.center+Vector3.down*.25f;
    NRadio(root,tv.bounds,runtime,report,out var sound);NCook(root,runtime,report,out var cook);
    Physics.SyncTransforms();var door=UObj.FindObjectsByType<Home3DInteractable>().First(a=>a.action==K.Door);var old=door.pivot.localRotation;door.pivot.localRotation=Quaternion.Euler(0,-97,0);Physics.SyncTransforms();var map=new HomeEstateGrid(Camera.main.transform.position);
    foreach(var t in new[]{tvUse,deskUse,sound,cook}){
       var dirOffset=t.action==K.Television||t.action==K.Sound?Vector3.right:t.action==K.Cook?Vector3.left:Vector3.zero;
       int index=map.Ray(t,out var eye,out float sight);
       for(int i=0;i<3&&index<0&&dirOffset.sqrMagnitude>.1f;i++){t.transform.position+=dirOffset*.055f;Physics.SyncTransforms();index=map.Ray(t,out eye,out sight);}
       if(index<0)throw new IOException("New real user control is not ray-visible "+t.name);
       report.Add($"{t.action} real connected user eye={V3i(eye)} rayDistance={sight:F3}; target={V3i(t.transform.position)}");
    }
    door.pivot.localRotation=old;Physics.SyncTransforms();EditorUtility.SetDirty(runtime);File.WriteAllLines(Path.Combine(dir,"N-Changes.tsv"),report);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("N scene save failure");
    Debug.Log("ESTATE_DOMESTIC_N actual home devices complete "+report.Count);
 }
}