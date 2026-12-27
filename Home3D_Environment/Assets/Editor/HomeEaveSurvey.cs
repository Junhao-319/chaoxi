using UnityEngine;
using UnityEditor.SceneManagement;
using System.Linq;
public static partial class Home3DShowcaseBuilder{
 public static void InspectEaves(){
    EditorSceneManager.OpenScene(ScenePath);
    foreach(var f in Object.FindObjectsByType<MeshFilter>()){
        var r=f.GetComponent<Renderer>();if(!r||!r.sharedMaterial)continue;
        if(f.transform.root.name=="Cedar cottage"&&f.name=="Roof"&&r.bounds.min.z<1){
            Debug.Log($"EAVE {f.transform.parent.name} {f.sharedMesh.name} {r.bounds}");
            var v=f.sharedMesh.vertices.Select(p=>f.transform.TransformPoint(p)).Where(p=>p.z<1).ToArray();
            foreach(var p in v.Distinct().OrderBy(p=>p.z).Take(10))Debug.Log($"EDGE {p:F3}");
        }
        if(f.transform.root.name=="Paddock"&&r.bounds.size.y<.5f)Debug.Log($"PAVE {f.name} {r.sharedMaterial.name} {r.bounds} {f.sharedMesh.vertexCount}");
        if(f.name=="Woodlot 0 -2"||f.name=="Garden orchards"||f.name=="Tree sprays 0 -2")Debug.Log($"TREE {f.name} {f.sharedMesh.name} {f.sharedMesh.vertexCount} {f.transform.position}");
    }
    foreach(var m in Object.FindObjectsByType<MeshRenderer>().Where(r=>Vector3.Distance(r.bounds.center,new Vector3(-4.65f,3.2f,12.5f))<2.2f).SelectMany(r=>r.sharedMaterials).Distinct()){
        if(m&&m.HasProperty("_Smoothness"))Debug.Log($"LOUNGE {m.name} {m.shader.name} {m.GetFloat("_Smoothness")} {UnityEditor.AssetDatabase.GetAssetPath(m)}");
    }
 }
}
