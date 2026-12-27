using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UObj=UnityEngine.Object;

public static partial class Home3DShowcaseBuilder {
    static string InteriorReviewDirectory(){
        var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-interiorReview");
        if(i<0||i+1>=args.Length)throw new ArgumentException("Missing -interiorReview");
        var path=Path.GetFullPath(args[i+1]);if(!Directory.Exists(path))throw new IOException(path);
        return path;
    }
    static string V3i(Vector3 v)=>FormattableString.Invariant($"{v.x:F5},{v.y:F5},{v.z:F5}");
    static string InteriorOwner(Component c){return c.transform.root.name;}
    static bool InteriorArea(Component c){
        string x=InteriorOwner(c);
        return x.StartsWith("Cottage • ")||x.StartsWith("Studio • ")||x=="Overhead fixtures"||x=="Estate • fitted joinery"||x=="Cedar cottage"||x=="Workshop joinery"||x=="Estate • natural surfaces"||x=="Interior decor H"||x=="Life interior I";
    }
    static string InteriorPath(Transform t){
        return t.parent?InteriorPath(t.parent)+"/"+t.name:t.name;
    }
    public static void SurveyInteriorReview(){
        var dir=InteriorReviewDirectory();
        EditorSceneManager.OpenScene(ScenePath);
        string meshFile=Path.Combine(dir,"Before-Mesh.tsv"),partsFile=Path.Combine(dir,"Before-Parts.tsv");
        if(File.Exists(meshFile)||File.Exists(partsFile))throw new IOException("Survey outputs already exist");
        var primitives=new Dictionary<PrimitiveType,Mesh>();
        foreach(var type in new[]{PrimitiveType.Cube,PrimitiveType.Cylinder,PrimitiveType.Sphere}){
            var go=GameObject.CreatePrimitive(type);primitives[type]=go.GetComponent<MeshFilter>().sharedMesh;UObj.DestroyImmediate(go);
        }
        using(var meshes=new StreamWriter(meshFile))using(var parts=new StreamWriter(partsFile)){
            meshes.WriteLine("path\tmesh\tmaterial\tvertices\ttriangles\tenabled\tcenter\tsize\tasset\trotation");
            parts.WriteLine("path\tmesh\tmaterial\tprimitive\ttriangleStart\tlength\tcenter\tsize");
            foreach(var f in UObj.FindObjectsByType<MeshFilter>().Where(InteriorArea).OrderBy(c=>InteriorPath(c.transform))){
                if(!f.sharedMesh||!f.TryGetComponent<MeshRenderer>(out var r)||!r.sharedMaterial)continue;
                var m=f.sharedMesh;var p=InteriorPath(f.transform);var mat=r.sharedMaterial.name;
                meshes.WriteLine($"{p}\t{m.name}\t{mat}\t{m.vertexCount}\t{m.GetIndexCount(0)/3}\t{r.enabled}\t{V3i(r.bounds.center)}\t{V3i(r.bounds.size)}\t{AssetDatabase.GetAssetPath(m)}\t{V3i(f.transform.eulerAngles)}");
                if(!r.enabled||!m.isReadable||f.transform.root.name=="Cedar cottage"||f.transform.root.name=="Estate • natural surfaces")continue;
                if(m.vertexCount>200000||m.subMeshCount!=1)continue;
                foreach(var type in primitives)foreach(var run in PrimitiveRuns(f,type.Value)){
                    parts.WriteLine($"{p}\t{m.name}\t{mat}\t{type.Key}\t{run.start}\t{run.length}\t{V3i(run.bounds.center)}\t{V3i(run.bounds.size)}");
                }
            }
        }
        using(var lights=new StreamWriter(Path.Combine(dir,"Before-Lights.tsv"))){
            lights.WriteLine("path\ttype\tposition\tintensity\trange\tcolor\tshadows");
            foreach(var l in UObj.FindObjectsByType<Light>().Where(InteriorArea))
                lights.WriteLine($"{InteriorPath(l.transform)}\t{l.type}\t{V3i(l.transform.position)}\t{l.intensity}\t{l.range}\t{l.color}\t{l.shadows}");
        }
        InteriorCollisionAudit(dir,"Before");
    }
    static void InteriorCollisionAudit(string dir,string label){
        Physics.SyncTransforms();
        var all=UObj.FindObjectsByType<Collider>().Where(c=>c.enabled&&!c.isTrigger).ToArray();
        var solid=all.Where(c=>c.gameObject.layer==9).ToArray();
        var report=new List<string>{"depth\tpathA\tcenterA\tsizeA\tpathB\tcenterB\tsizeB"};
        for(int i=0;i<solid.Length;i++)for(int j=i+1;j<solid.Length;j++){
            var a=solid[i];var b=solid[j];
            if(!a.bounds.Intersects(b.bounds))continue;
            if(!Physics.ComputePenetration(a,a.transform.position,a.transform.rotation,b,b.transform.position,b.transform.rotation,out _,out float d)||d<.026f)continue;
            report.Add(FormattableString.Invariant($"{d:F5}\t{InteriorPath(a.transform)}\t{V3i(a.bounds.center)}\t{V3i(a.bounds.size)}\t{InteriorPath(b.transform)}\t{V3i(b.bounds.center)}\t{V3i(b.bounds.size)}"));
        }
        File.WriteAllLines(Path.Combine(dir,label+"-Collision.tsv"),report);
        var door=UObj.FindObjectsByType<Home3DInteractable>().First(a=>a.action==Home3DInteractable.Kind.Door);
        var turn=door.pivot.localRotation;
        var sweep=new List<string>{"angle\tpath\tdepth"};
        var moving=door.pivot.GetComponentsInChildren<Collider>().Where(c=>c.gameObject.layer==9&&c.enabled&&!c.isTrigger).ToArray();
        if(moving.Length==0&&door.TryGetComponent<Collider>(out var cDoor)&&cDoor.gameObject.layer==9&&!cDoor.isTrigger)moving=new[]{cDoor};
        for(int k=0;k<=20;k++){
            door.pivot.localRotation=Quaternion.Euler(0,-97f*k/20,0);Physics.SyncTransforms();
            foreach(var a in moving)foreach(var b in solid){
                if(a==b||moving.Contains(b)||!a.bounds.Intersects(b.bounds))continue;
                if(Physics.ComputePenetration(a,a.transform.position,a.transform.rotation,b,b.transform.position,b.transform.rotation,out _,out float d)&&d>.014f)
                    sweep.Add(FormattableString.Invariant($"{97f*k/20:F2}\t{InteriorPath(b.transform)}\t{d:F4}"));
            }
        }
        door.pivot.localRotation=Quaternion.Euler(0,-97,0);Physics.SyncTransforms();
        // Capsule and floor lookups match the actual player controller. Open door used only
        // in this unsaved audit, then it is restored. Four-connected 0.20 m grid.
        const int w=197,h=143;
        Vector3 Point(int i)=>new Vector3(-24.6f+.2f*(i%w),4.4f,4.4f+.2f*(i/w));
        bool Clear(Vector3 p,out float floor){
            floor=Terrain.activeTerrain.SampleHeight(p);
            if(Physics.Raycast(p,Vector3.down,out var hit,5,1<<8))floor=Mathf.Max(floor,hit.point.y);
            p.y=floor+1.63f;
            return floor>=1.78f&&!Physics.CheckCapsule(p-Vector3.up*1.22f,p-Vector3.up*.08f,.215f,1<<9,QueryTriggerInteraction.Ignore);
        }
        var visited=new bool[w*h];var floorH=new float[w*h];var queue=new Queue<int>();
        for(int x=94;x<=102;x++)if(Clear(Point(x),out float f)){queue.Enqueue(x);visited[x]=true;floorH[x]=f;}
        int nodes=queue.Count;
        while(queue.Count>0){
            int i=queue.Dequeue();
            foreach(int d in new[]{1,-1,w,-w}){
                int j=i+d;
                if(j<0||j>=visited.Length||visited[j]||Math.Abs(j%w-i%w)>1)continue;
                if(!Clear(Point(j),out float f)||Mathf.Abs(f-floorH[i])>.32f)continue;
                visited[j]=true;floorH[j]=f;queue.Enqueue(j);nodes++;
            }
        }
        var areas=new(string name,float x,float z)[]{("entry",0,.5f),("living",-1.78f,2.4f),("bedroom",-2.73f,5.72f),("study",1.62f,6.41f),("kitchen label (island edge)",4.84f,5.5f),("kitchen work aisle",4.25f,5.5f),("bath",-4.64f,2.1f),("terrace",4.25f,1.34f),("laundry",4.38f,3.2f),("west opening",-4.74f,4.2f),("bedroom opening",-2.39f,4.2f),("study opening",1.28f,4.2f),("galley opening",3.15f,5.04f),("terrace opening",3.15f,1.05f),("utility opening",4.36f,2.1f),("back opening",4.36f,4.2f),("front door",0,0)};
        var paths=new List<string>{"area\tnearestVisitM\treachableAt0.38m"};
        foreach(var a in areas){
            var target=new Vector2(-5+a.x*2.7f,6+a.z*2.7f);float best=float.MaxValue;
            for(int i=0;i<visited.Length;i++)if(visited[i]){var p=Point(i);best=Mathf.Min(best,Vector2.Distance(target,new Vector2(p.x,p.z)));}
            paths.Add(FormattableString.Invariant($"{a.name}\t{best:F4}\t{best<=.38f}"));
        }
        var interact=new List<string>{"path\taction\tconnectedRay\tcenter"};
        int reached=0,targets=0;
        foreach(var a in UObj.FindObjectsByType<Home3DInteractable>()){
            if(!a.TryGetComponent<Collider>(out var c)||!c.enabled||!InteriorArea(a))continue;
            var aim=c.bounds.center;if(aim.x< -23||aim.x>12.5f||aim.z<5.7f||aim.z>30)continue;
            bool found=false;targets++;
            for(int i=0;i<visited.Length&&!found;i++)if(visited[i]){
                var p=Point(i);p.y=floorH[i]+1.63f;
                if((p-aim).sqrMagnitude>4.4f*4.4f)continue;
                foreach(float x in new[]{0f,-.65f,.65f})foreach(float z in new[]{0f,-.65f,.65f}){
                    var at=aim+new Vector3(x*c.bounds.extents.x,0,z*c.bounds.extents.z);
                    if(Physics.Raycast(p,at-p,out var hit,4.4f,7<<8,QueryTriggerInteraction.Collide)&&hit.collider==c)found=true;
                }
            }
            if(found)reached++;
            interact.Add($"{InteriorPath(a.transform)}\t{a.action}\t{found}\t{V3i(aim)}");
        }
        door.pivot.localRotation=turn;Physics.SyncTransforms();
        File.WriteAllLines(Path.Combine(dir,label+"-Door.tsv"),sweep);
        File.WriteAllLines(Path.Combine(dir,label+"-Paths.tsv"),paths);
        File.WriteAllLines(Path.Combine(dir,label+"-Reach.tsv"),interact);
        Debug.Log($"INTERIOR_AUDIT {label}: solids={solid.Length} overlaps={report.Count-1} movingDoor={moving.Length} doorSamples=21 contacts={sweep.Count-1} walkNodes={nodes} zones={paths.Count-1} connectedTargets={reached}/{targets}");
    }
}


