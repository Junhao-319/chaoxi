using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;
// Reads the actual player directional-light cookie. Each independent GPU ray
// probe is constructed from the inverse projection of a real world point.
public sealed class HomeCloudAudit40:MonoBehaviour{
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
 static void Boot(){if(Environment.GetCommandLineArgs().Contains("--cloud-audit40")&&Camera.main)Camera.main.gameObject.AddComponent<HomeCloudAudit40>();}
 bool ok=true;int checks;string directory;
 void T(string s,bool pass){checks++;ok&=pass;Debug.Log("CLOUD40_CHECK "+s+"="+pass);}
 Texture2D Read(RenderTexture rt){
   var old=RenderTexture.active;var t=new Texture2D(rt.width,rt.height,TextureFormat.RGBA32,false,true);
   try{RenderTexture.active=rt;t.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);t.Apply();return t;}finally{RenderTexture.active=old;}
 }
 float[] Map(RenderTexture rt,string label){
   var t=Read(rt);var values=t.GetPixels().Select(c=>c.r).ToArray();
   File.WriteAllBytes(Path.Combine(directory,label+".png"),t.EncodeToPNG());
   Destroy(t);float avg=values.Average(),sd=Mathf.Sqrt(values.Select(v=>(v-avg)*(v-avg)).Average());
   Debug.Log($"CLOUD40_MAP {label} width={rt.width} min={values.Min():F4} max={values.Max():F4} mean={avg:F4} std={sd:F4}");return values;
 }
 float Project(Light light,RenderTexture actual,Material m){
   var data=light.GetUniversalAdditionalLightData();var old=Read(actual);
   float worst=0;var before=RenderTexture.active;var target=RenderTexture.GetTemporary(1,1,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
   try{
    for(int k=0;k<9;k++){
     float u=(k%3+.77f)/3.64f,v=(k/3+.71f)/3.57f;
     Vector3 local=new Vector3(data.lightCookieOffset.x+(u-.5f)*data.lightCookieSize.x,data.lightCookieOffset.y+(v-.5f)*data.lightCookieSize.y,0);
     Vector3 world=light.transform.TransformPoint(local),dir=-light.transform.forward;
     Vector3 deeper=light.transform.InverseTransformPoint(world-dir*47);
     T("same sunshine column "+k,Vector2.Distance(new Vector2(local.x,local.y),new Vector2(deeper.x,deeper.y))<.004f);
     m.SetVector("_CloudCookieCenter40",world);m.SetVector("_CloudCookieX40",Vector3.zero);m.SetVector("_CloudCookieY40",Vector3.zero);m.SetVector("_CloudCookieDir40",dir);
     Graphics.Blit(Texture2D.whiteTexture,target,m,0);
     var direct=Read(target);float expected=direct.GetPixel(0,0).r,got=old.GetPixelBilinear(u,v).r,flipped=old.GetPixelBilinear(u,1-v).r;Destroy(direct);
     float err=Mathf.Abs(got-expected);worst=Mathf.Max(worst,err);
     Debug.Log($"CLOUD40_POINT {k} world={world} uv=({u:F4},{v:F4}) actual={got:F4} direct={expected:F4} flipped={flipped:F4} err={err:F4}");
    }
   }finally{Destroy(old);RenderTexture.active=before;RenderTexture.ReleaseTemporary(target);}
   return worst;
 }
 // Exercise the actual URP/Lit Forward pass, not just a standalone texture.
 // The test receiver is temporary, raised above the existing landscape and
 // removed before continuing; no scene or save receives it.
 Vector3 VisibleReceiver(Home3DEnvironmentController env,Light sun,RenderTexture cookie){
   var cam=GetComponent<Camera>();var oldPos=transform.position;var oldRot=transform.rotation;bool oldOrtho=cam.orthographic;float oldSize=cam.orthographicSize;
   var oldTarget=cam.targetTexture;var oldActive=RenderTexture.active;var oldMask=cam.cullingMask;var data=cam.GetUniversalAdditionalCameraData();bool oldPost=data.renderPostProcessing;
   var box=GameObject.CreatePrimitive(PrimitiveType.Cube);box.name="AUDIT ONLY true standard directional cookie receiver";box.layer=30;box.transform.position=new Vector3(0,17,0);box.transform.localScale=new Vector3(6,.12f,6);
   var material=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=new Color(.56f,.56f,.56f)};material.SetFloat("_Smoothness",.08f);box.GetComponent<Renderer>().sharedMaterial=material;
   var rt=RenderTexture.GetTemporary(256,256,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
   float Render(Texture t,string label){
     sun.cookie=t;cam.Render();var tex=Read(rt);var all=tex.GetPixels(98,98,60,60);float mean=all.Select(c=>c.r*.2126f+c.g*.7152f+c.b*.0722f).Average();
     File.WriteAllBytes(Path.Combine(directory,label+".png"),tex.EncodeToPNG());Destroy(tex);return mean;
   }
   env.enabled=false;
   try{
     transform.SetPositionAndRotation(new Vector3(0,23,0),Quaternion.LookRotation(Vector3.down,Vector3.forward));
     cam.orthographic=true;cam.orthographicSize=3.3f;cam.cullingMask=1<<30;cam.targetTexture=rt;data.renderPostProcessing=false;
     float white=Render(Texture2D.whiteTexture,"receiver-white"),black=Render(Texture2D.blackTexture,"receiver-complete-shadow"),actual=Render(cookie,"receiver-actual-world-cloud");
     Debug.Log($"CLOUD40_VISIBLE_STANDARD white={white:F5} dark={black:F5} real={actual:F5} material={material.shader.name} actualRT={cookie.name}");
     return new Vector3(white,black,actual);
   }finally{
     sun.cookie=cookie;cam.targetTexture=oldTarget;cam.cullingMask=oldMask;cam.orthographic=oldOrtho;cam.orthographicSize=oldSize;data.renderPostProcessing=oldPost;transform.SetPositionAndRotation(oldPos,oldRot);RenderTexture.active=oldActive;RenderTexture.ReleaseTemporary(rt);Destroy(box);Destroy(material);env.enabled=true;
   }
 }
 float[] Effective(RenderTexture rt,Light light){
  var tex=Read(rt);var data=light.GetUniversalAdditionalLightData();var values=new List<float>();
  try{for(int j=0;j<18;j++)for(int i=0;i<18;i++){
   var w=new Vector3(-80+i*9.3f,3f,-70+j*9.1f);var local=light.transform.InverseTransformPoint(w);
   float u=(local.x-data.lightCookieOffset.x)/data.lightCookieSize.x+.5f,v=(local.y-data.lightCookieOffset.y)/data.lightCookieSize.y+.5f;
   values.Add(tex.GetPixelBilinear(u,v).r);
  }return values.ToArray();}finally{Destroy(tex);}
 }
 IEnumerator Start(){
   Application.runInBackground=true;yield return null;yield return null;
   directory=HomeDomesticUse.AuditDirectory();
   var env=GetComponent<Home3DEnvironmentController>();var mover=GetComponent<Home3DFirstPersonController>();var mgr=GetComponent<Home3DInteractionManager>();mover.enabled=mgr.enabled=false;
   var sun=env.sun;var cookie=sun.cookie as RenderTexture;var shader=Resources.Load<Shader>("CloudCookie40");
   T("actual URP sky and directional light with dynamic RT",sun&&cookie&&cookie.IsCreated()&&cookie.width==256&&shader&&shader.isSupported&&RenderSettings.skybox&&RenderSettings.skybox.shader.name=="Home/ApricotSky");
   if(!ok){Application.Quit(1);yield break;}
   env.ReviewReference(1,0,12.5f);env.rate=0;yield return new WaitForSecondsRealtime(.75f);
   var clear=Map(cookie,"cloud-clear-initial");var clearWorld=Effective(cookie,sun);var material=new Material(shader);
   float priorField=Shader.GetGlobalFloat("_CloudBoundPrune43");Shader.SetGlobalFloat("_CloudBoundPrune43",0);
   float project=Project(sun,cookie,material);Shader.SetGlobalFloat("_CloudBoundPrune43",priorField);
   Destroy(material);
   var response=VisibleReceiver(env,sun,cookie);
   T("real standard URP/Lit receiver responds to actual sun cookie",response.x>response.y+.045f&&response.z>response.y+.018f&&response.z<response.x+.025f);
   T("inverse actual projected map vs independent world-column GPU probe",project<.12f);
   T("actual clear cloud contrast",clear.Max()-clear.Min()>.035f);
   env.rate=1;yield return new WaitForSecondsRealtime(8.2f);
   var moved=Map(cookie,"cloud-clear-after-wind");var movedWorld=Effective(cookie,sun);float rawDelta=moved.Zip(clear,(a,b)=>Mathf.Abs(a-b)).Average();float delta=movedWorld.Zip(clearWorld,(a,b)=>Mathf.Abs(a-b)).Average();Debug.Log($"COOKIE43_EFFECTIVE fixedWorldWindMean={delta:F5} rawRTWindMean={rawDelta:F5}");
   T("real shared wind moves effective fixed world cloud transmission",delta>.0025f);
   var directAfterWind=new Material(shader);Shader.SetGlobalFloat("_CloudBoundPrune43",0);float afterWindProjection=Project(sun,cookie,directAfterWind);Shader.SetGlobalFloat("_CloudBoundPrune43",priorField);Destroy(directAfterWind);
   T("advected live projection agrees with original direct 3D field after wind",afterWindProjection<.12f);Debug.Log($"COOKIE43_AFTER_WIND_PROJECTION worst={afterWindProjection:F5}");
   env.ReviewReference(1,6,14.5f);env.rate=0;yield return new WaitForSecondsRealtime(.75f);var rain=Map(cookie,"cloud-rain");
   T("rain and clear produce genuinely distinct transmission fields",rain.Zip(moved,(a,b)=>Mathf.Abs(a-b)).Average()>.025f);
   env.ReviewReference(3,7,13f);env.rate=0;yield return new WaitForSecondsRealtime(.75f);var snow=Map(cookie,"cloud-snow");
   T("cloud-snow projection remains in finite valid range",snow.Min()>.12f&&snow.Max()<=1f&&snow.Average()<.96f&&snow.Max()-snow.Min()>.007f);
   env.ReviewReference(1,0,22f);env.rate=0;yield return new WaitForSecondsRealtime(.75f);var night=Map(cookie,"cloud-moon");T("night map still usable",night.Min()>.12f&&night.Max()<=1);
   Debug.Log($"CLOUD40_RESULT pass={ok} checks={checks} actualRT=True receiverWhite={response.x:F4} receiverDark={response.y:F4} receiverActual={response.z:F4} sameWorldProjectionWorst={project:F5} windMeanAbs={delta:F5} clearMean={clear.Average():F4} rainMean={rain.Average():F4} snowMean={snow.Average():F4} moonMean={night.Average():F4}");
   Application.Quit(ok?0:1);
 }
}
