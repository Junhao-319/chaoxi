using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(MeshFilter),typeof(MeshRenderer))]
public sealed class HomeEstateDetailLOD:MonoBehaviour{
 public Mesh detailed,original;
 public float enter=95,leave=112;
 public bool nearGround;
 MeshFilter filter;MeshRenderer visual;Camera eye;float next;bool high;
 void Start(){filter=GetComponent<MeshFilter>();visual=GetComponent<MeshRenderer>();eye=Camera.main;Refresh();}
 void Update(){if(Time.unscaledTime>=next){Refresh();next=Time.unscaledTime+.21f;}}
 void Refresh(){
    if(!eye||!filter||!visual)return;
    float d=visual.bounds.SqrDistance(eye.transform.position);
    if(nearGround){visual.forceRenderingOff=d>729;visual.shadowCastingMode=d<81?ShadowCastingMode.On:ShadowCastingMode.Off;return;}
    bool want=d<(high?leave*leave:enter*enter);
    if(want!=high){high=want;filter.sharedMesh=high?detailed:original;}
 }
}