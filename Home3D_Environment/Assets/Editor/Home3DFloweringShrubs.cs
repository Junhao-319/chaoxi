using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using static UnityEngine.Mathf;
public static partial class Home3DShowcaseBuilder {
 // Curved leaves and corollas. UV.x identifies the blade, corolla or woody stem.
 static Mesh NurseryPlant(int cultivar,bool near){
    bool rose=cultivar>=3;
    var rng=new System.Random(481+cultivar);
    float Next()=>(float)rng.NextDouble();
    var p=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();
    var c=new List<Color32>();var roots=new List<Vector4>();
    var pink=new[]{new Color(.491f,.645f,.999f),new Color(.994f,.593f,.677f),new Color(.963f,.933f,.707f),new Color(.94f,.492f,.417f),new Color(.98f,.772f,.635f)};
    var hue=pink[cultivar];
    Vector4 anchor=Vector4.zero;
    void Pt(Vector3 v,Color col,float u,float y){
        p.Add(v);c.Add(col);roots.Add(anchor);uv.Add(new Vector2(u,y));
    }
    void Bridge(int n){
        int a=p.Count-1;t.Add(a-n-1);t.Add(a-1);t.Add(a);t.Add(a-n-1);t.Add(a);t.Add(a-n);
    }
    void Twig(Vector3 a,Vector3 b,float thick){
        var dir=(b-a).normalized;var v=Vector3.Cross(dir,Vector3.forward).normalized;
        var w=Vector3.Cross(v,dir);
        int m=near?5:3;
        for(int h=0;h<=1;h++)for(int i=0;i<=m;i++){
            float theta=i*6.283185f/m;
            Pt((h==0?a:b)+(Cos(theta)*v+Sin(theta)*w)*thick*(1-.2f*h),thick<.003f?new Color(.983f,.812f,.417f):new Color(.327f,.385f,.157f),thick<.003f?3:4,0);
            if(h*i!=0)Bridge(m+1);
        }
    }
    void Leaf(Vector3 a,Vector3 d,float len,float roll,float seed){
        var axis=Vector3.Cross(d,U).normalized;float lift=.13f+.27f*Sin(seed);
        var baseColor=Color.Lerp(new Color(.156f,.303f,.196f),new Color(.432f,.558f,.275f),.28f+.23f*Sin(seed)+.3f*a.y);
        int n=near?18:4;
        for(int i=0;i<=n;i++){
            float f=i/(float)n;
            float width=Pow(Max(.0001f,Sin(PI*f)),.79f)*(.35f-.11f*f)*(near&&i%2==0?.867f:1);
            float arch=.136f*Sin(f*PI)+f*lift-.14f*f*f;
            for(int j=-1;j<=1;j++){
                float dx=width*j;
                Vector3 blade=d*f+axis*dx+U*(arch+dx*roll+.24f*Abs(dx)+.029f*Sin(14*f+seed)*j);
                Pt(a+blade*len,baseColor*(.64f+.36f*f+.052f*j),j*.5f+.5f,f);
                if(i>0&&j>-1)Bridge(3);
            }
        }
    }
    void Petal(Vector3 a,Vector3 axis,Vector3 d,float len,float width,float rise,float curl,Color color,int rows,int cols){
        Vector3 cross=Vector3.Cross(axis,d);
        for(int i=0;i<=rows;i++){
            float f=i/(float)rows;
            float wid=width*(.061f+Pow(Max(.0001f,Sin(f*2.4f)),.69f));
            for(int j=0;j<=cols;j++){
                float u=2f*j/cols-1;
                float radial=f*len*(1-.22f*u*u*f);
                float y=rise*f+curl*f*f+wid*(.19f*u*u-.09f*u+.067f*Sin(9*u+len*38)*f);
                Pt(a+d*radial+cross*(wid*u)+axis*y,color*(.7f+.31f*f+.047f*u),2+j/(float)cols,f);
                if(i*j>0)Bridge(cols+1);
            }
        }
    }
    void Bloom(Vector3 top,Vector3 axis,float radius,int head,float age,Color color){
        var right=Vector3.Cross(axis,Z).normalized;var front=Vector3.Cross(axis,right);
        Vector3 D(float a)=>Cos(a)*right+Sin(a)*front;
        if(rose){
            int n=near?30:11;
            for(int i=0;i<n;i++){
                float f=(i+.5f)/n,ang=2.39996f*i+head;
                var dir=D(ang);
                float opening=(.14f+.86f*f)*age;
                var dye=Color.Lerp(color*new Color(.83f,.48f,.405f),color,Sqrt(f));
                Petal(top+dir*radius*.19f*opening,axis,dir,radius*opening,radius*(.19f+.467f*f)*(.43f+.57f*age),radius*(1.15f+.41f*f),-radius*(.36f+1.24f*f*age),dye,near?6:3,near?6:2);
            }
            return;
        }
        int florets=near?62:23;
        for(int k=0;k<florets;k++){
            float y=1-1.29f*(k+.5f)/florets;
            var radial=D(k*2.39996f+head);
            var face=axis*y+radial*Sqrt(1-y*y);
            var s=Vector3.Cross(face,axis).normalized;var w=Vector3.Cross(face,s);
            float jitter=Sin(82.64f*k+head*5.33f);var at=top+(face-axis*y*.241f)*radius*(.854f+.092f*jitter+.089f*Cos(k*2.41f+head));
            float length=radius*(near?.237f:.385f)*(.994f+.205f*Sin(k*33+head));
            Color shade=Color.Lerp(color,new Color(.966f,.98f,.762f),.17f+.148f*Sin(k*4.74f))*(.93f+.083f*y+.061f*jitter);
            for(int j=0;j<4;j++){
                float ang=k*1.115f+j*1.5708f;
                var dir=s*Cos(ang)+w*Sin(ang);
                Petal(at,face,dir,length,length*.626f,length*(.51f+.28f*jitter),-length*.36f,shade,near?3:1,near?4:2);
            }
            if(near)Twig(at,at+face*length*.32f,.0029f);
        }
    }
    int branches=rose?11:7;
    for(int j=0;j<branches;j++){
        float ang=j*2.39996f+Next();
        var outDir=Rad(ang);
        float spread=Sqrt(j/(float)branches);
        float h=(rose?1.36f:.889f)-spread*(rose?.46f:.301f)+Next()*.195f;
        var top=U*h+outDir*spread*(rose?.506f:.544f);
        var foot=outDir*(.063f+.07f*Next())-U*.047f;
        var elbow=Vector3.Lerp(foot,top,.52f)+outDir*.071f;
        anchor=new Vector4(foot.x,0,foot.z,h);
        Twig(foot,elbow,.012f);Twig(elbow,top,.0067f);
        for(int k=0;k<10;k++){
            float u=.087f+.082f*k;
            var a=u<.52f?Vector3.Lerp(foot,elbow,u/.52f):Vector3.Lerp(elbow,top,(u-.52f)/.48f);
            var d=Rad(ang+2.39996f*k);
            float size=(rose?.157f:.254f)*(.811f+Next()*.38f);
            Leaf(a,d,size,Sin(ang+3*k)*.56f,k*3.14f+j*1.16f);
            if(k%2==0)Leaf(a,-d,size*.91f,-.23f,k+.44f);
        }
        float age=j%5==3?.278f:j%3==2?.65f:1;
        float radius=rose?.085f:.177f;
        Bloom(top,(U+outDir*(rose?1.19f:.633f)).normalized,radius*(.477f+.55f*age),j,age,Color.Lerp(hue,Color.white,.297f*Next()));
    }
    var m=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
    m.SetVertices(p);m.SetUVs(0,uv);m.SetUVs(1,roots);m.SetColors(c);m.SetTriangles(t,0);m.RecalculateNormals();
    var b=m.bounds;b.Expand(.46f);m.bounds=b;return m;
 }
 static void GardenBorders(Transform parent){
    var terrain=Terrain.activeTerrain;
    var m=AssetDatabase.LoadAssetAtPath<Material>(NaturalDir+"Botanical.mat");
    if(!m){
        m=new Material(Shader.Find("Home/FoliageSway")){enableInstancing=true};
        AssetDatabase.CreateAsset(m,NaturalDir+"Botanical.mat");
    }
    m.SetFloat("_Fern",-1);EditorUtility.SetDirty(m);
    var bark=AssetDatabase.LoadAssetAtPath<Material>(MatDir+"/IslandTreeBark.mat");
    var split=Finish("red_oak_veneer","Cut timber",new Color(.93f,.746f,.53f),.184f,.68f);
    foreach(var f in GameObject.Find("Cedar cottage").GetComponentsInChildren<MeshFilter>()){
        if(!f.transform.parent.name.EndsWith("firewood")||f.name!="Wood"&&f.name!="Ivory")continue;
        var copy=Object.Instantiate(f.sharedMesh);var vs=copy.vertices;var ns=copy.normals;var uvs=new Vector2[vs.Length];
        for(int i=0;i<vs.Length;i++){
            Vector3 v=f.transform.TransformPoint(vs[i]),n=f.transform.TransformDirection(ns[i]);
            uvs[i]=Abs(n.y)>.65f?new Vector2(v.z,v.x):Abs(n.x)>.65f?new Vector2(v.z,v.y):new Vector2(v.x,v.y);
        }
        copy.uv=uvs;copy.RecalculateTangents();
        f.sharedMesh=StoreNatural(copy,"Log stack "+f.name);
        f.GetComponent<MeshRenderer>().sharedMaterial=f.name=="Ivory"?split:bark;
    }
    var hi=new Mesh[5];var lo=new Mesh[5];
    for(int i=0;i<5;i++){
        hi[i]=StoreNatural(NurseryPlant(i,true),"Flowering shrub "+i);
        lo[i]=StoreNatural(NurseryPlant(i,false),"Flowering shrub far "+i);
    }
    var rng=new System.Random(97177);int shrubs=0;
    float Next()=>(float)rng.NextDouble();
    Vector3 At(float x,float z)=>new Vector3(x,terrain.SampleHeight(new Vector3(x,0,z))+terrain.transform.position.y,z);
    void Plant(float x,float z,int type,float size){
        var a=At(x,z);
        if(Pond(x,z)<1.084f||Trail(x,z)<1.63f||z<4&&Abs(x-PathX(z))<1.42f||Abs(z-2)<1.33f||z>-.12f&&z<6&&x> -11.7f&&x<1.9f)return;
        var g=new GameObject("Flower border "+shrubs){layer=12};
        g.transform.SetParent(parent,false);
        g.transform.SetPositionAndRotation(a,Quaternion.Euler(0,Next()*360,0));
        g.transform.localScale=new Vector3(.91f+Next()*.22f,.92f+.167f*Next(),.96f+Next()*.085f)*size;
        Renderer Level(Mesh mesh,bool shadow){
            var v=new GameObject(mesh.name){layer=12};
            v.transform.SetParent(g.transform,false);
            v.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=v.AddComponent<MeshRenderer>();r.sharedMaterial=m;
            if(!shadow)r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return r;
        }
        var group=g.AddComponent<LODGroup>();
        group.SetLODs(new[]{new LOD(.146f,new[]{Level(hi[type],true)}),new LOD(.019f,new[]{Level(lo[type],false)})});group.RecalculateBounds();
        shrubs++;
    }
    void Drift(float x,float z,int n,int variety,float size,float angle){
        var axis=Rad(angle);
        for(int i=0;i<n;i++){
            var a=new Vector3(x,0,z)+axis*((i-(n-1)*.5f)*1.047f*size)+Rad(Next()*6.28f)*.214f;
            Plant(a.x,a.z,i==n-1&&n>2?2:variety,size*(.84f+Next()*.27f));
        }
    }
    Drift(-7.68f,-2.622f,4,1,.968f,.05f);
    Drift(-10.57f,-2.527f,2,3,1.035f,-.32f);
    Drift(-2.02f,-2.686f,3,2,.83f,-.14f);
    Drift(-13.64f,4.556f,3,4,1.16f,0);
    Drift(-21.685f,4.639f,2,0,.77f,0);
    Drift(-23.34f,10.2f,6,0,.957f,1.57f);
    Drift(-23.29f,19.78f,4,3,1.12f,1.565f);
    Drift(-16.1f,30.21f,6,1,.891f,.04f);
    Drift(-5.81f,30.12f,5,0,.887f,0);
    Drift(3.56f,30.21f,4,4,.83f,.22f);
    Drift(13.35f,22.66f,5,2,.864f,1.58f);
    Drift(13.416f,11.21f,4,1,.811f,1.44f);
    Drift(-3.2f,-6.624f,4,0,.89f,1.047f);
    Drift(1.765f,-10.47f,4,4,.756f,1.39f);
    Drift(-2.978f,-16.36f,5,1,.856f,1.817f);
    Drift(2.053f,-20.3f,4,2,.838f,1.611f);
    Drift(-2.447f,-25.42f,3,3,.891f,1.78f);
    Drift(5.45f,-8.92f,4,0,.92f,.22f);
    Drift(11.844f,-4.16f,4,2,.832f,1.93f);
    for(int i=-3;i<=3;i++){
        if(i!=1)Drift(i*6.162f-6,-44.95f,4,3+(i&1),1.095f,.04f);
        if(i!=0)Drift(-48.64f,i*7.12f+6,5,i%2==0?0:4,1.12f,1.585f);
    }
    // Weathered espalier supports are separate from the canopy and never sway.
    var oak=Finish("coated_pine_02","Garden ash",new Color(.895f,.825f,.682f),.215f,.78f);
    void Lattice(float x,float z,int serial){
        var pos=At(x,z);var parts=new List<CombineInstance>();
        void Bar(Vector3 a,Vector3 b,float width,float depth){
            var vec=b-a;
            parts.Add(new CombineInstance{mesh=MillPanel(new Vector3(width,vec.magnitude,depth),.003f),
              transform=Matrix4x4.TRS((a+b)*.5f,Quaternion.FromToRotation(U,vec),Vector3.one)});
        }
        for(int j=-1;j<=1;j++)Bar(X*1.22f*j-U*.124f,X*1.22f*j+U*1.97f,.071f,.087f);
        for(int j=0;j<6;j++){
            float y=.345f+j*.293f;
            Bar(new Vector3(-1.292f,y,-.053f),new Vector3(1.292f,y,-.053f),.035f,.029f);
        }
        for(int i=0;i<8;i++){
            float px=-1.06f+i*.302f;
            Bar(new Vector3(px,.345f,-.076f),new Vector3(px,1.844f,-.076f),.025f,.02f);
        }
        var panel=new Mesh();panel.CombineMeshes(parts.ToArray());
        foreach(var part in parts)Object.DestroyImmediate(part.mesh);
        var o=NaturalMesh(parent,panel,oak,"Climber support "+serial);o.transform.position=pos;o.layer=12;
        var hit=new GameObject("Espalier back"){layer=9};hit.transform.SetParent(o.transform,false);
        var box=hit.AddComponent<BoxCollider>();box.center=U*.922f;box.size=new Vector3(2.54f,1.94f,.14f);
    }
    Lattice(-13.63f,5.12f,0);Lattice(3.61f,30.85f,1);
    Debug.Log("BORDER shrubs="+shrubs+" high="+hi[0].vertexCount+" low="+lo[0].vertexCount);
 }
}


