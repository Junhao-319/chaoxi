using UnityEngine;
using UnityEngine.Rendering.Universal;

public class HomePondReflection : MonoBehaviour
{
    public Renderer water;
    public int interval=3;
    Camera mirror;
    RenderTexture texture;
    MaterialPropertyBlock projection;
    readonly Plane[] planes=new Plane[6];
    Camera main;
    Vector3 lastEye;
    Quaternion lastRotation;
    int lastFrame;
    public int lastDraw {get;private set;}=-1;
    void LateUpdate(){
        var p=transform.position;
        if(!main)main=GetComponent<Camera>();
        if(!water||!water.enabled)return;
        if(mirror){
            int age=Time.frameCount-lastFrame;
            bool indoors=p.x>-22&&p.x<12&&p.z>5.1f&&p.z<29&&p.y<7.6f;
            bool bank=(p-water.transform.position).sqrMagnitude<155;
            // Keep full detail by the shore. Skip hidden water behind solid floors.
            if(indoors&&interval>=7&&p.z>8.8f&&transform.forward.z>0)return;
            if(age<(indoors?18:bank?Mathf.Max(2,interval*2/3):interval))return;
            if(age<30&&(p-lastEye).sqrMagnitude<.0025f&&Quaternion.Angle(transform.rotation,lastRotation)<.25f)return;
            GeometryUtility.CalculateFrustumPlanes(main,planes);
            if(!GeometryUtility.TestPlanesAABB(planes,water.bounds))return;
        }
        Draw();
        lastFrame=lastDraw=Time.frameCount;lastEye=p;lastRotation=transform.rotation;
    }
    public void Draw()
    {
        if(!mirror){
            mirror=new GameObject("Pond reflection"){hideFlags=HideFlags.HideAndDontSave}.AddComponent<Camera>();
            int w=Application.isPlaying?(interval>=10?640:interval>=7?960:1216):1216;
            texture=new RenderTexture(w,w*9/16,24,RenderTextureFormat.DefaultHDR);
            projection=new MaterialPropertyBlock();
            var props=projection;
            props.SetTexture("_Reflection",texture);
            water.SetPropertyBlock(props);
        }
        var source=GetComponent<Camera>();
        mirror.CopyFrom(source);
        mirror.enabled=false;
        var data=mirror.GetUniversalAdditionalCameraData();
        data.renderShadows=false;data.renderPostProcessing=false;
        bool economical=Application.isPlaying&&interval>=7;
        data.requiresColorOption=CameraOverrideOption.Off;
        data.requiresDepthOption=CameraOverrideOption.Off;
        mirror.allowMSAA=false;
        mirror.farClipPlane=economical?38:84;
        if(economical){
            // The mirrored view never needs the rooms behind the opaque cottage.
            mirror.cullingMask&=~(1<<13);
        }
        mirror.cullingMask&=~(1<<13);if(economical&&Vector3.Distance(water.transform.position,source.transform.position)>16)mirror.cullingMask&=~(1<<12);
        mirror.targetTexture=texture;
        float y=water.transform.position.y;
        var flip=Matrix4x4.TRS(Vector3.up*(2*y),Quaternion.identity,new Vector3(1,-1,1));
        mirror.transform.position=flip.MultiplyPoint(transform.position);
        mirror.worldToCameraMatrix=source.worldToCameraMatrix*flip;
        mirror.ResetProjectionMatrix();
        // Oblique projection can push the far plane out to infinity. Bound culling separately.
        mirror.cullingMatrix=mirror.projectionMatrix*mirror.worldToCameraMatrix;
        mirror.projectionMatrix=mirror.CalculateObliqueMatrix(mirror.worldToCameraMatrix.inverse.transpose*new Vector4(0,1,0,-y-.005f));
        // A reflection may be several frames old. Sample it in the camera space in which it was rendered.
        var terrain=Terrain.activeTerrain;
        bool drawGrass=terrain&&terrain.drawTreesAndFoliage;
        bool prev=GL.invertCulling;
        try{
            if(economical&&drawGrass)terrain.drawTreesAndFoliage=false;
            water.enabled=false;
            GL.invertCulling=!prev;
            mirror.Render();
            var gpu=GL.GetGPUProjectionMatrix(mirror.projectionMatrix,true);
            water.GetPropertyBlock(projection);
            projection.SetMatrix("_PondCapture",gpu*mirror.worldToCameraMatrix);
            water.SetPropertyBlock(projection);
        }finally{
            GL.invertCulling=prev;water.enabled=true;
            if(economical&&drawGrass)terrain.drawTreesAndFoliage=true;
        }
    }
    void OnDisable(){
        if(mirror)DestroyImmediate(mirror.gameObject);
        if(texture)DestroyImmediate(texture);
    }
}
