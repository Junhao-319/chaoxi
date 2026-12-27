using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static partial class Home3DShowcaseBuilder {
    public static void FinishBuild(){
        var scene=EditorSceneManager.OpenScene(ScenePath);
        foreach(var cell in Camera.main.GetComponent<Home3DVisibility>().cells)cell.filter.gameObject.layer=12;
        RetainCrowns();
        EditorSceneManager.SaveScene(scene);
        BuildWindowsPlayer();
    }
}
