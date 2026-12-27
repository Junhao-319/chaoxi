using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
// Runtime-only verification of the actual built material, silhouette,
// measured joinery and local room reflection captures. No user save is used.
public sealed class HomeInteriorAudit41:MonoBehaviour{
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Boot(){if(Environment.GetCommandLineArgs().Contains("--interior-audit41")&&Camera.main)Camera.main.gameObject.AddComponent<HomeInteriorAudit41>();}
 bool ok=true;int checks;string directory;
 void T(string s,bool pass){checks++;ok&=pass;Debug.Log("INTERIOR41_CHECK "+s+"="+pass);}
 Texture2D Read(RenderTexture rt){
  var old=RenderTexture.active;var t=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false,true);
  try{RenderTexture.active=rt;t.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);t.Apply();return t;}finally{RenderTexture.active=old;}
 }
 Color[] Frame(Camera cam,string label){
  var rt=RenderTexture.GetTemporary(960,540,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);var old=cam.targetTexture;var active=RenderTexture.active;
  try{cam.targetTexture=rt;cam.Render();var tex=Read(rt);var colors=tex.GetPixels();File.WriteAllBytes(Path.Combine(directory,label+".png"),tex.EncodeToPNG());Destroy(tex);return colors;}
  finally{cam.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);}
 }
 float Probe(ReflectionProbe p,string name){
  var target=p.texture as RenderTexture;if(!target||target.dimension!=TextureDimension.Cube)return -1;
  var old=RenderTexture.active;var values=new List<float>();
  try{
   foreach(var face in new[]{CubemapFace.PositiveX,CubemapFace.NegativeX,CubemapFace.PositiveZ,CubemapFace.NegativeZ}){
    Graphics.SetRenderTarget(target,0,face);
    var tex=new Texture2D(target.width,target.height,TextureFormat.RGB24,false,true);tex.ReadPixels(new Rect(0,0,target.width,target.height),0,0);tex.Apply();
    var all=tex.GetPixels();float mean=all.Select(c=>c.r*.2126f+c.g*.7152f+c.b*.0722f).Average();values.Add(mean);
    File.WriteAllBytes(Path.Combine(directory,name+"-"+face+".png"),tex.EncodeToPNG());Destroy(tex);
   }
  }finally{RenderTexture.active=old;}
  Debug.Log($"INTERIOR41_PROBE {name} actualFaces={values.Count} means={string.Join(",",values.Select(x=>x.ToString("F4")))} box={p.size}");
  return values.Max()-values.Min();
 }
 IEnumerator Start(){
  Application.runInBackground=true;yield return null;yield return null;directory=HomeDomesticUse.AuditDirectory();
  var env=GetComponent<Home3DEnvironmentController>();var mgr=GetComponent<Home3DInteractionManager>();var mover=GetComponent<Home3DFirstPersonController>();var cam=GetComponent<Camera>();mgr.enabled=mover.enabled=false;
  var renderers=FindObjectsByType<MeshRenderer>();var mats=renderers.SelectMany(r=>r.sharedMaterials).Where(m=>m&&m.name.StartsWith("R41 tactile")).Distinct().ToArray();
  var count=mats.Select(x=>x.GetTexture("_DetailNormalMap")).Where(t=>t&&t.name.StartsWith("R41 tangent micro normal")).Distinct().Count();
  T("actual Player native detail normal textures for all six finish classes",count==6&&mats.Length>=30&&mats.All(m=>(m.shader.name=="Universal Render Pipeline/Lit"||m.shader.name=="Home/RoomRadiance41")&&m.IsKeywordEnabled("_DETAIL_MULX2")&&m.GetTexture("_DetailNormalMap")&&m.GetTexture("_DetailNormalMap").width==256));
  T("actual local physical reflection material applied across real furniture",mats.Count(m=>m.shader.name=="Home/RoomRadiance41")>=12);
  var trim=renderers.Where(r=>r.name=="R41 fitted inward wainscot beading").ToArray();var welt=renderers.Where(r=>r.name=="R41 measured sofa welt").ToArray();
  T("actual fitted wall beads and measured sofa seams, no new colliders",trim.Length>=1&&welt.Length>=2&&trim.Concat(welt).All(r=>r.GetComponent<MeshFilter>()&&r.GetComponent<MeshFilter>().sharedMesh.vertexCount>20&&r.GetComponentsInChildren<Collider>().Length==0));
  var contact=renderers.FirstOrDefault(r=>r.sharedMaterial&&r.sharedMaterial.name=="R41 real measured current-floor contact");
  T("actual Player current-geometry floor contact texture",contact&&contact.sharedMaterial.GetTexture("_Visibility")&&contact.sharedMaterial.GetTexture("_Visibility").width==1792);
  Debug.Log($"INTERIOR41_ACTUAL materials={mats.Length} textures={count} wallMeshGroups={trim.Length} weltMeshGroups={welt.Length}");
  env.ReviewReference(1,0,12.5f);env.rate=0;env.SettleRoom(true);
  transform.SetPositionAndRotation(new Vector3(-4.64f,3.96f,22.08f),Quaternion.LookRotation(new Vector3(-4.59f,3.48f,22.65f)-new Vector3(-4.64f,3.96f,22.08f)));cam.fieldOfView=42;yield return new WaitForSecondsRealtime(1.2f);
  // Same camera, same frame state. Switching just the actual material detail
  // feature verifies that the real Player retained its native Lit shader path.
  env.enabled=false;Color[] detail=Frame(cam,"detail-original-real");foreach(var m in mats)m.DisableKeyword("_DETAIL_MULX2");
  Color[] flat=Frame(cam,"detail-variant-disabled-for-test");foreach(var m in mats)m.EnableKeyword("_DETAIL_MULX2");env.enabled=true;
  float change=flat.Zip(detail,(a,b)=>(Mathf.Abs(a.r-b.r)+Mathf.Abs(a.g-b.g)+Mathf.Abs(a.b-b.b))/3).Average();
  T("native Lit microstructure affects actual same-camera render",change>.00075f);
  Debug.Log($"INTERIOR41_NATIVE_DETAIL_MEAN_ABS={change:F6}");
  string[] names={"bath","bedroom","study","dining","laundry","terrace","entry","living"};
  Vector3[] eyes={new(-17.7f,4.1f,11.75f),new(-14.5f,4.12f,22.9f),new(-3.5f,4.1f,20.17f),new(4.8f,4.13f,21.65f),new(6.18f,4.16f,13.51f),new(7.8f,4.05f,8.82f),new(-5.82f,4.19f,8.1f),new(-10.7f,4.16f,9.17f)};
  int good=0;
  for(int i=0;i<names.Length;i++){
   transform.position=eyes[i];var p=FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Include).SingleOrDefault(q=>q.name=="R41 real room reflection "+names[i]);
   float end=Time.unscaledTime+9;while(p&&(!p.enabled||p.intensity<.8f||p.texture==null)&&Time.unscaledTime<end)yield return null;
   T("actual local room probe "+names[i],p&&p.enabled&&p.texture!=null&&p.boxProjection&&p.intensity>.8f&&p.resolution==128);
   if(p&&p.enabled&&p.texture){float spread=Probe(p,names[i]);T("real rendered scene cubemap face contrast "+names[i],spread>.004f);if(spread>.004f)good++;}
  }
  var living=FindObjectsByType<ReflectionProbe>().SingleOrDefault(p=>p.name=="R41 real room reflection living");
  if(living&&living.enabled){
   var sphere=GameObject.CreatePrimitive(PrimitiveType.Sphere);sphere.name="AUDIT ONLY native PBR room receiver";sphere.transform.position=new Vector3(-7.4f,3.78f,11.4f);sphere.transform.localScale=Vector3.one*.46f;
   var metal=new Material(Resources.Load<Shader>("RoomRadiance41")){color=new Color(.91f,.91f,.91f)};metal.SetFloat("_Metallic",1);metal.SetFloat("_Smoothness",.88f);var renderer=sphere.GetComponent<Renderer>();renderer.sharedMaterial=metal;renderer.reflectionProbeUsage=ReflectionProbeUsage.BlendProbes;
   transform.SetPositionAndRotation(sphere.transform.position+new Vector3(-.75f,.19f,.41f),Quaternion.LookRotation(new Vector3(.75f,-.19f,-.41f)));cam.fieldOfView=40;
   yield return null;var attached=new List<ReflectionProbeBlendInfo>();renderer.GetClosestReflectionProbes(attached);
   T("metallic room receiver selects actual room probe",attached.Any(a=>a.probe==living&&a.weight>.1f));
   var pipeline=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;Debug.Log($"INTERIOR41_PIPELINE realtime={QualitySettings.realtimeReflectionProbes} actual={pipeline?.name} blend={pipeline?.reflectionProbeBlending} atlas={pipeline?.reflectionProbeAtlas} texture={living.texture?.name} atlasGlobal={Shader.GetGlobalTexture("urp_ReflProbes_Atlas")!=null}");
   env.enabled=false;yield return null;Shader.SetGlobalFloat("_RoomReflectionUse41",1);var actual=Frame(cam,"native-room-reflection-real");Shader.SetGlobalFloat("_RoomReflectionUse41",0);var absent=Frame(cam,"native-room-reflection-disabled-for-test");Shader.SetGlobalFloat("_RoomReflectionUse41",1);env.enabled=true;
   float m=0;int n=0;for(int j=150;j<390;j++)for(int i=360;i<600;i++){int k=j*960+i;m+=(Mathf.Abs(actual[k].r-absent[k].r)+Mathf.Abs(actual[k].g-absent[k].g)+Mathf.Abs(actual[k].b-absent[k].b))/3;n++;}m/=n;
   T("actual PBR sphere render changes when real room radiance is disabled",m>.003f);Debug.Log($"INTERIOR41_NATIVE_REFLECTION_MEAN_ABS={m:F6} selected={string.Join(",",attached.Select(x=>x.probe.name+":"+x.weight.ToString("F2")))}");
   Destroy(sphere);Destroy(metal);
  }else T("native actual local reflection receiver available",false);
  Debug.Log($"INTERIOR41_RESULT pass={ok} checks={checks} realCubes={good} actualNativeMaterials={mats.Length} detailMeanAbs={change:F6}");
  Application.Quit(ok?0:1);
 }
}
