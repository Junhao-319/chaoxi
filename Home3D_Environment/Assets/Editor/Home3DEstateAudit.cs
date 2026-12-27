using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;
using System.Linq;
using System.IO;
using System.Collections.Generic;
public static partial class Home3DShowcaseBuilder {
    public static void AuditAndBuild(){
        var scene=EditorSceneManager.OpenScene(ScenePath);
        var priorDecor=GameObject.Find("Studio • house in use");if(priorDecor)Object.DestroyImmediate(priorDecor);
        Outfit();Finishes();Cabinetry();RaiseRooms();Collections();NaturalRooms();MeasureOpenings();SkylightFinish();OutsideFinish();AssetDatabase.SaveAssets();if(!EditorSceneManager.SaveScene(scene))throw new IOException();
        var all=Object.FindObjectsByType<Renderer>();
        var counts=all.SelectMany(r=>r.sharedMaterials).Where(m=>m).GroupBy(m=>m).ToDictionary(g=>g.Key,g=>g.Count());var materials=counts.Keys.ToArray();
        var byName=new Dictionary<string,Material>();
        foreach(var m in materials)byName[m.name]=m;
        using(var report=new StreamWriter("MaterialSurvey.csv",false,new System.Text.UTF8Encoding(true))){
            report.WriteLine("material,shader,count,albedo,normal,roughness,asset");
            foreach(var m in materials.OrderBy(m=>m.name)){
                string Field(string prop)=>m.HasProperty(prop)&&m.GetTexture(prop)?m.GetTexture(prop).name:"";
                string Clean(string v)=>v.Replace(',',' ');
                report.WriteLine(string.Join(",",Clean(m.name),Clean(m.shader.name),counts[m],Field("_BaseMap"),Field("_BumpMap"),Field("_MetallicGlossMap"),Clean(AssetDatabase.GetAssetPath(m))));
            }
        }
        var home=GameObject.Find("Cedar cottage").transform;
        var floors=home.GetComponentsInChildren<BoxCollider>().Where(c=>c.gameObject.layer==8).OrderByDescending(c=>c.bounds.size.sqrMagnitude);
        Debug.Log("ESTATE_FLOOR "+floors.First().bounds);
        var roof=home.GetComponentsInChildren<Renderer>().Where(r=>r.transform.parent.name=="Lift roof").ToArray();
        Debug.Log("ESTATE_ROOF "+roof.Max(r=>r.bounds.max.y));
        Debug.Log("ESTATE_MATERIALS "+materials.Length);
        BuildWindowsPlayer();
    }
}




