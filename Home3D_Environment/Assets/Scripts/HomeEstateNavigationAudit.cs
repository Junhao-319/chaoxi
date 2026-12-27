using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UObj=UnityEngine.Object;

// Exact player-scale, four-connected 0.4m estate grid with continuous midpoint clearance.
// Final validation drives the SAME movement method as the real controller, not a teleport tour.
public sealed class HomeEstateGrid {
    public const float Step=.4f;
    const int N=381;
    const float Min=-76f;
    readonly byte[] state=new byte[N*N]; // 0 unknown, 1 clear, 2 rejected
    readonly float[] heights=new float[N*N];
    readonly int[] parents=Enumerable.Repeat(-2,N*N).ToArray();
    readonly int[] distance=new int[N*N];
    readonly Queue<int> queue=new();
    public int Start {get;private set;}
    public int Nodes {get;private set;}
    public Vector3 At(int index)=>new Vector3(Min+(index%N)*Step,heights[index],Min+(index/N)*Step);
    public static bool Ground(Vector3 p,out float floor){
        floor=Terrain.activeTerrain.SampleHeight(p);
        if(Physics.Raycast(new Vector3(p.x,4.4f,p.z),Vector3.down,out var hit,5,1<<8))floor=Mathf.Max(floor,hit.point.y);
        p.y=floor+1.63f;
        return floor>=1.78f&&!Physics.CheckCapsule(p-Vector3.up*1.22f,p-Vector3.up*.08f,.215f,1<<9,QueryTriggerInteraction.Ignore);
    }
    int Cell(float x,float z)=>Mathf.Clamp(Mathf.RoundToInt((z-Min)/Step),0,N-1)*N+Mathf.Clamp(Mathf.RoundToInt((x-Min)/Step),0,N-1);
    bool Probe(int i){
        if(state[i]!=0)return state[i]==1;
        bool ok=Ground(At(i),out heights[i]);state[i]=(byte)(ok?1:2);return ok;
    }
    bool Edge(int a,int b){
        if(!Probe(b)||Mathf.Abs(heights[a]-heights[b])>.48f)return false;
        var p=(At(a)+At(b))*.5f;
        return Ground(p,out float h)&&Mathf.Abs(h-heights[a])<=.32f&&Mathf.Abs(h-heights[b])<=.32f;
    }
    public bool Seen(int i)=>i>=0&&i<parents.Length&&parents[i]!=-2;
    public HomeEstateGrid(Vector3 spawn){
        int guess=Cell(spawn.x,spawn.z);float best=float.MaxValue;int chosen=-1;
        for(int dz=-3;dz<=3;dz++)for(int dx=-3;dx<=3;dx++){
            int i=guess+dx+dz*N;if(i<0||i>=parents.Length||Mathf.Abs(i%N-guess%N)>3||!Probe(i))continue;
            var a=At(i);float d=(new Vector2(a.x-spawn.x,a.z-spawn.z)).sqrMagnitude;
            if(d<best){best=d;chosen=i;}
        }
        if(chosen<0)throw new InvalidOperationException("Estate spawn has no real clear capsule");
        Start=chosen;parents[chosen]=-1;queue.Enqueue(chosen);Nodes=1;
        while(queue.Count!=0){
            int a=queue.Dequeue();
            foreach(int n in new[]{1,-1,N,-N}){
                int b=a+n;if(b<0||b>=parents.Length||parents[b]!=-2||Mathf.Abs(b%N-a%N)>1||!Edge(a,b))continue;
                parents[b]=a;distance[b]=distance[a]+1;queue.Enqueue(b);Nodes++;
            }
        }
    }
    public int Nearest(Vector3 p,float max,out float gap){
        int guess=Cell(p.x,p.z),range=Mathf.CeilToInt(max/Step)+1,found=-1;gap=float.MaxValue;
        for(int dz=-range;dz<=range;dz++)for(int dx=-range;dx<=range;dx++){
            int i=guess+dx+dz*N;if(!Seen(i)||Mathf.Abs(i%N-guess%N)>range)continue;
            var at=At(i);float d=Vector2.Distance(new Vector2(at.x,at.z),new Vector2(p.x,p.z));
            if(d<=max&&d<gap){gap=d;found=i;}
        }
        return found;
    }
    public float FromStart(int i)=>Seen(i)?distance[i]*Step:-1;
    public int Ray(Home3DInteractable target,out Vector3 eye,out float vision){
        eye=default;vision=-1;
        if(!target.TryGetComponent<Collider>(out var box)||!box.enabled)return -1;
        var b=box.bounds;var aim=b.center;int guess=Cell(aim.x,aim.z),range=13;
        var candidates=new List<(int index,float meter)>();
        for(int dz=-range;dz<=range;dz++)for(int dx=-range;dx<=range;dx++){
            int i=guess+dx+dz*N;if(!Seen(i)||Mathf.Abs(i%N-guess%N)>range)continue;
            var at=At(i)+Vector3.up*1.63f;float d=(aim-at).magnitude;if(d<=4.4f)candidates.Add((i,d));
        }
        foreach(var k in candidates.OrderBy(x=>distance[x.index]).ThenBy(x=>x.meter)){
            var p=At(k.index)+Vector3.up*1.63f;
            foreach(float x in new[]{0f,-.66f,.66f})foreach(float z in new[]{0f,-.66f,.66f})foreach(float y in new[]{0f,.6f,-.6f}){
                var a=aim+Vector3.Scale(b.extents,new Vector3(x,y,z));float d=Vector3.Distance(p,a);
                if(d>.025f&&d<=4.4f&&Physics.Raycast(p,(a-p)/d,out var h,4.4f,(1<<8)|(1<<9)|(1<<10),QueryTriggerInteraction.Collide)&&h.collider.gameObject==target.gameObject){eye=p;vision=h.distance;return k.index;}
            }
        }
        return -1;
    }
    public List<int> PathBetween(int from,int to){
        if(!Seen(from)||!Seen(to))return new List<int>();
        var a=new List<int>();var lookup=new Dictionary<int,int>();
        for(int i=from;i>=0;i=parents[i]){lookup[i]=a.Count;a.Add(i);}
        var b=new List<int>();int common=to;
        while(!lookup.ContainsKey(common)){b.Add(common);common=parents[common];if(common<0)return new List<int>();}
        a.RemoveRange(lookup[common]+1,a.Count-lookup[common]-1);b.Reverse();a.AddRange(b);return a;
    }
}
public sealed class HomeEstateNavigationAudit:MonoBehaviour {
    static string PathOf(Transform t)=>t.parent?PathOf(t.parent)+"/"+t.name:t.name;
    static string P(Vector3 v)=>FormattableString.Invariant($"{v.x:F4},{v.y:F4},{v.z:F4}");
    static bool Seat(Home3DInteractable.Kind k)=>k is Home3DInteractable.Kind.Seat or Home3DInteractable.Kind.Sofa or Home3DInteractable.Kind.Bed or Home3DInteractable.Kind.Pavilion or Home3DInteractable.Kind.Swing or Home3DInteractable.Kind.Chair or Home3DInteractable.Kind.Scope;
    public static (int reachable,int total,int slotConnected,int slots) Export(HomeEstateGrid map,Home3DParticipation part,string dir,string label){
        var list=UObj.FindObjectsByType<Home3DInteractable>().OrderBy(a=>PathOf(a.transform)).ThenBy(a=>a.transform.position.x).ThenBy(a=>a.transform.position.z).ToArray();
        int reach=0,slots=0,slotConnected=0;
        using(var w=new StreamWriter(System.IO.Path.Combine(dir,label+"-Targets.tsv"))){
            w.WriteLine("object\taction\tcenter\tconnectedRay\teye\tviewM\tgridRouteM");
            foreach(var a in list){
                int i=map.Ray(a,out var eye,out float sight);
                if(i>=0)reach++;
                var c=a.GetComponent<Collider>();
                w.WriteLine(FormattableString.Invariant($"{PathOf(a.transform)}\t{a.action}\t{P(c?c.bounds.center:a.transform.position)}\t{i>=0}\t{P(eye)}\t{sight:F3}\t{map.FromStart(i):F3}"));
            }
        }
        using(var w=new StreamWriter(System.IO.Path.Combine(dir,label+"-Anchors.tsv"))){
            w.WriteLine("object\taction\tcenter\tslot\tdescribed\tapproachConnected\tapproach\tgapM\tgridRouteM\totherSeatEyeContacts");
            foreach(var a in list.Where(a=>Seat(a.action))){
                for(int s=0;s<part.Capacity(a);s++){
                    slots++;bool found=part.Describe(a,s,out var anchor);
                    int idx=-1;float gap=-1;int contacts=-1;
                    if(found){
                        idx=map.Nearest(anchor.approach.position,.56f,out gap);
                        if(idx>=0&&HomeEstateGrid.Ground(anchor.approach.position,out _))slotConnected++;
                        else {idx=-1;if(gap==float.MaxValue)gap=-1;}
                        contacts=Physics.OverlapSphere(anchor.pose.position+Vector3.up*.66f,.14f,1<<9,QueryTriggerInteraction.Ignore).Count(c=>c.gameObject!=a.gameObject&&c.transform.parent!=a.transform.parent);
                    }
                    w.WriteLine(FormattableString.Invariant($"{PathOf(a.transform)}\t{a.action}\t{P(a.transform.position)}\t{s}\t{found}\t{idx>=0}\t{P(anchor.approach.position)}\t{gap:F3}\t{map.FromStart(idx):F3}\t{contacts}"));
                }
            }
        }
        Debug.Log($"ESTATE_NAV {label} nodes={map.Nodes} reachable={reach}/{list.Length} actorSeatSlots={slotConnected}/{slots}");
        return(reach,list.Length,slotConnected,slots);
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin(){
        if(Environment.GetCommandLineArgs().Contains("--estate-audit")&&Camera.main)Camera.main.gameObject.AddComponent<HomeEstateNavigationAudit>();
    }
    IEnumerator Start(){
        Application.runInBackground=true;yield return null;
        var args=Environment.GetCommandLineArgs();
        string dir=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath),"..","..","Recordings",args.Last(x=>x.StartsWith("take-")));
        Directory.CreateDirectory(dir);
        var player=GetComponent<Home3DFirstPersonController>();var part=GetComponent<Home3DParticipation>();
        if(!part)part=gameObject.AddComponent<Home3DParticipation>();
        var door=UObj.FindObjectsByType<Home3DInteractable>().First(a=>a.action==Home3DInteractable.Kind.Door);
        door.open=true;door.pivot.localRotation=Quaternion.Euler(0,-97,0);Physics.SyncTransforms();
        var env=GetComponent<Home3DEnvironmentController>();env.ReviewReference(1,0,12.5f);
        player.enabled=false;
        var greenhouse=GetComponent<Home3DInteractionManager>().seedhouse;if(greenhouse&&greenhouse.Ready&&!greenhouse.Grow.D.door){var before=new HomeEstateGrid(transform.position);if(before.Ray(greenhouse.Door,out var doorEye,out _) <0)throw new InvalidOperationException("Glasshouse entrance handle has no route before opening");var handle=greenhouse.Door.GetComponent<Collider>();bool first=false;foreach(float y in new[]{0f,.6f,-.6f})foreach(float x in new[]{0f,.6f,-.6f}){var aim=handle.bounds.center+Vector3.Scale(handle.bounds.extents,new Vector3(x,y,0));if(Physics.Raycast(doorEye,(aim-doorEye).normalized,out var direct,4.4f,1792,QueryTriggerInteraction.Collide)&&direct.collider==handle)first=true;}if(!first)throw new InvalidOperationException("Glasshouse handle obscured");greenhouse.Grow.Use(greenhouse.Door,true,false,false,.01f);for(int j=0;j<55;j++)greenhouse.Mechanical(.04f,transform.position);if(greenhouse.DoorAngle<90)throw new InvalidOperationException("Glasshouse door failed to open");}
        var map=new HomeEstateGrid(transform.position);var results=Export(map,part,dir,"Runtime");
        Vector3 start=map.At(map.Start);transform.position=start+Vector3.up*1.63f;player.SyncView();
        var landmarks=new List<(string name,Vector3 p)>{
            ("porch",new(-5,0,4)),("entry",new(-5,0,7.35f)),("living",new(-9.806f,0,12.48f)),
            ("bedroom",new(-12.37f,0,21.44f)),("study",new(-.63f,0,23.30f)),("kitchen-work",new(6.48f,0,20.85f)),
            ("laundry",new(6.83f,0,14.64f)),("bath",new(-17.53f,0,11.67f)),("balcony",new(6.48f,0,9.62f)),
            ("bridge-west",new(-.55f,0,2f)),("pond-pavilion",new(6,0,2f)),("bridge-east",new(12.1f,0,2f)),
            ("east-orchard",new(39,0,2)),("glasshouse-aisle",new(27.4f,0,14.65f)),("loft-room",new(42.44f,0,14.36f)),("seasonal-picnic-lawn",new(38.30f,0,25.94f)),("pottery-workbench",new(32.53f,0,14.94f)),("spring-crossing",new(17.24f,0,-5.00f)),("hammock-shelf",new(-12.80f,0,-16.55f)),("north",new(10,0,41)),("west",new(-39,0,2)),("south",new(0,0,-38))
        };
        // Test both newly exposed pond strips using their actual computed connected eye positions.
        var fishSites=new Dictionary<string,Home3DInteractable>();
        foreach(var fish in UObj.FindObjectsByType<Home3DInteractable>().Where(a=>a.action==Home3DInteractable.Kind.Fish&&Mathf.Abs(a.transform.position.z-.60f)<.08f).OrderBy(a=>a.transform.position.x)){
            var name="feed-bank-"+(fishSites.Count+1);fishSites[name]=fish;
            int node=map.Ray(fish,out _,out _);if(node<0)throw new InvalidOperationException("Connected fish eye missing");
            landmarks.Insert(landmarks.FindIndex(p=>p.name=="bridge-west"), (name,map.At(node)));
        }
        int fed=0;
        var cam=GetComponent<Camera>();var end=new WaitForEndOfFrame();int from=map.Start,pass=0,step=0;float walked=0;
        var tex=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);var rt=RenderTexture.GetTemporary(Screen.width,Screen.height,24);
        using(var routes=new StreamWriter(System.IO.Path.Combine(dir,"Continuous.tsv")))using(var info=new StreamWriter(System.IO.Path.Combine(dir,"Landmarks.tsv"))){
            routes.WriteLine("landmark\tstep\tactualEye\tproxyPlannedPathPoint");
            info.WriteLine("landmark\tcompleted\tpathNodes\tmeters\tactualEye\ttargetGapM");
            foreach(var v in landmarks){
                int next=map.Nearest(v.p,.85f,out float gap);var path=map.PathBetween(from,next);bool ok=path.Count>0;float before=walked;
                foreach(int i in path.Skip(1)){
                    var target=map.At(i);
                    for(int j=0;j<36;j++){
                        var p=transform.position;var delta=Vector3.ProjectOnPlane(target-p,Vector3.up);if(delta.magnitude<.028f)break;
                        if(j==35){ok=false;break;}
                        var move=Vector3.ClampMagnitude(delta,.105f);if(!player.EstateMoveWorld(move,.04f)){ok=false;break;}
                        var now=transform.position;walked+=Vector2.Distance(new Vector2(p.x,p.z),new Vector2(now.x,now.z));step++;
                        routes.WriteLine($"{v.name}\t{step}\t{P(now)}\t{P(target)}");
                        if((now-p).sqrMagnitude<1e-8f){ok=false;break;}
                    }
                    if(!ok)break;
                    from=i;
                }
                if(ok){from=next;pass++;}
                info.WriteLine(FormattableString.Invariant($"{v.name}\t{ok}\t{path.Count}\t{walked-before:F2}\t{P(transform.position)}\t{gap:F3}"));
                Debug.Log($"ESTATE_CONTINUOUS {v.name} {ok} nodes={path.Count} actual={P(transform.position)}");
                if(ok){
                    var aim=v.name.Contains("bridge")?new Vector3(6,3.4f,2):v.name=="north"||v.name=="south"||v.name=="west"||v.name=="east-orchard"?new Vector3(-5,4,6):transform.position+Vector3.forward*3;
                    if(Vector2.Distance(new Vector2(aim.x,aim.z),new Vector2(transform.position.x,transform.position.z))<.2f)aim=transform.position+Vector3.right*3;
                    if(fishSites.TryGetValue(v.name,out var fish)){
                        var bounds=fish.GetComponent<Collider>().bounds;bool hitOwn=false;
                        foreach(float x in new[]{0f,-.66f,.66f})foreach(float z in new[]{0f,-.66f,.66f})foreach(float y in new[]{0f,.6f,-.6f}){
                            if(hitOwn)continue;
                            var point=bounds.center+Vector3.Scale(bounds.extents,new Vector3(x,y,z));var ray=point-transform.position;
                            if(!Physics.Raycast(transform.position,ray.normalized,out var h,4.4f,(1<<8)|(1<<9)|(1<<10),QueryTriggerInteraction.Collide)||h.collider.gameObject!=fish.gameObject)continue;
                            aim=point;GetComponent<Home3DInteractionManager>().Feed(h.point);
                            var value=Shader.GetGlobalVector("_Feed");hitOwn=Mathf.Abs(value.x-h.point.x)<.005f&&Mathf.Abs(value.y-h.point.z)<.005f&&value.w>.99f;
                            if(hitOwn){fed++;Debug.Log($"ESTATE_FEED_ACTUAL {v.name} TRUE point={P(h.point)} distance={h.distance:F3} waterEvent={value}");}
                        }
                        if(!hitOwn)Debug.LogWarning("ESTATE_FEED_ACTUAL "+v.name+" FALSE");
                    }
                    transform.LookAt(aim);cam.targetTexture=rt;cam.Render();yield return end;RenderTexture.active=rt;
                    tex.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0,false);RenderTexture.active=null;File.WriteAllBytes(System.IO.Path.Combine(dir,v.name+".jpg"),tex.EncodeToJPG(94));cam.targetTexture=null;
                }
            }
        }
        RenderTexture.ReleaseTemporary(rt);Destroy(tex);
        // Exercise actual reservation semantics with anonymous test transforms only; no character rig edited.
        var t1=new GameObject("Audit actor A");var t2=new GameObject("Audit actor B");bool reservation=true;int tested=0;
        foreach(var a in UObj.FindObjectsByType<Home3DInteractable>().Where(a=>Seat(a.action))){
            for(int i=0;i<part.Capacity(a);i++){
                reservation&=part.Reserve(a,i,t1.transform)&&!part.Reserve(a,i,t2.transform);
                part.Release(a,i,t1.transform);reservation&=part.Reserve(a,i,t2.transform);part.Release(a,i,t2.transform);tested++;
            }
        }
        Destroy(t1);Destroy(t2);
        Debug.Log($"ESTATE_CONTINUOUS_RESULT {pass}/{landmarks.Count} steps={step} meters={walked:F2} targets={results.reachable}/{results.total} actorSeatSlots={results.slotConnected}/{results.slots} reservation={reservation} tested={tested} feed={fed}/{fishSites.Count} noCharacterRigEdited=True");
        Application.Quit(pass==landmarks.Count&&reservation&&fed==fishSites.Count&&fishSites.Count==2&&results.reachable==results.total&&results.slotConnected==results.slots?0:1);
    }
}

