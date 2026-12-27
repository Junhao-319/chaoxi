using System.Collections.Generic;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

// Only applies to the fixed Windows showcase. It has three terrain layers,
// no terrain holes, baked lighting or LOD crossfades. Directional cloud cookies and native material detail must retain their actual variants.
public sealed class Home3DVariants:IPreprocessShaders {
    public int callbackOrder=>10000;
    static readonly HashSet<string> unused=new(){
        "LIGHTMAP_ON","DYNAMICLIGHTMAP_ON","LOD_FADE_CROSSFADE",
        "DEBUG_DISPLAY","_SHADOWS_SOFT_LOW","_SHADOWS_SOFT_MEDIUM",
        "_DBUFFER_MRT1","_DBUFFER_MRT2","_DBUFFER_MRT3","_SCREEN_SPACE_REFLECTION"
    };
    public void OnProcessShader(Shader shader,ShaderSnippetData snippet,IList<ShaderCompilerData> data){
        if(!Home3DShowcaseBuilder.building)return;
        var name=shader.name;
        if(name=="Hidden/Universal Render Pipeline/Terrain/Lit (Add Pass)"){data.Clear();return;}
        bool terrain=name.Contains("Terrain/Lit");
        if(!terrain&&name!="Universal Render Pipeline/Lit")return;
        var original=new List<ShaderCompilerData>(data);
        for(int i=data.Count-1;i>=0;i--){
            foreach(var k in data[i].shaderKeywordSet.GetShaderKeywords()){
                if(unused.Contains(k.name)||terrain&&k.name=="_ALPHATEST_ON"){
                    data.RemoveAt(i);break;
                }
            }
        }
        if(data.Count==0&&snippet.passName=="ForwardLit")foreach(var variant in original)data.Add(variant);
    }
}


