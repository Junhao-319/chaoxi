using UnityEngine;

// A paired wall task-light uses the existing laundry switch/dimmer, without
// introducing an unaddressable state ID or replacing existing controls.
public sealed class HomeLinkedSconce34:MonoBehaviour{
 public Light primary,secondary;public Renderer shade;
 MaterialPropertyBlock block;float last=-1;
 void LateUpdate(){
  if(!primary||!secondary||!shade)return;
  float power=primary.enabled?Mathf.Max(0,primary.intensity):0;
  if(Mathf.Abs(power-last)<.005f)return;
  last=power;secondary.enabled=power>.008f;secondary.intensity=power*.31f;
  if(block==null)block=new MaterialPropertyBlock();shade.GetPropertyBlock(block);
  block.SetColor("_EmissionColor",new Color(1,.81f,.60f)*Mathf.Clamp(power*.12f,0,.62f));shade.SetPropertyBlock(block);
 }
}

public sealed class HomeSconceAudit34:MonoBehaviour{
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
 static void Boot(){if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--sconce-audit34")>=0&&Camera.main)Camera.main.gameObject.AddComponent<HomeSconceAudit34>();}
 bool ok=true;int checks;
 void T(string name,bool pass){checks++;ok&=pass;Debug.Log("SCONCE34_CHECK "+name+"="+pass);}
 System.Collections.IEnumerator Start(){
  Application.runInBackground=true;yield return null;yield return null;
  var ctx=GetComponent<Home3DInteractionManager>();var player=GetComponent<Home3DFirstPersonController>();var env=GetComponent<Home3DEnvironmentController>();var cam=GetComponent<Camera>();
  player.enabled=false;var link=System.Linq.Enumerable.SingleOrDefault(FindObjectsByType<HomeLinkedSconce34>());
  T("real paired fixture references",link&&link.primary&&link.secondary&&link.shade);
  if(!link||!link.primary||!link.secondary){Application.Quit(1);yield break;}
  env.ReviewReference(1,0,12.5f);env.rate=0;env.SettleRoom(false);
  var room=ctx.living;var cue=System.Linq.Enumerable.FirstOrDefault(System.Linq.Enumerable.OrderBy(System.Linq.Enumerable.Where(FindObjectsByType<Home3DInteractable>(),x=>x.action==Home3DInteractable.Kind.Fixture),x=>Vector3.Distance(x.transform.position,link.primary.transform.position-Vector3.up*.09f)));
  T("existing 31 light IDs retained",room.Lamps==31&&cue&&Vector3.Distance(cue.transform.position,link.primary.transform.position-Vector3.up*.09f)<.16f);
  if(!cue){Application.Quit(1);yield break;}
  var door=System.Linq.Enumerable.First(FindObjectsByType<Home3DInteractable>(),a=>a.action==Home3DInteractable.Kind.Door);
  door.open=true;door.pivot.localRotation=Quaternion.Euler(0,-97,0);Physics.SyncTransforms();
  var map=new HomeEstateGrid(transform.position);int node=map.Ray(cue,out var eye,out _);
  bool ray=false;if(node>=0){transform.position=eye;var b=cue.GetComponent<Collider>().bounds;
   foreach(float x in new[]{0f,-.66f,.66f})foreach(float y in new[]{0f,-.66f,.66f})foreach(float z in new[]{0f,-.66f,.66f}){var at=b.center+Vector3.Scale(b.extents,new Vector3(x,y,z));if(Physics.Raycast(eye,(at-eye).normalized,out var hit,4.4f,(1<<8)|(1<<9)|(1<<10),QueryTriggerInteraction.Collide)&&hit.collider.gameObject==cue.gameObject){ray=true;transform.LookAt(at);}}
  }T("actual player ray reaches existing switch",ray);
  if(room.Get(room.Key(cue),0)>.01f)room.Toggle(cue);yield return null;yield return null;
  room.Toggle(cue);for(int i=0;i<12;i++)yield return null;
  float bright=link.primary.intensity;
  T("existing switch drives both real lights",bright>.1f&&link.secondary.enabled&&Mathf.Abs(link.secondary.intensity-bright*.31f)<.02f);
  transform.position=new Vector3(6.18f,4.16f,13.51f);transform.LookAt(new Vector3(11.10f,3.38f,14.31f));cam.fieldOfView=67;
  yield return Shoot(cam,"sconce34-powered");
  room.Toggle(cue,-1);for(int i=0;i<12;i++)yield return null;
  T("existing smooth dimming drives both",link.primary.intensity>0&&link.primary.intensity<bright&&Mathf.Abs(link.secondary.intensity-link.primary.intensity*.31f)<.02f);
  room.Toggle(cue);for(int i=0;i<12;i++)yield return null;
  T("switch off extinguishes linked light",link.primary.intensity<.015f&&!link.secondary.enabled);
  yield return Shoot(cam,"sconce34-off");
  Debug.Log($"SCONCE34_RESULT pass={ok} checks={checks} originalLampIds={room.Lamps} brightW={bright:F3} ratio=.31");Application.Quit(ok?0:1);
 }
 static System.Collections.IEnumerator Shoot(Camera camera,string name){
  yield return null;yield return new WaitForEndOfFrame();var dir=HomeDomesticUse.AuditDirectory();var p=System.IO.Path.Combine(dir,name+".png");if(System.IO.File.Exists(p))throw new System.IO.IOException("existing sconce proof");
  var rt=RenderTexture.GetTemporary(1280,720,24);var old=camera.targetTexture;var prev=RenderTexture.active;camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();System.IO.File.WriteAllBytes(p,tex.EncodeToPNG());Destroy(tex);camera.targetTexture=old;RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);
 }
}
