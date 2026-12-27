using UnityEngine;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Kind=Home3DInteractable.Kind;
using UObj=UnityEngine.Object;

public sealed class HomeLivingRoom:MonoBehaviour{
 [Serializable] public class Entry{public string id;public float value;}
 [Serializable] public class Ledger{public int schema=1;public List<Entry> items=new();
 public static bool Valid(Ledger d)=>d!=null&&d.schema==1&&d.items!=null&&d.items.Count<1000&&d.items.All(x=>x!=null&&x.id!=null&&x.id.Length>0&&x.id.Length<120&&!float.IsNaN(x.value)&&!float.IsInfinity(x.value)&&Mathf.Abs(x.value)<10000)&&d.items.Select(x=>x.id).Distinct().Count()==d.items.Count;}
 Home3DStateFile<Ledger> disk;Ledger ledger;readonly Dictionary<string,float> values=new();
 public HomeStorage storage;public HomeFieldStation field;public HomeReadAndSky sessions;public bool Ready=>ledger!=null;public bool Protected=>disk!=null&&disk.Locked;
 public float Get(string id,float fallback=0)=>values.TryGetValue(id,out float value)?value:fallback;
 public bool Put(string id,float value){if(disk==null||disk.Locked)return false;var e=ledger.items.Find(x=>x.id==id);float old=e?.value??0;bool added=e==null;if(added){e=new Entry{id=id};ledger.items.Add(e);}e.value=value;
 if(!disk.Write(ledger)){if(added)ledger.items.Remove(e);else e.value=old;return false;}values[id]=value;return true;}
 static string At(Vector3 p)=>Mathf.RoundToInt(p.x*100)+":"+Mathf.RoundToInt(p.y*100)+":"+Mathf.RoundToInt(p.z*100);
 public string Key(Home3DInteractable a)=>ids.TryGetValue(a,out var key)?key:a.action+"."+At(a.transform.position);
 readonly Dictionary<Home3DInteractable,string> ids=new();readonly Dictionary<Home3DInteractable,Home3DVoile[]> cloth=new();readonly Dictionary<Home3DInteractable,Light> lamps=new();readonly Dictionary<Light,string> lightKeys=new();
 readonly Dictionary<Home3DInteractable,Light[]> zones=new();readonly List<Home3DInteractable> leaves=new();readonly List<Material> own=new();AudioClip click,rustle,hinge;public float WindowLeak(Vector3 eye){float best=0;foreach(var a in leaves){if(!a||!a.open)continue;float f=Mathf.Abs(Mathf.DeltaAngle(0,a.pivot.localEulerAngles.y))/a.travel;best=Mathf.Max(best,f*Mathf.Clamp01(1-Vector3.Distance(eye,a.transform.position)/4));}return best;}
 public float Brightness(Light l,float automatic){if(!l||!lightKeys.TryGetValue(l,out var id))return automatic;return Get(id,automatic);}
 public static Transform Node(string name,Transform parent){var g=new GameObject(name).transform;if(parent)g.SetParent(parent,false);return g;}
 public static Material Finish(Color color,float smooth=.28f){var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.color=color;m.SetFloat("_Smoothness",smooth);return m;}
 public static Transform Block(string name,Transform root,Vector3 p,Vector3 size,Material material,bool solid=false){
 var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(root,false);g.transform.localPosition=p;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=material;if(!solid){g.GetComponent<Collider>().enabled=false;UObj.Destroy(g.GetComponent<Collider>());}return g.transform;}
 Home3DInteractable Hit(string name,Kind type,Vector3 pos,Vector3 size){var g=Node(name,null);g.position=pos;g.gameObject.layer=10;var b=g.gameObject.AddComponent<BoxCollider>();b.size=size;b.isTrigger=true;var a=g.gameObject.AddComponent<Home3DInteractable>();a.action=type;a.prompt=name;return a;}
 static AudioClip Noise(string name,float duration,int seed,bool latch){const int rate=22050;var p=new float[(int)(rate*duration)];var rng=new System.Random(seed);float low=0;for(int i=0;i<p.Length;i++){float t=i/(float)rate;float u=t/duration;float n=(float)rng.NextDouble()*2-1;low+=.22f*(n-low);float env=latch?Mathf.Exp(-u*12):Mathf.Sin(Mathf.PI*u)*(.45f+.4f*Mathf.Pow(Mathf.Sin(t*38),2));p[i]=env*(low*.67f+n*.15f);}var c=AudioClip.Create(name,p.Length,1,rate,false);c.SetData(p,0);return c;}
 public void Sound(Transform origin,int sound){if(!origin)return;var speaker=origin.GetComponent<AudioSource>();if(!speaker){speaker=origin.gameObject.AddComponent<AudioSource>();speaker.playOnAwake=false;speaker.spatialBlend=1;speaker.minDistance=.55f;speaker.maxDistance=7;speaker.rolloffMode=AudioRolloffMode.Linear;}speaker.PlayOneShot(sound==0?click:sound==1?rustle:hinge,sound==2?.55f:.4f);}
 public void Setup(){
 var audit=HomeDomesticUse.AuditDirectory();var args=Environment.GetCommandLineArgs();bool test=args.Any(x=>x.Contains("-audit")||x=="--home3d-self-check");string path=Path.Combine(audit??(test?Application.temporaryCachePath:Application.persistentDataPath),test&&audit==null?"living-check-"+Guid.NewGuid().ToString("N")+".json":"valley-living-v1.json");
 disk=new Home3DStateFile<Ledger>(path,Ledger.Valid);ledger=disk.Read();foreach(var e in ledger.items)values[e.id]=e.value;
 click=Noise("Original brass toggle",.14f,41,true);rustle=Noise("Original page and linen rustle",.38f,66,false);hinge=Noise("Original timber hinge",.41f,83,false);
 var all=UObj.FindObjectsByType<Home3DInteractable>();var voile=UObj.FindObjectsByType<Home3DVoile>();var front=all.FirstOrDefault(a=>a.action==Kind.Door);
 if(front&&front.pivot){ids[front]="door.front";front.open=Get("door.front",front.open?1:0)>.5f;front.pivot.localRotation=Quaternion.Euler(0,front.open?-97:0,0);front.living=this;}
 var curtainHits=all.Where(x=>x.action==Kind.Curtain).ToList();
 foreach(var g in voile.Where(v=>v.transform.parent&&v.transform.parent.name.StartsWith("Window linen ")).GroupBy(v=>v.transform.parent)){
 var side=g.OrderBy(v=>v.name).First();var h=Hit("拉合这扇窗的亚麻帘",Kind.Curtain,side.transform.position+Vector3.down*1.37f,new Vector3(.36f,.66f,.36f));cloth[h]=g.ToArray();curtainHits.Add(h);}
 foreach(var a in curtainHits){if(!cloth.ContainsKey(a)){var same=voile.Where(v=>v.transform==a.transform.root||v.transform.IsChildOf(a.transform.root)).ToArray();cloth[a]=same.Length>0?same:voile.OrderBy(v=>(v.transform.position-a.transform.position).sqrMagnitude).Take(1).ToArray();}
 ids[a]="drape."+At(a.transform.position);foreach(var v in cloth[a])v.closed=Get(Key(a),v.closed?1:0)>.5f;}
 var lights=UObj.FindObjectsByType<Light>().Where(l=>l.name=="Candlelight").ToArray();var flex=Finish(new Color(.23f,.19f,.13f));own.Add(flex);var groups=new Dictionary<string,List<Light>>();foreach(var l in lights){Vector3 p=l.transform.position;var identity=l.GetComponent<HomeBedsideIdentity29>();Vector3 oldPosition=identity?identity.originalKeyPosition:p;string id="light."+At(oldPosition);lightKeys[l]=id;Vector3 sw=p-Vector3.up*.09f;bool cord=false;if(Vector3.Distance(oldPosition,new Vector3(-16.04f,3.44f,28.02f))<.12f){sw=new Vector3(-16.10f,3.38f,27.24f)+(p-oldPosition);cord=true;}
 if(Vector3.Distance(p,new Vector3(-11.07f,3.71f,27.74f))<.12f){sw=new Vector3(-11.12f,3.38f,27.02f);cord=true;}
 if(Vector3.Distance(p,new Vector3(-5.22f,3.76f,22.94f))<.12f){sw=new Vector3(-5.34f,3.52f,22.17f);cord=true;}
 var h=Hit("灯具 · 开关 / 滚轮调光 / Shift+E 分屋",Kind.Fixture,sw,new Vector3(.30f,.36f,.30f));if(cord){var basePoint=p-Vector3.up*.13f;var bend=Vector3.Lerp(basePoint,sw,.6f)-Vector3.up*.09f;
 foreach(var pair in new[]{(basePoint,bend),(bend,sw)}){var line=Block("Braided lamp flex",null,(pair.Item1+pair.Item2)*.5f,new Vector3(.006f,.006f,(pair.Item1-pair.Item2).magnitude),flex);line.rotation=Quaternion.LookRotation(pair.Item2-pair.Item1);}
 Block("Cord switch",h.transform,Vector3.zero,new Vector3(.031f,.018f,.072f),flex);}ids[h]=id;lamps[h]=l;string room=Zone(p);if(!groups.ContainsKey(room))groups[room]=new();groups[room].Add(l);}
 foreach(var pair in lamps)zones[pair.Key]=groups[Zone(pair.Value.transform.position)].ToArray();
 foreach(var h in all.Where(a=>a.action==Kind.Room)){roomLights[h]=groups.TryGetValue("客厅",out var g)?g.ToArray():lights.Take(1).ToArray();ids[h]="room.entry";}
 var oak=Finish(new Color(.33f,.19f,.104f),.31f);var metal=Finish(new Color(.50f,.36f,.19f),.56f);own.Add(oak);own.Add(metal);var wr=UObj.FindObjectsByType<MeshRenderer>().FirstOrDefault(r=>r.name=="WarmWindowGlass"&&r.transform.root.name=="Cedar cottage"&&r.bounds.size.x>20&&r.bounds.size.z>18);
 if(wr){var windows=UObj.FindObjectsByType<BoxCollider>().Where(w=>w.name=="Window"&&w.transform.root.name=="Cedar cottage").ToArray();if(windows.Length==8){var mat=wr.sharedMaterial;float low=wr.bounds.min.y,top=wr.bounds.max.y;wr.enabled=false;foreach(var w in windows)MakeWindow(w,mat,oak,metal,low,top);}}
 sessions=gameObject.AddComponent<HomeReadAndSky>();sessions.Setup(this,all);field=gameObject.AddComponent<HomeFieldStation>();field.Setup(this);storage=gameObject.AddComponent<HomeStorage>();storage.Setup(this,field);
 }
 static string Zone(Vector3 p)=>p.z<18?(p.x<-13?"餐区":p.x>3?"卫浴":"客厅"):(p.x<-8?"卧室":p.x>3?"厨房":"书房");
 readonly Dictionary<Home3DInteractable,Light[]> roomLights=new();
 void MakeWindow(BoxCollider wall,Material glass,Material oak,Material metal,float bottom,float top){
 var b=wall.bounds;var c=b.center;bool side=b.size.z>b.size.x;float span=Mathf.Max(b.size.x,b.size.z);var n=side?(c.x<0?Vector3.left:Vector3.right):(c.z<17?Vector3.back:Vector3.forward);var axis=Vector3.Cross(Vector3.up,n);
 var sill=wall.size;var center=wall.center;float ratio=(bottom-b.min.y)/b.size.y;center.y-=sill.y*(1-ratio)*.5f;sill.y*=ratio;wall.center=center;wall.size=sill;var root=Node("Opening · "+At(c),null);root.rotation=Quaternion.LookRotation(n);root.position=new Vector3(c.x,(bottom+top)*.5f,c.z)+n*(side?b.extents.x:b.extents.z);
 float half=span*.5f-.025f,height=top-bottom-.025f;foreach(int s in new[]{-1,1}){var pivot=Node("Brass pin",root);pivot.localPosition=Vector3.right*(-s*(span*.5f-.018f));var pane=Block("Operable glass",pivot,new Vector3(s*half*.5f,0,0),new Vector3(half,height,.031f),glass,true);pane.gameObject.layer=9;var a=pane.gameObject.AddComponent<Home3DInteractable>();a.action=Kind.Window;a.prompt="开合外推窗";a.pivot=pivot;a.travel=64;a.direction=-s;a.living=this;
 foreach(int k in new[]{-1,1}){Block("Beaded sash",pivot,new Vector3(s*half*.5f,k*(height*.5f-.02f),-.012f),new Vector3(half,.039f,.045f),oak);Block("Rebated stile",pivot,new Vector3(s*(k<0?.019f:half-.019f),0,-.012f),new Vector3(.039f,height,.045f),oak);}
 Block("Turn catch",pivot,new Vector3(s*(half-.055f),-.12f,-.065f),new Vector3(.027f,.11f,.04f),metal);string id="window."+At(c)+"."+s;ids[a]=id;a.open=Get(id)>0;leaves.Add(a);pivot.localRotation=Quaternion.Euler(0,a.open?a.travel*a.direction:0,0);}
 }
 string Group(Light[] group,string name,Transform at){if(Protected)return "存档已保护";bool next=!group.Any(l=>Get(lightKeys[l],l.enabled?1:0)>.01f);var pending=JsonUtility.FromJson<Ledger>(JsonUtility.ToJson(ledger));
 foreach(var l in group){string id=lightKeys[l];var e=pending.items.Find(v=>v.id==id);if(e==null)pending.items.Add(new Entry{id=id,value=next?1:0});else e.value=next?1:0;}
 if(!disk.Write(pending))return "灯光未更改";ledger=pending;foreach(var l in group)values[lightKeys[l]]=next?1:0;Sound(at,0);return name+(next?"灯亮了":"灯已关");}
 public string Toggle(Home3DInteractable a,float scroll=0,bool wholeRoom=false){
 if(wholeRoom&&zones.TryGetValue(a,out var z))return Group(z,Zone(lamps[a].transform.position),a.transform);
 var key=Key(a);if(a.action is Kind.Window or Kind.Door){bool next=!a.open;if(!Put(key,next?1:0))return "存档已保护";a.open=next;Sound(a.pivot,2);return "";}
 if(a.action==Kind.Curtain&&cloth.TryGetValue(a,out var pair)){bool close=!pair.Any(v=>v.closed);if(!Put(key,close?1:0))return "存档已保护";foreach(var v in pair)v.closed=close;Sound(a.transform,1);return "";}
 if(a.action==Kind.Fixture&&lamps.TryGetValue(a,out var l)){float old=Get(key,l.enabled?1:0);float next=scroll!=0?Mathf.Clamp01(old+Mathf.Sign(scroll)*.125f):old>.01f?0:1;if(!Put(key,next))return "存档已保护";Sound(a.transform,0);return next>0?$"亮度 {next:P0}":"灯已关";}
 if(a.action==Kind.Room&&roomLights.TryGetValue(a,out var group))return Group(group,"客厅",a.transform);
 return "";
 }
 public int Lamps=>lamps.Count;public int WindowLeaves=>leaves.Count;
 void OnDestroy(){foreach(var m in own)if(m)Destroy(m);if(click)Destroy(click);if(rustle)Destroy(rustle);if(hinge)Destroy(hinge);}
}
