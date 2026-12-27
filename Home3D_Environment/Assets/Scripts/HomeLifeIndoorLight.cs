using UnityEngine;
// Local secondary diffuse return from the actual window apertures. No global exposure or weather change.
public sealed class HomeLifeIndoorLight:MonoBehaviour {
    public Light[] returns;
    public Light entryLight;
    public MeshRenderer shadeRenderer;
    MaterialPropertyBlock shadeBlock;
    float lastGlow=-1;
    float[] original, blend;
    bool initialized;
    Vector3 priorEye;
    Transform eye;
    void Awake(){
        if(returns==null)return;original=new float[returns.Length];blend=new float[returns.Length];
        for(int i=0;i<returns.Length;i++){if(returns[i]){original[i]=returns[i].intensity;returns[i].enabled=false;}}
    }
    void LateUpdate(){
        if(entryLight && shadeRenderer){
            float glow=entryLight.enabled?Mathf.Clamp01(entryLight.intensity/2.07f):0;
            if(Mathf.Abs(lastGlow-glow)>.002f || (glow==0 && lastGlow!=0)){
                shadeBlock??=new MaterialPropertyBlock();
                shadeRenderer.GetPropertyBlock(shadeBlock,1);
                shadeBlock.SetColor("_EmissionColor",new Color(1.42f,.84f,.34f)*glow);
                shadeRenderer.SetPropertyBlock(shadeBlock,1);
                lastGlow=glow;
            }
        }
        if(returns==null||original==null)return;
        if(!eye&&Camera.main)eye=Camera.main.transform;
        if(!eye)return;
        var p=eye.position;
        bool overhead=p.y>20f;
        bool inside=overhead||Home3DEnvironmentController.Sheltered(p);
        if(overhead)p.y=4.2f;
        float step=!initialized||(priorEye-p).sqrMagnitude>4f?1f:1f-Mathf.Exp(-Time.unscaledDeltaTime*8f);
        initialized=true;priorEye=p;
        var flux=Shader.GetGlobalVector("_InteriorFlux");
        int first=-1,second=-1;float a=float.MaxValue,b=float.MaxValue;
        for(int i=0;i<returns.Length;i++){
            if(!returns[i])continue;
            var d=p-returns[i].transform.position;float q=d.sqrMagnitude;
            if(Vector3.Dot(d,returns[i].transform.forward)<-.8f)q+=19;
            if(q<a){b=a;second=first;a=q;first=i;}else if(q<b){b=q;second=i;}
        }
        for(int i=0;i<returns.Length;i++){
            var l=returns[i];if(!l)continue;
            float d=(l.transform.position-p).sqrMagnitude;
            float fade=inside&&(overhead||i==first||i==second)?1-Mathf.SmoothStep(0,1,(d-40f)/54f):0;
            if(overhead)fade=.45f;
            blend[i]=Mathf.Lerp(blend[i],fade,step);
            float power=original[i]*Mathf.Clamp01(flux.x)*blend[i];
            l.intensity=power;l.enabled=power>.015f;
        }
    }
}
