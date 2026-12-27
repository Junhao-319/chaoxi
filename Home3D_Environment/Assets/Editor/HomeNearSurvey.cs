using UnityEngine;
using UnityEditor.SceneManagement;
using System.Linq;
using System.Collections.Generic;
public static partial class Home3DShowcaseBuilder{
 static IEnumerable<(int start,int length,Bounds bounds)> PrimitiveRuns(MeshFilter f, Mesh shape){
    var vs=f.sharedMesh.vertices;var tr=f.sharedMesh.triangles;var keys=shape.triangles;
    for(int i=0;i<=tr.Length-keys.Length;i+=3){
        int offset=tr[i]-keys[0];
        if(offset<0||offset+shape.vertexCount>vs.Length||tr[i+1]-offset!=keys[1]||tr[i+keys.Length-1]-offset!=keys[keys.Length-1])continue;
        int j=2;while(j<keys.Length&&tr[i+j]==offset+keys[j])j++;
        if(j!=keys.Length)continue;
        var b=new Bounds(f.transform.TransformPoint(vs[offset]),Vector3.zero);
        for(int k=1;k<shape.vertexCount;k++)b.Encapsulate(f.transform.TransformPoint(vs[offset+k]));
        yield return (i,keys.Length,b);i+=keys.Length-3;
    }
 }
 public static void NearSurvey(){
    EditorSceneManager.OpenScene(ScenePath);
    var report=new List<string>();
    foreach(var type in new[]{PrimitiveType.Sphere,PrimitiveType.Cylinder,PrimitiveType.Cube}){
        var go=GameObject.CreatePrimitive(type);var m=go.GetComponent<MeshFilter>().sharedMesh;
        report.Add($"TEST {type} {m.vertexCount} {m.triangles.Length} {string.Join(",",m.triangles.Take(12))}");
        Object.DestroyImmediate(go);
    }
    foreach(var f in Object.FindObjectsByType<MeshFilter>()){
        if(!f.sharedMesh||!f.sharedMesh.isReadable||!f.TryGetComponent<MeshRenderer>(out var r))continue;
        string owner=f.transform.root.name;
        if(false&&!owner.StartsWith("Cottage")&&!owner.StartsWith("Overhead")&&!owner.StartsWith("Garden")&&!owner.StartsWith("Cedar")&&!owner.StartsWith("Estate")&&!owner.StartsWith("Rose")&&!owner.StartsWith("Pond pavilion"))continue;
        if(r.bounds.size.magnitude>70)continue;
        if(f.sharedMesh.name.StartsWith("Garden")||owner=="Garden keepsakes"||owner=="Cedar cottage"&&f.transform.parent.name.Contains("firewood")){
            var m=f.sharedMesh;
            report.Add($"RAW {owner}/{f.name} {m.name} {m.vertexCount} {m.triangles.Length} {r.bounds.center:F3} {r.bounds.size:F3} {string.Join(",",m.triangles.Take(9))}");
            var v=m.vertices;
            if(f.name=="Sage"||owner.EndsWith("bathroom")||owner.EndsWith("laundry")||owner.Contains("Overhead")||f.transform.parent.name.Contains("firewood")){
                for(int i=0;i+515<=v.Length&&i<26000;i+=515){
                    var b=new Bounds(f.transform.TransformPoint(v[i]),Vector3.zero);
                    for(int k=i;k<i+515;k++)b.Encapsulate(f.transform.TransformPoint(v[k]));
                    report.Add($"RUN {m.name} {i} {b.center:F3} {b.size:F3}");
                }
            }
        }
        foreach(var key in new[]{"Sphere","Cylinder","Cube"}){
            var go=GameObject.CreatePrimitive(System.Enum.Parse<PrimitiveType>(key));var list=PrimitiveRuns(f,go.GetComponent<MeshFilter>().sharedMesh).ToList();Object.DestroyImmediate(go);
            if(list.Count==0)continue;
            report.Add($"{owner}/{f.transform.parent?.name}/{f.name} {key} {list.Count} {r.sharedMaterial.name} {f.sharedMesh.name}");
            foreach(var item in list.Take(200))report.Add($"  {item.start} {item.bounds.center:F3} {item.bounds.size:F3}");
        }
    }
    System.IO.File.WriteAllLines("NearSurvey.txt",report);
 }
}
