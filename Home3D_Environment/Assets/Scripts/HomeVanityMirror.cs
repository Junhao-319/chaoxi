using UnityEngine;
using UnityEngine.Rendering.Universal;

[RequireComponent(typeof(MeshRenderer))]
public sealed class HomeVanityMirror:MonoBehaviour{
 public Shader surface;
 public Vector3 faceNormal=Vector3.left;
 Camera eye,reflection;
 Material glass,original;
 MeshRenderer target;
 RenderTexture view;
 Vector3 last;
 Quaternion facing;
 readonly Plane[] planes=new Plane[6];
 int lastFrame=-100;
 void Start(){
    target=GetComponent<MeshRenderer>();eye=Camera.main;
    if(!eye||!surface){enabled=false;return;}
    original=target.sharedMaterial;
 }
 void LateUpdate(){
    if(!eye||!target||!target.enabled||eye.orthographic)return;
    Vector3 p=eye.transform.position;
    var bounds=target.bounds;var n=faceNormal.sqrMagnitude>.5f?faceNormal.normalized:Vector3.left;
    var point=bounds.center+n*Vector3.Dot(bounds.extents,new Vector3(Mathf.Abs(n.x),Mathf.Abs(n.y),Mathf.Abs(n.z)));
    if(Vector3.Dot(p-point,n)<.045f||bounds.SqrDistance(p)>34)return;
    GeometryUtility.CalculateFrustumPlanes(eye,planes);
    if(!GeometryUtility.TestPlanesAABB(planes,bounds))return;
    int age=Time.frameCount-lastFrame;
    if(reflection&&(age<6||age<32&&(p-last).sqrMagnitude<.0001f&&Quaternion.Angle(eye.transform.rotation,facing)<.13f))return;
    if(!reflection){
        reflection=new GameObject("Local silver reflection"){hideFlags=HideFlags.HideAndDontSave}.AddComponent<Camera>();
        reflection.enabled=false;
        // Full-camera projection is captured; this resolution preserves actual detail within the small mirror aperture.
        view=new RenderTexture(1280,720,24,RenderTextureFormat.DefaultHDR){filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
        glass=new Material(surface);glass.SetTexture("_Vanity",view);target.sharedMaterial=glass;
    }
    reflection.CopyFrom(eye);reflection.enabled=false;
    reflection.targetTexture=view;reflection.allowMSAA=false;
    var data=reflection.GetUniversalAdditionalCameraData();
    data.renderShadows=bounds.SqrDistance(p)<12.25f;data.renderPostProcessing=false;
    data.requiresColorOption=CameraOverrideOption.Off;data.requiresDepthOption=CameraOverrideOption.Off;
    reflection.farClipPlane=18;
    float d=Vector3.Dot(n,point);
    var flip=Matrix4x4.identity;
    for(int a=0;a<3;a++){
        for(int b=0;b<3;b++)flip[a,b]=(a==b?1:0)-2*n[a]*n[b];
        flip[a,3]=2*d*n[a];
    }
    reflection.transform.position=flip.MultiplyPoint(p);
    reflection.worldToCameraMatrix=eye.worldToCameraMatrix*flip;
    reflection.ResetProjectionMatrix();
    reflection.cullingMatrix=reflection.projectionMatrix*reflection.worldToCameraMatrix;
    reflection.projectionMatrix=reflection.CalculateObliqueMatrix(reflection.worldToCameraMatrix.inverse.transpose*new Vector4(n.x,n.y,n.z,-d-.003f));
    bool invert=GL.invertCulling;
    try{
        target.enabled=false;GL.invertCulling=!invert;reflection.Render();
        glass.SetMatrix("_MirrorCapture",GL.GetGPUProjectionMatrix(reflection.projectionMatrix,true)*reflection.worldToCameraMatrix);
        glass.SetFloat("_Captured",1);
    }
    finally{target.enabled=true;GL.invertCulling=invert;}
    last=p;facing=eye.transform.rotation;lastFrame=Time.frameCount;
 }
 void OnDestroy(){
    if(target&&original)target.sharedMaterial=original;
    if(reflection)Destroy(reflection.gameObject);
    if(glass)Destroy(glass);
    if(view){view.Release();Destroy(view);}
 }
}