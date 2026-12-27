using System;
using System.IO;
using System.Linq;
using System.Collections;
using UnityEngine;

// Captures only the actual Unity AudioListener mix, in an opt-in isolated
// diagnostic Player. No microphone, OS capture, audio settings or extra music.
public sealed class HomeAudioTap36:MonoBehaviour{
 readonly object sync=new object();float[] stream;int offset,channels,rate;bool recording;
 public void Begin(){lock(sync){rate=AudioSettings.outputSampleRate;stream=new float[rate*8*8];offset=channels=0;recording=true;}}
 void OnAudioFilterRead(float[] data,int chan){lock(sync){if(!recording||stream==null||chan<1||chan>8)return;if(channels==0)channels=chan;if(channels!=chan)return;int n=Mathf.Min(data.Length,stream.Length-offset);if(n>0){Array.Copy(data,0,stream,offset,n);offset+=n;}}}
 public (int rate,int channels,float[] data) End(){lock(sync){recording=false;int n=channels>0?offset-offset%channels:0;var d=new float[n];if(n>0)Array.Copy(stream,d,n);stream=null;return(rate,channels,d);}}
}
public sealed class HomeSoundWeather36:MonoBehaviour{
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Boot(){if(Environment.GetCommandLineArgs().Contains("--sound-weather36")&&Camera.main)Camera.main.gameObject.AddComponent<HomeSoundWeather36>();}
 bool ok=true;int clips,checks;void T(string name,bool pass){checks++;ok&=pass;Debug.Log("SOUND36_CHECK "+name+"="+pass);}
 IEnumerator Start(){
  Application.runInBackground=true;yield return null;yield return null;
  var env=GetComponent<Home3DEnvironmentController>();var pc=GetComponent<Home3DFirstPersonController>();var mgr=GetComponent<Home3DInteractionManager>();pc.enabled=mgr.enabled=false;env.rate=0;
  var listener=GetComponent<AudioListener>();T("actual scene listener",listener&&listener.enabled);
  if(!listener){Application.Quit(1);yield break;}
  string dir=HomeDomesticUse.AuditDirectory();listener.enabled=false;var actualMix=new GameObject("Audit-only listener at the actual camera eye");actualMix.transform.SetParent(transform,false);actualMix.AddComponent<AudioListener>();var tap=actualMix.AddComponent<HomeAudioTap36>();var door=FindObjectsByType<Home3DInteractable>().First(x=>x.action==Home3DInteractable.Kind.Door);door.open=true;door.pivot.localRotation=Quaternion.Euler(0,-97,0);Physics.SyncTransforms();var grid=new HomeEstateGrid(transform.position);
  var pond=GameObject.Find("Pond spring")?.GetComponent<AudioLowPassFilter>();var bird=GameObject.Find("Finch")?.GetComponent<AudioLowPassFilter>();
  T("actual pond and bird spatial filters",pond&&bird);if(!pond||!bird){Application.Quit(1);yield break;}
  Vector3 Eye(float x,float z){int i=grid.Nearest(new Vector3(x,0,z),1.1f,out _);if(i<0)throw new InvalidOperationException("Sound36 missing listener route");return grid.At(i)+Vector3.up*1.63f;}
  IEnumerator Clip(string name,Vector3 eye,int season,int sky,float hour,Vector3 aim){
   transform.position=eye;transform.LookAt(aim);env.ReviewReference(season,sky,hour);env.SettleRoom(hour>17);env.SettlePrecipitation();
   yield return new WaitForSecondsRealtime(1.25f);
   tap.Begin();yield return new WaitForSecondsRealtime(5.5f);var sample=tap.End();
   bool data=sample.channels>0&&sample.data.Length>sample.rate*sample.channels*3;
   T("real mixer frames "+name,data);
   if(!data)yield break;
   double sq=0,diff=0;float peak=0;var d=sample.data;
   for(int i=0;i<d.Length;i++){sq+=d[i]*d[i];peak=Math.Max(peak,Math.Abs(d[i]));if(i>=sample.channels){double delta=d[i]-d[i-sample.channels];diff+=delta*delta;}}
   float rms=(float)Math.Sqrt(sq/d.Length);float hf=(float)(diff/Math.Max(1e-12,sq));T("audible non-clipped original environment "+name,rms>.00008f&&peak<1.01f);
   string p=Path.Combine(dir,name+".wav");if(File.Exists(p))throw new IOException("existing sound evidence");
   using(var output=new BinaryWriter(File.Open(p,FileMode.CreateNew))){
    int bytes=d.Length*2;void Four(string text){output.Write(System.Text.Encoding.ASCII.GetBytes(text));}
    Four("RIFF");output.Write(36+bytes);Four("WAVE");Four("fmt ");output.Write(16);output.Write((short)1);output.Write((short)sample.channels);output.Write(sample.rate);output.Write(sample.rate*sample.channels*2);output.Write((short)(sample.channels*2));output.Write((short)16);Four("data");output.Write(bytes);foreach(float x in d)output.Write((short)Mathf.Clamp(Mathf.RoundToInt(x*32767),-32768,32767));
   }
   clips++;Debug.Log($"SOUND36_CLIP {name} seconds={d.Length/(float)(sample.rate*sample.channels):F3} rate={sample.rate} channels={sample.channels} rms={rms:F7} peak={peak:F5} deltaSpectrumRatio={hf:F5} pondCutoff={pond.cutoffFrequency:F1} birdCutoff={bird.cutoffFrequency:F1}");
  }
  Vector3 front=Eye(-.45f,-11),water=Eye(10.4f,-2.4f),grove=Eye(-.45f,-11);T("outdoor listener poses",!Home3DEnvironmentController.Sheltered(front)&&!Home3DEnvironmentController.Sheltered(water));
  yield return Clip("01-spring-pond-and-birds",water,0,0,8.4f,new Vector3(4,2,1));
  yield return Clip("02-summer-evening-garden",grove,1,0,22,new Vector3(-5,5,6));
  yield return Clip("03-autumn-storm-outside",front,2,6,14,new Vector3(-5,5,6));float outside=pond.cutoffFrequency;
  var room=mgr.living;var windows=FindObjectsByType<Home3DInteractable>().Where(x=>x.action==Home3DInteractable.Kind.Window).ToArray();
  foreach(var w in windows)if(w.open)room.Toggle(w);
  yield return new WaitForSecondsRealtime(.8f);
  var indoor=Eye(-7.6f,10);var choices=windows.OrderBy(x=>Vector3.Distance(x.transform.position,indoor)).ToArray();
  Home3DInteractable selected=null;Vector3 indoorEye=indoor;
  foreach(var w in choices){
   var b=w.GetComponent<Collider>().bounds;
   for(int z=-6;z<=6&&!selected;z++)for(int x=-6;x<=6&&!selected;x++){
    var want=b.center+new Vector3(x*.4f,0,z*.4f);int cell=grid.Nearest(want,.31f,out _);
    if(cell<0)continue;var at=grid.At(cell)+Vector3.up*1.63f;
    if(!Home3DEnvironmentController.Sheltered(at)||Vector3.Distance(at,b.center)>3.1f||at.x< -15.2f||at.x>4.7f||at.z<5.0f||at.z>19.0f)continue;
    foreach(float sx in new[]{0f,-.56f,.56f})foreach(float sy in new[]{0f,-.56f,.56f})foreach(float sz in new[]{0f,-.56f,.56f}){
     if(selected)continue;Vector3 a=b.center+Vector3.Scale(b.extents,new Vector3(sx,sy,sz));Vector3 d=a-at;
     if(d.sqrMagnitude>.01f&&Physics.Raycast(at,d.normalized,out var hit,3.6f,(1<<8)|(1<<9)|(1<<10),QueryTriggerInteraction.Collide)&&hit.collider.gameObject==w.gameObject){selected=w;indoorEye=at;}
    }
   }if(selected)break;
  }
  T("actual sheltered reachable window",selected&&Home3DEnvironmentController.Sheltered(indoorEye));
  if(!selected){Application.Quit(1);yield break;}
  yield return Clip("04-same-storm-window-closed",indoorEye,2,6,14,selected.transform.position);float closed=pond.cutoffFrequency;
  transform.position=indoorEye;transform.LookAt(selected.GetComponent<Collider>().bounds.center);room.Toggle(selected);
  yield return new WaitForSecondsRealtime(1.75f);float leak=room.WindowLeak(indoorEye);T("real opened sash leaks outdoor sound",selected.open&&leak>.02f);
  yield return Clip("05-same-storm-window-open",indoorEye,2,6,14,selected.transform.position);float open=pond.cutoffFrequency;
  T("closed room filters high frequencies and open sash lets them in",closed<outside&&open>closed+80);
  yield return Clip("06-winter-snow-garden",front,3,7,12.5f,new Vector3(-5,5,6));
  Debug.Log($"SOUND36_RESULT pass={ok&&clips==6} clips={clips} checks={checks} pondHzOutsideClosedOpen={outside:F1},{closed:F1},{open:F1} windowLeak={leak:F4} actualListener=True");
  Application.Quit(ok&&clips==6?0:1);
 }
}
