using UnityEngine;
using UnityEditor;
using Unity.Collections;
using System.Linq;
using System.Collections.Generic;
using static UnityEngine.Mathf;

public static partial class Home3DShowcaseBuilder {
 // Store the lowest surface of static furniture. Blur at three radii to approximate
 // diffuse visibility from floor points. No directional shadows or moving objects baked in.
 static void ContactBake(Transform root){
    const int width=1792,height=1280;const float density=50;
    const int nx=717,nz=512,ny=56;var solid=new byte[nx*nz*ny];
    var distances=Enumerable.Repeat(1f,width*height).ToArray();int models=0;
    foreach(var filter in Object.FindObjectsByType<MeshFilter>()){
        var r=filter.GetComponent<MeshRenderer>();
        if(!r||!r.enabled||!filter.sharedMesh||r.bounds.min.y>5.23f||r.bounds.max.y<2.74f)continue;
        string label=filter.transform.root.name;
        if(!label.StartsWith("Cottage • ")&&!label.StartsWith("Studio • ")&&label!="Estate • fitted joinery")continue;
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
    string path=NaturalDir+"Ground occlusion.asset";
    var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    if(!tex){tex=new Texture2D(width,height,TextureFormat.R8,true,true){wrapMode=TextureWrapMode.Clamp};AssetDatabase.CreateAsset(tex,path);}
    tex.SetPixelData(mask.Select(x=>(byte)RoundToInt(255*Clamp01(x))).ToArray(),0);tex.Apply();EditorUtility.SetDirty(tex);
    path=NaturalDir+"Ground contact.mat";
    var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
    if(!mat){mat=new Material(Shader.Find("Home/FurnitureContact"));AssetDatabase.CreateAsset(mat,path);}
    mat.SetTexture("_Visibility",tex);mat.SetTexture("_Area",FloorVisibility(solid,nx,nz,ny));EditorUtility.SetDirty(mat);
    var plane=new Mesh();
    plane.vertices=new[]{new Vector3(-23,2.66f,5),new Vector3(-23,2.66f,30.6f),new Vector3(12.84f,2.66f,30.6f),new Vector3(12.84f,2.66f,5)};
    plane.triangles=new[]{0,1,2,0,2,3};
    var shade=NaturalMesh(root,plane,mat,"Floor contact").GetComponent<MeshRenderer>();
    shade.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    var lampAsset=AssetDatabase.LoadAssetAtPath<Material>(MatDir+"/Lamp silk.mat");
    lampAsset.EnableKeyword("_EMISSION");
    lampAsset.SetColor("_EmissionColor",new Color(1.84f,.914f,.362f));
    lampAsset.SetTexture("_EmissionMap",lampAsset.mainTexture);
    lampAsset.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;
    EditorUtility.SetDirty(lampAsset);
    Debug.Log("GROUND_VISIBILITY models="+models+" max="+mask.Max());
 }
}

