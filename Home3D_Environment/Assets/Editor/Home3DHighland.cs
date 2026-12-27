using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using System.Collections.Generic;
using System.Linq;
using static UnityEngine.Mathf;
public static partial class Home3DShowcaseBuilder {
 static Mesh BladeStand(bool tall){
    var v=new List<Vector3>();var tex=new List<Vector2>();var root=new List<Vector4>();var col=new List<Color32>();var tris=new List<int>();
    var rng=new System.Random(tall?7231:9182);
    float Rnd()=>(float)rng.NextDouble();
    for(int j=0;j<(tall?23:27);j++){
        var d=Rad(6.283f*Rnd());var side=Vector3.Cross(d,U);
        var at=Rad(6.283f*Rnd())*(Sqrt(Rnd())*(tall?.156f:.207f))-U*.012f;
        float height=tall?.165f+Rnd()*.24f:.054f+.103f*Rnd();
        float width=(tall?.006f:.00485f)*(.63f+.63f*Rnd());
        float lean=height*(.21f+.73f*Rnd());float roll=Rnd()*.99f-.45f;
        var tint=Color.Lerp(new Color(.231f,.392f,.162f),new Color(.564f,.658f,.318f),Rnd());
        if(tall&&j%6==0)tint=new Color(.763f,.713f,.426f);
        int steps=tall?6:3;
        for(int i=0;i<=steps;i++){
            float u=i/(float)steps;
            var center=at+U*height*(1.34f*u-.41f*u*u)+d*(lean*u*u)+side*(roll*.27f*u*height);
            var w=(side*Cos(u*roll)+d*Sin(u*roll))*width*(1.05f-u*u);
            for(int k=0;k<2;k++){
                v.Add(center+(k*2-1)*w);tex.Add(new Vector2(k,u));col.Add(tint*(.491f+.64f*Pow(u,.78f)));
                root.Add(new Vector4(at.x,at.y,at.z,height));
            }
            int a=v.Count-2;
            if(i>0)tris.AddRange(new[]{a-2,a,a-1,a-1,a,a+1});
        }
    }
    var mesh=new Mesh();mesh.SetVertices(v);mesh.SetUVs(0,tex);mesh.SetUVs(1,root);mesh.SetColors(col);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();
    var bounds=mesh.bounds;bounds.Expand(.218f);mesh.bounds=bounds;return mesh;
 }
 static void Sward(){
    var terrain=Terrain.activeTerrain;var td=terrain.terrainData;
    var sections=new List<DetailPrototype>();
    for(int i=0;i<2;i++){
        bool high=i==1;string label=high?"Bent fescue":"Meadow rye";
        var g=new GameObject(label);
        g.AddComponent<MeshFilter>().sharedMesh=StoreNatural(BladeStand(high),label);
        string path=NaturalDir+label+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find("Home/FoliageSway"));AssetDatabase.CreateAsset(m,path);}
        m.enableInstancing=true;m.SetFloat("_Fern",high?-.45f:-.25f);EditorUtility.SetDirty(m);
        g.AddComponent<MeshRenderer>().sharedMaterial=m;
        var prefab=PrefabUtility.SaveAsPrefabAsset(g,NaturalDir+label+".prefab");Object.DestroyImmediate(g);
        sections.Add(new DetailPrototype{prototype=prefab,usePrototypeMesh=true,useInstancing=true,renderMode=DetailRenderMode.VertexLit,minWidth=.76f,maxWidth=1.27f,minHeight=high?.7f:.68f,maxHeight=high?1.32f:1.11f});
    }
    int n=td.detailResolution;
    var shortGrass=new int[n,n];var tallGrass=new int[n,n];var rand=new System.Random(6776);
    int lawn=0,wild=0;
    for(int j=0;j<n;j++)for(int i=0;i<n;i++){
        float x=terrain.transform.position.x+td.size.x*(i+.5f)/n;
        float z=terrain.transform.position.z+td.size.z*(j+.5f)/n;
        float path=Trail(x,z);float shore=Pond(x,z);
        if(path<1.02f||Bare(x,z)||shore<1.008f||z> -1.96f&&z<6&&x> -11.3f&&x<1.29f)continue;
        float r=Sqrt(x*x+z*z),patch=PerlinNoise(38+x*.84f,47+z*.84f);
        float lane=z<4?Abs(x-PathX(z)):99;
        float border=Min(lane,path);
        float amount=Lerp(1,.29f,InverseLerp(19,48,r))*(.77f+.39f*patch);
        if(rand.NextDouble()<amount){shortGrass[j,i]=1;lawn++;}
        bool margin=shore<1.19f||border>1.23f&&border<1.74f||Abs(x)>18||z>30||z< -23;
        if(margin&&patch>.46f&&rand.NextDouble()<(shore<1.19f?.31f:.175f)){tallGrass[j,i]=1;wild++;}
    }
    td.detailPrototypes=sections.ToArray();td.SetDetailLayer(0,0,0,shortGrass);td.SetDetailLayer(0,0,1,tallGrass);
    EditorUtility.SetDirty(td);terrain.Flush();
    Debug.Log("SWARD lawn="+lawn+" verge="+wild);
 }
 static void Highland(Transform parent){
    var terrain=Terrain.activeTerrain;
    Sward();
    var rng=new System.Random(528941);
    float Rnd()=>(float)rng.NextDouble();
    Material Landscape(string key,float kind){
        string f=NaturalDir+key+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(f);
        if(!mat){mat=new Material(Shader.Find("Home/Highland"));AssetDatabase.CreateAsset(mat,f);}
        mat.SetFloat("_Kind",kind);EditorUtility.SetDirty(mat);return mat;
    }
    var field=Landscape("Folded fields",0);var canopy=Landscape("Deciduous stands",1);
    var ridge=Landscape("Slate horizons",2);
    foreach(var r in Object.FindObjectsByType<MeshRenderer>()){
        if(!r.transform.parent)continue;
        string owner=r.transform.parent.name;
        if(owner.StartsWith("Valley ")||owner=="Orchard lane"){
            if(r.name=="Spruce")r.enabled=false;
            if(r.name=="Pasture"||r.name=="Heather ridge")r.sharedMaterial=field;
        }
    }
    var verts=new List<Vector3>();var cols=new List<Color32>();var ix=new List<int>();
    void Batch(string key,Material mat){
        if(verts.Count==0)return;
        var mesh=new Mesh{indexFormat=IndexFormat.UInt32};mesh.SetVertices(verts);mesh.SetColors(cols);mesh.SetTriangles(ix,0);mesh.RecalculateNormals();
        var g=NaturalMesh(parent,mesh,mat,key);g.layer=0;g.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
        verts.Clear();cols.Clear();ix.Clear();
    }
    void Add(Vector3 a,Color col){verts.Add(a);cols.Add(col);}
    void Join(int stride){
        int k=verts.Count-1;ix.AddRange(new[]{k-stride-1,k-1,k,k-stride-1,k,k-stride});
    }
    float GroundY(float x,float z){
        float r=Max(Abs(x),Abs(z));if(r<79)return terrain.SampleHeight(new Vector3(x,0,z))+terrain.transform.position.y;
        float n=PerlinNoise(15+x*.013f,7+z*.013f);
        return -.2f+SmoothStep(0,1,(r-73)/21)*(3+n*12)+SmoothStep(0,1,(r-102)/70)*(7+56*PerlinNoise(42+x*.009f,z*.009f+49));
    }
    // Preserve existing branches, but give each scanned leaf spray a curved spine.
    var source=AssetDatabase.LoadAssetAtPath<Mesh>(MatDir+"/Leaf sprays.asset");
    if(source){
        var positions=source.vertices;var normals=source.normals;var st=source.uv;
        var points=new List<Vector3>();var normal=new List<Vector3>();var tex=new List<Vector2>();var tri=new List<int>();
        for(int k=0;k+3<positions.Length;k+=4){
            var a=positions[k];var b=positions[k+1];var d=positions[k+2];var e=positions[k+3];
            var axis=Vector3.Cross(b-a,d-a).normalized;float bow=(b-a).magnitude*(.1f+.087f*Sin(k*1.67f));
            for(int j=0;j<=2;j++)for(int i=0;i<=2;i++){
                float x=i*.5f,y=j*.5f;
                var v=Vector3.Lerp(Vector3.Lerp(a,b,x),Vector3.Lerp(d,e,x),y);
                var bend=axis*bow*(Sin(x*PI)*(.65f+.35f*y)+.44f*Sin(y*PI));
                points.Add(v+bend);normal.Add((normals[k]+axis*(.44f-.82f*x)).normalized);
                tex.Add(new Vector2(Lerp(st[k].x,st[k+1].x,x),Lerp(st[k].y,st[k+2].y,y)));
                int t=points.Count-1;if(i*j>0)tri.AddRange(new[]{t-4,t-3,t,t-4,t,t-1});
            }
        }
        var mesh=new Mesh();mesh.SetVertices(points);mesh.SetNormals(normal);mesh.SetUVs(0,tex);mesh.SetTriangles(tri,0);
        var saved=StoreNatural(mesh,"Bowed leaf sprays");
        int close=0;
        foreach(var f in Object.FindObjectsByType<MeshFilter>()){
            if(f.name!="Crown"||!f.sharedMesh)continue;
            var center=f.GetComponent<Renderer>().bounds.center;
            if(Abs(center.x)>35||Abs(center.z)>38)continue;
            f.sharedMesh=saved;close++;
        }
        Debug.Log("BOWED canopies="+close);
    }
    const int res=1024;
    var shadow=new byte[res*res];
    void Shade(Vector3 at,float radius,float power){
        var x=(at.x+224)*(res/448f);var z=(at.z+224)*(res/448f);
        float r=radius*res/448;
        for(int j=Max(0,(int)(z-r));j<Min(res,CeilToInt(z+r));j++)
        for(int i=Max(0,(int)(x-r));i<Min(res,CeilToInt(x+r));i++){
            float t=Clamp01(1-((i-x)*(i-x)+(j-z)*(j-z))/(r*r));
            int k=i+j*res;shadow[k]=(byte)Max(shadow[k],power*t*t*255);
        }
    }
    var leaves=AssetDatabase.LoadAssetAtPath<Material>(MatDir+"/IslandTreeLeaves.mat");
    canopy.SetTexture("_Spray",leaves.GetTexture("_BaseMap"));EditorUtility.SetDirty(canopy);
    var fronds=Landscape("Woodland fringes",4);
    fronds.SetTexture("_Spray",leaves.GetTexture("_BaseMap"));EditorUtility.SetDirty(fronds);
    var tips=new List<Vector3>();var sprayNormals=new List<Vector3>();var stips=new List<Vector2>();var shades=new List<Color32>();var indices=new List<int>();
    var spraySeed=new System.Random(8339);
    void Fringe(Vector3 center,float width,float h,Color tone){
        int n=center.sqrMagnitude<13000?26:12;
        for(int i=0;i<n;i++){
            float theta=2.39996f*i+center.y*3;
            float up=.05f+1.03f*(float)spraySeed.NextDouble();
            var d=Rad(theta);
            var pos=center+d*width*(.812f-.392f*up)+U*(h*(up-.356f));
            var lateral=Vector3.Cross(d,U)*width*(.288f+.19f*(float)spraySeed.NextDouble());
            var axis=U*h*.291f+d*width*.182f;
            int k=tips.Count;
            for(int j=0;j<=2;j++)for(int side=-1;side<=1;side+=2){
                tips.Add(pos+lateral*side+axis*(j-1)+d*(j==1?.166f*width:0));
                sprayNormals.Add((d+U*up+side*lateral.normalized*.25f).normalized);
                stips.Add(new Vector2(side>0?.568f:.004f,j*.495f));
                shades.Add(tone*(.53f+.36f*up+.054f*j));
            }
            for(int j=k;j<k+4;j+=2)indices.AddRange(new[]{j,j+1,j+2,j+1,j+3,j+2});
        }
    }
    void CrownBatch(string id){
        if(tips.Count==0)return;
        var mesh=new Mesh{indexFormat=IndexFormat.UInt32};
        mesh.SetVertices(tips);mesh.SetNormals(sprayNormals);mesh.SetUVs(0,stips);mesh.SetColors(shades);mesh.SetTriangles(indices,0);
        var go=NaturalMesh(parent,mesh,fronds,id);go.layer=0;go.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
        tips.Clear();sprayNormals.Clear();stips.Clear();shades.Clear();indices.Clear();
    }

    int trees=0;
    void Wood(Vector3 at,float height){
        float width=height*(.25f+Rnd()*.172f);
        var tint=Color.Lerp(new Color(.066f,.137f,.064f),new Color(.186f,.277f,.129f),Rnd());
        float a0=Rnd()*6.28f;
        Shade(at,1.72f*width,.946f);
        void Puff(Vector3 center,float w,float h,Color dye,int count){
            float phase=Rnd()*6.283f;
            for(int j=0;j<=4;j++)for(int i=0;i<=count;i++){
                float theta=phase+6.283185f*i/count;
                float r=j==0||j==4?.023f:(j==2?1:.884f)*(.956f+.17f*Sin(3*theta+j)+.113f*Cos(5*theta-2*j));
                float y=(j-2)*.5f+(j==0||j==4?0:.094f*Cos(4*theta+phase));
                Add(center+U*(h*y)+Rad(theta)*(w*r),dye*(.5f+.19f*j+.08f*Sin(4*theta)));
                if(i*j>0)Join(count+1);
            }
        }
        var trunk=at+U*(height*.269f);
        Puff(trunk,.029f*height,.409f*height,new Color(.087f,.064f,.039f),4);
        var mid=at+U*height*.633f;
        Puff(mid,width*.719f,height*.279f,tint,8);
        int lobes=at.sqrMagnitude<16500?6:3;
        for(int j=0;j<lobes;j++){
            var pos=mid+Rad(a0+j*2.4f)*width*.539f+U*height*(Rnd()*.353f-.154f);
            Puff(pos,width*(.394f+.181f*Rnd()),height*(.176f+Rnd()*.106f),tint*(.832f+.32f*Rnd()),6);
        }
        if(at.sqrMagnitude<30250)Fringe(mid,width,height*.511f,tint);trees++;
    }
    for(int iz=-4;iz<4;iz++)for(int jx=-4;jx<4;jx++){
        for(int k=0;k<106;k++){
            float x=(jx+Rnd())*52,z=(iz+Rnd())*52,r=Max(Abs(x),Abs(z));
            if(r<55||Abs(z-99)<11||Trail(x,z)<3.7f||r<84&&(Abs(x)<4||Abs(z-2)<4||Abs(x-10)<4))continue;
            float mass=PerlinNoise(x*.038f+35,z*.038f+22);
            if(mass<.473f||mass<.592f&&Rnd()<.41f)continue;
            Wood(new Vector3(x,GroundY(x,z)-.52f,z),3.5f+Rnd()*5.6f+mass*2);
        }
        CrownBatch("Tree sprays "+jx+" "+iz);
        Batch("Woodlot "+jx+" "+iz,canopy);
    }
    // Existing lane and connecting footpaths stay put. Rebuild the visible shells.
    foreach(var r in GameObject.Find("Orchard lane").GetComponentsInChildren<MeshRenderer>())
        if(r.name!="Chalk lane")r.enabled=false;
    var batches=new Dictionary<Material,List<CombineInstance>>();
    var cube=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
    Material Stock(string id)=>AssetDatabase.LoadAssetAtPath<Material>(MatDir+"/"+id+".mat");
    var render=Finish("white_plaster_02","Buttermilk lime",new Color(1.46f,1.428f,1.217f),.16f,.7f);
    var masonry=Stock("Stone");var roof=Stock("Roof");
    var boards=Finish("american_walnut_veneer","Village beams",new Color(.74f,.67f,.538f),.225f,.54f);
    var sage=Finish("coated_pine_02","Village shutters",new Color(.42f,.685f,.588f),.213f,.61f);
    var panes=Landscape("Farmhouse glazing",3);
    var triangle=new Mesh();
    triangle.vertices=new[]{new Vector3(-.5f,0,0),new Vector3(.5f,0,0),new Vector3(0,1,0)};
    triangle.uv=new[]{Vector2.zero,Vector2.right,Vector2.up};triangle.triangles=new[]{0,2,1};triangle.RecalculateNormals();
    int homes=0;
    for(int i=-36;i<36;i+=4){
        if(i==0||i==12||i==-20)continue;
        float x=i*3+Sin(i)*1.74f;
        float z=99+4*Sin(i*3*.05f)+(i%8==0?7+Sin(i)*2:-8+Sin(2*i)*3);
        var at=new Vector3(x,GroundY(x,z)-.1f,z);
        Shade(at,7.29f,.955f);
        float span=3.31f+.41f*Sin(i*8.3f),deep=2.88f+.407f*Cos(i*2.43f);
        float eave=i%3==0?5.53f:3.34f+.26f*Sin(i);
        float pitch=31+5*Cos(i*.87f),rise=span*Tan(pitch*Deg2Rad);
        var rot=Quaternion.Euler(0,12*Sin(2*i+1)+(i%3==1?90:0),0);
        void Beam(Material mat,float u,float y,float w,float a,float b,float c,float roll=0,Mesh shape=null){
            if(!batches.TryGetValue(mat,out var pieces))batches[mat]=pieces=new();
            pieces.Add(new CombineInstance{mesh=shape?shape:cube,transform=Matrix4x4.TRS(at+rot*new Vector3(u,y,w),rot*Quaternion.Euler(0,0,roll),new Vector3(a,b,c))});
        }
        Beam(masonry,0,-1.788f,0,span*2+.11f,4.39f,deep*2+.105f);
        Beam(render,0,(eave+.38f)/2,0,span*2,eave-.38f,deep*2);
        Beam(boards,0,eave+rise+.04f,0,.24f,.24f,deep*2+.995f);
        float tilt=Tan(pitch*Deg2Rad);
        foreach(int side in new[]{-1,1}){
            float half=(span+.453f)*.5f;
            Beam(roof,half*side,eave+rise-half*tilt,0,half*2/Cos(pitch*Deg2Rad),.218f,deep*2+.85f,-pitch*side);
            Beam(boards,side*(span+.411f),eave-.332f,0,.137f,.252f,deep*2+.91f);
            Beam(render,0,eave,side*(deep+.009f),-side*span*2,rise,1,0,triangle);
            Beam(boards,0,eave-.068f,side*(deep+.015f),span*2+.27f,.162f,.136f);
            Beam(boards,0,eave+rise*.46f,side*(deep+.032f),.168f,rise*.96f,.122f);
            foreach(int wall in new[]{-1,1}){
                Beam(boards,span*wall,eave*.5f,side*deep,.177f,eave,.186f);
                Beam(boards,half*wall,eave+rise-half*tilt,side*(deep+.432f),half*2/Cos(pitch*Deg2Rad),.174f,.131f,-pitch*wall);
                for(int row=0;row<(eave>4?2:1);row++){
                    float cy=1.79f+row*2.281f,cx=wall*span*.563f;
                    Beam(panes,cx,cy,side*(deep+.054f),1.078f,1.34f,.054f);
                    for(int k=-1;k<=1;k++){
                        Beam(boards,cx+.551f*k,cy,side*(deep+.114f),.069f,1.457f,.071f);
                        Beam(boards,cx,cy+.679f*k,side*(deep+.111f),1.193f,.065f,.084f);
                        if(k!=0)Beam(sage,cx+.782f*k,cy,side*(deep+.063f),.369f,1.362f,.128f);
                    }
                    Beam(masonry,cx,cy-.731f,side*(deep+.159f),1.457f,.123f,.337f);
                }
            }
        }
        Beam(boards,0,1.18f,-deep-.088f,1.21f,2.345f,.22f);
        Beam(roof,0,2.478f,-deep-.535f,1.986f,.184f,1.22f);
        Beam(masonry,-1.38f,eave+rise-.59f,.79f,.742f,2.733f,.833f);
        Beam(boards,-1.38f,eave+rise+.825f,.79f,.902f,.174f,.974f);
        if(i%3!=0){
            Beam(masonry,span+.92f,.071f,0,2.387f,4.03f,deep*1.7f);
            Beam(roof,span+1,2.48f,0,3.07f,.19f,deep*1.85f,-17);
        }
        for(int j=0;j<5;j++){
            var pos=at+new Vector3(-4.8f+j*2.34f,0,-deep-2.41f+.52f*Sin(j*4+i));
            if(Abs(pos.x-x)<1.64f)continue;
            pos.y=GroundY(pos.x,pos.z)-.28f;Wood(pos,2.38f+1.964f*Rnd());
        }
        homes++;
    }
    Batch("Garden orchards",canopy);CrownBatch("Farm sprays");
    foreach(var entry in batches){
        var mesh=new Mesh{indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(entry.Value.ToArray());
        var vs=mesh.vertices;var ns=mesh.normals;var uv=new Vector2[vs.Length];
        for(int k=0;k<vs.Length;k++){
            var v=vs[k];var n=ns[k];
            uv[k]=(Abs(n.y)>.6f?new Vector2(v.x,v.z):new Vector2(Abs(n.z)>.7f?v.x:v.z,v.y))*.478f;
        }
        mesh.uv=uv;mesh.RecalculateTangents();
        NaturalMesh(parent,mesh,entry.Key,"Hamlet "+entry.Key.name).layer=0;
    }
    Object.DestroyImmediate(triangle);
    Debug.Log("HAMLET shells="+homes);

    string path=NaturalDir+"Woodland shade.asset";
    var map=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    if(!map){map=new Texture2D(res,res,TextureFormat.R8,true){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};AssetDatabase.CreateAsset(map,path);}
    map.SetPixelData(shadow,0);map.Apply();EditorUtility.SetDirty(map);
    field.SetTexture("_StandMask",map);EditorUtility.SetDirty(field);
    for(int j=0;j<=42;j++)for(int i=0;i<=640;i++){
        float angle=2*PI*i/640;
        float r=181+4*j;
        var d=Rad(angle)*r;
        float relief=.56f*PerlinNoise(d.x*.012f+30,d.z*.012f+82)+.25f*PerlinNoise(d.x*.031f+13,d.z*.031f+21)+.12f*PerlinNoise(d.x*.084f+4,d.z*.084f+6)+.07f*PerlinNoise(d.x*.26f+3,d.z*.26f+9);
        float h=SmoothStep(0,1,j/14f)*(32+relief*89+Sin(7*angle)*7+10*Cos(angle*3));
        h+=SmoothStep(0,1,(j-21)/16f)*(18+14*Sin(angle*5f+1.3f));
        Add(d+U*(h-4),Color.white);
        if(i*j>0)Join(641);
    }
    Batch("Beyond the valley",ridge);
    Debug.Log("HIGHLAND trees="+trees);
 }
}



