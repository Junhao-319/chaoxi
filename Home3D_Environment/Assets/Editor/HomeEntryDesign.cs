using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using static UnityEngine.Mathf;

public static partial class Home3DShowcaseBuilder {
 static void JRunner(IGroup g,float x,float z,float w,float d){
    const float y=2.5886f;
    g.Box("J heritage weave",HP(x,y+.011f,z),HP(w,.023f,d),.009f);
    foreach(int s in new[]{-1,1}){
        g.Box("J woven binding",HP(x+s*(w*.5f-.044f),y+.024f,z),HP(.015f,.005f,d-.08f),.002f);
        g.Box("J woven binding",HP(x,y+.025f,z+s*(d*.5f-.038f)),HP(w-.08f,.004f,.015f),.002f);
        int n=CeilToInt(w/.047f);
        for(int i=0;i<n;i++)g.Rod("Ivory cotton",HP(x-w*.5f+.034f+(w-.068f)*i/Max(1,n-1),y+.008f,z+s*(d*.5f-.004f)),HP(x-w*.5f+.034f+(w-.068f)*i/Max(1,n-1)+.007f*Sin(i*2.1f),y+.008f,z+s*(d*.5f+.027f+.011f*Sin(i*1.9f))),.0027f,8);
    }
 }
 static Mesh JScarf(float w,float h){
    const int nx=26,ny=44;var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();
    for(int side=0;side<2;side++)for(int j=0;j<=ny;j++)for(int i=0;i<=nx;i++){
        float u=i*2f/nx-1,s=j/(float)ny;
        float spread=Lerp(.77f,1,SmoothStep(0,1,s*2.4f));
        var x=u*w*.5f*spread+.024f*Sin(s*PI);
        var y=-s*h+.008f*Sin(u*PI*4+s*3);
        var z=.019f*Sin(u*PI*3+s*5)+.011f*Sin(u*PI*5-s*7)+.018f*Sin(s*PI)-side*.004f;
        v.Add(HP(x,y,z));uv.Add(new Vector2(x,-y)*2.4f);int k=v.Count-1;
        if(i*j>0)t.AddRange(side==0?new[]{k-nx-2,k-1,k,k-nx-2,k,k-nx-1}:new[]{k-nx-2,k,k-1,k-nx-2,k-nx-1,k});
    }
    int count=(nx+1)*(ny+1);
    void Edge(int a,int b)=>t.AddRange(new[]{a,b,b+count,a,b+count,a+count});
    for(int i=0;i<nx;i++){Edge(i,i+1);Edge(ny*(nx+1)+i+1,ny*(nx+1)+i);}
    for(int j=0;j<ny;j++){Edge((j+1)*(nx+1),j*(nx+1));Edge(j*(nx+1)+nx,(j+1)*(nx+1)+nx);}
    var m=new Mesh();m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateTangents();return m;
 }
 static void JBag(IGroup g,Vector3 p){
    // Slightly irregular open-top canvas tote. A real shell, handles, edge piping and stitched bottom.
    float w=.27f,h=.235f,d=.092f;
    g.Box("Moss wool",p+HP(0,-h*.5f,d*.5f),HP(w,h,.018f),.008f,-2);
    g.Box("Moss wool",p+HP(0,-h*.5f,-d*.5f),HP(w,h,.018f),.008f,-2);
    foreach(int s in new[]{-1,1})g.Box("Moss wool",p+HP(w*.5f*s,-h*.5f,0),HP(.020f,h,d),.008f);
    g.Box("Walnut edge",p+HP(0,-h+.008f,0),HP(w,.017f,d),.005f);
    g.Box("Ink brown",p+HP(0,-.034f,0),HP(w-.031f,.008f,d-.027f),.003f);
    foreach(int s in new[]{-1,1}){
        for(int i=0;i<14;i++){
            float a=i*PI/14,b=(i+1)*PI/14;
            g.Rod("Natural mustard",p+HP(.107f*Cos(a),.145f*Sin(a),s*.038f),p+HP(.107f*Cos(b),.145f*Sin(b),s*.038f),.006f,10);
        }
        g.Rod("Walnut edge",p+HP(s*.111f,-h+.025f,.055f),p+HP(s*.111f,-.018f,.055f),.0028f,8);
    }
    g.Box("Ivory cotton",p+HP(.047f,-.056f,.058f),HP(.065f,.037f,.005f),.003f);
 }
 static Mesh JUmbrella(float h,float r,int seed){
    // Folded canopy around the shaft, eight panel pleats taper into a proper tip.
    const int n=64,m=20;var v=new List<Vector3>();var uv=new List<Vector2>();var tr=new List<int>();
    for(int j=0;j<=m;j++)for(int i=0;i<=n;i++){
        float q=j/(float)m,a=i*2*PI/n;
        float baseR=r*Sin(q*PI*.88f)*(.53f+.47f*q);
        float radius=Max(.0045f,baseR*(1+.25f*Cos(a*8+q*1.5f+seed)));
        v.Add(HP(radius*Cos(a),h*q,radius*Sin(a)));uv.Add(new Vector2(i/(float)n,q));int k=v.Count-1;if(i*j>0)tr.AddRange(new[]{k-n-2,k,k-1,k-n-2,k-n-1,k});
    }
    var mesh=new Mesh();mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(tr,0);mesh.RecalculateNormals();mesh.RecalculateTangents();return mesh;
 }
 static void JUmbrellaGroup(IGroup g,Vector3 p,float h,string textile,int seed){
    g.Rod("Walnut edge",p,p+Vector3.up*h,.0065f,12);
    g.Put(textile,JUmbrella(h-.20f,.055f,seed),p+Vector3.up*.036f,Quaternion.identity,Vector3.one);
    g.Spin("Brushed brass",p,(.004f,0),(.008f,0),(.008f,.037f),(.005f,.043f));
    var q=p+Vector3.up*h;for(int i=0;i<16;i++){float a=i*PI/16,b=(i+1)*PI/16;g.Rod("Walnut edge",q+HP(.041f*(1-Cos(a)),.041f*Sin(a),0),q+HP(.041f*(1-Cos(b)),.041f*Sin(b),0),.008f,10);}
    g.Rod("Walnut edge",q+HP(.082f,0,0),q+HP(.082f,-.028f,0),.008f,10);
    g.Spin("Brushed brass",p+Vector3.up*(h*.67f),(.036f,0),(.043f,.004f),(.043f,.015f),(.036f,.018f),(.034f,.016f));
 }
 public static void ApplyEntryJ(){
    var dir=InteriorReviewDirectory();var scene=EditorSceneManager.OpenScene(ScenePath);
    iroot=GameObject.Find("Life interior I").transform;
    if(iroot.Find("J entry craft and storage"))throw new Exception("J already exists");
    ilog=Enumerable.Range(0,1500).Select(i=>"reserved-"+i).ToList();int first=ilog.Count;
    im=AssetDatabase.FindAssets("t:Material",new[]{LifeIDir.TrimEnd('/')}).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<Material>).Where(x=>x).ToDictionary(x=>x.name,x=>x);
    im["J heritage weave"]=AssetDatabase.LoadAssetAtPath<Material>(NaturalDir+"Anatolian wool.mat");
    im["J woven binding"]=AssetDatabase.LoadAssetAtPath<Material>(NaturalDir+"Forest tweed.mat");
    if(!im["J heritage weave"]||!im["J woven binding"])throw new Exception("Missing existing G licensed material");
    var old=GameObject.Find("Cottage • entry").transform;
    foreach(var r in old.GetComponentsInChildren<MeshRenderer>())if(r.enabled&&r.name is "Wood" or "Sea salt panelling" or "Brass" or "Ivory" or "Sage"){
        if(r.bounds.center.x < -9.0f||r.bounds.center.x> -7.4f)throw new Exception("Unexpected entry visual scope "+r.name);
        r.enabled=false;ilog.Add("Replaced old entry surface "+InteriorPath(r.transform));
    }
    var h=GameObject.Find("Interior decor H").transform;var entry=h.Find("Welcoming entry");
    foreach(var r in entry.GetComponentsInChildren<MeshRenderer>())if(r.name is "Oat fabric" or "Rose linen" or "Wool main" or "Wool border" or "Cream linen")r.enabled=false;
    // Keep the real original hardware rail, replace the broken/alpha-looking scarf with physical fabric.
    // Furniture support: old fitted shoe collider stays in same part of the entrance, set to new actual geometry.
    var c=old.GetComponentsInChildren<BoxCollider>().Single(a=>Abs(a.bounds.center.x+8.186f)<.12f&&Abs(a.bounds.center.z-6.537f)<.20f);
    float x=-8.186f,z=6.567f,w=1.13f,depth=.457f;
    c.transform.position=HP(x,3.137f,z);c.transform.rotation=Quaternion.identity;
    c.center=c.transform.InverseTransformPoint(HP(x,2.862f,z));
    var sc=c.transform.lossyScale;c.size=HP(w/Abs(sc.x),.546f/Abs(sc.y),depth/Abs(sc.z));
    var action=c.GetComponent<Home3DInteractable>();if(!action)action=c.gameObject.AddComponent<Home3DInteractable>();
    action.action=Home3DInteractable.Kind.Chair;action.prompt="坐下换鞋";
    ilog.Add("Actual fitted shoe bench chair anchor "+V3i(c.transform.position)+" measured collider "+V3i(c.bounds.size));
    var g=new IGroup("J entry craft and storage");
    // Walnut perimeter, warm oak sitting surface; closed shaker door plus real open shoe cubbies.
    g.Box("Walnut edge",HP(x,2.633f,z),HP(w-.075f,.086f,depth-.064f),.012f);
    foreach(int s in new[]{-1,1})g.Box("Oak joinery",HP(x+s*(w*.5f-.025f),2.858f,z),HP(.05f,.50f,depth),.012f);
    g.Box("Oak joinery",HP(x,2.66f,z),HP(w-.10f,.047f,depth-.050f),.012f);
    g.Box("Walnut edge",HP(x,2.848f,z-depth*.5f+.021f),HP(w-.094f,.414f,.034f),.008f);
    g.Box("Oak joinery",HP(x+.055f,2.867f,z),HP(.035f,.399f,depth-.055f),.006f);
    g.Box("Oak joinery",HP(x-.254f,2.868f,z+.005f),HP(.530f,.034f,depth-.054f),.008f);
    // Right closed cabinet with inset panel, slender turned brass handle and a useful shallow drawer.
    float rx=x+.294f;
    g.Box("Walnut edge",HP(rx,2.818f,z+.205f),HP(.448f,.28f,.041f),.012f);
    g.Box("Sage lacquer",HP(rx,2.818f,z+.233f),HP(.374f,.211f,.019f),.008f);
    g.Box("Walnut edge",HP(rx,2.995f,z+.204f),HP(.449f,.062f,.042f),.009f);
    g.Rod("Brushed brass",HP(rx-.065f,2.997f,z+.232f),HP(rx+.065f,2.997f,z+.232f),.007f,12);
    g.Spin("Brushed brass",HP(rx+.122f,2.824f,z+.246f),(.013f,0),(.018f,.009f),(.013f,.019f),(0,.022f));
    g.Box("Oak joinery",HP(x,3.058f,z),HP(w+.030f,.056f,depth+.027f),.022f);
    // Cushion is a soft freestanding pad, not a giant white plastic lump; edge piping is geometry.
    g.Box("Oat upholstery",HP(x-.025f,3.119f,z+.012f),HP(.93f,.081f,.390f),.038f);
    foreach(int s in new[]{-1,1})g.Rod("Natural mustard",HP(x-.407f,3.106f,z+s*.179f),HP(x+.353f,3.106f,z+s*.179f),.0042f,10);
    foreach(int s in new[]{-1,1}){
        var q=Quaternion.Euler(0,s*5,0);var p=HP(x-.29f+s*.105f,2.694f,z+.023f);
        g.Put("Walnut edge",ISlipper(.238f,.102f),p,q,Vector3.one);
        g.Pillow("Muted pink linen",p+HP(0,.045f,.034f),q,HP(.19f,.25f,.20f),s+9);
    }
    // A small canvas bag and real two-sided scarf hangs off the existing hooks, no torn old geometry.
    g.Put("Muted pink linen",JScarf(.19f,.58f),HP(-8.31f,4.061f,6.508f),Quaternion.identity,Vector3.one);
    JBag(g,HP(-7.98f,3.91f,6.493f));
    // Floor-standing pot pedestal, separate from the seat and directly underneath the actual pot.
    float px=-8.97f,pz=6.568f;
    g.Box("Walnut edge",HP(px,2.622f,pz),HP(.31f,.066f,.31f),.015f);
    foreach(int s in new[]{-1,1})foreach(int t in new[]{-1,1})g.Rod("Oak joinery",HP(px+s*.112f,2.645f,pz+t*.112f),HP(px+s*.119f,3.151f,pz+t*.119f),.024f,12);
    g.Box("Oak joinery",HP(px,3.157f,pz),HP(.31f,.046f,.31f),.013f);
    foreach(var r in GameObject.Find("Workshop joinery").GetComponentsInChildren<MeshRenderer>().Where(r=>r.name.Contains("Workshop botany Cottage • entry"))){
        r.transform.position+=HP(px+8.564f,3.181f-3.174605f,pz-6.864f);ilog.Add("Re-seat entire real existing botanical part "+InteriorPath(r.transform));
    }
    // The old frame is an authentic mirror, not a new fake decal. Bring it to the adjacent use station.
    var mirror=IChild("Studio • crafted furnishings","Fitted • ornate_mirror_01",-10.39f,6.59f);
    IMove(mirror,HP(-7.27f,0,6.294f)-HP(mirror.position.x,0,mirror.position.z),"reused real entry mirror aligns to wall beside bench");
    // Umbrella stand with a real hollow rim and folded umbrellas. Clear of door sweep.
    float ux=-7.31f,uz=6.62f;
    g.Spin("Muted teal ceramic",HP(ux,2.5886f,uz),(0,0),(.102f,0),(.128f,.013f),(.127f,.055f),(.115f,.35f),(.123f,.385f),(.114f,.399f),(.099f,.39f),(.092f,.06f),(0,.051f));
    g.Spin("Brushed brass",HP(ux,2.94f,uz),(.114f,0),(.121f,.002f),(.121f,.014f),(.114f,.017f),(.112f,.014f));
    JUmbrellaGroup(g,HP(ux-.048f,2.643f,uz-.022f),.66f,"Muted pink linen",3);
    JUmbrellaGroup(g,HP(ux+.048f,2.645f,uz+.026f),.74f,"Moss wool",8);
    // Local real warm glass/linen sconce above the mirror; support from wall, no global exposure shift.
    var lp=HP(-7.27f,4.67f,6.505f);
    g.Box("Walnut edge",HP(lp.x,lp.y,6.282f),HP(.115f,.155f,.067f),.015f);
    g.Rod("Brushed brass",HP(lp.x,lp.y-.023f,6.31f),lp+HP(0,-.023f,-.012f),.011f,12);
    g.Spin("Brushed brass",lp,(.049f,-.063f),(.061f,-.065f),(.061f,-.053f),(.049f,-.051f));
    g.Spin("Ivory cotton",lp,(.052f,-.054f),(.092f,.011f),(.073f,.128f),(.058f,.146f),(.052f,.144f),(.064f,.126f),(.085f,.013f),(.047f,-.052f));
    var l=new GameObject("Candlelight").AddComponent<Light>();l.transform.SetParent(iroot,false);l.transform.position=lp+HP(0,-.040f,.015f);l.transform.rotation=Quaternion.LookRotation(Vector3.down+Vector3.forward*.75f);l.type=LightType.Spot;l.spotAngle=118;l.innerSpotAngle=66;l.range=3.0f;l.intensity=2.5f;l.color=HC(1,.86f,.72f);l.shadows=LightShadows.None;
    g.Save();
    ICollider("J pot pedestal",HP(px,2.877f,pz),HP(.31f,.575f,.31f));
    ICollider("J umbrella holder",HP(ux,2.79f,uz),HP(.25f,.40f,.25f));
    // Preserve the former G entry's stronger patterned textile, in its actual circulation direction.
    var library=h.Find("Library and window conversation");
    foreach(var f in library.GetComponentsInChildren<MeshFilter>())if(f.name is "Wool main" or "Cream linen")
        IRegion(f,p=>p.y<2.65f&&p.x> -1.42f&&p.x<.92f&&p.z>7.39f&&p.z<10.54f,Vector3.zero,true);
    g=new IGroup("J entry woven path");JRunner(g,-5f,7.52f,1.58f,1.13f);
    JRunner(g,-8.02f,8.22f,1.37f,1.42f);
    JRunner(g,-.76f,8.77f,1.47f,3.52f);
    // Contrast from darker real wood and sage enamel on the existing divider, not a whole home re-skin.
    var divider=h.Find("H2 living entry divider");
    foreach(var r in divider.GetComponentsInChildren<MeshRenderer>()){
        IFinishRenderer(r,"Honey oak","Oak joinery");IFinishRenderer(r,"Milk paint","Sage lacquer");
    }
    // The existing authentic console gets a simple arrival tray and house keys placed on its real top.
    var con=IChild("Studio • crafted furnishings","Fitted • chinese_console_table",-1.51f,6.83f);
    float cy=H2SeatY(con,-1.51f,6.83f,3.15f,3.36f);
    if(cy>3.17f){
        var p=HP(-1.51f,cy+.013f,6.83f);g.Box("Walnut edge",p,HP(.255f,.025f,.154f),.013f,3);
        g.Box("Warm ceramic",p+HP(0,.016f,0),HP(.224f,.008f,.125f),.008f,3);
        var q=p+HP(-.051f,.024f,.015f);
        for(int j=0;j<18;j++){float a=j*2*PI/18,b=(j+1)*2*PI/18;g.Rod("Brushed brass",q+HP(.017f*Cos(a),0,.017f*Sin(a)),q+HP(.017f*Cos(b),0,.017f*Sin(b)),.0019f,8);}
        g.Box("Brushed brass",q+HP(.048f,0,.009f),HP(.044f,.004f,.008f),.002f,12);
        g.Box("Brushed brass",q+HP(.069f,0,.014f),HP(.009f,.004f,.017f),.001f,12);
        ilog.Add("Console measured support y="+cy);
    }
    g.Save();
    Physics.SyncTransforms();IContactBake();IReflectedLight();AssetDatabase.SaveAssets();
    File.WriteAllLines(Path.Combine(dir,"J-Changes.tsv"),ilog.Skip(first));
    EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("J save failed");
    InteriorCollisionAudit(dir,"AfterJ");
    Debug.Log("J ENTRY MAJOR COMPLETE "+(ilog.Count-first));
 }
 public static void PolishEntryJ2(){
    var dir=InteriorReviewDirectory(); var scene=EditorSceneManager.OpenScene(ScenePath);
    iroot=GameObject.Find("Life interior I").transform;
    ilog=Enumerable.Range(0,1800).Select(i=>"reserved-"+i).ToList();int first=ilog.Count;
    var work=iroot.Find("J entry craft and storage");var delta=HP(0,0,.38f);
    foreach(var f in work.GetComponentsInChildren<MeshFilter>())if(f.name is "Walnut edge" or "Oak joinery")
        IRegion(f,p=>p.x>-9.15f&&p.x<-8.80f&&p.z>6.39f&&p.z<6.75f&&p.y>2.55f&&p.y<3.20f,delta);
    foreach(var r in GameObject.Find("Workshop joinery").GetComponentsInChildren<MeshRenderer>().Where(r=>r.name.Contains("Workshop botany Cottage • entry")))IMove(r.transform,delta,"move whole supported plant in front of real window sill");
    IMove(iroot.Find("J pot pedestal"),delta,"aligned true pedestal collider; keep bench and door running clearance");
    var big=IChild("Studio • collected furniture","Collection • potted_plant_01",-7.21f,8.02f);
    IMove(big,HP(.74f,0,1.40f),"clear entry view and actual arrival lane with existing real plant; keep indoor grouping");
    Physics.SyncTransforms();IContactBake();IReflectedLight();AssetDatabase.SaveAssets();
    File.WriteAllLines(Path.Combine(dir,"J2-Changes.tsv"),ilog.Skip(first));
    EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("J2 save failed");
    InteriorCollisionAudit(dir,"AfterJ2");
    Debug.Log("J2 window sill clearance and doorway composition complete");
 }
}

