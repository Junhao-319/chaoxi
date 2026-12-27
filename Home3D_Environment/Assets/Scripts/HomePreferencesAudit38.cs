using System;
using System.IO;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering;
public sealed class HomePreferencesAudit38:MonoBehaviour {
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Boot(){if(Environment.GetCommandLineArgs().Contains("--preferences-audit38")&&Camera.main)Camera.main.gameObject.AddComponent<HomePreferencesAudit38>();}
 bool ok=true;int checks;void T(string s,bool pass){checks++;ok&=pass;Debug.Log("PREF38_CHECK "+s+"="+pass);}
 IEnumerator Start(){
  Application.runInBackground=true;var a=Environment.GetCommandLineArgs();yield return null;yield return null;yield return null;
  var cfg=GetComponent<HomePreferences38>();var env=GetComponent<Home3DEnvironmentController>();var player=GetComponent<Home3DFirstPersonController>();var manager=GetComponent<Home3DInteractionManager>();var camera=GetComponent<Camera>();var photo=GetComponent<Home3DPhotoMode>();
  for(int i=0;i<120&&(!cfg||!cfg.Ready);i++){yield return null;cfg=GetComponent<HomePreferences38>();}
  T("ready and actual manager/photo",cfg&&cfg.Ready&&photo&&manager);if(!ok){Application.Quit(1);yield break;}
  var folder=HomeDomesticUse.AuditDirectory();var f=Path.Combine(folder,"valley-preferences-v1.json");
  if(a.Contains("--preferences38-future")){
   var bytes=File.ReadAllBytes(f);T("future file locked",cfg.Locked);T("reject future overwrite",!cfg.Apply(new HomePreferences38.State{present=true,volume=.25f}));T("exact bytes preserved",File.ReadAllBytes(f).SequenceEqual(bytes));
   Debug.Log($"PREF38_RESULT phase=future pass={ok} checks={checks}");Application.Quit(ok?0:1);yield break;
  }
  if(a.Contains("--preferences38-save")){
   T("actual settings panel opens",cfg.Open()&&HomePreferences38.MenuOpen&&player.menu);yield return null;cfg.Close();T("settings closes and restores movement",!HomePreferences38.MenuOpen&&!player.menu);
   T("actual apply UI path saves known fields",cfg.Apply(new HomePreferences38.State{present=true,quality=1,volume=.57f,ambientMuted=true,resolutionChosen=true,width=1600,height=900,fullscreen=false}));
  }
  yield return new WaitForSecondsRealtime(2.0f);
  T("Unity window resolution",Screen.width==1600&&Screen.height==900&&!Screen.fullScreen);
  T("real application volume and ambient silence",Mathf.Abs(AudioListener.volume-.57f)<.002f&&env.UserAmbientMute38);
  var pipeline=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
  T("real balanced pipeline",env.UserQuality38==1&&pipeline&&Mathf.Abs(pipeline.renderScale-1)<.001f&&Mathf.Abs(pipeline.shadowDistance-34)<.01f);
  T("valid preference file",File.Exists(f)&&cfg.Current.present&&cfg.Current.resolutionChosen&&cfg.Current.width==1600);
  player.enabled=false;manager.enabled=false;env.rate=0;var old=transform.position;var rotation=transform.rotation;float fov=camera.fieldOfView;
  if(a.Contains("--preferences38-reload")){
   photo.Enter();T("album real photo mode",photo.Active);photo.ToggleAlbum();T("album reload originals",photo.AlbumOpen&&photo.AlbumCount>=8&&!string.IsNullOrEmpty(photo.CurrentPrint));string first=photo.CurrentPrint;photo.Browse(1);T("actual next original",photo.CurrentPrint!=first&&File.Exists(photo.CurrentPrint));photo.ToggleAlbum();photo.Exit();T("after browsing camera restored",Vector3.Distance(old,transform.position)<.01f&&Quaternion.Angle(rotation,transform.rotation)<.05f&&Mathf.Abs(camera.fieldOfView-fov)<.01f&&!player.menu);
   Debug.Log($"PREF38_RESULT phase=reload pass={ok} checks={checks} photos={photo.AlbumCount} resolution={Screen.width}x{Screen.height}");Application.Quit(ok?0:1);yield break;
  }
  var door=FindObjectsByType<Home3DInteractable>().First(x=>x.action==Home3DInteractable.Kind.Door);door.open=true;door.pivot.localRotation=Quaternion.Euler(0,-97,0);Physics.SyncTransforms();var map=new HomeEstateGrid(transform.position);
  var shots=new[]{
   ("garden-24-dawn",new Vector3(7,0,-17),new Vector3(-9,11,3),0,0,6.65f,24f,-.15f,16f,10f),
   ("living-35-day",new Vector3(-10.70f,0,9.17f),new Vector3(-8.15f,3.32f,11.886f),1,0,11.3f,35f,0f,8f,3.4f),
   ("pond-50-storm",new Vector3(5.62f,0,-7.59f),new Vector3(6.66f,1.67f,-2.396f),2,6,14.1f,50f,.05f,11f,5.6f),
   ("bedroom-85-detail",new Vector3(-15.7f,0,24.25f),new Vector3(-18.1f,3.68f,27.06f),1,0,22f,85f,.24f,2.8f,3.7f),
   ("garden-35-snow",new Vector3(-.45f,0,-11),new Vector3(-5,6,6),3,7,13f,35f,.04f,8f,11f),
   ("study-50-dusk",new Vector3(-3.50f,0,20.17f),new Vector3(-5.10f,3.40f,22.88f),2,3,17.7f,50f,.10f,4f,3.3f),
   ("flower-50-open",new Vector3(-2.102f,0,-7.46f),new Vector3(-3.17f,2.776f,-6.687f),1,0,10.9f,50f,0f,2.8f,1.55f),
   ("flower-50-stopped",new Vector3(-2.102f,0,-7.46f),new Vector3(-3.17f,2.776f,-6.687f),1,0,10.9f,50f,0f,16f,1.55f)
  };
  var names=new StreamWriter(Path.Combine(folder,"photo38-index.tsv"));names.WriteLine("name\toriginal\tfocal\tfov\tfstop\tEV\tfocus_m");
  foreach(var s in shots){
    int i=map.Nearest(s.Item2,1.25f,out _);T("connected camera "+s.Item1,i>=0);if(i<0)continue;transform.position=map.At(i)+Vector3.up*1.63f;transform.LookAt(s.Item3);env.ReviewReference(s.Item4,s.Item5,s.Item6);env.SettleRoom(s.Item6>18);env.SettlePrecipitation();yield return new WaitForSecondsRealtime(.65f);
    Vector3 before=transform.position;Quaternion facing=transform.rotation;float lens=camera.fieldOfView;
    bool wall=Physics.Raycast(transform.position,transform.forward,out var blocker,.48f,(1<<8)|(1<<9),QueryTriggerInteraction.Ignore);T("no immediate solid camera obstruction "+s.Item1,!wall);
    photo.Enter();photo.SetLens(s.Item7);photo.SetOptics(s.Item8,s.Item9,s.Item10);T("real lens "+s.Item1,photo.Active&&Mathf.Abs(camera.fieldOfView-Home3DPhotoMode.VerticalFov(s.Item7))<.02f);
    string prior=photo.LastCapture;photo.SavePhoto();for(int tick=0;tick<900&&(photo.CaptureBusy||photo.LastCapture==prior);tick++)yield return null;
    string capture=photo.LastCapture;bool has=capture!=prior&&!string.IsNullOrEmpty(capture)&&File.Exists(capture)&&new FileInfo(capture).Length>20000;
    T("original PNG "+s.Item1,has);if(has)names.WriteLine(FormattableString.Invariant($"{s.Item1}\t{Path.GetFileName(capture)}\t{s.Item7}\t{camera.fieldOfView:F3}\t{s.Item9}\t{s.Item8}\t{s.Item10}"));
    photo.Exit();T("exit restores prior camera",Vector3.Distance(transform.position,before)<.01f&&Quaternion.Angle(transform.rotation,facing)<.05f&&Mathf.Abs(camera.fieldOfView-lens)<.01f&&!player.menu);
  }
  names.Dispose();photo.Enter();photo.ToggleAlbum();T("eight genuine photos in actual album",photo.AlbumCount==8&&!string.IsNullOrEmpty(photo.CurrentPrint));var oldPrint=photo.CurrentPrint;photo.Browse(1);T("album browsing uses different file",photo.CurrentPrint!=oldPrint&&File.Exists(photo.CurrentPrint));photo.Exit();
  Debug.Log($"PREF38_RESULT phase=save pass={ok} checks={checks} photos={photo.AlbumCount} resolution={Screen.width}x{Screen.height}");Application.Quit(ok?0:1);
 }
}
