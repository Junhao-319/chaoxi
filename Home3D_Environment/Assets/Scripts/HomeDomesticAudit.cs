using System;
using System.IO;
using System.Linq;
using System.Collections;
using UnityEngine;
using UObj=UnityEngine.Object;
using K=Home3DInteractable.Kind;

public sealed class HomeDomesticAudit:MonoBehaviour{
 const string Note="实际验收：窗边手帐跨进程恢复，莓果酱做好了。";
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
 static void Begin(){if(Environment.GetCommandLineArgs().Contains("--domestic-audit")&&Camera.main)Camera.main.gameObject.AddComponent<HomeDomesticAudit>();}
 IEnumerator Start(){
    Application.runInBackground=true;yield return null;string dir=HomeDomesticUse.AuditDirectory();var args=Environment.GetCommandLineArgs();bool reload=args.Contains("--domestic-reload");
    var home=GetComponent<HomeDomesticUse>();var harvest=GetComponent<Home3DHarvest>();var manager=GetComponent<Home3DInteractionManager>();var player=GetComponent<Home3DFirstPersonController>();player.enabled=false;var cam=GetComponent<Camera>();
    if(!home||!home.Ready||home.Current==null){Debug.LogError("DOMESTIC_RUNTIME devices missing");Application.Quit(1);yield break;}
    if(reload){bool resumed=home.Current.tv==2&&home.Current.radio==1&&home.Current.notes[0]==Note&&harvest.PreparedMeals==2&&harvest.KitchenStage==0&&harvest.Count("kitchen")==0;Debug.Log($"DOMESTIC_RELOAD pass={resumed} tv={home.Current.tv} sound={home.Current.radio} meals={harvest.PreparedMeals} noteExact={home.Current.notes[0]==Note} kitchen={harvest.KitchenStage}");Application.Quit(resumed?0:1);yield break;}
    var door=UObj.FindObjectsByType<Home3DInteractable>().First(a=>a.action==K.Door);door.open=true;door.pivot.localRotation=Quaternion.Euler(0,-97,0);Physics.SyncTransforms();GetComponent<Home3DEnvironmentController>().ReviewReference(1,0,12.5f);
    var map=new HomeEstateGrid(transform.position);int rays=0;bool ok=true;
    var end=new WaitForEndOfFrame();
    bool Aim(K kind,out Home3DInteractable a){
        a=UObj.FindObjectsByType<Home3DInteractable>().Single(x=>x.action==kind);if(map.Ray(a,out var p,out _)<0)return false;
        transform.position=p;var b=a.GetComponent<Collider>().bounds;
        foreach(float x in new[]{0f,-.66f,.66f})foreach(float z in new[]{0f,-.66f,.66f})foreach(float y in new[]{0f,.6f,-.6f}){
           var q=b.center+Vector3.Scale(b.extents,new Vector3(x,y,z));var direction=(q-transform.position).normalized;
           if(!Physics.Raycast(transform.position,direction,out var h,4.4f,(1<<8)|(1<<9)|(1<<10),QueryTriggerInteraction.Collide)||h.collider.gameObject!=a.gameObject)continue;
           transform.LookAt(q);player.SyncView();rays++;Debug.Log($"DOMESTIC_RAY {kind} actual distance={h.distance:F3}");return true;
        }
        return false;
    }
    IEnumerator Photo(string label,bool ui=false){
       yield return null;yield return null;string path=Path.Combine(dir,label+".png");if(File.Exists(path))throw new IOException("Existing review image "+path);
       if(ui){yield return end;var deskTarget=RenderTexture.GetTemporary(Screen.width,Screen.height,24);var oldR=cam.targetTexture;var oldA=RenderTexture.active;cam.targetTexture=deskTarget;Canvas.ForceUpdateCanvases();cam.Render();RenderTexture.active=deskTarget;var frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);frame.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);cam.targetTexture=oldR;RenderTexture.active=oldA;RenderTexture.ReleaseTemporary(deskTarget);if(!frame){ok=false;yield break;}var pixels=frame.GetPixels32();int bright=0,min=765,max=0;for(int i=0;i<pixels.Length;i+=97){int n=pixels[i].r+pixels[i].g+pixels[i].b;if(n>35)bright++;min=Mathf.Min(min,n);max=Mathf.Max(max,n);}bool content=bright>100&&max-min>30&&home.ActualPaper&&home.ActualWriting==Note;ok&=content;Debug.Log($"DOMESTIC_DESK_FRAME actualVisible={content} sampledBright={bright}");if(content)File.WriteAllBytes(path,frame.EncodeToPNG());Destroy(frame);yield break;}
       var rt=RenderTexture.GetTemporary(Screen.width,Screen.height,24);var tex=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);var prior=cam.targetTexture;cam.targetTexture=rt;cam.Render();yield return end;var active=RenderTexture.active;RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0,false);RenderTexture.active=active;File.WriteAllBytes(path,tex.EncodeToPNG());cam.targetTexture=prior;RenderTexture.ReleaseTemporary(rt);Destroy(tex);
    }
    ok&=Aim(K.Television,out var tv);if(ok){manager.EstateDomesticActivate(tv);home.RenderFeed();int captured=home.CaptureCount;transform.position=home.television.bounds.center+new Vector3(2.35f,.40f,.15f);transform.LookAt(home.television.bounds.center);cam.fieldOfView=48;yield return Photo("television-real-garden-feed");manager.EstateDomesticActivate(tv);home.RenderFeed();yield return Photo("television-real-valley-feed");ok&=home.Current.tv==2&&home.CaptureCount>captured;}
    bool soundRay=Aim(K.Sound,out var speaker);ok&=soundRay;if(soundRay){manager.EstateDomesticActivate(speaker);yield return null;ok&=home.Current.radio==1&&home.SoundPlaying&&home.CurrentSoundRms()>.003f;transform.position=home.radio.position+new Vector3(.84f,.22f,-.14f);transform.LookAt(home.radio.position+Vector3.up*.10f);yield return Photo("radio-playing-original-stream");}
    bool deskRay=Aim(K.Desk,out var desk);ok&=deskRay;if(deskRay){var position=transform.position;var rotation=transform.rotation;float lens=cam.fieldOfView;manager.EstateDomesticActivate(desk);yield return null;ok&=home.DeskActive&&home.AuditWriteDesk(Note);yield return Photo("working-notebook-ui",true);home.CloseDesk(true);ok&=!home.DeskActive&&(position-transform.position).sqrMagnitude<.00001f&&Quaternion.Angle(rotation,transform.rotation)<.03f&&Mathf.Abs(lens-cam.fieldOfView)<.01f;}
    bool ledger=harvest.VerifyKitchen();ok&=ledger;
    bool cookRay=Aim(K.Cook,out var cook);ok&=cookRay;if(cookRay&&ledger){manager.EstateDomesticActivate(cook);for(int i=0;i<5;i++)yield return null;ok&=harvest.KitchenStage==1&&harvest.Count("kitchen")==2&&home.ingredientCup.activeSelf;transform.position=new Vector3(10.02f,4.05f,25.77f);transform.LookAt(new Vector3(11.27f,3.65f,25.88f));cam.fieldOfView=54;yield return Photo("kitchen-two-real-berries");
       manager.EstateDomesticActivate(cook);yield return new WaitForSecondsRealtime(1.4f);ok&=harvest.KitchenStage==2&&home.cookingSteam.isPlaying;yield return Photo("kitchen-real-simmer-steam");
       float deadline=Time.realtimeSinceStartup+9;while(harvest.KitchenStage==2&&Time.realtimeSinceStartup<deadline)yield return null;ok&=harvest.KitchenStage==3;
       manager.EstateDomesticActivate(cook);for(int i=0;i<6;i++)yield return null;ok&=harvest.KitchenStage==0&&harvest.Count("kitchen")==0&&harvest.PreparedMeals==2&&home.servedJar.activeSelf;yield return Photo("kitchen-served-preserve");
    }
    var weather=GetComponent<Home3DEnvironmentController>();
    var spring=GameObject.Find("Pond spring").GetComponent<AudioSource>();var roof=GameObject.Find("Rain on cedar").GetComponent<AudioSource>();
    float Rms(AudioSource source){var values=new float[1024];source.clip.GetData(values,1024);float sum=0;foreach(float v in values)sum+=v*v;return Mathf.Sqrt(sum/values.Length);}
    transform.position=new Vector3(5.62f,3.13f,-7.59f);weather.ReviewReference(1,0,12.5f);yield return new WaitForSecondsRealtime(1.8f);float dryRoof=roof.volume,outsideSpring=spring.volume,outsideFilter=spring.GetComponent<AudioLowPassFilter>().cutoffFrequency;
    weather.ReviewReference(1,6,12.5f);yield return new WaitForSecondsRealtime(.4f);float rainyRoof=roof.volume;
    transform.position=new Vector3(-6.7f,4.2f,10.17f);weather.ReviewReference(1,6,12.5f);yield return new WaitForSecondsRealtime(1.8f);float insideSpring=spring.volume,insideFilter=spring.GetComponent<AudioLowPassFilter>().cutoffFrequency;
    bool audible=spring.isPlaying&&roof.isPlaying&&spring.spatialBlend==1&&roof.spatialBlend==1&&Rms(spring)>.0001f&&Rms(roof)>.0001f&&rainyRoof>dryRoof+.2f&&outsideSpring>insideSpring+.08f&&outsideFilter>insideFilter+1000;
    ok&=audible;Debug.Log($"DOMESTIC_ENV_SOUND pass={audible} springRMS={Rms(spring):F5} roofRMS={Rms(roof):F5} roofClear={dryRoof:F3} roofRain={rainyRoof:F3} pondOutside={outsideSpring:F3} pondInside={insideSpring:F3} filterOutside={outsideFilter:F0} filterInside={insideFilter:F0}");
    weather.ReviewReference(1,0,12.5f);yield return null;
    var photo=GetComponent<Home3DPhotoMode>();if(!photo){ok=false;}else{
       var beforePhoto=transform.position;var beforeRotation=transform.rotation;float beforeLens=cam.fieldOfView;
       transform.position=new Vector3(5.62f,3.13f,-7.59f);transform.LookAt(new Vector3(6.66f,1.67f,-2.39f));photo.Enter();photo.SetLens(35);
       bool lensCorrect=Mathf.Abs(cam.fieldOfView-32.28f)<.15f;string photoPath=Path.Combine(dir,"photo-real-35mm-no-ui.png");photo.AuditCapture(photoPath);float limit=Time.realtimeSinceStartup+6;while(photo.CaptureBusy&&Time.realtimeSinceStartup<limit)yield return null;
       bool photoSaved=File.Exists(photoPath)&&new FileInfo(photoPath).Length>16000&&photo.LastCapture==photoPath;
       photo.SetLens(85);bool lens85=Mathf.Abs(cam.fieldOfView-13.59f)<.15f;string telePath=Path.Combine(dir,"photo-real-85mm-no-ui.png");photo.AuditCapture(telePath);limit=Time.realtimeSinceStartup+6;while(photo.CaptureBusy&&Time.realtimeSinceStartup<limit)yield return null;bool saved85=File.Exists(telePath)&&new FileInfo(telePath).Length>16000&&photo.LastCapture==telePath;ok&=lens85&&saved85;Debug.Log($"DOMESTIC_PHOTO_85 lens85={lens85} saved={saved85}");photo.Exit();bool restore=Mathf.Abs(cam.fieldOfView-beforeLens)<.02f;
       transform.SetPositionAndRotation(beforePhoto,beforeRotation);ok&=lensCorrect&&photoSaved&&restore;Debug.Log($"DOMESTIC_PHOTO lens35={lensCorrect} saved={photoSaved} restoredFov={restore}");
    }
    string future=Path.Combine(dir,"future-room-state-protection.json");string invalid="{\"schema\":99,\"tv\":2,\"future\":\"keep exact\"}";File.WriteAllText(future,invalid);var lockFile=new Home3DStateFile<HomeDomesticUse.State>(future,HomeDomesticUse.State.Valid);lockFile.Read();bool protectedFuture=lockFile.Locked&&!lockFile.Write(new HomeDomesticUse.State())&&File.ReadAllText(future)==invalid;ok&=protectedFuture&&rays==4;
    Debug.Log($"DOMESTIC_RUNTIME pass={ok} actualUserRays={rays}/4 liveVideoCaptures={home.CaptureCount} localAudio={home.SoundPlaying} audioRms={home.CurrentSoundRms():F5} ledger={ledger} meals={harvest.PreparedMeals} kitchen={harvest.KitchenStage} deskNoteExact={home.Current.notes[0]==Note} futureSaveProtected={protectedFuture}");
    Application.Quit(ok?0:1);
 }
}