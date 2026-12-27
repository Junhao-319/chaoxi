
using System;
using System.IO;
using System.Linq;
using System.Collections;
using UnityEngine;

public sealed class HomeClimateAudit31:MonoBehaviour {
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
 static void Boot(){if(Environment.GetCommandLineArgs().Contains("--climate-state31")&&Camera.main)Camera.main.gameObject.AddComponent<HomeClimateAudit31>();}
 bool ok=true;int checks;
 void T(string name,bool pass){checks++;ok&=pass;Debug.Log("CLIMATE31_CHECK "+name+"="+pass);}
 IEnumerator Start(){
   Application.runInBackground=true;yield return null;yield return null;
   var env=GetComponent<Home3DEnvironmentController>();var pc=GetComponent<Home3DFirstPersonController>();
   var mgr=GetComponent<Home3DInteractionManager>();var pack=GetComponent<Home3DSnowpack>();var cam=GetComponent<Camera>();
   pc.enabled=mgr.enabled=false;var dir=HomeDomesticUse.AuditDirectory();var args=Environment.GetCommandLineArgs();
   var path=Path.Combine(dir,"valley-climate-v1.json");Time.captureFramerate=20;
   var point=new Vector3(-2.45f,0,-6.55f);point.y=Terrain.activeTerrain.SampleHeight(point)+1.63f;
   var grid=new HomeEstateGrid(transform.position);int node=grid.Nearest(point,2f,out _);
   T("walkable reference outside",node>=0);
   if(node<0){Application.Quit(1);yield break;}transform.position=grid.At(node)+Vector3.up*1.63f;transform.LookAt(new Vector3(-7,4.8f,7));var eye=transform.position;var viewing=transform.rotation;T("actual standing camera above snow surface",HomeEstateGrid.Ground(eye,out float floor)&&Mathf.Abs(eye.y-floor-1.63f)<.035f&&eye.y-pack.GroundY(eye)>1.40f);
   if(args.Contains("--climate-protect31")){
     var before=File.ReadAllBytes(path);
     T("future/invalid schema is read-only",env.ClimateArchiveLocked31&&!env.AuditSaveClimate31());
     T("file byte-identical after rejected write",before.SequenceEqual(File.ReadAllBytes(path)));
   }else if(args.Contains("--climate-reload31")){
     var saved=env.AuditLoadedClimate31();var now=env.ClimateSnapshot31();
     T("loaded a real climate ledger",saved!=null&&saved.present);
     if(saved==null||!saved.present){Application.Quit(1);yield break;}
     T("forecast, season and clock preserved",now.forecast==saved.forecast&&now.season==saved.season&&now.mode==saved.mode&&Mathf.Abs(now.hour-saved.hour)<.001f);
     T("both separate moisture reservoirs and snow mass exact",Mathf.Abs(now.wet-saved.wet)<.000002f&&Mathf.Abs(now.shadeWet-saved.shadeWet)<.000002f&&Mathf.Abs(now.cover-saved.cover)<.000002f);
     T("65536 local drifts and snow-collection holes exact",now.drifts==saved.drifts&&Mathf.Abs(now.previousMass-saved.previousMass)<.000002f);
     T("all 64 footprint slots and ring order exact",now.trackCount==saved.trackCount&&now.tail==saved.tail&&now.footprints.SequenceEqual(saved.footprints));
     T("ongoing precipitation, cloud transitions and eave water retained",Mathf.Abs(now.rain-saved.rain)<.000002f&&Mathf.Abs(now.snow-saved.snow)<.000002f&&Mathf.Abs(now.cloud-saved.cloud)<.000002f&&Mathf.Abs(now.eave-saved.eave)<.000002f);
     float before=pack.DepthAt(transform.position),moist=env.Moisture,cover=env.SnowDepth;
     Vector4 globals=Shader.GetGlobalVector("_SurfaceReservoirs");
     T("GPU receives real restored reservoir values",Mathf.Abs(globals.x-now.wet)<.00001f&&Mathf.Abs(globals.y-now.shadeWet)<.00001f&&Mathf.Abs(globals.z-now.cover)<.00001f);
     yield return Photo(cam,dir,"01-restarted-ground");
     env.Forecast(0);env.rate=8;
     for(int i=0;i<160;i++)yield return null;
     float after=pack.DepthAt(transform.position);
     T("normal clear transition resumes local melt",env.SnowDepth<cover-.002f&&after<before);
     T("snow and ground water do not instantaneously disappear",env.SnowDepth>0&&env.Moisture>.05f);
     Debug.Log($"CLIMATE31_CONTINUE soil={moist:F5}->{env.Moisture:F5} cover={cover:F5}->{env.SnowDepth:F5} local={before:F5}->{after:F5}");
     env.rate=0;yield return Photo(cam,dir,"02-restart-and-thaw");
   }else{
     T("fresh isolated take",!File.Exists(path)&&!env.ClimateArchiveLocked31);
     env.ReviewReference(3,0,12.5f);env.rate=10;
     env.Forecast(7);
     for(int k=0;k<230;k++)yield return null;
     float old=pack.DepthAt(transform.position);
     T("snow accumulated by real update",env.SnowDepth>.10f&&old>.035f);
     Vector3 step=transform.right*.60f;pc.EstateMoveWorld(step,.033f);
     for(int k=0;k<4;k++)yield return null;
     float taken=pack.Collect(transform.position,.0025f);T("real local collection removes volume",taken>.0002f);
     env.Forecast(8);
     for(int k=0;k<55;k++)yield return null;
     env.rate=0;
     var state=env.ClimateSnapshot31();
     T("mixed phase retains wet, sheltered moisture and snow",state.wet>.06f&&state.shadeWet>.015f&&state.cover>.08f);
     T("footprint created by movement",state.trackCount>0);
     T("valid finite state and atomic write",HomeClimateArchive31.State.Valid(state)&&env.AuditSaveClimate31()&&File.Exists(path));
     Debug.Log($"CLIMATE31_SAVED wet={state.wet:F5} shade={state.shadeWet:F5} snow={env.SnowDepth:F5} tracks={state.trackCount} driftChars={state.drifts.Length}");
     transform.SetPositionAndRotation(eye,viewing);yield return Photo(cam,dir,"00-before-real-restart");
   }
   Debug.Log($"CLIMATE31_RESULT pass={ok} checks={checks}");
   Application.Quit(ok?0:1);
 }
 static IEnumerator Photo(Camera camera,string directory,string name){
   yield return null;yield return new WaitForEndOfFrame();
   string file=Path.Combine(directory,name+".png");if(File.Exists(file))throw new IOException("Climate evidence already exists");
   var rt=RenderTexture.GetTemporary(1280,720,24);var old=camera.targetTexture;var prev=RenderTexture.active;
   camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;
   var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();
   File.WriteAllBytes(file,tex.EncodeToPNG());Destroy(tex);camera.targetTexture=old;RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);
 }
}
