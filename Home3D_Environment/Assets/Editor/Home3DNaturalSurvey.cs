using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;
using System.Linq;
public static partial class Home3DShowcaseBuilder{
 public static void ProbeEstate(){
 EditorSceneManager.OpenScene(ScenePath);
 using var w=new StreamWriter("Library/NaturalSurvey.txt");
 foreach(var r in Object.FindObjectsByType<MeshRenderer>()){
 if(!r.enabled||!r.sharedMaterial)continue;
 var t=r.transform;string mat=r.sharedMaterial.name;
 if(!t.root.name.StartsWith("Cottage")&&!t.root.name.StartsWith("Studio")&&!mat.StartsWith("Heartwood")&&mat!="Plaster"&&mat!="Limewash"&&mat!="WarmWindowGlass")continue;
 var mesh=r.GetComponent<MeshFilter>()?.sharedMesh;if(!mesh)continue;
 string uv="";
 if(mesh.isReadable&&mesh.uv.Length>0){
 var points=mesh.uv;uv=$"{points.Max(p=>p.x)-points.Min(p=>p.x):F2},{points.Max(p=>p.y)-points.Min(p=>p.y):F2} tan={mesh.tangents.Length}";
 }
 w.WriteLine($"{t.root.name}/{t.parent?.name}/{r.name} {mat} {r.bounds.center} {r.bounds.size} {uv}");
 }
 }
}
