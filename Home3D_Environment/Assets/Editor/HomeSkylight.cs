using UnityEngine;
using UnityEditor;
using System.Linq;
using System.Collections.Generic;
using static UnityEngine.Mathf;
public static partial class Home3DShowcaseBuilder {
    public static void UpdateSkylight(){
        var current=UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath);
        SkylightFinish();
        AssetDatabase.SaveAssets();
        if(!UnityEditor.SceneManagement.EditorSceneManager.SaveScene(current))throw new System.IO.IOException();
        BuildWindowsPlayer();
    }
    static void SkylightFinish(){
        Texture2D Sky(string key){
            var path="Assets/Home3D/HDRI/"+key+".hdr";
            var imp=(TextureImporter)AssetImporter.GetAtPath(path);
            if(imp.maxTextureSize!=4096||imp.sRGBTexture||imp.wrapModeV!=TextureWrapMode.Clamp){
                imp.maxTextureSize=4096;imp.sRGBTexture=false;imp.wrapModeU=TextureWrapMode.Repeat;imp.wrapModeV=TextureWrapMode.Clamp;
                imp.mipmapEnabled=true;imp.textureCompression=TextureImporterCompression.CompressedHQ;
                imp.SaveAndReimport();
            }
            var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            Debug.Log("LIGHT_PLATE "+key+" "+tex.width+" "+tex.format);
            return tex;
        }
                var noon=Sky("kloofendal_48d_partly_cloudy_puresky_4k");
        var rainSky=Sky("kloofendal_overcast_puresky_4k");
        var evening=Sky("qwantani_dusk_2_puresky_2k");
        var sky=RenderSettings.skybox;
        sky.SetTexture("_Noon",noon);sky.SetTexture("_RainPlate",rainSky);sky.SetTexture("_Evening",evening);
        EditorUtility.SetDirty(sky);
        AssetDatabase.SaveAssetIfDirty(sky);
        foreach(var slot in new[]{"_Noon","_RainPlate","_Evening"})if(!sky.GetTexture(slot))throw new System.IO.IOException("Sky layer missing "+slot);
        const int n=512;
        var maps=new Dictionary<string,(Texture2D color,Texture2D normal)>();
        void Layers(string type){
            string file=NaturalDir+"Relief "+type;
            var albedo=AssetDatabase.LoadAssetAtPath<Texture2D>(file+".asset");
            var normal=AssetDatabase.LoadAssetAtPath<Texture2D>(file+" normal.asset");
            if(albedo&&normal){maps[type]=(albedo,normal);return;}
            float Noise(float u,float v,int period){
                float x=u*period,y=v*period;
                float tx=SmoothStep(0,1,u),ty=SmoothStep(0,1,v);
                return Lerp(Lerp(PerlinNoise(x+83,y+83),PerlinNoise(x+83-period,y+83),tx),
                    Lerp(PerlinNoise(x+83,y+83-period),PerlinNoise(x+83-period,y+83-period),tx),ty)-.48f;
            }
            var height=new float[n*n];var pixels=new Color32[n*n];var normals=new Color32[n*n];
            var rand=new System.Random(9314);
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                float u=x/(float)n,v=y/(float)n;
                float coarse=Noise(u,v,5),grain=Noise(u,v,41),speck=(float)rand.NextDouble()-.5f;
                float h=grain*.49f+speck*.34f+coarse*.32f;
                float tone=h*.31f+coarse*.28f;
                if(type=="oak"){
                    float line=u*2*PI+.011f*Sin(4*PI*v)+.019f*coarse;
                    float pore=Pow(.5f+.5f*Cos(line*67+Sin(9*line)*3),8);
                    h=.11f*speck+.27f*grain-.6f*pore+.11f*Sin(line*118);
                    tone=h*.233f+.19f*coarse;
                }else if(type=="thread"){
                    float warp=Cos(u*PI*128),weft=Cos(v*PI*128);
                    h=.215f*(warp+weft)+.14f*speck+.18f*grain+.13f*Sin(64*PI*u)*Sin(64*PI*v);
                    tone=h*.35f+grain*.13f;
                }else if(type=="lime"){
                    h=.6f*grain+.27f*speck+.41f*coarse-.26f*Pow(Max(0,grain*3),3);
                    tone=.43f*coarse+.22f*h;
                }else if(type=="hide"){
                    h=.09f*speck-.48f*Exp(-Abs(grain)*33)+coarse*.41f;
                    tone=h*.26f+.22f*coarse;
                }
                height[y*n+x]=h;
                float l=Clamp01(.501f+tone);
                pixels[y*n+x]=new Color(l,l,l,1);
            }
            float H(int x,int y)=>height[((y+n)%n)*n+(x+n)%n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                var dir=new Vector3(H(x-1,y)-H(x+1,y),H(x,y-1)-H(x,y+1),1).normalized;
                normals[y*n+x]=new Color(.5f+.5f*dir.x,.5f+.5f*dir.y,.5f+.5f*dir.z,1);
            }
            Texture2D Bake(Color32[] data,string suffix){
                var t=new Texture2D(n,n,TextureFormat.RGBA32,true,true){wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=5};
                t.SetPixels32(data);t.Apply();EditorUtility.CompressTexture(t,TextureFormat.BC7,TextureCompressionQuality.Normal);
                AssetDatabase.CreateAsset(t,file+suffix+".asset");return t;
            }
            maps[type]=(Bake(pixels,""),Bake(normals," normal"));
        }
        foreach(var key in new[]{"lime","oak","thread","hide","shale"})Layers(key);
        int total=0;
        foreach(var m in Object.FindObjectsByType<MeshRenderer>().SelectMany(r=>r.sharedMaterials).Where(m=>m&&m.shader.name=="Universal Render Pipeline/Lit"&&m.mainTexture).Distinct()){
            string t=m.mainTexture.name.ToLowerInvariant(),id=m.name;
            string k;float scale,strength,slope,gloss;
            if(id=="Warm chalk"||id=="Buttermilk lime"||id=="Plaster"){
                k="lime";scale=2.06f;strength=.198f;slope=.43f;gloss=.32f;
                m.SetFloat("_BumpScale",.73f);
            }else if(t.Contains("veneer")||t.Contains("pine_02")||t=="wood_diff"){
                k="oak";scale=id=="Oiled floor"?2.34f:2.05f;strength=.48f;slope=.49f;gloss=id=="Oiled floor"?.78f:.58f;
            }else if(t.Contains("linen")||t.Contains("wool")||t.Contains("boucle")||t.Contains("weave")||t=="brick medallions"||t=="madder and sage"){
                k="thread";scale=t=="brick medallions"?3.85f:4.25f;strength=.78f;slope=.69f;gloss=.25f;
            }else if(t.Contains("leather")||id=="Carved settee"){
                k="hide";scale=5.31f;strength=.62f;slope=.49f;gloss=.59f;
            }else if(id=="Stone"||id=="Roof"||id=="Boulder"||id=="Honed limestone"||id=="Shell limestone"||id=="Terracotta"||id=="IslandTreeBark"){
                k="shale";scale=3.14f;strength=.72f;slope=.73f;gloss=m.GetTexture("_MetallicGlossMap")?.42f:.19f;
            }else continue;
            m.SetTexture("_DetailAlbedoMap",maps[k].color);m.SetTexture("_DetailNormalMap",maps[k].normal);
            m.SetTextureScale("_DetailAlbedoMap",Vector2.one*scale);m.SetFloat("_DetailNormalMapScale",slope);
            m.SetFloat("_DetailAlbedoMapScale",strength);m.SetFloat("_Smoothness",gloss);
            m.DisableKeyword("_DETAIL_MULX2");m.EnableKeyword("_DETAIL_SCALED");
            EditorUtility.SetDirty(m);total++;
        }
        Debug.Log("RELIEF_MATERIALS "+total+" "+sky.shader.name);
    }
}

