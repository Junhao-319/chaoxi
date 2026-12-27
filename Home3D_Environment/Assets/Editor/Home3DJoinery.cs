using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using static UnityEngine.Mathf;

public static partial class Home3DShowcaseBuilder {
    // Round only exposed joinery, never the collision proxy or the jamb opening.
    static readonly Dictionary<Vector3,Mesh> profiles=new();
    static bool Joinery(Vector3 p,Vector3 size,Material m,Quaternion q){
        if(group==null||!(group.name.StartsWith("Cottage")||group.name.StartsWith("Her home")||group.name=="Porch"))return false;
        if(m==glass||m==paint||m==tile||size.magnitude>5||Min(size.x,Min(size.y,size.z))<.035f)return false;
        if(!profiles.TryGetValue(size,out var mesh)){
            var h=size*.5f;
            float r=Min(.019f,Min(h.x,Min(h.y,h.z))*.29f);
            var v=new List<Vector3>();var n=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
            for(int axis=0;axis<3;axis++)foreach(int s in signs){
                int a=(axis+1)%3,b=(axis+2)%3;
                int start=v.Count;
                float Edge(float x,int i)=>i==0?-x:i==1?r-x:i==2?x-r:x;
                for(int j=0;j<4;j++)for(int i=0;i<4;i++){
                    Vector3 t=Vector3.zero;t[axis]=s*h[axis];t[a]=Edge(h[a],i);t[b]=Edge(h[b],j);
                    Vector3 core=t;
                    for(int l=0;l<3;l++)core[l]=Clamp(t[l],r-h[l],h[l]-r);
                    var normal=(t-core).normalized;
                    v.Add(core+r*normal);n.Add(normal);
                    uv.Add(h[a]>h[b]?new(t[a],t[b]):new(t[b],t[a]));
                    if(i*j==0)continue;
                    int k=start+4*j+i;
                    if(s>0)tri.AddRange(new[]{k-5,k-4,k,k-5,k,k-1});
                    else tri.AddRange(new[]{k-5,k,k-4,k-5,k-1,k});
                }
            }
            mesh=new Mesh();mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);mesh.RecalculateTangents();
            profiles[size]=mesh;
        }
        if(!batches.ContainsKey(m))batches[m]=new();
        batches[m].Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.TRS(p,q,Vector3.one)});
        return true;
    }
    static Material[] boards;
    static Material porcelain;
    static void RefineMaterials(){
        bronze.SetFloat("_Smoothness",.32f);
        leaf.SetFloat("_Smoothness",.19f);trim.SetFloat("_Smoothness",.31f);
        clay.SetFloat("_Smoothness",.09f);
        porcelain=Dye("Kiln glaze","EFE6D1");porcelain.SetFloat("_Smoothness",.55f);
        boards=new Material[4];
        for(int i=0;i<4;i++){
            var m=boards[i]=Dye("Heartwood"+i,new[]{"BFB8A8","C7B9A7","D4C5B5","BAAE9F"}[i],oak);
            m.mainTextureOffset=new Vector2(.29f*i,.38f*i);
            m.SetFloat("_Smoothness",.21f);
        }
    }
    static void FloorRow(int row){
        float x=-4;
        for(int j=0;x<3.999f;j++){
            float right=Min(4,x+(j==0?1.25f+.61f*(row%3):2.65f));
            if(4-right<.36f)right=4;
            var size=V(right-x-.003f,.04f,.198f);
            Joinery(V((x+right)*.5f-4,.521f,6.1f+row*.2f),size,boards[(row*3+j*7)%4],Quaternion.identity);
            x=right;
        }
    }
    static void Weave(params Material[] cloth){
        var tex=new Texture2D(256,256,TextureFormat.RGBA32,true);
        for(int y=0;y<256;y++)for(int x=0;x<256;x++){
            float a=Cos(PI*.5f*x),b=Cos(PI*.5f*y);
            float c=.93f+.04f*(a+b)+.027f*Sin(.23f*x+.61f*y);
            tex.SetPixel(x,y,new Color(c,c,c));
        }
        tex.Apply();AssetDatabase.CreateAsset(tex,MatDir+"/Linen.asset");
        foreach(var m in cloth){m.SetTexture("_BaseMap",tex);m.mainTextureScale=Vector2.one*3;m.SetFloat("_Smoothness",.085f);m.SetFloat("_BumpScale",.12f);}
    }
    static void Millwork(){
        Vector3 P(float x,float y,float z)=>V(x-4,y,z+6);
        B(P(0,2.92f,-.12f),1.68f,.14f,.34f,trim);
        B(P(0,.548f,0),1.39f,.025f,.34f,bronze);
        foreach(int s in signs){
            B(P(2.31f*s,.65f,.104f),3.22f,.22f,.084f);
            B(P(.728f*s,1.72f,.096f),.13f,2.44f,.1f,trim);
            B(P(2.89f*s,1.19f,.025f),1.62f,.085f,.47f,trim);
            foreach(int t in signs){
                B(P(2.89f*s+.7f*t,2.05f,-.05f),.086f,1.79f,.37f,trim);
                for(int i=0;i<3;i++)B(P(4*s,2,1+2*i+t*.663f),.3f,1.72f,.096f,trim);
            }
            B(P(2.89f*s,2.89f,-.05f),1.51f,.11f,.36f);
            var drain=P(4.79f*s,3.48f,6.2f);
            Rod(drain-Z*6.96f,drain+Z*.54f,.126f,bronze,true);
            var elbow=P(4.18f*s,3.12f,6.2f);
            Rod(drain,elbow,.102f,bronze,true);
            Rod(elbow,elbow-U*2.94f,.102f,bronze,true);
            Rod(elbow-U*2.94f,elbow-U*3.02f+Z*.3f,.105f,bronze,true);
            for(int i=0;i<3;i++)Rod(elbow-U*(.32f+i),elbow-U*(.37f+i),.13f,bronze,true);
        }
    }
    static void Piping(Vector3 p,Material m){
        Vector3 Edge(float a)=>p+V(.353f*Sign(Cos(a))*Pow(Abs(Cos(a)),.35f),0,.441f*Sign(Sin(a))*Pow(Abs(Sin(a)),.35f));
        for(int i=0;i<32;i++)Rod(Edge(i*PI/16),Edge((i+1)*PI/16),.011f,m);
    }
    static void Quilt(Vector3 p,Material m){
        var v=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
        for(int j=0;j<=30;j++)for(int i=0;i<=64;i++){
            float x=(i-32)/32f,z=j/30f;
            float fold=Max(0,Abs(x)-.84f)/.16f;
            v.Add(p+V(x*1.07f-Sign(x)*.115f*fold*fold,.787f-.33f*fold*fold+.017f*Cos(31*x+Sin(z*7))+.012f*Sin(x*16+z*11),z*1.69f-1.16f));
            uv.Add(new Vector2(x,z));
            int k=v.Count-1;if(i*j>0)tri.AddRange(new[]{k-66,k-1,k,k-66,k,k-65});
        }
        var mesh=new Mesh();mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);mesh.RecalculateNormals();mesh.RecalculateTangents();
        SaveMesh(mesh,m);
    }
    static void Galley(Vector3 p,int i,Material ink){
        if(i==0)return;
        B(p+V(-.402f,.47f,0),.035f,.785f,.68f,leaf);
        foreach(int s in signs)B(p+V(-.423f,.47f,.304f*s),.023f,.758f,.044f,trim);
        Rod(p+V(-.46f,.74f,-.12f),p+V(-.46f,.74f,.12f),.023f,bronze,true);
        foreach(int s in signs)Rod(p+V(-.41f,.74f,s*.11f),p+V(-.46f,.74f,s*.11f),.026f,bronze,true);
        if(i!=1)return;
        p+=U*.99f;
        B(p,.49f,.02f,.52f,ink);
        foreach(int s in signs){B(p+X*.25f*s,.04f,.052f,.59f,porcelain);B(p+Z*.276f*s,.48f,.052f,.04f,porcelain);}
        Vector3 Tap(float t)=>p+V(.187f+.14f*Cos(t),.19f+.14f*Sin(t),0);
        Rod(p+X*.327f,Tap(0),.038f,bronze,true);
        for(int j=0;j<12;j++)Rod(Tap(j*PI/12),Tap((j+1)*PI/12),.034f,bronze,true);
    }
    static void Notebook(Vector3 p,Material paper,Material ink){
        foreach(int s in signs){
            B(p+X*s*.103f,.209f,.026f,.264f,paper,-s*4);
            for(int j=0;j<7;j++)B(p+V(.1f*s,.014f,j*.026f-.086f),.14f,.002f,.003f,ink,-s*4);
        }
        Rod(p+V(.245f,-.017f,.116f),p+V(.284f,-.017f,-.09f),.014f,bronze,true);
    }
    static void Clockwork(Vector3 p,Material ink){
        for(int i=0;i<2;i++){
            var hand=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(hand.GetComponent<Collider>());
            hand.GetComponent<Renderer>().sharedMaterial=ink;
            var pivot=new GameObject(i==0?"Hour hand":"Minute hand").transform;
            pivot.SetParent(group.transform,false);pivot.localPosition=p-Z*(.061f+i*.016f);
            hand.transform.SetParent(pivot,false);
            float len=.164f+i*.082f;
            hand.transform.localPosition=U*len*.5f;hand.transform.localScale=V(.027f-i*.01f,len,.013f);
        }
    }
}
