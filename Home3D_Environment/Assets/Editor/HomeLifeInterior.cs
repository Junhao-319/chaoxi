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
 const string LifeIDir="Assets/FieldStudio/LifeCraftI/";
 static Dictionary<string,Material> im;
 static List<string> ilog;
 static Transform iroot;
 static readonly Vector3 IFloor=new(0,2.5886f,0);
 static Material IMat(string name,string src,Color color,float smooth,float bump,float tile=1){
    var old=AssetDatabase.LoadAssetAtPath<Material>(NaturalDir+src+".mat");
    if(!old)throw new Exception("Missing licensed PBR finish "+src);
    var m=new Material(old){name=name};m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",smooth);m.SetFloat("_BumpScale",bump);
    if(m.GetTexture("_BaseMap"))m.SetTextureScale("_BaseMap",new Vector2(tile,tile));
    if(m.GetTexture("_BumpMap"))m.SetTextureScale("_BumpMap",new Vector2(tile,tile));
    AssetDatabase.CreateAsset(m,LifeIDir+name+".mat");im[name]=m;return m;
 }
 static Material IPlain(string name,Color color,float smooth,float metal=0){
    var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};m.color=color;m.SetFloat("_Smoothness",smooth);m.SetFloat("_Metallic",metal);
    AssetDatabase.CreateAsset(m,LifeIDir+name+".mat");im[name]=m;return m;
 }
 static void IMaterials(){
    IMat("Oak joinery","Pale ash",HC(1.15f,1.03f,.85f),.38f,.32f,1.45f);
    IMat("Walnut edge","Recessed walnut",HC(1.27f,1.08f,.83f),.32f,.40f,1.6f);
    IMat("Natural oak panel","Oiled casing",HC(1.24f,1.11f,.90f),.36f,.36f,1.3f);
    IMat("Warm marble","Pearl counter",HC(1.23f,1.15f,1.02f),.35f,.22f,1.25f);
    IMat("Oat upholstery","Cloud flax",HC(.94f,.83f,.69f),.20f,.39f,2.7f);
    IMat("Ivory cotton","Cloud flax",HC(1.20f,1.10f,.96f),.21f,.37f,2.8f);
    IMat("Muted pink linen","Cloud flax",HC(1.04f,.68f,.61f),.18f,.34f,2.5f);
    IMat("Moss wool","Sage twill",HC(1.03f,1.25f,.99f),.20f,.51f,2.45f);
    IMat("Natural mustard","Oat linen",HC(1.04f,.81f,.50f),.20f,.43f,2.6f);
    IMat("Rug wool field","Cloud flax",HC(1.02f,.90f,.72f),.14f,.44f,3.0f);
    IMat("Rug wool accent","Sage twill",HC(.83f,1.06f,.87f),.13f,.42f,3.0f);
    IPlain("Milk lacquer",HC(.85f,.79f,.675f),.32f);
    IPlain("Sage lacquer",HC(.58f,.68f,.51f),.32f);
    IPlain("Warm ceramic",HC(.80f,.65f,.48f),.43f);
    IPlain("Off-white porcelain",HC(.86f,.81f,.70f),.50f);
    IPlain("Muted teal ceramic",HC(.40f,.56f,.49f),.48f);
    IPlain("Rim glaze",HC(.48f,.36f,.23f),.42f);
    IPlain("Brushed brass",HC(.57f,.36f,.18f),.52f,.77f);
    IPlain("Nickel metal",HC(.57f,.58f,.56f),.56f,.78f);
    IPlain("Dark rubber",HC(.18f,.16f,.14f),.29f);
    IPlain("Wicker",HC(.61f,.45f,.27f),.23f);
    IPlain("Flour paper",HC(.77f,.68f,.49f),.25f);
    IPlain("Bottle cream",HC(.81f,.77f,.59f),.35f);
    IPlain("Bottle sage",HC(.48f,.62f,.49f),.41f);
    IPlain("Soap rose",HC(.77f,.52f,.46f),.30f);
    IPlain("Bread crust",HC(.66f,.39f,.17f),.22f);
    IPlain("Bread crumb",HC(.88f,.75f,.47f),.19f);
    IPlain("Orange peel",HC(.83f,.45f,.15f),.30f);
    IPlain("Leaf fresh",HC(.30f,.47f,.20f),.28f);
    IPlain("Tomato flesh",HC(.77f,.25f,.19f),.35f);
    IPlain("Cheese pale",HC(.94f,.81f,.48f),.24f);
    IPlain("Tea amber",HC(.39f,.24f,.12f),.70f);
    IPlain("Ink brown",HC(.30f,.22f,.16f),.22f);
    IPlain("Paper cream",HC(.91f,.86f,.74f),.22f);
    im["Lamp silk"]=AssetDatabase.LoadAssetAtPath<Material>(MatDir+"/Lamp silk.mat");
 }
 sealed class IGroup {
    public readonly string name;
    readonly Dictionary<string,List<CombineInstance>> parts=new();
    readonly List<Mesh> temp=new();
    public IGroup(string n){name=n;}
    public void Put(string mat,Mesh mesh,Vector3 p,Quaternion q,Vector3 size){
        if(!parts.TryGetValue(mat,out var list))parts[mat]=list=new();
        list.Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.TRS(p,q,size)});temp.Add(mesh);
    }
    public void Box(string mat,Vector3 p,Vector3 size,float rad=.016f,float yaw=0)=>Put(mat,CraftFBox(size,rad),p,Quaternion.Euler(0,yaw,0),Vector3.one);
    public void Spin(string mat,Vector3 p,params (float,float)[] profile)=>Put(mat,CraftFSpin(36,profile),p,Quaternion.identity,Vector3.one);
    public void Rod(string mat,Vector3 a,Vector3 b,float rad=.010f,int sides=14){
        float len=Vector3.Distance(a,b);if(len<.001f)return;
        Put(mat,CraftFSpin(sides,(0,0),(rad,0),(rad,len),(0,len)),a,Quaternion.FromToRotation(Vector3.up,b-a),Vector3.one);
    }
    public void Pillow(string mat,Vector3 p,Quaternion q,Vector3 size,int seed)=>Put(mat,H2SoftPillow(seed),p,q,size);
    public void Save(){
        var g=new GameObject(name);g.transform.SetParent(iroot,false);
        foreach(var kv in parts){
            int vertices=kv.Value.Sum(x=>x.mesh.vertexCount);var m=new Mesh{name=name+" "+kv.Key,indexFormat=vertices>65530?IndexFormat.UInt32:IndexFormat.UInt16};m.CombineMeshes(kv.Value.ToArray(),true,true);m.RecalculateBounds();
            AssetDatabase.CreateAsset(m,LifeIDir+CraftFSafe(m.name)+".asset");var o=new GameObject(kv.Key);o.transform.SetParent(g.transform,false);
            o.AddComponent<MeshFilter>().sharedMesh=m;var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=im[kv.Key];r.receiveShadows=true;r.shadowCastingMode=ShadowCastingMode.On;
            ilog.Add($"Mesh {name}/{kv.Key} pieces={kv.Value.Count} verts={m.vertexCount}");
        }
        foreach(var m in temp.Distinct())UObj.DestroyImmediate(m);
    }
 }
 static void ICollider(string label,Vector3 p,Vector3 size,float yaw=0){
    var go=new GameObject(label){layer=9};go.transform.SetParent(iroot,false);go.transform.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));go.AddComponent<BoxCollider>().size=size;
    ilog.Add("Physical "+label+" "+V3i(p)+" size="+V3i(size));
 }
 static Transform IChild(string root,string child,float x,float z){
    var t=HNearest(root,child,x,z);if(!t||Vector2.Distance(new Vector2(t.position.x,t.position.z),new Vector2(x,z))>.15f)throw new Exception($"Missing actual group {root}/{child} {x},{z}");
    return t;
 }
 static void IMove(Transform t,Vector3 d,string reason){
    var old=t.position;t.position+=d;ilog.Add("Move "+InteriorPath(t)+" "+V3i(old)+" -> "+V3i(t.position)+" "+reason);
 }
 static void IGap(string root,string name,float x,float z,Vector3 normal,float wall,float movement){
    var t=IChild(root,name,x,z);var renderers=t.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled).ToArray();
    if(renderers.Length==0)throw new Exception("Furniture has no visible renderer "+name);var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
    float edge=normal.x>0?bounds.max.x:normal.x<0?bounds.min.x:normal.z>0?bounds.max.z:bounds.min.z;
    float before=Abs(wall-edge);IMove(t,normal*movement,"Wall gap "+before.ToString("F3")+"m->"+Abs(before-movement).ToString("F3")+"m");
    // Move any independent decor siblings that actually sit inside the footprint above the cabinet.
    var parent=t.parent;
    foreach(Transform child in parent){
        if(child==t||child.GetComponentInChildren<Home3DInteractable>()||child.GetComponentInChildren<BoxCollider>())continue;
        var a=child.position;
        if(a.y>bounds.min.y+.6f&&a.y<bounds.max.y+.45f&&a.x>bounds.min.x-.02f&&a.x<bounds.max.x+.02f&&a.z>bounds.min.z-.02f&&a.z<bounds.max.z+.02f)IMove(child,normal*movement,"attached cabinet contents");
    }
 }
 static void IRegion(MeshFilter f,Func<Vector3,bool> inside,Vector3 d,bool remove=false){
    if(!f||!f.sharedMesh||!f.sharedMesh.isReadable||!f.TryGetComponent<MeshRenderer>(out var r)||!r.enabled)return;
    var src=f.sharedMesh;var v=src.vertices;var sel=new bool[v.Length];int n=0;
    for(int i=0;i<v.Length;i++)if(inside(f.transform.TransformPoint(v[i]))){sel[i]=true;n++;}
    if(n==0)return;
    // A region may include a welded object crossing a bounding plane. Include all its connected vertices
    // only if the expanded group remains local; otherwise refuse the operation before scene save.
    if(!remove){
        int crosses=0;for(int s=0;s<src.subMeshCount;s++){var t=src.GetTriangles(s);for(int i=0;i<t.Length;i+=3){int k=(sel[t[i]]?1:0)+(sel[t[i+1]]?1:0)+(sel[t[i+2]]?1:0);if(k is 1 or 2)crosses++;}}
        if(crosses>0){ilog.Add("Ignored partial welded region "+InteriorPath(f.transform)+" crossed triangles "+crosses);return;}
    }
    var copy=UObj.Instantiate(src);copy.name="Life region "+ilog.Count+" "+CraftFSafe(f.name);
    if(remove){
        int remaining=0;for(int s=0;s<src.subMeshCount;s++){var t=src.GetTriangles(s);var keep=new List<int>();for(int i=0;i<t.Length;i+=3){if(sel[t[i]]&&sel[t[i+1]]&&sel[t[i+2]])continue;keep.AddRange(new[]{t[i],t[i+1],t[i+2]});}copy.SetTriangles(keep,s,false);remaining+=keep.Count;}
        if(remaining==0){r.enabled=false;UObj.DestroyImmediate(copy);ilog.Add("Hide obsolete "+InteriorPath(f.transform));return;}
    }else{
        for(int i=0;i<v.Length;i++)if(sel[i])v[i]=f.transform.InverseTransformPoint(f.transform.TransformPoint(v[i])+d);copy.vertices=v;
    }
    copy.RecalculateBounds();AssetDatabase.CreateAsset(copy,LifeIDir+copy.name+".asset");f.sharedMesh=copy;ilog.Add((remove?"Extract old ":"Shift region ")+InteriorPath(f.transform)+" selected verts="+n);
 }
 static void IRegionRoot(Transform t,Func<Vector3,bool> sel,Vector3 d,bool remove=false){
    if(!t)return;foreach(var f in t.GetComponentsInChildren<MeshFilter>())IRegion(f,sel,d,remove);
 }
 static void IFinishRenderer(MeshRenderer r,string oldName,string newName){
    if(!r||!r.enabled)return;var mats=r.sharedMaterials;bool changed=false;
    for(int i=0;i<mats.Length;i++)if(mats[i]&&mats[i].name==oldName){mats[i]=im[newName];changed=true;}
    if(changed)r.sharedMaterials=mats;
 }
 static void IRug(IGroup g,float x,float z,float w,float d,string border="Rug wool accent"){
    float y=2.5865f;
    g.Box(border,HP(x,y+.011f,z),HP(w,.022f,d),.009f);
    g.Box("Rug wool field",HP(x,y+.022f,z),HP(w-.14f,.010f,d-.14f),.004f);
    // Sideline is actual woven binding; the finer physical fringe is retained only at two ends.
    foreach(int s in new[]{-1,1}){
        g.Box("Ivory cotton",HP(x+s*(w*.5f-.040f),y+.024f,z),HP(.013f,.004f,d-.11f),.0015f);
        g.Box("Ivory cotton",HP(x,y+.024f,z+s*(d*.5f-.040f)),HP(w-.11f,.004f,.013f),.0015f);
        int n=CeilToInt(w/.062f);for(int j=0;j<n;j++){float px=x-w*.5f+.035f+j*(w-.07f)/(n-1);
            g.Rod("Ivory cotton",HP(px,y+.006f,z+s*(d*.5f-.004f)),HP(px+.009f*Sin(j*1.7f),y+.006f,z+s*(d*.5f+.035f+.012f*Sin(j*2.2f))),.003f,6);}
    }
 }
 static void IBook(IGroup g,Vector3 p,float w,float depth,float h,float yaw,string cover){
    var q=Quaternion.Euler(0,yaw,0);
    void Part(string mat,Vector3 local,Vector3 size,float rad)=>g.Put(mat,CraftFBox(size,rad),p+q*local,q,Vector3.one);
    Part("Paper cream",HP(0,h*.5f,0),HP(w-.008f,h*.77f,depth-.012f),.0015f);
    foreach(int s in new[]{-1,1})Part(cover,HP(0,h*.5f+s*h*.455f,0),HP(w,h*.12f,depth),.002f);
    Part(cover,HP(-w*.48f,h*.5f,0),HP(.012f,h,depth),.003f);
    foreach(int j in new[]{1,2,3})Part("Ink brown",HP(.001f,h*.19f*j,-depth*.495f),HP(w-.015f,.0008f,.0018f),.0002f);
 }
 static void IFold(IGroup g,Vector3 p,float w,float d,float thickness,string mat,int seed){
    var q=Quaternion.Euler(0,seed*3.1f,0);g.Put(mat,CraftFBox(HP(w,thickness,d),thickness*.43f),p+HP(0,thickness*.5f,0),q,Vector3.one);
    foreach(int s in new[]{-1,1}){var a=p+q*HP(-w*.44f,thickness*.72f,s*d*.436f);var b=p+q*HP(w*.44f,thickness*.72f,s*d*.436f);g.Rod("Ivory cotton",a,b,.0026f,8);}
 }

 static void ILamp(IGroup g,Vector3 p,float scale,float power,Vector3 aim){
    g.Spin("Warm ceramic",p,(0,0),(.112f*scale,0),(.148f*scale,.022f*scale),(.13f*scale,.08f*scale),(.10f*scale,.16f*scale),(.05f*scale,.31f*scale),(.042f*scale,.33f*scale),(0,.33f*scale));
    g.Rod("Brushed brass",p+Vector3.up*.31f*scale,p+Vector3.up*.53f*scale,.012f*scale);
    // True open-bottom lampshade, not a filled cone. Two separate faces with fabric thickness.
    const int n=72;var v=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
    var rings=new[]{(.21f*scale,.38f*scale),(.202f*scale,.40f*scale),(.117f*scale,.65f*scale),(.11f*scale,.67f*scale)};
    for(int side=0;side<2;side++)for(int j=0;j<4;j++)for(int k=0;k<=n;k++){
        float a=2*PI*k/n,r=rings[j].Item1+.0035f*scale*Cos(a*24)-(side==1?.004f*scale:0);
        v.Add(HP(r*Cos(a),rings[j].Item2,r*Sin(a)));uv.Add(new Vector2(k/(float)n,rings[j].Item2));
        int i=v.Count-1;if(j*k>0){int prev=i-n-1;tris.AddRange(side==0?new[]{prev-1,i-1,i,prev-1,i,prev}:new[]{prev-1,i,i-1,prev-1,prev,i});}
    }
    var m=new Mesh();m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(tris,0);m.RecalculateNormals();m.RecalculateTangents();
    g.Put("Lamp silk",m,p,Quaternion.identity,Vector3.one);
    g.Spin("Brushed brass",p,(.208f*scale,.379f*scale),(.213f*scale,.379f*scale),(.213f*scale,.388f*scale),(.206f*scale,.388f*scale),(.208f*scale,.379f*scale));
    var l=new GameObject("Candlelight").AddComponent<Light>();l.transform.SetParent(iroot,false);l.transform.position=p+Vector3.up*.365f*scale;l.transform.rotation=Quaternion.LookRotation(aim);
    l.type=LightType.Spot;l.spotAngle=111;l.innerSpotAngle=49;l.range=3.85f;l.intensity=power;l.color=HC(1,.82f,.62f);l.shadows=LightShadows.None;
    ilog.Add("Real shaded task lamp "+V3i(l.transform.position));
 }
 static void ILiving(){
    var h=GameObject.Find("Interior decor H").transform;var delta=HP(-3.80f,0,0);
    IMove(GameObject.Find("Cottage • Sofa").transform,delta,"physical sofa and seat action");
    IMove(GameObject.Find("Cottage • Coffee table").transform,delta,"entire active tea set, kettle and interaction");
    IMove(GameObject.Find("Cottage • Floor lamp").transform,delta,"existing floor lamp and light source");
    foreach(Transform t in GameObject.Find("Workshop joinery").transform)if(t.name.Contains("Cottage • Floor lamp"))IMove(t,delta,"matched lamp fabric and hardware");
    foreach(string n in new[]{"H2 quiet sofa","H3 mended double-sided throw"})IMove(h.Find(n),delta,"actual soft sofa mesh");
    var nat=GameObject.Find("Estate • natural surfaces").transform;
    foreach(Transform t in nat)if(t.name.StartsWith("Welted seat"))IMove(t,delta,"original sculpted seat cushion");
    var living=h.Find("Living conversation");
    foreach(var f in living.GetComponentsInChildren<MeshFilter>()){
        if(f.name is "Wool border" or "Wool main" or "Cream linen")IRegion(f,p=>p.y<2.649f,new Vector3(),true);
        IRegion(f,p=>p.x>-4.96f&&p.x<-3.76f&&Abs(p.z-11.886f)<1.29f&&p.y>=2.58f,delta);
        IRegion(f,p=>p.x>-6.06f&&p.x<-5.20f&&Abs(p.z-11.886f)<.78f&&p.y>3.04f,delta);
    }
    // Two existing armchairs become actual inward-facing companions of the relocated sofa.
    IMove(IChild("Studio • collected furniture","Collection • painted_wooden_stool",-10.33f,10.04f),HP(5.58f,0,1.12f),"reuse in reading nook");
    IMove(IChild("Studio • collected furniture","Collection • modern_arm_chair_01",-8.12f,13.28f),HP(-2.20f,0,-.03f),"inward conversation");
    IMove(IChild("Studio • collected furniture","Collection • modern_arm_chair_01",-8.17f,10.27f),HP(-2.15f,0,-.16f),"inward conversation");
    var sideD=HP(-1.59f,0,-.09f);
    IMove(IChild("Studio • collected furniture","Collection • side_table_01",-9.23f,14.21f),sideD,"armchair side lamp group");
    IMove(h.Find("Evening task lights"),sideD,"real matching lamp geometry");
    foreach(var l in UObj.FindObjectsByType<Light>())if(l.name=="Candlelight"&&Abs(l.transform.position.x+9.23f)<.06f&&Abs(l.transform.position.z-14.21f)<.07f)IMove(l.transform,sideD,"matching actual light");
    var rt=IChild("Studio • collected furniture","Collection • coffee_table_round_01",-9.80f,11.73f);var rd=HP(5.20f,0,.67f);IMove(rt,rd,"reuse side round tea table for rocker nook");
    IRegionRoot(living,p=>Abs(p.x+9.80f)<.21f&&Abs(p.z-11.73f)<.21f&&p.y>2.90f&&p.y<3.58f,rd);
    IMove(IChild("Studio • collected furniture","Collection • Rockingchair_01",-6.25f,14.47f),HP(1.35f,0,-1.12f),"reading rocker grouping");
    var od=HP(-.44f,0,-1.34f);IMove(IChild("Studio • collected furniture","Collection • side_table_tall_01",-5.21f,14.56f),od,"reading side table");
    IMove(IChild("Studio • collected furniture","Collection • vintage_oil_lamp",-5.21f,14.56f),od,"lamp retained on moved side table");
    IGap("Studio • collected furniture","Collection • chinese_cabinet",-8.31f,16.69f,Vector3.forward,17.1564f,.13f);
    IGap("Studio • crafted furnishings","Fitted • painted_wooden_bench",-10.88f,16.50f,Vector3.forward,17.1564f,.24f);
    // Rich real PBR textiles on selected upholstery, not a global wash of the entire room.
    foreach(var r in h.Find("H2 quiet sofa").GetComponentsInChildren<MeshRenderer>()){
        IFinishRenderer(r,"Oat fabric","Oat upholstery");IFinishRenderer(r,"Rose linen","Muted pink linen");IFinishRenderer(r,"Sage cloth","Moss wool");IFinishRenderer(r,"Cream linen","Ivory cotton");
    }
    foreach(var r in h.Find("H3 mended double-sided throw").GetComponentsInChildren<MeshRenderer>())IFinishRenderer(r,"Ochre woven","Natural mustard");
    foreach(Transform t in nat)if(t.name.StartsWith("Welted seat"))IFinishRenderer(t.GetComponent<MeshRenderer>(),"Oat fabric","Oat upholstery");
    var coffee=GameObject.Find("Cottage • Coffee table");
    foreach(var r in coffee.GetComponentsInChildren<MeshRenderer>())if(InteriorPath(r.transform).Contains("PH modern_coffee_table_01"))r.enabled=false;
    var solid=coffee.GetComponentsInChildren<BoxCollider>().First(c=>!c.GetComponent<Home3DInteractable>());solid.size=new Vector3(1.44f,.51f,.84f);
    // Local root is rotated in the original Cottage plan; preserve its orientation and derive world collider size.
    if(solid.bounds.size.x>solid.bounds.size.z)solid.size=new Vector3(.84f,.51f,1.44f);
    var g=new IGroup("I conversation and tea");
    IRug(g,-9.10f,11.89f,3.40f,4.48f);
    float x=-9.442f,z=11.886f;
    g.Box("Oak joinery",HP(x,3.060f,z),HP(.84f,.057f,1.48f),.027f);
    g.Box("Walnut edge",HP(x,3.019f,z),HP(.77f,.044f,1.41f),.018f);
    foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1}){
        var p=HP(x+a*.305f,2.5886f,z+b*.595f);
        g.Spin("Walnut edge",p,(.026f,0),(.034f,.025f),(.027f,.07f),(.035f,.23f),(.040f,.37f),(.038f,.41f));
    }
    g.Box("Oak joinery",HP(x,2.762f,z),HP(.64f,.038f,1.20f),.013f);
    IBook(g,HP(x+.01f,2.782f,z-.17f),.24f,.18f,.039f,9,"Muted pink linen");
    IBook(g,HP(x-.01f,2.821f,z-.16f),.21f,.15f,.025f,-8,"Moss wool");
    IBook(g,HP(x-.11f,3.0895f,z+.49f),.145f,.105f,.016f,-11,"Paper cream");
    // Small real biscuit plate at the spare table end, clear of the animated tea service.
    var p2=HP(x+.22f,3.0895f,z+.53f);
    g.Spin("Off-white porcelain",p2,(0,0),(.053f,0),(.074f,.006f),(.080f,.021f),(.071f,.022f),(.048f,.009f),(0,.009f));
    for(int j=0;j<2;j++){
        var p=p2+HP((j-.5f)*.046f,.013f,(j-.5f)*.029f);
        g.Spin("Bread crumb",p,(0,0),(.026f,0),(.030f,.007f),(.026f,.012f),(0,.012f));
        for(int k=0;k<5;k++)g.Box("Bread crust",p+HP(.013f*Cos(k*1.84f+j),.013f,.013f*Sin(k*1.84f+j)),HP(.0035f,.0018f,.0035f),.0007f);
    }
    // Low console physically fits behind the sofa, creates a readable circulation boundary.
    x=-7.38f;z=11.886f;
    g.Box("Oak joinery",HP(x,3.306f,z),HP(.38f,.055f,2.05f),.018f);
    foreach(int s in new[]{-1,1})g.Box("Milk lacquer",HP(x,2.971f,z+s*.99f),HP(.35f,.66f,.047f),.010f);
    g.Box("Oak joinery",HP(x,2.773f,z),HP(.34f,.035f,1.95f),.010f);
    g.Box("Oak joinery",HP(x,3.029f,z),HP(.34f,.035f,1.95f),.010f);
    g.Box("Sage lacquer",HP(x,2.99f,z),HP(.30f,.51f,.038f),.006f);
    for(int i=0;i<6;i++)IBook(g,HP(x-.034f,3.052f,z-.73f+i*.13f),.21f,.12f,.016f+(i%3)*.007f,0,i%3==0?"Muted pink linen":i%3==1?"Moss wool":"Paper cream");
    ILamp(g,HP(x,3.335f,z+.69f),.86f,3.15f,Vector3.down+Vector3.right*.25f);
    g.Save();ICollider("Conversation back console",HP(x,2.972f,z),HP(.38f,.767f,2.05f));
    g=new IGroup("I reading rocker nook");
    IRug(g,-4.94f,12.52f,2.34f,2.65f);
    IFold(g,HP(-4.88f,3.16f,13.35f),.43f,.35f,.045f,"Moss wool",1);
    IBook(g,HP(-4.60f,2.911f,12.59f),.19f,.14f,.025f,-17,"Natural mustard");
    g.Save();
 }
 static void IBaseCab(IGroup g,float x,float z,float length,float depth,string face,int drawers,bool open=false){
    float floor=2.5886f,h=.817f,front=x-depth*.5f;
    // Set back the toe kick; actual side panels and joinery create full-depth cabinet with seams.
    g.Box("Walnut edge",HP(x+.06f,floor+.048f,z),HP(depth-.12f,.096f,length-.065f),.008f);
    g.Box("Oak joinery",HP(x,floor+.115f,z),HP(depth,.049f,length),.008f);
    foreach(int s in new[]{-1,1})g.Box("Oak joinery",HP(x,floor+.465f,z+s*(length*.5f-.017f)),HP(depth,.70f,.034f),.005f);
    g.Box("Oak joinery",HP(x+depth*.5f-.017f,floor+.47f,z),HP(.034f,.70f,length-.066f),.005f);
    g.Box("Oak joinery",HP(x,floor+h,z),HP(depth,.052f,length),.009f);
    if(open){
        g.Box("Oak joinery",HP(x,floor+.46f,z),HP(depth-.05f,.037f,length-.069f),.006f);
        foreach(float y in new[]{floor+.27f,floor+.60f}){
            g.Box("Wicker",HP(x-.05f,y,z),HP(depth*.68f,.19f,length*.74f),.035f);
            g.Box("Ivory cotton",HP(x-.05f,y+.10f,z),HP(depth*.59f,.015f,length*.65f),.004f);
            g.Rod("Brushed brass",HP(front+.064f,y,z-.09f),HP(front+.064f,y,z+.09f),.009f,12);
        }
    }else for(int i=0;i<drawers;i++){
        float sh=.676f/drawers,yy=floor+.143f+sh*(i+.5f);
        g.Box("Oak joinery",HP(front-.008f,yy,z),HP(.038f,sh-.014f,length-.066f),.010f);
        g.Box(face,HP(front-.030f,yy,z),HP(.018f,sh-.057f,length-.11f),.007f);
        g.Rod("Brushed brass",HP(front-.065f,yy+.03f,z-.095f),HP(front-.065f,yy+.03f,z+.095f),.010f,14);
        foreach(int s in new[]{-1,1})g.Rod("Brushed brass",HP(front-.03f,yy+.03f,z+s*.095f),HP(front-.065f,yy+.03f,z+s*.095f),.008f,12);
    }
 }
 static void IPlate(IGroup g,Vector3 p,float r){
    g.Spin("Off-white porcelain",p,(0,0),(r*.58f,0),(r*.64f,.006f),(r*.90f,.019f),(r,.035f),(r*.97f,.041f),(r*.88f,.027f),(r*.61f,.010f),(0,.009f));
    g.Spin("Rim glaze",p+HP(0,.038f,0),(r*.94f,0),(r*.97f,0),(r*.97f,.0025f),(r*.94f,.0025f),(r*.94f,0));
 }
 static void IBottle(IGroup g,Vector3 p,float r,float h,string color,bool pump=false){
    g.Spin(color,p,(0,0),(r*.82f,0),(r,.018f),(r,h*.65f),(r*.89f,h*.76f),(r*.47f,h*.83f),(r*.47f,h*.92f),(0,h*.93f));
    g.Spin("Bottle cream",p+HP(0,h*.91f,0),(0,0),(r*.53f,0),(r*.53f,h*.08f),(0,h*.08f));
    if(pump){g.Rod("Nickel metal",p+HP(0,h*.98f,0),p+HP(0,h*1.10f,0),.005f);g.Rod("Nickel metal",p+HP(0,h*1.10f,0),p+HP(r*.84f,h*1.10f,0),.007f);}
 }
 static void IFruit(IGroup g,Vector3 p,float r,string mat,int seed){
    // Radially varying skin and stem depression are geometry, no flat illustrated produce.
    const int mer=28,lat=20;var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();
    for(int j=0;j<=lat;j++)for(int i=0;i<=mer;i++){
        float a=2*PI*i/mer,b=PI*j/lat,s=Sin(b);float fr=r*(1+.045f*Sin(5*a+seed)*s+.018f*Cos(11*a+b));
        v.Add(HP(fr*s*Cos(a),fr*Cos(b)*.83f+r*.83f-.012f*r*Exp(-12*b*b),fr*s*Sin(a)));uv.Add(new Vector2(i/(float)mer,j/(float)lat));
        int k=v.Count-1;if(i*j>0)t.AddRange(new[]{k-mer-2,k,k-1,k-mer-2,k-mer-1,k});
    }
    var m=new Mesh();m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateTangents();g.Put(mat,m,p,Quaternion.identity,Vector3.one);
    g.Rod("Leaf fresh",p+HP(0,r*1.63f,0),p+HP(.014f,r*1.82f,.007f),.003f,8);
 }
 static void IDining(){
    var root=GameObject.Find("Cottage • Dining set").transform;
    var original=IChild("Cottage • Dining set","PH round_wooden_table_02",6.583f,23.658f);
    foreach(var r in original.GetComponentsInChildren<MeshRenderer>())r.enabled=false;
    foreach(float s in new[]{-1,1}){
        float oz=23.658f+s*.839f;var d=HP(0,0,s*.39f);
        IMove(IChild("Cottage • Dining set","PH dining_chair_02",6.583f,oz),d,"end dining chair real clearance");
        var a=root.GetComponentsInChildren<Home3DInteractable>().Where(x=>x.action==Home3DInteractable.Kind.Chair&&Abs(x.transform.position.z-oz)<.05f&&Abs(x.transform.position.x-6.583f)<.05f).Single();
        IMove(a.transform,d,"preserve end chair real action");
        var decor=GameObject.Find("Interior decor H").transform.Find("Kitchen and dining");
        IRegionRoot(decor,p=>Abs(p.x-6.583f)<.25f&&Abs(p.z-oz)<.30f&&p.y>2.97f&&p.y<3.15f,d);
    }
    var coll=root.GetComponentsInChildren<BoxCollider>().First(x=>!x.GetComponent<Home3DInteractable>());
    coll.size=HP(.95f,.79f,1.70f);coll.center=new Vector3(coll.center.x,coll.center.y-.155f,coll.center.z);
    if(coll.bounds.size.x>coll.bounds.size.z)coll.size=HP(1.70f,.79f,.95f);
    // Remove the table plant from the food surface; physically relocate it onto the new preparation run.
    var plant=IChild("Cottage • Dining set","PH potted_plant_04",6.583f,23.658f);
    IMove(plant,HP(4.51f,.1474f,3.18f),"plant now on actual new prep counter");
    var decorRoot=GameObject.Find("Interior decor H").transform.Find("Kitchen and dining");
    foreach(var f in decorRoot.GetComponentsInChildren<MeshFilter>())if(f.name is "Wool main" or "Wool border" or "Cream linen")
        IRegion(f,p=>p.y<2.649f&&Abs(p.x-6.583f)<1.80f&&Abs(p.z-23.658f)<1.82f,Vector3.zero,true);
    var g=new IGroup("I everyday dining");
    IRug(g,6.583f,23.658f,3.08f,3.54f);
    float x=6.583f,z=23.658f;
    g.Box("Oak joinery",HP(x,3.341f,z),HP(.98f,.055f,1.78f),.026f);
    g.Box("Walnut edge",HP(x,3.293f,z),HP(.90f,.077f,1.67f),.016f);
    foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1}){
        var p=HP(x+a*.36f,2.5886f,z+b*.714f);
        g.Spin("Oak joinery",p,(.027f,0),(.043f,.025f),(.037f,.055f),(.045f,.14f),(.038f,.50f),(.047f,.65f),(.049f,.72f));
    }
    // Four actual place settings: prior two side dishes remain; new end settings have plates, cloth and spoons.
    foreach(int s in new[]{-1,1}){
        var p=HP(x,3.3695f,z+s*.630f);
        g.Box("Oat upholstery",p,HP(.31f,.008f,.29f),.006f,s*3f);
        IPlate(g,p+HP(0,.010f,0),.112f);
        g.Rod("Nickel metal",p+HP(.155f,.014f,-.07f),p+HP(.155f,.014f,.070f),.0037f,12);
        g.Put("Nickel metal",CraftFBox(HP(.031f,.008f,.044f),.003f),p+HP(.155f,.015f,.083f),Quaternion.Euler(0,s*5,0),Vector3.one);
        IFold(g,p+HP(-.166f,.008f,-.018f),.125f,.105f,.008f,"Muted pink linen",s);
    }
    // Shared breakfast plate and hand-cut bread, not repeated pots or aligned ornaments.
    var tray=HP(x-.065f,3.372f,z-.295f);
    g.Box("Walnut edge",tray,HP(.265f,.025f,.215f),.014f,9);
    for(int i=0;i<3;i++){
        var p=tray+HP(-.054f+.046f*i,.023f+i*.002f,.027f-.022f*i);
        g.Box("Bread crust",p,HP(.086f,.025f,.116f),.011f,8+4*i);
        g.Box("Bread crumb",p+HP(0,.013f,0),HP(.070f,.004f,.097f),.002f,8+4*i);
    }
    g.Save();
 }
 static void IKitchenWork(){
    IGap("Studio • collected furniture","Collection • painted_wooden_cabinet_02",4.27f,21.92f,Vector3.left,3.6886f,.12f);
    IGap("Studio • collected furniture","Collection • painted_wooden_cabinet",4.26f,24.26f,Vector3.left,3.6886f,.08f);
    IMove(IChild("Studio • collected furniture","Collection • potted_plant_01",11.08f,26.95f),HP(.08f,0,1.0f),"move plant from new counter footprint");
    var g=new IGroup("I kitchen cooking and preparation");
    float x=11.10f,z=26.50f,len=1.48f;
    IBaseCab(g,x,z,len,.86f,"Sage lacquer",3);
    g.Box("Warm marble",HP(x,3.488f,z),HP(.94f,.055f,len+.055f),.014f);
    // Low backsplash protects plaster at the work station; real individual tile joints and edge lip.
    for(int i=0;i<5;i++)for(int j=0;j<3;j++)
        g.Box("Off-white porcelain",HP(x+.446f,3.553f+j*.129f,z-.59f+i*.296f),HP(.025f,.122f,.289f),.003f);
    g.Box("Walnut edge",HP(x+.455f,3.921f,z),HP(.047f,.035f,len),.007f);
    var board=HP(10.93f,3.526f,26.20f);
    g.Box("Oak joinery",board,HP(.365f,.026f,.485f),.015f,7);
    g.Box("Walnut edge",board+HP(.178f,0,.185f),HP(.14f,.025f,.078f),.014f,7);
    // Irregular vegetables, sliced tomatoes with a true rind and seed cavities and a knife with separate handle.
    IFruit(g,board+HP(-.071f,.020f,-.066f),.053f,"Tomato flesh",3);
    IFruit(g,board+HP(.068f,.019f,-.088f),.048f,"Tomato flesh",6);
    for(int i=0;i<3;i++){
        var p=board+HP(-.09f+.058f*i,.014f,.071f+.022f*i);
        g.Spin("Tomato flesh",p,(0,0),(.041f,0),(.047f,.004f),(.045f,.012f),(.036f,.015f),(0,.014f));
        for(int j=0;j<4;j++){var a=j*PI*.5f+i;g.Box("Cheese pale",p+HP(.021f*Cos(a),.0145f,.021f*Sin(a)),HP(.006f,.002f,.0035f),.001f,j*90+i*11);}
    }
    g.Box("Nickel metal",board+HP(.16f,.026f,-.03f),HP(.021f,.008f,.165f),.003f,-8);
    g.Box("Walnut edge",board+HP(.17f,.028f,.10f),HP(.027f,.024f,.105f),.006f,-8);
    var bowl=HP(11.04f,3.519f,26.48f);
    g.Spin("Off-white porcelain",bowl,(0,0),(.055f,0),(.090f,.009f),(.13f,.069f),(.134f,.086f),(.125f,.091f),(.113f,.071f),(.074f,.022f),(0,.018f));
    IFruit(g,bowl+HP(-.046f,.043f,0),.040f,"Orange peel",1);
    IFruit(g,bowl+HP(.035f,.048f,-.045f),.046f,"Orange peel",4);
    IFruit(g,bowl+HP(.04f,.051f,.039f),.042f,"Tomato flesh",9);
    IBottle(g,HP(11.06f,3.519f,26.73f),.045f,.19f,"Bottle sage");
    IBottle(g,HP(11.23f,3.519f,26.73f),.041f,.16f,"Bottle cream");
    IFold(g,HP(10.91f,3.519f,26.99f),.22f,.17f,.014f,"Moss wool",2);
    g.Save();ICollider("Kitchen preparation drawer unit",HP(x,2.992f,z),HP(.86f,.807f,len));
    // Existing real task island becomes a food preparation zone, distinct from the four-person dining table.
    g=new IGroup("I island morning use");
    var p0=HP(8.44f,3.527f,20.11f);
    g.Box("Walnut edge",p0,HP(.42f,.028f,.28f),.013f,4);
    IPlate(g,p0+HP(.08f,.017f,.042f),.092f);
    g.Spin("Bread crust",p0+HP(-.077f,.017f,-.018f),(0,0),(.057f,0),(.068f,.025f),(.057f,.04f),(0,.04f));
    g.Box("Bread crumb",p0+HP(-.077f,.056f,-.018f),HP(.083f,.004f,.069f),.0018f);
    IFold(g,p0+HP(-.12f,.014f,.12f),.15f,.11f,.009f,"Ivory cotton",1);
    g.Save();
 }
 static Mesh IShirt(float width,float h,int seed){
    const int w=34,n=26;var v=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
    for(int side=0;side<2;side++)for(int j=0;j<=n;j++)for(int i=0;i<=w;i++){
        float t=j/(float)n,u=i*2f/w-1;
        float span=width*(t<.27f?Lerp(.60f,1,SmoothStep(0,1,t/.11f))*(1-.20f*SmoothStep(0,1,(t-.16f)/.11f)):.65f+.035f*Sin(t*PI));
        float x=u*span*.5f;
        float y=-h*t-.047f*Exp(-Pow(x/(width*.17f),2))*Exp(-t*15)+.009f*Sin(u*PI*3+seed)*t;
        float z=.011f*Sin(u*PI*3.5f+t*4+seed)*(.6f+t*.5f)+.008f*Sin(u*11-t*6)*(1-t)+side*-.006f;
        v.Add(HP(x,y,z));uv.Add(new Vector2(x,-y));int k=v.Count-1;
        if(i*j>0)tri.AddRange(side==0?new[]{k-w-2,k-1,k,k-w-2,k,k-w-1}:new[]{k-w-2,k,k-1,k-w-2,k-w-1,k});
    }
    int layer=(n+1)*(w+1);
    void Edge(int a,int b)=>tri.AddRange(new[]{a,b,b+layer,a,b+layer,a+layer});
    for(int i=0;i<w;i++){Edge(i,i+1);Edge(n*(w+1)+i+1,n*(w+1)+i);}
    for(int j=0;j<n;j++){Edge((j+1)*(w+1),j*(w+1));Edge(j*(w+1)+w,(j+1)*(w+1)+w);}
    var m=new Mesh();m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(tri,0);m.RecalculateNormals();m.RecalculateTangents();return m;
 }
 static void IHangingShirt(IGroup g,Vector3 p,Quaternion q,float w,float h,string mat,int seed){
    // Actual cloth geometry, hook and shaped hanger; space left between garments.
    g.Put(mat,IShirt(w,h,seed),p,q,Vector3.one);
    var a=p+q*HP(-w*.43f,-.025f,-.012f);var b=p+q*HP(w*.43f,-.025f,-.012f);var mid=p+q*HP(0,.095f,-.012f);
    g.Rod("Oak joinery",a,mid,.008f);g.Rod("Oak joinery",b,mid,.008f);g.Rod("Oak joinery",a,b,.008f);
    var hook=mid+Vector3.up*.11f;g.Rod("Nickel metal",mid,hook,.004f,10);
    g.Rod("Nickel metal",hook,hook+q*HP(.035f,0,.025f),.004f,10);
 }
 static void ILaundry(){
    var root=GameObject.Find("Studio • collected furniture").transform;
    IGap(root.name,"Collection • wooden_display_shelves_01",8.79f,16.61f,Vector3.forward,17.1564f,.25f);
    foreach(Transform t in root)if(Abs(t.position.z-16.61f)<.025f&&t.position.x>8.1f&&t.position.x<9.45f&&t.position.y>3.27f&&t.position.y<4.35f)IMove(t,HP(0,0,.25f),"move real shelf contents with rack");
    IMove(IChild(root.name,"Collection • wicker_basket_01",10.52f,12.29f),HP(-.50f,0,2.86f),"clear new washer side cabinet; basket adjacent to work lane");
    IMove(IChild(root.name,"Collection • potted_plant_02",10.99f,15.65f),HP(.20f,0,1.05f),"plant cleared from washer counter run");
    // Existing clothes rail really had over a metre of unused gap to the west wall.
    var laundry=GameObject.Find("Cottage • laundry").transform;
    foreach(var c in laundry.GetComponentsInChildren<BoxCollider>())if(Abs(c.bounds.center.x-4.774f)<.09f&&Abs(c.bounds.center.z-14.424f)<.15f)IMove(c.transform,HP(-.764f,0,0),"rail nearest wall gap 0.94m->0.18m");
    foreach(Transform t in laundry)if(t.name is "Brushed nickel" or "Rose linen")IMove(t,HP(-.764f,0,0),"move existing hanging rail/towel mesh");
    foreach(var f in laundry.GetComponentsInChildren<MeshFilter>())if(f.name=="Flax")IRegion(f,p=>Abs(p.x-4.774f)<.21f&&Abs(p.z-14.424f)<1.80f&&p.y>2.85f,HP(-.764f,0,0));
    var g=new IGroup("I integrated laundry operation");
    float x=11.145f;
    // 0.096m clearance on both sides of the original washer; no cabinet crosses the original loading door/action.
    IBaseCab(g,x,12.67f,.74f,.85f,"Milk lacquer",2,true);
    IBaseCab(g,x,14.59f,1.16f,.85f,"Sage lacquer",2);
    g.Box("Oak joinery",HP(x,3.468f,12.67f),HP(.85f,.075f,.74f),.006f);g.Box("Oak joinery",HP(x,3.468f,14.59f),HP(.85f,.075f,1.16f),.006f);
    g.Box("Warm marble",HP(x,3.538f,13.74f),HP(.94f,.060f,3.01f),.015f);
    // Backstop along the counter with visible waterproof small ceramic joints, clear of the sill.
    for(int i=0;i<10;i++)g.Box("Off-white porcelain",HP(x+.456f,3.653f,12.40f+i*.297f),HP(.027f,.168f,.282f),.003f);
    g.Box("Walnut edge",HP(x+.46f,3.748f,13.74f),HP(.052f,.025f,3.01f),.008f);
    // Laundry preparation – different real sizes and labels as solid recessed/raised shapes.
    IBottle(g,HP(11.02f,3.568f,14.61f),.071f,.26f,"Bottle sage",true);
    IBottle(g,HP(11.24f,3.568f,14.66f),.062f,.23f,"Bottle cream");
    IBottle(g,HP(10.92f,3.568f,14.84f),.045f,.17f,"Muted teal ceramic",true);
    g.Box("Flour paper",HP(11.13f,3.656f,14.84f),HP(.115f,.174f,.09f),.012f,5);
    g.Box("Ivory cotton",HP(11.065f,3.665f,14.84f),HP(.007f,.075f,.066f),.003f,5);
    g.Box("Ink brown",HP(11.06f,3.678f,14.84f),HP(.003f,.009f,.039f),.001f,5);
    IFold(g,HP(11.12f,3.568f,12.73f),.32f,.24f,.055f,"Ivory cotton",2);
    IFold(g,HP(11.12f,3.623f,12.73f),.29f,.22f,.048f,"Muted pink linen",-2);
    // Separate measuring scoop and open laundry tray instead of duplicate vase decoration.
    g.Spin("Off-white porcelain",HP(10.94f,3.568f,14.40f),(0,0),(.043f,0),(.057f,.011f),(.061f,.037f),(.055f,.040f),(.047f,.015f),(0,.014f));
    g.Rod("Off-white porcelain",HP(10.89f,3.606f,14.39f),HP(10.80f,3.61f,14.36f),.008f);
    // Wall shelves close the north-side storage run; each has underside brackets and real folded articles.
    foreach(int j in new[]{0,1}){
        float y=3.97f+j*.44f;
        g.Box("Oak joinery",HP(10.30f,y,17.004f),HP(1.20f,.043f,.29f),.009f);
        foreach(int s in new[]{-1,1}){
            g.Rod("Brushed brass",HP(10.30f+s*.43f,y-.18f,17.141f),HP(10.30f+s*.43f,y-.022f,16.88f),.009f);
            g.Rod("Brushed brass",HP(10.30f+s*.43f,y-.18f,17.141f),HP(10.30f+s*.43f,y-.025f,17.141f),.010f);
        }
        if(j==0){
            IBottle(g,HP(9.91f,y+.023f,17.006f),.052f,.18f,"Bottle cream");
            IBottle(g,HP(10.06f,y+.023f,17.003f),.042f,.13f,"Bottle sage");
            IFold(g,HP(10.54f,y+.023f,17.00f),.36f,.22f,.049f,"Oat upholstery",1);
            IFold(g,HP(10.54f,y+.072f,17.00f),.32f,.19f,.049f,"Ivory cotton",-1);
        }else{
            IFold(g,HP(10.01f,y+.023f,17.00f),.33f,.21f,.05f,"Muted pink linen",1);
            IFold(g,HP(10.01f,y+.073f,17.00f),.31f,.19f,.043f,"Ivory cotton",-2);
            g.Box("Wicker",HP(10.60f,y+.101f,17.002f),HP(.33f,.156f,.218f),.023f);
            g.Box("Oak joinery",HP(10.60f,y+.181f,17.002f),HP(.34f,.026f,.228f),.008f);
        }
    }
    // Real clothes on individual hangers, rotated so they face the working aisle.
    var q=Quaternion.LookRotation(Vector3.right,Vector3.up);
    IHangingShirt(g,HP(4.05f,3.82f,13.92f),q,.48f,.58f,"Ivory cotton",5);
    IHangingShirt(g,HP(4.05f,3.82f,14.56f),q,.46f,.52f,"Muted pink linen",9);
    // A local shaded work light lives above the actual new counter, aligned to the laundry window.
    g.Box("Milk lacquer",HP(11.39f,4.71f,15.08f),HP(.12f,.09f,.68f),.012f);
    g.Box("Lamp silk",HP(11.36f,4.66f,15.08f),HP(.10f,.018f,.61f),.007f);
    var l=new GameObject("Candlelight").AddComponent<Light>();l.transform.SetParent(iroot,false);l.transform.position=HP(11.31f,4.64f,15.08f);l.transform.rotation=Quaternion.LookRotation(Vector3.down+Vector3.left*.42f);l.type=LightType.Spot;l.spotAngle=95;l.innerSpotAngle=49;l.range=3.18f;l.intensity=4.3f;l.color=HC(1,.86f,.70f);l.shadows=LightShadows.None;
    g.Save();
    ICollider("Washer left service cabinet",HP(x,2.997f,12.67f),HP(.85f,.817f,.74f));
    ICollider("Washer right folding cabinet",HP(x,2.997f,14.59f),HP(.85f,.817f,1.16f));
    ilog.Add("Washer opening at x10.417 preserved. New counter underside y3.508, original machine cap top y3.495; 13mm above cap, sides 90-110mm service gap.");
 }
 static void IBedroom(){
    var h=GameObject.Find("Interior decor H").transform;var d=HP(0,0,.60f);var root=GameObject.Find("Cottage • bedroom").transform;
    foreach(Transform t in root){
        var r=t.GetComponent<MeshRenderer>();if(r&&r.enabled&&(t.name is "Wood" or "Heartwood1" or "Flax" or "Saffron")&&Abs(r.bounds.center.x+18.149f)<.71f&&r.bounds.center.z>26.0f){IMove(t,d,"bed frame and mattress back clearance 0.75m->0.15m");}
        else if(t.TryGetComponent<Home3DInteractable>(out var a)&&a.action==Home3DInteractable.Kind.Bed)IMove(t,d,"real bed action follows");
    }
    var nat=GameObject.Find("Estate • natural surfaces").transform;
    foreach(Transform t in nat)if(t.name.StartsWith("Feather pillow")||t.name=="Breakfast cushion"||t.name=="Down duvet"||t.name=="Woven throw"){
        IMove(t,d,"actual quilt/pillow geometry");
        foreach(var r in t.GetComponentsInChildren<MeshRenderer>()){IFinishRenderer(r,"Cream linen","Ivory cotton");IFinishRenderer(r,"Sage cloth","Moss wool");IFinishRenderer(r,"Rose linen","Muted pink linen");}
    }
    foreach(var f in root.GetComponentsInChildren<MeshFilter>())if(f.name is "Brass" or "Duck egg" or "Rose linen")IRegion(f,p=>p.x>-19.2f&&p.x<-17.05f&&p.z>25.45f&&p.z<27.81f&&p.y>2.83f,d);
    var bedGroup=h.Find("Sleep and reading");
    foreach(var f in bedGroup.GetComponentsInChildren<MeshFilter>()){
        if(f.name is "Wool main" or "Wool rose" or "Wool border" or "Cream linen")
            IRegion(f,p=>p.y<2.649f&&Abs(p.x+18.149f)<1.98f&&Abs(p.z-25.53f)<2.24f,Vector3.zero,true);
        if(f.name=="Rose linen")IRegion(f,p=>Abs(p.x+18.20f)<.9f&&p.z>25.38f&&p.z<26.6f&&p.y>3.03f,Vector3.zero,true);
    }
    var right=GameObject.Find("Cottage • Nightstand").transform;var rd=HP(0,0,.50f);IMove(right,rd,"right bedside cabinet and existing lamp, wall gap .63m->.13m");
    foreach(Transform t in GameObject.Find("Workshop joinery").transform)if(t.name.Contains("Cottage • Nightstand"))IMove(t,rd,"paired lamp geometry");
    IRegionRoot(h.Find("H3 bedroom personal botanical gallery"),p=>Abs(p.x+15.82f)<.145f&&Abs(p.z-27.294f)<.16f&&p.y>3.16f&&p.y<3.47f,rd);
    var ld=HP(0,0,.75f);IMove(IChild("Studio • crafted furnishings","Fitted • painted_wooden_nightstand",-19.61f,27.18f),ld,"left bedside reaches room wall, measured back gap 1.05m->.30m");
    IRegionRoot(bedGroup,p=>Abs(p.x+19.61f)<.30f&&Abs(p.z-27.28f)<.28f&&p.y>=3.21f&&p.y<4.0f,ld);
    foreach(var l in UObj.FindObjectsByType<Light>())if(l.name=="Candlelight"&&Abs(l.transform.position.x+19.61f)<.08f&&Abs(l.transform.position.z-27.28f)<.08f)IMove(l.transform,ld,"left actual lamp matches cabinet");
    IGap("Studio • collected furniture","Collection • chinese_cabinet",-21.31f,26.93f,Vector3.left,-21.8264f,.20f);
    IGap("Studio • collected furniture","Collection • painted_wooden_cabinet",-21.22f,20.44f,Vector3.left,-21.8264f,.17f);
    // Replace disproportionate old tall bench with a modest physically fitted storage ottoman.
    var old=IChild("Studio • crafted furnishings","Fitted • painted_wooden_bench",-18.15f,24.60f);
    IMove(old,HP(0,0,.55f),"existing seat anchor follows more compact ottoman");
    foreach(var r in old.GetComponentsInChildren<MeshRenderer>())r.enabled=false;
    var c=old.GetComponentInChildren<BoxCollider>();var world=HP(-18.15f,2.811f,25.15f);
    c.center=c.transform.InverseTransformPoint(world);var sc=c.transform.lossyScale;c.size=HP(1.22f/Abs(sc.x),.444f/Abs(sc.y),.47f/Abs(sc.z));
    IRegionRoot(h.Find("H2 bedroom window seat"),p=>Abs(p.x+18.15f)<.76f&&Abs(p.z-24.60f)<.34f&&p.y>3.10f,Vector3.zero,true);
    var g=new IGroup("I restful bedroom");
    IRug(g,-18.149f,26.04f,3.15f,3.55f,"Natural mustard");
    float x=-18.15f,z=25.15f;
    g.Box("Walnut edge",HP(x,2.652f,z),HP(1.13f,.118f,.44f),.024f);
    g.Box("Milk lacquer",HP(x,2.815f,z),HP(1.22f,.25f,.47f),.040f);
    foreach(int s in new[]{-1,1}){
        g.Box("Sage lacquer",HP(x+s*.302f,2.812f,z-.24f),HP(.55f,.20f,.021f),.009f);
        g.Rod("Brushed brass",HP(x+s*.302f-.065f,2.833f,z-.26f),HP(x+s*.302f+.065f,2.833f,z-.26f),.009f);
    }
    g.Box("Oak joinery",HP(x,2.960f,z),HP(1.24f,.046f,.49f),.021f);
    g.Box("Oat upholstery",HP(x,3.035f,z),HP(1.17f,.119f,.43f),.052f);
    IFold(g,HP(x-.39f,3.096f,z+.025f),.35f,.29f,.034f,"Muted pink linen",2);
    IBook(g,HP(x-.36f,3.131f,z+.021f),.18f,.13f,.026f,-13,"Moss wool");
    // A true bedside use surface: analog book, water cup, and a shallow jewellery/clip tray.
    var p=HP(-15.99f,3.179f,27.785f);
    g.Spin("Off-white porcelain",p,(0,0),(.043f,0),(.055f,.009f),(.060f,.022f),(.052f,.027f),(.046f,.013f),(0,.012f));
    g.Rod("Brushed brass",p+HP(-.021f,.025f,-.016f),p+HP(.019f,.027f,.014f),.0045f);
    g.Rod("Brushed brass",p+HP(-.023f,.025f,-.007f),p+HP(.015f,.027f,.018f),.0045f);
    // Dedicated dressing/desk item tray, leaves the original diary and light intact.
    var tray=HP(-9.90f,3.369f,27.48f);
    g.Box("Oak joinery",tray,HP(.24f,.023f,.17f),.010f,6);
    g.Spin("Warm ceramic",tray+HP(.057f,.014f,-.02f),(0,0),(.029f,0),(.035f,.012f),(.032f,.052f),(.026f,.058f),(0,.056f));
    g.Box("Walnut edge",tray+HP(-.051f,.025f,0),HP(.027f,.015f,.126f),.004f,-11);
    for(int j=0;j<7;j++)g.Rod("Walnut edge",tray+HP(-.04f,.027f,-.052f+j*.016f),tray+HP(-.024f,.024f,-.052f+j*.016f),.0023f,8);
    g.Save();
 }
 static void IStudy(){
    var root=GameObject.Find("Cottage • study").transform;var d=HP(0,0,.17f);
    foreach(Transform t in root){
        if(t.TryGetComponent<MeshRenderer>(out var r)&&r.enabled&&t.name=="Wood"&&Abs(r.bounds.center.x+1.436f)<.12f)IMove(t,d,"bookcase actual back gap .265m->.095m");
        if(t.TryGetComponent<BoxCollider>(out var c)&&Abs(c.bounds.center.x+1.436f)<.2f&&c.bounds.center.z>27.4f)IMove(t,d,"matching shelf interaction/collider");
    }
    foreach(Transform t in GameObject.Find("Interior craft F").transform)if(t.name.StartsWith("F Study books"))IMove(t,d,"bound books remain on moved shelf");
    IGap("Studio • collected furniture","Collection • painted_wooden_cabinet",-5.27f,18.21f,Vector3.back,17.5236f,.17f);
    IGap("Studio • collected furniture","Collection • chinese_cabinet",-7.21f,21.82f,Vector3.left,-7.6514f,.10f);
    var g=new IGroup("I study file and personal desk");
    float x=-5.89f,z=22.88f;
    g.Box("Milk lacquer",HP(x,2.88f,z),HP(.46f,.54f,.57f),.026f);
    g.Box("Oak joinery",HP(x,3.181f,z),HP(.49f,.043f,.61f),.016f);
    for(int i=0;i<3;i++){
        float y=2.70f+i*.163f;g.Box("Oak joinery",HP(x,y,z-.29f),HP(.415f,.151f,.033f),.010f);
        g.Box("Sage lacquer",HP(x,y,z-.308f),HP(.367f,.111f,.016f),.006f);
        g.Rod("Brushed brass",HP(x-.073f,y+.018f,z-.334f),HP(x+.073f,y+.018f,z-.334f),.008f,12);
    }
    foreach(int s in new[]{-1,1})foreach(int t in new[]{-1,1})g.Box("Walnut edge",HP(x+s*.171f,2.614f,z+t*.212f),HP(.052f,.052f,.052f),.008f);
    IBook(g,HP(x,3.206f,z+.04f),.23f,.18f,.028f,11,"Muted pink linen");
    // A stack of files and a used mug on actual side storage, not in the diary keyboard or mouse interaction area.
    IBook(g,HP(x+.02f,3.235f,z+.02f),.19f,.14f,.017f,-3,"Moss wool");
    g.Spin("Off-white porcelain",HP(x-.06f,3.252f,z-.16f),(0,0),(.040f,0),(.048f,.009f),(.048f,.078f),(.044f,.081f),(.040f,.067f),(.035f,.009f),(0,.009f));
    // Actual local bracket lamp and folded throw near the reading chair are visually distinct.
    IFold(g,HP(1.52f,3.102f,25.49f),.28f,.22f,.034f,"Moss wool",3);
    g.Save();ICollider("Study low file storage",HP(x,2.889f,z),HP(.49f,.60f,.61f));
 }
 static Mesh ISlipper(float length,float width){
    // Foot-shaped sole with thicker rounded toe and a narrowed heel.
    const int n=48;var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();
    var layer=new[]{(0f,.92f),(.012f,1f),(.028f,1f),(.035f,.91f)};
    foreach(var l in layer)for(int i=0;i<=n;i++){
        float a=i*2*PI/n;float z=Sin(a)*length*.5f;float x=Cos(a)*width*.5f*(.78f+.22f*(.5f+.5f*Sin(a)));
        v.Add(HP(x*l.Item2,l.Item1,z*l.Item2));uv.Add(new Vector2(x,z));
    }
    for(int j=1;j<layer.Length;j++)for(int i=1;i<=n;i++){int k=j*(n+1)+i,b=k-n-1;t.AddRange(new[]{b-1,k-1,k,b-1,k,b});}
    for(int j=0;j<2;j++){int start=j==0?0:(layer.Length-1)*(n+1),center=v.Count;v.Add(HP(0,j==0?0:.035f,0));uv.Add(Vector2.zero);for(int i=1;i<=n;i++)t.AddRange(j==0?new[]{center,start+i-1,start+i}:new[]{center,start+i,start+i-1});}
    var m=new Mesh();m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateTangents();return m;
 }
 static void IEntryBathTerrace(){
    var e=GameObject.Find("Cottage • entry").transform;var d=HP(0,0,-.30f);
    foreach(var c in e.GetComponentsInChildren<BoxCollider>())if(Abs(c.bounds.center.x+8.186f)<.12f&&Abs(c.bounds.center.z-6.837f)<.20f)IMove(c.transform,d,"shoe storage backs toward real wall .46m->.16m");
    foreach(var f in e.GetComponentsInChildren<MeshFilter>())IRegion(f,p=>Abs(p.x+8.186f)<.52f&&Abs(p.z-6.837f)<.32f&&p.y>2.58f&&p.y<3.40f,d);
    var h=GameObject.Find("Interior decor H").transform;
    IRegionRoot(h.Find("Welcoming entry"),p=>Abs(p.x+8.186f)<.45f&&Abs(p.z-6.837f)<.25f&&p.y>3.08f&&p.y<3.28f,d);
    var g=new IGroup("I lived-in entry");
    for(int s=0;s<2;s++){
        var p=HP(-8.01f-s*.18f,2.589f,7.06f+.035f*s);var q=Quaternion.Euler(0,-11+26*s,0);
        g.Put("Moss wool",ISlipper(.26f,.105f),p,q,Vector3.one);
        // Curved real fabric instep band; toe is left open.
        var verts=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
        for(int side=0;side<2;side++)for(int i=0;i<=14;i++)for(int j=0;j<=8;j++){
            float a=i*PI/14,z=Lerp(.015f,.085f,j/8f);verts.Add(HP(.049f*Cos(a),.030f+.056f*Sin(a)-side*.004f,z));uv.Add(new Vector2(i/14f,j/8f));int k=verts.Count-1;
            if(i*j>0)tri.AddRange(side==0?new[]{k-10,k-1,k,k-10,k,k-9}:new[]{k-10,k,k-1,k-10,k-9,k});
        }
        var mesh=new Mesh();mesh.SetVertices(verts);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);mesh.RecalculateNormals();mesh.RecalculateTangents();g.Put("Oat upholstery",mesh,p,q,Vector3.one);
    }
    g.Save();
    IGap("Studio • collected furniture","Collection • painted_wooden_cabinet_02",-14.31f,8.22f,Vector3.right,-13.6886f,.17f);
    IGap("Studio • collected furniture","Collection • painted_wooden_cabinet",-14.29f,13.77f,Vector3.right,-13.6886f,.10f);
    g=new IGroup("I bath daily essentials");
    var p2=HP(-14.35f,3.521f,10.98f);
    g.Spin("Muted teal ceramic",p2,(0,0),(.038f,0),(.045f,.008f),(.046f,.087f),(.042f,.091f),(.039f,.085f),(.035f,.008f),(0,.008f));
    foreach(int s in new[]{-1,1}){
        var a=p2+HP(s*.021f,.025f,0);var b=a+HP(s*.020f,.15f,.004f);
        g.Rod(s==1?"Bottle sage":"Soap rose",a,b,.005f,10);
        g.Box("Ivory cotton",b,HP(.012f,.020f,.023f),.005f);
        for(int i=0;i<4;i++)g.Rod("Ivory cotton",b+HP(.003f,.005f,-.008f+i*.005f),b+HP(.010f,.006f,-.008f+i*.005f),.0015f,6);
    }
    IBottle(g,HP(-14.37f,3.521f,11.23f),.037f,.15f,"Bottle cream",true);
    g.Save();
    g=new IGroup("I balcony reading and garden care");
    // Use the existing bench and secondary round table as gardening/reading, no extra furniture in walking lanes.
    IFold(g,HP(10.93f,3.17f,8.20f),.28f,.34f,.045f,"Moss wool",-1);
    IBook(g,HP(8.06f,2.887f,8.25f),.16f,.115f,.021f,13,"Muted pink linen");
    var p3=HP(5.82f,3.23f,7.21f);
    g.Spin("Warm ceramic",p3,(0,0),(.052f,0),(.077f,.01f),(.084f,.12f),(.052f,.145f),(.045f,.13f),(.032f,.024f),(0,.023f));
    g.Rod("Brushed brass",p3+HP(.06f,.034f,0),p3+HP(.17f,.11f,.01f),.009f);
    g.Spin("Leaf fresh",p3+HP(0,.028f,0),(0,0),(.028f,0),(.034f,.02f),(.033f,.033f),(0,.038f));
    g.Save();
 }
 static void ILightRig(){
    var rig=iroot.gameObject.AddComponent<HomeLifeIndoorLight>();
    var lights=new List<Light>();
    void Return(Vector3 p,Vector3 direction,float range,float power){
        var go=new GameObject("I aperture diffuse return");go.transform.SetParent(iroot,false);go.transform.position=p;go.transform.rotation=Quaternion.LookRotation(direction);
        var l=go.AddComponent<Light>();l.type=LightType.Spot;l.spotAngle=117;l.innerSpotAngle=45;l.range=range;l.color=HC(1,.93f,.81f);l.intensity=power;l.shadows=LightShadows.None;l.enabled=false;
        lights.Add(l);
    }
    Return(HP(-10.7f,4.22f,7.32f),Vector3.forward+Vector3.up*.43f,7.3f,3.6f);
    Return(HP(.65f,4.21f,7.36f),Vector3.forward+Vector3.up*.35f,6.8f,2.7f);
    Return(HP(11.17f,4.16f,23.68f),Vector3.left+Vector3.up*.42f,6.9f,3.4f);
    Return(HP(11.13f,4.20f,14.53f),Vector3.left+Vector3.up*.40f,5.8f,3.8f);
    Return(HP(-14.80f,4.12f,27.80f),Vector3.back+Vector3.up*.45f,6.8f,3.3f);
    Return(HP(-5.84f,4.18f,27.82f),Vector3.back+Vector3.up*.42f,6.7f,3.0f);
    Return(HP(-21.10f,4.18f,12.35f),Vector3.right+Vector3.up*.38f,6.3f,3.2f);
    rig.returns=lights.ToArray();
    ilog.Add("Indoor-only diffuse returns: 7 physical aperture positions, camera-nearest two, weather flux weighted; old weather controller unmodified.");
 }
 public static void ApplyLifeI(){
    var dir=InteriorReviewDirectory();var scene=EditorSceneManager.OpenScene(ScenePath);
    if(GameObject.Find("Life interior I")||AssetDatabase.IsValidFolder(LifeIDir.TrimEnd('/')))throw new Exception("I already exists");
    AssetDatabase.CreateFolder("Assets/FieldStudio","LifeCraftI");iroot=new GameObject("Life interior I").transform;im=new();ilog=new();
    IMaterials();Physics.SyncTransforms();ILiving();IDining();IKitchenWork();ILaundry();IBedroom();IStudy();IEntryBathTerrace();ILightRig();
    Physics.SyncTransforms();IContactBake();IReflectedLight();
    File.WriteAllLines(Path.Combine(dir,"I-Changes.tsv"),ilog);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("I scene save failed");
    InteriorCollisionAudit(dir,"AfterI");Debug.Log("LIFE I actual spatial living redesign complete "+ilog.Count);
 }
}




