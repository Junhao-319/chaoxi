using UnityEngine;
using System.IO;
using UnityEditor;
using System.Linq;
using System.Collections.Generic;
using static UnityEngine.Mathf;
public static partial class Home3DShowcaseBuilder{
 static void CedarRooms(Material brass,Material oak,Material linen, Material rug,Material seat, Material plaster, Material baseMat){
    var parent=new GameObject("Studio • house in use").transform;
    var objects=new List<BoxCollider>();int count=0;var used=new HashSet<string>();
    float Place(string id,float x,float z,float yaw,float width,float y=FloorLevel,bool solid=true,bool seat=false){
        if(!File.Exists(Studio+id+"/LICENSE.md"))throw new IOException("Unverified model "+id);
        var anchor=new GameObject("Collection • "+id).transform;anchor.SetParent(parent,false);
        var model=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Studio+id+"/model.fbx"),anchor);
        var pieces=model.GetComponentsInChildren<Renderer>();
        var b=pieces[0].bounds;
        foreach(var part in pieces){
            b.Encapsulate(part.bounds);
            part.gameObject.layer=13;
            part.sharedMaterials=part.sharedMaterials.Select(slot=>{
                var m=FinishPart(id,slot.name);
                if(slot.name.EndsWith("_leaves")){
                    m.SetFloat("_Cull",0);m.SetFloat("_Smoothness",.42f);EditorUtility.SetDirty(m);
                }
                return m;
            }).ToArray();
        }
        float scale=width/b.size.x;var size=b.size*scale;
        if(size.y>3.06f||size.z>2.15f)throw new IOException(id+" exceeds envelope "+size);
        model.transform.position-=new Vector3(b.center.x,b.min.y,b.center.z);
        anchor.localScale=Vector3.one*scale;
        anchor.SetPositionAndRotation(new Vector3(x,y,z),Quaternion.Euler(0,yaw,0));
        if(id=="painted_wooden_cabinet_02"||id=="wooden_display_shelves_01"){
            var areas=new Dictionary<int,float>();
            foreach(var filter in model.GetComponentsInChildren<MeshFilter>()){
                var m=filter.sharedMesh;
                if(!m)continue;
                var verts=m.vertices;var tris=m.triangles;
                for(int i=0;i<verts.Length;i++)verts[i]=filter.transform.TransformPoint(verts[i])-anchor.position;
                for(int i=0;i<tris.Length;i+=3){
                    var a=verts[tris[i]];var cross=Vector3.Cross(verts[tris[i+1]]-a,verts[tris[i+2]]-a);
                    if(cross.y<.96f*cross.magnitude||a.y<size.y*.28f||a.y>size.y-.21f)continue;
                    int key=Mathf.RoundToInt(a.y*100);
                    areas.TryGetValue(key,out var area);areas[key]=area+cross.y*.5f;
                }
            }
            float last=0;int row=0;
            foreach(var level in areas.OrderBy(t=>t.Key)){
                float up=level.Key*.01f;
                if(up-last<.24f||level.Value<width*.067f)continue;
                last=up;
                var dir=anchor.right*(row%2==0?1:-1);
                bool cubby=id=="wooden_display_shelves_01";var p=anchor.position+dir*width*(cubby?.32f:.169f);
                var alt=anchor.position-dir*width*(cubby?.32f:.228f);
                if(!cubby&&row%2==0)Place("book_encyclopedia_set_01",p.x,p.z,yaw,.514f,y+up,false);
                else Place("wicker_basket_02",p.x,p.z,yaw,.185f,y+up,false);
                Place(row%2==0?"brass_vase_03":"ceramic_vase_03",alt.x,alt.z,yaw,.070f,y+up,false);
                row++;
            }
            Debug.Log("SHELVES "+id+" rows="+row);
        }
        if(solid){
            var hit=new GameObject("Body • "+id){layer=9};
            hit.transform.SetParent(anchor,false);
            var box=hit.AddComponent<BoxCollider>();
            float eyeBase=seat?.47f:size.y*.5f;
            hit.transform.localPosition=Vector3.up*eyeBase/scale;
            box.center=Vector3.up*(size.y*.5f-eyeBase)/scale;
            box.size=Vector3.Scale(b.size,new Vector3(.92f,1,.92f));
            if(seat){var a=hit.AddComponent<Home3DInteractable>();a.action=Home3DInteractable.Kind.Chair;a.prompt="坐下休息";}
            objects.Add(box);
        }
        count++;used.Add(id);return y+size.y;
    }
    void Green(float x,float z,float width,float y=FloorLevel,bool tall=true){
        Place(tall?"potted_plant_01":"potted_plant_02",x,z,(x*71+z*37)%360,width,y,y==FloorLevel);
    }
    void Cabinet(float x,float z,float yaw,float w){
        float top=Place("painted_wooden_cabinet",x,z,yaw,w);
        var right=Quaternion.Euler(0,yaw,0)*Vector3.right*w*.27f;
        Place("antique_ceramic_vase_01",x+right.x,z+right.z,32,.194f,top,false);
        Green(x-right.x,z-right.z,.32f,top,false);
    }
    void Tea(float x,float z,float width=.83f){
        float top=Place("coffee_table_round_01",x,z,13,width);
        Place("brass_vase_03",x-.145f,z+.043f,13,.109f,top,false);
        Place("wicker_basket_02",x+.101f,z-.052f,24,.23f,top,false);
    }
    void Rocker(float x,float z,float yaw)=>Place("Rockingchair_01",x,z,yaw,.79f,FloorLevel,true,true);

    var walnut=Finish("american_walnut_veneer","Smoked joinery",new Color(.88f,.81f,.73f),.34f,.67f);
    var spruce=Finish("coated_pine_02","Spruce shutters",new Color(.25f,.53f,.55f),.26f,.62f);
    var cream=Finish("white_oak_veneer","Milk paint",new Color(1.24f,1.21f,1.09f),.28f,.47f);
    var rust=Finish("rough_linen","Madder",new Color(1.21f,.49f,.28f),.17f,.91f);
    var moss=Finish("poly_wool_herringbone","Forest tweed",new Color(.47f,.74f,.61f),.19f,.79f);
    var leather=Finish("brown_leather","Claret",new Color(1.18f,.57f,.44f),.32f,.58f);
    var stone=Finish("marble_01","Pearl counter",new Color(.87f,.82f,.71f),.53f,.36f);
    var clay=Finish("clay_plaster","Red clay",new Color(.98f,.54f,.35f),.23f,.42f);
    var ink=Finish("white_plaster_02","Fern",new Color(.13f,.36f,.159f),.29f,.43f);
    var bud=Finish("white_plaster_02","New growth",new Color(.39f,.57f,.17f),.26f,.42f);
    var pale=Finish("white_plaster_02","Dog rose",new Color(1.62f,.96f,.81f),.2f,.3f);
    plaster.color=new Color(1,.948f,.85f);plaster.SetFloat("_BumpScale",.49f);
    baseMat.SetFloat("_Smoothness",.28f);baseMat.color=new Color(2.14f,1.88f,1.54f);
    seat.color=new Color(1.02f,1.27f,1.11f);
    var oakFloor=AssetDatabase.LoadAssetAtPath<Material>(NaturalDir+"Oiled floor.mat");
    oakFloor.color=new Color(.77f,.79f,.83f);oakFloor.SetFloat("_Smoothness",.37f);
    foreach(var m in new[]{plaster,baseMat,seat,oakFloor})EditorUtility.SetDirty(m);
    var sets=new Dictionary<Material,List<CombineInstance>>();
    int section=0;
    void Add(Material m,Mesh shape,Vector3 p,Quaternion q,Vector3 scale){
        if(!sets.TryGetValue(m,out var list))sets[m]=list=new();
        list.Add(new CombineInstance{mesh=shape,transform=Matrix4x4.TRS(p,q,scale)});
    }
    void Panel(Material m,Vector3 p,Vector3 size,float yaw=0,float roll=0,float edge=.009f){
        Add(m,MillPanel(size,edge),p,Quaternion.Euler(0,yaw,roll),Vector3.one);
    }
    var sphere=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
    void Flush(string zone){
        foreach(var pair in sets){
            var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            mesh.CombineMeshes(pair.Value.ToArray());
            var obj=NaturalMesh(parent,mesh,pair.Key,"Cedar "+zone+" "+pair.Key.name);
            if(section>=3)obj.layer=0;
            foreach(var item in pair.Value)if(item.mesh!=sphere&&!AssetDatabase.Contains(item.mesh))Object.DestroyImmediate(item.mesh);
        }
        section++;sets.Clear();
    }
    void Solid(Vector3 p,Vector3 size,float yaw){
        var body=new GameObject("Cedar joinery"){layer=9};body.transform.SetParent(parent,false);
        body.transform.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));
        var box=body.AddComponent<BoxCollider>();box.size=size;objects.Add(box);
    }
    const float f=FloorLevel;
    var rng=new System.Random(817);float R()=> (float)rng.NextDouble();
    void Counter(float x,float z,float yaw,float w,float d,float h,bool high=false,bool pantry=false){
        var q=Quaternion.Euler(0,yaw,0);
        Vector3 A(float a,float b,float c)=>new Vector3(x,f+b,z)+q*new Vector3(a,0,c);
        void P(Material m,float a,float b,float c,float u,float v,float t)=>Panel(m,A(a,b,c),new Vector3(u,v,t),yaw);
        Solid(A(0,h/2,0),new Vector3(w-.035f,h,d-.025f),yaw);
        P(pantry?stone:walnut,0,h-.032f,0,w+.06f,.064f,d+.056f);
        foreach(int s in new[]{-1,1})foreach(int t in new[]{-1,1}){
            P(walnut,s*(w/2-.062f),h/2,t*(d/2-.052f),.078f,h-.07f,.075f);
            P(brass,s*(w/2-.062f),.028f,t*(d/2-.052f),.081f,.056f,.079f);
        }
        P(spruce,0,h-.189f,0,w-.07f,.25f,d-.046f);
        int n=CeilToInt(w/.65f);float step=(w-.168f)/n;
        for(int i=0;i<n;i++){
            float a=(i-(n-1)*.5f)*step;
            P(spruce,a,h-.185f,d/2,step-.013f,.215f,.035f);
            P(walnut,a,h-.18f,d/2+.024f,step-.068f,.16f,.016f);
            P(brass,a,h-.18f,d/2+.045f,.103f,.027f,.043f);
        }
        P(oak,0,.17f,0,w-.09f,.041f,d-.06f);
        if(high){
            P(spruce,0,1.84f,-d*.47f,w,2.22f,.053f);
            for(int k=0;k<5;k++){
                float b=h+.46f*k;
                P(walnut,0,b+.025f,0,w+.03f,.05f,d);
                for(int i=-1;i<=1;i++)P(spruce,i*(w/2-.028f),b+.26f,0,.055f,.43f,d);
                for(int i=-1;i<=1;i+=2){
                    float start=i*w*.25f;
                    if(k==4||((k+i+3)%4==0&&i<0)){
                        var a=A(start,b+.05f,0);Place(k==4?"potted_plant_02":"ceramic_vase_03",a.x,a.z,47,k==4?.39f:.158f,a.y,false);continue;
                    }
                    float u=start-w*.25f+.065f;
                    while(u<start+w*.24f-.14f){
                        float v=.037f+R()*.068f,t=.21f+R()*.167f;
                        P(new[]{leather,walnut,moss,rust,linen}[rng.Next(5)],u+v/2,b+.05f+t*.5f,.037f,v,t,.239f);
                        P(brass,u+v/2,b+.05f+t*.78f,.158f,v*.81f,.009f,.005f);
                        u+=v+.005f;
                    }
                }
            }
            P(cream,0,h+2.34f,0,w+.115f,.091f,d+.095f);
        }
    }
    void Books(float x,float z,float y,int n){
        for(int i=0;i<n;i++){
            float yaw=R()*25-12;
            Panel(i%2==0?leather:moss,new(x,y+.025f,z),new(.278f,.05f,.196f),yaw);
            Panel(cream,new(x,y+.025f,z+.006f),new(.273f,.038f,.193f),yaw);
            y+=.051f;
        }
    }
    void Mat(float x,float z,float w,float d, Material fabric){
        Panel(fabric,new(x,f+.013f,z),new(w,.023f,d));
        foreach(int s in new[]{-1,1})foreach(float a in new[]{.058f,.095f,.17f}){
            Panel(linen,new(x+s*(w/2-a),f+.025f,z),new(.016f,.003f,d-2*a));
            Panel(linen,new(x,f+.025f,z+s*(d/2-a)),new(w-2*a,.003f,.015f));
        }
    }
    void Basket(float x,float z,float y,float w)=>Place("wicker_basket_02",x,z,9,w,y,false);
        var carpet=Finish("rough_linen","Anatolian wool",Color.white,.15f,.92f);
    carpet.mainTexture=NaturalMap("Brick medallions",1024,(u,v)=>{
        float thread=.976f+.045f*Sin(v*1772)+.033f*Cos(u*2312);
        float wear=PerlinNoise(u*17,v*17)*.21f+.79f;
        float x=Abs(u-.5f),y=Abs(v-.5f);
        float d=Round((x+y)*65)/65f;
        d=Min(d,1-d);
        Color a=new(.255f,.309f,.262f),b=new(.74f,.411f,.247f),c=new(.86f,.738f,.55f);
        var tone=d<.06f?c:d<.102f?a:d<.19f?b:d<.207f?c:d<.264f?a:d<.29f?b:d<.367f?a:d<.391f?c:b;
        if(Abs(x-y)<.026f&&d>.239f&&d<.354f)tone=c;
        return tone*thread*wear;
    });
    carpet.mainTextureScale=Vector2.one*1.34f;EditorUtility.SetDirty(carpet);
    void Sprigs(Vector3 origin){
        for(int i=0;i<8;i++){
            float h=.221f+.33f*R(),angle=i*137.51f;
            var delta=Quaternion.Euler(0,angle,20+R()*21)*Vector3.up*h;
            var end=origin+delta;
            Add(ink,MillPanel(new(.005f,h,.005f),.002f),origin+delta*.5f,Quaternion.FromToRotation(Vector3.up,delta),Vector3.one);
            for(int j=1;j<=4;j++)Add(j%2==0?ink:bud,Leaf(),origin+delta*(j*.18f),Quaternion.Euler(-38,angle,64*(j%2==0?1:-1)),new(.041f,.118f,.043f));
            for(int j=0;j<8;j++)Add(i%3==0?rust:pale,Leaf(),end,Quaternion.Euler(20,j*45,62),new(.039f,.051f,.039f));
        }
    }
    void Journal(float x,float y,float z){
        for(int i=0;i<9;i++)Panel(walnut,new(x,y,z+i*.021f),new(.179f-R()*.057f,.001f,.0015f));
        Panel(leather,new(x-.107f,y,z+.078f),new(.002f,.001f,.209f));
    }

    // Return bookcase and sofa table, leaving the east passage open.
    Counter(2.84f,14.05f,-90,2.79f,.46f,.79f,true);
    Counter(-3.48f,11.89f,90,2.19f,.392f,.852f);
    Green(-3.48f,12.64f,.33f,f+.852f,false);
    Books(-3.45f,11.5f,f+.852f,3);
    Place("brass_candleholders",-3.48f,11.12f,16,.195f,f+.852f,false);
    Basket(-3.46f,12.14f,f+.192f,.29f);
    Mat(-1.49f,9.54f,1.26f,5.29f,carpet);
    Place("modern_arm_chair_01",.56f,12.11f,34,.847f,f,true,true);
    
    Green(2.34f,12.25f,.485f);
    Counter(-3.21f,6.72f,0,1.26f,.41f,.84f);
    Basket(-3.24f,6.71f,f+.192f,.32f);Books(-3.49f,6.74f,f+.84f,2);
    float lip=Place("antique_ceramic_vase_01",-2.87f,6.72f,3,.216f,f+.84f,false);
    Sprigs(new(-2.87f,lip-.026f,6.72f));
    lip=Place("ceramic_vase_01",-3.47f,12.04f,83,.133f,f+.852f,false);
    Sprigs(new(-3.47f,lip-.025f,12.04f));
    Flush("Library");
    // A work surface beside the window seat, and a narrow linen press in the bedroom.
    Counter(-2.48f,26.12f,180,1.71f,.739f,.774f);
    Books(-1.97f,26.12f,f+.774f,4);
    Place("vintage_oil_lamp",-3.07f,26.21f,9,.183f,f+.774f,false);
    Panel(linen,new(-2.51f,f+.777f,26.01f),new(.38f,.005f,.25f),0);Journal(-2.54f,f+.7801f,25.929f);
    Panel(walnut,new(-2.41f,f+.786f,26.05f),new(.166f,.011f,.011f),-37);
    Mat(-2.54f,25.86f,2.75f,1.94f,rug);
    Counter(-20.96f,23.57f,90,2.83f,.53f,.81f,true);
    Counter(-13.6f,22.15f,90,1.63f,.57f,.492f);
    Panel(moss,new(-13.6f,f+.56f,22.15f),new(.59f,.139f,1.72f),0,0,.061f);
    for(int k=0;k<3;k++)Panel(k==1?rust:linen,new(-13.61f,f+.68f+k*.093f,22.53f),new(.48f-k*.019f,.096f,.53f-k*.03f),k*4,0,.039f);
    Books(-13.6f,21.73f,f+.632f,2);
    Basket(-17.06f,27.44f,f,.41f);
    Green(-20.49f,25.55f,.694f);
    Flush("Workroom");
    Counter(8.782f,18.28f,0,1.65f,.59f,.912f,false,true);
    Place("brass_pot_01",8.29f,18.28f,39,.356f,f+.912f,false);
    Green(9.32f,18.23f,.352f,f+.912f,false);
    Basket(9.11f,18.3f,f+.193f,.36f);
    Panel(oak,new(8.857f,f+.93f,18.29f),new(.47f,.036f,.312f),12);
    for(int i=0;i<5;i++)Add(i%2==1?rust:clay,sphere,new(8.75f+.105f*(i%3),f+.998f,18.22f+.116f*(i/3)),Quaternion.identity,new(.103f,.097f,.101f));
    Mat(9.88f,23.4f,1.08f,4.39f,carpet);
    Counter(-19.81f,16.55f,180,1.53f,.48f,.884f);
    Green(-20.22f,16.54f,.404f,f+.884f,false);
    for(int k=0;k<4;k++)Panel(k==2?moss:linen,new(-19.51f,f+.93f+k*.082f,16.55f),new(.532f,.084f,.38f),k*2,0,.035f);
    Counter(4.85f,16.55f,180,1.35f,.534f,.85f);
    Basket(5.13f,16.53f,f+.85f,.447f);Green(4.48f,16.53f,.37f,f+.85f,false);
    Mat(8.08f,8.41f,2.35f,1.82f,carpet);
    Tea(8.06f,8.4f,.79f);Rocker(8.06f,7.18f,8);
    Flush("Pantry");
    // The recessed gable carries timberwork behind the round window.
    for(int side=-1;side<=1;side+=2){
        for(int i=0;i<25;i++){
            float a=.219f+i*.406f, top=14.34f-a*.639f;
            float bottom=7.965f;
            if(a<2.17f)bottom=10.57f+Sqrt(4.74f-a*a);
            if(top>bottom)Panel(spruce,new(-5+side*a,(top+bottom)/2,5.731f),new(.398f,top-bottom,.126f));
            if(a<2.17f){
                float low=10.57f-Sqrt(4.74f-a*a);
                Panel(spruce,new(-5+side*a,(low+7.94f)/2,5.73f),new(.397f,low-7.94f,.13f));
            }
        }
        Panel(walnut,new(-5+side*5.15f,11.19f,5.48f),new(12.38f,.28f,.31f),0,-side*32.57f);
        Panel(cream,new(-5+side*5.15f,11.035f,5.298f),new(12.27f,.065f,.1f),0,-side*32.57f);
        Panel(walnut,new(-5+side*3.61f,10.03f,5.49f),new(.24f,4.15f,.27f));
        Panel(walnut,new(-5+side*5.33f,9.32f,5.46f),new(4.28f,.199f,.21f),0,-side*39);
        Panel(cream,new(-5+side*3.62f,8.24f,5.4f),new(.52f,.31f,.34f));
        for(int i=0;i<12;i++)Panel(walnut,new(-5+side*(.41f+i*.888f),8.05f,5.41f),new(.176f,.42f,.82f));
        float x=-5+side*4.03f;
        Panel(spruce,new(x,4.16f,1.39f),new(.286f,3.11f,.316f));
        foreach(float y in new[]{2.84f,3.13f,5.15f,5.45f})Panel(cream,new(x,y,1.39f),new(.44f,.142f,.46f));
        Panel(walnut,new(x-side*.57f,5.13f,1.392f),new(1.59f,.148f,.18f),0,-side*40);
    }
    Panel(walnut,new(-5,7.965f,5.18f),new(21.19f,.223f,.49f));
    Panel(cream,new(-5,7.797f,5.144f),new(21.32f,.132f,.514f));
    Panel(spruce,new(-5,5.626f,1.417f),new(8.36f,.218f,.371f));
    Panel(cream,new(-5,5.474f,1.39f),new(8.39f,.081f,.396f));
    Flush("Gable");
    // A branched climbing rose, tapered, folded blades and drooping shoots.
    Mesh Leaf(){
        var me=new Mesh();me.vertices=new Vector3[]{new(0,0,0),new(-.44f,.405f,0),new(0,.46f,-.17f),new(.44f,.405f,0),new(0,1,.29f)};
        me.uv=new Vector2[]{new(.5f,0),new(0,.41f),new(.5f,.42f),new(1,.41f),new(.5f,1)};
        me.triangles=new[]{0,1,2,0,2,3,1,4,2,2,4,3};me.RecalculateNormals();me.RecalculateTangents();return me;
    }
    foreach(var m in new[]{ink,bud,pale}){m.SetFloat("_Cull",0);EditorUtility.SetDirty(m);}
    for(int side=-1;side<=1;side+=2){
        float x=-5+side*4.03f;
        for(int j=0;j<5;j++){
            var previous=new Vector3(x,2.64f,1.177f);
            for(int i=1;i<=34;i++){
                float a=i*.135f;
                var p=new Vector3(x+Sin(j+a*3)*.17f-side*Max(0,a-2.81f)*(1.05f+.16f*j),2.64f+Min(a,2.81f)+.089f*Sin(a*4+j)-Max(0,a-3.83f)*j*.26f,1.136f+.125f*Cos(a*4+j));
                var delta=p-previous;
                Add(walnut,MillPanel(new(.019f,delta.magnitude+.013f,.019f),.007f),(p+previous)/2,Quaternion.FromToRotation(Vector3.up,delta),Vector3.one);
                previous=p;
                for(int k=0;k<5;k++)Add(R()<.72f?ink:bud,Leaf(),p,Quaternion.Euler(R()*140-88,R()*130-65,R()*360),new(.09f+.084f*R(),.123f+.15f*R(),.142f));
                if(R()<.185f&&i>6)for(int k=0;k<9;k++)Add(pale,Leaf(),p+Vector3.back*.135f,Quaternion.Euler(-19-R()*44,0,k*137.5f),new(.068f,.086f,.09f));
            }
        }
        float center=-5+side*5.82f;
        Panel(walnut,new(center,3.212f,5.139f),new(3.93f,.3f,.486f));
        for(int k=0;k<3;k++)Panel(spruce,new(center,3.113f+k*.104f,4.88f),new(3.954f,.097f,.046f));
        for(int k=0;k<6;k++)Panel(brass,new(center-1.79f+k*.72f,3.213f,4.84f),new(.041f,.317f,.033f));
        for(int k=0;k<49;k++){
            Vector3 p=new(center-1.86f+k*.077f,3.35f,4.98f+R()*.245f);
            for(int t=0;t<9;t++)Add(R()<.35f?bud:ink,Leaf(),p,Quaternion.Euler(-R()*123,R()*120,R()*120-60),new(.11f,.183f+R()*.356f,.13f));
        }
    }
    Flush("Bower");
    Physics.SyncTransforms();
    foreach(var c in objects)foreach(var t in Physics.OverlapBox(c.bounds.center,Vector3.Scale(c.size,c.transform.lossyScale)*.472f,c.transform.rotation,1<<9,QueryTriggerInteraction.Ignore))
        if(t!=c)Debug.Log("CEDAR_OVERLAP "+c.name+" "+c.bounds.center+" with "+t.name+" "+t.bounds.center);
    Debug.Log("CEDAR_READY "+count+" "+objects.Count);
 }
}



