using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.Collections;
using System.Linq;
public static partial class Home3DShowcaseBuilder {
    static void PlaceKettle(Transform tea){
        var previousGroup=group;
        group=tea.parent.gameObject;
        Piece("vintage_electric_kettle",tea.localPosition+Vector3.right*.526f,.237f);
        group=previousGroup;
    }
    public static void KettleSurvey(){
        var scene=EditorSceneManager.OpenScene(ScenePath);
        var t=GameObject.Find("PH tea_set_01").transform;
        if(!GameObject.Find("PH vintage_electric_kettle")){
            PlaceKettle(t);
            if(!EditorSceneManager.SaveScene(scene))throw new System.IO.IOException();
        }
        var kettle=GameObject.Find("PH vintage_electric_kettle").transform;
        using var writer=new System.IO.StreamWriter("Library/kettle.txt");
        foreach(var r in kettle.GetComponentsInChildren<MeshRenderer>()){
            var mesh=r.GetComponent<MeshFilter>().sharedMesh;
            using var data=MeshUtility.AcquireReadOnlyMeshData(mesh);
            using var pts=new NativeArray<Vector3>(data[0].vertexCount,Allocator.Temp);
            data[0].GetVertices(pts);
            Debug.Log("STUDIO_KETTLE "+r.name+" "+r.bounds);
            foreach(var p in pts.ToArray())writer.WriteLine((Quaternion.Inverse(kettle.rotation)*(r.transform.TransformPoint(p)-kettle.position)).ToString("F5"));
        }
    }
    public static void TeaSurvey(){
        EditorSceneManager.OpenScene(ScenePath);
        var t=GameObject.Find("PH tea_set_01").transform;
        Debug.Log("STUDIO_TABLE "+t.position+" "+t.eulerAngles);
        foreach(var r in t.GetComponentsInChildren<MeshRenderer>()){
            var m=r.GetComponent<MeshFilter>().sharedMesh;
            using var data=MeshUtility.AcquireReadOnlyMeshData(m);
            using var pts=new NativeArray<Vector3>(data[0].vertexCount,Allocator.Temp);
            data[0].GetVertices(pts);
            var v=pts.ToArray().Select(p=>Quaternion.Inverse(t.rotation)*(r.transform.TransformPoint(p)-t.position)).ToArray();
            var b=new Bounds(v[0],Vector3.zero);
            foreach(var p in v)b.Encapsulate(p);
            Debug.Log("STUDIO_MESH "+r.name+" "+b.min.ToString("F4")+" "+b.max.ToString("F4"));
            if(r.name.EndsWith("_teapot_01")||r.name.EndsWith("_cup_small_01"))
                System.IO.File.WriteAllLines("Library/"+r.name+".txt",v.Select(p=>p.ToString("F5")));
        }
        foreach(var c in Object.FindObjectsByType<BoxCollider>().Where(c=>Vector3.Distance(c.transform.position,t.position)<.6f))
            Debug.Log("STUDIO_BLOCK "+c.name+" "+c.bounds);
    }
}
