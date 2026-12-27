using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Linq;
public static partial class Home3DShowcaseBuilder {
    static void LiftRidge(Transform house){
        float peak=0;
        foreach(var mf in house.GetComponentsInChildren<MeshFilter>()){
            var mesh=mf.sharedMesh;
            if(!mesh||!mesh.isReadable||!AssetDatabase.GetAssetPath(mesh).StartsWith(MatDir+"/"))continue;
            var t=mf.transform;
            if(mf.GetComponent<Renderer>().bounds.max.y<5.32f)continue;
            var vertices=mesh.vertices;
            for(int i=0;i<vertices.Length;i++){
                var p=t.TransformPoint(vertices[i]);
                float lift=Mathf.Max(0,p.y-5.32f);
                p.y+=lift*1.3f;
                peak=Mathf.Max(peak,p.y);
                vertices[i]=t.InverseTransformPoint(p);
            }
            mesh.vertices=vertices;mesh.RecalculateBounds();mesh.RecalculateNormals();mesh.RecalculateTangents();
            EditorUtility.SetDirty(mesh);
        }
        Debug.Log("ESTATE_PEAK "+peak);
    }
    public static void SurveyFurniture(){
        EditorSceneManager.OpenScene(ScenePath);
        using var w=new StreamWriter("Library/fitting.txt");
        foreach(var l in Object.FindObjectsByType<Light>().Where(l=>l.name=="Candlelight"||l.name=="Window bounce"||l.type==LightType.Directional))
            w.WriteLine($"{l.name} {l.transform.position} {l.type} {l.intensity} {l.shadows} {l.transform.root.name}");
        foreach(var s in new[]{"electric_stove","painted_wooden_nightstand","painted_wooden_shelves","vintage_cabinet_01","mantel_clock_01","book_encyclopedia_set_01","wicker_basket_01","vintage_suitcase","brass_candleholders","ceramic_vase_01","modern_arm_chair_01","side_table_01","painted_wooden_bench","alarm_clock_01","brass_pot_01","ornate_mirror_01","vintage_grandfather_clock_01","modern_ceiling_lamp_01","chinese_console_table"}){
            var g=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Studio+s+"/model.fbx"));
            foreach(var r in g.GetComponentsInChildren<Renderer>().Take(25))w.WriteLine($"MODEL {s} {r.name} {r.GetType().Name} {r.bounds} "+string.Join("|",r.sharedMaterials.Select(x=>x?x.name:"none")));
            Object.DestroyImmediate(g);
        }
        foreach(var g in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().Where(g=>g.name.StartsWith("Cottage"))){
            w.WriteLine($"ROOM {g.name} {g.transform.position} {g.transform.eulerAngles}");
            foreach(var r in g.GetComponentsInChildren<MeshRenderer>()){
                w.WriteLine($" {r.transform.GetSiblingIndex()} {r.name} {r.sharedMaterial?.name} {r.bounds.center.ToString("F2")} {r.bounds.size.ToString("F2")} {r.shadowCastingMode}");
            }
        }
        foreach(var r in Object.FindObjectsByType<MeshRenderer>().Where(r=>r.sharedMaterial&&r.sharedMaterial.name=="WarmWindowGlass").Take(12))
            w.WriteLine($"PANE {r.transform.root.name} {r.bounds} {r.shadowCastingMode}");
    }
    const string DecorDir="Assets/FieldStudio/EstateJoinery/";
    static int detailIndex;
    static Material Fabric(string source,string label,Color tint,float smooth=.27f){
        string path=DecorDir+label+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat){
            var original=AssetDatabase.LoadAssetAtPath<Material>(Studio+source+"/Surface.mat");
            if(!original)original=Surface(source);
            mat=new Material(original){name=label};AssetDatabase.CreateAsset(mat,path);
        }
        mat.color=tint;mat.SetFloat("_Smoothness",smooth);mat.SetFloat("_BumpScale",.68f);
        EditorUtility.SetDirty(mat);return mat;
    }
    static Mesh SaveDetail(Mesh m){
        string path=DecorDir+"Detail"+(detailIndex++).ToString("D3")+".asset";
        var prior=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(prior){EditorUtility.CopySerialized(m,prior);EditorUtility.SetDirty(prior);return prior;}
        AssetDatabase.CreateAsset(m,path);return m;
    }
    static void Textile(MeshRenderer r,Material material,float repeat){
        var mf=r.GetComponent<MeshFilter>();
        var mesh=Object.Instantiate(mf.sharedMesh);
        var v=mesh.vertices;var normal=mesh.normals;
        var uv=new Vector2[v.Length];
        for(int i=0;i<v.Length;i++){
            var n=normal[i];var p=v[i];
            float x=Mathf.Abs(n.x),y=Mathf.Abs(n.y),z=Mathf.Abs(n.z);
            uv[i]=(x>y&&x>z?new Vector2(p.z,p.y):y>z?new Vector2(p.x,p.z):new Vector2(p.x,p.y))*repeat;
        }
        mesh.uv=uv;mesh.RecalculateTangents();
        mf.sharedMesh=SaveDetail(mesh);r.sharedMaterial=material;
    }
    static void Tailoring(Transform parent,Vector3 center,Material fabric,Material border,float half,float front,float back,float height,float drop,bool runner){
        // A continuous cloth with turned edges. Arc length UVs follow the vertical falls.
        int cols=116,rows=runner?40:112;
        var vertices=new System.Collections.Generic.List<Vector3>();
        var uv=new System.Collections.Generic.List<Vector2>();
        var body=new System.Collections.Generic.List<int>();var hem=new System.Collections.Generic.List<int>();
        float radius=.058f;
        Vector2 Edge(float distance){
            if(distance<0)return new Vector2(distance,0);
            float angle=Mathf.Min(Mathf.PI*.5f,distance/radius);
            return new Vector2(radius*Mathf.Sin(angle),radius*(1-Mathf.Cos(angle))+Mathf.Max(0,distance-radius*Mathf.PI*.5f));
        }
        for(int j=0;j<=rows;j++)for(int i=0;i<=cols;i++){
            float u=(float)i/cols,v=(float)j/rows;
            float x=(2*u-1)*(half+drop);
            float z=Mathf.Lerp(front-(runner?0:drop),back,v);
            float fx=Mathf.Abs(x)-half;
            var ex=Edge(fx);var ez=Edge(runner?-z+front:front-z);
            float y=height-Mathf.Sqrt(ex.y*ex.y+ez.y*ez.y);
            float fold=Mathf.Sin(z*16+x*5)+.5f*Mathf.Sin(z*29-x*3)+.27f*Mathf.Sin(z*55+x*6);
            float cross=Mathf.Sin(17*x-2*z)+.42f*Mathf.Sin(35*x+6*z)+.25f*Mathf.Sin(65*x);
            float falls=Mathf.Clamp01(Mathf.Max(fx,front-z)/drop);
            float lateral=Mathf.Sign(x)*(half+ex.x+ex.y*(.094f*fold+.074f));
            float length=front-ez.x-ez.y*(.079f*cross+.062f);
            y+=.009f*fold+.008f*cross+.0035f*Mathf.Sin(19*x+8*z)+.006f*falls*cross;
            float edge=Mathf.Min(Mathf.Min(u,1-u)*(half+drop)*2,Mathf.Min(v,1-v)*(back-front+drop));
            y-=.013f*Mathf.Exp(-edge*58);
            if(!runner){
                float tuck=back-z+.019f*cross;
                y+=.042f*Mathf.Exp(-Mathf.Pow((tuck-.087f)*18,2));
                y-=.021f*Mathf.Exp(-Mathf.Pow((tuck-.161f)*48,2));
                float quilt=Mathf.Min(Mathf.Abs(Mathf.Sin(x*10.6f)),Mathf.Abs(Mathf.Sin(z*10.6f)));
                y-=.007f*Mathf.Exp(-quilt*11);
            }
            vertices.Add(new Vector3(lateral,y,length));
            uv.Add(new Vector2(x,z)*(runner?2.95f:1.72f));
            int k=vertices.Count-1;
            if(i>0&&j>0){
                var tris=i==1||i==cols||j==1||j==rows||runner&&(j==6||j==9||j==32||j==35)?hem:body;
                tris.AddRange(new[]{k-cols-2,k-1,k,k-cols-2,k,k-cols-1});
            }
        }
        var mesh=new Mesh(){name=runner?"Herringbone runner":"Washed linen quilt"};
        mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.subMeshCount=2;mesh.SetTriangles(body,0);mesh.SetTriangles(hem,1);
        mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
        var go=new GameObject(mesh.name);go.transform.position=center;go.transform.SetParent(parent,true);
        go.AddComponent<MeshFilter>().sharedMesh=SaveDetail(mesh);
        go.AddComponent<MeshRenderer>().sharedMaterials=new[]{fabric,border};
    }
    static void FitStudio(){
        if(GameObject.Find("Studio • tailored rooms"))return;
        var room=new GameObject("Studio • tailored rooms");
        if(!AssetDatabase.IsValidFolder(DecorDir.TrimEnd('/')))AssetDatabase.CreateFolder("Assets/FieldStudio","EstateJoinery");
        detailIndex=0;
        var linen=Fabric("rough_linen","Washed linen",new Color(1.4f,1.05f,.79f));
        var moss=Fabric("poly_wool_herringbone","Juniper wool",new Color(.69f,.92f,.81f));
        var ivory=Fabric("wool_boucle","Ivory boucle",new Color(1.71f,1.68f,1.52f));
        var clay=Fabric("poly_wool_herringbone","Russet weave",new Color(1.47f,.79f,.51f));
        var rug=Fabric("poly_wool_herringbone","Undyed rug",new Color(1.31f,1.21f,1.08f));
        var oakMat=AssetDatabase.LoadAssetAtPath<Material>(MatDir+"/Heartwood1.mat");
        GameObject Room(string name)=>GameObject.Find("Cottage • "+name);
        var bed=new Vector3(-18.149f,2.5886f,26.601f);
        int clothCount=0;
        foreach(var r in Object.FindObjectsByType<MeshRenderer>()){
            var root=r.transform.root.name;
            if(!root.StartsWith("Cottage • ")||!r.sharedMaterial||r.sharedMaterial.name=="Surface")continue;
            var name=r.sharedMaterial.name;var b=r.bounds;
            if(root=="Cottage • bedroom"&&(name=="Rose linen"&&b.size.x<2||name=="Saffron"&&b.size.y<.13f)){
                r.enabled=false;continue;
            }
            if(root=="Cottage • media"&&name is "Wood" or "Sea salt panelling" or "Brass"){r.enabled=false;continue;}
            if(root=="Cottage • bedroom"&&name=="Rose linen"&&b.size.x>3){
                var mf=r.GetComponent<MeshFilter>();var m=Object.Instantiate(mf.sharedMesh);
                var verts=m.vertices;var t=m.triangles;var keep=new System.Collections.Generic.List<int>();
                for(int k=0;k<t.Length;k+=3){
                    var p=r.transform.TransformPoint(verts[t[k]]);
                    if(p.x< -16.9f&&p.z>25)continue;
                    keep.AddRange(new[]{t[k],t[k+1],t[k+2]});
                }
                m.triangles=keep.ToArray();m.RecalculateBounds();mf.sharedMesh=SaveDetail(m);
            }
            if(name is "Rose linen" or "Flax" or "Duck egg" or "Saffron" or "Sage" or "Ivory" or "Sea salt panelling" or "Lamp silk"){
                bool floor=b.max.y<2.7f;
                bool panel=root.Contains("cabinets")||root.EndsWith("counters")||root.EndsWith("breakfast")||root.EndsWith("kitchen")||root.EndsWith("bathroom");
                if(panel&&!floor){
                    if(name is "Sage" or "Sea salt panelling")Textile(r,oakMat,1.06f);
                    continue;
                }
                if(name=="Lamp silk")continue;
                var mat=name switch{
                    "Rose linen"=>clay,"Saffron"=>moss,"Duck egg"=>moss,"Sage"=>moss,
                    _=>floor?rug:ivory};
                if(root=="Cottage • living room")mat=name=="Rose linen"?rug:name=="Saffron"?ivory:moss;
                if(root=="Cottage • bedroom"&&name=="Flax")mat=linen;
                Textile(r,mat,floor?1.9f:2.3f);clothCount++;
            }
        }
        Tailoring(room.transform,bed,linen,ivory,.85f,-1.072f,.505f,.753f,.33f,false);
        Tailoring(room.transform,bed,moss,rug,.915f,-.916f,-.435f,.812f,.42f,true);
        var old=group;
        group=room;
        var cabinet=Piece("modern_wooden_cabinet",new Vector3(-12.776f,2.59f,11.454f),2.31f,90,.57f);
        var original=GameObject.Find("PH sofa_03");
        if(original){
            var sofa=Piece("sofa_02",original.transform.position,2.42f,-90,.945f);
            foreach(var r in sofa.GetComponentsInChildren<MeshRenderer>()){
                Textile(r,r.name.Contains("_Seat")?ivory:moss,2);
            }
            original.SetActive(false);
            var cushions=Piece("throw_pillows_01",original.transform.position+new Vector3(-.045f,.445f,.41f),1.06f,-90);
            Debug.Log("STUDIO_SOFA "+sofa.transform.position+" "+cushions.transform.position);
        }
        group=old;
        Debug.Log("STUDIO_CLOTH "+clothCount);
    }
    public static void BuildTailored(){
        var scene=EditorSceneManager.OpenScene(ScenePath);
        FitStudio();
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene))throw new IOException();
        BuildWindowsPlayer();
    }
}
