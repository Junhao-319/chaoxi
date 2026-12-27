using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.Rendering;
using Unity.Profiling;

// Audit-only instrumentation. Real engine counters are marked missing if not
// exposed by this Player. CPU camera wall time is never called GPU frame time.
public sealed class HomePerfProbe33:IDisposable{
 readonly Camera main;
 readonly List<(string name,string unit,ProfilerRecorder recorder)> counters=new();
 readonly List<long> counterValues=new(120000);
 readonly List<Row> rows=new(12000);
 readonly Dictionary<int,Frame> frames=new(16);
 readonly FrameTiming[] timing=new FrameTiming[1];
 int eventsMain,eventsPond,validTiming,validGpu;
 struct Frame{public long mainStart,pondStart,otherStart;public double main,pond,other,draw,visibility,env,late;}
 struct Row{public int f,section,previous;public double frameMs,draw,main,pond,other,visibility,env,late,cpu,mainThread,renderThread,gpu;public ulong timingTimestamp;public int gc0,gc1,gc2,offset;}
 static double Ms(long ticks)=>ticks*1000.0/Stopwatch.Frequency;
 public HomePerfProbe33(Camera camera){
  main=camera;RenderPipelineManager.beginCameraRendering+=BeginCamera;RenderPipelineManager.endCameraRendering+=EndCamera;
  void Add(ProfilerCategory category,string name,string unit){try{var r=ProfilerRecorder.StartNew(category,name,1);if(r.Valid)counters.Add((name,unit,r));else r.Dispose();}catch(Exception e){UnityEngine.Debug.Log("PROFILE33 unavailable "+name+" "+e.GetType().Name);}}
  Add(ProfilerCategory.Internal,"Main Thread","ns");Add(ProfilerCategory.Internal,"Render Thread","ns");Add(ProfilerCategory.Internal,"GPU Frame Time","ns");
  Add(ProfilerCategory.Memory,"GC Allocated In Frame","bytes");Add(ProfilerCategory.Memory,"GC Used Memory","bytes");Add(ProfilerCategory.Memory,"System Used Memory","bytes");Add(ProfilerCategory.Memory,"Gfx Used Memory","bytes");
  Add(ProfilerCategory.Render,"Draw Calls Count","count");Add(ProfilerCategory.Render,"SetPass Calls Count","count");Add(ProfilerCategory.Render,"Triangles Count","count");Add(ProfilerCategory.Render,"Batches Count","count");
  UnityEngine.Debug.Log("PROFILE33 actual available counters="+string.Join("|",counters.Select(x=>x.name+"("+x.unit+")")));
 }
 Frame Get(int f)=>frames.TryGetValue(f,out var x)?x:default;
 void BeginCamera(ScriptableRenderContext context,Camera c){int f=Time.frameCount;var x=Get(f);long t=Stopwatch.GetTimestamp();if(c==main)x.mainStart=t;else if(c.name=="Pond reflection")x.pondStart=t;else x.otherStart=t;frames[f]=x;}
 void EndCamera(ScriptableRenderContext context,Camera c){int f=Time.frameCount;var x=Get(f);long t=Stopwatch.GetTimestamp();
  if(c==main&&x.mainStart!=0){x.main+=Ms(t-x.mainStart);x.mainStart=0;eventsMain++;}
  else if(c.name=="Pond reflection"&&x.pondStart!=0){x.pond+=Ms(t-x.pondStart);x.pondStart=0;eventsPond++;}
  else if(x.otherStart!=0){x.other+=Ms(t-x.otherStart);x.otherStart=0;}frames[f]=x;
 }
 public void MarkCamera(long ticks){int f=Time.frameCount;var x=Get(f);x.draw+=Ms(ticks);frames[f]=x;}
 public void MarkVisibility(long ticks){int f=Time.frameCount;var x=Get(f);x.visibility+=Ms(ticks);frames[f]=x;}
 public void MarkEnvironment(long ticks,bool late){int f=Time.frameCount;var x=Get(f);if(late)x.late+=Ms(ticks);else x.env+=Ms(ticks);frames[f]=x;}
 public void Capture(){FrameTimingManager.CaptureFrameTimings();}
 public void Sample(int section,double ms){
  int now=Time.frameCount,prior=now-1;var x=Get(prior);var row=new Row{f=now,previous=prior,section=section,frameMs=ms,draw=x.draw,main=x.main,pond=x.pond,other=x.other,visibility=x.visibility,env=x.env,late=x.late,cpu=-1,mainThread=-1,renderThread=-1,gpu=-1,gc0=GC.CollectionCount(0),gc1=GC.CollectionCount(1),gc2=GC.CollectionCount(2),offset=counterValues.Count};
  if(FrameTimingManager.GetLatestTimings(1,timing)>0){var t=timing[0];row.cpu=t.cpuFrameTime;row.mainThread=t.cpuMainThreadFrameTime;row.renderThread=t.cpuRenderThreadFrameTime;row.gpu=t.gpuFrameTime;row.timingTimestamp=t.frameStartTimestamp;if(row.cpu>0)validTiming++;if(row.gpu>0)validGpu++;}
  foreach(var c in counters)counterValues.Add(c.recorder.Valid&&c.recorder.Count>0?c.recorder.LastValue:-1);
  rows.Add(row);frames.Remove(prior);frames.Remove(prior-1);frames.Remove(prior-2);
 }
 public void Write(string dir){
  var path=Path.Combine(dir,"profile33.csv");if(File.Exists(path))throw new IOException("existing profile");
  using var w=new StreamWriter(path);
  w.WriteLine("sampleAtFrame,measuredPreviousFrame,section,deltaMs,previousManualCameraCPUms,previousMainPipelineCPUms,previousMirrorCPUms,previousOtherCameraCPUms,previousVisibilityCPUms,previousEnvUpdateCPUms,previousEnvLateCPUms,latestFrameTimingCPUms,latestMainThreadMs,latestRenderThreadMs,latestGPUms,timingTimestamp,gc0Collections,gc1Collections,gc2Collections,"+string.Join(",",counters.Select(c=>c.name.Replace(' ','_')+"_"+c.unit)));
  foreach(var r in rows){w.Write(FormattableString.Invariant($"{r.f},{r.previous},{r.section},{r.frameMs:F5},{r.draw:F5},{r.main:F5},{r.pond:F5},{r.other:F5},{r.visibility:F5},{r.env:F5},{r.late:F5},{r.cpu:F5},{r.mainThread:F5},{r.renderThread:F5},{r.gpu:F5},{r.timingTimestamp},{r.gc0},{r.gc1},{r.gc2}"));for(int i=0;i<counters.Count;i++)w.Write(","+counterValues[r.offset+i].ToString(System.Globalization.CultureInfo.InvariantCulture));w.WriteLine();}
  UnityEngine.Debug.Log($"PROFILE33_RESULT rows={rows.Count} cameraMainEvents={eventsMain} actualPondEvents={eventsPond} frameTimingCPUValid={validTiming} GPUSamples={validGpu} counters={counters.Count} previousFrameCorrelation=True asynchronousFrameTimingTimestamp=True");
 }
 public void Dispose(){RenderPipelineManager.beginCameraRendering-=BeginCamera;RenderPipelineManager.endCameraRendering-=EndCamera;foreach(var c in counters)c.recorder.Dispose();}
}
