using UnityEngine;
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UObj=UnityEngine.Object;

public sealed class HomeLaundryAudit:MonoBehaviour{
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
 static void Begin(){if(Environment.GetCommandLineArgs().Contains("--laundry-audit")&&Camera.main)Camera.main.gameObject.AddComponent<HomeLaundryAudit>();}
 IEnumerator Start(){
   Application.runInBackground=true;yield return null;var args=Environment.GetCommandLineArgs();var use=GetComponent<HomeLaundryUse>();var player=GetComponent<Home3DFirstPersonController>();var manager=GetComponent<Home3DInteractionManager>();var cam=GetComponent<Camera>();player.enabled=false;
   if(!use||!use.Ready||use.Current==null){Debug.LogError("LAUNDRY missing devices");Application.Quit(1);yield break;}
   var dir=HomeDomesticUse.AuditDirectory();GetComponent<Home3DEnvironmentController>().ReviewReference(1,0,12.5f);
   bool reloading=args.Contains("--laundry-resume"),checkFinal=args.Contains("--laundry-final");bool ok=true;
   bool owner(string name)=>use.Owner==name&&new[]{use.basketCloth.activeSelf,use.drumCloth.activeSelf,use.rackCloth.activeSelf}.Count(x=>x)==1;
   if(checkFinal){ok=use.Current.cycles==1&&use.Current.stage==0&&owner("basket");Debug.Log($"LAUNDRY_FINAL pass={ok} cycles={use.Current.cycles} stage={use.Current.stage} owner={use.Owner}");Application.Quit(ok?0:1);yield break;}
   var door=UObj.FindObjectsByType<Home3DInteractable>().First(a=>a.action==Home3DInteractable.Kind.Door);door.open=true;door.pivot.localRotation=Quaternion.Euler(0,-97,0);Physics.SyncTransforms();var map=new HomeEstateGrid(transform.position);int rays=0;
   bool Aim(Home3DInteractable a){if(map.Ray(a,out var p,out _)<0)return false;transform.position=p;var b=a.GetComponent<Collider>().bounds;
       foreach(float x in new[]{0f,-.66f,.66f})foreach(float z in new[]{0f,-.66f,.66f})foreach(float y in new[]{0f,.6f,-.6f}){
          var q=b.center+Vector3.Scale(b.extents,new Vector3(x,y,z));if(!Physics.Raycast(transform.position,(q-transform.position).normalized,out var h,4.4f,(1<<8)|(1<<9)|(1<<10),QueryTriggerInteraction.Collide)||h.collider.gameObject!=a.gameObject)continue;transform.LookAt(q);rays++;Debug.Log($"LAUNDRY_RAY {a.name} {h.distance:F3}m");return true;}return false;
   }
   IEnumerator Shot(string label,Vector3 position,Vector3 target,float fov=55){
      transform.position=position;transform.LookAt(target);cam.fieldOfView=fov;yield return null;yield return null;var rt=RenderTexture.GetTemporary(1920,1080,24);var tx=new Texture2D(1920,1080,TextureFormat.RGB24,false);var old=cam.targetTexture;var prior=RenderTexture.active;cam.targetTexture=rt;cam.Render();yield return new WaitForEndOfFrame();RenderTexture.active=rt;tx.ReadPixels(new Rect(0,0,1920,1080),0,0);RenderTexture.active=prior;cam.targetTexture=old;var pixels=tx.GetPixels32();int bright=0;for(int i=0;i<pixels.Length;i+=97)if(pixels[i].r+pixels[i].g+pixels[i].b>35)bright++;ok&=bright>100;string p=Path.Combine(dir,label+".png");if(!File.Exists(p))File.WriteAllBytes(p,tx.EncodeToPNG());Destroy(tx);RenderTexture.ReleaseTemporary(rt);
   }
   var c=use.washerCenter.position;Vector3 washerEye=c+new Vector3(-1.03f,.16f,-.15f);
   if(!reloading){
       ok&=Aim(use.washer)&&use.Current.stage==0&&owner("basket");yield return Shot("laundry-basket-unwashed",new Vector3(8.18f,3.72f,15.03f),use.basketCloth.transform.position,53);
       manager.EstateLaundryActivate(use.washer);ok&=use.Current.stage==1&&owner("drum");yield return Shot("laundry-loaded-real-drum",washerEye,c,47);
       manager.EstateLaundryActivate(use.washer);yield return new WaitForSecondsRealtime(.6f);float first=use.Spin;yield return new WaitForSecondsRealtime(.7f);ok&=use.Current.stage==2&&owner("drum")&&use.SoundPlaying&&Mathf.Abs(use.Spin-first)>10;
       yield return Shot("laundry-spinning-real-drum",washerEye,c,47);
       Debug.Log($"LAUNDRY_MID pass={ok} rays={rays} stage={use.Current.stage} owner={use.Owner} spin={use.Spin:F1} audio={use.SoundPlaying}");Application.Quit(ok?0:1);yield break;
   }
   ok&=use.Current.stage==2||use.Current.stage==3;float deadline=Time.realtimeSinceStartup+14;while(use.Current.stage==2&&Time.realtimeSinceStartup<deadline)yield return null;ok&=use.Current.stage==3&&owner("drum")&&!use.SoundPlaying;
   ok&=Aim(use.washer);manager.EstateLaundryActivate(use.washer);ok&=use.Current.stage==4&&owner("basket");yield return Shot("laundry-removed-wet-batch",new Vector3(8.18f,3.72f,15.03f),use.basketCloth.transform.position,53);
   ok&=Aim(use.rack);manager.EstateLaundryActivate(use.rack);ok&=use.Current.stage==5&&owner("rack");var rack=use.rackCloth.transform.position;yield return Shot("laundry-hung-wet-cloth",rack+new Vector3(1.2f,.12f,-.42f),rack+Vector3.down*.20f,52);
   deadline=Time.realtimeSinceStartup+14;while(use.Current.stage==5&&Time.realtimeSinceStartup<deadline)yield return null;ok&=use.Current.stage==6&&owner("rack");yield return Shot("laundry-after-gradual-dry",rack+new Vector3(1.2f,.12f,-.42f),rack+Vector3.down*.20f,52);
   ok&=Aim(use.rack);manager.EstateLaundryActivate(use.rack);ok&=use.Current.cycles==1&&use.Current.stage==0&&owner("basket");
   string future=Path.Combine(dir,"future-laundry-save.json");string raw="{\"schema\":99,\"new\":\"keep\"}";File.WriteAllText(future,raw);var protectedFile=new Home3DStateFile<HomeLaundryUse.State>(future,HomeLaundryUse.State.Valid);protectedFile.Read();bool protect=protectedFile.Locked&&!protectedFile.Write(new HomeLaundryUse.State())&&File.ReadAllText(future)==raw;ok&=protect;
   Debug.Log($"LAUNDRY_RESUME pass={ok} userRays={rays} wash=12s dry=12s isolatedReview cycles={use.Current.cycles} exclusiveOwner={owner("basket")} futureProtected={protect}");Application.Quit(ok?0:1);
 }
}