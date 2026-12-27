using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;
using System.IO;
using System.Linq;
public static partial class Home3DShowcaseBuilder{
 public static void ScaleSurvey(){
 EditorSceneManager.OpenScene(ScenePath);
 using var w=new StreamWriter("Library/SizeReport.txt");
 var home=GameObject.Find("Cedar cottage").transform;
 foreach(Transform t in home)w.WriteLine("ROOT "+t.name+" "+t.position+" "+t.localScale);
 foreach(var r in home.GetComponentsInChildren<MeshRenderer>()){
  var mf=r.GetComponent<MeshFilter>();if(!mf||!mf.sharedMesh)continue;
  w.WriteLine("M "+r.transform.parent.name+" "+r.name+" "+r.bounds.min+" "+r.bounds.max+" "+mf.sharedMesh.isReadable+" "+mf.sharedMesh.vertexCount);
 }
 foreach(var c in Object.FindObjectsByType<BoxCollider>()){
 var b=c.bounds;if(b.center.x< -22.6||b.center.x>12.7||b.center.z<4||b.center.z>29)continue;
 w.WriteLine("B "+c.transform.parent?.name+" "+c.name+" "+b.center+" "+b.size+" "+c.gameObject.layer);
 }
 foreach(var id in "painted_wooden_cabinet painted_wooden_cabinet_02 wooden_display_shelves_01 chinese_cabinet Rockingchair_01 coffee_table_round_01 potted_plant_02 potted_plant_01 vintage_oil_lamp ceramic_vase_03 wicker_basket_02 side_table_tall_01 painted_wooden_stool bar_chair_round_01 painted_wooden_sofa folding_wooden_stool brass_vase_03 antique_ceramic_vase_01".Split(' ')){
 var actor=AssetDatabase.LoadAssetAtPath<GameObject>(Studio+id+"/model.fbx");
 if(!actor){w.WriteLine("MISSING "+id);continue;}
 var inst=Object.Instantiate(actor);var rr=inst.GetComponentsInChildren<Renderer>();
 if(rr.Length>0){
 var b=rr[0].bounds;foreach(var r in rr)b.Encapsulate(r.bounds);
 w.WriteLine("ITEM "+id+" "+b.size.ToString("F3")+" "+string.Join(",",rr.SelectMany(r=>r.sharedMaterials).Select(m=>m?m.name:"none").Distinct()));
 }
 Object.DestroyImmediate(inst);
 }
 }
}
