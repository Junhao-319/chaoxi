using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;
using static UnityEngine.Mathf;
public static partial class Home3DShowcaseBuilder{
 delegate void Lathe(Material m,Vector3 p,Quaternion rot,int sides,params (float radius,float y)[] rings);
 static void FineLiving(Lathe Spin,System.Action<Material,Mesh,Vector3,Quaternion> Add,System.Action<string> Flush,
 System.Action<Material,Vector3,float,float,float> Ring,System.Action<Material,Vector3,Vector3,float> Tube,
 Material porcelain,Material clay,Material celadon,Material dark,Material soil,Material gilt,Material line,Material steel,Material glass,Material[] greens,float deck){
    var up=Quaternion.identity;var Y=Vector3.up;var X=Vector3.right;var Z=Vector3.forward;
    var filters=Object.FindObjectsByType<MeshFilter>().Where(f=>f.sharedMesh&&(f.transform.root.name.StartsWith("Cottage •")||f.transform.root.name=="Overhead fixtures"||f.transform.parent?.name=="Her home • firewood")).OrderBy(f=>f.sharedMesh.name).ToArray();
    var ball=GameObject.CreatePrimitive(PrimitiveType.Sphere);var rod=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
    var sphere=ball.GetComponent<MeshFilter>().sharedMesh;var cylinder=rod.GetComponent<MeshFilter>().sharedMesh;
    var cuts=new Dictionary<MeshFilter,HashSet<int>>();
    void Cut(MeshFilter f,int start,int length){
        if(!cuts.TryGetValue(f,out var set))cuts[f]=set=new();
        for(int i=start;i<start+length;i+=3)set.Add(i);
    }
    void Panel(Material m,Vector3 p,Vector3 size,float edge)=>Add(m,MillPanel(size,edge),p,up);
    // A surface grid with separate reverse normals for thin, folded material.
    void Sheet(Material m,int nx,int ny,System.Func<float,float,Vector3> point,bool reverse=false){
        var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();
        for(int j=0;j<=ny;j++)for(int i=0;i<=nx;i++){
            float u=(float)i/nx,w=(float)j/ny;
            v.Add(point(u,w));uv.Add(new(u,w));int a=v.Count-1,b=a-nx-1;
            if(i*j>0)t.AddRange(reverse?new[]{b-1,a,a-1,b-1,b,a}:new[]{b-1,a-1,a,b-1,a,b});
        }
        var mesh=new Mesh();mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateTangents();Add(m,mesh,Vector3.zero,up);
    }
    var rng=new System.Random(461);
    float R(float a,float b)=>Lerp(a,b,(float)rng.NextDouble());
    void Leaves(Vector3 p,float s,int count,int style){
        for(int k=0;k<count;k++){
            float a=k*2.39996f+R(-.29f,.29f),rank=(float)k/count;
            var d=X*Cos(a)+Z*Sin(a);var side=Vector3.Cross(d,Y);
            float span=R(.17f,.25f)*(1-.68f*rank),h=R(.065f,.16f)+rank*.185f,bend=R(.083f,.18f)*(1-rank);
            float width=R(.028f,.058f)*(style==1?.52f:1),twist=R(-.75f,.75f);
            var root=p+s*d*R(.014f,.067f);var start=root+s*(d*.047f+Y*(h*.38f));
            Tube(greens[0],root-Y*.015f*s,start,.0024f*s);
            Vector3 Blade(float u,float w){
                float x=u*2-1,b=width*Pow(Max(.00001f,Sin(PI*w)),style==2?.59f:.92f);
                float wave=Sin(w*31+a)*.064f*x*x;
                return start+s*(d*span*w+Y*(h*.84f*w-bend*w*w)+side*(x*b*(1+wave)+twist*w*w*.054f)+Y*b*(.35f*Abs(x)+twist*w*x+wave));
            }
            int tint=Clamp((int)(rank*2.4f+R(0,1)),0,2);
            Sheet(greens[tint],6,12,Blade);Sheet(greens[Min(2,tint+1)],6,12,Blade,true);
        }
    }
    int plants=0;
    foreach(var f in filters.Where(f=>f.name=="Sage")){
        var leaves=PrimitiveRuns(f,sphere).ToArray();
        for(int i=2;i<leaves.Length;i+=5){
            var b=leaves[i].bounds;float s=b.size.z/.091f;
            if(Abs(b.size.x/s-.086f)>.005f||i+2>=leaves.Length)continue;
            float sy=b.size.y/.31f;var p=b.center-Y*(sy*.418f);
            for(int j=i-2;j<=i+2;j++)Cut(f,leaves[j].start,leaves[j].length);
            foreach(var g in filters.Where(g=>g.transform.root==f.transform.root&&(g.name=="Duck egg"||g.name=="Ivory"))){
                bool pot=g.name=="Duck egg";
                foreach(var item in PrimitiveRuns(g,pot?sphere:cylinder))
                    if(Vector3.Distance(item.bounds.center,p+Y*sy*(pot?.13f:.255f))<.012f)Cut(g,item.start,item.length);
            }
            var ceramic=plants%3==0?celadon:plants%3==1?clay:porcelain;
            Spin(ceramic,p,up,64,(0,0),(.086f*s,0),(.09f*s,.012f*sy),(.089f*s,.022f*sy),(.112f*s,.045f*sy),(.128f*s,.093f*sy),(.134f*s,.168f*sy),(.139f*s,.228f*sy),(.147f*s,.234f*sy),(.148f*s,.256f*sy),(.143f*s,.261f*sy),(.13f*s,.261f*sy),(.126f*s,.253f*sy),(.122f*s,.205f*sy));
            Ring(ceramic,p,.138f*s,.003f*s,.216f*sy);Ring(plants%2==0?line:porcelain,p,.136f*s,.002f*s,.197f*sy);
            Spin(soil,p,up,48,(.127f*s,.236f*sy),(.089f*s,.245f*sy),(0,.25f*sy));
            Leaves(p+Y*.244f*sy,s,24,plants%3);plants++;
        }
        Flush("botany "+f.transform.root.name);
    }
    foreach(var r in GameObject.Find("Cedar cottage").GetComponentsInChildren<MeshRenderer>().Where(r=>r.name=="Terracotta"&&r.transform.parent.name.EndsWith("front garden"))){
        var p=r.bounds.center;p.y=deck+.446f;
        for(int i=0;i<9;i++){float a=i*2*PI/9;Leaves(p+.466f*(X*Cos(a)+Z*Sin(a)),R(.83f,1.31f),11,i%3);}
    }
    Flush("veranda foliage");
    Debug.Log("FINE_POTS "+plants);
    foreach(var f in filters.Where(f=>f.name=="Lamp silk")){
        var shades=PrimitiveRuns(f,cylinder).ToArray();bool pendant=f.transform.root.name=="Overhead fixtures";
        int n=pendant?10:12;
        for(int i=0;i+n<=shades.Length;i+=n){
            var first=shades[i].bounds;var last=shades[i+n-1].bounds;
            var p=first.center;p.y=Min(first.min.y,last.min.y);
            float h=Max(first.max.y,last.max.y)-p.y;
            float r0=(pendant?last:first).extents.x,r1=(pendant?first:last).extents.x;
            for(int j=i;j<i+n;j++)Cut(f,shades[j].start,shades[j].length);
            Vector3 Pleat(float u,float w){
                float a=2*PI*u;
                return p+Y*h*w+(X*Cos(a)+Z*Sin(a))*(Lerp(r0,r1,w)+.005f*Cos(a*48)-(pendant?.022f:0)*Sin(w*PI));
            }
            var silk=f.GetComponent<MeshRenderer>().sharedMaterial;
            Sheet(silk,192,10,Pleat);Sheet(silk,192,10,Pleat,true);
            Ring(gilt,p,r0,.006f,0);Ring(gilt,p,r1,.006f,h);
            for(int j=0;j<3;j++)Tube(steel,p+Y*(h-.029f),Pleat(j/3f,1),.0025f);
        }
        Flush("pleats "+f.transform.root.name);
    }
    foreach(var f in filters){
        var id=f.sharedMesh.name;
        if(id=="Garden107"||id=="Garden108"||id=="Garden112")
            foreach(var item in PrimitiveRuns(f,sphere))Cut(f,item.start,item.length);
        if(id=="Garden110")Cut(f,3024,480);
        if(id=="Garden178"||id=="Garden180"||id=="Garden190"||id=="Garden191")
            Cut(f,id=="Garden178"?324:0,f.sharedMesh.triangles.Length-(id=="Garden178"?324:0));
        if(id=="Garden189")foreach(var t in PrimitiveRuns(f,cylinder))if(t.bounds.center.y>3.54f)Cut(f,t.start,t.length);
    }
    var previous=group;group=GameObject.Find("Workshop joinery");
    Piece("vintage_electric_kettle",new Vector3(11.092f,3.495f,23.82f),.346f,64);
    group=previous;
    var v=new Vector3(-14.416f,3.4f,10.563f);
    Spin(porcelain,v,up,112,(0,0),(.14f,0),(.146f,.009f),(.148f,.018f),(.177f,.027f),(.21f,.046f),(.24f,.075f),(.26f,.115f),(.266f,.146f),(.265f,.154f),(.259f,.157f),(.253f,.154f),(.244f,.121f),(.229f,.094f),(.205f,.072f),(.168f,.054f),(.126f,.044f),(.038f,.035f),(0,.035f));
    Ring(line,v,.264f,.0019f,.137f);Ring(steel,v,.035f,.003f,.037f);
    Spin(dark,v,up,48,(.034f,.035f),(0,.036f));
    Spin(steel,v,up,48,(.028f,.036f),(.028f,.041f),(.024f,.044f),(0,.045f));
    var tap=v+X*.312f;
    Spin(steel,tap,up,48,(.043f,0),(.043f,.009f),(.032f,.016f),(.028f,.069f),(.025f,.162f),(.016f,.18f),(.016f,.248f));
    Sheet(steel,24,32,(u,w)=>{
        float a=PI*w,b=u*PI*2;return tap-X*.102f+Y*.248f+(X*Cos(a)+Y*Sin(a))*(.102f+.016f*Cos(b))+Z*.016f*Sin(b);
    });
    Spin(steel,tap-X*.204f,up,36,(.018f,.216f),(.019f,.22f),(.019f,.237f),(.016f,.248f));
    Ring(dark,tap-X*.204f,.015f,.002f,.217f);
    foreach(int sign in new[]{-1,1}){
        var a=tap+sign*.124f*Z;
        Spin(steel,a,up,40,(.034f,0),(.034f,.012f),(.019f,.017f),(.015f,.065f),(.02f,.071f),(0,.075f));
        Panel(steel,a-X*.029f+Y*.078f,new(.105f,.013f,.021f),.006f);
    }
    var wc=new Vector3(-20.579f,2.589f,7.593f);
    void Oval(Material mat,params (float r,float y)[] rings){
        for(int i=1;i<rings.Length;i++){
            var a=rings[i-1];var b=rings[i];
            Sheet(mat,72,1,(u,w)=>wc+(X*Cos(u*2*PI)+Z*1.39f*Sin(u*2*PI))*Lerp(a.r,b.r,w)+Y*Lerp(a.y,b.y,w));
        }
    }
    Oval(porcelain,(.15f,0),(.155f,.015f),(.132f,.14f),(.145f,.18f),(.195f,.232f),(.22f,.293f),(.231f,.361f),(.23f,.396f),(.222f,.407f),(0,.407f));
    Oval(dark,(.204f,.407f),(.204f,.413f));
    Oval(porcelain,(.231f,.413f),(.235f,.42f),(.235f,.438f),(.229f,.441f),(.239f,.449f),(.238f,.462f),(.22f,.47f),(0,.475f));
    Panel(porcelain,wc+new Vector3(0,.914f,-.31f),new(.574f,.023f,.244f),.011f);
    Flush("washstand");
    var drum=new Vector3(10.752f,2.957f,13.506f);var front=Quaternion.FromToRotation(Y,-X);
    Spin(steel,drum,front,100,(.271f,0),(.274f,.019f),(.271f,.045f),(.264f,.059f),(.24f,.068f),(.231f,.068f),(.221f,.059f),(.214f,.034f));
    Spin(dark,drum,front,96,(.223f,.053f),(.212f,.058f),(.196f,.05f),(.18f,.023f),(.171f,.031f),(.158f,.019f),(0,.009f));
    Spin(glass,drum,front,96,(.18f,.018f),(.169f,.026f),(.153f,.035f),(.116f,.046f),(.068f,.052f),(0,.054f));
    Panel(steel,drum+Z*.241f-X*.062f,new(.031f,.134f,.046f),.014f);
    Panel(dark,drum+Y*.349f-X*.005f,new(.012f,.125f,.707f),.005f);
    Panel(porcelain,drum+Y*.35f-X*.014f-Z*.233f,new(.021f,.112f,.221f),.007f);
    Panel(steel,drum+Y*.324f-X*.025f-Z*.235f,new(.009f,.017f,.138f),.004f);
    var dial=drum+Y*.352f-X*.011f-Z*.025f;
    Spin(steel,dial,front,56,(.045f,0),(.046f,.031f),(.043f,.037f),(0,.038f));
    Panel(line,dial+.03f*Y-.039f*X,new(.004f,.016f,.004f),.001f);
    for(int i=0;i<13;i++)Panel(porcelain,dial+.053f*(Y*Cos((i-6)*.37f)+Z*Sin((i-6)*.37f)),new(.004f,.004f,.004f),.001f);
    Panel(glass,drum+Y*.363f-X*.012f+Z*.2f,new(.008f,.07f,.234f),.003f);
    for(int i=0;i<5;i++)Panel(steel,drum+Y*.311f-X*.013f+Z*(.109f+.046f*i),new(.008f,.011f,.035f),.003f);
    Flush("laundry");
    // Use the same coordinates and rotations as the distant shells in Highland.
    Material FinishOutside(string name)=>AssetDatabase.LoadAssetAtPath<Material>(Outside+name+".mat");
    var slate=FinishOutside("Blue slate");var wall=FinishOutside("Exterior render");var oak=FinishOutside("Sawn beams");var block=FinishOutside("Split limestone");
    var shutters=FinishOutside("Bay leaf paint");
    void Dress(string id,Material mat){
        var go=GameObject.Find("Hamlet "+id);if(go&&mat)go.GetComponent<Renderer>().sharedMaterial=mat;
    }
    Dress("Buttermilk lime",wall);Dress("Roof",slate);Dress("Stone",block);Dress("Village beams",oak);Dress("Village shutters",shutters);
    for(int i=-36;i<36;i+=4){
        if(i==0||i==12||i==-20)continue;
        float x=i*3+Sin(i)*1.74f,z=99+4*Sin(i*3*.05f)+(i%8==0?7+Sin(i)*2:-8+Sin(2*i)*3);
        float r=Max(Abs(x),Abs(z));float n=PerlinNoise(15+x*.013f,7+z*.013f);
        float ground=-.3f+SmoothStep(0,1,(r-73)/21)*(3+n*12)+SmoothStep(0,1,(r-102)/70)*(7+56*PerlinNoise(42+x*.009f,z*.009f+49));
        var at=new Vector3(x,ground,z);
        float span=3.31f+.41f*Sin(i*8.3f),deep=2.88f+.407f*Cos(i*2.43f),eave=i%3==0?5.53f:3.34f+.26f*Sin(i);
        float rise=span*Tan((31+5*Cos(i*.87f))*Deg2Rad);
        var rot=Quaternion.Euler(0,12*Sin(2*i+1)+(i%3==1?90:0),0);
        void Part(Material mat,float u,float y,float depth,float a,float b,float c,float pitch=0){
            Add(mat,MillPanel(new(a,b,c),.017f),at+rot*new Vector3(u,y,depth),rot*Quaternion.Euler(pitch,0,0));
        }
        Part(oak,0,eave+rise*.35f,-deep-.04f,span*1.38f,.143f,.13f);
        for(int k=-2;k<=2;k++)Part(oak,k*.168f*span,eave+rise*.18f,-deep-.056f,.105f,.36f*rise,.087f);
        if(eave>4)Part(oak,0,2.86f,-deep-.04f,span*2,.19f,.18f);
        for(int k=0;k<2;k++)Spin(clay,at+rot*new Vector3(-1.38f,eave+rise+.909f,.58f+k*.41f),up,16,(.141f,0),(.124f,.414f),(.15f,.43f),(.15f,.49f),(.098f,.49f),(.098f,.2f));
        float porch=i%3==0?span*.93f:1.51f;
        Part(slate,0,2.578f,-deep-.887f,porch*2+.23f,.164f,1.942f,-14);
        Part(oak,0,2.258f,-deep-1.66f,porch*2,.158f,.183f);
        for(int j=-1;j<=1;j+=2){
            Part(oak,j*(porch-.167f),.951f,-deep-1.66f,.161f,2.59f,.166f);
            Part(block,j*(porch-.167f),-.39f,-deep-1.66f,.369f,1.66f,.364f);
            Part(oak,j*(span+.335f),eave-.435f,0,.195f,.153f,deep*2+.91f);
            for(int k=0;k<6;k++)Part(oak,j*(span+.155f),eave-.334f,-deep+k*deep*.4f,.565f,.198f,.161f);
        }
    }
    Flush("hamlet");
    // Two irregular billets in place of each stretched primitive. Keep the lantern.
    var logs=filters.FirstOrDefault(f=>f.sharedMesh.name=="Log stack Wood");
    var ends=filters.FirstOrDefault(f=>f.sharedMesh.name=="Log stack Ivory");
    if(logs&&ends){
        var bark=logs.GetComponent<MeshRenderer>().sharedMaterial;var cut=ends.GetComponent<MeshRenderer>().sharedMaterial;
        var stock=PrimitiveRuns(logs,cylinder).ToArray();
        var faces=PrimitiveRuns(ends,cylinder).Where(o=>o.bounds.size.y<.18f).ToArray();
        if(stock.Length==30&&faces.Length==30){
            foreach(var end in faces)Cut(ends,end.start,end.length);
            foreach(var log in stock){
                Cut(logs,log.start,log.length);
                foreach(int sign in new[]{-1,1}){
                    float len=log.bounds.size.z+R(-.09f,.105f),radius=R(.091f,.107f),phase=R(0,6);
                    var p=log.bounds.center+X*sign*.111f-Z*(len*.5f);
                    Vector3 Edge(float u){
                        float a=u*PI*2;
                        return (X*Cos(a)+Y*Sin(a)*.91f)*radius*(1+.064f*Sin(3*a+phase)+.052f*Cos(7*a+phase));
                    }
                    Sheet(bark,24,4,(u,w)=>p+Edge(u)*(1-.049f*w)+Z*w*len,true);
                    Sheet(cut,24,1,(u,w)=>p+Edge(u)*w*.91f,true);
                    Sheet(bark,24,1,(u,w)=>p+Edge(u)*(.91f+.09f*w),true);
                    Sheet(cut,24,1,(u,w)=>p+Edge(u)*w*.951f+Z*len);
                    for(int j=1;j<=5;j++){
                        float scale=.149f*j+R(-.02f,.02f);
                        Sheet(clay,24,1,(u,w)=>p+Edge(u)*(scale+.012f*w)-Z*.0008f,true);
                    }
                    Sheet(dark,2,1,(u,w)=>p+Edge(phase+u*.006f*w)*(.35f+.55f*w)-Z*.0012f,true);
                }
            }
            Flush("cordwood");
        }
    }
    foreach(var pair in cuts){
        var f=pair.Key;var src=f.sharedMesh;
        var guid=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(src));
        var indices=src.triangles.Where((t,i)=>!pair.Value.Contains(i-i%3)).ToArray();
        var mesh=Object.Instantiate(src);mesh.triangles=indices;
        f.sharedMesh=StoreNatural(mesh,"Corrected "+guid);
    }
    Object.DestroyImmediate(ball);Object.DestroyImmediate(rod);
 }
 static Material Grain(Material mat,int kind,float smooth,float metal){
    const int n=256;
    var baseTex=new Texture2D(n,n,TextureFormat.RGBA32,true);
    var relief=new Texture2D(n,n,TextureFormat.RGBA32,true,true);
    var gloss=new Texture2D(n,n,TextureFormat.RGBA32,true,true);
    float[] h=new float[n*n];
    var random=new System.Random(15+kind);
    for(int j=0;j<n;j++)for(int i=0;i<n;i++){
        float x=i/(float)n,y=j/(float)n,r=(float)random.NextDouble()-.5f;
        float grain=PerlinNoise(x*21,y*21)-.5f;
        float tone=1,height=0,shine=smooth;
        if(kind==0){
            float d=Abs(2*x-1),mid=Exp(-d*48)*(1-y);
            float veins=Pow(Max(0,Cos((y*10-d*.82f-d*d*.28f+grain*.09f)*2*PI)),9)*(1-d*.7f);
            tone=.71f+.34f*y+.46f*mid+.119f*veins+.13f*grain+.062f*r;
            height=.73f*mid+.17f*veins+.037f*r;shine+=.097f*grain-.073f*veins;
        }else if(kind==1){
            height=.057f*r+.064f*grain;tone=.94f+.058f*r+.065f*grain;shine+=.1f*grain+.078f*r;
        }else{
            float brush=PerlinNoise(x*3,y*116)-.5f;
            height=.091f*brush+.025f*r;tone=.91f+.16f*brush;shine+=.21f*brush+.09f*r;
        }
        h[j*n+i]=height;baseTex.SetPixel(i,j,new Color(tone,tone,tone,1));gloss.SetPixel(i,j,new Color(metal,0,0,shine));
    }
    for(int j=0;j<n;j++)for(int i=0;i<n;i++){
        var normal=new Vector3(h[j*n+(i+n-1)%n]-h[j*n+(i+1)%n],h[((j+n-1)%n)*n+i]-h[((j+1)%n)*n+i],1).normalized;
        relief.SetPixel(i,j,new Color(.5f+.5f*normal.x,.5f+.5f*normal.y,.5f+.5f*normal.z,1));
    }
    void Keep(string key,Texture2D tex){
        tex.Apply();tex.anisoLevel=8;
        var path=NaturalDir+"Detail "+kind+key+".asset";
        var old=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(old){EditorUtility.CopySerialized(tex,old);EditorUtility.SetDirty(old);Object.DestroyImmediate(tex);}else AssetDatabase.CreateAsset(tex,path);
        mat.SetTexture(key,old?old:tex);
    }
    Keep("_BaseMap",baseTex);Keep("_BumpMap",relief);Keep("_MetallicGlossMap",gloss);
    mat.EnableKeyword("_NORMALMAP");mat.EnableKeyword("_METALLICSPECGLOSSMAP");mat.SetFloat("_Smoothness",1);
    EditorUtility.SetDirty(mat);return mat;
 }
}
