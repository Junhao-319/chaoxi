using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
public static partial class Home3DShowcaseBuilder {
    static void ClearDeck(Home3DVisibility vis){
        var floor=GameObject.Find("Cedar cottage").transform.Find("Her home • porch deck/Wood").GetComponent<Renderer>().bounds;
        // Allow room for stems bending in wind. Preserve raised pots and the window boxes.
        bool Under(Vector4 r)=> r.y<2.6f && r.z<.22f && (
                (r.x> -6.21f && r.x< -3.79f && r.z> -2.23f) ||
                (r.x> -7.62f && r.x< -5.89f && r.z> -2.49f) ||
                (r.x> -4.29f && r.x< -1.58f && r.z> -1.03f) ||
                new Vector2(r.x+3,r.z+2).sqrMagnitude<1.38f) ||
             r.y<floor.max.y+.006f && r.x>floor.min.x-.33f && r.x<floor.max.x+.33f &&
             r.z>floor.min.z-.33f && r.z<floor.max.z+.33f;
        int changed=0,removed=0,kept=0;
        var roots=new List<Vector4>();
        foreach(var cell in vis.cells){
            if(!cell.high.bounds.Intersects(new Bounds(floor.center-Vector3.forward*1.55f,floor.size+new Vector3(1,2,4.1f))))continue;
            var mesh=cell.high;
            mesh.GetUVs(1,roots);
            if(roots.Count!=mesh.vertexCount)throw new System.Exception("Missing stem roots "+mesh.name);
            if(!roots.Exists(Under))continue;
            var patch=new Patch();var ids=new int[roots.Count];var stems=new HashSet<Vector4>();
            var p=mesh.vertices;var n=mesh.normals;var colors=mesh.colors32;
            for(int i=0;i<roots.Count;i++){
                if(Under(roots[i])){ids[i]=-1;stems.Add(roots[i]);continue;}
                ids[i]=patch.p.Count;patch.p.Add(p[i]);patch.n.Add(n[i]);patch.c.Add(colors[i]);patch.foot.Add(roots[i]);
            }
            var indices=mesh.triangles;
            for(int i=0;i<indices.Length;i+=3){
                int a=ids[indices[i]],b=ids[indices[i+1]],c=ids[indices[i+2]];
                if(a<0||b<0||c<0)continue;
                patch.triangles.Add(a);patch.triangles.Add(b);patch.triangles.Add(c);
            }
            void Replace(Mesh target,Mesh clean){
                clean.name=target.name;
                EditorUtility.CopySerialized(clean,target);EditorUtility.SetDirty(target);
                Object.DestroyImmediate(clean);
                target.GetUVs(1,roots);
                if(roots.Exists(Under))throw new System.Exception("Deck still obstructed");
            }
            Replace(cell.high,patch.Emit());Replace(cell.low,patch.Reduced());
            removed+=stems.Count;changed++;kept+=patch.p.Count;
        }
        Debug.Log($"PORCH_CLEAR deck={floor} cells={changed} stems={removed} retainedVertices={kept}");
    }
}

