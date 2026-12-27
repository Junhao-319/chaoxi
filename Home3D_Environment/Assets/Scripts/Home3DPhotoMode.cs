using UnityEngine;
using UnityEngine.InputSystem;
using System;
using System.IO;
using System.Collections;
using System.Linq;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public sealed class Home3DPhotoMode:MonoBehaviour{
 Camera eye;Home3DFirstPersonController player;Pose previous;float oldFov;bool oldMenu,oldCursor;
 CursorLockMode oldLock;float focal=35;string saved="";
 Volume optics;VolumeProfile opticsProfile;ColorAdjustments grade,baseGrade;DepthOfField dof;
 float ev,stop=5.6f,distance=4;Texture2D albumImage;string[] prints=Array.Empty<string>();int index;bool album;Transform albumMount;Material printStock;bool IsReview=>Environment.GetCommandLineArgs().Any(x=>x=="--living-audit"||x=="--domestic-audit");
 public bool AlbumOpen=>album;public int AlbumCount=>prints.Length;public string CurrentPrint=>album&&albumImage?prints[index]:"";
 string PhotoDir=>Path.Combine(HomeDomesticUse.AuditDirectory()??Application.persistentDataPath,"Photos");
 void StartOptics(){
   if(!optics){var node=new GameObject("Still camera optics");node.transform.SetParent(transform,false);var env=GetComponent<Home3DEnvironmentController>();
     if(env&&env.volume){node.layer=env.volume.gameObject.layer;env.volume.profile.TryGet<ColorAdjustments>(out baseGrade);}
     optics=node.AddComponent<Volume>();optics.isGlobal=true;optics.priority=1000;opticsProfile=ScriptableObject.CreateInstance<VolumeProfile>();optics.sharedProfile=opticsProfile;
     grade=opticsProfile.Add<ColorAdjustments>(false);dof=opticsProfile.Add<DepthOfField>(false);}
   optics.enabled=true;SetOptics(ev,stop,distance);
 }
 public void SetOptics(float exposure,float aperture,float focus){
   if(!Active||!optics)return;ev=Mathf.Clamp(exposure,-3,3);stop=Mathf.Clamp(aperture,1.4f,22);distance=Mathf.Clamp(focus,.25f,120);
   grade.postExposure.Override((baseGrade?baseGrade.postExposure.value:0)+ev);
   dof.mode.Override(DepthOfFieldMode.Bokeh);dof.aperture.Override(stop);dof.focusDistance.Override(distance);dof.focalLength.Override(focal);dof.bladeCount.Override(7);
 }
 void PresentPrint(){
    if(!albumMount){albumMount=new GameObject("Contact print in viewer").transform;albumMount.SetParent(transform,false);var g=GameObject.CreatePrimitive(PrimitiveType.Quad);g.transform.SetParent(albumMount,false);var col=g.GetComponent<Collider>();col.enabled=false;Destroy(col);printStock=new Material(Shader.Find("Universal Render Pipeline/Unlit"));g.GetComponent<Renderer>().sharedMaterial=printStock;}
    albumMount.gameObject.SetActive(album&&albumImage);if(!album||!albumImage)return;printStock.mainTexture=albumImage;float d=Mathf.Max(.68f,eye.nearClipPlane+.12f);
    float h=2*d*Mathf.Tan(eye.fieldOfView*.5f*Mathf.Deg2Rad)*.82f;float aspect=(float)albumImage.width/albumImage.height;
    if(aspect>eye.aspect)h*=eye.aspect/aspect;albumMount.localPosition=Vector3.forward*d;albumMount.localRotation=Quaternion.identity;albumMount.localScale=new Vector3(h*aspect,h,1);
 }
 public void Browse(int delta){if(!album||prints.Length==0)return;index=(index+delta+prints.Length)%prints.Length;
   if(albumImage){Destroy(albumImage);albumImage=null;}try{var f=new FileInfo(prints[index]);if(f.Length>64*1024*1024)return;
     var next=new Texture2D(2,2,TextureFormat.RGB24,false);if(next.LoadImage(File.ReadAllBytes(f.FullName),true))albumImage=next;else Destroy(next);
   }catch(IOException){saved="照片暂不可读，原图未改动";}PresentPrint();}
 public void ToggleAlbum(){
   if(!Active||CaptureBusy)return;album=!album;if(optics)optics.enabled=!album;if(albumMount)albumMount.gameObject.SetActive(false);if(albumImage){Destroy(albumImage);albumImage=null;}if(!album)return;
   prints=Directory.Exists(PhotoDir)?Directory.EnumerateFiles(PhotoDir,"Valley-*.png",SearchOption.TopDirectoryOnly).OrderByDescending(x=>x,StringComparer.Ordinal).ToArray():Array.Empty<string>();
   index=0;Browse(0);
 }
 public bool Active{get;private set;}public bool CaptureBusy{get;private set;}public string LastCapture{get;private set;}
 public static float VerticalFov(float mm)=>2*Mathf.Atan(20.25f/(2*Mathf.Clamp(mm,24,85)))*Mathf.Rad2Deg;
 public void Enter(){
    if(Active)return;eye=GetComponent<Camera>();player=GetComponent<Home3DFirstPersonController>();if(!eye||eye.orthographic||!player||player.menu)return;
    previous=new Pose(transform.position,transform.rotation);oldFov=eye.fieldOfView;oldMenu=player.menu;oldLock=Cursor.lockState;oldCursor=Cursor.visible;
    player.SyncView();player.menu=true;Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;Active=true;StartOptics();SetLens(35);
 }
 public void SetLens(float mm){if(!Active)return;focal=Mathf.Clamp(mm,24,85);eye.fieldOfView=VerticalFov(focal);if(dof)dof.focalLength.Override(focal);}
 public void Exit(){if(!Active)return;album=false;if(albumMount)albumMount.gameObject.SetActive(false);if(albumImage){Destroy(albumImage);albumImage=null;}if(optics)optics.enabled=false;Active=false;if(eye)eye.fieldOfView=oldFov;transform.SetPositionAndRotation(previous.position,previous.rotation);if(player){player.menu=oldMenu;player.SyncView();}Cursor.lockState=oldLock;Cursor.visible=oldCursor;}
 void Update(){
    var k=Keyboard.current;var m=Mouse.current;if(k==null)return;
    if(!Active){var p=GetComponent<Home3DFirstPersonController>();if(k.pKey.wasPressedThisFrame&&p&&p.enabled&&!p.menu&&Application.isFocused)Enter();return;}
    if(k.pKey.wasPressedThisFrame||(!Application.isFocused&&!IsReview)){Exit();return;}if(k.escapeKey.wasPressedThisFrame){if(album)ToggleAlbum();else Exit();return;}
    if(k.gKey.wasPressedThisFrame){ToggleAlbum();return;}if(album){if(k.leftArrowKey.wasPressedThisFrame)Browse(-1);if(k.rightArrowKey.wasPressedThisFrame)Browse(1);return;}if(m==null)return;
    if(k.qKey.wasPressedThisFrame||k.eKey.wasPressedThisFrame)SetOptics(ev+(k.eKey.wasPressedThisFrame?.3333f:-.3333f),stop,distance);
    if(k.zKey.wasPressedThisFrame||k.xKey.wasPressedThisFrame)SetOptics(ev,stop*(k.xKey.wasPressedThisFrame?1.4142f:.7071f),distance);
    if(k.fKey.wasPressedThisFrame&&Physics.Raycast(transform.position,transform.forward,out var hit,120,~0,QueryTriggerInteraction.Ignore))SetOptics(ev,stop,hit.distance);
    if(k.upArrowKey.isPressed||k.downArrowKey.isPressed)SetOptics(ev,stop,distance*Mathf.Exp((k.upArrowKey.isPressed?1:-1)*Mathf.Min(.05f,Time.deltaTime)*1.2f));
    player.Look(m.delta.ReadValue()*.068f);float scroll=m.scroll.ReadValue().y;if(Mathf.Abs(scroll)>.01f)SetLens(focal+Mathf.Clamp(scroll/120f,-4,4)*3.6f);
    if(k.leftBracketKey.wasPressedThisFrame)SetLens(35);if(k.rightBracketKey.wasPressedThisFrame)SetLens(85);
    if(!player.seated){float dt=Mathf.Min(.04f,Time.deltaTime);var motion=new Vector3(k.dKey.ReadValue()-k.aKey.ReadValue(),0,k.wKey.ReadValue()-k.sKey.ReadValue());
      player.EstateMoveWorld(Quaternion.Euler(0,transform.eulerAngles.y,0)*motion.normalized*1.65f*dt,dt);}
    if(k.enterKey.wasPressedThisFrame&&!CaptureBusy)SavePhoto();
 }
 public void SavePhoto(){
    if(!Active||CaptureBusy||album)return;string dir=PhotoDir;Directory.CreateDirectory(dir);
    var name=$"Valley-{DateTime.Now:yyyyMMdd-HHmmssfff}-{Guid.NewGuid().ToString("N").Substring(0,6)}.png";StartCoroutine(Capture(Path.Combine(dir,name)));
 }
 internal void AuditCapture(string path){if(!Active||CaptureBusy)return;var root=HomeDomesticUse.AuditDirectory();var full=Path.GetFullPath(path);if(root==null||!full.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)||File.Exists(full))throw new IOException("Audit image outside review directory");StartCoroutine(Capture(full));}
 IEnumerator Capture(string path){
    CaptureBusy=true;yield return new WaitForEndOfFrame();
    var rt=RenderTexture.GetTemporary(Screen.width,Screen.height,24);var tex=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);var target=eye.targetTexture;var prior=RenderTexture.active;
    try{
       eye.targetTexture=rt;eye.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);var pixels=tex.GetPixels32();int bright=0,min=765,max=0;
       for(int i=0;i<pixels.Length;i+=97){int value=pixels[i].r+pixels[i].g+pixels[i].b;if(value>35)bright++;min=Mathf.Min(min,value);max=Mathf.Max(max,value);}
       if(bright<100||max-min<30)throw new IOException("Rendered photo has no visible scene");
       File.WriteAllBytes(path,tex.EncodeToPNG());LastCapture=path;saved="已保存原始照片 · "+Path.GetFileName(path);
    }catch(Exception error){saved="照片保存失败，原件未改动";Debug.LogWarning(error);}
    finally{eye.targetTexture=target;RenderTexture.active=prior;Destroy(tex);RenderTexture.ReleaseTemporary(rt);CaptureBusy=false;}
 }
 public void Panel(Font font){
    if(!Active||CaptureBusy)return;var style=new GUIStyle(GUI.skin.label){font=font,fontSize=18,alignment=TextAnchor.MiddleCenter};
    if(album){var paper=new Rect(Screen.width*.08f,Screen.height*.055f,Screen.width*.84f,Screen.height*.89f);
      GUI.color=new Color(.105f,.12f,.126f,.985f);GUI.DrawTexture(paper,Texture2D.whiteTexture);GUI.color=Color.white;
      if(albumImage)GUI.DrawTexture(new Rect(paper.x+16,paper.y+14,paper.width-32,paper.height-74),albumImage,ScaleMode.ScaleToFit);
      GUI.Label(new Rect(paper.x+12,paper.yMax-57,paper.width-24,43),prints.Length==0?"谷间相册 · 暂无照片   G 返回":$"谷间相册   {index+1} / {prints.Length}    ← → 翻看   G 返回",style);return;}
    var r=new Rect(20,Screen.height-93,Screen.width-40,60);GUI.color=new Color(.09f,.12f,.13f,.78f);GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;
    GUI.Label(r,$"{focal:F0} mm   f/{stop:F1}   {ev:+0.0;-0.0;0} EV   对焦 {distance:F1} m\n滚轮变焦 · Q/E 曝光 · Z/X 光圈 · F 点对焦 · ↑↓ 焦距微调 · Enter 快门 · G 相册 · P 离开",style);
    if(saved!="")GUI.Label(new Rect(r.x,r.y-32,r.width,30),saved,style);
 }
 void OnApplicationFocus(bool focus){if(!focus&&!IsReview)Exit();}
 void OnDisable(){Exit();}
 void OnDestroy(){if(opticsProfile)Destroy(opticsProfile);if(printStock)Destroy(printStock);}
}
