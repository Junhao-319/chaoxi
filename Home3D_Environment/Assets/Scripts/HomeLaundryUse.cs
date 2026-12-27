using UnityEngine;
using System;
using System.IO;
using System.Linq;

// One persistent batch of ordinary household linens. There is exactly one owner at a time.
public sealed class HomeLaundryUse:MonoBehaviour {
 [Serializable] public class State {
   public int schema=1,stage,cycles; public long until;
   public static bool Valid(State s)=>s!=null&&s.schema==1&&s.stage>=0&&s.stage<=6&&s.cycles>=0&&s.cycles<100000&&((s.stage==2||s.stage==5)?s.until>0:s.until==0);
 }
 public GameObject basketCloth,drumCloth,rackCloth; public Home3DInteractable washer,rack;
 public Renderer rackFabric; public Transform washerCenter;
 State state;Home3DStateFile<State> file;AudioSource motor;AudioClip loop;MaterialPropertyBlock block; bool temporary,review;float spin;int shown=-1;
 public State Current=>state; public float Spin=>spin; public bool SoundPlaying=>motor&&motor.isPlaying;
 public bool Ready=>basketCloth&&drumCloth&&rackCloth&&washer&&rack&&rackFabric&&washerCenter;
 public string Owner=>state==null?"unknown":state.stage==0||state.stage==4?"basket":state.stage<=3?"drum":"rack";
 void Start(){
    if(!Ready){enabled=false;return;}var args=Environment.GetCommandLineArgs();var audit=HomeDomesticUse.AuditDirectory();review=args.Contains("--laundry-audit");
    temporary=args.Any(x=>x=="--home3d-self-check"||x=="--walk-audit"||x=="--estate-audit"||x=="--estate-follow-audit");
    string path=audit!=null?Path.Combine(audit,"laundry-state.json"):Path.Combine(Application.persistentDataPath,temporary?"laundry-check-"+Guid.NewGuid().ToString("N")+".json":"valley-laundry-v1.json");
    file=new Home3DStateFile<State>(path,State.Valid);state=file.Read();block=new MaterialPropertyBlock();
    motor=washerCenter.gameObject.AddComponent<AudioSource>();motor.spatialBlend=1;motor.rolloffMode=AudioRolloffMode.Linear;motor.minDistance=.7f;motor.maxDistance=5f;motor.loop=true;motor.volume=.12f;motor.playOnAwake=false;
    Draw();Tick();
 }
 bool Change(int next,long until=0,bool count=false){
    if(file==null||file.Locked)return false;
    var before=JsonUtility.ToJson(state);state.stage=next;state.until=until;if(count)state.cycles++;
    if(!file.Write(state)){state=JsonUtility.FromJson<State>(before);return false;}Draw();return true;
 }
 long Due(float seconds)=>DateTime.UtcNow.AddSeconds(seconds).Ticks;
 public string Activate(Home3DInteractable item){
    if(state==null||!Ready)return "洗衣设施尚未准备好";
    Tick();if(file.Locked)return "当前洗衣存档版本已保护，未改变";
    if(item==washer){
       if(state.stage==0)return Change(1)?"已从篮子把一批布巾放进滚筒":"未能装入";
       if(state.stage==1)return Change(2,Due(12))?"开始洗涤 · 滚筒运转":"未能开始";
       if(state.stage==2)return "洗涤中，请稍等";
       if(state.stage==3)return Change(4)?"已取出湿布巾，放到篮中":"未能取出";
       return "这批布巾在篮中或晾衣架上";
    }
    if(item==rack){
        if(state.stage==4){
           var env=GetComponent<Home3DEnvironmentController>();float humidity=env?env.ShelteredMoisture:0;
           float dry=review?12:Mathf.Clamp(90+humidity*60-(env?Mathf.Max(0,env.Warmth-15)*1.7f:0),60,150);
           return Change(5,Due(dry))?"湿布巾已挂上，逐渐晾干":"未能挂上";
        }
        if(state.stage==5)return "布巾正在晾干";
        if(state.stage==6)return Change(0,0,true)?"干布巾已经折好归还篮里":"未能收纳";
        return "请先完成洗涤并取出";
    }
    return "";
 }
 public void Tick(){
    if(state==null)return;
    if(state.stage==2&&DateTime.UtcNow.Ticks>=state.until)Change(3);
    if(state.stage==5&&DateTime.UtcNow.Ticks>=state.until)Change(6);
 }
 void Update(){
    if(state==null)return;Tick();
    if(state.stage==2){float dt=Mathf.Min(.05f,Time.deltaTime);spin=(spin+dt*158)%360;drumCloth.transform.localRotation=Quaternion.Euler(spin,0,0);}
    if(state.stage==5){float duration=review?12:100;float dry=1-Mathf.Clamp01((float)(state.until-DateTime.UtcNow.Ticks)/TimeSpan.TicksPerSecond/duration);Shade(dry);}
 }
 void Shade(float dry){
    rackFabric.GetPropertyBlock(block);var original=rackFabric.sharedMaterial.GetColor("_BaseColor");block.SetColor("_BaseColor",Color.Lerp(original*.64f,original,dry));block.SetFloat("_Smoothness",Mathf.Lerp(.43f,.13f,dry));rackFabric.SetPropertyBlock(block);
 }
 void Draw(){
    if(state==null||shown==state.stage)return;shown=state.stage;
    int i=state.stage;basketCloth.SetActive(i==0||i==4);drumCloth.SetActive(i>=1&&i<=3);rackCloth.SetActive(i>=5);
    if(i==2){
       if(!loop){const int hz=22050;var a=new float[hz*2];var rng=new System.Random(718);float f=0;for(int k=0;k<a.Length;k++){float white=(float)rng.NextDouble()*2-1;f+=.022f*(white-f);float t=k/(float)hz;a[k]=.07f*Mathf.Sin(t*2*Mathf.PI*54)+.025f*Mathf.Sin(t*2*Mathf.PI*108)+.08f*f;}loop=AudioClip.Create("Original washing motor hum",a.Length,1,hz,false);loop.SetData(a,0);}motor.clip=loop;motor.Play();
    }else motor.Stop();
    if(i>=5)Shade(i==6?1:0);
    washer.prompt=new[]{"装入篮里的布巾","开始洗涤","洗涤中","取出湿布巾","布巾已取出","布巾在晾衣架","布巾已干"}[i];
    rack.prompt=i==4?"晾上湿布巾":i==5?"布巾正在晾干":i==6?"取下折好的布巾":"晾衣区";
 }
 void OnDestroy(){if(loop)Destroy(loop);}
}