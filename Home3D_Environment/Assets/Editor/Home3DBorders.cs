using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using UnityEngine.Rendering;

public static partial class Home3DShowcaseBuilder {
    sealed class Patch {
        public List<Vector3> p=new(),n=new();
        public List<Color32> c=new();
        public List<Vector4> foot=new();
        public List<int> triangles=new();
        public Mesh Emit(){
            var result=new Mesh{indexFormat=p.Count>65534?IndexFormat.UInt32:IndexFormat.UInt16};
            result.SetVertices(p);result.SetNormals(n);result.SetColors(c);result.SetUVs(1,foot);
            result.SetTriangles(triangles,0);var bounds=result.bounds;bounds.Expand(.55f);result.bounds=bounds;
            return result;
        }
        // Weld only within one stem and one colour family. Keep bent blade silhouettes.
        public Mesh Reduced(){
            var q=new Patch();
            var lookup=new Dictionary<Vector3Int,int>();
            var mapping=new int[p.Count];
            for(int i=0;i<p.Count;i++){
                if(i==0||foot[i]!=foot[i-1])lookup.Clear();
                bool green=c[i].g>c[i].r;
                var key=Vector3Int.RoundToInt(p[i]*(green?23:25));
                if(!green)key.y+=5000;
                if(!lookup.TryGetValue(key,out int id)){
                    id=q.p.Count;lookup[key]=id;
                    q.p.Add(p[i]);q.n.Add(n[i]);q.c.Add(c[i]);q.foot.Add(foot[i]);
                }
                mapping[i]=id;
            }
            for(int j=0;j<triangles.Count;j+=3){
                int a=mapping[triangles[j]],b=mapping[triangles[j+1]],d=mapping[triangles[j+2]];
                if(a==b||b==d||d==a)continue;
                q.triangles.Add(a);q.triangles.Add(b);q.triangles.Add(d);
            }
            return q.Emit();
        }
    }
    static void TileBorders(Home3DVisibility vis){
        if(vis.cells.Length>0)return;
        var map=new Dictionary<Vector2Int,Patch>();
        Material surface=null;
        foreach(var f in Object.FindObjectsByType<MeshFilter>()){
            if(f.name!="Flowers"||!f.sharedMesh)continue;
            var m=f.sharedMesh;
            surface=f.GetComponent<Renderer>().sharedMaterial;
            var roots=new List<Vector4>();m.GetUVs(1,roots);
            if(roots.Count!=m.vertexCount)continue;
            var pos=m.vertices;var normals=m.normals;var colours=m.colors32;
            var ids=new int[pos.Length];var chunks=new Patch[pos.Length];
            for(int i=0;i<pos.Length;i++){
                Vector3 origin=f.transform.TransformPoint((Vector3)roots[i]);
                var index=new Vector2Int(Mathf.FloorToInt(origin.x/5),Mathf.FloorToInt(origin.z/5));
                if(!map.TryGetValue(index,out Patch cell))map[index]=cell=new Patch();
                chunks[i]=cell;ids[i]=cell.p.Count;
                var point=f.transform.TransformPoint(pos[i]);
                if(f.transform.root.name=="Cedar cottage"){
                    // Preserve the proportions of individual flowers in the enlarged window boxes.
                    point=origin+(point-origin)*.51f;
                }
                cell.p.Add(point);
                cell.n.Add(f.transform.TransformDirection(normals[i]));
                cell.c.Add(colours[i]);cell.foot.Add(new(origin.x,origin.y,origin.z,roots[i].w*f.transform.lossyScale.y));
            }
            var t=m.triangles;
            for(int j=0;j<t.Length;j+=3){
                var cell=chunks[t[j]];
                if(cell!=chunks[t[j+1]]||cell!=chunks[t[j+2]])throw new System.Exception("Split stem");
                cell.triangles.Add(ids[t[j]]);cell.triangles.Add(ids[t[j+1]]);cell.triangles.Add(ids[t[j+2]]);
            }
            Object.DestroyImmediate(f.gameObject);
        }
        if(!AssetDatabase.IsValidFolder(Root+"/EstateBorders"))AssetDatabase.CreateFolder(Root,"EstateBorders");
        var parent=new GameObject("Flower borders").transform;
        var cells=new List<Home3DVisibility.Cell>();
        long near=0,far=0;
        foreach(var kv in map){
            string name="Border "+kv.Key.x+" "+kv.Key.y;
            var go=new GameObject(name){layer=12};go.transform.SetParent(parent,false);
            var mf=go.AddComponent<MeshFilter>();var mr=go.AddComponent<MeshRenderer>();
            mr.sharedMaterial=surface;
            var hi=kv.Value.Emit();var lo=kv.Value.Reduced();
            near+=hi.vertexCount;far+=lo.vertexCount;
            AssetDatabase.CreateAsset(hi,Root+"/EstateBorders/"+name+".asset");
            AssetDatabase.CreateAsset(lo,Root+"/EstateBorders/"+name+" far.asset");
            mf.sharedMesh=hi;
            cells.Add(new Home3DVisibility.Cell{filter=mf,high=hi,low=lo,renderer=mr});
        }
        vis.cells=cells.ToArray();
        ClearDeck(vis);
        EditorUtility.SetDirty(vis);
        Debug.Log($"PHASE1_PATCHES {cells.Count} near={near} far={far}");
    }
}

