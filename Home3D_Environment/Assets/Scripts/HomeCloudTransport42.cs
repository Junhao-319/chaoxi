using System;
using UnityEngine;
using UnityEngine.Rendering;
// Cache only the actual solar optical depth, never the visible 3D cloud shape.
// Density, view samples, Beer-Lambert integration and shadow-cookie shader
// remain the full R40 calculation. Wind is exact horizontal advection.
public sealed class HomeCloudTransport42:IDisposable{
 const int Near=192,NearH=40,Far=144,FarH=28;
 const float NearSpan=9000f,FarSpan=28800f;
 readonly ComputeShader shader;readonly int kernel;readonly Texture3D vapor;readonly Texture2D macro,region;readonly bool prune;
 readonly RenderTexture[] near=new RenderTexture[2],far=new RenderTexture[2];
 int active=-1,write=-1,nz,fz,frames,validFrames,dispatches,completed,lastDispatchFrame=-1;float lastStart=-10;bool disposed;
 Vector4 buildSky,buildAir,buildDrift,buildVolume,liveSky,liveAir,liveDrift,liveVolume;
 Vector3 buildDir,liveDir;Vector2 buildCenter,liveCenter;
 readonly bool enabled;bool wasValid,reported;
 public HomeCloudTransport42(Texture3D field,Texture2D macroSlice,Texture2D regionSlice,bool optimize){
  vapor=field;macro=macroSlice?macroSlice:Texture2D.blackTexture;region=regionSlice?regionSlice:Texture2D.blackTexture;prune=optimize;Shader.SetGlobalFloat("_CloudCacheUse42",0);Shader.SetGlobalFloat("_CloudCacheValid42",0);
  // The diagnostic flag disables only the cache and exercises the exact
  // direct R40 optical-depth implementation in the same built package.
  enabled=Array.IndexOf(Environment.GetCommandLineArgs(),"--cloud-cache42-off")<0&&SystemInfo.supportsComputeShaders&&SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RHalf);
  if(!enabled){Debug.Log("CACHE42 exact direct mode or compute unsupported");return;}
  shader=Resources.Load<ComputeShader>("CloudLightCache42");
  if(!shader){Debug.LogWarning("CACHE42 missing compute; exact direct fallback");return;}
  kernel=shader.FindKernel("CloudTau42");
  try{for(int k=0;k<2;k++){near[k]=Volume(Near,NearH,"Near true cloud tau "+k);far[k]=Volume(Far,FarH,"Far true cloud tau "+k);}}catch(Exception e){Debug.LogWarning("CACHE42 direct fallback "+e.Message);enabled=false;return;}
  Shader.SetGlobalFloat("_CloudCacheUse42",1);
 }
 static RenderTexture Volume(int w,int depth,string name){
  var r=new RenderTexture(w,w,0,RenderTextureFormat.RHalf,RenderTextureReadWrite.Linear){name=name,dimension=TextureDimension.Tex3D,volumeDepth=depth,enableRandomWrite=true,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear,useMipMap=false};
  if(!r.Create())throw new InvalidOperationException("Cloud optical cache RT creation failed");return r;
 }
 static Vector2 Shift(Vector4 oldDrift,Vector4 oldAir,Vector4 drift,Vector4 air,Vector4 vol)=>new Vector2(drift.x-oldDrift.x+.09f*(air.z-oldAir.z),drift.y-oldDrift.y+.075f*(air.w-oldAir.w))/Mathf.Max(1e-6f,vol.z);
 bool StateMatches(Vector4 a,Vector4 av,Vector3 ad,Vector4 b,Vector4 bv,Vector3 bd,float coverTol,float angleTol){
  return Mathf.Abs(a.z-b.z)<coverTol&&Mathf.Abs(av.x-bv.x)<24f&&Mathf.Abs(av.y-bv.y)<22f&&Mathf.Abs(av.w-bv.w)<.0006f&&Vector3.Angle(ad,bd)<angleTol*Mathf.Lerp(.40f,1f,Mathf.InverseLerp(.055f,.24f,Mathf.Abs(bd.y)));
 }
 public void Tick(Vector3 eye,Vector4 sky,Vector4 air,Vector4 drift,Vector4 vol,Vector3 direction){
  if(disposed||!enabled||!shader||!near[0]||!far[0])return;
  float t=Time.unscaledTime;
  bool valid=active>=0&&StateMatches(liveSky,liveVolume,liveDir,sky,vol,direction,.027f,1.22f);
  Vector2 offset=active<0?Vector2.zero:Shift(liveDrift,liveAir,drift,air,vol);
  if(active>=0&&(new Vector2(eye.x,eye.z)+offset-liveCenter).magnitude>1800)valid=false;
  frames++;if(valid)validFrames++;Shader.SetGlobalFloat("_CloudCacheValid42",valid?1:0);
  Shader.SetGlobalVector("_CloudCacheAdvect42",new Vector4(offset.x,offset.y,0,0));
  if(valid&&!wasValid&&!reported){Debug.Log("CACHE42 true optical-depth cache now valid");reported=true;}wasValid=valid;
  if(write>=0&&!StateMatches(buildSky,buildVolume,buildDir,sky,vol,direction,.041f,2.0f)){write=-1;lastStart=t-.37f;}
  bool refresh=active<0||!StateMatches(liveSky,liveVolume,liveDir,sky,vol,direction,.017f,.74f)||offset.magnitude>900;
  if(write<0&&refresh&&t-lastStart>.34f){
   write=1-(active<0?1:active);nz=fz=0;lastStart=t;buildSky=sky;buildAir=air;buildDrift=drift;buildVolume=vol;buildDir=direction;
   buildCenter=new Vector2(Mathf.Round(eye.x/64)*64,Mathf.Round(eye.z/64)*64);
   shader.SetTexture(kernel,"_VaporField",vapor);shader.SetTexture(kernel,"_CloudMacroSlice43",macro);shader.SetTexture(kernel,"_CloudRegionSlice43",region);shader.SetFloat("_CloudBoundPrune43",prune?1:0);shader.SetVector("_GardenSky",buildSky);shader.SetVector("_OrchardAir",buildAir);shader.SetVector("_SkyTravel31",buildDrift);shader.SetVector("_CloudVolume40",buildVolume);shader.SetVector("_CloudCacheDirection42",buildDir);
  }
  if(write<0||lastDispatchFrame==Time.frameCount)return;lastDispatchFrame=Time.frameCount;
  // Incrementally dispatch two layers per frame. No every-Nth-frame burst of
  // the complete 2M-voxel light volume, and the old valid volume stays live
  // until the new one is complete. Near and far use the same real density.
  if(nz<NearH){Dispatch(near[write],Near,NearH,nz,NearSpan);nz+=2;}
  else if(fz<FarH){Dispatch(far[write],Far,FarH,fz,FarSpan);fz+=2;}
  if(nz<NearH||fz<FarH)return;
  active=write;write=-1;completed++;liveSky=buildSky;liveAir=buildAir;liveDrift=buildDrift;liveVolume=buildVolume;liveDir=buildDir;liveCenter=buildCenter;
  Shader.SetGlobalTexture("_CloudTauNear42",near[active]);Shader.SetGlobalTexture("_CloudTauFar42",far[active]);Shader.SetGlobalVector("_CloudCacheExtent42",new Vector4(liveCenter.x,liveCenter.y,NearSpan,FarSpan));
  offset=Shift(liveDrift,liveAir,drift,air,vol);
  Shader.SetGlobalVector("_CloudCacheAdvect42",new Vector4(offset.x,offset.y,0,0));Shader.SetGlobalFloat("_CloudCacheValid42",StateMatches(liveSky,liveVolume,liveDir,sky,vol,direction,.027f,1.22f)?1:0);
 }
 void Dispatch(RenderTexture dst,int w,int depth,int z,float span){
  dispatches++;shader.SetTexture(kernel,"_CloudTauOut42",dst);shader.SetVector("_CacheExtent42",new Vector4(buildCenter.x,buildCenter.y,span,0));shader.SetVector("_CacheSize42",new Vector4(w,w,depth,z));shader.Dispatch(kernel,(w+7)/8,(w+7)/8,1);
 }
 public void Dispose(){
  Debug.Log($"CACHE42_RESULT frames={frames} validFrames={validFrames} actualCompletedVolumes={completed} incrementalDispatches={dispatches}");disposed=true;Shader.SetGlobalFloat("_CloudCacheValid42",0);foreach(var r in near)if(r){r.Release();UnityEngine.Object.Destroy(r);}foreach(var r in far)if(r){r.Release();UnityEngine.Object.Destroy(r);}
 }
}
