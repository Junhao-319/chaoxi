using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UObj=UnityEngine.Object;

public static partial class Home3DShowcaseBuilder{
 const string KDir="Assets/FieldStudio/EstateRepairK/";
 static Vector2 Flat(Vector3 p)=>new Vector2(p.x,p.z);
 static float FlatBoxDistance(Bounds b,Vector3 p)=>Vector2.Distance(Flat(p),new Vector2(Mathf.Clamp(p.x,b.min.x,b.max.x),Mathf.Clamp(p.z,b.min.z,b.max.z)));
 static void KMoveFern(Vector3 old,Vector3 destination,Vector3 fire,List<string> log){
    var t=UObj.FindObjectsByType<Transform>().Single(a=>!a.parent&&a.name=="fern_02_2k"&&Vector2.Distance(Flat(a.position),Flat(old))<.025f);
    if(Bare(destination.x,destination.z)||Pond(destination.x,destination.z)<1.05f||Trail(destination.x,destination.z)<1.0f)throw new Exception("New fern site is not an open natural bed "+destination);
    var rr=t.GetComponentsInChildren<MeshRenderer>().Where(x=>x.enabled).ToArray();var b=rr[0].bounds;foreach(var r in rr)b.Encapsulate(r.bounds);
    destination.y=Terrain.activeTerrain.SampleHeight(destination);
    Vector3 delta=destination-t.position;var next=b;next.center+=delta;
    if(FlatBoxDistance(next,fire)<1.12f)throw new Exception("Fern still overlaps fire ring "+destination);
    log.Add($"Whole scanned fern {V3i(t.position)} -> {V3i(destination)} visible bounds fire clearance {FlatBoxDistance(b,fire):F3}->{FlatBoxDistance(next,fire):F3}");
    t.position=destination;
 }
 static void KAdjustBorderRoots(Vector3 fire,List<string> log){
    var vis=UObj.FindObjectsByType<Home3DVisibility>().Single();
    int changed=0,entryRoots=0,fireRoots=0;
    for(int n=0;n<vis.cells.Length;n++){
        var cell=vis.cells[n];var f=cell.filter;
        if(!f||!cell.high||!cell.low||!cell.high.isReadable||!cell.low.isReadable)continue;
        // Precisely restrict this pass to the two real regions. Rest of the garden remains untouched.
        if(f.name!="Border -1 -1"&&f.name!="Border -2 1"&&f.name!="Border -2 0")continue;
        var hi=cell.high;var v=hi.vertices;var uv=new List<Vector4>();hi.GetUVs(1,uv);
        if(uv.Count!=v.Length)throw new Exception("Missing per-plant anchors "+f.name);
        var moves=new Dictionary<Vector4,Vector3>();var fireKeys=new HashSet<Vector4>();
        for(int i=0;i<v.Length;i++){
            var a=f.transform.TransformPoint(new Vector3(uv[i].x,uv[i].y,uv[i].z));
            var point=f.transform.TransformPoint(v[i]);
            if(a.x> -8.82f&&a.x< -8.32f&&a.z>6.62f&&a.z<7.13f&&a.y>3.04f&&a.y<3.73f&&uv[i].w>.016f)
                moves[uv[i]]=new Vector3(-.406f,.0064f,.084f);
            if(uv[i].w>.016f&&Flat(point-fire).sqrMagnitude<1.08f*1.08f&&point.y<fire.y+1.2f&&point.y>fire.y-.12f)
                fireKeys.Add(uv[i]);
        }
        entryRoots+=moves.Count;
        foreach(var key in fireKeys){
            var origin=f.transform.TransformPoint(new Vector3(key.x,key.y,key.z));
            var away=Flat(origin-fire).normalized;if(away.sqrMagnitude<.001f)away=Vector2.left;
            Vector3? selected=null;
            foreach(float angle in new[]{0f,30f,-30f,60f,-60f}){
                var dir=Quaternion.Euler(0,angle,0)*new Vector3(away.x,0,away.y);
                for(float d=.32f;d<=1.62f;d+=.16f){
                    var dest=origin+dir*d;
                    if(Bare(dest.x,dest.z)||Pond(dest.x,dest.z)<1.02f||Trail(dest.x,dest.z)<.85f)continue;
                    var delta=dir*d;delta.y=Terrain.activeTerrain.SampleHeight(dest)-Terrain.activeTerrain.SampleHeight(origin);
                    bool clear=true;
                    for(int i=0;i<v.Length;i++)if(uv[i]==key&&Flat(f.transform.TransformPoint(v[i])+delta-fire).sqrMagnitude<1.13f*1.13f){clear=false;break;}
                    if(clear){selected=delta;break;}
                }
                if(selected.HasValue)break;
            }
            if(selected.HasValue){moves[key]=selected.Value;fireRoots++;}
            else log.Add("Unresolved whole border plant at "+V3i(origin));
        }
        if(moves.Count==0)continue;
        Mesh Shift(Mesh source,string suffix){
            var copy=UObj.Instantiate(source);var verts=copy.vertices;var anchors=new List<Vector4>();copy.GetUVs(1,anchors);
            if(anchors.Count!=verts.Length)throw new Exception("LOD lacks same anchor coordinates");
            int count=0;
            for(int i=0;i<verts.Length;i++){
                var a=anchors[i];if(!moves.TryGetValue(a,out var delta))continue;
                var local=f.transform.InverseTransformVector(delta);verts[i]+=local;anchors[i]=new Vector4(a.x+local.x,a.y+local.y,a.z+local.z,a.w);count++;
            }
            if(count==0)throw new Exception("No matching LOD roots "+suffix);
            copy.vertices=verts;copy.SetUVs(1,anchors);copy.RecalculateBounds();var bb=copy.bounds;bb.Expand(.55f);copy.bounds=bb;
            copy.name="K "+f.name+" "+suffix;AssetDatabase.CreateAsset(copy,KDir+CraftFSafe(copy.name)+".asset");
            log.Add("Whole actual plant anchors "+f.name+" "+suffix+" roots="+moves.Count+" vertices="+count);
            return copy;
        }
        cell.high=Shift(cell.high,"near");cell.low=Shift(cell.low,"far");cell.filter.sharedMesh=cell.high;vis.cells[n]=cell;changed++;
    }
    EditorUtility.SetDirty(vis);
    log.Add($"Actual border batches changed={changed} supported entry plant roots={entryRoots} fire ring root groups={fireRoots}");
 }
 public static void ApplyEstateK(){
    var dir=InteriorReviewDirectory();var scene=EditorSceneManager.OpenScene(ScenePath);
    if(AssetDatabase.IsValidFolder(KDir.TrimEnd('/')))throw new Exception("K already applied");
    AssetDatabase.CreateFolder("Assets/FieldStudio","EstateRepairK");
    var log=new List<string>();var cam=Camera.main;
    var door=UObj.FindObjectsByType<Home3DInteractable>().First(a=>a.action==Home3DInteractable.Kind.Door);
    var old=door.pivot.localRotation;door.pivot.localRotation=Quaternion.Euler(0,-97,0);Physics.SyncTransforms();
    var map=new HomeEstateGrid(cam.transform.position);
    var fish=UObj.FindObjectsByType<Home3DInteractable>().Where(a=>a.action==Home3DInteractable.Kind.Fish).OrderBy(a=>a.transform.position.z).ToArray();
    var bad=fish.Where(a=>map.Ray(a,out _,out _)<0).ToArray();
    if(bad.Length!=2||bad.Any(a=>Mathf.Min(Mathf.Abs(a.transform.position.z-1),Mathf.Abs(a.transform.position.z-2.32f))>.04f))throw new Exception("Unexpected fish trigger baseline; inspect first");
    int moved=0;
    foreach(var t in bad){
        var b=t.GetComponent<BoxCollider>();var before=b.transform.position;var size=b.size;Vector3 scale=b.transform.lossyScale;
        var positions=moved==0?new[]{"4.1,0.60","3.2,0.60","4.2,0.74","8.2,0.60"}:new[]{"8.0,0.60","8.6,0.60","7.8,0.74","3.2,0.74"};
        bool found=false;
        foreach(string candidate in positions){if(found)break;foreach(float width in new[]{3.0f,2.35f,1.70f}){
            var v=candidate.Split(',').Select(s=>float.Parse(s,System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            var desired=new Vector3(v[0],1.83f,v[1]);
            if(Pond(desired.x,desired.z)>.92f||Terrain.activeTerrain.SampleHeight(desired)>1.79f)continue;
            b.size=new Vector3(width/Mathf.Abs(scale.x),.05f/Mathf.Abs(scale.y),.28f/Mathf.Abs(scale.z));
            b.transform.position+=desired-b.bounds.center;Physics.SyncTransforms();
            if(fish.Any(x=>x!=t&&x.GetComponent<Collider>().bounds.Intersects(b.bounds)))continue;
            int eye=map.Ray(t,out var where,out var sight);if(eye<0)continue;
            log.Add($"Feeding strip actual exposed water {V3i(before)} -> {V3i(b.bounds.center)} width {b.bounds.size.x:F2} depth {b.bounds.size.z:F2}, real connected eye={V3i(where)} ray {sight:F2}");
            moved++;found=true;break;
        }}
        if(!found){b.transform.position=before;b.size=size;Physics.SyncTransforms();log.Add("Unresolved feeding strip "+V3i(before));}
    }
    var fire=GameObject.Find("FirePit").transform.position;
    KMoveFern(new Vector3(-3.29303f,2.02452f,-3.88142f),new Vector3(-3.95f,0,-5.64f),fire,log);
    KMoveFern(new Vector3(-3.45703f,2.01792f,-4.52487f),new Vector3(-5.23f,0,-5.32f),fire,log);
    KAdjustBorderRoots(fire,log);
    Physics.SyncTransforms();
    var proxy=new GameObject("Editor-safe anchor probe");var part=proxy.AddComponent<Home3DParticipation>();
    try{
        map=new HomeEstateGrid(cam.transform.position);HomeEstateNavigationAudit.Export(map,part,dir,"AfterK");
    }finally{UObj.DestroyImmediate(proxy);door.pivot.localRotation=old;Physics.SyncTransforms();}
    File.WriteAllLines(Path.Combine(dir,"K-Changes.tsv"),log);
    AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("K scene save failed");
    InteriorCollisionAudit(dir,"AfterK-Interior");
    Debug.Log($"ESTATE K targeted fixes complete feeding={moved} changes={log.Count}");
 }
}

