using UnityEngine;
using System.Collections.Generic;

// The rough cinder body remains in the ring after the actual interactable turns off the fire.
public sealed class HomeHearthEmber:MonoBehaviour{
 public Material source;public Light lamp;
 Material live;Color emission;float nominal,heat=1,last=-1;
 readonly List<MeshRenderer> parts=new();
 public float Heat=>heat;public float BurnStrength{get;set;}=1;
 void Start(){
    if(!source||!lamp){enabled=false;return;}
    nominal=lamp.intensity;emission=source.GetColor("_EmissionColor");live=new Material(source){name="Runtime ember cooling"};
    foreach(var r in GetComponentsInChildren<MeshRenderer>()){
        var materials=r.sharedMaterials;bool found=false;
        for(int i=0;i<materials.Length;i++)if(materials[i]==source){materials[i]=live;found=true;}
        if(found){r.sharedMaterials=materials;parts.Add(r);}
    }
 }
 void Update(){
    float rain=Mathf.Clamp01(Shader.GetGlobalFloat("_Rain"));float desired=lamp.enabled?BurnStrength*(1-.26f*rain):0;
    heat=Mathf.MoveTowards(heat,desired,Time.deltaTime*(lamp.enabled?.43f:.07f+.11f*rain));
    if(Mathf.Abs(heat-last)>.005f||heat==0&&last!=0){live.SetColor("_EmissionColor",emission*heat);last=heat;}
    if(lamp.enabled)lamp.intensity=nominal*(.26f+.74f*BurnStrength)*(.86f+.19f*Mathf.PerlinNoise(Time.time*2.4f,3.1f))*(.71f+.29f*heat);
 }
 void OnDestroy(){
    foreach(var r in parts)if(r){var mats=r.sharedMaterials;for(int i=0;i<mats.Length;i++)if(mats[i]==live)mats[i]=source;r.sharedMaterials=mats;}
    if(live)Destroy(live);
 }
}