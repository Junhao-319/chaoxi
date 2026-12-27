using UnityEngine;
using UnityEditor;
using Unity.Collections;
using System.Linq;
using System.Collections.Generic;
using static UnityEngine.Mathf;

public static partial class Home3DShowcaseBuilder {
 // Store the lowest surface of static furniture. Blur at three radii to approximate
 // diffuse visibility from floor points. No directional shadows or moving objects baked in.
 static void IContactBake(){
    const int width=1792,height=1280;const float density=50;
    const int nx=717,nz=512,ny=56;var solid=new byte[nx*nz*ny];
    var distances=Enumerable.Repeat(1f,width*height).ToArray();int models=0;
    foreach(var filter in Object.FindObjectsByType<MeshFilter>()){
        var r=filter.GetComponent<MeshRenderer>();
        if(!r||!r.enabled||!filter.sharedMesh||r.bounds.min.y>5.23f||r.bounds.max.y<2.74f)continue;
        string label=filter.transform.root.name;
        if(!label.StartsWith("Cottage • ")&&!label.StartsWith("Studio • ")&&label!="Estate • fitted joinery"&&label!="Interior decor H"&&label!="Interior craft F"&&label!="Interior craft G"&&label!="Life interior I")continue;
        var m=filter.sharedMesh;
        if(m.vertexCount<3)continue;
        using var data=MeshUtility.AcquireReadOnlyMeshData(m);
        using var positions=new NativeArray<Vector3>(m.vertexCount,Allocator.Temp);
        data[0].GetVertices(positions);var v=positions;
        var world=filter.transform.localToWorldMatrix;
        for(int i=0;i<v.Length;i++){
            Vector3 p=world.MultiplyPoint3x4(v[i]);
            v[i]=new Vector3((p.x+23)*density,p.y-2.59f,(p.z-5)*density);
        }
        for(int sub=0;sub<m.subMeshCount;sub++){
            if(m.GetTopology(sub)!=MeshTopology.Triangles)continue;
            using var idx=new NativeArray<int>((int)m.GetIndexCount(sub),Allocator.Temp);
            data[0].GetIndices(idx,sub);
            for(int i=0;i<idx.Length;i+=3){
                var a=v[idx[i]];var b=v[idx[i+1]];var c=v[idx[i+2]];
                if(Min(a.y,Min(b.y,c.y))>2.75f||Max(a.y,Max(b.y,c.y))<.064f)continue;
                var lo=Vector3.Min(a,Vector3.Min(b,c));var hi=Vector3.Max(a,Vector3.Max(b,c));
                b-=a;c-=a;
                float area=b.x*c.z-b.z*c.x;
                if(Abs(area)<.001f)continue;
                int maxZ=Min(height-1,CeilToInt(hi.z)),maxX=Min(width-1,CeilToInt(hi.x));
                for(int z=Max(0,FloorToInt(lo.z));z<=maxZ;z++)
                for(int x=Max(0,FloorToInt(lo.x));x<=maxX;x++){
                    float s=((x-a.x)*c.z-(z-a.z)*c.x)/area,t=((z-a.z)*b.x-(x-a.x)*b.z)/area;
                    if(s<0||t<0||s+t>1)continue;
                    float h=Max(0,a.y+s*b.y+t*c.y);
                    int k=z*width+x;
                    if(h<.82f)distances[k]=Min(distances[k],h);
                    int layer=(int)(h*20);
                    if(layer<2||layer>=ny)continue;
                    int cell=(int)(x*.4f)+nx*((int)(z*.4f)+nz*layer);
                    solid[cell]=solid[cell-nx*nz]=1;
                }
            }
        }
        models++;
    }
    var mask=new float[width*height];var work=new float[mask.Length];var tmp=new float[mask.Length];
    void Blur(int radius){
        float factor=1f/(2*radius+1);
        for(int row=0;row<height;row++){
            int start=row*width;float sum=0;
            for(int x=-radius;x<width;x++){
                if(x+radius<width)sum+=work[start+x+radius];
                if(x-radius>0)sum-=work[start+x-radius-1];
                if(x>=0)tmp[start+x]=sum*factor;
            }
        }
        for(int x=0;x<width;x++){
            float sum=0;
            for(int z=-radius;z<height;z++){
                if(z+radius<height)sum+=tmp[(z+radius)*width+x];
                if(z-radius>0)sum-=tmp[(z-radius-1)*width+x];
                if(z>=0)work[z*width+x]=sum*factor;
            }
        }
    }
    foreach(var pair in new[]{(2,.14f,.32f),(7,.48f,.35f),(17,1f,.32f)}){
        for(int k=0;k<mask.Length;k++)work[k]=Clamp01(1-distances[k]/pair.Item2);
        Blur(pair.Item1);Blur(pair.Item1);
        for(int k=0;k<mask.Length;k++)mask[k]+=work[k]*pair.Item3;
    }
    string path=LifeIDir+"Ground occlusion.asset";
    var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    if(!tex){tex=new Texture2D(width,height,TextureFormat.R8,true,true){wrapMode=TextureWrapMode.Clamp};AssetDatabase.CreateAsset(tex,path);}
    tex.SetPixelData(mask.Select(x=>(byte)RoundToInt(255*Clamp01(x))).ToArray(),0);tex.Apply();EditorUtility.SetDirty(tex);
    path=LifeIDir+"Ground contact.mat";
    var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
    if(!mat){mat=new Material(Shader.Find("Home/FurnitureContact"));AssetDatabase.CreateAsset(mat,path);}
    mat.SetTexture("_Visibility",tex);mat.SetTexture("_Area",IFloorVisibility(solid,nx,nz,ny));EditorUtility.SetDirty(mat);
    GameObject.Find("Estate • natural surfaces").transform.Find("Floor contact").GetComponent<MeshRenderer>().sharedMaterial=mat;
    Debug.Log("GROUND_VISIBILITY models="+models+" max="+mask.Max());
 }
}


public static partial class Home3DShowcaseBuilder{
 // Project the static furniture voxel grid toward window and ceiling apertures.
 // Dynamic sun, door, actors and local point shadows remain in the live render.
 static Texture2D IFloorVisibility(byte[] solid,int nx,int nz,int ny){
    var key=LifeIDir+"Area visibility.asset";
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
    var disk=Enumerable.Range(0,13).Select(i=>new Vector2(Cos(i*2.4f),Sin(i*2.4f))*Sqrt((i+.5f)/13)).ToArray();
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

public static partial class Home3DShowcaseBuilder {
 static void IReflectedLight(){
    const int nx=258,ny=42,nz=174;
    const float res=7.5f;
    var origin=new Vector3(-22.2f,2.5f,5.8f);
    var grid=new Color[nx*ny*nz];
    // Separate the two wall axes to ignore the receiving wall's own footprint.
    void Stamp(Bounds b,float radius,int channel,float power){
        var lo=(b.min-origin-Vector3.one*radius)*res;
        var hi=(b.max-origin+Vector3.one*radius)*res;
        for(int z=Max(0,(int)lo.z);z<Min(nz,CeilToInt(hi.z));z++)
        for(int y=Max(0,(int)lo.y);y<Min(ny,CeilToInt(hi.y));y++)
        for(int x=Max(0,(int)lo.x);x<Min(nx,CeilToInt(hi.x));x++){
            Vector3 p=origin+new Vector3(x+.5f,y+.5f,z+.5f)/res;
            float u=1-Clamp01(Sqrt(b.SqrDistance(p))/radius);
            if(u<=0)continue;
            int k=x+nx*(y+ny*z);
            float weight=u*u*power;
            if(channel<0){
                grid[k].r=Max(grid[k].r,weight);grid[k].g=Max(grid[k].g,weight);
            }else if(channel<2)grid[k][channel]=Max(grid[k][channel],weight);
            else grid[k][channel]=Clamp01(grid[k][channel]+weight);
        }
    }
    Physics.SyncTransforms();
    int objects=0;
    foreach(var c in Object.FindObjectsByType<BoxCollider>()){
        if(c.gameObject.layer!=9||c.isTrigger||!c.enabled)continue;
        var b=c.bounds;
        if(b.max.y<2.85f||b.min.y>7.7f)continue;
        if(c.name=="Wall"){
            Stamp(b,1.22f,b.size.x<b.size.z?0:1,.65f);continue;
        }
        if(c.name=="Jamb"||b.size.x>4||b.size.z>4||b.size.y>3.1f||c.GetComponentInParent<Home3DInteractable>()?.action==Home3DInteractable.Kind.Door)continue;
        if(b.center.x< -22||b.center.x>12||b.center.z<6||b.center.z>28.7f)continue;
        Stamp(b,.95f,-1,.61f);objects++;
    }
    int windows=0;
    foreach(var mf in GameObject.Find("Cedar cottage").GetComponentsInChildren<MeshFilter>()){
        if(mf.name!="WarmWindowGlass")continue;
        var mesh=mf.sharedMesh;var v=mesh.vertices;var t=mesh.triangles;
        for(int i=0;i<t.Length;i+=3){
            var face=new Bounds(mf.transform.TransformPoint(v[t[i]]),Vector3.zero);
            face.Encapsulate(mf.transform.TransformPoint(v[t[i+1]]));face.Encapsulate(mf.transform.TransformPoint(v[t[i+2]]));
            if(face.center.y>6||face.size.y<.4f||Max(face.size.x,face.size.z)<.5f)continue;
            Stamp(face,4.35f,2,.227f);windows++;
        }
    }
    foreach(var l in Object.FindObjectsByType<Light>()){
        if(l.name!="Candlelight")continue;
        var p=l.transform.position;
        if(p.x< -22||p.x>12||p.z<6||p.z>28.7f)continue;
        Stamp(new Bounds(p,Vector3.one*.36f),Min(6.3f,l.range+1),3,Min(.85f,.28f+l.intensity*.103f));
    }
    var pixels=System.Array.ConvertAll(grid,c=>(Color32)c);
    string path=LifeIDir+"Room transport.asset";
    var field=AssetDatabase.LoadAssetAtPath<Texture3D>(path);
    if(!field){
        field=new Texture3D(nx,ny,nz,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        AssetDatabase.CreateAsset(field,path);
    }
    field.SetPixels32(pixels);field.Apply();EditorUtility.SetDirty(field);
    path=LifeIDir+"Room bounce.mat";
    var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
    if(!mat){mat=new Material(Shader.Find("Home/DecorRoomBounce"));AssetDatabase.CreateAsset(mat,path);}
    mat.SetTexture("_Field",field);EditorUtility.SetDirty(mat);
    foreach(var r in GameObject.Find("Estate • natural surfaces").GetComponentsInChildren<MeshRenderer>())if(r.name=="Reflected wash")r.sharedMaterial=mat;
    Debug.Log($"LIGHT_FIELD objects={objects} windowFaces={windows}");
 }
}



