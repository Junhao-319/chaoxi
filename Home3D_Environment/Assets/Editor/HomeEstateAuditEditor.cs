using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UObj=UnityEngine.Object;

public static partial class Home3DShowcaseBuilder{
 public static void SurveyEstateK(){
    string dir=InteriorReviewDirectory();EditorSceneManager.OpenScene(ScenePath);
    var cam=Camera.main;if(!cam)throw new Exception("Actual scene has no MainCamera");
    var door=UObj.FindObjectsByType<Home3DInteractable>().First(a=>a.action==Home3DInteractable.Kind.Door);
    var rotation=door.pivot.localRotation;
    var proxy=new GameObject("Editor navigation audit only");var part=proxy.AddComponent<Home3DParticipation>();
    try{
        door.pivot.localRotation=Quaternion.Euler(0,-97,0);Physics.SyncTransforms();
        var map=new HomeEstateGrid(cam.transform.position);
        HomeEstateNavigationAudit.Export(map,part,dir,"BeforeK");
        using(var w=new StreamWriter(Path.Combine(dir,"BeforeK-SceneRoots.tsv"))){
            w.WriteLine("root\trenderers\tallMeshTriangles\trootPosition");
            foreach(var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().OrderBy(x=>x.name)){
                var renderers=root.GetComponentsInChildren<MeshRenderer>(false).Where(x=>x.enabled).ToArray();
                if(renderers.Length==0)continue;
                long tris=0;foreach(var r in renderers){var f=r.GetComponent<MeshFilter>();if(!f||!f.sharedMesh)continue;for(int i=0;i<f.sharedMesh.subMeshCount;i++)tris+=(long)f.sharedMesh.GetIndexCount(i)/3;}
                w.WriteLine($"{root.name}\t{renderers.Length}\t{tris}\t{V3i(root.transform.position)}");
            }
        }
        var fire=GameObject.Find("FirePit").transform.position;var area=new Bounds(fire+Vector3.up*.45f,new Vector3(2.3f,1.6f,2.3f));
        using(var w=new StreamWriter(Path.Combine(dir,"BeforeK-FireFoliage.tsv"))){
            w.WriteLine("renderer\tshader\troot\tcenter\tsize\tnearVertices\tnearPlantAnchors");
            foreach(var f in UObj.FindObjectsByType<MeshFilter>()){
                if(!f.sharedMesh||!f.TryGetComponent<MeshRenderer>(out var r)||!r.enabled||!r.bounds.Intersects(area)||!r.sharedMaterial)continue;
                string sh=r.sharedMaterial.shader.name;if(!sh.Contains("Foliage")&&!r.name.ToLowerInvariant().Contains("fern")&&!r.sharedMaterial.name.ToLowerInvariant().Contains("fern"))continue;
                var src=f.sharedMesh;int n=-1;var anchors=new HashSet<string>();
                if(src.isReadable&&src.vertexCount<300000){
                    var v=src.vertices;var uv=new List<Vector4>();src.GetUVs(1,uv);n=0;
                    for(int i=0;i<v.Length;i++){
                        var p=f.transform.TransformPoint(v[i]);
                        if(new Vector2(p.x-fire.x,p.z-fire.z).sqrMagnitude<1.02f*1.02f&&p.y<fire.y+1.2f)n++;
                        if(uv.Count==v.Length&&uv[i].w>.02f){
                            var a=f.transform.TransformPoint(new Vector3(uv[i].x,uv[i].y,uv[i].z));
                            if(new Vector2(a.x-fire.x,a.z-fire.z).sqrMagnitude<1.2f*1.2f)anchors.Add(V3i(a));
                        }
                    }
                }
                w.WriteLine($"{InteriorPath(r.transform)}\t{sh}\t{V3i(r.transform.root.position)}\t{V3i(r.bounds.center)}\t{V3i(r.bounds.size)}\t{n}\t{string.Join(";",anchors)}");
            }
        }
    }finally{door.pivot.localRotation=rotation;UObj.DestroyImmediate(proxy);Physics.SyncTransforms();}
    InteriorCollisionAudit(dir,"BeforeK-Interior");
    Debug.Log("ESTATE K READ ONLY COMPLETE");
 }
 public static void ReauditEstateK(){
    string dir=InteriorReviewDirectory();EditorSceneManager.OpenScene(ScenePath);
    var cam=Camera.main;
    var door=UObj.FindObjectsByType<Home3DInteractable>().First(a=>a.action==Home3DInteractable.Kind.Door);
    var angle=door.pivot.localRotation;var probe=new GameObject("Temporary actor approach audit");
    try{door.pivot.localRotation=Quaternion.Euler(0,-97,0);Physics.SyncTransforms();HomeEstateNavigationAudit.Export(new HomeEstateGrid(cam.transform.position),probe.AddComponent<Home3DParticipation>(),dir,"RecheckK2");}
    finally{door.pivot.localRotation=angle;UObj.DestroyImmediate(probe);Physics.SyncTransforms();}
 }
 public static void BuildCleanEstateReview(){
    var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-weatherReviewOutput");
    if(i<0||i+1>=args.Length)throw new ArgumentException("Missing output");
    var outdir=Path.GetFullPath(args[i+1]);
    if(Directory.Exists(outdir)||File.Exists(outdir))throw new IOException("Output must be new "+outdir);
    Directory.CreateDirectory(outdir);
    // Official Unity clean player build option regenerates derived player data; no source/assets/old builds removed.
    var b=BuildPipeline.BuildPlayer(new[]{ScenePath},Path.Combine(outdir,"Home3D.exe"),BuildTarget.StandaloneWindows64,BuildOptions.CleanBuildCache);
    Debug.Log($"CLEAN_ESTATE_BUILD={b.summary.result} errors={b.summary.totalErrors} warnings={b.summary.totalWarnings}");
    if(b.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new IOException(b.summary.result.ToString());
 }
}

