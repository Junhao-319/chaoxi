using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
using System.Collections.Generic;
public static partial class Home3DShowcaseBuilder{
 public static void SurveyP0(){EditorSceneManager.OpenScene(ScenePath);CheckP0();}
 static void CheckP0(){
    Physics.SyncTransforms();
    CheckReach();
    var all=Object.FindObjectsByType<Collider>().Where(c=>c.enabled&&!c.isTrigger).ToArray();
    var boxes=all.Where(c=>c.gameObject.layer==9).ToArray();
    var report=new List<string>();
    string Id(Collider c)=>c.transform.root.name+"/"+c.name+" "+c.bounds.center.ToString("F2");
    int checkedPairs=0;
    for(int i=0;i<boxes.Length;i++){
        var a=boxes[i];
        for(int j=i+1;j<boxes.Length;j++){
            var b=boxes[j];if(!a.bounds.Intersects(b.bounds))continue;
            checkedPairs++;
            if(Physics.ComputePenetration(a,a.transform.position,a.transform.rotation,b,b.transform.position,b.transform.rotation,out var dir,out float depth)&&depth>.025f)
                report.Add($"Overlap {depth:F3} {Id(a)} | {Id(b)}");
        }
        if(a.transform.root.name.StartsWith("Studio")&&a.bounds.min.y>2.66f)
            report.Add($"Raised {a.bounds.min.y:F2} {Id(a)}");
    }
    foreach(var m in Object.FindObjectsByType<MeshFilter>()){
        if(m.name=="Wood"&&m.transform.root.name=="Tea and embers"||m.name=="Terracotta"||m.transform.root.name=="Garden keepsakes"&&m.name=="Sage")
            report.Add($"Mesh {m.transform.root.name}/{m.name} {m.GetComponent<Renderer>().bounds} verts {m.sharedMesh.vertexCount}");
    }
    report.Sort();System.IO.File.WriteAllLines("P0-inspection.txt",report);
    Debug.Log($"P0_SCAN solids={all.Length} layer9={boxes.Length} pairs={checkedPairs} records={report.Count}");
 }
}

