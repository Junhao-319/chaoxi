using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UObj=UnityEngine.Object;
public static partial class Home3DShowcaseBuilder {
 static bool DecorInside(Vector3 p)=>p.x>-22.3f&&p.x<12.3f&&p.z>5.8f&&p.z<28.9f&&p.y>=2.2f&&p.y<7.2f;
 public static void SurveyDecorH(){
    var dir=InteriorReviewDirectory();
    var scene=EditorSceneManager.OpenScene(ScenePath);Physics.SyncTransforms();
    using(var o=new StreamWriter(Path.Combine(dir,"Furniture.tsv"))){
        o.WriteLine("name\troot\tposition\tyaw\tcenter\tsize\trenders\tcolliders\tactions\tmaterials");
        foreach(var root in scene.GetRootGameObjects()){
            if(!(root.name.StartsWith("Cottage • ")||root.name.StartsWith("Studio • ")||root.name.StartsWith("Estate • ")||root.name=="Interior craft F"||root.name=="Interior craft G"))continue;
            foreach(Transform t in root.transform){
                var rs=t.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled&&r.bounds.size.magnitude>.015f).ToArray();
                if(rs.Length==0||!rs.Any(r=>DecorInside(r.bounds.center)))continue;
                var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
                var cols=t.GetComponentsInChildren<BoxCollider>().Where(c=>c.enabled).ToArray();
                var acts=t.GetComponentsInChildren<Home3DInteractable>().Select(a=>a.action+":"+a.name+"@"+V3i(a.transform.position));
                var mats=rs.SelectMany(r=>r.sharedMaterials).Where(m=>m).Select(m=>m.name).Distinct();
                o.WriteLine($"{t.name}\t{root.name}\t{V3i(t.position)}\t{t.eulerAngles.y:F2}\t{V3i(b.center)}\t{V3i(b.size)}\t{rs.Length}\t{cols.Length}\t{string.Join(';',acts)}\t{string.Join(';',mats)}");
            }
        }
    }
    using(var o=new StreamWriter(Path.Combine(dir,"Solids.tsv"))){
        o.WriteLine("path\tcenter\tsize\trotation\taction");
        foreach(var c in UObj.FindObjectsByType<BoxCollider>().Where(c=>c.enabled&&DecorInside(c.bounds.center))){
            var a=c.GetComponent<Home3DInteractable>();
            o.WriteLine($"{InteriorPath(c.transform)}\t{V3i(c.bounds.center)}\t{V3i(c.bounds.size)}\t{V3i(c.transform.eulerAngles)}\t{(a?a.action+":"+a.prompt:"")}");
        }
    }
    using(var o=new StreamWriter(Path.Combine(dir,"Surfaces.tsv"))){
        o.WriteLine("path\tmesh\tmaterial\tcenter\tsize\tvertices");
        foreach(var f in UObj.FindObjectsByType<MeshFilter>()){
            if(!f.sharedMesh||!f.TryGetComponent<MeshRenderer>(out var r)||!r.enabled||!r.sharedMaterial)continue;
            var b=r.bounds;if(!DecorInside(b.center))continue;
            o.WriteLine($"{InteriorPath(f.transform)}\t{f.sharedMesh.name}\t{r.sharedMaterial.name}\t{V3i(b.center)}\t{V3i(b.size)}\t{f.sharedMesh.vertexCount}");
        }
    }
    InteriorCollisionAudit(dir,"BeforeH");
 }
}
