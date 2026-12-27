using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UObj=UnityEngine.Object;

// Real environment companion object, using the exact same follower controller as the actual menu action.
public sealed class HomeEstateFollowAudit:MonoBehaviour{
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
 static void Begin(){if(Environment.GetCommandLineArgs().Contains("--estate-follow-audit")&&Camera.main)Camera.main.gameObject.AddComponent<HomeEstateFollowAudit>();}
 static string P(Vector3 v)=>FormattableString.Invariant($"{v.x:F4},{v.y:F4},{v.z:F4}");
 static float Gap(Vector3 a,Vector3 b)=>Vector2.Distance(new Vector2(a.x,a.z),new Vector2(b.x,b.z));
 IEnumerator Start(){
    Application.runInBackground=true;yield return null;
    string dir=Path.Combine(Path.GetDirectoryName(Application.dataPath),"..","..","Recordings",Environment.GetCommandLineArgs().Last(x=>x.StartsWith("take-")));Directory.CreateDirectory(dir);
    var control=GetComponent<Home3DInteractionManager>();var player=GetComponent<Home3DFirstPersonController>();player.enabled=false;
    var friend=UObj.FindObjectsByType<Home3DInteractable>().Single(a=>a.action==Home3DInteractable.Kind.Friend);var actor=friend.transform;
    var door=UObj.FindObjectsByType<Home3DInteractable>().First(a=>a.action==Home3DInteractable.Kind.Door);door.open=true;door.pivot.localRotation=Quaternion.Euler(0,-97,0);Physics.SyncTransforms();
    var env=GetComponent<Home3DEnvironmentController>();env.ReviewReference(1,0,12.5f);var map=new HomeEstateGrid(transform.position);
    int from=map.Ray(friend,out var eye,out float firstRay);if(from<0)throw new InvalidOperationException("No user activation ray for companion");
    transform.position=map.At(from)+Vector3.up*1.63f;transform.LookAt(actor.position);player.SyncView();control.EstateResetFollower();
    var sites=new(string label,Vector3 p)[]{("arrival porch",new(-5,0,4)),("entry",new(-5,0,7.35f)),("living",new(-9.806f,0,12.48f)),("bedroom",new(-12.37f,0,21.44f)),("study",new(-.63f,0,23.30f)),("kitchen",new(6.48f,0,20.85f)),("laundry",new(6.83f,0,14.64f)),("bath",new(-17.53f,0,11.67f)),("balcony",new(6.48f,0,9.62f)),("bridge-west",new(-.55f,0,2f)),("pond pavilion",new(6,0,2f)),("bridge-east",new(12.1f,0,2f)),("orchard",new(39,0,2)),("north",new(10,0,41)),("west",new(-39,0,2)),("south",new(0,0,-38))};
    int passed=0,step=0,collisions=0;float distance=0,maxGap=0;var durations=new List<double>();var watch=new System.Diagnostics.Stopwatch();
    var cam=GetComponent<Camera>();var rt=RenderTexture.GetTemporary(Screen.width,Screen.height,24);var tex=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);var end=new WaitForEndOfFrame();
    using(var rows=new StreamWriter(Path.Combine(dir,"Follow-steps.tsv")))using(var summaries=new StreamWriter(Path.Combine(dir,"Follow-landmarks.tsv"))){
       rows.WriteLine("landmark\tstep\tplayer\tcompanion\tseparationM\tstepClear\tms");summaries.WriteLine("landmark\tpass\tfinalGapM\tcompanionMeters\tcompanion\tplayer\tbadSteps");
       bool Advance(string label){
          var old=actor.position;watch.Restart();bool moved=control.EstateFollowStep(.04f);watch.Stop();durations.Add(watch.Elapsed.TotalMilliseconds);
          bool clear=moved&&HomeEstateFollower.ClearSegment(old,actor.position);float gap=Gap(actor.position,transform.position);maxGap=Mathf.Max(maxGap,gap);distance+=Gap(old,actor.position);step++;
          if(!clear)collisions++;
          rows.WriteLine(FormattableString.Invariant($"{label}\t{step}\t{P(transform.position)}\t{P(actor.position)}\t{gap:F3}\t{clear}\t{watch.Elapsed.TotalMilliseconds:F4}"));return clear;
       }
       for(int i=0;i<90&&Gap(actor.position,transform.position)>2.9f;i++)Advance("initial follow from actual activation ray");
       foreach(var site in sites){
          float before=distance;int bad=collisions;int next=map.Nearest(site.p,.85f,out _);var points=map.PathBetween(from,next);bool route=points.Count>0;
          foreach(int index in points.Skip(1)){
             var target=map.At(index);int guard=0;
             while(Gap(transform.position,target)>.027f&&guard++<35){
                var delta=Vector3.ProjectOnPlane(target-transform.position,Vector3.up);transform.rotation=Quaternion.LookRotation(delta.normalized);
                if(!player.EstateMoveWorld(Vector3.ClampMagnitude(delta,.105f),.04f)){route=false;break;}
                if(!Advance(site.label)){route=false;break;}
             }
             if(!route||guard>=35){route=false;break;}from=index;
          }
          for(int j=0;j<210&&route&&Gap(actor.position,transform.position)>3.05f;j++)if(!Advance(site.label+" catchup")){route=false;break;}
          float gap=Gap(actor.position,transform.position);bool pass=route&&gap<=3.15f&&bad==collisions;if(pass){passed++;from=next;}
          summaries.WriteLine(FormattableString.Invariant($"{site.label}\t{pass}\t{gap:F3}\t{distance-before:F3}\t{P(actor.position)}\t{P(transform.position)}\t{collisions-bad}"));
          Debug.Log($"ESTATE_FOLLOW {site.label} pass={pass} gap={gap:F3} actor={P(actor.position)}");
          if(pass){transform.LookAt(actor.position+Vector3.up*.32f);cam.targetTexture=rt;cam.Render();yield return end;RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0,false);RenderTexture.active=null;File.WriteAllBytes(Path.Combine(dir,site.label.Replace(' ','-')+".jpg"),tex.EncodeToJPG(93));cam.targetTexture=null;}
       }
    }
    RenderTexture.ReleaseTemporary(rt);Destroy(tex);durations.Sort();float p95=durations.Count>0?(float)durations[Mathf.Clamp(Mathf.CeilToInt(durations.Count*.95f)-1,0,durations.Count-1)]:0;
    var follower=control.EstateFollower;
    Debug.Log($"ESTATE_FOLLOW_RESULT {passed}/{sites.Length} steps={step} actorMeters={distance:F2} maxGapM={maxGap:F3} collisionSteps={collisions} plans={follower.SuccessfulPlans}/{follower.Plans} blockedMovesPrevented={follower.RejectedSegments} stepP95ms={p95:F3} activationRayM={firstRay:F3} actualEnvironmentObjectOnly=True");
    Application.Quit(passed==sites.Length&&collisions==0?0:1);
 }
}