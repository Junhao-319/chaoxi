using UnityEditor;
using UnityEngine;
using System.Linq;
using System.Collections.Generic;
using static UnityEngine.Mathf;
public static partial class Home3DShowcaseBuilder {
 static void WetRooms(Transform root){
    var stone=Finish("terrazzo_tiles","Shell limestone",new Color(1.34f,1.28f,1.17f),.43f,.36f);
    // Cover only tiled rectangles. Leave the plank floor and collision slab untouched.
    var verts=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
    void TileField(float start,float finish,float startZ,float finishZ,int columns,int rows){
        float w=(finish-start)/columns,d=(finishZ-startZ)/rows;
        for(int j=0;j<rows;j++)for(int i=0;i<columns;i++){
            float ox=.432f*i+.105f*j,oz=.173f*i+.95f*j;
            for(int z=0;z<4;z++)for(int x=0;x<4;x++){
                float Edge(int a,float size)=>a==0?0:a==1?.0037f:a==2?size-.0037f:size;
                float u=Edge(x,w),v=Edge(z,d);
                float y=(z==0||z==3||x==0||x==3)?2.5895f:2.592f;
                verts.Add(new Vector3(start+i*w+u,y,startZ+j*d+v));
                uv.Add(new Vector2(u*.85f+ox,v*.85f+oz));
                int k=verts.Count-1;
                if(z*x!=0)tris.AddRange(new[]{k-5,k-1,k,k-5,k,k-4});
            }
        }
    }
    TileField(-22.002f,-13.51f,6.006f,17.34f,14,19);
    TileField(3.51f,12.003f,6.006f,28.672f,14,38);
    var m=new Mesh();m.SetVertices(verts);m.SetUVs(0,uv);m.SetTriangles(tris,0);m.RecalculateNormals();m.RecalculateTangents();
    NaturalMesh(root,m,stone,"Fitted limestone");
    var vis=Object.FindFirstObjectByType<Home3DVisibility>();
    int pruned=0;
    for(int i=0;i<vis.cells.Length;i++){
        var cell=vis.cells[i];
        if(!cell.high.bounds.Intersects(new Bounds(new Vector3(7.8f,2,9.1f),new Vector3(11,5,9))))continue;
        Mesh Clear(Mesh mesh,string suffix){
            var anchors=new List<Vector4>();mesh.GetUVs(1,anchors);
            var t=mesh.triangles;var keep=new List<int>();
            for(int k=0;k<t.Length;k+=3){
                var p=anchors[t[k]];
                if(p.x>2.98f&&p.x<12.62f&&p.z>5.31f&&p.z<12.63f&&p.y<2.49f){pruned++;continue;}
                keep.Add(t[k]);keep.Add(t[k+1]);keep.Add(t[k+2]);
            }
            if(keep.Count==t.Length)return mesh;
            var changed=Object.Instantiate(mesh);changed.SetTriangles(keep,0,false);
            return StoreNatural(changed,"Veranda "+i+suffix);
        }
        cell.high=Clear(cell.high," near");cell.low=Clear(cell.low," far");cell.filter.sharedMesh=cell.high;
        vis.cells[i]=cell;
    }
    EditorUtility.SetDirty(vis);
    int rocks=0;
    foreach(var r in Object.FindObjectsByType<MeshRenderer>()){
        if(!r.sharedMaterial)continue;
        var b=r.bounds;
        if(r.sharedMaterial.name=="Boulder"&&b.max.y>2.578f&&b.max.z>5.99f&&b.center.z<11.9f&&b.max.x>3.5f&&b.min.x<12){
            r.transform.position+=Vector3.down*(b.max.y-2.536f);rocks++;
        }
        if(r.name=="Silver mirror"&&r.transform.root.name=="Cottage • bathroom"){
            var mirror=r.GetComponent<HomeVanityMirror>();
            if(!mirror)mirror=r.gameObject.AddComponent<HomeVanityMirror>();
            mirror.surface=Shader.Find("Home/Silvered glass");
            if(!mirror.surface)throw new System.Exception("Mirror shader unavailable");
            EditorUtility.SetDirty(mirror);
        }
    }
    Debug.Log("VERANDA triangles="+pruned+" rocks="+rocks);
 }
}
