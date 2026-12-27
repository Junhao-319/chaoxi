using System;
using System.IO;
using System.Linq;
using UnityEngine;

// Surface state is independent of the character and old domestic/field ledgers.
// Test runs are opt-in and never touch the live player's directory.
public sealed class HomeClimateArchive31 {
 [Serializable] public sealed class State {
  public int schema=1,forecast,season,mode,tail,trackCount;
  public bool present,automatic;
  public float hour,seasonBlend,cloud,rain,snow,wet,shadeWet,cover,eave,temperature,air,windX,windZ,cloudVelocity,rainVelocity,snowVelocity,previousMass,pendingStep,weatherDelay;
  public string drifts="";
  public Vector4[] footprints=Array.Empty<Vector4>();
  static bool Unit(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x)&&x>=0&&x<=1.001f;
  static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
  public static bool Valid(State s){
   if(s==null||s.schema!=1||!s.present||s.forecast<0||s.forecast>10||s.season<0||s.season>3||s.mode<0||s.mode>4||s.mode==1)return false;
   if(!Finite(s.hour)||s.hour<0||s.hour>24.0001f||!Finite(s.seasonBlend)||s.seasonBlend<0||s.seasonBlend>4.0001f)return false;
   if(!Unit(s.cloud)||!Unit(s.rain)||!Unit(s.snow)||!Unit(s.wet)||!Unit(s.shadeWet)||!Unit(s.cover)||!Unit(s.eave)||!Unit(s.previousMass))return false;
   if(!Finite(s.temperature)||s.temperature< -70||s.temperature>80||!Finite(s.air)||s.air<0||s.air>.12f||!Finite(s.windX)||!Finite(s.windZ)||Mathf.Abs(s.windX)>10000||Mathf.Abs(s.windZ)>10000)return false;
   if(!Finite(s.pendingStep)||s.pendingStep<0||s.pendingStep>=.231f||!Finite(s.weatherDelay)||s.weatherDelay<0||s.weatherDelay>360||!Finite(s.cloudVelocity)||Mathf.Abs(s.cloudVelocity)>1||!Finite(s.rainVelocity)||Mathf.Abs(s.rainVelocity)>1||!Finite(s.snowVelocity)||Mathf.Abs(s.snowVelocity)>1)return false;
   if(s.footprints==null||s.footprints.Length!=64||s.tail<0||s.tail>=64||s.trackCount<0||s.trackCount>64||s.drifts==null||s.drifts.Length!=174764)return false;
   foreach(var v in s.footprints){if(!Finite(v.x)||!Finite(v.y)||!Finite(v.z)||!Unit(v.w)||Mathf.Abs(v.x)>130||Mathf.Abs(v.y)>130||Mathf.Abs(v.z)>Mathf.PI+.01f)return false;}
   try{return Convert.FromBase64String(s.drifts).Length==131072;}catch(FormatException){return false;}
  }
 }
 readonly Home3DStateFile<State> file;
 public bool Locked=>file.Locked;
 public State Data{get;private set;}
 HomeClimateArchive31(string directory){file=new Home3DStateFile<State>(Path.Combine(directory,"valley-climate-v1.json"),State.Valid);Data=file.Read();}
 public static HomeClimateArchive31 Open(){
  var args=Environment.GetCommandLineArgs();
  bool review=args.Any(a=>a.Contains("-audit")||a.Contains("-check")||a.Contains("-film")||a=="--visual");
  if(review&&!args.Contains("--climate-state31"))return null;
  string path=args.Contains("--climate-state31")?HomeDomesticUse.AuditDirectory():Application.persistentDataPath;
  if(string.IsNullOrEmpty(path))throw new IOException("Climate test requires isolated take");
  Directory.CreateDirectory(path);return new HomeClimateArchive31(path);
 }
 public bool Save(State state){if(!file.Write(state))return false;Data=state;return true;}
}