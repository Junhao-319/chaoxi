using UnityEngine;
using UnityEditor;
using System.Linq;
using System.Collections.Generic;
using static UnityEngine.Mathf;

public static partial class Home3DShowcaseBuilder {
 const string NaturalDir="Assets/FieldStudio/Natural/";
 static Mesh StoreNatural(Mesh mesh,string key){
    mesh.name=key;
    string path=NaturalDir+key+".asset";
    var prior=AssetDatabase.LoadAssetAtPath<Mesh>(path);
    if(!prior){AssetDatabase.CreateAsset(mesh,path);return mesh;}
    EditorUtility.CopySerialized(mesh,prior);EditorUtility.SetDirty(prior);
    Object.DestroyImmediate(mesh);return prior;
 }
 static Material Finish(string source,string key,Color tint,float smooth,float bump,float scale=1){
    var src=Surface(source);
    string path=NaturalDir+key+".mat";
    var m=AssetDatabase.LoadAssetAtPath<Material>(path);
    if(!m){m=new Material(src);AssetDatabase.CreateAsset(m,path);}
    m.CopyPropertiesFromMaterial(src);m.name=key;m.color=tint;
    m.SetFloat("_Smoothness",smooth);m.SetFloat("_BumpScale",bump);
    m.mainTextureScale=Vector2.one*scale;
    foreach(string prop in new[]{"_BaseMap","_BumpMap","_MetallicGlossMap"}){
       var tex=m.GetTexture(prop);if(!tex)continue;
       if(tex.anisoLevel<5){tex.anisoLevel=5;tex.filterMode=FilterMode.Trilinear;EditorUtility.SetDirty(tex);}
    }
    EditorUtility.SetDirty(m);return m;
 }
 static GameObject NaturalMesh(Transform parent,Mesh mesh,Material m,string key){
    var obj=new GameObject(key){layer=13};
    obj.transform.SetParent(parent,false);
    obj.AddComponent<MeshFilter>().sharedMesh=StoreNatural(mesh,key);
    obj.AddComponent<MeshRenderer>().sharedMaterial=m;return obj;
 }
 static void FloorFinish(Transform root,MeshRenderer[] floor){
    if(floor.Length!=4)throw new System.IO.IOException("Expected four oak board groups");
    var bounds=floor[0].bounds;
    foreach(var f in floor){bounds.Encapsulate(f.bounds);f.enabled=false;}
    var rng=new System.Random(837);
    float Next()=> (float)rng.NextDouble();
    const int rows=120;
    float width=bounds.size.z/rows;
    var verts=new List<Vector3>();var tris=new List<int>();var uv=new List<Vector2>();
    for(int row=0;row<rows;row++){
        float z=bounds.min.z+width*row;
        float startX=row<rows/2?-13.505f:bounds.min.x;
        for(float x=startX;x<bounds.max.x-.001f;){
            float len=x==startX?.65f+Next()*1.98f:1.79f+Next()*1.1f;
            if(bounds.max.x-x-len<.55f)len=bounds.max.x-x;
            float a=Next()*3,b=Next()*2,grain=.54f+.14f*Next();
            int first=verts.Count;
            for(int j=0;j<4;j++)for(int i=0;i<4;i++){
                float Edge(int index,float size)=>index==0?0:index==1?.0037f:index==2?size-.0037f:size;
                float u=Edge(i,len),v=Edge(j,width);
                float recess=(i==0||i==3||j==0||j==3)?.0027f:0;
                verts.Add(new Vector3(x+u,bounds.max.y-recess,z+v));
                uv.Add(new Vector2(a+v*.98f,b+u*grain));
                if(i*j>0){int k=first+j*4+i;tris.AddRange(new[]{k-5,k-1,k,k-5,k,k-4});}
            }
            x+=len;
        }
    }
    var mesh=new Mesh();mesh.SetVertices(verts);mesh.SetTriangles(tris,0);mesh.SetUVs(0,uv);
    mesh.RecalculateNormals();mesh.RecalculateTangents();
    var oak=Finish("oak_veneer_01","Oiled floor",new Color(.96f,1.01f,1.09f),.44f,.56f);
    NaturalMesh(root,mesh,oak,"Staggered oak floor");
    Debug.Log("OAK "+bounds+" boards="+verts.Count/16);
 }
 // Create a continuous rounded cushion with an elliptical shoulder and two sewn welts.
 static Mesh SeatShape(int index){
    var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();
    const int steps=112;
    float Signed(float x,float e)=>Sign(x)*Pow(Abs(x),e);
    Vector3 Edge(int k,float u,float lift=0){
        float a=2*PI*k/steps;
        float x=Signed(Cos(a),.264f),z=Signed(Sin(a),.264f);
        float radial=Signed(Cos(u),.51f);
        float y=.106f*Signed(Sin(u),.63f);
        float wrinkle=.0038f*Sin(29*z+index)*Sin(13*x+1)*radial;
        float sink=.019f*Max(0,Sin(u))*(1-radial*radial);
        return new Vector3((.35f*radial+lift)*x,y+wrinkle-sink,(.311f*radial+lift)*z);
    }
    void Ring(System.Func<int,Vector3> shape,bool connect,float distance){
        float s=0;var prev=shape(0);
        for(int i=0;i<=steps;i++){
            var p=shape(i%steps);s+=Vector3.Distance(p,prev);prev=p;
            v.Add(p);uv.Add(distance>=1?new Vector2(s,distance):new Vector2(p.x,p.z)*(1+.42f*(.11f-Abs(p.y))));
            int k=v.Count-1;
            if(connect&&i>0)t.AddRange(new[]{k-steps-2,k-1,k,k-steps-2,k,k-steps-1});
        }
    }
    for(int j=0;j<=36;j++){
        float u=(j/36f-.5f)*(PI-.0001f);
        Ring(k=>Edge(k,u),j!=0,.92f*j/36);
    }
    foreach(int sign in new[]{1,-1})for(int j=0;j<=8;j++){
        float a=j*PI/4;
        Ring(k=>Edge(k,sign*.645f+.052f*Sin(a),.0047f*Cos(a)+.002f),j>0,1+j*.004f);
    }
    var m=new Mesh();m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(t,0);
    m.RecalculateNormals();m.RecalculateTangents();return m;
 }
 static void NaturalRooms(){
    if(!AssetDatabase.IsValidFolder(NaturalDir.TrimEnd('/')))AssetDatabase.CreateFolder("Assets/FieldStudio","Natural");
    var oldCedar=GameObject.Find("Studio • house in use");if(oldCedar)Object.DestroyImmediate(oldCedar); 
    const string key="Estate • natural surfaces";
    var prior=GameObject.Find(key);if(prior)Object.DestroyImmediate(prior);
    var root=new GameObject(key).transform;
    var all=Object.FindObjectsByType<MeshRenderer>().Where(r=>r.sharedMaterial).ToArray();
    FloorFinish(root,all.Where(r=>r.transform.root.name=="Cedar cottage"&&r.name.StartsWith("Heartwood")&&r.bounds.size.x>20).ToArray());
    var plaster=Finish("white_plaster_02","Warm chalk",new Color(1.01f,.924f,.785f),.18f,.39f,.49f);
    var oak=Finish("white_oak_veneer","Pale ash",new Color(1.05f,1.09f,1.07f),.47f,.67f);
    var pine=Finish("coated_pine_02","Weathered cedar",new Color(.76f,.98f,1.29f),.28f,.58f,.46f);
    var covers=new Dictionary<string,Material>();
    var colors=new Dictionary<string,Color>{{"Sage",new Color(.37f,.96f,.79f)},{"Rose linen",new Color(1.39f,.58f,.38f)},{"Saffron",new Color(1.65f,1.05f,.48f)},{"Duck egg",new Color(.23f,.52f,.83f)},{"Ivory",new Color(1.6f,1.79f,1.68f)},{"Enamel",new Color(.24f,.24f,.25f)}};
    foreach(var c in colors)covers[c.Key]=Finish("brown_leather","Binding "+c.Key,c.Value,.41f,.64f,1.33f);
    var linen=Finish("rough_linen","Cotton towels",new Color(1.48f,1.25f,.99f),.18f,.59f,1.03f);
    var rug=Finish("quatrefoil_jacquard_fabric","Cranberry jacquard",new Color(1.19f,1.92f,1.31f),.18f,1.07f,.45f);
    var seat=Finish("poly_wool_herringbone","Sage twill",new Color(1.16f,1.22f,.99f),.24f,.88f,1.32f);
    var baseMat=Finish("sofa_02","Carved settee",new Color(1.55f,1.68f,1.56f),.59f,.84f);
    var ceramic=Finish("white_plaster_02","Celadon",new Color(.54f,.95f,.85f),.74f,.087f,1.5f);
    var leaves=Finish("white_plaster_02","Potted foliage",new Color(.19f,.53f,.146f),.34f,.3f);
    var brass=AssetDatabase.LoadAssetAtPath<Material>(MatDir+"/Brass.mat");
    var nickel=AssetDatabase.LoadAssetAtPath<Material>(MatDir+"/Brushed nickel.mat");
    foreach(var m in new[]{brass,nickel}){
        m.DisableKeyword("_NORMALMAP");m.SetTexture("_BumpMap",null);
        m.SetFloat("_Metallic",m==brass?.93f:.88f);m.SetFloat("_Smoothness",m==brass?.415f:.47f);EditorUtility.SetDirty(m);
    }
    int count=0;
    foreach(var r in all){
        var owner=r.transform.root.name;var name=r.name;
        var b=r.bounds;var original=r.sharedMaterial;
        if(name=="sofa_02_Base"&&owner=="Studio • tailored rooms"){
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Studio+"sofa_02/model.fbx");
            var native=prefab.GetComponentsInChildren<MeshFilter>().First(a=>a.name==name);
            r.GetComponent<MeshFilter>().sharedMesh=native.sharedMesh;r.sharedMaterial=baseMat;
        }
        if(name=="sofa_02_Seat"&&owner=="Studio • tailored rooms"){
            r.enabled=false;
            for(int i=-1;i<=1;i++){
                var obj=NaturalMesh(root,SeatShape(i),seat,"Welted seat "+(i+1));
                obj.transform.position=b.center+new Vector3(.002f*i,.003f,.628f*i);
            }
        }
        if(owner=="Cedar cottage"&&(name=="Plaster"||name=="Limewash")){
            var mf=r.GetComponent<MeshFilter>();var src=mf.sharedMesh;
            var mesh=Object.Instantiate(src);var v=mesh.vertices;var norms=mesh.normals;
            var uv=new Vector2[v.Length];
            for(int j=0;j<v.Length;j++){
                Vector3 p=r.transform.TransformPoint(v[j]),n=r.transform.TransformDirection(norms[j]);
                uv[j]=Abs(n.y)>.74f?new Vector2(p.x,p.z):new Vector2(Abs(n.x)>.7f?p.z:p.x,p.y);
            }
            mesh.uv=uv;mesh.RecalculateTangents();
            mf.sharedMesh=StoreNatural(mesh,"Wall "+src.vertexCount+" "+b.center.ToString("F2").Replace(',','_'));
            r.sharedMaterial=plaster;count++;
        }
        if(owner.Contains("Porch")&&name=="Wood")r.sharedMaterial=pine;
        if(!owner.StartsWith("Cottage • "))continue;
        if(owner.EndsWith("study")&&covers.ContainsKey(name))r.sharedMaterial=covers[name];
        if(owner.EndsWith("living room")&&b.max.y<2.7f)r.enabled=false;
        if(owner.EndsWith("laundry")&&name=="Flax")r.sharedMaterial=linen;
        if(owner.EndsWith("laundry")&&name=="Ivory")r.sharedMaterial=oak;
        if(owner.EndsWith("bathroom")&&name=="Duck egg")r.sharedMaterial=ceramic;
        if(owner.EndsWith("bathroom")&&name=="Sea salt panelling")r.sharedMaterial=oak;
        if(owner.EndsWith("media")||owner.EndsWith("waterside balcony")||owner.EndsWith("bedroom wardrobe")||owner.EndsWith("breakfast")||owner.EndsWith("bathroom")||owner.EndsWith("hearth room")){
            if(name=="Sage"&&b.size.y<1)r.sharedMaterial=leaves;
            if(name=="Duck egg"&&b.max.y>2.78f&&!owner.EndsWith("bathroom"))r.sharedMaterial=ceramic;
        }
        if(owner.EndsWith("bedroom")&&name=="Saffron"&&b.size.y>.45f)r.sharedMaterial=linen;
    }
    QuietSurfaces(plaster,rug,baseMat);
    FinishTrim(root,brass,oak,rug,linen);Frames(root);
    GardenSpires(root);WetRooms(root);Drapery(root);Bedding(root);CedarRooms(brass,oak,linen,rug,seat,plaster,baseMat);ContactBake(root);ReflectedLight(root);Highland(root);SeasonalGround(root);
    Debug.Log("NATURAL walls "+count);
 }
}




