using System;
using System.IO;
using System.Linq;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Preferences are local to the application. No operating-system audio or
// display settings are changed. Unknown future schemas remain byte-identical.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public sealed class HomePreferences38:MonoBehaviour{
 [Serializable] public sealed class State{
  public int schema=1,quality=2,width=1920,height=1080;
  public bool present,resolutionChosen,fullscreen,ambientMuted;
  public float volume=1;
  public static bool Valid(State a)=>a!=null&&a.schema==1&&a.quality>=0&&a.quality<=3&&a.width>=960&&a.width<=3840&&a.height>=540&&a.height<=2160&&(!a.resolutionChosen||Mathf.Abs(a.width/(float)a.height-16f/9)<.5f)&&!float.IsNaN(a.volume)&&!float.IsInfinity(a.volume)&&a.volume>=0&&a.volume<=1;
 }
 public static bool MenuOpen{get;private set;}
 public static HomePreferences38 Instance{get;private set;}
 public State Current{get;private set;}
 public bool Ready{get;private set;}
 public bool Locked=>file!=null&&file.Locked;
 Home3DStateFile<State> file;Home3DEnvironmentController env;Home3DFirstPersonController player;Home3DInteractionManager manager;
 Font font;State draft;bool isolated,oldMenu;CursorLockMode oldLock;bool oldCursor;string feedback="";
 static readonly string[] qualities={"流畅","均衡","摄影","高精度"};
 static readonly Vector2Int[] choices={new(1280,720),new(1600,900),new(1920,1080),new(2560,1440)};
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]static void ResetSessionStatics(){MenuOpen=false;Instance=null;}
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Boot(){
  if(!Camera.main||!Camera.main.TryGetComponent<Home3DEnvironmentController>(out _))return;
  var a=Environment.GetCommandLineArgs();bool test=a.Contains("--preferences-audit38");
  if(!test&&a.Any(x=>x.StartsWith("--")))return;
  Camera.main.gameObject.AddComponent<HomePreferences38>();
 }
 IEnumerator Start(){
  yield return null;yield return null;
  Instance=this;isolated=Environment.GetCommandLineArgs().Contains("--preferences-audit38");
  env=GetComponent<Home3DEnvironmentController>();player=GetComponent<Home3DFirstPersonController>();manager=GetComponent<Home3DInteractionManager>();
  string root=isolated?HomeDomesticUse.AuditDirectory():Application.persistentDataPath;
  if(string.IsNullOrEmpty(root)){Debug.LogError("Preferences review requires an isolated directory");yield break;}
  Directory.CreateDirectory(root);file=new Home3DStateFile<State>(Path.Combine(root,"valley-preferences-v1.json"),State.Valid);Current=file.Read();
  if(Current.present)ApplyRuntime(Current,true);else Current=Live();
  Ready=true;
 }
 State Live()=>new State{present=true,quality=env.UserQuality38,ambientMuted=env.UserAmbientMute38,volume=AudioListener.volume,width=Mathf.Clamp(Screen.width,960,3840),height=Mathf.Clamp(Screen.height,540,2160),fullscreen=Screen.fullScreen};
 State Copy(State a)=>JsonUtility.FromJson<State>(JsonUtility.ToJson(a));
 Coroutine resolutionJob;
 IEnumerator SetWindow(int width,int height,bool full){
  var mode=full?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed;Screen.fullScreenMode=mode;yield return null;
  for(int i=0;i<3;i++){Screen.SetResolution(width,height,mode);yield return new WaitForSecondsRealtime(.32f);if(Screen.width==width&&Screen.height==height&&Screen.fullScreen==full)break;}
  bool matched=Screen.width==width&&Screen.height==height&&Screen.fullScreen==full;Debug.Log($"PREF38_WINDOW requested={width}x{height} full={full} actual={Screen.width}x{Screen.height} mode={Screen.fullScreenMode} matched={matched}");if(!matched)feedback="当前显示器未接受此分辨率，已保留设置供下次启动。";resolutionJob=null;
 }
 void ApplyRuntime(State a,bool resolution){
  env.SetUserQuality38(a.quality);env.SetUserAmbientMute38(a.ambientMuted);AudioListener.volume=a.volume;
      if(resolution&&a.resolutionChosen){if(resolutionJob!=null)StopCoroutine(resolutionJob);resolutionJob=StartCoroutine(SetWindow(a.width,a.height,a.fullscreen));}
 }
 public bool Apply(State a){
  if(!Ready||Locked)return false;
  a=Copy(a);a.present=true;
  if(!State.Valid(a)||!file.Write(a))return false;
  Current=a;ApplyRuntime(a,true);return true;
 }
 public void PersistHotkeys(){
  if(!Ready||Locked||MenuOpen)return;
  var a=Copy(Current);a.quality=env.UserQuality38;a.ambientMuted=env.UserAmbientMute38;a.volume=AudioListener.volume;
  if(file.Write(a))Current=a;
 }
 public bool Open(){
  if(!Ready||MenuOpen||!player||!manager||!manager.PreferencesSafe38)return false;
  draft=Copy(Current);draft.quality=env.UserQuality38;draft.ambientMuted=env.UserAmbientMute38;draft.volume=AudioListener.volume;
  if(!draft.resolutionChosen){draft.width=Screen.width;draft.height=Screen.height;draft.fullscreen=Screen.fullScreen;}
  oldMenu=player.menu;oldLock=Cursor.lockState;oldCursor=Cursor.visible;player.menu=true;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
  MenuOpen=true;feedback=Locked?"当前文件来自更新版本，原设置已保护。":"";return true;
 }
 public void Close(){
  if(!MenuOpen)return;MenuOpen=false;
  if(player){player.menu=oldMenu;player.SyncView();}Cursor.lockState=oldLock;Cursor.visible=oldCursor;
 }
 void Update(){
  if(!Ready||isolated)return;var k=Keyboard.current;if(k==null)return;
  if(k.f10Key.wasPressedThisFrame){if(MenuOpen)Close();else Open();}
  else if(MenuOpen&&k.escapeKey.wasPressedThisFrame)Close();
 }
 void OnGUI(){
  if(!Ready||isolated)return;
  if(!font)font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","SimHei"},18);
  GUIStyle Label(int size,TextAnchor anchor=TextAnchor.MiddleLeft)=>new GUIStyle(GUI.skin.label){font=font,fontSize=size,alignment=anchor,normal={textColor=new Color(.93f,.92f,.86f)}};
  if(!MenuOpen){GUI.Label(new Rect(Screen.width-126,16,108,28),"F10 设置",Label(14,TextAnchor.MiddleRight));return;}
  float w=Mathf.Min(580,Screen.width-40),h=420,x=(Screen.width-w)/2,y=(Screen.height-h)/2;
  GUI.color=new Color(.095f,.125f,.121f,.95f);GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
  GUI.color=new Color(.69f,.75f,.64f,.85f);GUI.DrawTexture(new Rect(x+24,y+17,w-48,1),Texture2D.whiteTexture);GUI.color=Color.white;
  GUI.Label(new Rect(x+26,y+28,w-52,40),"家园 · 显示与声音",Label(25));GUI.Label(new Rect(x+26,y+72,w-52,28),"选择适合你的画质，设置在本机保存。",Label(14));
  var button=new GUIStyle(GUI.skin.button){font=font,fontSize=15};
  GUI.Label(new Rect(x+26,y+117,100,28),"画质",Label(17));
  for(int i=0;i<qualities.Length;i++){float bw=(w-155)/4;GUI.color=draft.quality==i?new Color(.82f,.96f,.78f):Color.white;if(GUI.Button(new Rect(x+120+i*bw,y+118,bw-5,30),qualities[i],button))draft.quality=i;}GUI.color=Color.white;
  GUI.Label(new Rect(x+26,y+166,100,28),"分辨率",Label(17));string res=draft.width+" × "+draft.height;
  if(GUI.Button(new Rect(x+120,y+165,32,30),"‹",button)){int i=Array.FindIndex(choices,v=>v.x==draft.width&&v.y==draft.height);var v=choices[(i<0?choices.Length-1:(i+choices.Length-1)%choices.Length)];draft.width=v.x;draft.height=v.y;draft.resolutionChosen=true;}
  GUI.Label(new Rect(x+155,y+165,148,30),res,Label(16,TextAnchor.MiddleCenter));
  if(GUI.Button(new Rect(x+308,y+165,32,30),"›",button)){int i=Array.FindIndex(choices,v=>v.x==draft.width&&v.y==draft.height);var v=choices[(i+1)%choices.Length];draft.width=v.x;draft.height=v.y;draft.resolutionChosen=true;}
  if(GUI.Button(new Rect(x+w-132,y+165,104,30),draft.fullscreen?"全屏窗口":"窗口",button)){draft.fullscreen=!draft.fullscreen;draft.resolutionChosen=true;}
  GUI.Label(new Rect(x+26,y+216,100,28),"总音量",Label(17));
  draft.volume=GUI.HorizontalSlider(new Rect(x+122,y+229,w-222,22),draft.volume,0,1);
  GUI.Label(new Rect(x+w-89,y+216,60,30),Mathf.RoundToInt(draft.volume*100)+"%",Label(16,TextAnchor.MiddleRight));
  GUI.Label(new Rect(x+26,y+265,140,28),"环境声",Label(17));
  if(GUI.Button(new Rect(x+170,y+264,150,31),draft.ambientMuted?"关闭 · 风雨鸟鸣":"开启 · 风雨鸟鸣",button))draft.ambientMuted=!draft.ambientMuted;
  GUI.Label(new Rect(x+26,y+307,w-52,28),feedback,Label(13));
  if(GUI.Button(new Rect(x+w-248,y+h-58,100,34),"取消",button))Close();
  bool former=GUI.enabled;GUI.enabled=!Locked;
  if(GUI.Button(new Rect(x+w-133,y+h-58,105,34),"保存设置",button)){if(Apply(draft))Close();else feedback="暂时无法保存；原设置未覆盖。";}GUI.enabled=former;
 }
 void OnApplicationFocus(bool f){if(!f&&!isolated&&MenuOpen)Close();}
 void OnDestroy(){if(Instance==this){Close();Instance=null;}if(font)Destroy(font);}
}
