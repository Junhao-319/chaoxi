using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

// A close inspection borrows the camera without releasing an existing seat.
public abstract class Home3DTableSession : MonoBehaviour {
    protected Camera eye;
    protected Home3DFirstPersonController player;
    Pose prior;
    float fov,near;
    public bool Active {get; private set;}
    protected abstract void ReturnItems();
    protected abstract void Operate(Keyboard k,Mouse m,float dt);
    protected void Begin(Pose view,float lens){
        if(Active)return;
        eye=GetComponent<Camera>();
        player=GetComponent<Home3DFirstPersonController>();
        prior=new Pose(transform.position,transform.rotation);
        fov=eye.fieldOfView;near=eye.nearClipPlane;
        player.menu=true;Active=true;
        transform.SetPositionAndRotation(view.position,view.rotation);
        eye.fieldOfView=lens;eye.nearClipPlane=.022f;
    }
    public void InputFrame(){
        var k=Keyboard.current;var m=Mouse.current;
        if(!Application.isFocused||k==null||m==null||Cursor.lockState!=CursorLockMode.Locked||
            k.escapeKey.wasPressedThisFrame||k.eKey.wasPressedThisFrame){Close();return;}
        Operate(k,m,Mathf.Min(.05f,Time.deltaTime));
    }
    public void Close(){
        if(!Active)return;
        Active=false;
        try{ReturnItems();}
        finally{
            if(eye){eye.fieldOfView=fov;eye.nearClipPlane=near;}
            transform.SetPositionAndRotation(prior.position,prior.rotation);
            if(player)player.menu=false;
        }
    }
    protected virtual void OnDisable()=>Close();
    protected void OnApplicationFocus(bool focus){if(!focus)Close();}
    protected void OnApplicationPause(bool pause){if(pause)Close();}
}

// Validate before replacing any data. Future schemas are left untouched.
public sealed class Home3DStateFile<T> where T:class,new(){
    readonly string path;
    readonly Func<T,bool> valid;
    public bool Locked {get;private set;}
    public Home3DStateFile(string path,Func<T,bool> valid){this.path=path;this.valid=valid;}
    public T Read(){
        if(!File.Exists(path))return new T();
        try{
            var data=JsonUtility.FromJson<T>(File.ReadAllText(path));
            if(data!=null&&valid(data))return data;
        }catch(Exception e){Debug.LogWarning(e.Message);}
        Locked=true;
        Debug.LogWarning("Unrecognized save, left unchanged: "+Path.GetFileName(path));
        return new T();
    }
    public bool Write(T value){
        if(Locked||!valid(value))return false;
        try{
            File.WriteAllText(path+".tmp",JsonUtility.ToJson(value));
            if(File.Exists(path))File.Replace(path+".tmp",path,path+".bak");
            else File.Move(path+".tmp",path);
            return true;
        }catch(Exception e){Debug.LogWarning(e.Message);return false;}
    }
}
