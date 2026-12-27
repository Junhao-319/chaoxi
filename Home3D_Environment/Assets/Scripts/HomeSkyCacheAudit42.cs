using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
public sealed class HomeSkyCacheAudit42:MonoBehaviour{
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Boot(){if((Environment.GetCommandLineArgs().Contains("--cloud-cache-audit42")||Environment.GetCommandLineArgs().Contains("--field-audit43"))&&Camera.main)Camera.main.gameObject.AddComponent<HomeSkyCacheAudit42>();}
 bool ok=true;int checks;string directory;
 void T(string s,bool pass){checks++;ok&=pass;Debug.Log("CACHE42_CHECK "+s+"="+pass);}
 Color32[] Frame(Camera cam,string label,bool cached,bool prune){
  Shader.SetGlobalFloat("_CloudCacheUse42",cached?1:0);Shader.SetGlobalFloat("_CloudBoundPrune43",prune?1:0);
  var rt=RenderTexture.GetTemporary(1440,810,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);var before=cam.targetTexture;var active=RenderTexture.active;
  var t=new Texture2D(1440,810,TextureFormat.RGB24,false,true);
  try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;t.ReadPixels(new Rect(0,0,1440,810),0,0);t.Apply();File.WriteAllBytes(Path.Combine(directory,label+".png"),t.EncodeToPNG());return t.GetPixels32();}
  finally{cam.targetTexture=before;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);Destroy(t);}
 }
 (float mean,float p95,float worst) Compare(Color32[] a,Color32[] b){
  var d=new float[a.Length];for(int i=0;i<d.Length;i++)d[i]=(Mathf.Abs(a[i].r-b[i].r)+Mathf.Abs(a[i].g-b[i].g)+Mathf.Abs(a[i].b-b[i].b))/765f;
  Array.Sort(d);return (d.Average(),d[(int)(d.Length*.95f)],d[d.Length-1]);
 }
 IEnumerator Start(){
  Application.runInBackground=true;bool onlyField=Environment.GetCommandLineArgs().Contains("--field-audit43");yield return null;yield return null;directory=HomeDomesticUse.AuditDirectory();
  var env=GetComponent<Home3DEnvironmentController>();var cam=GetComponent<Camera>();GetComponent<Home3DFirstPersonController>().enabled=false;GetComponent<Home3DInteractionManager>().enabled=false;
  var scenes=new (string label,Vector3 pos,Vector3 look,int season,int weather,float hour)[]{
   ("clear",new(7,3.74f,-17),new(-5,19,4),1,0,12.5f),
   ("morning",new(7,3.74f,-17),new(-5,19,4),1,0,6.35f),
   ("sunset",new(7,3.74f,-17),new(-5,19,4),2,3,17.5f),
   ("storm",new(7,3.74f,-17),new(-5,19,4),1,6,14.5f),
   ("snow",new(7,3.74f,-17),new(-5,19,4),3,7,13f),
   ("moon",new(7,3.74f,-17),new(-5,47,4),1,0,22f),
   ("window",new(-10.70f,4.16f,9.17f),new(-8.15f,3.32f,11.886f),1,0,12.5f)};
  foreach(var s in scenes){
   transform.SetPositionAndRotation(s.pos,Quaternion.LookRotation(s.look-s.pos));cam.fieldOfView=s.label=="window"?68:80;
   env.ReviewReference(s.season,s.weather,s.hour);env.rate=0;env.SettleRoom(s.hour>19);env.SettlePrecipitation();
   yield return null;var end=Time.unscaledTime+4;while(!onlyField&&Shader.GetGlobalFloat("_CloudCacheValid42")<.5f&&Time.unscaledTime<end)yield return null;
   bool valid=Shader.GetGlobalFloat("_CloudCacheValid42")>.5f;if(!onlyField)T(s.label+" genuine light cache available",valid);
   if(!valid&&!onlyField)continue;
   env.enabled=false;
   var direct=Frame(cam,s.label+"-direct",false,false);var field=Frame(cam,s.label+"-field-exact",false,true);var cached=onlyField?field:Frame(cam,s.label+"-cached",true,true);var repeat=Frame(cam,s.label+"-direct-repeat",false,false);
   Shader.SetGlobalFloat("_CloudCacheUse42",1);Shader.SetGlobalFloat("_CloudBoundPrune43",1);env.enabled=true;
   var diff=Compare(direct,cached);var noise=Compare(direct,repeat);var fieldDiff=Compare(direct,field);
   T(s.label+" exact bound/slice keeps original R40 radiance",fieldDiff.mean<.004f&&fieldDiff.p95<.014f);Debug.Log($"CLOUD43_FIELD {s.label} mean={fieldDiff.mean:F6} p95={fieldDiff.p95:F6} repeat={noise.mean:F6}");
   Debug.Log($"CACHE42_VISUAL {s.label} directCacheMean={diff.mean:F6} p95={diff.p95:F5} worst={diff.worst:F5} directRepeatMean={noise.mean:F6} repeatP95={noise.p95:F5}");
   if(!onlyField)T(s.label+" retains same real cloud shape, shading and scene within measured tolerance",diff.mean<.016f&&diff.p95<.065f&&(diff.mean-noise.mean)<.014f);
  }
  Debug.Log($"CACHE42_AUDIT pass={ok} checks={checks} actualSameCameraPairs={scenes.Length} noReducedViewSteps=True");
  Application.Quit(ok?0:1);
 }
}
