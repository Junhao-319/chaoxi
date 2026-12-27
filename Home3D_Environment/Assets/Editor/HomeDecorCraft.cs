using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using Unity.Collections;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using UObj=UnityEngine.Object;

public static partial class Home3DShowcaseBuilder {
 const string DecorHDir="Assets/FieldStudio/DecorCraftH/";
 static Dictionary<string,Material> hm;
 static List<string> hlog;
 static Transform hroot;
 static Material HMat(string n,string source,Color color,float smooth,float bump){
    var m=new Material(AssetDatabase.LoadAssetAtPath<Material>(NaturalDir+source+".mat"));m.name=n;
    m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",smooth);m.SetFloat("_BumpScale",bump);
    AssetDatabase.CreateAsset(m,DecorHDir+n+".mat");hm[n]=m;return m;
 }
 static Material HPlain(string n,Color c,float smooth,float metal=0){
    var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.name=n;m.color=c;
    m.SetFloat("_Smoothness",smooth);m.SetFloat("_Metallic",metal);
    AssetDatabase.CreateAsset(m,DecorHDir+n+".mat");hm[n]=m;return m;
 }
 static Color HC(float r,float g,float b)=>new Color(r,g,b,1);
 static void HMaterials(){
    HMat("Ivory plaster","Buttermilk lime",HC(1.51f,1.44f,1.30f),.19f,.19f);
    HMat("Ceiling milk","Buttermilk lime",HC(1.68f,1.59f,1.44f),.12f,.10f);
    HMat("Honey oak","Pale ash",HC(1.35f,1.21f,1.03f),.38f,.35f);
    HMat("Smoked oak","Recessed walnut",HC(1.34f,1.19f,.98f),.38f,.31f);
    HMat("Floor oak","Oiled floor",HC(1.27f,1.13f,.94f),.36f,.40f);
    HMat("Soft limestone","Shell limestone",HC(1.58f,1.49f,1.36f),.28f,.25f);
    HMat("Milk paint","Milk paint",HC(1.36f,1.30f,1.19f),.33f,.20f);
    HMat("Pale sage","Milk paint",HC(.77f,.88f,.73f),.32f,.18f);
    HMat("Little moss","Milk paint",HC(.52f,.67f,.50f),.33f,.18f);
    HMat("Oat fabric","Oat linen",HC(1.63f,1.45f,1.24f),.18f,.48f);
    HMat("Cream linen","Cloud flax",HC(1.65f,1.55f,1.42f),.17f,.45f);
    HMat("Rose linen","Cloud flax",HC(1.40f,1.02f,.95f),.15f,.50f);
    HMat("Sage cloth","Sage twill",HC(.83f,1.02f,.81f),.19f,.47f);
    HMat("Ochre woven","Piped cotton",HC(1.34f,1.07f,.74f),.16f,.45f);
    HMat("Wool main","Cloud flax",HC(1.41f,1.29f,1.12f),.13f,.59f);
    HMat("Wool border","Sage twill",HC(.86f,1.00f,.80f),.13f,.58f);
    HMat("Wool rose","Cloud flax",HC(1.24f,.90f,.84f),.13f,.58f);
    HPlain("Aged brass",HC(.55f,.34f,.16f),.55f,.77f);
    HPlain("Warm ceramic",HC(.83f,.75f,.61f),.43f);
    HPlain("White ceramic",HC(.94f,.88f,.78f),.34f);
    HPlain("Dark clay",HC(.35f,.20f,.13f),.24f);
    HPlain("Milled edge",HC(.69f,.58f,.45f),.33f);
    HPlain("Light wicker",HC(.65f,.47f,.28f),.24f);
    HPlain("Leaf sage",HC(.34f,.46f,.27f),.25f);
    HPlain("Petal tea",HC(.81f,.57f,.52f),.29f);
 }
 static bool HInterior(Vector3 p)=>p.x>-21.98f&&p.x<11.98f&&p.z>6.03f&&p.z<28.65f&&p.y>2.57f&&p.y<7.25f;
 static T HRoot<T>(string n) where T:Component=>GameObject.Find(n).GetComponent<T>();
 static void HReplace(MeshRenderer r,string mat){if(!r||!r.sharedMaterial)return;var a=r.sharedMaterials;for(int i=0;i<a.Length;i++)a[i]=hm[mat];r.sharedMaterials=a;}
 static void HSplit(MeshFilter f,string mat,Func<Vector3,Vector3,bool> pred){
    if(!f||!f.sharedMesh||!f.TryGetComponent<MeshRenderer>(out var r)||!r.enabled)return;
    var m=f.sharedMesh; var old=r.sharedMaterials;
    if(m.subMeshCount!=old.Length||!m.isReadable){hlog.Add("SKIP split "+InteriorPath(f.transform));return;}
    var v=m.vertices;var n=m.normals;var sets=new List<int[]>();var keep=new List<Material>();var inside=new List<int>();
    for(int k=0;k<m.subMeshCount;k++){
        var dst=new List<int>();var tris=m.GetTriangles(k);
        for(int i=0;i<tris.Length;i+=3){
            var a=tris[i];var b=tris[i+1];var c=tris[i+2];
            var p=f.transform.TransformPoint((v[a]+v[b]+v[c])/3);var q=f.transform.TransformDirection(n.Length==v.Length?(n[a]+n[b]+n[c]).normalized:Vector3.Cross(v[b]-v[a],v[c]-v[a]).normalized);
            if(pred(p,q))inside.AddRange(new[]{a,b,c});else dst.AddRange(new[]{a,b,c});
        }
        if(dst.Count>0){sets.Add(dst.ToArray());keep.Add(old[k]);}
    }
    if(inside.Count==0)return;
    if(sets.Count==0){HReplace(r,mat);return;}
    sets.Add(inside.ToArray());keep.Add(hm[mat]);
    var copy=UObj.Instantiate(m);copy.name="H indoor face "+f.name+" "+hlog.Count;copy.subMeshCount=sets.Count;
    for(int i=0;i<sets.Count;i++)copy.SetTriangles(sets[i],i,false);
    copy.RecalculateBounds();AssetDatabase.CreateAsset(copy,DecorHDir+copy.name+".asset");f.sharedMesh=copy;r.sharedMaterials=keep.ToArray();
    hlog.Add("Split "+InteriorPath(f.transform)+" selected triangles "+inside.Count/3);
 }
 static void HSkin(){
    foreach(var f in GameObject.Find("Cedar cottage").GetComponentsInChildren<MeshFilter>()){
        string target=f.name switch{"Limewash"=>"Ivory plaster","Plaster"=>"Ivory plaster","Sea salt panelling"=>"Pale sage","Ivory"=>"Ceiling milk","Wood"=>"Honey oak",_=>null};
        if(target!=null)HSplit(f,target,(p,n)=>HInterior(p)&&(f.name!="Plaster"||p.y<7.15f));
    }
    var nat=GameObject.Find("Estate • natural surfaces").transform;
    foreach(var r in nat.GetComponentsInChildren<MeshRenderer>()){
        string target=r.name switch{"Staggered oak floor"=>"Floor oak","Fitted limestone"=>"Soft limestone","Profiles Pale ash"=>"Honey oak","Profiles Sage beading"=>"Pale sage","Moulded portals Oiled casing"=>"Honey oak","Moulded portals Recessed walnut"=>"Smoked oak","Feather pillow 0"=>"Cream linen","Feather pillow 1"=>"Cream linen","Breakfast cushion"=>"Rose linen",_=>null};
        if(r.name.StartsWith("Welted seat"))target="Oat fabric";
        if(r.name=="Down duvet"){r.sharedMaterials=new[]{hm["Cream linen"],hm["Rose linen"]};continue;}
        if(r.name=="Woven throw"){r.sharedMaterials=new[]{hm["Sage cloth"],hm["Cream linen"]};continue;}
        if(r.name.StartsWith("Profiles")||r.name.StartsWith("Moulded")){if(target!=null)HSplit(r.GetComponent<MeshFilter>(),target,(p,n)=>HInterior(p));continue;}
        if(target!=null)HReplace(r,target);
        if(r.name.EndsWith("carpet")||r.name=="Cotton edging")r.enabled=false;
        if(r.sharedMaterial&&r.sharedMaterial.name=="Oat linen")HReplace(r,"Cream linen");
    }
    foreach(var root in UObj.FindObjectsByType<Transform>().Where(t=>!t.parent&&t.name.StartsWith("Cottage • "))){
        foreach(var r in root.GetComponentsInChildren<MeshRenderer>()){
            if(!r.enabled||!r.sharedMaterial)continue;
            var b=r.bounds;var m=r.sharedMaterial.name;
            if(b.max.y<2.64f&&b.size.x>.3f&&b.size.z>.3f&&(m.Contains("rug")||m=="Washed linen")){r.enabled=false;continue;}
            if(m=="Wood"||m=="Heartwood1"||m=="Recessed walnut")HReplace(r,"Honey oak");
            else if(m=="Moss coverlet"&&root.name=="Cottage • bedroom")HReplace(r,"Sage cloth");
            else if(m=="Juniper wool"||m=="Ivory boucle")HReplace(r,"Oat fabric");
            else if(m=="Cotton towels")HReplace(r,"Cream linen");
            if(root.name.Contains("base cabinets")&&r.name=="Ivory")HReplace(r,"Milk paint");
        }
    }
    foreach(var root in new[]{"Estate • fitted joinery","Studio • house in use"}){
        foreach(var r in GameObject.Find(root).GetComponentsInChildren<MeshRenderer>()){
            if(!r.enabled||!r.sharedMaterial||r.name=="Candlelight")continue;
            string n=r.name;string mat=r.sharedMaterial.name;
            if(mat=="Anatolian wool"||mat=="Cranberry jacquard"){if(r.bounds.max.y<2.66f)r.enabled=false;continue;}
            if(n.StartsWith("Joinery ")||n.StartsWith("Cedar ")){
                string target=mat switch{"Smoked oak"=>"Honey oak","Oiled walnut"=>"Smoked oak","Smoked joinery"=>"Honey oak","Spruce shutters"=>"Pale sage","Celadon oak"=>"Pale sage","Sage porcelain enamel"=>"Milk paint","Juniper wool"=>"Oat fabric","Forest tweed"=>"Sage cloth","Claret"=>"Rose linen","Madder"=>"Ochre woven","Pale ash"=>"Honey oak","Bath linen"=>"Cream linen","Cotton towels"=>"Cream linen","Milk paint"=>"Milk paint",_=>null};
                if(target!=null)HReplace(r,target);
            }
        }
    }
    foreach(var label in new[]{"Studio • collected furniture","Studio • crafted furnishings","Studio • house in use","Studio • tailored rooms","Cottage • Dining set","Cottage • Coffee table","Cottage • study","Cottage • bedroom","Cottage • bedroom wardrobe"}){
        var root=GameObject.Find(label);if(!root)continue;
        foreach(var r in root.GetComponentsInChildren<MeshRenderer>()){
            if(!r.enabled||!r.sharedMaterial)continue;
            string p=InteriorPath(r.transform).ToLowerInvariant();var old=r.sharedMaterials;var mats=old.ToArray();bool touched=false;
            for(int i=0;i<mats.Length;i++){
                if(!old[i])continue;
                var n=old[i].name.ToLowerInvariant();string target=null;
                if(n.Contains("arm_chair_01_pillow"))target="Oat fabric";
                else if(n.Contains("arm_chair_01_legs"))target="Honey oak";
                else if(n=="surface"&&(p.Contains("painted_wooden_cabinet")||p.Contains("painted_wooden_nightstand")||p.Contains("drawer_cabinet")))target="Milk paint";
                else if(n=="surface"&&(p.Contains("wooden_sofa")||p.Contains("wooden_bench")||p.Contains("wooden_stool")||p.Contains("rockingchair")||p.Contains("wooden_table")||p.Contains("wooden_display_shelves")||p.Contains("coffee_table")||p.Contains("side_table")||p.Contains("dining_chair")||p.Contains("bar_chair")||p.Contains("chinese_cabinet")||p.Contains("modern_wooden_cabinet")))target="Honey oak";
                else if(n=="surface"&&p.Contains("mid_century_lounge_chair"))target="Sage cloth";
                if(target!=null){mats[i]=hm[target];touched=true;}
            }
            if(touched)r.sharedMaterials=mats;
        }
    }
 }
 sealed class HGroup {
    public string Name;public readonly Dictionary<string,List<CombineInstance>> pieces=new();
    public readonly List<Mesh> temp=new();
    public HGroup(string n){Name=n;}
    public void Put(string mat, Mesh mesh,Vector3 p,Quaternion q,Vector3 scale){
        if(!pieces.TryGetValue(mat,out var list))pieces[mat]=list=new();
        list.Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.TRS(p,q,scale)});
        temp.Add(mesh);
    }
    public void Box(string mat,Vector3 p,Vector3 size,float radius=.018f,float yaw=0){
        Put(mat,CraftFBox(size,radius),p,Quaternion.Euler(0,yaw,0),Vector3.one);
    }
    public void Rod(string mat,Vector3 a,Vector3 b,float radius,int sides=14){
        float len=Vector3.Distance(a,b);if(len<.0005f)return;
        var mesh=CraftFSpin(sides,(0,0),(radius,0),(radius,len),(0,len));
        Put(mat,mesh,a,Quaternion.FromToRotation(Vector3.up,b-a),Vector3.one);
    }
    public void Spin(string mat,Vector3 p,params (float r,float y)[] profile)=>Put(mat,CraftFSpin(40,profile),p,Quaternion.identity,Vector3.one);
    public void Pillow(string mat,Vector3 p,Quaternion q,Vector3 scale,int seed)=>Put(mat,DownPillow(seed),p,q,scale);
    public void Save(){
        var root=new GameObject(Name);root.transform.SetParent(hroot,false);
        foreach(var kv in pieces){
            int vertices=kv.Value.Sum(c=>c.mesh.vertexCount);
            var m=new Mesh{name=Name+" "+kv.Key,indexFormat=vertices>=65530?IndexFormat.UInt32:IndexFormat.UInt16};
            m.CombineMeshes(kv.Value.ToArray(),true,true);m.RecalculateBounds();
            AssetDatabase.CreateAsset(m,DecorHDir+CraftFSafe(m.name)+".asset");
            var g=new GameObject(kv.Key);g.transform.SetParent(root.transform,false);
            g.AddComponent<MeshFilter>().sharedMesh=m;var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=hm[kv.Key];
            r.receiveShadows=true;r.shadowCastingMode=ShadowCastingMode.On;
            hlog.Add("Geometry "+Name+"/"+kv.Key+" pieces "+kv.Value.Count+" vertices "+m.vertexCount);
        }
        foreach(var mesh in temp.Distinct())UObj.DestroyImmediate(mesh);
    }
 }
 static Vector3 HP(float x,float y,float z)=>new Vector3(x,y,z);
 static void HRug(HGroup g,float x,float z,float w,float d,string edge){
    const float floor=2.5865f;
    g.Box(edge,HP(x,floor+.014f,z),HP(w,.028f,d),.012f);
    g.Box("Wool main",HP(x,floor+.027f,z),HP(w-.19f,.013f,d-.19f),.006f);
    // Woven binding narrows toward corners; two stitched stripes and individual natural tassels.
    foreach(int s in new[]{-1,1}){
        foreach(float offset in new[]{.056f,.092f}){
            g.Box("Cream linen",HP(x+s*(w*.5f-offset),floor+.030f,z),HP(.012f,.004f,d-.14f),.0015f);
            g.Box("Cream linen",HP(x,floor+.030f,z+s*(d*.5f-offset)),HP(w-.14f,.004f,.012f),.0015f);
        }
        int knots=CeilToInt(w/.048f);
        for(int i=0;i<knots;i++){
            float px=x-w*.5f+.035f+(w-.07f)*i/Max(1,knots-1);
            float l=.041f+.022f*(.5f+.5f*Sin(i*2.43f+s));
            g.Rod("Cream linen",HP(px,floor+.008f,z+s*(d*.5f-.004f)),HP(px+.009f*Sin(i),floor+.008f,z+s*(d*.5f+l)),.0038f,6);
        }
    }
 }
 static Mesh HFolds(float width,float length,float drape,int variant){
    const int w=32,h=42;var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();
    for(int j=0;j<=h;j++)for(int i=0;i<=w;i++){
        float x=(i/(float)w-.5f)*width,s=j/(float)h;
        float curl=Pow(Clamp01((s-.45f)/.55f),1.8f);
        float y=-drape*curl+.023f*Sin(i*.49f+variant)*(.5f+curl)+.010f*Sin(9*s+2*x);
        v.Add(HP(x,y,length*(s-.5f)-.13f*curl));uv.Add(new Vector2(x,s*length));
        int k=v.Count-1;if(i*j>0)t.AddRange(new[]{k-w-2,k-1,k,k-w-2,k,k-w-1,k-w-2,k,k-1,k-w-2,k-w-1,k});
    }
    var m=new Mesh();m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateTangents();return m;
 }
 static void HThrow(HGroup g,string mat,Vector3 p,float width,float length,float fall,float yaw,int variant){
    g.Put(mat,HFolds(width,length,fall,variant),p,Quaternion.Euler(0,yaw,0),Vector3.one);
 }
 static void HSpool(HGroup g,string mat,Vector3 p,float width,float d,float h){
    g.Box(mat,p,HP(width,h,d),Min(.045f,h*.45f));
    foreach(int s in new[]{-1,1})g.Rod("Cream linen",p+HP(-width*.43f,h*.36f,s*d*.42f),p+HP(width*.43f,h*.36f,s*d*.42f),.005f,10);
 }
 static void HCollision(string label,Vector3 p,Vector3 size,float yaw=0){
    // Kept only for actual new floor furniture, not trim/rugs or items on existing furniture.
    var g=new GameObject(label){layer=9};g.transform.SetParent(hroot,false);g.transform.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));
    var c=g.AddComponent<BoxCollider>();c.size=size;hlog.Add("New solid "+label+" "+V3i(p)+" size="+V3i(size));
 }
 static Transform HNearest(string root,string n,float x,float z){
    var t=GameObject.Find(root).transform;
    return Enumerable.Range(0,t.childCount).Select(i=>t.GetChild(i)).Where(c=>c.name==n).OrderBy(c=>(c.position-HP(x,c.position.y,z)).sqrMagnitude).FirstOrDefault();
 }
 static void HMove(string root,string n,float ox,float oz,float x,float z,float yaw){
    var t=HNearest(root,n,ox,oz);if(!t||Vector2.Distance(new Vector2(t.position.x,t.position.z),new Vector2(ox,oz))>.10f)throw new Exception("Expected furniture not found "+root+"/"+n);
    var from=t.position;var old=t.eulerAngles.y;t.SetPositionAndRotation(HP(x,from.y,z),Quaternion.Euler(0,yaw,0));
    hlog.Add($"Move {InteriorPath(t)} {V3i(from)}->{V3i(t.position)} yaw {old:F1}->{yaw:F1}");
 }
 static void HShade(HGroup g,Vector3 p,float radius,float height){
    // Independent ribbed, hollow fabric lampshade; open underside and seam on each pleat.
    var vertices=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
    const int steps=96;var rings=new[]{(radius,0f),(radius*.96f,.055f),(radius*.56f,height-.034f),(radius*.52f,height)};
    for(int side=0;side<2;side++)for(int j=0;j<rings.Length;j++)for(int i=0;i<=steps;i++){
        float a=2*PI*i/steps;var ring=rings[j];float r=ring.Item1+.008f*Cos(32*a)-(side==1?.007f:0);
        vertices.Add(HP(r*Cos(a),ring.Item2,r*Sin(a)));uv.Add(new Vector2(i/(float)steps,ring.Item2));
        int k=vertices.Count-1;if(i*j>0){int u=k-steps-1;tris.AddRange(side==0?new[]{u-1,k-1,k,u-1,k,u}:new[]{u-1,k,k-1,u-1,u,k});}
    }
    var m=new Mesh();m.SetVertices(vertices);m.SetUVs(0,uv);m.SetTriangles(tris,0);m.RecalculateNormals();m.RecalculateTangents();
    g.Put("Lamp silk",m,p,Quaternion.identity,Vector3.one);
    g.Spin("Aged brass",p,(radius+.002f,-.004f),(radius+.004f,.004f),(radius-.007f,.012f),(radius-.010f,.001f),(radius+.002f,-.004f));
    g.Spin("Aged brass",p+Vector3.up*height,(radius*.52f-.009f,-.004f),(radius*.52f+.005f,-.004f),(radius*.52f+.005f,.008f),(radius*.52f-.009f,.008f),(radius*.52f-.009f,-.004f));
 }
 static void HLamp(HGroup g,Vector3 p,float size,float power){
    g.Spin("Warm ceramic",p,(0,0),(.36f*size,0),(.39f*size,.025f*size),(.28f*size,.10f*size),(.30f*size,.18f*size),(.245f*size,.36f*size),(.095f*size,.42f*size),(.075f*size,.45f*size),(0,.45f*size));
    g.Rod("Aged brass",p+Vector3.up*.40f*size,p+Vector3.up*.72f*size,.023f*size);
    HShade(g,p+Vector3.up*.49f*size,.58f*size,.60f*size);
    g.Spin("White ceramic",p+Vector3.up*.49f*size,(0,-.018f),(.11f*size,0),(.15f*size,.12f*size),(.08f*size,.25f*size),(0,.28f*size));
    var light=new GameObject("Candlelight").AddComponent<Light>();light.transform.SetParent(hroot,false);
    light.transform.position=p+Vector3.up*.46f*size;light.transform.rotation=Quaternion.LookRotation(Vector3.down+Vector3.left*.09f);
    light.type=LightType.Spot;light.spotAngle=116;light.innerSpotAngle=58;light.color=HC(1,.77f,.52f);light.range=4.25f;light.intensity=power;light.shadows=LightShadows.None;
    hlog.Add("Localized linen-shade lamp "+V3i(light.transform.position));
 }
 static void HPlate(HGroup g,Vector3 p){
    g.Spin("White ceramic",p,(0,0),(.085f,0),(.091f,.006f),(.115f,.012f),(.144f,.027f),(.147f,.037f),(.139f,.040f),(.111f,.023f),(.080f,.014f),(0,.014f));
    g.Spin("Warm ceramic",p+Vector3.up*.037f,(.135f,0),(.140f,0),(.140f,.003f),(.135f,.003f),(.135f,0));
 }
 static void HVase(HGroup g,Vector3 p,float scale){
    g.Spin("Warm ceramic",p,(0,0),(.09f*scale,0),(.11f*scale,.03f*scale),(.14f*scale,.12f*scale),(.125f*scale,.22f*scale),(.058f*scale,.31f*scale),(.06f*scale,.36f*scale),(.05f*scale,.364f*scale),(.044f*scale,.31f*scale),(.09f*scale,.20f*scale),(0,.05f*scale));
    for(int i=0;i<5;i++){
        float a=i*2.4f,rr=(.07f+.025f*i)*scale;var start=p+Vector3.up*.26f*scale;var tip=p+HP(Cos(a)*rr,(.51f+.035f*i)*scale,Sin(a)*rr);
        g.Rod("Leaf sage",start,tip,.006f*scale,8);
        for(int side=0;side<3;side++){
            float b=a+side*2.09f;var pet=tip+HP(Cos(b)*.024f*scale,.010f*scale,Sin(b)*.024f*scale);
            g.Put("Petal tea",CraftFBox(new Vector3(.047f,.012f,.039f)*scale,.005f*scale),pet,Quaternion.Euler(16,b*Rad2Deg,12),Vector3.one);
        }
    }
 }
 static void HRemoveRugFaces(string root){
    foreach(var f in GameObject.Find(root).GetComponentsInChildren<MeshFilter>()){
        if(!f.TryGetComponent<MeshRenderer>(out var r)||!r.enabled||!f.sharedMesh||!f.sharedMesh.isReadable||!r.sharedMaterial)continue;
        if(r.bounds.min.y>2.636f||r.bounds.size.x<.8f||r.bounds.size.z<.55f)continue;
        if(!new[]{"Duck egg","Flax","Ivory","Sage"}.Contains(r.name))continue;
        var m=f.sharedMesh;var v=m.vertices;var world=f.transform.localToWorldMatrix;var cuts=new List<int[]>();int removed=0;
        for(int k=0;k<m.subMeshCount;k++){
            var tris=m.GetTriangles(k);var keep=new List<int>();
            for(int i=0;i<tris.Length;i+=3){float maxY=Max(world.MultiplyPoint3x4(v[tris[i]]).y,Max(world.MultiplyPoint3x4(v[tris[i+1]]).y,world.MultiplyPoint3x4(v[tris[i+2]]).y));
                if(maxY<=2.637f){removed++;continue;}keep.AddRange(new[]{tris[i],tris[i+1],tris[i+2]});
            }cuts.Add(keep.ToArray());
        }
        if(removed==0)continue;
        if(cuts.All(x=>x.Length==0)){r.enabled=false;continue;}
        var copy=UObj.Instantiate(m);copy.name="H rug extracted "+hlog.Count;for(int i=0;i<cuts.Count;i++)copy.SetTriangles(cuts[i],i,false);
        copy.RecalculateBounds();AssetDatabase.CreateAsset(copy,DecorHDir+copy.name+".asset");f.sharedMesh=copy;hlog.Add("Removed legacy flat rug faces "+removed+" "+InteriorPath(f.transform));
    }
 }
 static void HLiving(){
    var g=new HGroup("Living conversation");
    // Arrange the existing movable furniture facing the actual tea table; keep its exact interaction.
    HMove("Studio • collected furniture","Collection • modern_arm_chair_01",-9.36f,12.86f,-8.12f,13.28f,126);
    HMove("Studio • collected furniture","Collection • modern_arm_chair_01",-9.36f,10.21f,-8.17f,10.27f,54);
    HMove("Studio • collected furniture","Collection • coffee_table_round_01",-10.64f,11.50f,-9.80f,11.73f,13);
    HMove("Studio • collected furniture","Collection • side_table_01",-9.51f,13.72f,-9.23f,14.21f,5);
    HMove("Studio • collected furniture","Collection • painted_wooden_stool",-7.18f,10.88f,-10.33f,10.04f,24);
    HRug(g,-7.43f,11.87f,7.08f,4.62f,"Wool border");
    var tailored=GameObject.Find("Studio • tailored rooms");
    foreach(var r in tailored.GetComponentsInChildren<MeshRenderer>())if(r.name=="sofa_02_Base"||InteriorPath(r.transform).Contains("PH throw_pillows_01"))r.enabled=false;
    // The old seat anchor and sculpted cushion meshes stay at their audited position.
    float x=-4.3475f,z=11.886f;
    g.Box("Honey oak",HP(x,2.756f,z),HP(.95f,.105f,2.38f),.025f);
    foreach(float xx in new[]{x-.34f,x+.34f})foreach(float zz in new[]{z-1.02f,z+1.02f})g.Box("Smoked oak",HP(xx,2.675f,zz),HP(.075f,.173f,.075f),.012f);
    g.Box("Oat fabric",HP(x,2.916f,z),HP(1.02f,.275f,2.46f),.075f);
    g.Box("Oat fabric",HP(x+.365f,3.34f,z),HP(.29f,.84f,2.42f),.12f);
    foreach(int a in new[]{-1,1}){
        g.Box("Oat fabric",HP(x,3.174f,z+a*1.114f),HP(1.015f,.43f,.24f),.112f);
        g.Rod("Cream linen",HP(x-.426f,3.233f,z+a*1.114f),HP(x+.385f,3.233f,z+a*1.114f),.007f,12);
    }
    var q=Quaternion.LookRotation(Vector3.up,-Vector3.right);
    for(int i=0;i<3;i++){
        float zz=z+(i-1)*.733f;
        g.Pillow("Oat fabric",HP(x+.16f,3.411f,zz),q*Quaternion.Euler(-6,0,0),HP(.91f,.83f,1.04f),i+9);
        g.Rod("Milled edge",HP(x-.462f,2.988f,zz-.278f),HP(x-.462f,2.988f,zz+.278f),.004f,10);
    }
    g.Pillow("Rose linen",HP(x-.025f,3.378f,z-.735f),q*Quaternion.Euler(0,0,14),HP(.55f,.74f,.69f),22);
    g.Pillow("Sage cloth",HP(x-.075f,3.355f,z-.405f),q*Quaternion.Euler(4,5,-15),HP(.48f,.69f,.65f),21);
    g.Pillow("Cream linen",HP(x-.015f,3.385f,z+.73f),q*Quaternion.Euler(-8,6,-11),HP(.53f,.76f,.67f),23);
    HThrow(g,"Ochre woven",HP(x-.21f,3.37f,z+1.045f),.39f,.96f,.47f,-90,4);
    // A low tea table keeps every realtime tea target. A woven tray and vase at the spare end.
    g.Box("Wool main",HP(-5.642f,3.089f,11.46f),HP(.49f,.009f,.27f),.004f);
    HVase(g,HP(-9.8f,2.909f,11.73f),.68f);
    g.Save();
    var reading=new HGroup("Library and window conversation");
    HRug(reading,.52f,14.53f,3.86f,3.44f,"Wool border");
    HRug(reading,-.25f,8.96f,2.11f,2.91f,"Wool main");
    g=null;
    // The three-seater wood settee gets a fitted tufted seat, not loose props all over the room.
    reading.Box("Oat fabric",HP(.64f,3.10f,16.37f),HP(2.12f,.135f,.61f),.055f);
    reading.Pillow("Sage cloth",HP(-.04f,3.34f,16.52f),Quaternion.Euler(70,0,7),HP(.53f,.63f,.62f),3);
    reading.Pillow("Rose linen",HP(1.34f,3.35f,16.52f),Quaternion.Euler(70,0,-8),HP(.54f,.63f,.62f),4);
    HVase(reading,HP(.06f,2.951f,15.27f),.56f);
    reading.Save();
 }
 static void HBedroom(){
    var g=new HGroup("Sleep and reading");
    HRug(g,-18.149f,25.53f,3.80f,4.24f,"Wool rose");
    HRug(g,-12.87f,22.14f,3.65f,3.08f,"Wool border");
    HRug(g,-16.17f,19.61f,3.38f,2.51f,"Wool main");
    var bench=HNearest("Studio • crafted furnishings","Fitted • painted_wooden_bench",-18.15f,24.60f);
    if(bench)foreach(var r in bench.GetComponentsInChildren<MeshRenderer>())HReplace(r,"Honey oak");
    g.Box("Oat fabric",HP(-18.15f,3.139f,24.61f),HP(1.29f,.12f,.48f),.053f);
    g.Pillow("Rose linen",HP(-18.56f,3.248f,24.70f),Quaternion.Euler(13,8,4),HP(.49f,.42f,.5f),12);
    // The paired bedside light occupies the existing second table and has a real ceramic base and pleated shade.
    HLamp(g,HP(-19.61f,3.23f,27.28f),.34f,3.4f);
    // A split bed runner overlays the existing folded duvet at the foot with a light tactile hem.
    HThrow(g,"Rose linen",HP(-18.20f,3.325f,25.83f),.53f,1.14f,.26f,90,3);
    g.Save();
 }
 static void HStudy(){
    var g=new HGroup("Study and creative desk");
    HRug(g,-4.55f,22.07f,3.35f,3.64f,"Wool border");
    HRug(g,-2.31f,25.84f,3.20f,2.46f,"Wool main");
    HRug(g,1.08f,24.76f,3.12f,3.36f,"Wool rose");
    // Fitted lumbar support to the actual window reading chair; oak side table keeps the already existing game/interaction.
    var chair=HNearest("Studio • crafted furnishings","Fitted • modern_arm_chair_01",1.73f,25.63f);
    if(chair){
        var p=chair.position;var q=chair.rotation;
        g.Pillow("Rose linen",p+q*HP(0,.64f,-.17f),q*Quaternion.Euler(60,0,3),HP(.58f,.6f,.53f),17);
    }
    g.Box("Sage cloth",HP(-4.5761f,3.423f,22.65f),HP(.83f,.007f,.42f),.003f);
    // Real low desk organizer with slotted dividers, brass pull and writing tools, outside keyboard/mouse/diary region.
    var org=HP(-5.10f,3.431f,23.125f);
    g.Box("Honey oak",org+HP(0,.018f,0),HP(.32f,.036f,.20f),.009f);
    foreach(int i in new[]{-1,1}){
        g.Box("Honey oak",org+HP(i*.15f,.067f,0),HP(.018f,.105f,.20f),.004f);
        g.Box("Honey oak",org+HP(0,.067f,i*.09f),HP(.28f,.105f,.018f),.004f);
    }
    g.Box("Honey oak",org+HP(.035f,.057f,0),HP(.015f,.084f,.18f),.004f);
    for(int i=0;i<4;i++)g.Rod(i%2==0?"Smoked oak":"Ochre woven",org+HP(-.09f+.023f*i,.038f,-.04f),org+HP(-.07f+.022f*i,.16f+.025f*i,.02f),.004f,10);
    g.Save();
 }

 static void HDiningSide(float x,float yaw){
    var root=GameObject.Find("Cottage • Dining set").transform;
    var src=HNearest("Cottage • Dining set","PH dining_chair_02",6.583f,22.819f);
    var vis=UObj.Instantiate(src.gameObject,root);vis.name="H dining side chair";vis.transform.SetPositionAndRotation(HP(x,src.position.y,23.658f),Quaternion.Euler(0,yaw,0));
    var use=root.GetComponentsInChildren<Home3DInteractable>().Where(a=>a.action==Home3DInteractable.Kind.Chair).OrderBy(a=>Vector3.Distance(a.transform.position,HP(6.583f,3.1086f,22.819f))).First();
    var action=UObj.Instantiate(use.gameObject,root);action.name="H dining chair action";action.transform.SetPositionAndRotation(HP(x,use.transform.position.y,23.658f),Quaternion.Euler(0,yaw,0));
    action.GetComponent<Home3DInteractable>().prompt="坐在餐椅上";
    hlog.Add("Dining side chair and original chair interaction "+V3i(vis.transform.position));
 }
 static void HKitchen(){
    var g=new HGroup("Kitchen and dining");
    HRug(g,6.583f,23.66f,3.18f,3.32f,"Wool border");
    HRug(g,9.96f,23.42f,1.10f,3.11f,"Wool main");
    HDiningSide(5.744f,90);HDiningSide(7.422f,270);
    // Four shaped seat pads allow four seats to read together, with fabric edges and small rear ties.
    foreach(var pos in new[]{(6.583f,22.819f,0f),(6.583f,24.497f,180f),(5.744f,23.658f,90f),(7.422f,23.658f,270f)}){
        var p=HP(pos.Item1,3.071f,pos.Item2);var q=Quaternion.Euler(0,pos.Item3,0);
        g.Put("Oat fabric",CraftFBox(HP(.397f,.075f,.385f),.029f),p,q,Vector3.one);
        foreach(int s in new[]{-1,1})g.Rod("Cream linen",p+q*HP(s*.14f,.024f,-.16f),p+q*HP(s*.15f,-.01f,-.22f),.006f,8);
    }
    // Table stays centered at original tea action. Two quiet side settings on a woven cross runner.
    g.Box("Cream linen",HP(6.583f,3.3745f,23.658f),HP(.90f,.008f,.30f),.003f);
    foreach(int s in new[]{-1,1}){
        var q=HP(6.583f+s*.325f,3.383f,23.66f);
        HPlate(g,q);g.Rod("Aged brass",q+HP(-.014f,0,.17f),q+HP(.12f,0,.17f),.0045f,10);
        g.Box("Rose linen",q+HP(0,.011f,-.177f),HP(.14f,.015f,.07f),.006f);
    }
    // A matching kitchen rail holds a real towel and spoon set near the counter rather than scattering props.
    var rail=HP(10.64f,3.88f,24.15f);
    g.Rod("Aged brass",rail+HP(0,0,-.29f),rail+HP(0,0,.29f),.010f);
    foreach(int s in new[]{-1,1})g.Rod("Aged brass",rail+HP(0,0,s*.29f),rail+HP(.10f,0,s*.29f),.012f);
    // Towels hang below the rail with a folded top and layered edges.
    g.Box("Oat fabric",rail+HP(-.012f,-.163f,-.15f),HP(.027f,.322f,.195f),.011f);
    g.Box("Rose linen",rail+HP(-.027f,-.159f,-.15f),HP(.013f,.282f,.176f),.005f);
    foreach(int s in new[]{-1,1})g.Rod("Cream linen",rail+HP(-.039f,-.275f+s*.02f,-.232f),rail+HP(-.039f,-.275f+s*.02f,-.068f),.003f,8);
    g.Save();
    // Existing real refrigerator keeps its H/G geometry; repaint only porcelain door fronts.
    foreach(var r in UObj.FindObjectsByType<MeshRenderer>()){
        if(!r.enabled||!r.sharedMaterial)continue;
        if(InteriorPath(r.transform).StartsWith("Interior craft F/")&&r.sharedMaterial.name.Contains("Sage")&&r.bounds.center.x>10.3f&&Abs(r.bounds.center.z-19.61f)<.60f)HReplace(r,"Pale sage");
    }
 }
 static void HEntry(){
    var g=new HGroup("Welcoming entry");
    HRug(g,-5f,7.52f,1.72f,1.16f,"Wool main");
    HRug(g,-8.02f,8.17f,1.53f,1.95f,"Wool border");
    // Extend the existing shoe rack with a useful cushion and real wall rail; door remains fully unobstructed.
    g.Box("Oat fabric",HP(-8.186f,3.184f,6.837f),HP(.83f,.105f,.40f),.041f);
    g.Box("Honey oak",HP(-8.18f,4.047f,6.36f),HP(1.03f,.112f,.074f),.014f);
    foreach(int i in Enumerable.Range(0,4)){
        var p=HP(-8.59f+.27f*i,4.05f,6.404f);
        g.Rod("Aged brass",p,p+HP(0,0,.075f),.011f);
        g.Rod("Aged brass",p+HP(0,0,.075f),p+HP(0,.064f,.105f),.010f);
    }
    // A shaped hanging natural cotton scarf, leaving two empty hooks.
    HThrow(g,"Rose linen",HP(-8.30f,4.055f,6.493f),.21f,.17f,.56f,0,7);
    g.Save();
 }
 static void HBath(){
    var g=new HGroup("Bathroom spa linen");
    HRug(g,-15.61f,11.37f,1.12f,3.17f,"Wool border");
    HRug(g,-20.20f,14.18f,1.22f,2.25f,"Wool main");
    // A shallow oak tray and separate rolled towels sit on the existing cabinet to the left of the basin.
    var tray=HP(-14.34f,3.504f,12.10f);
    g.Box("Honey oak",tray,HP(.36f,.026f,.44f),.011f);
    foreach(int s in new[]{-1,1})g.Box("Honey oak",tray+HP(s*.17f,.035f,0),HP(.024f,.07f,.44f),.009f);
    foreach(int i in Enumerable.Range(0,2)){
        var p=tray+HP(-.073f+i*.146f,.075f,0);
        // Cloth roll with concentric end and slightly non-circular core.
        var mesh=CraftFSpin(36,(0,0),(.047f,0),(.056f,.01f),(.064f,.035f),(.064f,.25f),(.058f,.27f),(.012f,.28f),(0,.28f));
        g.Put(i==0?"Cream linen":"Sage cloth",mesh,p+HP(0,0,-.14f),Quaternion.Euler(90,0,0),Vector3.one);
    }
    var soap=HP(-14.31f,3.522f,10.115f);
    g.Spin("Warm ceramic",soap,(0,0),(.051f,0),(.074f,.013f),(.08f,.024f),(.05f,.016f),(0,.015f));
    g.Box("White ceramic",soap+HP(0,.037f,0),HP(.10f,.037f,.055f),.016f);
    g.Save();
 }
 static void HLaundry(){
    var g=new HGroup("Laundry folding station");
    HRug(g,8.65f,14.75f,1.56f,3.02f,"Wool border");
    // Stacks stay on the existing folding table, not in the player walkway.
    var p=HP(10.14f,3.421f,16.37f);
    for(int i=0;i<3;i++)HSpool(g,new[]{"Oat fabric","Rose linen","Cream linen"}[i],p+HP(0,.033f+i*.057f,0),.36f-.012f*i,.25f-.011f*i,.059f);
    // Real cloth basket rim; base is open and sides are woven strips.
    var c=HP(9.19f,2.593f,16.07f);
    g.Spin("Light wicker",c,(0,0),(.16f,0),(.18f,.019f),(.19f,.08f),(.205f,.295f),(.19f,.295f),(.176f,.08f),(0,.03f));
    for(int i=0;i<28;i++){float a=i*2*PI/28;g.Rod("Light wicker",c+HP(.18f*Cos(a),.03f,.18f*Sin(a)),c+HP(.205f*Cos(a),.306f,.205f*Sin(a)),.007f,8);}
    g.Spin("Honey oak",c,(.197f,.287f),(.213f,.287f),(.216f,.305f),(.198f,.314f),(.19f,.302f),(.197f,.287f));
    g.Box("Cream linen",c+HP(0,.265f,0),HP(.32f,.045f,.28f),.019f);
    g.Save();HCollision("Laundry basket",c+HP(0,.16f,0),HP(.41f,.32f,.41f));
 }
 static void HBalcony(){
    var g=new HGroup("Waterside tea terrace");
    HRug(g,8.42f,8.67f,3.12f,2.73f,"Wool border");
    HMove("Studio • collected furniture","Collection • Rockingchair_01",5.64f,7.39f,6.14f,8.40f,84);
    HMove("Studio • collected furniture","Collection • side_table_tall_01",6.44f,7.16f,5.82f,7.21f,22);
    var t=GameObject.Find("Studio • house in use");
    var rocker=HNearest(t.name,"Collection • Rockingchair_01",8.06f,7.18f);
    if(rocker)foreach(var r in rocker.GetComponentsInChildren<MeshRenderer>())if(r.sharedMaterial.name=="Surface")HReplace(r,"Honey oak");
    // Exterior shelter remains unmodified; only the furnishings within this attached room get a fitted cloth seat.
    g.Box("Oat fabric",HP(10.98f,3.10f,8.12f),HP(.48f,.12f,1.16f),.05f);
    g.Pillow("Rose linen",HP(10.99f,3.34f,8.53f),Quaternion.LookRotation(Vector3.up,Vector3.left),HP(.48f,.57f,.52f),32);
    g.Box("Sage cloth",HP(8.824f,3.071f,8.764f),HP(.40f,.072f,.39f),.032f);
    HVase(g,HP(8.06f,2.889f,8.40f),.47f);
    g.Save();
 }
 static void HLocalizedLighting(){
    var g=new HGroup("Evening task lights");
    HLamp(g,HP(-9.23f,3.105f,14.21f),.36f,4.1f);
    g.Save();
    foreach(var l in UObj.FindObjectsByType<Light>().Where(l=>l.name=="Candlelight"&&l.transform.root.name=="Estate • fitted joinery")){
        if(l.type==LightType.Spot){l.spotAngle=112;l.innerSpotAngle=57;l.range=5.2f;l.intensity*=1.12f;l.shadows=LightShadows.None;}
    }
 }
 public static void ApplyDecorH(){
    var dir=InteriorReviewDirectory();var scene=EditorSceneManager.OpenScene(ScenePath);
    if(GameObject.Find("Interior decor H")||AssetDatabase.IsValidFolder(DecorHDir.TrimEnd('/')))throw new Exception("H variant already exists, do not overwrite");
    AssetDatabase.CreateFolder("Assets/FieldStudio","DecorCraftH");hm=new();hlog=new();hroot=new GameObject("Interior decor H").transform;
    HMaterials();hm["Lamp silk"]=AssetDatabase.LoadAssetAtPath<Material>(MatDir+"/Lamp silk.mat");
    HSkin();
    foreach(var root in new[]{"Cottage • entry","Cottage • bedroom","Cottage • bedroom wardrobe","Cottage • media","Cottage • writing nook","Cottage • waterside balcony","Cottage • bathroom"})HRemoveRugFaces(root);
    HLiving();HBedroom();HStudy();HKitchen();HEntry();HBath();HLaundry();HBalcony();HLocalizedLighting();
    Physics.SyncTransforms();HContactBake();HReflectedLight();
    AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("H save failed");
    File.WriteAllLines(Path.Combine(dir,"H-Changes.tsv"),hlog);
    InteriorCollisionAudit(dir,"AfterH");
    Debug.Log("DECOR_H successful geometry/material groups="+hlog.Count+" actual scene saved");
 }
}

