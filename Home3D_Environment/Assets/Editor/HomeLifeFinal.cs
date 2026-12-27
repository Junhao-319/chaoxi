using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using static UnityEngine.Mathf;

public static partial class Home3DShowcaseBuilder {
 static void I2WarmFabric(string target,string source,Color color,float smooth){
    var a=im[target];
    var b=AssetDatabase.LoadAssetAtPath<Material>("Assets/FieldStudio/DecorPolishH2/"+source+".mat");
    if(!a||!b||!b.GetTexture("_BaseMap"))throw new Exception("Missing tested H2 fabric "+source);
    a.SetTexture("_BaseMap",b.GetTexture("_BaseMap"));
    a.SetTextureScale("_BaseMap",b.GetTextureScale("_BaseMap"));
    a.SetColor("_BaseColor",color);a.SetFloat("_Smoothness",smooth);
    EditorUtility.SetDirty(a);
    ilog.Add("Warm cloth "+target+": tested warmer diffuse weave + existing licensed PBR normal detail");
 }
 static void I2Position(string name,float x,float z,Vector3 at,string why){
    var t=IChild("Studio • collected furniture","Collection • "+name,x,z);
    IMove(t,at-t.position,why);
 }
 static void I2CabinetContents(IGroup g,Transform cab,float x,float z,float low,float high,bool bedroom){
    float surface=H2SeatY(cab,x,z,low,high);
    if(surface<=low+.006f){ilog.Add("Cabinet shelf skipped: no measured support "+V3i(cab.position)+" "+low);return;}
    ilog.Add("Measured shelf support "+V3i(HP(x,surface,z)));
    if(bedroom){
        IFold(g,HP(x,surface+.001f,z),.23f,.22f,.043f,"Ivory cotton",2);
        IFold(g,HP(x,surface+.044f,z),.21f,.20f,.039f,"Muted pink linen",-1);
    }else{
        IBook(g,HP(x,surface+.002f,z),.22f,.15f,.027f,6,"Moss wool");
        IBook(g,HP(x,surface+.029f,z+.01f),.18f,.135f,.025f,-6,"Muted pink linen");
    }
 }
 public static void PolishLifeI2(){
    var dir=InteriorReviewDirectory();var scene=EditorSceneManager.OpenScene(ScenePath);
    iroot=GameObject.Find("Life interior I").transform;
    if(iroot.Find("I2 precise domestic details"))throw new Exception("Already corrected");
    ilog=File.ReadAllLines(Path.Combine(dir,"I-Changes.tsv")).ToList();
    int first=ilog.Count;
    im=AssetDatabase.FindAssets("t:Material",new[]{LifeIDir.TrimEnd('/')}).Select(AssetDatabase.GUIDToAssetPath)
       .Select(AssetDatabase.LoadAssetAtPath<Material>).Where(x=>x).ToDictionary(x=>x.name,x=>x);
    // The real I player showed this albedo was visibly too blue; retain normal weave, restore warm fabric color.
    I2WarmFabric("Oat upholstery","Oat fabric",HC(1.02f,.95f,.85f),.18f);
    I2WarmFabric("Ivory cotton","Cream linen",HC(1.03f,1.02f,.96f),.16f);
    I2WarmFabric("Muted pink linen","Rose linen",HC(1.05f,.97f,.93f),.17f);
    I2WarmFabric("Rug wool field","Wool main",HC(.94f,.90f,.83f),.16f);
    // Preserve original living-room physical sample point, rather than changing the audit target.
    var delta=HP(0,0,-.40f);
    IMove(GameObject.Find("Cottage • Coffee table").transform,delta,"real tea station and collider shift to restore circulation sample");
    foreach(var mf in iroot.Find("I conversation and tea").GetComponentsInChildren<MeshFilter>()) IRegion(mf,p=>p.x>-9.99f&&p.x<-8.91f&&p.y>(mf.name=="Walnut edge"?2.54f:2.649f)&&p.z>11.04f&&p.z<12.70f,delta);
    // Old freely placed props are independent scene roots, not table children. Real I images revealed them.
    I2Position("ceramic_vase_01",-9.51f,13.72f,HP(-7.38f,3.334f,11.31f),"re-seat orphan vase on actual console top");
    I2Position("brass_vase_03",-10.785f,11.543f,HP(-7.38f,3.334f,12.06f),"re-seat orphan brass vase on actual console top");
    I2Position("wicker_basket_02",-10.539f,11.448f,HP(-7.38f,2.792f,12.35f),"re-seat orphan wicker storage on console bottom shelf");
    // Real bed leg hardware remained visible on the rug after the bed was moved. Move the entire matched low region.
    var bed=GameObject.Find("Cottage • bedroom").transform;
    foreach(var f in bed.GetComponentsInChildren<MeshFilter>())if(f.name=="Brass")
        IRegion(f,p=>p.x>-19.20f&&p.x<-17.05f&&p.z>25.40f&&p.z<27.81f&&p.y>2.55f&&p.y<2.83f,HP(0,0,.60f));
    // The two real hanging tops must not overlap the old centre towel, as shown by actual I rail screenshot.
    var laundry=iroot.Find("I integrated laundry operation");
    IRegionRoot(laundry,p=>Abs(p.x-4.05f)<.125f&&p.z>14.28f&&p.z<14.84f&&p.y>3.12f&&p.y<4.08f,HP(0,0,.42f));
    var g=new IGroup("I2 precise domestic details");
    // Solid substrate closes the kitchen and laundry backsplash joints (no floating tile or cap).
    g.Box("Milk lacquer",HP(11.584f,3.727f,26.50f),HP(.055f,.424f,1.49f),.004f);
    g.Box("Milk lacquer",HP(11.626f,3.651f,13.74f),HP(.046f,.178f,3.01f),.004f);
    // Two brackets secure the real counter light to the wall structure instead of appearing suspended in glass.
    foreach(int s in new[]{-1,1})
        g.Rod("Brushed brass",HP(11.43f,4.715f,15.08f+s*.25f),HP(11.814f,4.715f,15.08f+s*.25f),.011f,12);
    // Existing cabinet storage is now usable and varied: middle clean linens, upper fabric, bottom laundry box.
    var shel=IChild("Studio • collected furniture","Collection • wooden_display_shelves_01",8.79f,16.86f);
    float sx=8.79f,sz=16.86f;
    float y=H2SeatY(shel,sx,sz,3.03f,3.20f);
    if(y>3.035f){
        g.Box("Wicker",HP(sx,y+.082f,sz),HP(.275f,.163f,.27f),.021f);
        g.Box("Oak joinery",HP(sx,y+.173f,sz),HP(.282f,.027f,.28f),.008f);
        g.Rod("Brushed brass",HP(sx-.053f,y+.094f,sz-.144f),HP(sx+.053f,y+.094f,sz-.144f),.006f);
        ilog.Add("Measured laundry lower shelf "+y);
    }
    foreach(float yy in new[]{3.4886f,3.9186f}){
        var v=H2SeatY(shel,sx,sz,yy-.035f,yy+.035f);
        if(v<=yy-.03f)continue;
        IFold(g,HP(sx,v+.001f,sz),.28f,.25f,.065f,yy<3.7f?"Oat upholstery":"Moss wool",1);
        IFold(g,HP(sx,v+.066f,sz),.25f,.22f,.058f,"Ivory cotton",-2);
        if(yy<3.7f)IFold(g,HP(sx,v+.124f,sz),.23f,.21f,.045f,"Muted pink linen",3);
        ilog.Add("Measured laundry linen shelf "+v);
    }
    // The recovered two tall cabinets get room-specific real contents with measured shelf height.
    var live=IChild("Studio • collected furniture","Collection • chinese_cabinet",-8.31f,16.82f);
    I2CabinetContents(g,live,-8.5f,16.79f,4.0f,4.75f,false);
    I2CabinetContents(g,live,-8.12f,16.79f,4.75f,5.18f,false);
    var sleep=IChild("Studio • collected furniture","Collection • chinese_cabinet",-21.51f,26.93f);
    I2CabinetContents(g,sleep,-21.48f,26.73f,3.95f,4.70f,true);
    I2CabinetContents(g,sleep,-21.48f,27.12f,4.70f,5.05f,true);
    // Cloth pads at the existing bare functional bench, seated on the real measured wooden seat.
    var bench=IChild("Studio • collected furniture","Collection • painted_wooden_bench",9.34f,12.25f);
    var by=H2SeatY(bench,9.34f,12.25f,3.0f,3.42f);
    if(by>3.006f)g.Box("Oat upholstery",HP(9.34f,by+.037f,12.25f),HP(1.27f,.074f,.47f),.035f);
    g.Save();
    Physics.SyncTransforms();IContactBake();IReflectedLight();
    File.WriteAllLines(Path.Combine(dir,"I2-Changes.tsv"),ilog.Skip(first));
    AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
    if(!EditorSceneManager.SaveScene(scene))throw new IOException("I2 scene save failed");
    InteriorCollisionAudit(dir,"AfterI2");
    Debug.Log("LIFE I2 ACTUAL correction complete "+(ilog.Count-first));
 }
 public static void ResolveLifeI2Legs(){
    var dir=InteriorReviewDirectory();var scene=EditorSceneManager.OpenScene(ScenePath);
    iroot=GameObject.Find("Life interior I").transform;
    var f=iroot.Find("I conversation and tea/Walnut edge").GetComponent<MeshFilter>();
    if(f.sharedMesh.name.StartsWith("Life region"))throw new Exception("Table lower frame already shifted");
    ilog=File.ReadAllLines(Path.Combine(dir,"I-Changes.tsv")).Concat(File.ReadAllLines(Path.Combine(dir,"I2-Changes.tsv"))).ToList();
    int first=ilog.Count;
    IRegion(f,p=>p.x>-9.99f&&p.x<-8.91f&&p.y>2.54f&&p.z>11.04f&&p.z<12.70f,HP(0,0,-.40f));
    if(ilog.Count!=first+1||!ilog.Last().StartsWith("Shift region"))throw new Exception("Full lower assembly was not shifted");
    Physics.SyncTransforms();IContactBake();IReflectedLight();AssetDatabase.SaveAssets();
    File.WriteAllLines(Path.Combine(dir,"I2-LowerFrame.tsv"),ilog.Skip(first));
    EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Table lower frame correction save failed");
    InteriorCollisionAudit(dir,"AfterI2-Final");
    Debug.Log("LIFE I2 LowerFrame settled");
 }
 public static void FinishLifeI2b(){
    var dir=InteriorReviewDirectory();var scene=EditorSceneManager.OpenScene(ScenePath);
    iroot=GameObject.Find("Life interior I").transform;
    ilog=File.ReadAllLines(Path.Combine(dir,"I-Changes.tsv")).Concat(File.ReadAllLines(Path.Combine(dir,"I2-Changes.tsv"))).Concat(File.ReadAllLines(Path.Combine(dir,"I2-LowerFrame.tsv"))).ToList();
    int first=ilog.Count;
    var cab=IChild("Studio • crafted furnishings","Fitted • painted_wooden_nightstand",-19.61f,27.93f);
    var clock=GameObject.Find("Fitted • alarm_clock_01");
    if(!clock||Vector2.Distance(new Vector2(clock.transform.position.x,clock.transform.position.z),new Vector2(-19.61f,27.18f))>.04f)throw new Exception("Expected exact original clock position");
    float cx=-19.47f,cz=27.80f;
    float y=H2SeatY(cab,cx,cz,3.13f,3.33f);
    if(y<3.16f)throw new Exception("No verified bedside support");
    IMove(clock.transform,HP(cx,y+.002f,cz)-clock.transform.position,"original floating alarm now sits on measured cabinet top");
    ilog.Add("Clock physical support "+V3i(HP(cx,y,cz)));
    var drape=GameObject.Find("Estate • natural surfaces").transform.Find("Window linen 1/Linen drape 1 1");
    if(!drape)throw new Exception("Missing real overlapping curtain");
    var r=drape.GetComponent<MeshRenderer>();
    float edge=r.bounds.min.x;
    IMove(drape,HP(.17f,0,0),"clear physical 0.10m headboard/curtain overlap; still lies on same rod");
    ilog.Add("Curtain left edge "+edge.ToString("F4")+" -> "+r.bounds.min.x.ToString("F4")+" headboard nominal right edge -17.2440");
    Physics.SyncTransforms();IContactBake();IReflectedLight();
    AssetDatabase.SaveAssets();File.WriteAllLines(Path.Combine(dir,"I2b-Changes.tsv"),ilog.Skip(first));
    EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("I2b save failed");
    InteriorCollisionAudit(dir,"AfterI2b-Final");
    Debug.Log("LIFE I2b two measured bedside corrections complete");
 }
}


