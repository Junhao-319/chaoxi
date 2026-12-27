using System;
using System.IO;
using System.Linq;
using System.Collections;
using UnityEngine;

// Four seasonal passes through the same reachable environment loop. The
// climate selector drives the regular smooth reservoir evolution, and every
// step uses the actual first-person collision/movement implementation.
public sealed class HomeSeasonLoop36:MonoBehaviour{
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
 static void Boot(){
  var a=Environment.GetCommandLineArgs();
  if((a.Contains("--season-cycle-film")||a.Contains("--endurance33"))&&Camera.main)Camera.main.gameObject.AddComponent<HomeSeasonLoop36>();
 }
 IEnumerator Start(){
  var args=Environment.GetCommandLineArgs();bool film=args.Contains("--season-cycle-film"),longRun=args.Contains("--endurance33");
  if(film&&longRun)throw new InvalidOperationException("Choose one review mode");Application.runInBackground=true;
  yield return null;yield return null;
  var pc=GetComponent<Home3DFirstPersonController>();var m=GetComponent<Home3DInteractionManager>();var env=GetComponent<Home3DEnvironmentController>();var cam=GetComponent<Camera>();
  pc.enabled=false;m.enabled=false;var dir=HomeDomesticUse.AuditDirectory();
  var door=FindObjectsByType<Home3DInteractable>().First(a=>a.action==Home3DInteractable.Kind.Door);door.open=true;door.pivot.localRotation=Quaternion.Euler(0,-97,0);Physics.SyncTransforms();
  var grid=new HomeEstateGrid(transform.position);var nodes=new[]{new Vector3(-.45f,0,-11f),new Vector3(-1.9f,0,2f),new Vector3(-7.6f,0,10),new Vector3(-1.9f,0,2f),new Vector3(2.4f,0,-2.8f),new Vector3(-.45f,0,-11f)};
  int[] nav=nodes.Select(p=>grid.Nearest(p,1.50f,out _)).ToArray();
  if(nav.Any(i=>i<0)){Debug.LogError("SEASON36_ROUTE invalid surveyed nodes");Application.Quit(1);yield break;}
  Vector3 first=grid.At(nav[0])+U*1.63f;transform.position=first;transform.LookAt(new Vector3(-5,5.4f,6));cam.fieldOfView=65;
  env.ReviewReference(0,0,9.1f);env.rate=film?6f:1f;QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
  if(film)Time.captureFramerate=12;
  using var take=film?new HomePlayTake(cam,"season-same-route-sequence"):null;
  using var csv=new StreamWriter(Path.Combine(dir,film?"four-season-surface.csv":"endurance-frame.csv"));
  csv.WriteLine(film?"pass,frames,simWet,shadowWet,snow,temperature,movedMetres":"frame,section,frameMs,poseX,poseY,poseZ,wet,snow,managedBytes,allocatedBytes");
  float metres=0;bool ok=true;int lap=0,totalFrames=0,interactions=0;float start=Time.realtimeSinceStartup;long managed=0,allocated=0;
  var timings=new System.Collections.Generic.List<float>(longRun?100000:4000);var records=new System.Collections.Generic.List<Sample33>(longRun?100000:0);
  int[] forecast={1,0,4,7};float[] hour={9.1f,17.2f,13.4f,13.0f};int currentLap=0;
  bool Frame(){
   if(film){take.Frame();}
   else{
    float ms=Time.unscaledDeltaTime*1000;timings.Add(ms);totalFrames++;
    if(totalFrames%180==0){managed=GC.GetTotalMemory(false);allocated=UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();}
    var p=transform.position;records.Add(new Sample33{frame=totalFrames,section=currentLap,ms=ms,x=p.x,y=p.y,z=p.z,wet=env.Moisture,snow=env.SnowDepth,managed=managed,allocated=allocated});
   }return true;
  }
  System.Collections.IEnumerator Walk(int to){
   int from=grid.Nearest(transform.position,.80f,out _);if(from<0){ok=false;yield break;}var path=grid.PathBetween(from,to);if(from!=to&&path.Count==0){ok=false;yield break;}
   int i=0,stuck=0;while(i<path.Count){float dt=Time.deltaTime;float budget=film?.182f:Mathf.Min(.18f,1.82f*dt);
    while(i<path.Count&&budget>.0001f){var q=grid.At(path[i]);var d=q-transform.position;d.y=0;float mag=d.magnitude;if(mag<.04f){i++;stuck=0;continue;}
     float step=Mathf.Min(.065f,mag,budget);var before=transform.position;bool moved=pc.EstateMoveWorld(d/mag*step,Mathf.Max(.005f,film?.033f:dt*step/Mathf.Max(.001f,budget)));float distance=new Vector2(transform.position.x-before.x,transform.position.z-before.z).magnitude;
     if(!moved||distance<.00001f){stuck++;if(stuck>10){ok=false;Debug.LogWarning("SEASON36_BLOCK "+before+" target="+q);yield break;}break;}
     metres+=distance;budget-=step;stuck=0;
    }
    if(i<path.Count){var look=grid.At(path[Mathf.Min(i+2,path.Count-1)])-transform.position;look.y=-.12f;if(look.sqrMagnitude>.06f)transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(look),.28f);}
    yield return null;Frame();if(longRun&&Time.realtimeSinceStartup-start>=660)yield break;
   }
  }
  // One normal lamp click through the established HomeLivingRoom entry; the
  // same door route, and existing window/lamp actions remain available.
  Home3DInteractable light=FindObjectsByType<Home3DInteractable>().Where(a=>a.action==Home3DInteractable.Kind.Fixture).OrderBy(a=>Vector3.Distance(a.transform.position,new Vector3(-8.8f,3.75f,13.47f))).FirstOrDefault();
  while(ok&&(film?lap<4:Time.realtimeSinceStartup-start<660)){
   currentLap=lap%4;env.AuditSeasonClock36(currentLap,hour[currentLap]);env.Forecast(forecast[currentLap]);
   if(film){for(int i=0;i<90;i++){transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(new Vector3(-6,9,6)-transform.position),.065f);yield return null;Frame();}}
   for(int i=1;i<nav.Length&&ok;i++){
    yield return Walk(nav[i]);if(longRun&&Time.realtimeSinceStartup-start>=660)break;
    if(longRun&&i==2&&light&&grid.Ray(light,out var eye,out _)>=0){
     var b=light.GetComponent<Collider>().bounds;
     if(Vector3.Distance(eye,light.transform.position)<4.4f){
      int target=grid.Nearest(eye,.88f,out _);
      if(target>=0){yield return Walk(target);if(!ok)break;Vector3 q=b.center;Vector3 pos=transform.position;
       bool reachable=false;foreach(float sx in new[]{0f,-.58f,.58f})foreach(float sy in new[]{0f,-.58f,.58f})foreach(float sz in new[]{0f,-.58f,.58f}) {var test=q+Vector3.Scale(b.extents,new Vector3(sx,sy,sz));if(Physics.Raycast(pos,(test-pos).normalized,out var hit,4.4f,(1<<8)|(1<<9)|(1<<10),QueryTriggerInteraction.Collide)&&hit.collider.gameObject==light.gameObject){reachable=true;transform.LookAt(test);}}if(reachable){m.living.Toggle(light);interactions++;for(int j=0;j<40;j++){yield return null;Frame();}}
      }
     }
    }
   }
   csv.Flush();lap++;
   if(film){csv.WriteLine(FormattableString.Invariant($"{lap},{take.Count},{env.Moisture:F5},{env.ShelteredMoisture:F5},{env.SnowDepth:F5},{env.Warmth:F2},{metres:F3}"));Debug.Log($"SEASON36_PASS season={currentLap} frame={take.Count} metres={metres:F2} wet={env.Moisture:F3} snow={env.SnowDepth:F4}");}
  }
  if(film){Debug.Log($"SEASON36_CONTINUOUS pass={ok&&lap==4} laps={lap} frames={take.Count} metres={metres:F3} fps=12 noCuts=True fixedIdenticalWaypointLoop=True");}
  else{float elapsed=Time.realtimeSinceStartup-start;foreach(var r in records)csv.WriteLine(FormattableString.Invariant($"{r.frame},{r.section},{r.ms:F4},{r.x:F4},{r.y:F4},{r.z:F4},{r.wet:F4},{r.snow:F4},{r.managed},{r.allocated}"));timings.Sort();int n=timings.Count;float mean=n>0?1000/timings.Average():0,low=n>0?1000/timings.Skip(n*99/100).Average():0;Debug.Log($"ENDURANCE33_RESULT pass={ok&&elapsed>=660&&interactions>=2} seconds={elapsed:F2} laps={lap} metres={metres:F3} frames={n} mean={mean:F2} low1={low:F2} p99ms={(n>0?timings[n*99/100]:0):F4} interactions={interactions} memoryManaged={managed} memoryAllocated={allocated}");}
  csv.Flush();Application.Quit(ok&&(film?lap==4:Time.realtimeSinceStartup-start>=660&&interactions>=2)?0:1);
 }
 struct Sample33{public int frame,section;public float ms,x,y,z,wet,snow;public long managed,allocated;}
 static Vector3 U=>Vector3.up;
}
