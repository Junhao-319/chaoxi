using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

public static partial class Home3DShowcaseBuilder
{
    static Terrain land;
    static Renderer water;
    static Material oak,rock,light,bronze,trim,paint,tile,glass,leaf,clay;
    static GameObject scan;
    static Material granite;
    static readonly Vector3 U=Vector3.up,X=Vector3.right,Z=Vector3.forward;
    static readonly int[] signs={-1,1};
    static System.Random random;
    static float R()=>(float)random.NextDouble();
    static Vector3 V(float x,float y,float z)=>new(x,y,z);
    static Vector3 Rad(float a)=>V(Cos(a),0,Sin(a));
    static Vector3 Ground(float x,float z)=>V(x,land.SampleHeight(V(x,0,z))-2,z);
    static float Pond(float x,float z)=>new Vector2((x-6)/5.28f,(z-1)/7.92f).magnitude+.044f*Sin(x*1.7f+z)+.045f*Cos(z*2-x);
    static float PathX(float z)=>-.41f+.44f*Sin(.53f*z)-3.98f*SmoothStep(0,1,(z+.35f)/4.3f);
    static bool Bare(float x,float z)=>(z<=4&&Abs(x-PathX(z))<.62f)||(Abs(z-2)<.6f&&x>-10&&x<15)||
        (Abs(x+5)<18.4f&&z>4.5f&&z<30.2f)||new Vector2(x+3,z+2).magnitude<1.13f;
    static GameObject group;
    static Dictionary<Material,List<CombineInstance>> batches=new();
    static Dictionary<PrimitiveType,Mesh> shapes=new();
    static int serial;
    static void Begin(string name){
        foreach(var pair in batches){
            Mesh mesh=new(){indexFormat=IndexFormat.UInt32};
            mesh.CombineMeshes(pair.Value.ToArray());
            SaveMesh(mesh,pair.Key);
        }
        batches.Clear();
        group=new GameObject(name);
        group.transform.position=2*U;
    }
    static void SaveMesh(Mesh mesh,Material mat){
        AssetDatabase.CreateAsset(mesh,MatDir+"/Garden"+serial+++".asset");
        var g=new GameObject(mat.name);
        g.transform.SetParent(group.transform,false);
        g.AddComponent<MeshFilter>().sharedMesh=mesh;
        g.AddComponent<MeshRenderer>().sharedMaterial=mat;
    }
    static void Shape(Vector3 p,Vector3 size,Material m,Quaternion q,PrimitiveType type=PrimitiveType.Cube){
        if(!shapes.ContainsKey(type)){
            var obj=GameObject.CreatePrimitive(type);
            shapes[type]=obj.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(obj);
        }
        if(!batches.ContainsKey(m))batches[m]=new();
        batches[m].Add(new CombineInstance{mesh=shapes[type],transform=Matrix4x4.TRS(p,q,size)});
    }
    static void B(Vector3 p,float w,float h,float d,Material m=null,float roll=0,float yaw=0,float pitch=0,bool walk=false){
        var q=Quaternion.Euler(pitch,yaw,roll);
        if(!Joinery(p,V(w,h,d),m??oak,q))Shape(p,V(w,h,d),m??oak,q);
        if(walk){
            var g=new GameObject("Walkable"){layer=8};
            g.transform.SetParent(group.transform,false);g.transform.localPosition=p;g.transform.localRotation=q;
            g.AddComponent<BoxCollider>().size=V(w,h,d);
        }
    }
    static void Ball(Vector3 p,float w,float h,float d,Material m,float roll=0)=>Shape(p,V(w,h,d),m,Quaternion.Euler(0,0,roll),PrimitiveType.Sphere);
    static void Rod(Vector3 a,Vector3 b,float w,Material m,bool round=false){
        Shape((a+b)/2,V(w,(b-a).magnitude*(round?.5f:1),w),m,Quaternion.FromToRotation(U,b-a),round?PrimitiveType.Cylinder:PrimitiveType.Cube);
    }
    static Material Dye(string name,string hex,Material basis=null,float glow=0){
        ColorUtility.TryParseHtmlString("#"+hex,out var c);
        var m=basis?new Material(basis):new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.name=name;m.color=c;
        if(glow>0){m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c.linear*glow);}
        AssetDatabase.CreateAsset(m,MatDir+"/"+name+".mat");return m;
    }
    static void Glow(Vector3 p,float power,float range){
        var l=new GameObject("Honey light").AddComponent<Light>();
        l.transform.SetParent(group.transform,false);l.transform.localPosition=p;
        l.type=LightType.Point;l.range=range;l.intensity=power;l.color=new Color(1,.56f,.22f);
    }
    static void Lamp(Vector3 p,float s=1){
        B(p+.25f*s*U,.255f*s,.38f*s,.255f*s,lens);Rod(p+U*.061f*s,p+U*.34f*s,.118f*s,trim,true);Rod(p+U*.34f*s,p+U*.394f*s,.025f*s,light,true);
        foreach(int i in signs)foreach(int j in signs)B(p+V(.14f*i,.25f,.14f*j)*s,.035f*s,.4f*s,.035f*s,bronze);
        foreach(float y in new[]{.04f,.46f})B(p+U*y*s,.37f*s,.08f*s,.37f*s);
        B(p+.54f*s*U,.31f*s,.09f*s,.31f*s,bronze);
        Ball(p+.63f*s*U,.09f*s,.11f*s,.09f*s,bronze);
        Glow(p+.32f*s*U,3.8f*s,4.9f*s);
    }
    static readonly List<Vector3> verts=new();
    static readonly List<int> tris=new();
    static readonly List<Color32> tint=new();
    static int flowers;
    static readonly Color[] petals={new(1,.94f,.81f),new(1,.81f,.5f),new(.98f,.72f,.66f),new(.78f,.71f,.92f),new(.99f,.63f,.56f),new(.98f,.78f,.74f)};
    static readonly List<Vector4> anchors=new();
    static Vector4 root;
    static void GridPoint(Vector3 p,Color c,int row,int col,int stride){
        int k=verts.Count;
        verts.Add(p);tint.Add(c);anchors.Add(root);
        if(row*col==0)return;
        tris.Add(k-stride-1);tris.Add(k-1);tris.Add(k);
        tris.Add(k);tris.Add(k-stride);tris.Add(k-stride-1);
    }
    static void LeafArc(Vector3 p,Vector3 rise,Vector3 outwards,float width,Color c){
        var side=Vector3.Cross(outwards,U).normalized*width;
        for(int i=0;i<=7;i++){
            float t=i/7f;
            var mid=p+rise*t*(1.52f-.66f*t)+outwards*t*t;
            for(int j=-1;j<=1;j++)
                GridPoint(mid+(side*j+U*(1-j*j)*width*.26f)*(.13f+.9f*Sin(.4f+2.72f*t)),c*(.63f+.48f*t),i,j+1,3);
        }
    }
    static void Stem(Vector3 p,Vector3 h,Vector3 bend,float width,Color c){
        for(int i=0;i<=5;i++){
            float t=i*.2f;
            for(int j=0;j<=4;j++)GridPoint(p+h*t+bend*t*t+Rad(j*PI/2)*width,c*(.73f+.3f*t),i,j,5);
        }
    }
    static void Bud(Vector3 p,Vector3 n,float r,float height,Color c){
        var q=Quaternion.FromToRotation(U,n);
        for(int i=0;i<=4;i++){
            float t=i*PI/4;
            for(int j=0;j<=8;j++)GridPoint(p+n*Cos(t)*height+q*Rad(j*PI/4)*Sin(t)*r,c*(1.06f-i*.087f),i,j,9);
        }
    }
    static void Bloom(Vector3 p,Vector3 n,float r,Color c,bool bell,int count){
        var q=Quaternion.FromToRotation(U,n);
        Bud(p-n*r*.09f,n,.32f*r,.19f*r,new(.45f,.57f,.21f));
        for(int i=0;i<count;i++){
            var d=q*Rad(i*2*PI/count);
            var side=Vector3.Cross(d,n);
            float len=r*(.89f+.11f*Sin(i*14));
            for(int a=0;a<=5;a++){
                float t=a*.2f;
                float width=.49f*Sqrt(Max(.001f,1-Pow((t-.56f)/.445f,2)));
                for(int j=-2;j<=2;j++){
                    float u=j*.5f;
                    float lift=bell?1.17f*t:.1f+(i%2)*.14f*t+.24f*t*t-.12f*Sin(PI*t);
                    var offset=d*((bell?.54f:1)*t+.09f)+side*(u*width)+n*(lift+.1f*u*u+.038f*Sin(i+u*4)*t);
                    GridPoint(p+offset*len,c*(.75f+.29f*t+.035f*Cos(u*6)),a,j+2,5);
                }
            }
        }
        var core=p+n*r*(bell?1.1f:.145f);
        Bud(core,n,r*.255f,r*.176f,new(1,.68f,.23f));
        if(r>.075f)for(int j=0;j<3;j++)Bud(core+(q*Rad(j*1.257f)*.16f+n*.14f)*r,n,r*.047f,r*.064f,new(1,.88f,.49f));
    }
    static void Bed(Vector3 center,int count,float radius,float scale=1,bool planted=true){
        if(planted&&(Abs(center.x)>15||center.z< -10||center.z>15))count=(count+2)/3;
        int variety=(int)(R()*6);
        for(int j=0;j<count;j+=planted?5:3){
            var p=center+Rad(R()*6.28f)*Sqrt(R())*radius;
            if(planted){
                if((p.x> -2.3f&&p.x<13&&Abs(p.z-2)<2.18f)||Trail(p.x,p.z)<1||Bare(p.x,p.z)||Pond(p.x,p.z)<.99f)continue;
                p=Ground(p.x,p.z);
            }
            if(verts.Count>180000)FinishBeds();
            int v=R()<.76f?variety:(int)(R()*6);
            var c=petals[v]*(.89f+R()*.14f);
            var green=new Color(.32f,.51f,.19f)*(.78f+R()*.32f);
            float h=(.19f+R()*.29f)*scale;
            root=new(p.x,p.y,p.z,h);
            var bend=Rad(j)*.138f*scale;
            Stem(p,U*h,bend,.006f*scale,green);
            for(int i=0;i<5;i++){
                float t=.08f+i*.135f;
                LeafArc(p+U*h*t+bend*t*t,U*.124f*scale,Rad(i*2.4f+j)*.148f*scale,.028f*scale,green);
            }
            float r=(.055f+R()*.047f)*scale;
            var top=p+U*h+bend;
            var n=(U+Rad(j)*R()*1.5f).normalized;
            if(v==3){
                for(int k=0;k<4;k++){
                    var d=k==0?U:Rad(k*2.094f)+U*.38f;
                    Bloom(top+d*r*.59f,d.normalized,r*.54f,c,false,6);
                }
            }else if(v==5){
                var axis=(Rad(j)-U*.68f).normalized;
                Bloom(top,axis,r,c,true,6);
            }else {
                Bloom(top,n,r,c,false,7+v%2);
                if(!planted&&r>.073f)Bloom(top+n*r*.16f,n,r*.63f,Color.Lerp(c,Color.white,.18f),false,5);
            }
            flowers++;
        }
    }
    static Material floral;
    static void FinishBeds(){
        if(verts.Count==0)return;
        var mesh=new Mesh{indexFormat=IndexFormat.UInt32};
        mesh.SetVertices(verts);mesh.SetTriangles(tris,0);mesh.SetColors(tint);mesh.SetUVs(1,anchors);
        mesh.RecalculateNormals();
        var bounds=mesh.bounds;bounds.Expand(2);mesh.bounds=bounds;
        if(!floral){
            floral=new Material(Shader.Find("Home/FoliageSway"));
            AssetDatabase.CreateAsset(floral,MatDir+"/Flowers.mat");
        }
        SaveMesh(mesh,floral);
        Debug.Log($"Blossoms {flowers}");
        verts.Clear();tris.Clear();tint.Clear();anchors.Clear();
    }
    static void Vine(Vector3 a,Vector3 b){
        var last=a;
        for(int i=1;i<=16;i++){
            var p=Vector3.Lerp(a,b,i/16f)+Rad(i)*.036f;
            Rod(last,p,.025f,leaf);last=p;
            root=new(p.x,p.y,p.z,.19f);for(int j=0;j<3;j++)LeafArc(p,U*(.115f-.042f*j),Rad(i*2.4f+j*2.1f)*.128f,.042f,new(.23f,.47f,.18f));
            if(i%3==0)Bed(p,5,.12f,.65f,false);
        }
    }
    static Material Landscape(int id){
        var tex=new Texture2D(256,352,TextureFormat.RGBA32,true);
        var sky=new Color[]{new(.55f,.69f,.76f),new(.88f,.61f,.53f),new(.5f,.53f,.69f),new(.64f,.74f,.66f)};
        var landColor=new Color[]{new(.22f,.39f,.37f),new(.58f,.36f,.28f),new(.26f,.29f,.43f),new(.37f,.46f,.28f)};
        var paper=new Color(1,.89f,.74f);
        for(int y=0;y<352;y++)for(int x=0;x<256;x++){
            float u=x/256f,v=y/352f;
            float grain=PerlinNoise(x*.36f,y*.75f)-.5f;
            float brush=PerlinNoise(x*.053f,y*.28f)-.5f;
            float h=v+.017f*brush+.009f*grain;
            Color color=Color.Lerp(paper,sky[id],SmoothStep(0,1,(h-.39f)*1.7f));
            if(new Vector2(u-.22f-.18f*id,(h-.72f+.055f*Sin(id*4))*1.375f).magnitude<.104f)color=paper;
            for(int k=0;k<5;k++){
                float ridge=.49f-k*.102f+.24f*PerlinNoise(u*(2+id)+k,id*7+k+.3f);
                if(k==3&&id%2==0){
                    if(h<.32f)color=Color.Lerp(sky[id],paper,.28f+.36f*brush);
                }else if(h<ridge)color=Color.Lerp(paper,landColor[id],.32f+.157f*k);
            }
            tex.SetPixel(x,351-y,color*(1+.086f*grain+.074f*brush));
        }
        tex.Apply();
        AssetDatabase.CreateAsset(tex,MatDir+"/Landscape"+id+".asset");
        var m=Dye("Gouache"+id,"FFFFFF");
        m.SetTexture("_BaseMap",tex);m.SetFloat("_Smoothness",.04f);
        return m;
    }
    static void House(){
        Begin("Her home • cedar and ivory");
        var o=V(-4,0,6);
        Vector3 P(float x,float y,float z)=>o+V(x,y,z);
        PlanShell();
        Begin("Her home • porch deck");
        B(P(0,.2f,-1),4.55f,.44f,2,rock);
        for(int j=0;j<12;j++)B(P(0,.47f,-.09f-j*.18f),4.65f,.11f,.176f,oak);
        Block(P(0,.47f,-1.06f),V(4.65f,.11f,2.19f),"Porch floor").gameObject.layer=8;
        for(int j=0;j<2;j++)B(P(0,.09f+j*.085f,-2.7f+j*.36f),2.1f,.18f+j*.17f,.4f,rock,walk:true);
        Begin("Lift roof");
        for(int j=0;j<28;j++){
            float w=8-.28f*j;
            B(P(0,3.91f+j*.1f,4.2f),w,.105f,8.4f,paint);
        }
        B(P(0,6.84f,4.2f),.29f,.25f,9.95f);
        foreach(int s in signs){
            Begin("Lift roof");
            foreach(int t in signs)B(P(s*4,2.15f,4.2f+t*4.2f),.23f,3.62f,.23f);
            B(P(s*2.33f,5.13f,4.2f),5.76f,.21f,9.85f,tile,-s*35);
            for(int i=0;i<16;i++){
                float course=.18f+i*.29f;
                B(P(s*course,6.9f-course*.7f,4.2f),.413f,.088f,9.9f,tile,-s*31);
            }
            for(int i=0;i<20;i++)B(P(s*4.28f,3.57f,-.48f+i*.5f),1.12f,.17f,.15f,oak,-s*35);
            B(P(s*4.68f,3.52f,4.2f),.16f,.29f,10.02f);
            foreach(float z in new[]{-.79f,9.19f}){
                B(P(s*2.35f,5.15f,z),5.86f,.33f,.2f,oak,-s*35);
                B(P(s*2.35f,5.21f,z-.11f),5.86f,.084f,.06f,trim,-s*35);
            }
            B(P(s*2,3.84f,-.12f),4,.2f,.2f);
            Rod(P(s*3.3f,3.88f,-.14f),P(s*.9f,5.68f,-.14f),.14f,oak);
            Begin("Her home • front garden");
            float x=s*2.155f;
            Vine(P(x-.8f,3.22f,-.34f),P(x+.8f,3.16f,-.34f));
            B(P(x,2.05f,-.19f),1.4f,1.69f,.07f,glass);
            for(int i=-2;i<=2;i++){
                B(P(x+i*.343f,2.05f,-.25f),i%2==0?.066f:.036f,1.73f,.09f,oak);
                B(P(x,2.05f+i*.42f,-.26f),1.43f,.047f,.09f,oak);
            }
            foreach(int t in signs){
                B(P(x+t*.93f,2.05f,-.12f),.34f,1.84f,.12f,leaf);
                for(int i=0;i<13;i++)B(P(x+t*.93f,1.26f+i*.13f,-.2f),.31f,.084f,.081f,leaf,pitch:22);
            }
            B(P(x,1.14f,-.28f),1.83f,.116f,.58f,trim);
            B(P(x,1.28f,-.46f),1.64f,.26f,.34f);
            B(P(x,1.4f,-.46f),1.73f,.065f,.4f,bronze);
            for(int i=-3;i<=3;i++)Bed(P(x+i*.22f,1.37f,-.5f),14,.145f,.77f,false);
            Glow(P(x,1.9f,-.66f),1.5f,3);
            B(P(s*.74f,1.72f,-.15f),.16f,2.5f,.26f,trim);
            float u=s*1.89f;
            B(P(u,1.84f,-1.99f),.19f,2.76f,.19f);
            B(P(u,.75f,-1.99f),.33f,.53f,.33f,trim);
            Rod(P(u,2.44f,-1.99f),P(u-s*.69f,3.06f,-1.99f),.135f,oak);
            for(int i=0;i<11;i++){
                B(P(u,1,-1.9f+i*.17f),.055f,.91f,.055f,trim);
                if(i<6)B(P(s*(1+i*.16f),1,-2),.062f,.91f,.062f,trim);
            }
            Block(P(u,1.13f,-1),V(.14f,1.38f,2));Block(P(s*1.45f,1.13f,-2),V(1,1.38f,.15f));
            B(P(u,1.46f,-1),.14f,.12f,2);
            B(P(s*1.45f,1.46f,-2),1,.12f,.14f);
            B(P(s,1,-2),.125f,1,.125f);
            Rod(P(s*1.31f,.51f,-1.42f),P(s*1.31f,.98f,-1.42f),.5f,clay,true);
            Bed(P(s*1.31f,.96f,-1.42f),56,.29f,1,false);
            Vine(P(3.59f*s,0,-.39f),P(3.59f*s,3.92f,-.39f));
            Vine(P(3.59f*s,3.78f,-.39f),P(2*s,3.4f,-.3f));
            for(int i=0;i<6;i++)Bed(P(s*(2.38f+i*.47f),0,-1.1f),47,.77f);
        }
        Begin("Lift roof");
        Rod(P(0,4.96f,-.04f),P(0,4.96f,-.23f),1.64f,light,true);
        Rod(P(0,4.96f,-.24f),P(0,4.96f,-.27f),1.37f,glass,true);
        var rose=P(0,4.96f,-.31f);
        foreach(float r in new[]{.225f,.66f,.729f}){
            Vector3 Ring(float t)=>rose+V(r*Cos(t),r*Sin(t),0);
            for(int i=0;i<48;i++)Rod(Ring(i*PI/24),Ring((i+1)*PI/24),r>.7f?.064f:.034f,r>.7f?oak:bronze,true);
        }
        for(int i=0;i<8;i++){
            var d=V(Cos(i*PI/4),Sin(i*PI/4),0);
            Rod(rose+d*.22f,rose+d*.71f,.036f,oak,true);
            Ball(rose+d*.226f,.056f,.056f,.06f,bronze);
        }
        Ball(rose,.095f,.095f,.059f,light);
        B(P(0,3.4f,-1.16f),4.76f,.17f,2.6f,tile,pitch:-14);
        B(P(0,3.06f,-2.42f),4.8f,.21f,.18f);
        for(int i=-5;i<=5;i++)B(P(i*.43f,3.31f,-1.25f),.093f,.12f,2.56f,oak,pitch:-14);
        Door();
        B(P(0,2.98f,-.24f),1.7f,.17f,.23f,trim);
        B(P(-1.16f,2.02f,-.16f),.61f,.29f,.12f);
        var text=new GameObject("Address").AddComponent<TextMesh>();
        text.transform.SetParent(group.transform,false);text.transform.localPosition=P(-1.16f,2.02f,-.24f);
        text.text="N°  07";text.anchor=TextAnchor.MiddleCenter;text.fontSize=72;text.characterSize=.023f;
        B(P(-1.24f,1.52f,-.34f),.54f,.41f,.37f);
        B(P(-1.24f,1.76f,-.34f),.63f,.1f,.45f,tile,pitch:-13);
        B(P(-1.24f,1.57f,-.54f),.39f,.043f,.04f,bronze);
        for(int i=0;i<4;i++)B(P(1.33f,.6f+i*.115f,-.56f),.75f,.102f,.56f);
        Rod(P(0,2.81f,-1.62f),P(0,3.33f,-1.62f),.035f,bronze);
        Lamp(P(0,2.28f,-1.62f));
        Glow(P(0,2.38f,-2.56f),2.4f,4);
        Begin("Lift roof");
        for(int i=0;i<14;i++)B(P(2.83f,4.2f+i*.23f,2.18f),.91f,.222f,1,rock);
        B(P(2.83f,7.41f,2.18f),1.15f,.24f,1.18f,rock);
        Mist(P(2.83f,7.55f,2.18f),false);
        Begin("Her home • firewood");
        for(int j=0;j<5;j++)for(int i=0;i<8-j;i++){
            var p=P(-5.19f+i*.175f+j*.087f,.12f+.157f*j,-1.01f);
            Rod(p,p+Z*(.73f+R()*.23f),.17f,oak,true);
            Rod(p,p-.018f*Z,.135f,trim,true);
        }
        Lamp(P(-5.58f,.06f,-1.27f),1.3f);
    }
    static void Mist(Vector3 p,bool bugs,bool haze=false){
        var g=new GameObject(haze?"Ground mist":bugs?"Fireflies"+serial:"Chimney");
        g.transform.SetParent(group.transform,false);g.transform.localPosition=p;
        g.transform.localRotation=Quaternion.Euler(-90,0,0);
        var ps=g.AddComponent<ParticleSystem>();ps.Stop();
        var main=ps.main;main.startSpeed=haze?.045f:bugs?.09f:.74f;main.startSize=haze?3.7f:bugs?.034f:1.42f;main.startLifetime=4;
        var shape=ps.shape;shape.radius=haze?13:bugs?11:.21f;shape.angle=12;
        var noise=ps.noise;noise.enabled=true;noise.strength=.32f;
        var em=ps.emission;em.rateOverTime=bugs?8:7;
        var m=new Material(Shader.Find("Home/Flame"));
        m.SetColor("_Tint",haze?new Color(.81f,.59f,.56f,.032f):bugs?new Color(11,6,.43f,1):new Color(.93f,.88f,.79f,.046f));
        AssetDatabase.CreateAsset(m,MatDir+"/"+g.name+".mat");
        g.GetComponent<ParticleSystemRenderer>().sharedMaterial=m;
        ps.Simulate(4);ps.Pause();if(bugs)ps.Clear();
    }
    static void Stone(Vector3 p,float w,float h,float d,float angle){
        var g=Object.Instantiate(scan,group.transform);
        SetAllMats(g,granite);
        var r=g.GetComponentInChildren<Renderer>();
        var size=r.bounds.size;
        var pivot=new GameObject("Beach stone").transform;
        pivot.SetParent(group.transform,false);pivot.localPosition=p;
        g.transform.position+=pivot.position-r.bounds.center;
        g.transform.SetParent(pivot,true);
        pivot.localScale=V(w/size.x,h/size.y,d/size.z);
        pivot.localRotation=Quaternion.Euler(0,angle,0);
    }
    static void Lake(){
        Begin("Water garden");
        var plane=GameObject.CreatePrimitive(PrimitiveType.Plane);
        Object.DestroyImmediate(plane.GetComponent<Collider>());
        plane.transform.position=V(6,1.83f,1);plane.transform.localScale=V(1.32f,1,1.9f);
        water=plane.GetComponent<Renderer>();
        var m=new Material(Shader.Find("Home/Pond"));
        AssetDatabase.CreateAsset(m,MatDir+"/Pond.mat");water.sharedMaterial=m;
        var koiMat=new Material(Shader.Find("Home/Koi"));
        AssetDatabase.CreateAsset(koiMat,MatDir+"/Koi.mat");
        Vector2[] shoal={new(4.25f,-2.7f),new(6.66f,-3.56f),new(5.47f,-2.08f),new(7.29f,-1.65f),
            new(7.95f,-2.87f),new(5.08f,-3.94f),new(6.16f,-.61f),new(4,5),new(5,4),new(7,5),new(6,6),new(8,4.4f)};
        for(int i=0;i<shoal.Length;i++){
            var fish=new GameObject("Koi "+i);
            fish.transform.SetParent(group.transform,false);
            fish.transform.localPosition=V(shoal[i].x,-.34f-i%3*.046f,shoal[i].y);
            fish.transform.localRotation=Quaternion.Euler(0,52+i*127,0);
            fish.transform.localScale=Vector3.one*(.86f+.081f*(i%4));
            var mesh=Home3DKoiFish.Sculpt(i);
            AssetDatabase.CreateAsset(mesh,MatDir+"/Koi"+i+".asset");
            fish.AddComponent<MeshFilter>().sharedMesh=mesh;
            fish.AddComponent<MeshRenderer>().sharedMaterial=koiMat;
            fish.AddComponent<Home3DKoiFish>().index=i;
        }
        for(int i=0;i<349;i++){
            float a=i*2.4f,r=.86f+.26f*R(),x=6+5.28f*r*Cos(a),z=1+7.92f*r*Sin(a);
            if(Abs(z-2)<1.65f||z>5.31f&&x<12.62f)continue;
            var p=Ground(x,z);
            float w=i%5==0?.94f+R():.09f+R()*.36f;
            Stone(p,w,w*.77f,w*.87f,i*53);
            if(i%4==0 && (z>-3 || x<5 || x>8))for(int j=0;j<13;j++){
                var b=p+Rad(j)*R()*.27f;
                float h=.52f+R()*.75f;
                root=new(b.x,b.y,b.z,h);
                LeafArc(b,U*h,Rad(j)*(.25f+.34f*R()),.026f,new(.48f,.59f,.24f));
                if(j%5==0){
                    var bend=Rad(j)*.19f;
                    Stem(b,U*h,bend,.009f,leaf.color);
                    Bud(b+U*h+bend,(U*h+2*bend).normalized,.024f,.114f,new(.56f,.36f,.21f));
                }
            }
            if(i%3==0)Bed(p,23,.64f);
        }
        for(int i=0;i<92;i++){
            var p=V(6,-.154f,1)+V(3.6f*Cos(i*.56f),0,5.22f*Sin(i*.56f))+Rad(i*12)*R()*.69f;
            if(p.z>5.5f&&p.x<7||Abs(p.z-2)<1 || (p.z<0 && Abs(p.x-6)<2.9f))continue;
            Ball(p,.31f,.026f,.27f,leaf);
            if(i%4==0){root=new(p.x,p.y,p.z,.17f);Bloom(p+U*.033f,U,.12f,petals[0],false,8);}
        }
        Vector3 Deck(float t)=>V(12*t,.15f+.89f*Sin(PI*t),2);
        foreach(float t in new[]{0f,1f}){
            var landing=Deck(t);
            float ground=Ground(landing.x,landing.z).y;
            if(Pond(landing.x,landing.z)<1 || ground>landing.y || ground<landing.y-.36f)throw new System.Exception("Bridge landing outside support range");
            B(landing-U*.21f,.59f,.31f,1.96f,rock);
            Debug.Log($"HOME_BRIDGE_OK x={landing.x} bank={ground} deck={landing.y}");
        }
        for(int i=0;i<40;i++){
            var a=Deck(i/40f);var b=Deck((i+1)/40f);
            B((a+b)/2,(b-a).magnitude-.009f,.146f,1.87f,oak,Atan2(b.y-a.y,.3f)*Rad2Deg,walk:true);
            foreach(int s in signs){
                if(i>=14&&i<26)continue;var edge=Z*.86f*s;Block((a+b)/2+edge+U*.64f,V(.31f,1.4f,.1f));
                Rod(a+edge-U*.18f,b+edge-U*.18f,.23f,oak);
                foreach(float y in new[]{.47f,.93f})Rod(a+edge+U*y,b+edge+U*y,y>.5f?.115f:.058f,oak);
                if(i%2==0)Rod(a+edge,a+edge+U*.92f,.065f,oak);
            }
        }
        for(int i=0;i<=10;i++)foreach(int s in signs){
            if(i>=4&&i<=6)continue;var p=Deck(i*.1f)+Z*.86f*s;
            Rod(p-U*(i%2==0?2.6f:.25f),p+U*1.05f,.16f,oak);
            B(p+U*1.07f,.23f,.08f,.23f,bronze);
            if(i%3==1 && s<0)Glow(p+U*.58f-Z*.38f,.83f,2.1f);
            if((i==0||i==10)&&s<0)Lamp(p+U*1.11f,1.25f);
        }
        for(int i=0;i<21;i++)B(V(11.55f,.14f,-4.06f+i*.22f),1.83f,.17f,.21f,oak,walk:true);
        foreach(float x in new[]{10.81f,12.3f})for(int i=0;i<4;i++)Rod(V(x,-1,-3.95f+i*1.43f),V(x,.41f,-3.95f+i*1.43f),.18f,oak,true);
    }
    static void Bench(Vector3 p,float angle,bool back){
        var q=Quaternion.Euler(0,angle,0);
        for(int i=-1;i<=1;i++)B(p+q*V(0,.47f,i*.19f),2.16f,.105f,.18f,oak,0,angle);
        foreach(int s in signs){
            B(p+q*V(s*.82f,.23f,0),.2f,.48f,.53f,oak,0,angle);
            if(back)B(p+q*V(s*.83f,.71f,.29f),.111f,.93f,.12f,oak,0,angle,-10);
        }
        if(back)for(int i=0;i<2;i++)B(p+q*V(0,.83f+i*.21f,.36f),2.15f,.175f,.09f,oak,0,angle,-10);
    }
    static void Rest(){
        Begin("Tea and embers");
        foreach(int s in signs){
            var p=s<0?V(-4.84f,.03f,-1.64f):V(-2.96f,.03f,-.3f);
            Bench(p,s<0?-69:8,true);Lamp(p+(s<0?V(-.34f,0,-1.26f):V(1.32f,0,-.16f)),.83f);
            Bed(p+(s<0?-X:Z)*.6f,68,1);
            Block(V(-10,.59f,s*.95f),V(2.23f,1.29f,.61f));Bench(V(-10,.03f,s*.95f),0,false);
            foreach(int j in signs)B(V(-10+s*.89f,.42f,j*.34f),.13f,.84f,.13f);
            B(V(-10+s*1.54f,1.41f,1.31f),.16f,2.86f,.16f);
            Vine(V(-10+s*1.54f,0,1.18f),V(-10+s*1.54f,2.93f,1.18f));
            Rod(V(-10+s*.62f,.9f,0),V(-10+s*.62f,1.05f,0),.18f,trim,true);
            Ball(V(-10+s*.73f,1,0),.094f,.085f,.05f,trim);
        }
        for(int i=-2;i<=2;i++)B(V(-10,.84f,i*.21f),2.56f,.116f,.2f);
        B(V(-10,2.85f,1.31f),3.73f,.14f,.23f);
        Vine(V(-11.6f,2.8f,1.16f),V(-8.3f,2.8f,1.16f));
        Block(V(-10,.66f,0),V(2.57f,1.42f,1.02f));var tea=V(-10,1.08f,0);
        Ball(tea,.4f,.35f,.4f,trim);Ball(tea+.18f*U,.29f,.077f,.29f,trim);Ball(tea+.24f*U,.07f,.07f,.07f,bronze);
        Rod(tea,tea+V(.36f,.16f,0),.093f,trim,true);
        for(int i=0;i<10;i++)Rod(tea+V(-.19f+.14f*Cos(i*.63f),.13f*Sin(i*.63f),0),tea+V(-.19f+.14f*Cos((i+1)*.63f),.13f*Sin((i+1)*.63f),0),.035f,trim,true);
        Lamp(tea+V(.95f,-.18f,.21f),.78f);
        var cat=V(-10.69f,.53f,3.39f);
        Rod(cat-U*.56f,cat,.96f,rock,true);
        Begin("Garden cat");
        group.transform.position+=cat;
        Kitten(Vector3.zero);
        Begin("Cat border");
        for(int i=0;i<26;i++)Stone(cat-U*.29f+Rad(i*.242f)*1.21f,.35f,.31f,.34f,i*23);
        Bed(cat,184,1.17f);
    }
    static void StringLights(Vector3 a,Vector3 b){
        int n=CeilToInt((a-b).magnitude/.49f);
        var last=a;
        for(int i=1;i<=n;i++){
            float t=(float)i/n;
            var p=Vector3.Lerp(a,b,t)-U*3.2f*t*(1-t);
            Rod(last,p,.018f,bronze);last=p;
            Rod(p,p-.11f*U,.037f,bronze);
            Ball(p-.155f*U,.125f,.152f,.125f,lens);Ball(p-.155f*U,.067f,.104f,.067f,light);
            if(i%6==3)Glow(p-.24f*U,1.24f,3.2f);
        }
    }
    static void Garden(Terrain terrain,Material wood,Material stone,Material plaster,Material roof,Material panes,GameObject boulder,Material mat){
        floral=null;random=new(17);serial=flowers=0;land=terrain;scan=boulder;granite=mat;
        oak=wood;oak.color=new(.77f,.76f,.69f);rock=stone;paint=plaster;tile=roof;glass=panes;
        paint.color=new(1,.97f,.87f);tile.color=new(.44f,.43f,.47f);
        glass.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;glass.EnableKeyword("_EMISSION");glass.SetColor("_EmissionColor",new Color(3.6f,1.24f,.24f));
        glass.shader=Shader.Find("Home/Hearth");
        glass.SetFloat("_Pane",1);glass.SetFloat("_Write",0);
        glass.SetColor("_Glow",new Color(3.6f,1.05f,.17f));
        light=Dye("Honey","FFBC68");
        light.shader=glass.shader;
        light.SetColor("_Glow",new Color(10,2.73f,.23f));
        EditorUtility.SetDirty(light);EditorUtility.SetDirty(glass);
        bronze=Dye("Brass","A96529");bronze.SetFloat("_Metallic",.66f);
        trim=Dye("Ivory","FFEAC4");leaf=Dye("Sage","487857");clay=Dye("Terracotta","BF5833");
        lens=new Material(glass);lens.SetColor("_Glow",new Color(.23f,.18f,.13f));lens.renderQueue=3010;
        AssetDatabase.CreateAsset(lens,MatDir+"/Lens.mat");
        var existing=new HashSet<GameObject>(UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects());
        furnishing=false;RefineMaterials();House();FinishBeds();Begin("Courtyard");
        var home=new GameObject("Cedar cottage").transform;
        home.position=V(-4,2,6);
        foreach(var obj in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            if(obj!=group&&obj!=home.gameObject&&!existing.Contains(obj))obj.transform.SetParent(home,true);
        home.localScale=V(2.7f,1.08f,2.7f);home.position-=X;
        LiftRidge(home);
        furnishing=true;Interior();FinishBeds();Begin("Kitchen garden");furnishing=false;
        Lake();Rest();Begin("Paddock");
        for(int i=0;i<48;i++){
            float z=-29.2f+i*.65f,x=PathX(z);
            Stone(Ground(x,z),1.32f,.18f,.86f,R()*36-18+i*180);
            foreach(int s in signs)Bed(Ground(x+s*1.1f,z),19,.58f);
        }
        for(int i=0;i<37;i++){
            float x=-10+i*.68f,z=2+.26f*Sin(x);
            if(x>0&&x<12||Abs(x-PathX(z))<.74f)continue;
            Stone(Ground(x,z),.87f,.16f,1.21f,R()*24+i*180);
            Bed(Ground(x,z+1),22,.52f);
        }
        foreach(int s in signs){
            void Fence(Vector3 a,Vector3 b){
                a=Ground(a.x,a.z);b=Ground(b.x,b.z);Block((a+b)/2+U*.72f,V(Abs(b.x-a.x)+.16f,1.7f,Abs(b.z-a.z)+.16f));
                B(a+U*.56f,.39f,1.36f,.39f,rock);
                B(a+U*1.23f,.47f,.13f,.47f,trim);
                Lamp(a+U*1.29f,.66f);
                Vine(a+X*.21f,a+X*.21f+U*1.23f);
                for(int j=1;j<10;j++){
                    var p=Vector3.Lerp(a,b,j*.1f);
                    float h=1+.12f*Cos(j*.628f);
                    Rod(p+U*.18f,p+U*h,.088f,trim);
                    Ball(p+U*h,.12f,.145f,.12f,trim);
                }
                foreach(float y in new[]{.43f,.94f})Rod(a+U*y,b+U*y,.123f,oak);
                Bed(a,26,1.1f);
            }
            for(int i=-25;i<25;i++)if(s>0?(i<4||i>5):(i>0||i< -1))Fence(V(2*i,0,s*46),V(2*i+2,0,s*46));
            for(int i=-23;i<23;i++)if(i<0||i>1)Fence(V(50*s,0,2*i),V(50*s,0,2*i+2));
            var post=Ground(s*1.85f,-46);
            B(post+U*1.43f,.26f,3,.27f);
            Vine(post,post+U*2.85f);
        }
        Vector3 Arch(float t)=>V(1.85f*Cos(t),3.05f+Sin(t),-46);
        for(int i=0;i<16;i++){
            var a=Arch(i*PI/16);var b=Arch((i+1)*PI/16);
            Rod(a,b,.24f,oak);Bed(a,13,.21f,.77f,false);
        }
        var path=V(.84f,3.77f,-.76f);var far=V(12.61f,4,3.21f);var fire=V(-8.64f,3.77f,-1.87f);
        foreach(var p in new[]{path,far,fire}){Rod(V(p.x,0,p.z),p,.13f,oak);Block(p-U*2,V(.15f,4,.15f));}
        StringLights(V(-1.6f,3.34f,2.42f),path);var bend=V(2.35f,4,-5.98f);var end=V(12,4,-5.98f);foreach(var p in new[]{bend,end}){Rod(p-U*4.6f,p,.115f,oak);Block(p-U*2,V(.13f,4.2f,.13f));}StringLights(path,bend);StringLights(bend,end);StringLights(end,far);
        StringLights(V(-8.4f,3.34f,2.42f),fire);StringLights(fire,V(-11.5f,2.92f,1.3f));
        Mist(V(0,.46f,1),true);
        Mist(V(2,.19f,4),false,true);
        foreach(int s in signs){
            var near=V(s*3.1f,3.33f,-13);
            var farPost=V(s*4.25f,3.33f,-8.25f);
            foreach(var post in new[]{near,farPost}){
                Block(post-U*1.9f,V(.14f,3.8f,.14f));Rod(post-U*3.42f,post,.115f,oak);
                Lamp(post,.84f);
                Vine(post-U*3.33f,post-U*.74f);
                Bed(post-U*3.33f,115,1.03f);
            }
            StringLights(near,farPost);
            StringLights(farPost,s<0?fire:path);
            StringLights(near,V(s*1.85f,3.04f,-46));
        }
        for(int i=0;i<70;i++){
            float x=R()*24-12,z=-4-R()*5;
            if(Abs(x)<3 || Pond(x,z)<1.12f)continue;
            Bed(Ground(x,z),12,.6f,.65f);
        }
        Details();Extras();Meadow();Nursery();Begin("Wildflowers");
    }
}
