using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using UObj=UnityEngine.Object;
public static partial class Home3DShowcaseBuilder {
 const string H3bDir="Assets/FieldStudio/DecorClearanceH3b/";
 static void H3bShift(Transform g,Func<Vector3,bool> select,Vector3 delta,string label,List<string> ledger){
    int total=0,meshes=0;
    foreach(var f in g.GetComponentsInChildren<MeshFilter>()){
        var orig=f.sharedMesh;if(!orig||!orig.isReadable)continue;
        var v=orig.vertices;var selected=new bool[v.Length];int n=0;
        for(int i=0;i<v.Length;i++)if(select(f.transform.TransformPoint(v[i]))){selected[i]=true;n++;}
        if(n==0)continue;
        // Never tear a mesh: each triangle must be entirely inside or outside the specific frame.
        for(int s=0;s<orig.subMeshCount;s++){
            var t=orig.GetTriangles(s);for(int i=0;i<t.Length;i+=3){int k=(selected[t[i]]?1:0)+(selected[t[i+1]]?1:0)+(selected[t[i+2]]?1:0);if(k is 1 or 2)throw new InvalidOperationException("Frame selection would split a triangle "+label);}
        }
        var copy=UObj.Instantiate(orig);copy.name=label+" "+meshes;
        for(int i=0;i<v.Length;i++)if(selected[i])v[i]=f.transform.InverseTransformPoint(f.transform.TransformPoint(v[i])+delta);
        copy.vertices=v;copy.RecalculateBounds();AssetDatabase.CreateAsset(copy,H3bDir+copy.name+".asset");f.sharedMesh=copy;total+=n;meshes++;
    }
    if(total<100||meshes<3)throw new Exception("Frame selection insufficient "+label+" "+total);
    ledger.Add(label+" translated "+V3i(delta)+" vertices="+total+" complete mesh groups="+meshes);
 }
 public static void ApplyDecorH3bClearance(){
    var dir=InteriorReviewDirectory();var scene=EditorSceneManager.OpenScene(ScenePath);
    var root=GameObject.Find("Interior decor H").transform;
    if(AssetDatabase.IsValidFolder(H3bDir.TrimEnd('/')))throw new IOException("H3b already exists");
    AssetDatabase.CreateFolder("Assets/FieldStudio","DecorClearanceH3b");
    var ledger=new List<string>();
    var living=root.Find("H3 living cottage gallery");var bed=root.Find("H3 bedroom personal botanical gallery");
    // TV slats are 2.54m tall about y=3.86 => actual top y=5.13. Frame base after shift 5.40m.
    H3bShift(living,p=>p.x>-13.34f&&p.x<-13.20f&&Abs(p.z-11.45f)<.86f&&Abs(p.y-4.95f)<.44f,HP(0,.87f,0),"TV relief above slats",ledger);
    // Former original framed mountain reaches y=4.5836; lift small floral frame bottom to y=4.73.
    H3bShift(living,p=>p.z>17.025f&&p.z<17.17f&&Abs(p.x+4.76f)<.33f&&Abs(p.y-4.95f)<.44f,HP(-.05f,.20f,0),"Living small botanical clearance",ledger);
    // Avoid the real doorway molding at x about -16.39, retain the other vertical frame spacing.
    H3bShift(bed,p=>p.z>17.51f&&p.z<17.65f&&Abs(p.x+16.01f)<.39f&&Abs(p.y-4.69f)<.52f,HP(.31f,.78f,0),"Bedroom floral frame clear portal",ledger);
    AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("H3b scene save failed");
    File.WriteAllLines(Path.Combine(dir,"H3b-Changes.tsv"),ledger);Physics.SyncTransforms();InteriorCollisionAudit(dir,"AfterH3b");
    Debug.Log("H3B exact three frame clearance correction saved");
 }
}
