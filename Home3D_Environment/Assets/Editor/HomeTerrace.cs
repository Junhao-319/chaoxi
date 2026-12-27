using UnityEngine;
using UnityEditor;
using System.Linq;
using System.Collections.Generic;
using static UnityEngine.Mathf;
public static partial class Home3DShowcaseBuilder {
 static void TerracePass(){
    const string label="Porch fittings";
    var root=GameObject.Find(label);
    bool first=!root;
    if(first)root=new GameObject(label);
    var floor=GameObject.Find("Cedar cottage").transform.Find("Her home • porch deck");
    var height=floor.Find("Wood").GetComponent<Renderer>().bounds.max.y;
    var step=floor.Find("Stone").GetComponent<MeshFilter>();
    Vector3 bench=new(-6.72f,2.015f,-1.09f);
    var old=new Vector3(-4.84f,2.03f,-1.64f);
    var can=new Vector3(-7.39f,height,2.29f);
    const float width=1.706f;
    if(first){
        // The two stair courses are separate from the continuous stone foundation.
        void Edit(MeshFilter f,string id,System.Func<Vector3,Vector3> map){
            var m=Object.Instantiate(f.sharedMesh);
            var v=m.vertices;
            for(int j=0;j<v.Length;j++)v[j]=f.transform.InverseTransformPoint(map(f.transform.TransformPoint(v[j])));
            m.vertices=v;m.RecalculateBounds();m.RecalculateTangents();
            f.sharedMesh=StoreNatural(m,"Terrace "+id);
        }
        // Keep the upper plinth intact, including the edges at z=0.
        var stone=Object.Instantiate(step.sharedMesh);
        var verts=stone.vertices;
        var ids=stone.triangles;
        var wall=new List<int>();
        for(int j=0;j<ids.Length;j+=3){
            var a=step.transform.TransformPoint(verts[ids[j]]);
            var b=step.transform.TransformPoint(verts[ids[j+1]]);
            var c=step.transform.TransformPoint(verts[ids[j+2]]);
            if(Min(a.z,Min(b.z,c.z))<-.02f||Max(a.z,Max(b.z,c.z))<.3f&&Max(a.y,Max(b.y,c.y))<2.42f&&Min(a.y,Min(b.y,c.y))>1.995f)continue;
            wall.Add(ids[j]);wall.Add(ids[j+1]);wall.Add(ids[j+2]);
        }
        stone.triangles=wall.ToArray();step.sharedMesh=StoreNatural(stone,"Terrace plinth");
        var fire=GameObject.Find("Tea and embers").transform;
        var offset=bench-old;
        foreach(var f in fire.GetComponentsInChildren<MeshFilter>()){
            if(f.name=="Stone"||!f.sharedMesh.isReadable)continue;
            Edit(f,"Fireside "+f.name,p=>p.x> -6.6f&&p.x< -4.11f&&p.z<-.34f?p+offset:p);
        }
        foreach(var l in fire.GetComponentsInChildren<Light>())if(l.transform.position.x> -6.6f&&l.transform.position.x< -4.18f)l.transform.position+=offset;
        var garden=GameObject.Find("Garden keepsakes").transform;
        var shift=can-new Vector3(-6.03f,2,3.31f);
        foreach(var f in garden.GetComponentsInChildren<MeshFilter>()){
            if(f.name=="Wood")f.GetComponent<Renderer>().enabled=false;
            if(f.name=="Brass"||f.name=="Sage")Edit(f,"Can "+f.name,p=>p.x< -5.47f&&p.z>3.04f?p+shift:p);
        }
        foreach(var it in Object.FindObjectsByType<Home3DInteractable>()){
            var p=it.transform.position;
            if(it.action==Home3DInteractable.Kind.Seat&&(p-old).sqrMagnitude<1)it.transform.position+=offset;
            if(it.action!=Home3DInteractable.Kind.Water)continue;
            if((p-new Vector3(-6.03f,2.26f,3.31f)).sqrMagnitude<.1f)it.transform.position=can+Vector3.up*.251f;
            if(Abs(p.z-2.31f)<.08f&&p.y<2.6f)it.transform.position=new Vector3(p.x< -5?-8.537f:-1.463f,3.03f,2.166f);
        }
    }
    foreach(var shrub in Object.FindObjectsByType<LODGroup>()){
        if(!shrub.name.StartsWith("Flower border "))continue;
        var pos=shrub.transform.position;
        if(pos.z< -3.08f||pos.z>0||pos.x< -9||pos.x>0)continue;
        if(pos.x< -5&&pos.x> -7.81f)pos.z-=1.14f;
        else if(pos.x> -4.65f&&pos.x< -1.25f)pos.z-=1.61f;
        else continue;
        var terrain=Terrain.activeTerrain;
        pos.y=terrain.SampleHeight(pos)+terrain.transform.position.y;
        shrub.transform.position=pos;
    }
    var steps=floor.GetComponentsInChildren<BoxCollider>().Where(b=>b.name=="Walkable").OrderBy(b=>b.bounds.center.z).ToArray();
    if(steps.Length!=2)throw new System.Exception("Check landing "+steps.Length);
    var panels=new List<CombineInstance>();
    var accents=new List<CombineInstance>();
    void Board(List<CombineInstance> list,Vector3 p,Vector3 size,Quaternion q,float radius){
        var m=MillPanel(size,radius);var uv=m.uv;
        for(int j=0;j<uv.Length;j++)uv[j]=new Vector2(uv[j].y,uv[j].x)*.57f+new Vector2(.371f*list.Count,.237f*list.Count);
        m.uv=uv;m.RecalculateTangents();
        list.Add(new CombineInstance{mesh=m,transform=Matrix4x4.TRS(p,q,Vector3.one)});
    }
    for(int k=0;k<2;k++){
        var b=steps[k];var size=b.size;size.x=width/b.transform.lossyScale.x;b.size=size;
        var mid=b.bounds.center;float top=b.bounds.max.y;
        float back=k==1?.17f:steps[1].bounds.min.z;
        float front=b.bounds.min.z;
        int boards=4;
        float depth=(back-front)/boards;
        for(int j=0;j<boards;j++){
            float z=front+(j+.5f)*depth;
            Board(panels,new(-5,top-.034f,z),new(width+.042f,.068f,depth-.005f),Quaternion.identity,.008f);
            foreach(float x in new[]{-5.762f,-4.238f})foreach(float dz in new[]{-.064f,.064f})
                AddStud(new(x,top+.001f,z+dz));
        }
        Board(panels,new(-5,(top+1.88f)/2-.034f,(back+front)/2),new(width-.033f,top-1.88f-.068f,back-front-.01f),Quaternion.identity,.007f);
    }
    void AddStud(Vector3 p){
        var mesh=Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
        accents.Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.TRS(p,Quaternion.identity,new(.018f,.002f,.018f))});
    }
    // Stepped end caps and inset collars instead of bare square blocks.
    for(int k=0;k<=10;k++){
        if(k>=4&&k<=6)continue;
        foreach(int sign in new[]{-1,1}){
            var foot=new Vector3(1.2f*k,2.15f+.89f*Sin(PI*k*.1f),2+.86f*sign);
            Board(accents,foot+Vector3.up*1.029f,new(.244f,.026f,.244f),Quaternion.identity,.006f);
            Board(accents,foot+Vector3.up*.998f,new(.17f,.037f,.17f),Quaternion.identity,.004f);
            if((k==0||k==10)&&sign==-1)continue;
            Board(accents,foot+Vector3.up*1.115f,new(.199f,.027f,.199f),Quaternion.identity,.01f);
            Board(accents,foot+Vector3.up*1.134f,new(.156f,.019f,.156f),Quaternion.identity,.008f);
        }
    }
    void Batch(string id,List<CombineInstance> data,string mat){
        var obj=root.transform.Find(id);
        if(obj)Object.DestroyImmediate(obj.gameObject);
        var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        mesh.CombineMeshes(data.ToArray());
        var g=NaturalMesh(root.transform,mesh,AssetDatabase.LoadAssetAtPath<Material>(Outside+mat+".mat"),id);
        g.layer=0;
        foreach(var d in data)if(!AssetDatabase.Contains(d.mesh)&&d.mesh.name!="Cylinder")Object.DestroyImmediate(d.mesh);
    }
    Batch("Landing treads",panels,"Waxed chestnut");Batch("Copperwork",accents,"Patinated copper");
    Physics.SyncTransforms();
    foreach(var a in Object.FindObjectsByType<Home3DInteractable>().Where(t=>t.action==Home3DInteractable.Kind.Seat)){
        var b=a.GetComponent<BoxCollider>();
        if(b&&steps.Any(s=>s.bounds.Intersects(b.bounds)))throw new System.Exception("Seat crosses steps "+b.bounds+" stair "+steps[1].bounds);
    }
    Debug.Log("TERRACE_READY steps="+steps.Length+" deck="+height+" can="+can);
 }
}


