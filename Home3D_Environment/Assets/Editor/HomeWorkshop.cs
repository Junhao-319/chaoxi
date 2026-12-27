using UnityEditor;
using UnityEngine;
using System.Linq;
using System.Collections.Generic;
using static UnityEngine.Mathf;
public static partial class Home3DShowcaseBuilder{
 static void Workshop(){
    foreach(var f in Object.FindObjectsByType<MeshFilter>()){
        if(!f.sharedMesh||!f.sharedMesh.name.StartsWith("Corrected "))continue;
        var path=AssetDatabase.GUIDToAssetPath(f.sharedMesh.name.Substring(10));
        var original=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!original)throw new System.IO.IOException("Original missing "+path);
        f.sharedMesh=original;
    }
    var test=MillPanel(new Vector3(.74f,.17f,.1f),.012f);
    var vertices=test.vertices;var indices=test.triangles;var normals=test.normals;
    for(int k=0;k<indices.Length;k+=3){
        int a=indices[k],b=indices[k+1],c=indices[k+2];
        if(Vector3.Dot(Vector3.Cross(vertices[b]-vertices[a],vertices[c]-vertices[a]),normals[a])<0)throw new System.Exception("Inverted board");
    }
    Object.DestroyImmediate(test);
    Debug.Log("P0_BOARD_NORMALS verified "+indices.Length/3);
    var old=GameObject.Find("Workshop joinery");if(old)Object.DestroyImmediate(old);
    var parent=new GameObject("Workshop joinery").transform;
    var bins=new Dictionary<Material,List<CombineInstance>>();
    var copper=AssetDatabase.LoadAssetAtPath<Material>(Outside+"Patinated copper.mat");
    var wood=AssetDatabase.LoadAssetAtPath<Material>(Outside+"Waxed chestnut.mat");
    var clay=Finish("clay_plaster","Fired clay",new Color(1.29f,.625f,.398f),.32f,.49f,1.33f);
    var slip=Finish("clay_plaster","Chalk slip",new Color(1.82f,1.61f,1.27f),.43f,.19f,1.34f);
    var soil=AssetDatabase.LoadAssetAtPath<Material>(MatDir+"/Loam.mat");
    var enamel=Finish("white_plaster_02","Pine enamel",new Color(.39f,.722f,.628f),.77f,.06f,1.47f);
    var dark=Finish("brown_leather","Spout holes",new Color(.09f,.09f,.09f),.12f,.1f);
    void Add(Material m,Mesh mesh,Vector3 p,Quaternion q){
        if(!bins.TryGetValue(m,out var list))bins[m]=list=new();
        list.Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.TRS(p,q,Vector3.one)});
    }
    void Flush(string key){
        foreach(var kv in bins){
            var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.CombineMeshes(kv.Value.ToArray());
            NaturalMesh(parent,mesh,kv.Key,"Workshop "+key+" "+kv.Key.name).layer=0;
            foreach(var item in kv.Value)Object.DestroyImmediate(item.mesh);
        }
        bins.Clear();
    }
    // Profiles run from the foot to the lip and return along the inner wall.
    void Spin(Material m,Vector3 p,Quaternion rot,int sides,params (float radius,float y)[] rings){
        var pos=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
        float s=0;
        for(int j=0;j<rings.Length;j++){
            var (radius,y)=rings[j];
            if(j>0)s+=Vector2.Distance(new(radius,y),new(rings[j-1].radius,rings[j-1].y));
            for(int i=0;i<=sides;i++){
                float u=i/(float)sides,t=u*2*PI;
                pos.Add(new Vector3(Cos(t)*radius,y,Sin(t)*radius));uv.Add(new Vector2(u,s));
                int a=pos.Count-1,b=a-sides-1;
                if(i*j>0)tris.AddRange(new[]{b-1,a-1,a,b-1,a,b});
            }
        }
        var mesh=new Mesh();mesh.SetVertices(pos);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();
        var normals=mesh.normals;
        for(int j=0;j<normals.Length;j+=sides+1)normals[j]=normals[j+sides]=(normals[j]+normals[j+sides]).normalized;
        mesh.normals=normals;mesh.RecalculateTangents();Add(m,mesh,p,rot);
    }
    var up=Quaternion.identity;
    void Ring(Material m,Vector3 p,float r,float w,float y){
        var profile=new (float,float)[11];
        for(int j=0;j<=10;j++){float a=j*PI*.2f;profile[j]=(r+w*Cos(a),y+w*Sin(a));}
        Spin(m,p,up,r>.2f?88:48,profile);
    }
    void Tube(Material m,Vector3 a,Vector3 b,float r){
        Spin(m,a,Quaternion.FromToRotation(Vector3.up,b-a),16,(r,-.001f),(r,Vector3.Distance(a,b)+.001f));
    }
    float floor=GameObject.Find("Cedar cottage").transform.Find("Her home • porch deck/Wood").GetComponent<Renderer>().bounds.max.y;
    foreach(var r in GameObject.Find("Cedar cottage").GetComponentsInChildren<MeshRenderer>().Where(r=>r.name=="Terracotta"&&r.transform.parent.name.EndsWith("front garden"))){
        r.enabled=false;
        var p=r.bounds.center;p.y=floor;
        Spin(clay,p,up,96,(.002f,0),(.421f,0),(.445f,.01f),(.451f,.032f),(.449f,.05f),(.468f,.062f),(.534f,.135f),(.589f,.263f),(.61f,.397f),(.615f,.42f),(.644f,.426f),(.653f,.446f),(.65f,.483f),(.633f,.492f),(.591f,.492f),(.582f,.479f),(.578f,.428f),(.56f,.287f));
        Ring(clay,p,.612f,.012f,.383f);Ring(slip,p,.606f,.006f,.354f);Ring(slip,p,.603f,.003f,.338f);
        Ring(clay,p,.48f,.012f,.079f);
        Spin(soil,p,up,80,(.58f,.432f),(.52f,.446f),(.23f,.457f),(0,.459f));
    }
    Flush("planters");
    void Filter(MeshFilter f,string key,System.Func<Vector3,bool> discard){
        var src=f.sharedMesh;if(src.name==key)return;
        var v=src.vertices;var t=src.triangles;var keep=new List<int>();
        for(int i=0;i<t.Length;i+=3){
            var p=f.transform.TransformPoint((v[t[i]]+v[t[i+1]]+v[t[i+2]])/3);
            if(!discard(p)){keep.Add(t[i]);keep.Add(t[i+1]);keep.Add(t[i+2]);}
        }
        var mesh=Object.Instantiate(src);mesh.triangles=keep.ToArray();f.sharedMesh=StoreNatural(mesh,key);
        Debug.Log("WORKSHOP_REPLACED "+key+" removed="+(t.Length-keep.Count)/3);
    }
    var garden=GameObject.Find("Garden keepsakes").transform;
    garden.Find("Brass").GetComponent<Renderer>().enabled=false;
    Filter(garden.Find("Sage").GetComponent<MeshFilter>(),"Path leaves",p=>p.x< -6.7f&&p.z>1.8f);
    var can=new Vector3(-7.39f,floor,2.29f);
    Spin(enamel,can,up,72,(0,0),(.156f,0),(.172f,.006f),(.178f,.018f),(.174f,.043f),(.174f,.245f),(.17f,.27f),(.148f,.299f),(.112f,.31f),(.108f,.322f),(.102f,.324f),(.099f,.301f),(.162f,.259f),(.163f,.025f),(0,.02f));
    foreach(float y in new[]{.042f,.057f,.222f,.237f})Ring(enamel,can,.174f,.004f,y);
    Ring(copper,can,.171f,.007f,.01f);Ring(copper,can,.106f,.006f,.323f);
    Spin(dark,can,up,40,(.163f,.175f),(0,.175f));
    var start=can+new Vector3(.119f,.081f,0);var axis=new Vector3(.82f,.621f,0).normalized;
    var tilt=Quaternion.FromToRotation(Vector3.up,axis);
    Spin(enamel,start,tilt,40,(.061f,0),(.057f,.09f),(.023f,.464f),(.022f,.488f));
    Spin(copper,start,tilt,48,(.024f,.427f),(.028f,.439f),(.027f,.469f),(.069f,.502f),(.073f,.515f),(.072f,.522f),(.061f,.524f),(0,.524f));
    for(int j=0;j<35;j++){
        float r=.0097f*Sqrt(j),a=2.4f*j;
        Spin(dark,start+tilt*new Vector3(Cos(a)*r,.5245f,Sin(a)*r),tilt,8,(.0029f,0),(0,0));
    }
    Tube(copper,can+new Vector3(.14f,.245f,0),start+axis*.326f,.006f);
    Vector3 Arc(float a)=>can+new Vector3(.154f*Cos(a),.271f+.232f*Sin(a),0);
    Vector3 Grip(float a)=>can+new Vector3(-.153f-.135f*Sin(a),.165f+.114f*Cos(a),0);
    for(int j=0;j<44;j++){
        float a=PI*j/44f,b=PI*(j+1)/44f;
        Tube(j>=13&&j<31?wood:copper,Arc(a),Arc(b),j>=13&&j<31?.018f:.011f);
        Tube(enamel,Grip(a),Grip(b),.014f);
    }
    Flush("watering");
    var seats=GameObject.Find("Tea and embers").transform.Find("Wood").GetComponent<MeshFilter>();
    // Both old benches were batched from nine complete boxes each.
    var originalSeats=AssetDatabase.LoadAssetAtPath<Mesh>(NaturalDir+"Terrace Fireside Wood.asset");
    if(!originalSeats)originalSeats=seats.sharedMesh;
    var seatMesh=Object.Instantiate(originalSeats);
    var boards=seatMesh.vertices;var faces=seatMesh.triangles;
    var keepFaces=new List<int>();
    for(int j=0;j<faces.Length;j+=3){
        int boxStart=(faces[j]/24)*24;
        Vector3 center=Vector3.zero;
        for(int k=0;k<24;k++)center+=boards[boxStart+k];
        center=seats.transform.TransformPoint(center/24f);
        if(center.x> -7.8f&&center.x< -1.85f&&center.z> -2.22f&&center.z<.2f&&center.y<3.38f)continue;
        keepFaces.Add(faces[j]);keepFaces.Add(faces[j+1]);keepFaces.Add(faces[j+2]);
    }
    int removed=(faces.Length-keepFaces.Count)/3;
    Debug.Log("P0_OLD_SEAT_TRIANGLES "+removed);
    if(removed!=216)throw new System.Exception("Unexpected old seat count "+removed);
    seatMesh.triangles=keepFaces.ToArray();seats.sharedMesh=StoreNatural(seatMesh,"Tea table frame");
    foreach(bool west in new[]{true,false}){
        var p=west?new Vector3(-6.72f,2.015f,-1.09f):new Vector3(-2.96f,2.03f,-.3f);
        var q=Quaternion.Euler(0,west?-69:8,0);
        void Plank(float x,float y,float z,float w,float h,float d,float tiltX=0){
            var mesh=MillPanel(new(w,h,d),.012f);var uv=mesh.uv;
            for(int k=0;k<uv.Length;k++)uv[k]=new Vector2(uv[k].y*.63f+y*1.69f,uv[k].x*.546f+x+z);
            mesh.uv=uv;mesh.RecalculateTangents();
            Add(wood,mesh,p+q*new Vector3(x,y,z),q*Quaternion.Euler(tiltX,0,0));
        }
        for(int i=-2;i<=2;i++)Plank(0,.476f,.107f*i,2.125f,.064f,.099f);
        for(int i=0;i<4;i++)Plank(0,.711f+.114f*i,.313f+.019f*i,2.111f,.104f,.05f,-9.5f);
        foreach(int s in new[]{1,-1}){
            float x=s*.83f;
            Plank(x,.201f,-.187f,.094f,.48f,.098f,-4);
            Plank(x,.547f,.256f,.096f,1.18f,.093f,9.5f);
            Plank(x,.397f,0,.11f,.103f,.554f);
            Plank(x,.159f,0,.061f,.078f,.41f);
            for(int j=-2;j<=2;j++)Spin(copper,p+q*new Vector3(x,.508f,j*.107f),up,12,(.009f,0),(.007f,.003f),(0,.004f));
            for(int j=0;j<4;j++)Spin(copper,p+q*new Vector3(x,.711f+.114f*j,.29f+.019f*j),q*Quaternion.Euler(-99,0,0),14,(.012f,0),(.009f,.006f),(0,.007f));
        }
        Plank(0,.175f,0,1.72f,.087f,.068f);
        Plank(0,.387f,-.198f,1.674f,.097f,.067f);
        Flush(west?"west seat":"east seat");
    }
    foreach(var b in Object.FindObjectsByType<BoxCollider>())if(b.name=="Footprint • wicker_basket_01"&&b.transform.position.x< -19.9f)
        b.transform.parent.position+=Vector3.right*.89f;
    ClearancePass();
    OpenBridge();
    var entry=new Vector3(.103f,2.56f,3.054f);
    Add(wood,MillPanel(new Vector3(.165f,1.153f,.165f),.013f),entry+up*Vector3.up*.56f,up);
    Add(copper,MillPanel(new Vector3(.212f,.046f,.212f),.009f),entry+Vector3.up*1.156f,up);
    Flush("bridge newel");
    // Rebuild the picnic furniture from separate, rounded boards and pegged rails.
    var table=seats.sharedMesh;
    var pts=table.vertices;
    var idx=table.triangles;
    var remaining=new List<int>();
    int count=0;
    for(int j=0;j<idx.Length;j+=3){
        int boxIndex=idx[j]/24*24;
        var c=Vector3.zero;
        for(int k=0;k<24;k++)c+=pts[boxIndex+k];
        c=seats.transform.TransformPoint(c/24f);
        if(Abs(c.x+10.47f)<1.02f&&Abs(c.z+1.68f)<1.2f&&c.y<2.91f){count++;continue;}
        remaining.Add(idx[j]);remaining.Add(idx[j+1]);remaining.Add(idx[j+2]);
    }
    if(count!=228)throw new System.Exception("Tea frame triangles "+count);
    var frame=Object.Instantiate(table);
    frame.triangles=remaining.ToArray();
    seats.sharedMesh=StoreNatural(frame,"Clearway tea lanterns");
    Vector3 origin=new(-10.47f,2.015f,-1.68f);
    void Board(float x,float y,float z,float w,float h,float d){
        var panel=MillPanel(new Vector3(w,h,d),.008f);
        var uv=panel.uv;
        for(int i=0;i<uv.Length;i++)uv[i]=new Vector2(uv[i].y*.76f+z*.86f,uv[i].x*.68f+x+.37f*y);
        panel.uv=uv;panel.RecalculateTangents();
        Add(wood,panel,origin+new Vector3(x,y,z),up);
    }
    for(int i=-3;i<=3;i++)Board(0,.844f,.149f*i,2.56f,.078f,.144f);
    foreach(int s in new[]{-1,1}){
        Board(0,.735f,.357f*s,1.81f,.14f,.061f);
        Board(s*.93f,.732f,0,.073f,.146f,.707f);
        for(int j=-2;j<=2;j++)Board(0,.489f,s*.95f+j*.111f,2.16f,.063f,.105f);
        Board(0,.232f,s*.95f,1.75f,.086f,.055f);
        foreach(int t in new[]{-1,1}){
            Board(t*.93f,.393f,s*.355f,.107f,.822f,.107f);
            Board(t*.82f,.412f,s*.95f,.093f,.09f,.526f);
            for(int j=-1;j<=1;j+=2)Board(t*.82f,.18f,s*.95f+j*.193f,.092f,.396f,.084f);
            for(int j=-2;j<=2;j++)Spin(copper,origin+new Vector3(t*.82f,.52f,s*.95f+j*.111f),up,12,(.007f,0),(.006f,.002f),(0,.003f));
            for(int j=0;j<2;j++)Spin(copper,origin+new Vector3(t*.93f,.714f+j*.048f,s*.407f),Quaternion.Euler(90*s,0,0),16,(.012f,0),(.009f,.006f),(0,.007f));
        }
    }
    Flush("tea terrace");
    Vector3 tray=origin+Vector3.up*.883f;
    // Remove only the original solid vessels. Keep the lantern, log seats and pergola.
    foreach(var key in new[]{"Ivory","Brass"}){
        var filter=GameObject.Find("Tea and embers").transform.Find(key).GetComponent<MeshFilter>();
        var src=AssetDatabase.LoadAssetAtPath<Mesh>(NaturalDir+"Clearway Tea "+key+".asset");
        if(!src)throw new System.Exception("Missing tea batch "+key);
        var v=src.vertices;
        var serviceFaces=src.triangles;
        var keep=new List<int>();
        for(int i=0;i<serviceFaces.Length;i+=3){
            var p=filter.transform.TransformPoint((v[serviceFaces[i]]+v[serviceFaces[i+1]]+v[serviceFaces[i+2]])/3)-tray;
            if(Abs(p.x)<.8f&&Abs(p.z)<.225f&&p.y>-.02f&&p.y<.47f)continue;
            keep.Add(serviceFaces[i]);keep.Add(serviceFaces[i+1]);keep.Add(serviceFaces[i+2]);
        }
        if(keep.Count==serviceFaces.Length||keep.Count==0)throw new System.Exception("Unexpected tea geometry "+key);
        var fresh=Object.Instantiate(src);fresh.triangles=keep.ToArray();
        filter.sharedMesh=StoreNatural(fresh,"Clearway fittings "+key);
        Debug.Log($"TEA_REPLACED {key} triangles={(serviceFaces.Length-keep.Count)/3}");
    }
    Material Glaze(string name,Color tint,float gloss,float metal=0){
        string path=NaturalDir+"Tea "+name+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}
        mat.color=tint;mat.SetFloat("_Smoothness",gloss);mat.SetFloat("_Metallic",metal);
        EditorUtility.SetDirty(mat);return mat;
    }
    var celadon=Glaze("celadon",new Color(.48f,.712f,.65f),.66f);
    var porcelain=Glaze("ivory",new Color(.891f,.858f,.764f),.61f);
    var line=Glaze("underglaze",new Color(.075f,.259f,.287f),.59f);
    var gilt=Glaze("gilt",new Color(.91f,.642f,.26f),.66f,.76f);
    var tea=Glaze("oolong",new Color(.326f,.133f,.049f),.925f);
    // Sweep a ring along a cubic in the vertical plane. The spout returns along its inner bore.
    void Sweep(Material mat,Vector3 at,Quaternion orientation,Vector2 a,Vector2 b,Vector2 c,Vector2 d,float r0,float r1,bool hollow=false){
        var vv=new List<Vector3>();var tri=new List<int>();var st=new List<Vector2>();
        const int n=32,m=24;
        int end=hollow?2*n+1:n;
        for(int k=0;k<=end;k++){
            bool inner=k>n;
            float t=(inner?end-k:k)/(float)n,u=1-t;
            Vector2 center=u*u*u*a+3*u*u*t*b+3*u*t*t*c+t*t*t*d;
            Vector2 dir=(u*u*(b-a)+2*u*t*(c-b)+t*t*(d-c)).normalized;
            float radius=Lerp(r0,r1,1-u*u)-(inner?.004f:0);
            for(int j=0;j<m;j++){
                float w=2*PI*j/m;
                vv.Add(new Vector3(center.x-dir.y*radius*Cos(w),center.y+dir.x*radius*Cos(w),radius*Sin(w)));
                st.Add(new Vector2(t,j/(float)m));
                if(k==0)continue;
                int x=(k-1)*m+j,y=(k-1)*m+(j+1)%m;
                tri.AddRange(new[]{x,y,x+m,y,y+m,x+m});
            }
        }
        var mesh=new Mesh();mesh.SetVertices(vv);mesh.SetUVs(0,st);mesh.SetTriangles(tri,0);mesh.RecalculateNormals();mesh.RecalculateTangents();
        Add(mat,mesh,at,orientation);
    }
    Spin(celadon,tray,up,96,(0,0),(.089f,0),(.092f,.005f),(.092f,.014f),(.114f,.022f),(.138f,.041f),(.154f,.063f),(.163f,.092f),(.166f,.118f),(.163f,.146f),(.152f,.175f),(.136f,.194f),(.111f,.211f),(.09f,.216f),(.089f,.226f),(.085f,.23f),(.078f,.225f),(.078f,.207f));
    Ring(line,tray,.092f,.0028f,.012f);Ring(gilt,tray,.089f,.002f,.225f);
    Ring(line,tray,.151f,.0024f,.176f);Ring(line,tray,.146f,.0013f,.183f);
    Spin(porcelain,tray,up,80,(.001f,.227f),(.091f,.227f),(.095f,.23f),(.094f,.236f),(.077f,.244f),(.049f,.251f),(.026f,.254f),(0,.255f));
    Spin(line,tray,up,48,(.02f,.253f),(.014f,.263f),(.023f,.277f),(.024f,.284f),(.02f,.291f),(.011f,.296f),(0,.297f));
    Ring(gilt,tray,.022f,.002f,.255f);
    Sweep(celadon,tray,up,new(-.121f,.18f),new(-.307f,.263f),new(-.301f,.052f),new(-.133f,.063f),.016f,.013f);
    Sweep(celadon,tray,up,new(.124f,.079f),new(.239f,.09f),new(.221f,.222f),new(.302f,.23f),.051f,.021f,true);
    foreach(int sign in new[]{-1,1}){
        var saucer=tray+new Vector3(sign*.48f,0,sign<0?.092f:-.093f);
        Spin(porcelain,saucer,up,64,(0,0),(.054f,0),(.093f,.006f),(.113f,.014f),(.116f,.017f),(.113f,.02f),(.078f,.009f),(.054f,.006f),(0,.006f));
        Ring(gilt,saucer,.113f,.0015f,.019f);
        Ring(line,saucer,.101f,.0013f,.016f);
        var cup=saucer+Vector3.up*.006f;
        Spin(celadon,cup,up,64,(0,0),(.037f,0),(.039f,.006f),(.039f,.011f),(.052f,.019f),(.061f,.035f),(.066f,.059f),(.067f,.086f),(.066f,.091f),(.063f,.091f),(.062f,.087f),(.061f,.054f),(.055f,.031f),(.044f,.019f),(0,.014f));
        Ring(gilt,cup,.065f,.002f,.091f);
        Ring(line,cup,.0668f,.0017f,.082f);
        Spin(tea,cup,up,64,(.062f,.077f),(.06f,.075f),(0,.075f));
        Sweep(celadon,cup,Quaternion.Euler(0,sign<0?156:-32,0),new(.062f,.077f),new(.123f,.094f),new(.118f,.027f),new(.055f,.027f),.007f,.006f);
    }
    Flush("celadon service");
    // Mill masonry and window joinery, anchored to the relocated mill hub.
    var mill=GameObject.Find("North windmill").transform;
    var hub=GameObject.Find("Mill sails").transform.position+new Vector3(0,-7,3.7f);
    Material Exterior(string key)=>AssetDatabase.LoadAssetAtPath<Material>(Outside+key+".mat");
    var plaster=Exterior("Exterior render");
    var stone=Exterior("Split limestone");
    var roof=Exterior("Blue slate");
    var milk=Exterior("Faded milk paint");
    var beam=Exterior("Sawn beams");
    foreach(var f in mill.GetComponentsInChildren<MeshFilter>()){
        var r=f.GetComponent<MeshRenderer>();
        if(r.bounds.size.y>9)r.sharedMaterial=plaster;
        else if(r.bounds.size.x>6)r.sharedMaterial=roof;
        else if(r.bounds.size.x>5)r.sharedMaterial=beam;
        else continue;
        if(f.sharedMesh.name.StartsWith("Mill finish "))continue;
        var m=Object.Instantiate(f.sharedMesh);
        var coords=m.uv;
        var positions=m.vertices;
        for(int i=0;i<coords.Length;i++){
            var p=f.transform.TransformPoint(positions[i])-hub;
            coords[i]=new Vector2(coords[i].x*7.5f,p.y*.61f);
        }
        m.uv=coords;m.RecalculateTangents();
        f.sharedMesh=StoreNatural(m,"Mill finish "+f.name);
    }
    Spin(stone,hub,up,80,(2.898f,-.79f),(2.898f,.76f),(2.868f,.81f),(2.797f,.845f));
    Spin(beam,hub,up,80,(2.82f,7.68f),(2.942f,7.81f),(3.22f,7.94f),(3.29f,7.99f));
    void Trim(Material m,Vector3 anchor,Quaternion q,float x,float y,float z,float w,float h,float d){
        Add(m,MillPanel(new Vector3(w,h,d),.012f),anchor+q*new Vector3(x,y,z),q);
    }
    var entryDoor=hub+Vector3.back*2.93f;
    for(int j=-4;j<=4;j++)Trim(wood,entryDoor,up,j*.146f,1.11f,0,.142f,2.31f,.066f);
    foreach(int sign in new[]{1,-1}){
        Trim(beam,entryDoor,up,sign*.749f,1.125f,.036f,.157f,2.53f,.35f);
        Trim(copper,entryDoor,up,-.336f,1.15f+.68f*sign,-.054f,.63f,.093f,.042f);
    }
    Trim(beam,entryDoor,up,0,2.42f,.042f,1.86f,.19f,.429f);
    Trim(stone,entryDoor,up,0,.055f,-.11f,1.86f,.16f,.61f);
    Spin(copper,entryDoor+new Vector3(.472f,1.125f,-.027f),Quaternion.Euler(-90,0,0),20,(.049f,0),(.024f,.058f),(.05f,.087f),(0,.114f));
    string glassPath=NaturalDir+"Mill recessed glass.mat";
    var pane=AssetDatabase.LoadAssetAtPath<Material>(glassPath);
    if(!pane){pane=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(pane,glassPath);}
    pane.color=new Color(.089f,.163f,.191f);
    pane.SetFloat("_Smoothness",.93f);pane.SetFloat("_Metallic",.32f);
    EditorUtility.SetDirty(pane);
    foreach(float yaw in new[]{-39f,39f,95f,-95f,155f,-155f}){
        var q=Quaternion.Euler(0,yaw,0);
        var at=hub+q*Vector3.back*3.036f;
        Trim(pane,at,q,0,3.85f,0,.954f,1.384f,.038f);
        foreach(int sign in new[]{1,-1}){
            Trim(beam,at,q,sign*.54f,3.85f,.107f,.131f,1.62f,.544f);
            Trim(beam,at,q,0,3.85f+sign*.738f,.108f,1.19f,.132f,.53f);
            Trim(milk,at,q,0,3.85f+sign*.229f,-.056f,.958f,.046f,.064f);
        }
        Trim(milk,at,q,0,3.85f,-.061f,.058f,1.384f,.063f);
        Trim(stone,at,q,0,3.03f,.024f,1.42f,.134f,.671f);
    }
    Flush("mill fittings");
    var blades=new[]{Glaze("laurel",new Color(.153f,.337f,.129f),.33f),Glaze("olive",new Color(.257f,.423f,.17f),.38f),Glaze("tips",new Color(.398f,.523f,.221f),.35f)};
    Grain(blades[0],0,.36f,0);
    foreach(var mat in blades.Skip(1)){var tint=mat.color;mat.CopyPropertiesFromMaterial(blades[0]);mat.color=tint;EditorUtility.SetDirty(mat);}
    Grain(porcelain,1,.65f,0);
    var nickel=Grain(Glaze("nickel",new Color(.797f,.787f,.731f),.68f,.89f),2,.71f,.89f);
    FineLiving(Spin,Add,Flush,Ring,Tube,porcelain,clay,celadon,dark,soil,gilt,line,nickel,Glaze("smoked glass",new Color(.063f,.108f,.129f),.944f,.31f),blades,floor);
    CheckP0();
 }
}
