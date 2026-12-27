using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using UnityEngine.Rendering;
public static partial class Home3DShowcaseBuilder {
    // Branches use native mesh LOD. Disconnected leaf polygons need independent retention.
    static void RetainCrowns(){
        Mesh sprays=null;
        var foliage=AssetDatabase.LoadAssetAtPath<Material>(MatDir+"/IslandTreeLeaves.mat");
        var crown=new Material(foliage){name="Orchard canopy",enableInstancing=true};
        crown.SetFloat("_Fern",3);
        AssetDatabase.CreateAsset(crown,MatDir+"/Orchard canopy.mat");
        int count=0;
        foreach(var f in Object.FindObjectsByType<MeshFilter>()){
            if(!f.sharedMesh||!f.sharedMesh.name.StartsWith("island_tree_02_LOD0")||f.transform.Find("Crown"))continue;
            var r=f.GetComponent<MeshRenderer>();
            int slot=System.Array.IndexOf(r.sharedMaterials,foliage);
            if(slot<0)continue;
            if(!sprays){
                var source=f.sharedMesh;
                var positions=source.vertices;
                var indices=source.GetTriangles(slot,0,true);
                var rand=new System.Random(379);
                float Next()=>(float)rand.NextDouble();
                var points=new List<Vector3>();var ns=new List<Vector3>();var tex=new List<Vector2>();var tri=new List<int>();
                float scale=source.bounds.size.magnitude*.032f;
                for(int i=0;i<1900;i++){
                    var center=positions[indices[rand.Next(indices.Length)]];
                    float a=Next()*6.283f;
                    float size=scale*(.62f+.56f*Next());
                    // Two intersecting sprays following the original sampled leaf distribution.
                    for(int j=0;j<2;j++){
                        float yaw=a+1.57f*j;
                        var u=Rad(yaw)*size;
                        var v=(U+Rad(yaw+1.57f)*(Next()*1.9f-.95f)).normalized*size;
                        int k=points.Count;
                        var normal=(center-source.bounds.center).normalized;
                        foreach(int sy in signs)foreach(int sx in signs){
                            points.Add(center+(u*sx+v*sy)*.5f);
                            ns.Add(normal);
                            tex.Add(new Vector2(sx>0?.57f:.003f,sy>0?.995f:.003f));
                        }
                        tri.AddRange(new[]{k,k+1,k+2,k+2,k+1,k+3});
                    }
                }
                sprays=new Mesh();sprays.SetVertices(points);sprays.SetNormals(ns);sprays.SetUVs(0,tex);sprays.SetTriangles(tri,0);
                AssetDatabase.CreateAsset(sprays,MatDir+"/Leaf sprays.asset");
            }
            var child=new GameObject("Crown");
            child.transform.SetParent(f.transform,false);
            child.AddComponent<MeshFilter>().sharedMesh=sprays;
            var canopy=child.AddComponent<MeshRenderer>();canopy.sharedMaterial=crown;
            canopy.shadowCastingMode=Vector3.Distance(Vector3.zero,r.bounds.center)<21?ShadowCastingMode.On:ShadowCastingMode.Off;
            count++;
        }
        Debug.Log("PHASE1_CROWNS "+count);
    }
}
