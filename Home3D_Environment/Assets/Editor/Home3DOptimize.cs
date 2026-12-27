using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
using UnityEngine.Rendering;
public static partial class Home3DShowcaseBuilder {
    public static void OptimizeBuild(){
        ScanLods();
        var scene=EditorSceneManager.OpenScene(ScenePath);
        var cam=Camera.main;
        if(!cam.GetComponent<Home3DVisibility>())cam.gameObject.AddComponent<Home3DVisibility>();
        TileBorders(cam.GetComponent<Home3DVisibility>());
        RetainCrowns();
        foreach(var g in Object.FindObjectsByType<MeshFilter>().Where(f=>f.sharedMesh!=null).GroupBy(f=>f.sharedMesh)
            .OrderByDescending(g=>g.Count()*(long)g.Key.vertexCount).Take(16))
            Debug.Log($"HOME_MESH {g.Key.name} verts={g.Key.vertexCount} instances={g.Count()} lods={g.Key.lodCount} {AssetDatabase.GetAssetPath(g.Key)}");
        EditorSceneManager.SaveScene(scene);
        BuildWindowsPlayer();
    }
    static void ScanLods(){
        foreach(var file in new[]{"island_tree_02/island_tree_02_1k","fir_sapling/fir_sapling_1k","boulder_01/boulder_01_2k"}){
            var importer=(ModelImporter)AssetImporter.GetAtPath(Root+"/Models/"+file+".fbx");
            if(importer.generateMeshLods)continue;
            importer.generateMeshLods=true;
            importer.maximumMeshLod=9;
            importer.SaveAndReimport();
        }
    }
}
