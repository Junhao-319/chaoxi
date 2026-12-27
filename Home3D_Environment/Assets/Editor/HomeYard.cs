using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;
using static UnityEngine.Mathf;
public static partial class Home3DShowcaseBuilder{
 const string Outside="Assets/FieldStudio/Outside/";
 public static void UpdateYard(){
    var scene=EditorSceneManager.OpenScene(ScenePath);
    OutsideFinish();
    AssetDatabase.SaveAssets();
    if(!EditorSceneManager.SaveScene(scene))throw new System.IO.IOException();
    BuildWindowsPlayer();
 }
 static void OutsideFinish(){
    ClearDeck(Object.FindFirstObjectByType<Home3DVisibility>());
    var shader=Shader.Find("Home/OutdoorCraft");
    foreach(var file in System.IO.Directory.GetFiles(Outside,"*.jpg")){
        string path=file.Replace('\\','/');
        var imp=(TextureImporter)AssetImporter.GetAtPath(path);
        bool normal=path.EndsWith("_nor_gl.jpg"),srgb=path.EndsWith("_Diffuse.jpg");
        var kind=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
        if(imp.textureType==kind&&imp.sRGBTexture==srgb&&imp.anisoLevel==8)continue;
        imp.textureType=kind;imp.sRGBTexture=srgb;imp.anisoLevel=8;imp.filterMode=FilterMode.Trilinear;imp.mipmapEnabled=true;
        imp.SaveAndReimport();
    }
    Material Make(string name,string source,Vector3 tint,int kind,float bump){
        string path=Outside+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(shader);AssetDatabase.CreateAsset(m,path);}
        m.shader=shader;
        void Map(string slot,string suffix){
            var t=AssetDatabase.LoadAssetAtPath<Texture2D>(Outside+source+"_"+suffix+".jpg");
            if(!t||t.width<2048)throw new System.IO.IOException(source+suffix);
            m.SetTexture(slot,t);
        }
        Map("_BaseMap","Diffuse");Map("_Normal","nor_gl");Map("_Arm","arm");
        m.SetVector("_Tone",new Vector4(tint.x,tint.y,tint.z,1));m.SetFloat("_Kind",kind);m.SetFloat("_Bump",bump);
        EditorUtility.SetDirty(m);return m;
    }
    var deck=Make("Old pine deck","japanese_cedar_planks",new(1.11f,1.045f,1.038f),1,.96f);
    var timber=Make("Sawn beams","rough_wood",new(1.34f,.93f,.61f),0,.821f);
    var rail=Make("Waxed chestnut","rough_wood",new(1.61f,1.28f,1.018f),0,.77f);
    var cream=Make("Faded milk paint","weathered_peeling_timber",new(1.19f,1.117f,.969f),2,.59f);
    var sage=Make("Bay leaf paint","weathered_peeling_timber",new(.164f,.328f,.223f),2,.64f);
    var rock=Make("Split limestone","rustic_stone_wall_02",new(.914f,.94f,1.035f),0,1.19f);
    var tile=Make("Blue slate","roof_slates_02",new(.243f,.349f,.468f),4,1.18f);
    var lime=Make("Exterior render","white_plaster_rough_02",new(1.18f,1.109f,.971f),3,.69f);
    var lane=Make("Moss setts","mossy_cobblestone",new(.881f,.867f,.835f),5,.914f);
    var copper=Make("Patinated copper","weathered_peeling_timber",Vector3.one,6,.295f);
    int changed=0,split=0,pathCount=0;
    var scopes=new HashSet<string>{"Water garden","Garden keepsakes","Tea and embers","Bellflower trail","Rose garden","Pond pavilion","Paddock","Orchard lane","Cedar cottage","Kitchen garden"};
    foreach(var r in Object.FindObjectsByType<MeshRenderer>()){
        string owner=r.transform.root.name,name=r.name,part=r.transform.parent?.name??"";
        if(!r.sharedMaterial||!r.TryGetComponent<MeshFilter>(out var mf)||!mf.sharedMesh)continue;
        if(owner=="Paddock"&&(r.sharedMaterial.name=="Boulder"||r.sharedMaterial==lane)&&r.bounds.size.y<.34f){
            r.sharedMaterial=lane;pathCount++;continue;
        }
        bool gable=name.StartsWith("Cedar Gable ")||name.StartsWith("Cedar Bower ");
        if(!scopes.Contains(owner)&&!gable)continue;
        if(part.Contains("firewood")||part.Contains("hinged door"))continue;
        if(owner=="Cedar cottage"&&part!="Lift roof"&&part!="Porch"&&!part.StartsWith("Her home"))continue;
        Material finish=null;
        bool wall=owner=="Cedar cottage"&&(name=="Limewash"||name=="Plaster");
        if(wall)finish=lime;
        if(name=="Wood")finish=part.Contains("porch deck")?deck:owner=="Water garden"||owner=="Tea and embers"?rail:timber;
        if(name=="Ivory")finish=cream;
        if(name=="Brass"&&owner=="Water garden")finish=copper;
        if(name=="Roof")finish=tile;
        if(name=="Stone")finish=rock;
        if(name=="Chalk lane")finish=lane;
        if(name=="Sage"&&part.Contains("front garden"))finish=sage;
        if(gable){
            if(name.EndsWith("Spruce shutters"))finish=sage;
            if(name.EndsWith("Smoked joinery"))finish=timber;
            if(name.EndsWith("Milk paint"))finish=cream;
        }
        if(!finish)continue;
        if(r.sharedMaterials.Contains(finish))continue;
        var src=mf.sharedMesh;
        if(!src.isReadable){Debug.Log("OUTSIDE_SKIP "+name);continue;}
        var mesh=Object.Instantiate(src);
        var verts=mesh.vertices;var norm=mesh.normals;var uv=mesh.uv;
        if(uv.Length!=verts.Length)uv=new Vector2[verts.Length];
        var indices=mesh.triangles;
        var exterior=new List<int>();var interior=new List<int>();
        var seen=new bool[verts.Length];
        var world=r.localToWorldMatrix;
        var inverse=world.inverse.transpose;
        for(int j=0;j<verts.Length;j++)verts[j]=world.MultiplyPoint3x4(verts[j]);
        // A connected face inherits the grain direction of its longest physical edge.
        var links=new int[verts.Length];
        for(int j=0;j<links.Length;j++)links[j]=j;
        int RootIndex(int j){while(links[j]!=j){links[j]=links[links[j]];j=links[j];}return j;}
        var longEdge=new Vector3[verts.Length];
        for(int j=0;j<indices.Length;j+=3){
            int a=indices[j],b=indices[j+1],c=indices[j+2];
            links[RootIndex(b)]=RootIndex(a);links[RootIndex(c)]=RootIndex(a);
        }
        for(int j=0;j<indices.Length;j+=3){
            int a=indices[j],b=indices[j+1],c=indices[j+2];
            Vector3 ab=verts[a]-verts[b],ac=verts[a]-verts[c],bc=verts[b]-verts[c];
            var edge=ab.sqrMagnitude>ac.sqrMagnitude?(ab.sqrMagnitude>bc.sqrMagnitude?(bc.sqrMagnitude>ac.sqrMagnitude?bc:ac):ab):(ac.sqrMagnitude>bc.sqrMagnitude?(bc.sqrMagnitude>ab.sqrMagnitude?bc:ab):ac);
            int root=RootIndex(a);
            if(edge.sqrMagnitude>longEdge[root].sqrMagnitude)longEdge[root]=edge;
        }
        for(int j=0;j<indices.Length;j+=3){
            int a=indices[j],b=indices[j+1],c=indices[j+2];
            var p=(verts[a]+verts[b]+verts[c])/3;
            var n=inverse.MultiplyVector(norm[a]).normalized;
            if(wall&&!(p.z<5.91f&&n.z<-.65f||p.z>28.7f&&n.z>.65f||p.x< -22.01f&&n.x<-.65f||p.x>12.01f&&n.x>.65f)){
                interior.Add(a);interior.Add(b);interior.Add(c);continue;
            }
            exterior.Add(a);exterior.Add(b);exterior.Add(c);
            int id=RootIndex(a);
            var v=longEdge[id].normalized;
            var u=Vector3.Cross(v,n).normalized;
            if(u.sqrMagnitude<.5f)u=Abs(v.y)<.8f?Vector3.up:Vector3.right;
            float seed=Repeat(id*.618034f,1);
            for(int t=0;t<3;t++){
                int index=indices[j+t];if(seen[index])continue;seen[index]=true;
                Vector3 q=verts[index];
                if(finish==tile){
                    var across=Vector3.Cross(Vector3.up,n).normalized;
                    if(across.sqrMagnitude<.5f)across=Vector3.right;
                    var slope=Vector3.Cross(n,across).normalized;
                    uv[index]=new Vector2(Vector3.Dot(q,across),Vector3.Dot(q,slope))/4.38f;
                }else if(finish==rock||finish==lime||finish==lane){
                    bool flat=Abs(n.y)>.65f;
                    uv[index]=new Vector2(flat||Abs(n.z)>Abs(n.x)?q.x:q.z,flat?q.z:q.y)/(wall?2.87f:finish==lane?2.1f:2.48f);
                }else if(finish==deck){
                    uv[index]=new Vector2(q.z/4.64f,q.x/3.51f+seed);
                }else{
                    uv[index]=new Vector2(Vector3.Dot(q,u)/1.63f+seed,Vector3.Dot(q,v)/2.06f+seed*.439f);
                }
            }
        }
        if(exterior.Count==0){Object.DestroyImmediate(mesh);continue;}
        mesh.uv=uv;
        if(interior.Count>0){
            mesh.subMeshCount=2;mesh.SetTriangles(interior,0);mesh.SetTriangles(exterior,1);
            r.sharedMaterials=new[]{r.sharedMaterial,finish};split++;
        }else r.sharedMaterial=finish;
        mesh.RecalculateTangents();
        string key="Outside "+AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(src))+" "+finish.name;
        mf.sharedMesh=StoreNatural(mesh,key);changed++;
    }
    TerracePass();Workshop();EavesAndVerge();
    Debug.Log($"OUTSIDE_READY meshes={changed} exteriorWalls={split} paving={pathCount}");
 }
}
