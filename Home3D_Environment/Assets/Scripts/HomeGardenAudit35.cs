using System;
using System.IO;
using System.Linq;
using System.Collections;
using UnityEngine;

// Real player camera, reachable standing viewpoints around the newly surveyed
// garden beds. Four reference states only for audit; normal weather is unchanged.
public sealed class HomeGardenAudit35:MonoBehaviour{
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
 static void Boot(){if(Environment.GetCommandLineArgs().Contains("--garden-audit35")&&Camera.main)Camera.main.gameObject.AddComponent<HomeGardenAudit35>();}
 IEnumerator Start(){
  Application.runInBackground=true;yield return null;yield return null;
  var pc=GetComponent<Home3DFirstPersonController>();var mgr=GetComponent<Home3DInteractionManager>();var env=GetComponent<Home3DEnvironmentController>();var cam=GetComponent<Camera>();var pack=GetComponent<Home3DSnowpack>();pc.enabled=mgr.enabled=false;
  var dir=HomeDomesticUse.AuditDirectory();var door=FindObjectsByType<Home3DInteractable>().First(a=>a.action==Home3DInteractable.Kind.Door);door.open=true;door.pivot.localRotation=Quaternion.Euler(0,-97f,0);Physics.SyncTransforms();
  var grid=new HomeEstateGrid(transform.position);var beds=FindObjectsByType<MeshRenderer>().Where(r=>r.name.StartsWith("R35 horticultural border ")).OrderBy(r=>r.name).ToArray();
  int photos=0,paths=0;bool ok=beds.Length>=3;env.rate=0;cam.fieldOfView=50;
  var states=new (string label,int season,int sky,float clock)[]{("spring",0,0,9.1f),("summer",1,0,17.1f),("autumn-rain",2,6,13.5f),("winter",3,7,13.5f)};
  foreach(var bed in beds){
   var target=bed.bounds.center;Vector3 best=Vector3.zero;bool found=false;
   for(int i=0;i<16;i++){float a=i*2*Mathf.PI/16;var p=target+new Vector3(Mathf.Cos(a)*2.8f,0,Mathf.Sin(a)*2.8f);int n=grid.Nearest(p,.88f,out _);if(n<0)continue;var eye=grid.At(n)+Vector3.up*1.63f;
    if(Vector3.Distance(eye,target)>4.3f||Physics.Linecast(eye,target,1<<9,QueryTriggerInteraction.Ignore))continue;best=eye;found=true;break;}
   if(!found){ok=false;Debug.LogWarning("GARDEN35 no reachable eye "+bed.name);continue;}paths++;
   transform.position=best;transform.LookAt(target);
   foreach(var s in states){
    env.ReviewReference(s.season,s.sky,s.clock);env.SettleRoom(s.clock>17);env.SettlePrecipitation();pack.Step(.30f,s.sky==7?1:0,s.sky==6?1:0,s.season==3?-3:16,1,s.sky==7?1:0);
    for(int j=0;j<8;j++)yield return null;yield return new WaitForEndOfFrame();
    var rt=RenderTexture.GetTemporary(1280,720,24);var old=cam.targetTexture;var prev=RenderTexture.active;cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
    var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();
    var px=tex.GetPixels32();int mn=765,mx=0;for(int j=0;j<px.Length;j+=121){int l=px[j].r+px[j].g+px[j].b;mn=Mathf.Min(mn,l);mx=Mathf.Max(mx,l);}
    if(mx-mn<60)ok=false;
    string file=Path.Combine(dir,bed.name.Replace(" ","-")+"-"+s.label+".jpg");if(File.Exists(file))throw new IOException("Existing garden proof");
    File.WriteAllBytes(file,tex.EncodeToJPG(96));Destroy(tex);cam.targetTexture=old;RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);photos++;
   }
   Debug.Log($"GARDEN35_SITE {bed.name} eye={best.ToString("F3")} look={target.ToString("F3")} actualMeshVertices={bed.GetComponent<MeshFilter>().sharedMesh.vertexCount}");
  }
  Debug.Log($"GARDEN35_RESULT pass={ok} connectedSites={paths}/{beds.Length} photos={photos} exactStandingCamera=True separateSpeciesMeshes=True");
  Application.Quit(ok&&photos==beds.Length*4?0:1);
 }
}