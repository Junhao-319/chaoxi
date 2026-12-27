using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UObj=UnityEngine.Object;
using static UnityEngine.Mathf;
public static partial class Home3DShowcaseBuilder{
 const string CraftGDir="Assets/FieldStudio/InteriorCraftG/";
 public static void PolishInteriorG(){
    var dir=InteriorReviewDirectory();var scene=EditorSceneManager.OpenScene(ScenePath);
    var fRoot=GameObject.Find("Interior craft F");
    if(!fRoot||GameObject.Find("Interior craft G")||AssetDatabase.IsValidFolder(CraftGDir.TrimEnd('/')))throw new IOException("Unexpected F scene or existing G assets");
    AssetDatabase.CreateFolder("Assets/FieldStudio","InteriorCraftG");
    var root=new GameObject("Interior craft G").transform;
    var Y=Vector3.up;var X=Vector3.right;var Z=Vector3.forward;var identity=Quaternion.identity;var front=Quaternion.FromToRotation(Y,-X);
    var bins=new Dictionary<(string,Material),List<CombineInstance>>();
    int serial=0;
    MeshFilter Find(string name,string part){var g=GameObject.Find(name);var t=g?g.transform.Find(part):null;if(!t||!t.TryGetComponent<MeshFilter>(out var f))throw new IOException(name+"/"+part);return f;}
    Material FMaterial(string name){var mat=AssetDatabase.LoadAssetAtPath<Material>(CraftFDir+name+".mat");if(!mat)throw new IOException(name);return mat;}
    Material MaterialG(string name,Color color,float metal,float smooth,Material basis=null){
        var mat=basis?new Material(basis):new Material(Shader.Find("Universal Render Pipeline/Lit"));mat.name=name;mat.color=color;
        mat.SetFloat("_Metallic",metal);mat.SetFloat("_Smoothness",smooth);
        if(!basis)mat.DisableKeyword("_METALLICSPECGLOSSMAP");
        AssetDatabase.CreateAsset(mat,CraftGDir+name+".mat");return mat;
    }
    Mesh Save(Mesh mesh,string name){mesh.name=name;AssetDatabase.CreateAsset(mesh,CraftGDir+name+".asset");return mesh;}
    void Add(string zone,Material mat,Mesh m,Vector3 position,Quaternion? rot=null){
        if(!mat)throw new IOException(zone+" no material");var k=(zone,mat);if(!bins.TryGetValue(k,out var l))bins[k]=l=new();l.Add(new CombineInstance{mesh=m,transform=Matrix4x4.TRS(position,rot??identity,Vector3.one)});
    }
    void Panel(string zone,Material mat,Vector3 p,Vector3 size,float rad=.003f,Quaternion? rot=null)=>Add(zone,mat,CraftFBox(size,rad),p,rot);
    void Spin(string zone,Material mat,Vector3 p,Quaternion q,int sides,params(float r,float y)[] rings)=>Add(zone,mat,CraftFSpin(sides,rings),p,q);
    void MoveFixtureFace(string part,bool onlyPanel=false){
        var f=Find("Workshop joinery",part);var mesh=UObj.Instantiate(f.sharedMesh);
        var v=mesh.vertices;var t=mesh.triangles;int count=0;
        if(onlyPanel){
            var src=t;
            t=t.Where((x,i)=>f.transform.TransformPoint((v[src[i-i%3]]+v[src[i-i%3+1]]+v[src[i-i%3+2]])/3).y>3.237f).ToArray();
            if(t.Length==0)throw new IOException("Washer display missing "+part);
            mesh.triangles=t;
        }
        for(int i=0;i<v.Length;i++){
            var p=f.transform.TransformPoint(v[i]);if(p.y<=3.237f)continue;v[i]=f.transform.InverseTransformPoint(p-X*.065f);count++;
        }
        if(count==0)throw new IOException("No washer fascia positions "+part);
        mesh.vertices=v;mesh.RecalculateBounds();f.sharedMesh=Save(mesh,"G-shift-"+(serial++));f.GetComponent<MeshRenderer>().enabled=true;
        Debug.Log("G_FASCIA "+part+" vertices "+count);
    }
    MoveFixtureFace("Workshop laundry Spout holes");MoveFixtureFace("Workshop laundry Tea ivory");
    MoveFixtureFace("Workshop laundry Tea nickel");MoveFixtureFace("Workshop laundry Tea underglaze");MoveFixtureFace("Workshop laundry Tea smoked glass",true);
    var drum=new Vector3(10.752f,2.957f,13.506f);
    var drumMetal=MaterialG("Brushed inner drum",new Color(.37f,.405f,.42f),.63f,.37f);
    var nickel=FMaterial("Satin stainless nickel");
    // New dished rear cap faces the player and encloses the perforated drum.
    Spin("Drum back",drumMetal,drum,front,112,(.203f,-.199f),(.195f,-.196f),(.186f,-.204f),(.163f,-.214f),(.146f,-.214f),(.12f,-.202f),(.105f,-.202f),(.087f,-.217f),(.069f,-.217f),(.06f,-.198f),(.033f,-.196f),(.026f,-.188f),(0,-.187f));
    for(int i=0;i<6;i++){
        float a=i*PI/3;var p=drum+X*.205f+(Y*Cos(a)+Z*Sin(a))*.154f;
        Spin("Drum back",nickel,p,front,20,(.006f,0),(.006f,.003f),(.0045f,.005f),(0,.005f));
    }
    var pane=Find("Interior craft F","F Laundry Low iron washer door glass");var paneMesh=UObj.Instantiate(pane.sharedMesh);var paneTri=paneMesh.triangles;
    var paneN=paneMesh.normals;float avgX=paneN.Average(v=>v.x);
    if(avgX>0){for(int i=0;i<paneTri.Length;i+=3)(paneTri[i+1],paneTri[i+2])=(paneTri[i+2],paneTri[i+1]);for(int i=0;i<paneN.Length;i++)paneN[i]=-paneN[i];paneMesh.triangles=paneTri;paneMesh.normals=paneN;paneMesh.RecalculateTangents();}
    pane.sharedMesh=Save(paneMesh,"G-real-glass");
    var glass=MaterialG("Smoky convex glazing",new Color(.54f,.62f,.66f,.23f),.04f,.86f,pane.GetComponent<MeshRenderer>().sharedMaterial);
    glass.SetFloat("_Surface",1);glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");glass.SetFloat("_ZWrite",0);glass.renderQueue=3000;glass.SetShaderPassEnabled("ShadowCaster",false);
    pane.GetComponent<MeshRenderer>().sharedMaterial=glass;
    var refrigerator=Find("Estate • fitted joinery","Joinery Enamel");
    refrigerator.GetComponent<MeshRenderer>().sharedMaterial=MaterialG("Sage porcelain enamel",new Color(.48f,.61f,.52f),.045f,.46f);
    // Correct the real liquid surface and handle tube winding.
    void Flip(MeshFilter mf,int start=0,int end=int.MaxValue){
        var m=UObj.Instantiate(mf.sharedMesh);var t=m.triangles;var n=m.normals;end=Min(end,m.vertexCount);int changed=0;
        for(int i=0;i<t.Length;i+=3)if(t[i]>=start&&t[i]<end&&t[i+1]>=start&&t[i+1]<end&&t[i+2]>=start&&t[i+2]<end){(t[i+1],t[i+2])=(t[i+2],t[i+1]);changed++;}
        if(changed==0)throw new IOException("Flip no geometry "+mf.name);
        for(int i=start;i<end;i++)n[i]=-n[i];m.triangles=t;m.normals=n;m.RecalculateTangents();mf.sharedMesh=Save(m,"G-facing-"+(serial++));Debug.Log("G_FLIP "+mf.name+" "+changed);
    }
    Flip(Find("Interior craft F","F Dining porcelain Amber tea liquid"));
    foreach(var part in new[]{("F Dining porcelain Ivory porcelain glaze",1215+1241+949,new Vector3(6.393f,3.3846f,23.378f)),("F Dining porcelain Smoke blue ceramic",1215+1241,new Vector3(6.773f,3.3846f,23.938f))}){
        var f=Find("Interior craft F",part.Item1);var v=f.sharedMesh.vertices;
        if(v.Length<part.Item2+429||v.Skip(part.Item2).Take(429).Any(p=>p.x<part.Item3.x+.038f||p.x>part.Item3.x+.12f||Abs(p.z-part.Item3.z)>.012f))throw new IOException("Unexpected cup handle batch "+part.Item1);
        Flip(f,part.Item2,part.Item2+429);
    }
    var oak=AssetDatabase.LoadAssetAtPath<Material>(NaturalDir+"Pale ash.mat");
    var walnut=AssetDatabase.LoadAssetAtPath<Material>(NaturalDir+"Recessed walnut.mat");
    if(!oak||!walnut)throw new IOException("Existing timber PBR sources missing");
    Find("Cottage • writing nook","Wood").GetComponent<MeshRenderer>().sharedMaterial=oak;
    Find("Cottage • study","Wood").GetComponent<MeshRenderer>().sharedMaterial=walnut;
    var desktop=fRoot.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name.StartsWith("F Study desktop ")).ToArray();
    if(desktop.Length<4)throw new IOException("Unexpected desktop batches");
    foreach(var r in desktop)r.enabled=false;
    var dark=FMaterial("Warm graphite key polymer");var cream=FMaterial("Warm ivory key polymer");var frame=FMaterial("Desktop anodized charcoal");var rubber=FMaterial("Soft charcoal rubber");
    var ink=FMaterial("Keycap legends");var pKey=new Vector3(-4.5761f,3.4316f,22.653f);
    Panel("Keyboard",frame,pKey,new(.302f,.018f,.111f),.0045f);
    Panel("Keyboard",rubber,pKey+Y*.011f,new(.292f,.004f,.101f),.0025f);

    var glyphs=new Dictionary<char,string>{
        {'A',"01110/10001/10001/11111/10001/10001/10001"},{'B',"11110/10001/10001/11110/10001/10001/11110"},{'C',"01111/10000/10000/10000/10000/10000/01111"},{'D',"11110/10001/10001/10001/10001/10001/11110"},{'E',"11111/10000/10000/11110/10000/10000/11111"},{'F',"11111/10000/10000/11110/10000/10000/10000"},{'G',"01111/10000/10000/10111/10001/10001/01111"},{'H',"10001/10001/10001/11111/10001/10001/10001"},{'I',"11111/00100/00100/00100/00100/00100/11111"},{'J',"00111/00010/00010/00010/00010/10010/01100"},{'K',"10001/10010/10100/11000/10100/10010/10001"},{'L',"10000/10000/10000/10000/10000/10000/11111"},{'M',"10001/11011/10101/10001/10001/10001/10001"},{'N',"10001/11001/10101/10011/10001/10001/10001"},{'O',"01110/10001/10001/10001/10001/10001/01110"},{'P',"11110/10001/10001/11110/10000/10000/10000"},{'Q',"01110/10001/10001/10001/10101/10010/01101"},{'R',"11110/10001/10001/11110/10100/10010/10001"},{'S',"01111/10000/10000/01110/00001/00001/11110"},{'T',"11111/00100/00100/00100/00100/00100/00100"},{'U',"10001/10001/10001/10001/10001/10001/01110"},{'V',"10001/10001/10001/10001/10001/01010/00100"},{'W',"10001/10001/10001/10101/10101/11011/10001"},{'X',"10001/10001/01010/00100/01010/10001/10001"},{'Y',"10001/10001/01010/00100/00100/00100/00100"},{'Z',"11111/00001/00010/00100/01000/10000/11111"},
        {'0',"01110/10001/10011/10101/11001/10001/01110"},{'1',"00100/01100/00100/00100/00100/00100/01110"},{'2',"01110/10001/00001/00010/00100/01000/11111"},{'3',"11110/00001/00001/01110/00001/00001/11110"},{'4',"00010/00110/01010/10010/11111/00010/00010"},{'5',"11111/10000/10000/11110/00001/00001/11110"},{'6',"01110/10000/10000/11110/10001/10001/01110"},{'7',"11111/00001/00010/00100/01000/01000/01000"},{'8',"01110/10001/10001/01110/10001/10001/01110"},{'9',"01110/10001/10001/01111/00001/00001/01110"},
        {'-',"00000/00000/00000/11111/00000/00000/00000"},{'=',"00000/11111/00000/00000/11111/00000/00000"},{'[',"01110/01000/01000/01000/01000/01000/01110"},{']',"01110/00010/00010/00010/00010/00010/01110"},{';',"00000/00100/00100/00000/00100/00100/01000"},{',',"00000/00000/00000/00000/00100/00100/01000"},{'.',"00000/00000/00000/00000/00000/00100/00100"},{'/',"00001/00001/00010/00100/01000/10000/10000"},{'\\',"10000/10000/01000/00100/00010/00001/00001"},{'\'',"00100/00100/01000/00000/00000/00000/00000"}};
    var marks=new Dictionary<Material,(List<Vector3> v,List<int> i)>();
    void Stamp(Material mat,string label,Vector3 at){
        if(label==" ")return;float dot=label.Length==1?.00073f:.00047f;float start=-(label.Length*6-1)*dot*.5f;
        if(!marks.TryGetValue(mat,out var batch))marks[mat]=batch=(new(),new());
        for(int c=0;c<label.Length;c++){
            if(!glyphs.TryGetValue(label[c],out string g))continue;var lines=g.Split('/');
            for(int r=0;r<7;r++)for(int x=0;x<5;x++)if(lines[r][x]=='1'){
                Vector3 p=at+new Vector3(start+(c*6+x)*dot,0,(3-r)*dot);int k=batch.v.Count;float d=dot*.48f;
                batch.v.AddRange(new[]{p+new Vector3(-d,0,-d),p+new Vector3(-d,0,d),p+new Vector3(d,0,d),p+new Vector3(d,0,-d)});
                batch.i.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
            }
        }
    }
    int countKeys=0;
    void Row(int index,params (string label,float units)[] keys){
        float cursor=-keys.Sum(k=>k.units)*.019f*.5f;
        foreach(var k in keys){
            bool mod=k.units>1.15f||k.label=="ESC";float w=k.units*.019f-.0018f;var mat=mod?cream:dark;
            var p=pKey+new Vector3(cursor+k.units*.0095f,.022f,(2-index)*.019f);
            Panel("Keyboard",mat,p,new(w,.012f,.0172f),.0027f);
            Stamp(mod?rubber:ink,k.label,p+Y*.0062f);cursor+=k.units*.019f;countKeys++;
        }
    }
    Row(0,("ESC",1),("1",1),("2",1),("3",1),("4",1),("5",1),("6",1),("7",1),("8",1),("9",1),("0",1),("-",1),("=",1),("BACK",2));
    Row(1,("TAB",1.5f),("Q",1),("W",1),("E",1),("R",1),("T",1),("Y",1),("U",1),("I",1),("O",1),("P",1),("[",1),("]",1),("\\",1.5f));
    Row(2,("CAPS",1.75f),("A",1),("S",1),("D",1),("F",1),("G",1),("H",1),("J",1),("K",1),("L",1),(";",1),("'",1),("ENTER",2.25f));
    Row(3,("SHIFT",2.25f),("Z",1),("X",1),("C",1),("V",1),("B",1),("N",1),("M",1),(",",1),(".",1),("/",1),("SHIFT",2.75f));
    Row(4,("CTRL",1.25f),("WIN",1.25f),("ALT",1.25f),(" ",6.25f),("ALT",1.25f),("FN",1.25f),("MENU",1.25f),("CTRL",1.25f));
    foreach(var batch in marks){var m=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};m.SetVertices(batch.Value.v);m.SetTriangles(batch.Value.i,0);m.RecalculateNormals();Add("Keyboard printing",batch.Key,m,Vector3.zero);}
    Debug.Log("G_KEYBOARD "+countKeys+" full compact physical layout");
    // The ergonomic mouse shell is lofted from successive elliptical sections.
    var mouse=pKey+new Vector3(.233f,-.005f,-.009f);
    Panel("Mouse",rubber,mouse+Y*.005f,new(.061f,.010f,.105f),.0045f);
    var vv=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
    const int nx=24,nz=28;
    for(int j=0;j<=nz;j++)for(int i=0;i<=nx;i++){
        float u=2f*i/nx-1, t=j/(float)nz,arch=Pow(Max(.0001f,Sin(PI*t)),.56f);
        float w=.0305f*arch*(1.03f-.11f*t),yy=.008f+.024f*arch*(1-.74f*Pow(Abs(u),2.2f));
        vv.Add(new Vector3(u*w,yy,(t-.5f)*.105f));uv.Add(new Vector2(i/(float)nx,t));int k=vv.Count-1,l=k-nx-1;
        if(i*j>0)tri.AddRange(new[]{l-1,k-1,k,l-1,k,l});
    }
    var shell=new Mesh();shell.SetVertices(vv);shell.SetUVs(0,uv);shell.SetTriangles(tri,0);shell.RecalculateNormals();shell.RecalculateTangents();Add("Mouse",dark,shell,mouse);
    var wheel=mouse+new Vector3(0,.030f,.014f);
    Spin("Mouse",rubber,wheel,Quaternion.FromToRotation(Y,X),40,(0,-.004f),(.007f,-.004f),(.0075f,-.002f),(.0075f,.002f),(.007f,.004f),(0,.004f));
    for(int i=0;i<12;i++){
        float a=i*2*PI/12;Panel("Mouse",frame,wheel+(Y*Cos(a)+Z*Sin(a))*.0073f,new(.007f,.0013f,.0013f),.0004f,Quaternion.Euler(a*Rad2Deg,0,0));
    }
    for(int i=0;i<7;i++){
        float z=.021f+i*.0035f,t=z/.105f+.5f;float yy=.008f+.024f*Pow(Max(.0001f,Sin(PI*t)),.56f);
        Panel("Mouse",rubber,mouse+new Vector3(0,yy+.0004f,z),new(.00145f,.0009f,.0039f),.00025f);
    }

    int CutRegion(MeshFilter f,Func<Vector3,bool> region){
        var mesh=UObj.Instantiate(f.sharedMesh);var v=mesh.vertices;var indices=mesh.triangles;
        var keep=new List<int>();int removed=0;
        for(int i=0;i<indices.Length;i+=3){
            Vector3 p=f.transform.TransformPoint((v[indices[i]]+v[indices[i+1]]+v[indices[i+2]])/3);
            if(region(p)){removed++;continue;}keep.Add(indices[i]);keep.Add(indices[i+1]);keep.Add(indices[i+2]);
        }
        if(removed==0)throw new IOException("Diary source not found "+f.name);
        mesh.triangles=keep.ToArray();mesh.RecalculateBounds();f.sharedMesh=Save(mesh,"G-trimmed-"+(serial++));return removed;
    }
    bool DiaryRegion(Vector3 p)=>p.x> -4.206f&&p.x< -3.746f&&p.z>22.61f&&p.z<22.963f&&p.y>3.423f&&p.y<3.477f;
    int diaryRemoved=CutRegion(Find("Cottage • writing nook","Flax"),DiaryRegion)+CutRegion(Find("Cottage • writing nook","Enamel"),DiaryRegion);
    // Keep the existing interactive diary anchor. Open real paper onto a bound
    // leather cover; curved top leaves lead into the binding and an inset page stack.
    var note=new Vector3(-3.9771f,3.423f,22.796f);
    var paper=FMaterial("Natural ivory page edge");var page=MaterialG("Fine antique writing paper",new Color(.86f,.815f,.70f),0,.11f);
    var bookCover=AssetDatabase.LoadAssetAtPath<Material>(CraftFDir+"Bookbinding Binding Sage.mat");
    var rule=MaterialG("Muted pencil grey",new Color(.40f,.40f,.35f),0,.1f);
    Panel("Diary",bookCover,note+Y*.004f,new(.421f,.008f,.28f),.003f);
    foreach(int side in new[]{-1,1}){
        Panel("Diary",paper,note+new Vector3(side*.102f,.012f,0),new(.195f,.013f,.259f),.004f);
        float Height(float u)=>.019f+.021f*Exp(-u*8.5f)+.004f*Sin(PI*u);
        Vector3 Page(float u,float z)=>note+new Vector3(side*(.006f+u*.192f),Height(u),z);
        vv.Clear();uv.Clear();tri.Clear();
        for(int j=0;j<=16;j++)for(int i=0;i<=24;i++){
            vv.Add(Page(i/24f,-.128f+.256f*j/16));uv.Add(new Vector2(i/24f,j/16f));int k=vv.Count-1,l=k-25;
            if(i*j>0)tri.AddRange(side>0?new[]{l-1,k-1,k,l-1,k,l}:new[]{l-1,k,k-1,l-1,l,k});
        }
        var leaf=new Mesh();leaf.SetVertices(vv);leaf.SetUVs(0,uv);leaf.SetTriangles(tri,0);leaf.RecalculateNormals();leaf.RecalculateTangents();Add("Diary",page,leaf,Vector3.zero);
        vv.Clear();tri.Clear();
        for(int line=0;line<13;line++)for(int i=0;i<12;i++){
            float z=.106f-.017f*line,u=.10f+.78f*i/12f,v=.10f+.78f*(i+1)/12f;int k=vv.Count;
            vv.AddRange(new[]{Page(u,z-.00025f)+Y*.00033f,Page(u,z+.00025f)+Y*.00033f,Page(v,z+.00025f)+Y*.00033f,Page(v,z-.00025f)+Y*.00033f});
            tri.AddRange(side>0?new[]{k,k+1,k+2,k,k+2,k+3}:new[]{k,k+2,k+1,k,k+3,k+2});
        }
        var lines=new Mesh();lines.SetVertices(vv);lines.SetTriangles(tri,0);lines.RecalculateNormals();Add("Diary",rule,lines,Vector3.zero);
    }
    Debug.Log("G_DIARY removedTriangles="+diaryRemoved+" curved two-leaf book");
    // A small rounded chopping board retains the exact counter location. The
    // juice channel is modelled as a depressed ring in the actual top geometry.
    var board=Find("Cottage • counters","Heartwood0");var boardRenderer=board.GetComponent<MeshRenderer>();
    var bmat=boardRenderer.sharedMaterial;var boardPos=boardRenderer.bounds.center;boardRenderer.enabled=false;
    Quaternion bq=Quaternion.Euler(0,12,0);
    Panel("Chopping board",bmat,boardPos-Y*.0024f,new(.4f,.025f,.51f),.009f,bq);
    vv.Clear();uv.Clear();tri.Clear();const int ring=64;
    foreach(var step in new[]{(0.002f,.0109f),(.010f,.0155f),(.017f,.0155f),(.021f,.0117f),(.024f,.0117f),(.028f,.0155f),(.038f,.0155f),(.1997f,.0155f)}){
        int index=vv.Count/(ring+1);
        for(int i=0;i<=ring;i++){
            float angle=2*PI*i/ring;float a=Cos(angle),b=Sin(angle),hx=.2f-step.Item1,hz=.255f-step.Item1;float corner=Min(.014f,Min(hx,hz)*.8f);
            Vector3 p=new Vector3(Sign(a)*(hx-corner)+corner*a,step.Item2,Sign(b)*(hz-corner)+corner*b);
            if(index==7)p=Vector3.up*step.Item2;
            vv.Add(p);uv.Add(new Vector2(p.x,p.z));int k=vv.Count-1,l=k-ring-1;
            if(index*i>0)tri.AddRange(new[]{l-1,k-1,k,l-1,k,l});
        }
    }
    var groove=new Mesh();groove.SetVertices(vv);groove.SetUVs(0,uv);groove.SetTriangles(tri,0);groove.RecalculateNormals();
    if(groove.normals.Average(n=>n.y)<0){var t=groove.triangles;for(int i=0;i<t.Length;i+=3)(t[i+1],t[i+2])=(t[i+2],t[i+1]);groove.triangles=t;groove.RecalculateNormals();}
    groove.RecalculateTangents();Add("Chopping board",bmat,groove,boardPos,bq);
    // The hinge axis was corrected in F; place three fixed barrel/leaf
    // hardware assemblies at the real opening axis, not across its walk area.
    var door=UObj.FindObjectsByType<Home3DInteractable>().First(a=>a.action==Home3DInteractable.Kind.Door);
    var xh=door.pivot.position.x;var zh=door.pivot.position.z;
    var brass=FMaterial("Brushed honey brass");
    foreach(float yy in new[]{3.06f,4.10f,5.12f}){
        Spin("Hinge hardware",brass,new Vector3(xh,yy-.042f,zh),identity,32,(.009f,0),(.014f,.004f),(.014f,.083f),(.009f,.086f),(0,.086f));
        Panel("Hinge hardware",brass,new Vector3(xh-.041f,yy,zh-.006f),new(.072f,.082f,.009f),.003f);
        foreach(float y in new[]{yy-.028f,yy+.028f})Spin("Hinge hardware",nickel,new Vector3(xh-.054f,y,zh-.011f),Quaternion.FromToRotation(Y,-Z),20,(.005f,-.001f),(.005f,.001f),(0,.003f));
    }
    int groups=0,totalTris=0;
    foreach(var item in bins){
        string name="G "+CraftFSafe(item.Key.Item1)+" "+CraftFSafe(item.Key.Item2.name);
        var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.CombineMeshes(item.Value.ToArray());
        foreach(var c in item.Value)UObj.DestroyImmediate(c.mesh);
        var go=new GameObject(name){layer=13};go.transform.SetParent(root,false);
        go.AddComponent<MeshFilter>().sharedMesh=Save(mesh,name);go.AddComponent<MeshRenderer>().sharedMaterial=item.Key.Item2;
        groups++;totalTris+=(int)mesh.GetIndexCount(0)/3;
    }
    File.WriteAllLines(Path.Combine(dir,"G-MeshLedger.tsv"),new[]{"part\tcount/result","washer fascia\t5 batches aligned and drum back cap","dining cup\t2 handles and liquid face corrected","keyboard\t"+countKeys+" keys on a continuous unit grid","diary\t2 curved leaves / "+diaryRemoved+" old triangles retired","mouse\tlofted upper shell, moving wheel geometry","chopping board\tdepressed perimeter channel","hinge hardware\t3 barrel assemblies","new mesh groups\t"+groups,"new triangles\t"+totalTris});
    InteriorCollisionAudit(dir,"Final");
    var routes=File.ReadAllLines(Path.Combine(dir,"Final-Paths.tsv"));
    if(routes.Count(x=>x.EndsWith("False")&&!x.StartsWith("kitchen label"))>0)throw new IOException("Route lost");
    AssetDatabase.SaveAssets();if(!EditorSceneManager.SaveScene(scene))throw new IOException("Failed to save");
    Debug.Log($"INTERIOR_CRAFT_G saved {groups} groups, {countKeys} compact keys, {totalTris} triangles");
 }
}
