using UnityEngine;
using UnityEditor;
using System.Linq;
using System.Collections.Generic;

public static partial class Home3DShowcaseBuilder {
    static void OpenBridge(){
        var terrain=Terrain.activeTerrain;
        var sails=GameObject.Find("Mill sails").transform;
        if(sails.position.z<43){
            var shift=new Vector3(0,terrain.SampleHeight(new Vector3(10,0,50))-terrain.SampleHeight(new Vector3(10,0,45)),5);
            sails.position+=shift;
            GameObject.Find("North windmill").transform.position+=shift;
        }
        var all=Object.FindObjectsByType<BoxCollider>();
        var trunk=all.FirstOrDefault(b=>b.name=="Trunk"&&Vector3.Distance(b.transform.position,new Vector3(49.93f,4.41f,-26.53f))<.05f);
        if(trunk){
            var tree=Object.FindObjectsByType<MeshRenderer>().First(r=>r.name=="fir_sapling_b"&&Vector3.Distance(r.bounds.center,new Vector3(49.66f,5.52f,-26.90f))<.12f).transform.root;
            var p=trunk.transform.position;
            var delta=new Vector3(-2.7f,0,0);
            delta.y=terrain.SampleHeight(p+delta)-terrain.SampleHeight(p);
            tree.position+=delta;
            trunk.transform.position+=delta;
            PrefabUtility.RecordPrefabInstancePropertyModifications(tree);
        }
        var rail=all.FirstOrDefault(b=>b.name=="Solid"&&Vector3.Distance(b.bounds.center,new Vector3(.10f,3.32f,3.30f))<.04f);
        if(rail){
            var parent=rail.transform.parent;
            foreach(var key in new[]{"Wood","Ivory"}){
                var filter=parent.Find(key).GetComponent<MeshFilter>();
                var m=Object.Instantiate(filter.sharedMesh);
                var v=m.vertices;
                bool timber=key=="Wood";
                var cut=new HashSet<int>();
                // Each bevelled baluster and rail has four groups of 24 vertices.
                for(int i=0;i+96<=v.Length;i+=24){
                    var b=new Bounds(filter.transform.TransformPoint(v[i]),Vector3.zero);
                    for(int j=1;j<96;j++)b.Encapsulate(filter.transform.TransformPoint(v[i+j]));
                    if(Mathf.Abs(b.center.x-.103f)>.015f)continue;
                    if(timber){
                        if(b.size.z<5.37f||b.size.y>.19f||Mathf.Abs(b.center.y-3.62f)>.025f)continue;
                    }else if(b.center.z<1.2f||b.center.z>2.82f||b.size.z>.16f||b.size.y<1||b.size.y>1.05f)continue;
                    for(int j=i;j<i+96;j++){
                        cut.Add(j);
                        if(!timber)continue;
                        var p=filter.transform.TransformPoint(v[j]);
                        if(p.z<1)p.z+=2.44f;
                        v[j]=filter.transform.InverseTransformPoint(p);
                    }
                    i+=72;
                }
                if(cut.Count!=(timber?96:384))throw new System.Exception("Unexpected passage geometry "+key+" "+cut.Count);
                if(timber)m.vertices=v;
                else {
                    var faces=m.triangles;
                    var keep=new List<int>();
                    for(int i=0;i<faces.Length;i+=3){
                        if(cut.Contains(faces[i]))continue;
                        keep.Add(faces[i]);keep.Add(faces[i+1]);keep.Add(faces[i+2]);
                    }
                    m.triangles=keep.ToArray();
                }
                m.RecalculateBounds();m.RecalculateTangents();
                filter.sharedMesh=StoreNatural(m,"Bridge opening "+key);
            }
            rail.center+=Vector3.forward*(1.22f/rail.transform.lossyScale.z);
            rail.size-=Vector3.forward*(2.44f/rail.transform.lossyScale.z);
        }
        Physics.SyncTransforms();
        int blocked=0;float largest=0;
        for(int j=-1;j<=1;j++){
            float last=0;
            for(int i=0;i<=65;i++){
                var eye=new Vector3(-1.32f+i*.1f,4.4f,2+j*.28f);
                float y=terrain.SampleHeight(eye);
                if(Physics.Raycast(eye,Vector3.down,out var hit,5,1<<8))y=Mathf.Max(y,hit.point.y);
                if(i>0)largest=Mathf.Max(largest,Mathf.Abs(y-last));
                last=y;
                eye.y=y+1.63f;
                if(y<1.78f||Physics.CheckCapsule(eye-Vector3.up*1.22f,eye-Vector3.up*.08f,.215f,1<<9,QueryTriggerInteraction.Ignore))blocked++;
            }
        }
        Debug.Log($"PASSAGE samples=198 blocked={blocked} step={largest}");
    }
}
