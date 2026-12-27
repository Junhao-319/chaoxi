using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
public static class HomeEstateOpticsBuild{
 public const string Path="Assets/Resources/ValleyPhotographicOptics.asset";
 public static void Build(){
 var v=AssetDatabase.LoadAssetAtPath<VolumeProfile>(Path);
 if(!v){v=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(v,Path);var d=v.Add<DepthOfField>(false);d.name="Still camera depth of field";d.mode.Override(DepthOfFieldMode.Bokeh);d.aperture.Override(2.8f);d.focalLength.Override(55);d.focusDistance.Override(4);AssetDatabase.AddObjectToAsset(d,v);EditorUtility.SetDirty(v);AssetDatabase.SaveAssets();}
 if(!v.TryGet<DepthOfField>(out var lens)||!lens.IsActive())throw new System.Exception("Camera optics profile unavailable");
 bool previous=PlayerSettings.resizableWindow;
 try{PlayerSettings.resizableWindow=true;Home3DShowcaseBuilder.BuildCleanEstateReview();}
 finally{PlayerSettings.resizableWindow=previous;Debug.Log("PREF38 temporary resizable build setting restored="+previous);} }
}