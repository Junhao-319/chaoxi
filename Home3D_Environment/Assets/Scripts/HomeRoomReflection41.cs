using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
// The URP runtime on the review machine did not complete the old asynchronous
// ReflectionProbe.RenderProbe requests. Capture six actual scene faces through
// the real URP camera, one face per frame, and bind the completed HDR cube to
// the native box-projected reflection probe. No sky plate or baked stock image.
public sealed class HomeRoomReflection41:IDisposable{
 static readonly string[] names={"bath","bedroom","study","dining","laundry","terrace","entry","living"};
 static readonly Vector3[] centers={new(-17.7f,4.20f,11.75f),new(-15.0f,4.22f,22.92f),new(-2.05f,4.22f,22.93f),new(7.75f,4.21f,23.0f),new(7.78f,4.15f,14.47f),new(7.80f,4.16f,8.82f),new(-5.15f,4.18f,7.55f),new(-5.15f,4.25f,12.95f)};
 static readonly Vector3[] sizes={new(8.2f,3.2f,10.9f),new(13.7f,3.4f,10.9f),new(10.9f,4.25f,10.9f),new(8.0f,3.25f,10.9f),new(8.0f,3.25f,5.5f),new(8.0f,3.35f,5.5f),new(16.6f,3.6f,3.0f),new(16.6f,4.1f,8.6f)};
 static readonly Vector3[] dirs={Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back};
 static readonly Vector3[] ups={Vector3.up,Vector3.up,Vector3.back,Vector3.forward,Vector3.up,Vector3.up};
 readonly ReflectionProbe original;readonly ReflectionProbe[] probes=new ReflectionProbe[names.Length];readonly RenderTexture[,] cubes=new RenderTexture[names.Length,2];
 readonly float[] captured=new float[names.Length];readonly Vector4[] states=new Vector4[names.Length];readonly int[] shown=new int[names.Length];
 readonly Camera capture;readonly MeshRenderer viewerAir;readonly RenderTexture face,raw;readonly Material filter;readonly float[] ready41=new float[8];int filterMip;
 int busy=-1,request=-1,nextFace,writeSlot;float since=-9;Vector4 captureState;bool supported;
 public HomeRoomReflection41(ReflectionProbe existing,Camera main,MeshRenderer air){
  original=existing;viewerAir=air;supported=(SystemInfo.copyTextureSupport&CopyTextureSupport.DifferentTypes)!=0&&SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf);
  if(!supported){Debug.LogWarning("R41 room capture unavailable; leave original realtime probe");return;}
  for(int i=0;i<probes.Length;i++){
   var p=i==7&&existing?existing:new GameObject("R41 reflection "+names[i]).AddComponent<ReflectionProbe>();
   p.name="R41 real room reflection "+names[i];p.transform.position=centers[i];p.size=sizes[i];p.center=Vector3.zero;p.boxProjection=true;p.mode=ReflectionProbeMode.Custom;p.resolution=128;
   p.nearClipPlane=.11f;p.farClipPlane=116f;p.blendDistance=.35f;p.importance=2;p.intensity=1;p.enabled=false;probes[i]=p;captured[i]=-1000;shown[i]=-1;
  }
  var shader=Resources.Load<Shader>("RoomProbeFilter41");if(!shader||!shader.isSupported){supported=false;Debug.LogError("R41 physically filtered room probes unsupported");return;}
  filter=new Material(shader){name="R41 actual GGX room prefilter"};
  var center4=new Vector4[8];var lo=new Vector4[8];var hi=new Vector4[8];for(int i=0;i<8;i++){center4[i]=centers[i];lo[i]=centers[i]-sizes[i]*.5f;hi[i]=centers[i]+sizes[i]*.5f;if(ReflectionProbe.defaultTexture)Shader.SetGlobalTexture("_RoomCube41_"+i,ReflectionProbe.defaultTexture);}
  Shader.SetGlobalVectorArray("_RoomCenter41",center4);Shader.SetGlobalVectorArray("_RoomBoxMin41",lo);Shader.SetGlobalVectorArray("_RoomBoxMax41",hi);Shader.SetGlobalFloatArray("_RoomReady41",ready41);Shader.SetGlobalFloat("_RoomReflectionUse41",1);
  raw=MakeCube("R41 source unfiltered actual six faces");
  capture=new GameObject("R41 hidden actual room cubemap camera"){hideFlags=HideFlags.HideAndDontSave}.AddComponent<Camera>();capture.enabled=false;
  capture.clearFlags=CameraClearFlags.Skybox;capture.allowHDR=true;capture.allowMSAA=false;capture.cullingMask=main.cullingMask;capture.fieldOfView=90;capture.aspect=1;capture.nearClipPlane=.11f;capture.farClipPlane=116;
  var data=capture.GetUniversalAdditionalCameraData();data.renderShadows=true;data.renderPostProcessing=false;data.requiresColorOption=CameraOverrideOption.Off;data.requiresDepthOption=CameraOverrideOption.Off;
  face=new RenderTexture(128,128,24,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear){name="R41 actual HDR cubemap face"};face.Create();capture.targetTexture=face;
  Debug.Log("R41_REFLECTION eight local box projected probes; true URP scene face per frame, HDR true GGX prefilter and local material binding");
 }
 public static int Zone(Vector3 p){
  if(p.x< -22||p.x>12.15f||p.z<5.85f||p.z>28.65f||p.y<2.59f||p.y>6.65f)return -1;
  if(p.z>=17.34f)return p.x< -7.835f?1:p.x<3.505f?2:3;
  if(p.x< -13.505f)return 0;
  if(p.x>3.505f)return p.z>11.67f?4:5;
  return p.z<9.1f?6:7;
 }
 RenderTexture Cube(int room,int index){
  if(cubes[room,index])return cubes[room,index];
  var c=MakeCube("R41 true HDR GGX "+names[room]+" "+index);cubes[room,index]=c;return c;
 }
 static RenderTexture MakeCube(string label){
  var c=new RenderTexture(128,128,0,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear){name=label,dimension=TextureDimension.Cube,useMipMap=true,autoGenerateMips=false,filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};
  if(!c.Create())throw new InvalidOperationException("actual cubemap allocation");return c;
 }
 void FilterMip(RenderTexture cube,int mip){
  float fraction=mip/7f,rough=(1.7f-Mathf.Sqrt(2.89f-2.8f*fraction))/1.4f;
  int width=Mathf.Max(1,128>>mip);var target=RenderTexture.GetTemporary(width,width,0,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear);var old=RenderTexture.active;
  try{
   filter.SetTexture("_RawRoom41",raw);filter.SetFloat("_RoomRough41",rough);
   for(int k=0;k<6;k++){filter.SetVector("_RoomFaceForward41",dirs[k]);filter.SetVector("_RoomFaceRight41",Vector3.Cross(ups[k],dirs[k]));filter.SetVector("_RoomFaceUp41",ups[k]);Graphics.Blit(Texture2D.whiteTexture,target,filter,0);Graphics.CopyTexture(target,0,0,cube,k,mip);}
  }finally{RenderTexture.active=old;RenderTexture.ReleaseTemporary(target);}

 }
 public bool ReadyFor(Vector3 eye,Vector4 climate){int z=Zone(eye);return z<0||shown[z]>=0&&(states[z]-climate).sqrMagnitude<.09f;}
 public void Tick(Vector3 eye,Vector4 climate,bool force){
  if(!supported||!capture)return;
  float now=Time.unscaledTime;int zone=Zone(eye);
  if(busy>=0){
   if((captureState-climate).sqrMagnitude>.16f){busy=-1;nextFace=0;return;}
   if(nextFace>=6){
    var completedCube=Cube(busy,writeSlot);
    if(filterMip<=7){FilterMip(completedCube,filterMip++);return;}
    var bound=probes[busy];bound.customBakedTexture=completedCube;bound.enabled=true;bound.intensity=1;shown[busy]=writeSlot;captured[busy]=now;states[busy]=captureState;
    Shader.SetGlobalTexture("_RoomCube41_"+busy,completedCube);ready41[busy]=1;Shader.SetGlobalFloatArray("_RoomReady41",ready41);
    Debug.Log($"R41_REFLECTION_READY room={names[busy]} actualFaces=6 cube={completedCube.dimension} GGXMips={completedCube.mipmapCount} frame={Time.frameCount}");busy=-1;return;
   }
   // A cubemap is scene-space radiance; the player's screen-space depth
   // overlay must not be projected onto an unrelated capture camera.
   var probe=probes[busy];var old=RenderTexture.active;bool was=viewerAir&&viewerAir.enabled,oldProbe=probe.enabled;float wasReflection=Shader.GetGlobalFloat("_RoomReflectionUse41");
   try{
    if(viewerAir)viewerAir.enabled=false;probe.enabled=false;Shader.SetGlobalFloat("_RoomReflectionUse41",0);
    capture.transform.SetPositionAndRotation(centers[busy],Quaternion.LookRotation(dirs[nextFace],ups[nextFace]));
    capture.Render();Graphics.CopyTexture(face,0,0,raw,nextFace,0);Graphics.CopyTexture(face,0,0,Cube(busy,writeSlot),nextFace,0);
   }catch(Exception e){Debug.LogError("R41 actual cubemap render "+e);busy=-1;supported=false;return;}
   finally{RenderTexture.active=old;if(viewerAir)viewerAir.enabled=was;probe.enabled=oldProbe;Shader.SetGlobalFloat("_RoomReflectionUse41",wasReflection);}
   nextFace++;
   if(nextFace==6){raw.GenerateMips();filterMip=1;}return;
  }
  if(zone<0){request=-1;return;}
  if(request!=zone){request=zone;since=now;}
  float change=(states[zone]-climate).sqrMagnitude;bool delta=change>.027f;
  bool due=shown[zone]<0||now-captured[zone]>40||((force||delta)&&now-captured[zone]>12)||(change>.09f&&now-captured[zone]>1.1f);
  if(!due||now-since<.48f)return;
  busy=zone;nextFace=0;writeSlot=shown[zone]==0?1:0;captureState=climate;
 }
 public void Dispose(){
  Shader.SetGlobalFloat("_RoomReflectionUse41",0);if(filter)UnityEngine.Object.Destroy(filter);if(raw){raw.Release();UnityEngine.Object.Destroy(raw);}
  if(capture){capture.targetTexture=null;UnityEngine.Object.Destroy(capture.gameObject);}if(face){face.Release();UnityEngine.Object.Destroy(face);}
  for(int i=0;i<probes.Length;i++){
   if(probes[i]){probes[i].customBakedTexture=null;if(probes[i]!=original)UnityEngine.Object.Destroy(probes[i].gameObject);}
   for(int k=0;k<2;k++)if(cubes[i,k]){cubes[i,k].Release();UnityEngine.Object.Destroy(cubes[i,k]);}
  }
 }
}
