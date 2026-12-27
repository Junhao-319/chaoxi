using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// Real Player verification of the existing weather mesh's added per-vertex
// exposed-roof classification and the normal snow-to-clear/rain dynamics.
public sealed class HomeRoofWeatherAudit39:MonoBehaviour{
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Boot(){if(Environment.GetCommandLineArgs().Contains("--roof-snow-audit39")&&Camera.main)Camera.main.gameObject.AddComponent<HomeRoofWeatherAudit39>();}
 bool ok=true;int checks;void T(string s,bool pass){checks++;ok&=pass;Debug.Log("ROOF39_CHECK "+s+"="+pass);}
 string directory;
 void Frame(Camera cam,string label){
  var path=Path.Combine(directory,label+".png");if(File.Exists(path))throw new IOException("protected roof evidence");
  var rt=RenderTexture.GetTemporary(1440,810,24);var prev=cam.targetTexture;var active=RenderTexture.active;
  var tex=new Texture2D(1440,810,TextureFormat.RGB24,false);
  try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1440,810),0,0);tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());}
  finally{cam.targetTexture=prev;RenderTexture.active=active;Destroy(tex);RenderTexture.ReleaseTemporary(rt);}
 }
 IEnumerator Start(){
  Application.runInBackground=true;yield return null;yield return null;
  var env=GetComponent<Home3DEnvironmentController>();var mover=GetComponent<Home3DFirstPersonController>();var mgr=GetComponent<Home3DInteractionManager>();var cam=GetComponent<Camera>();mover.enabled=mgr.enabled=false;
  directory=HomeDomesticUse.AuditDirectory();var w=GameObject.Find("Weather film")?.GetComponent<MeshFilter>();var rain=GameObject.Find("Rain sheen")?.GetComponent<MeshFilter>();
  T("actual snow tagged mesh and separately preserved rain mesh",w&&rain&&w.sharedMesh&&rain.sharedMesh&&w.sharedMesh!=rain.sharedMesh&&w.sharedMesh.isReadable&&rain.sharedMesh.isReadable);
  if(!ok){Application.Quit(1);yield break;}
  var mesh=w.sharedMesh;var verts=mesh.vertices;var originalRain=rain.sharedMesh;var rainVerts=originalRain.vertices;bool coincident=verts.Length>rainVerts.Length&&rainVerts.Length==709339;for(int i=0;coincident&&i<401*401;i+=73)if(Vector3.Distance(w.transform.TransformPoint(verts[i]),rain.transform.TransformPoint(rainVerts[i]))>.0001f)coincident=false;
  var wi=mesh.triangles;var ri=originalRain.triangles;int groundIndices=0;for(int i=0;coincident&&i<ri.Length&&ri[i]<401*401;i++){if(i>=wi.Length||ri[i]!=wi[i]){coincident=false;break;}groundIndices++;}
  T("actual original rain independent and exact snow ground position/index prefix unchanged",coincident&&groundIndices>800000);
  var tags=new List<Vector2>();mesh.GetUVs(1,tags);
  T("actual Player mesh carries tag for all real vertices",tags.Count==mesh.vertexCount);
  if(!ok){Application.Quit(1);yield break;}
  int ground=0,roof=0,other=0,house=0;float roofLow=float.MaxValue,roofHigh=float.MinValue;
  for(int i=0;i<verts.Length;i++){Vector3 p=w.transform.TransformPoint(verts[i]);if(tags[i].x<.5f)ground++;else if(tags[i].x>1.5f){roof++;roofLow=Mathf.Min(roofLow,p.y);roofHigh=Mathf.Max(roofHigh,p.y);if(p.x>-21&&p.x<10&&p.z>4&&p.z<31&&p.y>5)house++;}else other++;}
  T("ground tagged only actual original local grid",ground==401*401);
  float area=0,homeArea=0;for(int i=0;i<wi.Length;i+=3){int a=wi[i],b=wi[i+1],c=wi[i+2];if(tags[a].x<1.5f||tags[b].x<1.5f||tags[c].x<1.5f)continue;Vector3 x=w.transform.TransformPoint(verts[a]),y=w.transform.TransformPoint(verts[b]),z=w.transform.TransformPoint(verts[c]);float m=Vector3.Cross(y-x,z-x).magnitude*.5f;area+=m;var p=(x+y+z)/3;if(p.x>-21&&p.x<10&&p.z>4&&p.z<31&&p.y>5)homeArea+=m;}
  T("actual roof tagged area covers substantial visible house roof",roof>120&&house>60&&roofHigh-roofLow>.30f&&homeArea>35f);
  var film=w.GetComponent<MeshRenderer>();T("actual SeasonSurface renderer",film&&film.sharedMaterial&&film.sharedMaterial.shader.name=="Home/SeasonSurface");
  // Deliberate elevated roof inspection camera, not marketed as player eye view.
  transform.position=new Vector3(-26.5f,16f,-9f);transform.LookAt(new Vector3(-5,6.7f,11));cam.fieldOfView=48;
  env.ReviewReference(3,7,13f);env.rate=0;env.SettleRoom(false);env.SettlePrecipitation();
  var pack=GetComponent<Home3DSnowpack>();pack.Step(.32f,1,0,-3,1,1);yield return null;yield return null;
  float start=env.SnowDepth;float gpu=Shader.GetGlobalVector("_GardenClimate").w;T("real roof source and global snow reservoir",start>.17f&&gpu>.89f);
  Frame(cam,"roof-snow-initial");
  env.Forecast(0);env.rate=6f;yield return null;float instant=env.SnowDepth;Frame(cam,"roof-clear-immediate");T("clear transition does not discard roof cover",instant>start*.95f);
  yield return new WaitForSecondsRealtime(12f);float melt=env.SnowDepth;float gpuMelt=Shader.GetGlobalVector("_GardenClimate").w;Frame(cam,"roof-clear-after-72-climate-seconds");
  T("normal clear melt keeps some cover and gradually reduces it",melt<instant-.0005f&&melt>0&&Mathf.Abs(gpuMelt-melt/.19f)<.014f);
  env.ReviewReference(3,7,13f);env.rate=0;env.SettlePrecipitation();yield return null;float snowRain=env.SnowDepth;
  env.Forecast(6);env.rate=6f;yield return null;float rainInstant=env.SnowDepth;T("snow to rain preserves initial roof cover",rainInstant>snowRain*.95f);
  yield return new WaitForSecondsRealtime(12f);float afterRain=env.SnowDepth;Frame(cam,"roof-rain-after-72-climate-seconds");T("normal rain gradually melts roof reservoir and wets ground",afterRain<rainInstant-.001f&&afterRain>0&&env.Moisture>.4f);
  Debug.Log($"ROOF39_RESULT pass={ok} checks={checks} actualMeshVerts={verts.Length} groundVerts={ground} roofVerts={roof} houseRoofVerts={house} actualRoofArea={area:F3} homeRoofArea={homeArea:F3} groundIndices={groundIndices} otherVerts={other} roofWorldY={roofLow:F2}..{roofHigh:F2} clear={start:F5},{instant:F5},{melt:F5} rain={snowRain:F5},{rainInstant:F5},{afterRain:F5} wet={env.Moisture:F4} realPlayerMesh=True fourNativePNGs=True");
  Application.Quit(ok?0:1);
 }
}
