using UnityEngine;
using UnityEditor;
using System.Linq;
using System.Collections.Generic;
using static UnityEngine.Mathf;

public static partial class Home3DShowcaseBuilder{
 // Project the static furniture voxel grid toward window and ceiling apertures.
 // Dynamic sun, door, actors and local point shadows remain in the live render.
 static Texture2D FloorVisibility(byte[] solid,int nx,int nz,int ny){
    var key=NaturalDir+"Area visibility.asset";
    var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(key);
    if(!tex){tex=new Texture2D(nx,nz,TextureFormat.RGBA32,true,true){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=6};AssetDatabase.CreateAsset(tex,key);}
    Vector3 Cell(Vector3 p)=>new Vector3((p.x+23)*20,(p.y-2.59f)*20,(p.z-5)*20);
    var ports=new[]{new Vector3(-10.82f,4.76f,6.44f),new Vector3(.82f,4.76f,6.44f),new Vector3(-17.53f,4.71f,6.4f),new Vector3(-21.5f,4.67f,12.35f),new Vector3(-21.51f,4.74f,22.9f),new Vector3(-14.8f,4.68f,28.12f),new Vector3(-5.84f,4.74f,28.12f),new Vector3(7.56f,4.71f,28.1f),new Vector3(11.51f,4.77f,23.69f),new Vector3(11.51f,4.7f,14.53f),new Vector3(7.44f,4.7f,6.37f)}.Select(Cell).ToArray();
    var lamps=Object.FindObjectsByType<Light>().Where(l=>l.name=="Candlelight"&&l.transform.position.y>4.49f).Select(l=>Cell(l.transform.position)).ToArray();
    if(lamps.Length==0)throw new System.Exception("Missing ceiling lights");
    int Zone(Vector3 p){
        float x=p.x/20-23,z=p.z/20+5;
        if(x>3.5f)return z<11.67f?4:z<17.34f?5:6;
        return z<17.34f?(x< -13.51f?0:1):(x< -7.8f?2:3);
    }
    Vector3 Nearest(Vector3 p,Vector3[] set){
        int area=Zone(p);float best=float.MaxValue;Vector3 hit=set[0];
        foreach(var q in set){
            float cost=(p-q).sqrMagnitude+(Zone(q)==area?0:400000);
            if(cost<best){best=cost;hit=q;}
        }
        return hit;
    }
    var disk=Enumerable.Range(0,19).Select(i=>new Vector2(Cos(i*2.4f),Sin(i*2.4f))*Sqrt((i+.5f)/19)).ToArray();
    var result=new Color32[nx*nz];
    System.Threading.Tasks.Parallel.For(0,nz,new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=6},z=>{
        float Occlusion(Vector3 p,Vector3 c,bool window){
            var side=new Vector3(c.z-p.z,0,p.x-c.x).normalized;
            float shade=0;
            foreach(var sample in disk){
                var d=c-p+side*sample.x*(window?28:11)+(window?Vector3.up:Vector3.Cross(Vector3.up,side))*sample.y*(window?16:11);
                int steps=(int)System.Math.Max(System.Math.Abs(d.y),System.Math.Max(System.Math.Abs(d.x),System.Math.Abs(d.z)))+1;
                d/=steps;
                Vector3 v=p;
                for(int i=1;i<steps&&i<104;i++){
                    v+=d;
                    int u=(int)v.x,w=(int)v.z,h=(int)v.y;
                    if((uint)u>=nx||(uint)w>=nz||(uint)h>=ny)break;
                    if(solid[u+nx*(w+nz*h)]==0)continue;
                    shade+=1-i/(float)steps*.62f;break;
                }
            }
            return shade/disk.Length;
        }
        for(int x=0;x<nx;x++){
            var p=new Vector3(x+.5f,1.02f,z+.5f);
            var win=Nearest(p,ports);var lamp=Nearest(p,lamps);
            float a=Occlusion(p,win,true),b=Occlusion(p,lamp,false);
            float day=1/(1+(win-p).sqrMagnitude*.000119f);
            float warm=1/(1+(lamp-p).sqrMagnitude*.000208f);
            result[x+z*nx]=new Color32((byte)(a*255),(byte)(b*255),(byte)(day*255),(byte)(warm*255));
        }
    });
    tex.SetPixels32(result);tex.Apply();EditorUtility.SetDirty(tex);
    Debug.Log("AREA_VISIBILITY lamps="+lamps.Length+" cells="+solid.Count(v=>v!=0));
    return tex;
 }
}
