using System;using System.IO;using UnityEngine;
public sealed class HomePlayTake:IDisposable{
 Camera cam;RenderTexture rt;Texture2D frame;string dir;int count;public int Count=>count;public HomePlayTake(Camera c,string key){cam=c;dir=Path.Combine(HomeDomesticUse.AuditDirectory(),key);if(Directory.Exists(dir))throw new IOException("Existing native take protected: "+dir);Directory.CreateDirectory(dir);rt=new RenderTexture(800,450,24);rt.Create();frame=new Texture2D(800,450,TextureFormat.RGB24,false);}
 public void Frame(){var old=cam.targetTexture;var active=RenderTexture.active;try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;frame.ReadPixels(new Rect(0,0,800,450),0,0);frame.Apply(false);File.WriteAllBytes(Path.Combine(dir,(count++).ToString("D5")+".jpg"),frame.EncodeToJPG(78));}finally{cam.targetTexture=old;RenderTexture.active=active;}}
 public void Dispose(){if(rt)rt.Release();if(rt)UnityEngine.Object.Destroy(rt);if(frame)UnityEngine.Object.Destroy(frame);}
}
