using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using System;
using System.IO;
using System.Linq;

// Actual local devices and activities, with schema-protected persistent state.
public sealed class HomeDomesticUse:MonoBehaviour{
 [Serializable] public class State{
   public int schema=1,tv,radio,page;
   public string[] notes={"今天把窗边的花浇了一遍。","这一页留给下次晨雾。","想试着用园里的红莓做一份点心。",""};
   public static bool Valid(State s)=>s!=null&&s.schema==1&&s.tv>=0&&s.tv<3&&s.radio>=0&&s.radio<4&&s.page>=0&&s.page<4&&s.notes!=null&&s.notes.Length==4&&s.notes.All(x=>x!=null&&x.Length<=600);
 }
 public Renderer television,deskMonitor,radioIndicator,mealSurface;public Transform radio;public ParticleSystem cookingSteam;public GameObject ingredientCup,servedJar;
 public Vector3 deskEye,deskLook;
 Camera playerEye,feedCamera;RenderTexture feedImage;Texture2D monitorImage;MaterialPropertyBlock tvBlock,deskBlock,radioBlock;
 AudioSource speaker;AudioClip[] loops=new AudioClip[3];Home3DStateFile<State> file;State state;
 Home3DFirstPersonController player;Home3DHarvest harvest;float nextCapture;int recipeVisual=-1;readonly Plane[] planes=new Plane[6];
 public bool DeskActive{get;private set;}public int CaptureCount{get;private set;}
 public float CurrentSoundRms(){if(!speaker||!speaker.clip)return 0;var block=new float[1024];speaker.clip.GetData(block,11025);float sum=0;foreach(float x in block)sum+=x*x;return Mathf.Sqrt(sum/block.Length);}
 public State Current=>state;public bool SoundPlaying=>speaker&&speaker.isPlaying;public bool Ready=>television&&deskMonitor&&radio&&mealSurface&&cookingSteam&&ingredientCup&&servedJar;
 bool hiddenReview;HomeDeskCanvas paperUI;public bool ActualPaper=>paperUI&&paperUI.Visible;public string ActualWriting=>paperUI?paperUI.Written:"";
 Pose previous;float oldFov;CursorLockMode oldLock;bool oldVisible;string draft="",status="";
 public static string AuditDirectory(){
   var a=Environment.GetCommandLineArgs();if(!a.Contains("--domestic-audit")&&!a.Contains("--laundry-audit")&&!a.Contains("--living-audit"))return null;
   string take=a.LastOrDefault(x=>x.StartsWith("take-"));if(string.IsNullOrEmpty(take)||take.IndexOfAny(Path.GetInvalidFileNameChars())>=0||take.Contains(".."))throw new IOException("Invalid domestic review name");
   string root=Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Application.dataPath),"..","..","Recordings",take));Directory.CreateDirectory(root);return root;
 }
 void Start(){
   playerEye=GetComponent<Camera>();player=GetComponent<Home3DFirstPersonController>();harvest=GetComponent<Home3DHarvest>();
   if(!Ready){enabled=false;return;}
   var args=Environment.GetCommandLineArgs();var audit=AuditDirectory();hiddenReview=args.Contains("--domestic-audit")||args.Contains("--living-audit");bool temporary=args.Any(x=>x=="--home3d-self-check"||x=="--walk-audit"||x=="--estate-audit"||x=="--estate-follow-audit");
   string path=audit!=null?Path.Combine(audit,"room-state.json"):Path.Combine(Application.persistentDataPath,temporary?"domestic-check-"+Guid.NewGuid().ToString("N")+".json":"valley-domestic-v1.json");
   file=new Home3DStateFile<State>(path,State.Valid);state=file.Read();if(temporary&&args.Contains("--domestic-active-performance")){state.tv=1;state.radio=1;Debug.Log("DOMESTIC_ACTIVE_PERF powered tv and spatial radio in isolated review only");}tvBlock=new MaterialPropertyBlock();deskBlock=new MaterialPropertyBlock();radioBlock=new MaterialPropertyBlock();
   speaker=radio.gameObject.AddComponent<AudioSource>();speaker.spatialBlend=1;speaker.minDistance=.75f;speaker.maxDistance=7.5f;speaker.rolloffMode=AudioRolloffMode.Linear;speaker.loop=true;speaker.playOnAwake=false;speaker.volume=.16f;
   DrawTV();DrawDesk();DrawRadio();
 }
 bool Change(Action<State> update){if(file==null||file.Locked)return false;var old=JsonUtility.ToJson(state);update(state);if(file.Write(state))return true;state=JsonUtility.FromJson<State>(old);return false;}
 public string Activate(Home3DInteractable target){if(!target||!Ready)return "家里的这个设备还没有接好";switch(target.action){
   case Home3DInteractable.Kind.Television:return CycleTV();
   case Home3DInteractable.Kind.Sound:return CycleRadio();
   case Home3DInteractable.Kind.Desk:OpenDesk();return "桌面日记可以翻页和记录";
   case Home3DInteractable.Kind.Cook:return harvest.CookAction();
   default:return "";}}
 public string CycleTV(){if(!Change(s=>s.tv=(s.tv+1)%3))return "电视设置存档已保护，未覆盖";DrawTV();return new[]{"电视已关闭","打开电视 · 庭院实时景色","打开电视 · 山谷实时景色"}[state.tv];}
 public string CycleRadio(){if(!Change(s=>s.radio=(s.radio+1)%4))return "音响设置存档已保护，未覆盖";DrawRadio();return new[]{"音响已关闭","音响 · 溪流声","音响 · 细雨声","音响 · 林间风声"}[state.radio];}
 void DrawTV(){television.GetPropertyBlock(tvBlock);tvBlock.SetFloat("_On",state.tv>0?1:0);if(feedImage)tvBlock.SetTexture("_Image",feedImage);television.SetPropertyBlock(tvBlock);nextCapture=0;}
 void LateUpdate(){
   if(state==null)return;UpdateRecipe();
   if(DeskActive&&(Keyboard.current?.escapeKey.wasPressedThisFrame==true||(!hiddenReview&&!Application.isFocused))){CloseDesk(true);return;}
   if(state.tv==0||Time.unscaledTime<nextCapture||!playerEye||playerEye.orthographic||television.bounds.SqrDistance(playerEye.transform.position)>95)return;
   GeometryUtility.CalculateFrustumPlanes(playerEye,planes);if(!GeometryUtility.TestPlanesAABB(planes,television.bounds))return;
   RenderFeed();nextCapture=Time.unscaledTime+.85f;
 }
 public void RenderFeed(){
   if(state==null||state.tv==0)return;
   if(!feedCamera){feedCamera=new GameObject("Actual scenic television camera"){hideFlags=HideFlags.HideAndDontSave}.AddComponent<Camera>();feedCamera.enabled=false;feedImage=new RenderTexture(512,288,24,RenderTextureFormat.DefaultHDR){filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};}
   feedCamera.CopyFrom(playerEye);feedCamera.enabled=false;feedCamera.targetTexture=feedImage;feedCamera.allowMSAA=false;feedCamera.farClipPlane=state.tv==1?130:230;feedCamera.cullingMask&=~(1<<13);
   var data=feedCamera.GetUniversalAdditionalCameraData();data.renderShadows=false;data.renderPostProcessing=false;data.requiresColorOption=CameraOverrideOption.Off;data.requiresDepthOption=CameraOverrideOption.Off;
   feedCamera.transform.position=state.tv==1?new Vector3(7.1f,4.45f,-17.3f):new Vector3(-8.61f,12.53f,37.33f);
   feedCamera.transform.LookAt(state.tv==1?new Vector3(-4.8f,4.6f,4.1f):new Vector3(-22.61f,16.13f,101));feedCamera.fieldOfView=state.tv==1?55:54;
   feedCamera.Render();CaptureCount++;television.GetPropertyBlock(tvBlock);tvBlock.SetTexture("_Image",feedImage);tvBlock.SetFloat("_On",1);television.SetPropertyBlock(tvBlock);
 }
 AudioClip Ambient(int mode){
   const int hz=22050,seconds=4;var samples=new float[hz*seconds];var rng=new System.Random(842+mode*53);float slow=0,mid=0,fast=0;
   for(int i=0;i<samples.Length;i++){
      float white=(float)rng.NextDouble()*2-1;slow+=.0035f*(white-slow);mid+=.027f*(white-mid);fast+=.17f*(white-fast);float t=i/(float)hz;
      float noise=mode==0?(mid*.73f+(white-fast)*.09f+slow*.53f)*(.83f+.17f*Mathf.Sin(t*2.5f)):mode==1?(fast*.67f+(white-fast)*.16f)*(.94f+.06f*Mathf.Sin(t*3.1f)):slow*1.9f+mid*.22f;
      float edge=Mathf.Clamp01(Mathf.Min(i,samples.Length-1-i)/(hz*.075f));samples[i]=noise*Mathf.SmoothStep(0,1,edge)*.46f;
   }
   var clip=AudioClip.Create(new[]{"Original water ambience","Original rainfall ambience","Original woodland wind"}[mode],samples.Length,1,hz,false);clip.SetData(samples,0);return clip;
 }
 void DrawRadio(){
   if(!speaker)return;int mode=state.radio-1;
   if(mode<0)speaker.Stop();else{if(!loops[mode])loops[mode]=Ambient(mode);speaker.clip=loops[mode];speaker.Play();}
   if(radioIndicator){radioIndicator.GetPropertyBlock(radioBlock);radioBlock.SetColor("_EmissionColor",state.radio==0?Color.black:new Color(.18f,.75f,.34f));radioIndicator.SetPropertyBlock(radioBlock);}
 }
 void DrawDesk(){
   if(!monitorImage){monitorImage=new Texture2D(256,144,TextureFormat.RGB24,false){filterMode=FilterMode.Bilinear};}
   var pixels=new Color32[256*144];for(int y=0;y<144;y++)for(int x=0;x<256;x++){Color32 color=new Color32(22,34,42,255);if(x>14&&x<242&&y>14&&y<130)color=new Color32(213,212,193,255);if(x>27&&x<230&&y%13<2&&y>26&&y<113)color=new Color32(154,160,144,255);if(y>115&&y<126&&x>26&&x<230)color=new Color32(100,147,125,255);if(x>28+state.page*49&&x<68+state.page*49&&y>16&&y<23)color=new Color32(203,140,95,255);pixels[y*256+x]=color;}
   monitorImage.SetPixels32(pixels);monitorImage.Apply();deskMonitor.GetPropertyBlock(deskBlock);deskBlock.SetTexture("_Image",monitorImage);deskBlock.SetFloat("_On",DeskActive?1:0);deskMonitor.SetPropertyBlock(deskBlock);
 }
 public void OpenDesk(){
   if(DeskActive||state==null||!player)return;previous=new Pose(transform.position,transform.rotation);oldFov=playerEye.fieldOfView;oldLock=Cursor.lockState;oldVisible=Cursor.visible;DeskActive=true;player.menu=true;
   transform.position=deskEye;transform.LookAt(deskLook);playerEye.fieldOfView=48;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;draft=state.notes[state.page];status=file.Locked?"此存档版本暂不识别，原文已保护":"";DrawDesk();if(!paperUI)paperUI=gameObject.AddComponent<HomeDeskCanvas>();paperUI.Open(playerEye,draft,state.page,file.Locked,v=>draft=v,d=>SetPage(state.page+d),()=>CloseDesk(true));
 }
 internal bool AuditWriteDesk(string text){if(!DeskActive)return false;draft=text;if(paperUI)paperUI.Set(text,state.page,file.Locked);return SavePage(text);}
 public bool SavePage(string text){if(text==null||text.Length>600)return false;return Change(s=>s.notes[s.page]=text);}
 public bool SetPage(int p){if(p<0||p>3||!SavePage(draft)||!Change(s=>s.page=p))return false;draft=state.notes[p];if(paperUI)paperUI.Set(draft,p,file.Locked);DrawDesk();return true;}
 public void CloseDesk(bool save){
   if(!DeskActive)return;if(save&&!SavePage(draft))status="未覆盖原日记";DeskActive=false;if(paperUI)paperUI.Close();DrawDesk();transform.SetPositionAndRotation(previous.position,previous.rotation);playerEye.fieldOfView=oldFov;player.menu=false;player.SyncView();Cursor.lockState=oldLock;Cursor.visible=oldVisible;
 }
 public void Panel(Font font){
    if(!DeskActive||ActualPaper)return;float width=Mathf.Min(510,Screen.width*.46f),height=Mathf.Min(360,Screen.height*.64f);var rect=new Rect(Screen.width-width-35,Screen.height*.17f,width,height);
    GUI.color=new Color(.12f,.15f,.15f,.94f);GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=Color.white;
    var title=new GUIStyle(GUI.skin.label){font=font,fontSize=23};var body=new GUIStyle(GUI.skin.textArea){font=font,fontSize=17,wordWrap=true,padding=new RectOffset(12,12,12,12)};var button=new GUIStyle(GUI.skin.button){font=font,fontSize=16};
    GUI.Label(new Rect(rect.x+20,rect.y+15,width-40,36),$"窗边手帐 · 第 {state.page+1} 页 / 4",title);
    GUI.enabled=!file.Locked;draft=GUI.TextArea(new Rect(rect.x+20,rect.y+64,width-40,height-140),draft,600,body);
    if(GUI.Button(new Rect(rect.x+20,rect.yMax-57,92,35),"上一页",button)&&state.page>0)SetPage(state.page-1);
    if(GUI.Button(new Rect(rect.x+119,rect.yMax-57,92,35),"下一页",button)&&state.page<3)SetPage(state.page+1);
    if(GUI.Button(new Rect(rect.xMax-142,rect.yMax-57,122,35),"保存并合上",button))CloseDesk(true);
    GUI.enabled=true;if(status!="")GUI.Label(new Rect(rect.x+20,rect.yMax-88,width-40,27),status,new GUIStyle(GUI.skin.label){font=font,fontSize=14});
 }
 void UpdateRecipe(){
   if(!harvest||!mealSurface||!cookingSteam)return;harvest.TickKitchen();int stage=harvest.KitchenStage;if(stage==recipeVisual)return;recipeVisual=stage;ingredientCup.SetActive(stage==1);servedJar.SetActive(stage==0&&harvest.PreparedMeals>0);mealSurface.enabled=true;
   if(stage>=2)cookingSteam.Play();else cookingSteam.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
 }
 void OnApplicationFocus(bool focus){if(!focus&&DeskActive&&!hiddenReview)CloseDesk(true);}
 void OnDestroy(){if(Environment.GetCommandLineArgs().Contains("--domestic-active-performance"))Debug.Log($"DOMESTIC_ACTIVE_PERF_RESULT captures={CaptureCount} audioRms={CurrentSoundRms():F5}");if(DeskActive&&player)CloseDesk(true);if(feedCamera)Destroy(feedCamera.gameObject);if(feedImage){feedImage.Release();Destroy(feedImage);}if(monitorImage)Destroy(monitorImage);foreach(var clip in loops)if(clip)Destroy(clip);}
}
