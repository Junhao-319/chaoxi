using UnityEngine;
using UnityEngine.InputSystem;
using System;
using System.Linq;
using System.Collections.Generic;
using Kind=Home3DInteractable.Kind;

// Manipulate real volumes: the same sewn book is taken off its shelf and returned;
// the observatory's brass barrel is mounted on a fork above the original tripod.
public sealed class HomeReadAndSky:MonoBehaviour{
 HomeLivingRoom house;Home3DFirstPersonController walker;Camera eye;Home3DEnvironmentController env;Font font;
 class Book{public string id;public Transform model,left,leaf;public TextMesh l,r;public Vector3 at;public Quaternion rotation;public int spread,mark;public float opening,turn;public int dir;public Transform home;public bool closing;}
 readonly Dictionary<Home3DInteractable,Book> books=new();Book held; bool scope; Transform axis,tube,ocular;Home3DInteractable scopeHit;float yaw=270,pitch=32,focus=1,zoom=5;
 Vector3 oldPos;Quaternion oldRot;float oldFov;bool oldMenu;List<GameObject> sky=new();List<Material> owned=new();Texture2D lunar;bool oldVisible;CursorLockMode oldLock;
 static readonly string[] titles={"窗下的铅笔线","没钉牢的木板","从袋底掏出的春天","谷口夜行手记","松影里的路标","码头的潮痕","第一场霜","桥栏上的刻度"};
 static readonly string[] pages={"外婆家的窗框上，\n有一条很浅的铅笔线。\n我踮起脚的时候，\n她偏说不能算。","后来我比门闩高了，\n她仍把铅笔放在窗台。\n笔尖朝里，\n免得滚到地上。","修门廊那天，\n我故意留了一块会响的板。\n雨还没开始，猫先知道\n是谁走到了屋檐下。","那块板响得很轻，\n像盖好一只茶罐。\n于是来人也轻手轻脚，\n把伞留在门边。","旧雨衣口袋里\n有一小把旱金莲种子。\n我把最大的一颗\n按进了墙脚的湿土。","没冒芽的那个早上，\n我差点把它挖出来。\n幸好先去烧了水。\n翌日，看见两枚小叶。","天色最深的时候，\n河面比天空先亮。\n不是月亮升起，\n是有人掀开船舱的帘。","我把这点灯光\n画在扉页右下角，\n旁边什么也不写。\n走错路时，翻开就好。"};
 public bool Active=>held!=null||scope;public bool Reading=>held!=null;public bool Scoping=>scope;public int Spread=>held==null?-1:held.spread;public int Mark=>held==null?-1:held.mark;public float Az=>yaw;public float El=>pitch;public float Focus=>focus;
 Material Mat(Color c,float s=.28f){var m=HomeLivingRoom.Finish(c,s);owned.Add(m);return m;}
 public void Setup(HomeLivingRoom h,Home3DInteractable[] all){house=h;walker=GetComponent<Home3DFirstPersonController>();eye=GetComponent<Camera>();env=GetComponent<Home3DEnvironmentController>();font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimSun","Arial"},48);
 foreach(var a in all.Where(x=>x.action==Kind.Book)){bool desk=a.prompt=="读日记";Register(a,desk?"book.porch":"book.valley",desk?new Vector3(-10.60f,3.425f,27.59f):new Vector3(-1.50f,3.62f,27.52f),desk?Quaternion.Euler(90,-8,0):Quaternion.Euler(0,7,86),desk);}
 scopeHit=all.FirstOrDefault(a=>a.action==Kind.Scope);if(scopeHit){axis=HomeLivingRoom.Node("Altazimuth fork",null);axis.position=scopeHit.transform.position+Vector3.up*.225f;tube=HomeLivingRoom.Node("Optical tube altitude trunnion",axis);
 var hits=scopeHit.transform.root.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name=="Brass"||r.name=="WarmWindowGlass");foreach(var r in hits.ToArray())r.transform.SetParent(tube,true);}}
 public void Register(Home3DInteractable a,string id,Vector3 position,Quaternion rotation,bool desk=false){if(!a||books.ContainsKey(a))return;var b=new Book{id=id};b.spread=(int)Mathf.Clamp(house.Get(id+".page"),0,3);b.mark=(int)Mathf.Clamp(house.Get(id+".mark",-1),-1,3);b.home=HomeLivingRoom.Node("Resting place · "+id,null);b.home.position=position;b.home.rotation=rotation;
 b.model=HomeLivingRoom.Node("Bound field volume",b.home);b.at=b.model.localPosition;b.rotation=b.model.localRotation;var cloth=Mat(desk?new Color(.33f,.17f,.16f):new Color(.18f,.32f,.27f));var paper=Mat(new Color(.91f,.84f,.68f));var gilt=Mat(new Color(.65f,.45f,.22f),.49f);
 var right=HomeLivingRoom.Node("Fixed back board",b.model);b.left=HomeLivingRoom.Node("Sewn front hinge",b.model);b.leaf=HomeLivingRoom.Node("Turning sheet",b.model);
 foreach(var side in new[]{-1,1}){var n=side<0?b.left:right;HomeLivingRoom.Block("Cloth board",n,new Vector3(side*.102f,0,.018f),new Vector3(.204f,.288f,.008f),cloth);
 HomeLivingRoom.Block("Leaf block",n,new Vector3(side*.10f,0,.008f),new Vector3(.196f,.277f,.012f),paper);foreach(int edge in new[]{-1,1})HomeLivingRoom.Block("Blind rule",n,new Vector3(side*.10f,edge*.126f,.024f),new Vector3(.155f,.0016f,.0016f),gilt);}
 HomeLivingRoom.Block("Ribbon end",right,new Vector3(.134f,-.148f,.011f),new Vector3(.010f,.034f,.001f),cloth);HomeLivingRoom.Block("Loose leaf",b.leaf,new Vector3(.098f,0,-.008f),new Vector3(.194f,.275f,.001f),paper);b.leaf.gameObject.SetActive(false);
 b.l=Type(b.left,-.182f);b.r=Type(right,.018f);b.left.localRotation=Quaternion.Euler(0,177,0);Pages(b);books[a]=b;}
 TextMesh Type(Transform parent,float x){var n=HomeLivingRoom.Node("Printed type",parent);n.localPosition=new Vector3(x,.103f,-.003f);var t=n.gameObject.AddComponent<TextMesh>();t.font=font;t.GetComponent<MeshRenderer>().sharedMaterial=font.material;t.fontSize=48;t.characterSize=.033f;t.lineSpacing=1.25f;t.color=new Color(.16f,.16f,.13f);t.anchor=TextAnchor.UpperLeft;n.localScale=Vector3.one*.064f;return t;}
 static readonly string[] woodTitles={"杏色的线","针脚","听见溪流","树影钟","一枚小果","借来的屋檐","慢慢认路","给下次来的人"};static readonly string[] woodNotes={"挂绳末端的杏色线头，\n是我补过的地方。\n它不需要藏起来。","布带上两排短针脚，\n一排很齐，一排歪了。\n歪的是后来学的那个人缝的。","午后风停的时候，\n从这儿还能听见\n石头底下的水声。","松针影子爬过书脊，\n等它碰到我的袖口，\n我才把这一页翻过去。","那枚落果没放进口袋。\n半边是鸟啄的，\n另半边留给明早。","雨来的时候别急着跑。\n先把书扣在膝头，\n听水珠挨个掉下来。","沿一圈浅色树皮走，\n过第三个树瘤，\n小径就向南转了。","若你翻到这里，\n帮我把书签留在\n听得见水的那一页。"};
 void Pages(Book b){int i=b.spread*2;int offset=b.id=="book.porch"?0:4;int k=(i+offset)%8;bool wood=b.id.StartsWith("book.canopy");var story=wood?woodNotes:pages;var heads=wood?woodTitles:titles;b.l.text=heads[k]+"\n\n"+story[k]+"\n\n"+(i+1).ToString("00");b.r.text=heads[(k+1)%8]+"\n\n"+story[(k+1)%8]+"\n\n"+(i+2).ToString("00");}
 void Begin(){oldPos=transform.position;oldRot=transform.rotation;oldFov=eye.fieldOfView;oldMenu=walker.menu;oldVisible=Cursor.visible;oldLock=Cursor.lockState;walker.menu=true;Cursor.visible=false;}
 public bool Open(Home3DInteractable a){if(Active||!walker||walker.menu)return false;
 if(books.TryGetValue(a,out var b)){Begin();held=b;b.closing=false;b.opening=0;b.model.SetParent(transform,false);b.model.localPosition=new Vector3(0,-.025f,.47f);b.model.localRotation=Quaternion.Euler(7,-3,0);eye.fieldOfView=46;house.Sound(b.model,1);return true;}
 if(a==scopeHit&&axis){Begin();scope=true;yaw=house.Get("scope.az",270);pitch=house.Get("scope.el",32);focus=house.Get("scope.focus",1);zoom=house.Get("scope.zoom",5);BuildSky();MoveScope(0,0,0,0);return true;}return false;}
 public bool Turn(int dir){if(held==null||held.turn>0||held.closing||held.opening<.97f)return false;int page=Mathf.Clamp(held.spread+dir,0,3);if(page==held.spread||!house.Put(held.id+".page",page))return false;held.spread=page;held.dir=dir;held.turn=.001f;held.leaf.gameObject.SetActive(true);house.Sound(held.model,1);return true;}
 public bool Bookmark(bool go){if(held==null)return false;if(go){if(held.mark<0||!house.Put(held.id+".page",held.mark))return false;held.spread=held.mark;Pages(held);return true;}if(!house.Put(held.id+".mark",held.spread))return false;held.mark=held.spread;house.Sound(held.model,1);return true;}
 void BuildSky(){if(sky.Count>0){foreach(var g in sky)g.SetActive(true);return;}Material ink=new Material(Shader.Find("Universal Render Pipeline/Unlit"));owned.Add(ink);ink.color=new Color(.88f,.91f,.96f);Material moon=new Material(Shader.Find("Universal Render Pipeline/Unlit"));owned.Add(moon);lunar=new Texture2D(128,64,TextureFormat.RGB24,false);
 for(int y=0;y<64;y++)for(int x=0;x<128;x++){float t=Mathf.PerlinNoise(x*.058f,y*.084f);float t2=Mathf.PerlinNoise(x*.16f+4,y*.18f);float v=.41f+.50f*Mathf.SmoothStep(.03f,.90f,t)+.07f*t2;lunar.SetPixel(x,y,new Color(v,v*.97f,v*.89f));}lunar.Apply();moon.mainTexture=lunar;
 for(int i=0;i<4;i++){var g=GameObject.CreatePrimitive(PrimitiveType.Sphere);g.name=names[i];var c=g.GetComponent<Collider>();c.enabled=false;Destroy(c);g.GetComponent<Renderer>().sharedMaterial=i==0?moon:ink;g.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;sky.Add(g);}}
 static readonly string[] names={"月面","北极星","织女星","天津四"};Vector3 Direction(int i){
 if(i==0&&env&&env.sun)return -env.sun.transform.forward;if(i==1)return Quaternion.Euler(-32,0,0)*Vector3.forward;
 // A rotating local sky at latitude 32 deg N, using star declination/right ascension.
 var utc=DateTime.UtcNow;double jd=utc.ToOADate()+2415018.5;double hours=(18.697374558+24.06570982441908*(jd-2451545)+8)%24;
 double ha=(hours-(i==2?18.6156:20.6905))*15*Math.PI/180,lat=32*Math.PI/180,dec=(i==2?38.78:45.28)*Math.PI/180;
 return new Vector3((float)(-Math.Cos(dec)*Math.Sin(ha)),(float)(Math.Sin(lat)*Math.Sin(dec)+Math.Cos(lat)*Math.Cos(dec)*Math.Cos(ha)),(float)(Math.Cos(lat)*Math.Sin(dec)-Math.Sin(lat)*Math.Cos(dec)*Math.Cos(ha))).normalized;}
 void FitOcular(){
 if(!ocular){ocular=HomeLivingRoom.Node("Eyepiece · etched polarity ring",transform);var m=new Material(Shader.Find("Universal Render Pipeline/Unlit"));m.color=new Color(.025f,.029f,.029f);owned.Add(m);var brass=new Material(m);brass.color=new Color(.51f,.49f,.36f);owned.Add(brass);
 int N=96;var v=new Vector3[(N+1)*2];var tri=new int[N*6];for(int i=0;i<=N;i++){float r=i*2*Mathf.PI/N;var d=new Vector3(Mathf.Cos(r),Mathf.Sin(r),0);v[i*2]=d*.94f;v[i*2+1]=d*4;if(i<N){int k=i*2,j=i*6;tri[j]=k;tri[j+1]=k+2;tri[j+2]=k+1;tri[j+3]=k+1;tri[j+4]=k+2;tri[j+5]=k+3;}}
 var mesh=new Mesh{name="Circular optical field stop",vertices=v,triangles=tri};mesh.RecalculateBounds();var mask=ocular.gameObject.AddComponent<MeshFilter>();mask.sharedMesh=mesh;ocular.gameObject.AddComponent<MeshRenderer>().sharedMaterial=m;
 for(int i=0;i<24;i++){float t=i*Mathf.PI/12;var d=new Vector3(Mathf.Cos(t),Mathf.Sin(t),0);var mark=HomeLivingRoom.Block("Engraved degree index",ocular,d*.91f,new Vector3(i%6==0?.064f:.026f,.005f,.001f),brass);mark.localRotation=Quaternion.Euler(0,0,t*Mathf.Rad2Deg);}
 foreach(int i in new[]{-1,1}){HomeLivingRoom.Block("Crosshair",ocular,new Vector3(i*.10f,0,0),new Vector3(.145f,.003f,.001f),brass);HomeLivingRoom.Block("Crosshair",ocular,new Vector3(0,i*.10f,0),new Vector3(.003f,.145f,.001f),brass);}}
 ocular.gameObject.SetActive(true);float d0=Mathf.Max(.8f,eye.nearClipPlane+.35f);ocular.localPosition=Vector3.forward*d0;ocular.localRotation=Quaternion.identity;ocular.localScale=Vector3.one*(d0*Mathf.Tan(eye.fieldOfView*.5f*Mathf.Deg2Rad));
 }
 public void MoveScope(float az,float el,float foc,float mag){if(!scope)return;yaw=Mathf.Repeat(yaw+az,360);pitch=Mathf.Clamp(pitch+el,-6,83);focus=Mathf.Clamp01(focus+foc);zoom=Mathf.Clamp(zoom+mag,2,14);
 axis.rotation=Quaternion.Euler(0,yaw-270,0);tube.localRotation=Quaternion.Euler(0,0,5-pitch);var dir=Quaternion.Euler(-pitch,yaw,0)*Vector3.forward;transform.position=axis.position+dir*.49f;transform.rotation=Quaternion.LookRotation(dir);eye.fieldOfView=48/zoom;FitOcular();
 for(int i=0;i<sky.Count;i++){var d=Direction(i);bool visible=env&&env.Sunlight<.36f&&d.y>.015f;sky[i].SetActive(visible);if(!visible)continue;sky[i].transform.position=transform.position+d*80;sky[i].transform.localScale=Vector3.one*(i==0?.73f:.055f)*(1+Mathf.Pow(1-focus,2)*(i==0?.15f:3));}}
 public void Close(){if(!Active)return;if(held!=null){var b=held;b.left.localRotation=Quaternion.Euler(0,177,0);b.leaf.gameObject.SetActive(false);b.turn=b.opening=0;b.model.SetParent(b.home,false);b.model.localPosition=b.at;b.model.localRotation=b.rotation;Pages(b);held=null;}
 if(scope){house.Put("scope.az",yaw);house.Put("scope.el",pitch);house.Put("scope.focus",focus);house.Put("scope.zoom",zoom);scope=false;if(ocular)ocular.gameObject.SetActive(false);foreach(var g in sky)g.SetActive(false);}
 transform.SetPositionAndRotation(oldPos,oldRot);eye.fieldOfView=oldFov;walker.menu=oldMenu;walker.SyncView();Cursor.lockState=oldLock;Cursor.visible=oldVisible;}
 public void Frame(float dt){var k=Keyboard.current;var m=Mouse.current;if(held!=null){var b=held;b.opening=Mathf.MoveTowards(b.opening,b.closing?0:1,dt*3.0f);b.left.localRotation=Quaternion.Euler(0,Mathf.Lerp(177,5,Mathf.SmoothStep(0,1,b.opening)),0);
 if(b.closing&&b.opening<=0){Close();return;}if(b.turn>0){b.turn+=dt*3.7f;b.leaf.localRotation=Quaternion.Euler(0,b.dir>0?180*Mathf.SmoothStep(0,1,b.turn):180*(1-Mathf.SmoothStep(0,1,b.turn)),0);if(b.turn>=.5f)Pages(b);if(b.turn>=1){b.turn=0;b.leaf.gameObject.SetActive(false);}}
 if(k!=null){if(k.escapeKey.wasPressedThisFrame||k.eKey.wasPressedThisFrame){b.closing=true;return;}if(k.rightArrowKey.wasPressedThisFrame)Turn(1);if(k.leftArrowKey.wasPressedThisFrame)Turn(-1);if(k.bKey.wasPressedThisFrame)Bookmark(k.shiftKey.isPressed);}}
 else if(scope&&k!=null){if(k.escapeKey.wasPressedThisFrame||k.eKey.wasPressedThisFrame){Close();return;}var d=m==null?Vector2.zero:m.delta.ReadValue()*.022f;float z=m?.scroll.ReadValue().y??0;MoveScope(d.x+(k.dKey.ReadValue()-k.aKey.ReadValue())*dt*16,d.y+(k.wKey.ReadValue()-k.sKey.ReadValue())*dt*12,(k.xKey.ReadValue()-k.zKey.ReadValue())*dt*.4f,z==0?0:Mathf.Sign(z)*.5f);}}
 public void Panel(Font f){var style=new GUIStyle(GUI.skin.box){font=f,fontSize=16,alignment=TextAnchor.MiddleCenter};string label;if(held!=null)label=$"第 {held.spread*2+1}–{held.spread*2+2} 页   ← → 翻页   B 夹书签   Shift+B 回书签   E 合上";else{var target=Enumerable.Range(0,sky.Count).Where(i=>sky[i].activeSelf&&Vector3.Angle(transform.forward,Direction(i))<eye.fieldOfView*.35f).ToArray();string star=target.Length>0?names[target[0]]:env.Sunlight<.36f?"观星中 · 北极星在正北 32°":"日光太亮，入夜再辨星";
 label=$"{star}   方位 {yaw:F1}°   仰角 {pitch:F1}°   {zoom:F1}×   焦点 {focus:P0}    鼠标/方向 WASD · 滚轮倍率 · Z/X 调焦 · E 离开";}
 GUI.Box(new Rect(12,Screen.height-58,Screen.width-24,36),label,style);}
 void OnApplicationFocus(bool yes){if(!yes)Close();}void OnDisable(){if(Active)Close();}void OnDestroy(){foreach(var a in owned)if(a)Destroy(a);if(lunar)Destroy(lunar);}
}
