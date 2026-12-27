using UnityEditor;
using UnityEngine;
public static class HomeProfileBuild33{
 public static void Build(){
  bool previous=PlayerSettings.enableFrameTimingStats;
  try{PlayerSettings.enableFrameTimingStats=true;Debug.Log("PROFILE33 diagnostic FrameTiming enabled, normal package unaffected");HomeEstateOpticsBuild.Build();}
  finally{PlayerSettings.enableFrameTimingStats=previous;Debug.Log("PROFILE33 temporary PlayerSettings restored="+previous);}
 }
}