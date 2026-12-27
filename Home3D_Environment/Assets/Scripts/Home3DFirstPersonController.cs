using UnityEngine;
using UnityEngine.InputSystem;

public class Home3DFirstPersonController : MonoBehaviour
{
    public bool menu;
    public bool seated,justLocked;
    float yaw,pitch,speed;
    float heading;
    public void SyncView(){heading=yaw=transform.eulerAngles.y;pitch=Mathf.DeltaAngle(0,transform.eulerAngles.x);speed=0;}
    void Start(){
        previous=transform.position;
        yaw=transform.eulerAngles.y;
        pitch=Mathf.DeltaAngle(0,transform.eulerAngles.x);
        Lock(true);
    }
    void Lock(bool active){
        Cursor.lockState=active?CursorLockMode.Locked:CursorLockMode.None;
        Cursor.visible=!active;
        speed=0;
    }
    void OnApplicationFocus(bool focused){if(!focused)Lock(false);}
    Vector3 previous;
    float lastStep=-10;
    void OnDisable(){
        Shader.SetGlobalVector("_Home3DPlayerPos",Vector4.zero);
        Shader.SetGlobalVector("_Home3DRelease",Vector4.zero);
        Lock(false);
    }
    internal void Look(Vector2 look){
        yaw+=look.x;pitch=Mathf.Clamp(pitch-look.y,-82,82);
        if(seated)yaw=heading+Mathf.Clamp(yaw-heading,-119,119);
        transform.rotation=Quaternion.Euler(pitch,yaw,0);
    }
    void Update(){
        var feet=transform.position;
        bool walking=Application.isPlaying && !seated && (feet.x!=previous.x || feet.z!=previous.z);
        Shader.SetGlobalVector("_Home3DPlayerPos",new Vector4(feet.x,feet.y-1.63f,feet.z,walking?1.3f:0));
        if(walking)lastStep=Time.time;
        float rebound=walking?0:1-Mathf.SmoothStep(0,1,(Time.time-lastStep)/.42f);
        Shader.SetGlobalVector("_Home3DRelease",new Vector4(feet.x,feet.y-1.63f,feet.z,rebound));
        previous=feet;
        justLocked=false;
        var k=Keyboard.current;
        var m=Mouse.current;
        if(menu||!Application.isFocused||k==null||m==null)return;
        if(k.escapeKey.wasPressedThisFrame)Lock(false);
        if(Cursor.lockState!=CursorLockMode.Locked){
            if(m.leftButton.wasPressedThisFrame){Lock(true);justLocked=true;}
            return;
        }
        
        Vector2 look=m.delta.ReadValue()*.095f;
        Look(look);
        if(seated)return;
        float dt=Mathf.Min(.04f,Time.deltaTime);
        speed=Mathf.MoveTowards(speed,k.shiftKey.isPressed?8:3.05f,9*dt);
        var move=new Vector3(k.dKey.ReadValue()-k.aKey.ReadValue(),0,k.wKey.ReadValue()-k.sKey.ReadValue());
        EstateMoveWorld(Quaternion.Euler(0,yaw,0)*move.normalized*speed*dt,dt);
    }
    // One real movement implementation used by input and the opt-in estate navigation audit.
    internal bool EstateMoveWorld(Vector3 movement,float dt){
        Vector3 p=transform.position+movement;
        p.x=Mathf.Clamp(p.x,-76,76);p.z=Mathf.Clamp(p.z,-76,76);
        bool Blocked(Vector3 at)=>Physics.CheckCapsule(at-Vector3.up*1.22f,at-Vector3.up*.08f,.215f,1<<9,QueryTriggerInteraction.Ignore);
        if(Blocked(p)){
            var slide=p;slide.x=transform.position.x;
            if(!Blocked(slide))p=slide;
            else {p.z=transform.position.z;if(Blocked(p))return false;}
        }
        float h=Terrain.activeTerrain.SampleHeight(p);
        if(Physics.Raycast(new Vector3(p.x,4.4f,p.z),Vector3.down,out var hit,5,1<<8))h=Mathf.Max(h,hit.point.y);
        if(h<1.78f)return false;
        p.y=Mathf.Lerp(p.y,h+1.63f,1-Mathf.Exp(-16*dt));
        transform.position=p;
        return true;
    }
}

