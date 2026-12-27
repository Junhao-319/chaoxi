using UnityEngine;
using UnityEditor;
using System.IO;
using UnityEditor.SceneManagement;
using System.Linq;
using System.Collections.Generic;
using UnityEngine.Rendering;
public static partial class Home3DShowcaseBuilder{
    const string Craft="Assets/FieldStudio/Workshop/";
    static Material FinishPart(string id,string slot){
        bool glassSlot=slot.EndsWith("_glass");
        string key=glassSlot?"Smoked glass":slot;
        string file=Craft+key+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(file);
        if(m)return m;
        var folder=Studio+id+"/";
        if(!glassSlot&&Directory.GetFiles(folder,id+"_diff_*.jpg").Length==1 && Directory.GetFiles(folder,"*_diff_*.jpg").Length==1)return Surface(id);
        m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=key,enableInstancing=true};
        if(glassSlot){
            m.color=new Color(.085f,.102f,.109f,.28f);
            m.SetFloat("_Surface",1);m.SetFloat("_SrcBlend",5);m.SetFloat("_DstBlend",10);
            m.SetFloat("_ZWrite",0);m.SetFloat("_Smoothness",.956f);m.SetFloat("_Metallic",.26f);
            m.SetOverrideTag("RenderType","Transparent");m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.renderQueue=3000;
        }else{
            string path=folder+slot;
            var diffuse=Directory.GetFiles(folder,slot+"_diff_*.jpg").OrderByDescending(s=>s).FirstOrDefault();
            var color=diffuse==null?null:AssetDatabase.LoadAssetAtPath<Texture2D>(diffuse);
            if(!color)throw new IOException("Missing finish "+path);
            m.mainTexture=color;
            var normal=Directory.GetFiles(folder,slot+"_nor_gl_*.jpg").OrderByDescending(s=>s).FirstOrDefault();
            if(normal!=null){
                m.SetTexture("_BumpMap",FieldTexture(id+"/"+Path.GetFileNameWithoutExtension(normal),true));
                m.EnableKeyword("_NORMALMAP");
            }
            var map=Directory.GetFiles(folder,slot+"_arm_*.jpg").FirstOrDefault();
            var rough=Directory.GetFiles(folder,slot+"_rough*.jpg").FirstOrDefault();
            if(map!=null||rough!=null){
                var tex=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
                tex.LoadImage(File.ReadAllBytes(map??rough));var px=tex.GetPixels32();
                for(int j=0;j<px.Length;j++){
                    var c=px[j];px[j]=new Color32(map!=null?c.b:(byte)0,map!=null?c.r:(byte)255,0,(byte)(255-c.g));
                }
                var mask=new Texture2D(tex.width,tex.height,TextureFormat.RGBA32,true,true);
                Object.DestroyImmediate(tex);
                mask.SetPixels32(px);mask.Apply();if(mask.width%4==0&&mask.height%4==0)EditorUtility.CompressTexture(mask,TextureFormat.BC7,TextureCompressionQuality.Normal);
                AssetDatabase.CreateAsset(mask,Craft+key+" Mask.asset");
                m.SetTexture("_MetallicGlossMap",mask);m.SetTexture("_OcclusionMap",mask);
                m.EnableKeyword("_METALLICSPECGLOSSMAP");m.EnableKeyword("_OCCLUSIONMAP");
            }
            m.SetFloat("_Smoothness",.78f);
        }
        AssetDatabase.CreateAsset(m,file);return m;
    }
    static void Outfit(){
        if(!AssetDatabase.IsValidFolder(Craft.TrimEnd('/')))AssetDatabase.CreateFolder("Assets/FieldStudio","Workshop");
        if(GameObject.Find("Studio • crafted furnishings"))return;
        var root=new GameObject("Studio • crafted furnishings").transform;
        const float floor=2.5886f;
        float Set(string id,float x,float z,float yaw,float width,float y=floor,bool blocking=true,float height=0){
            var stand=new GameObject("Fitted • "+id).transform;stand.SetParent(root,false);
            var model=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Studio+id+"/model.fbx"),stand);
            var parts=model.GetComponentsInChildren<Renderer>();
            if(parts.Length==0)throw new IOException(id);
            var b=parts[0].bounds;
            foreach(var r in parts){
                b.Encapsulate(r.bounds);
                r.sharedMaterials=r.sharedMaterials.Select(m=>FinishPart(id,m.name)).ToArray();
                if(r is SkinnedMeshRenderer skin)skin.updateWhenOffscreen=false;
            }
            float ratio=width/b.size.x;
            var size=b.size*ratio;
            if(height>0)size.y=height;
            if(size.z>2.05f||size.y>2.76f||size.y<.025f)throw new IOException("Scale "+id+" "+size);
            model.transform.position-=new Vector3(b.center.x,b.min.y,b.center.z);
            stand.localScale=new Vector3(ratio,size.y/b.size.y,ratio);
            stand.SetPositionAndRotation(new Vector3(x,y,z),Quaternion.Euler(0,yaw,0));
            if(blocking){
                var hit=new GameObject("Footprint • "+id){layer=9};
                hit.transform.SetParent(stand,false);
                var box=hit.AddComponent<BoxCollider>();
                box.center=Vector3.up*b.size.y*.5f;box.size=new Vector3(.92f*b.size.x,b.size.y,.92f*b.size.z);
            }
            Debug.Log("FURNISHED "+id+" "+stand.position+" "+size);
            return y+size.y;
        }
        // The TV faces east. A pair of working storage surfaces flanks the set.
        float h=Set("side_table_01",-12.58f,9.58f,90,.65f);
        Set("ceramic_vase_01",-12.58f,9.58f,102,.218f,h,false);
        Set("vintage_grandfather_clock_01",-12.86f,13.92f,90,.665f);
        h=Set("chinese_console_table",-1.51f,6.83f,0,1.86f);
        Set("wicker_basket_01",-1.94f,6.82f,13,.314f,h,false);
        Set("mantel_clock_01",-1.05f,6.81f,0,.395f,h,false);
        Set("painted_wooden_bench",-10.88f,16.5f,180,1.37f);
        // Storage and reading in the north rooms.
        h=Set("painted_wooden_nightstand",-19.61f,27.18f,180,.525f);
        Set("alarm_clock_01",-19.61f,27.18f,156,.18f,h,false);
        Set("vintage_suitcase",-20.83f,19.19f,41,.79f);
        Set("painted_wooden_bench",-18.15f,24.6f,180,1.49f);
        Set("vintage_cabinet_01",-7.21f,25.37f,90,2.13f);
        h=Set("painted_wooden_shelves",2.72f,21.73f,-90,.622f);
        Set("ceramic_vase_01",2.72f,21.73f,-152,.162f,h,false);
        h=Set("chinese_console_table",1.31f,18.16f,0,1.96f);
        Set("book_encyclopedia_set_01",1.1f,18.16f,0,.827f,h,false);
        Set("modern_arm_chair_01",1.73f,25.63f,211,.87f);
        h=Set("side_table_01",.73f,25.11f,-151,.53f);
        Set("brass_candleholders",.73f,25.11f,28,.285f,h,false);
        // Leave the central through-route clear between galley and utility balcony.
        h=Set("electric_stove",11.09f,25.335f,-90,.673f,floor,true,.934f);
        Set("brass_pot_01",11.09f,25.335f,-112,.304f,h,false);
        Set("painted_wooden_shelves",4.435f,26.62f,90,.75f);
        Set("wicker_basket_01",10.13f,16.36f,-23,.425f,3.402f,false);
        Set("wicker_basket_01",-20.21f,7.26f,64,.515f);
        Set("painted_wooden_bench",10.98f,8.12f,-90,1.31f);
        Set("ornate_mirror_01",-10.39f,6.59f,0,.69f,3.46f,false);
        // A long pendant at the entrance. Keep the light source inside the shade.
        float top=Set("modern_ceiling_lamp_01",-4.96f,8.19f,0,.46f,4.825f,false,.985f);
        var small=new GameObject("Candlelight").AddComponent<Light>();
        small.transform.SetParent(root,false);small.transform.position=new Vector3(-4.96f,4.765f,8.19f);
        small.intensity=2.27f;small.range=5.4f;small.color=new Color(1,.84f,.635f);
    }
    static void Finishes(){
        var walnut=Surface("american_walnut_veneer");
        var oakVeneer=Surface("red_oak_veneer");
        var marble=Surface("marble_01");
        var masonry=Surface("clay_plaster");
        var aggregate=Surface("terrazzo_tiles");
        var wool=Surface("poly_wool_herringbone");
        var flax=Surface("rough_linen");
        var renderers=Object.FindObjectsByType<MeshRenderer>();
        var groups=renderers.Where(r=>r.sharedMaterial).GroupBy(r=>r.sharedMaterial);
        foreach(var g in groups){
            var m=g.Key;
            if(!AssetDatabase.GetAssetPath(m).StartsWith(MatDir+"/")||m.shader.name!="Universal Render Pipeline/Lit")continue;
            void Map(Material src,Color c,float bump,float gloss,float repeat,bool keep=false){
                if(!keep){m.mainTexture=src.mainTexture;m.color=c;}
                m.SetTexture("_BumpMap",src.GetTexture("_BumpMap"));m.SetFloat("_BumpScale",bump);m.EnableKeyword("_NORMALMAP");
                m.SetTexture("_MetallicGlossMap",src.GetTexture("_MetallicGlossMap"));m.EnableKeyword("_METALLICSPECGLOSSMAP");
                m.SetFloat("_Smoothness",gloss);m.mainTextureScale=Vector2.one*repeat;
            }
            switch(m.name){
                case "Heartwood0":case "Heartwood1":case "Heartwood2":case "Heartwood3":
                    Map(oakVeneer,new Color(.93f,.85f,.764f),.46f,.62f,1.94f);break;
                case "Wood":Map(walnut,new Color(1.46f,1.35f,1.23f),.43f,.71f,1.41f);break;
                case "Limewash":Map(masonry,new Color(1.52f,1.54f,1.55f),.21f,.22f,1.7f);break;
                case "Plaster":Map(masonry,new Color(1.19f,1.16f,1.08f),.33f,.26f,1.32f);break;
                case "Honed limestone":Map(aggregate,new Color(.93f,.92f,.89f),.29f,.62f,1.43f);break;
                case "Kiln glaze":Map(marble,new Color(1.16f,1.17f,1.16f),.15f,.76f,1.49f);break;
                case "Sage":case "Sea salt panelling":Map(oakVeneer,new Color(.63f,.89f,.785f),.23f,.37f,1.47f);break;
                case "Ivory":Map(oakVeneer,new Color(1.32f,1.29f,1.18f),.28f,.48f,1.25f);break;
                case "Brass":case "Brushed nickel":
                    m.SetFloat("_Metallic",m.name=="Brass"?.81f:.74f);m.SetFloat("_Smoothness",.54f);
                    m.SetTexture("_BumpMap",null);m.DisableKeyword("_NORMALMAP");break;
                case "Enamel":m.SetFloat("_Smoothness",.43f);m.SetFloat("_Metallic",.14f);break;
                case "Lamp silk":Map(flax,new Color(1.52f,1.26f,.91f),.25f,.18f,2.8f);m.EnableKeyword("_EMISSION");break;
                case "Terracotta":Map(masonry,new Color(1.26f,.72f,.47f),.44f,.26f,2.05f);break;
                case "Duck egg":case "Rose linen":case "Saffron":case "Flax":Map(wool,m.color,.53f,.24f,2.31f,true);break;
                case "Raspberry":m.SetFloat("_Smoothness",.26f);m.SetTexture("_BumpMap",wool.GetTexture("_BumpMap"));m.EnableKeyword("_NORMALMAP");m.SetFloat("_BumpScale",.45f);break;
                case "Stone":case "Weathered limestone":m.SetFloat("_Smoothness",.185f);m.SetFloat("_BumpScale",.735f);break;
                case "Roof":m.SetFloat("_Smoothness",.185f);m.SetFloat("_BumpScale",.88f);m.mainTextureScale=Vector2.one*1.7f;break;
                case "Bath water":m.SetFloat("_Smoothness",.94f);m.SetFloat("_Metallic",.09f);break;
                case "Midnight TV":m.SetFloat("_Smoothness",.74f);m.SetFloat("_Metallic",.29f);break;
                case "Sea glass":case "Silver mirror":m.SetFloat("_Smoothness",.935f);break;
                default:continue;
            }
            EditorUtility.SetDirty(m);
        }
    }
}
