using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;
using static UnityEngine.Mathf;
public static partial class Home3DShowcaseBuilder {
 public static void RefreshSprigs(){
    var scene=EditorSceneManager.OpenScene(ScenePath);
    var src=AssetDatabase.LoadAssetAtPath<Mesh>(MatDir+"/Leaf sprays.asset");
    var crowns=Object.FindObjectsByType<MeshFilter>().Where(f=>f.name=="Crown").OrderBy(f=>f.transform.position.x).ToArray();
    if(!src||crowns.Length==0)throw new System.Exception("Missing orchard");
    var library=new Dictionary<int,Mesh>();
    int changed=0;
    foreach(var f in crowns){
        var r=f.GetComponent<MeshRenderer>();var p=r.bounds.center;
        if(Abs(p.x)>42||Abs(p.z)>46)continue;
        var up=f.transform.InverseTransformDirection(Vector3.up).normalized;
        int seed=Mathf.Abs(Mathf.RoundToInt(p.x*31+p.z*17))%3;
        if(!library.TryGetValue(seed,out var mesh)){
            mesh=StoreNatural(Sprigs(src,up,seed),"Orchard twigs "+seed);library.Add(seed,mesh);
            Debug.Log($"SPRIG variant={seed} up={up} tris={mesh.triangles.Length/3} size={mesh.bounds.size:F4}");
        }
        f.sharedMesh=mesh;changed++;
    }
    Debug.Log($"SPRIG crowns={changed}/{crowns.Length}");
    AssetDatabase.SaveAssets();
    if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("Scene save failed");
    BuildWindowsPlayer();
 }
 static Mesh Sprigs(Mesh source,Vector3 up,int seed){
    var vertices=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
    var colors=new List<Color>();var tangents=new List<Vector4>();
    var bladeUV=new List<Vector4>();
    var p=source.vertices;var normal=source.normals;
    var rng=new System.Random(4832+seed);
    float R(float a,float b)=>Lerp(a,b,(float)rng.NextDouble());
    // Each rectangle encloses one intact leaf on the source atlas, in top-left coordinates.
    var rects=new[]{new Rect(59,5,74,149),new Rect(80,218,62,166),new Rect(260,4,60,157)};
    void Pair(Vector3 center,Vector3 across,Vector3 n,float width,float u0,float u1,float y,Color data,bool join,float along=0){
        int a=vertices.Count;
        bladeUV.Add(new Vector4(0,along,0,1));bladeUV.Add(new Vector4(1,along,0,1));
        vertices.Add(center-across*width);vertices.Add(center+across*width);
        uv.Add(new Vector2(u0,y));uv.Add(new Vector2(u1,y));
        for(int s=-1;s<=1;s+=2){
            normals.Add((n+across*(.14f*s)).normalized);
            tangents.Add(new Vector4(across.x,across.y,across.z,1));colors.Add(data);
        }
        if(join)tri.AddRange(new[]{a-2,a-1,a,a,a-1,a+1});
    }
    for(int i=0;i<p.Length;i+=8){
        var anchor=(p[i]+p[i+3])*.5f;
        var outwards=normal[i].normalized;
        var lateral=(p[i+1]-p[i]).normalized;
        float span=Vector3.Distance(p[i],p[i+1]);
        var axis=(lateral*R(-1,1)+outwards*.91f+up*R(-.28f,.66f)).normalized;
        var side=Vector3.Cross(up,axis).normalized;
        if(side.sqrMagnitude<.1f)side=lateral;
        var start=anchor-axis*span*.47f;
        var end=anchor+axis*span*.51f;
        var wood=new Color(.5f,.4f,.3f,.8f);
        Pair(start,side,outwards,.009f*span,-2,-1,0,wood,false);
        Pair(end,side,outwards,.003f*span,-2,-1,1,wood,true);
        for(int j=0;j<7;j++){
            float w=j==6?1:(j+.3f)*.151f;
            var origin=Vector3.Lerp(start,end,w);
            var dir=(axis*R(.39f,.84f)+side*(j==6?0:j%2==0?1:-1)+up*R(-.46f,.63f)).normalized;
            var across=Vector3.Cross(dir,up).normalized;
            across=Quaternion.AngleAxis(R(-63,63),dir)*across;
            var surface=Vector3.Cross(across,dir).normalized;
            var rect=rects[rng.Next(rects.Length)];
            float length=span*R(.337f,.508f);
            float width=length*rect.width/rect.height*R(.468f,.59f);
            float sag=length*R(.08f,.33f);
            var variation=new Color(R(.32f,.98f),R(.08f,.96f),R(.36f,.97f),1);
            for(int k=0;k<=2;k++){
                float t=k*.5f;
                var center=origin+dir*length*t+surface*(sag*t*(1-t))-up*(sag*t*t*.48f);
                var n=(surface*.71f+outwards*.47f+dir*((2*t-1)*sag/length)).normalized;
                float roll=(variation.b-.63f)*89f*t;
                var twist=Quaternion.AngleAxis(roll,dir);
                Pair(center,twist*across,twist*n,width,rect.xMin/384,rect.xMax/384,1-Lerp(rect.yMax,rect.yMin,t)/384,variation,k!=0,t);
            }
        }
    }
    var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
    mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uv);mesh.SetUVs(1,bladeUV);mesh.SetColors(colors);mesh.SetTangents(tangents);mesh.SetTriangles(tri,0);mesh.RecalculateBounds();return mesh;
 }
}
