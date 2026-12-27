using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
public static partial class Home3DShowcaseBuilder {
 static void Drapery(Transform root){
    var cloth=Finish("rough_linen","Oat linen",new Color(1.65f,1.36f,1.09f),.16f,.53f);
    cloth.SetFloat("_Cull",0);cloth.doubleSidedGI=true;EditorUtility.SetDirty(cloth);
    var rod=AssetDatabase.LoadAssetAtPath<Material>(MatDir+"/Brass.mat");
    int n=0;
    foreach(var c in Object.FindObjectsByType<BoxCollider>()){
        if(c.name!="Window"||c.transform.root.name!="Cedar cottage")continue;
        var b=c.bounds;var p=b.center;
        // Clear working surfaces and the cooking area.
        if(p.x>3.5f||p.z<16)continue;
        bool side=b.size.z>b.size.x;
        float span=Max(b.size.x,b.size.z);
        var frame=new GameObject("Window linen "+n).transform;
        frame.SetParent(root,false);frame.rotation=Quaternion.Euler(0,side?90:180,0);
        frame.position=new Vector3(p.x,b.min.y+2.68f+HeaderLift,p.z)+frame.forward*.34f;
        var bar=MillPanel(new Vector3(span+.43f,.031f,.031f),.014f);
        NaturalMesh(frame,bar,rod,"Brass curtain rail "+n);
        foreach(int sign in new[]{1,-1}){
            var sheet=new Mesh();
            var points=new List<Vector3>();var tris=new List<int>();var uv=new List<Vector2>();
            for(int j=0;j<=32;j++)for(int i=0;i<=60;i++){
                float f=i/60f,t=j/32f;
                float phase=f*PI*12+.36f*Sin(t*4+f*12)+n;
                float gather=1-.21f*Sin(PI*t);
                float x=sign*(.046f-f*(span+.21f)/6.26f*gather);
                float y=-.009f-t*(1.772f+HeaderLift+.016f*Sin(phase+.75f)+.012f*Sin(14*f));
                float z=.067f*Cos(phase)*(.88f+.15f*t)+.013f*Cos(phase*2)+.023f*Sin(5*t+sign);
                points.Add(new Vector3(x,y,z));uv.Add(new Vector2(f*1.4f,t*1.6f));
                int k=points.Count-1;
                if(j*i>0)tris.AddRange(sign>0?new[]{k-62,k-61,k,k-62,k,k-1}:new[]{k-62,k,k-61,k-62,k-1,k});
            }
            sheet.SetVertices(points);sheet.SetUVs(0,uv);sheet.SetTriangles(tris,0);sheet.RecalculateNormals();sheet.RecalculateTangents();
            var go=NaturalMesh(frame,sheet,cloth,"Linen drape "+n+" "+sign);
            go.transform.localPosition=Vector3.right*(sign*(span*.5f+.04f));
            go.AddComponent<Home3DVoile>();
        }
        n++;
    }
    Debug.Log("DRAPED "+n);
 }
}
