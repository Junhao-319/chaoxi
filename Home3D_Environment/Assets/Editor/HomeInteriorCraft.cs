using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UObj=UnityEngine.Object;
using static UnityEngine.Mathf;

public static partial class Home3DShowcaseBuilder {
    const string CraftFDir="Assets/FieldStudio/InteriorCraftF/";
    static Mesh CraftFSave(Mesh mesh,string name){
        mesh.name=name;string path=CraftFDir+name+".asset";
        if(AssetDatabase.LoadAssetAtPath<Mesh>(path))throw new IOException("Refusing to replace "+path);
        AssetDatabase.CreateAsset(mesh,path);return mesh;
    }
    static Material CraftFMat(string name,Color color,float metal,float smooth, Material source=null){
        var m=source?new Material(source):new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.name=name;m.color=color;
        m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",smooth);
        if(!source)m.DisableKeyword("_METALLICSPECGLOSSMAP");
        AssetDatabase.CreateAsset(m,CraftFDir+name+".mat");return m;
    }
    static Mesh CraftFBox(Vector3 size,float radius){
        var h=size*.5f;var core=h-Vector3.one*Min(radius,.96f*Min(h.x,Min(h.y,h.z)));float r=h.x-core.x;
        var v=new List<Vector3>();var n=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
        float Edge(float x,int i)=>i==0?-x:i==1?r-x:i==2?x-r:x;
        for(int axis=0;axis<3;axis++)foreach(int sign in new[]{-1,1}){
            int a=(axis+1)%3,b=(axis+2)%3;
            for(int j=0;j<4;j++)for(int i=0;i<4;i++){
                Vector3 t=Vector3.zero;t[axis]=sign*h[axis];t[a]=Edge(h[a],i);t[b]=Edge(h[b],j);
                Vector3 c=Vector3.Max(-core,Vector3.Min(core,t)),normal=(t-c).normalized;
                v.Add(c+r*normal);n.Add(normal);uv.Add(new Vector2(t[a],t[b]));int k=v.Count-1;
                if(i*j>0)tri.AddRange(sign>0?new[]{k-5,k-4,k,k-5,k,k-1}:new[]{k-5,k,k-4,k-5,k-1,k});
            }
        }
        var mesh=new Mesh();mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);mesh.RecalculateTangents();mesh.RecalculateBounds();return mesh;
    }
    static Mesh CraftFSpin(int sides,params (float r,float y)[] profile){
        var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();float arc=0;
        for(int j=0;j<profile.Length;j++){
            var p=profile[j];if(j>0)arc+=Vector2.Distance(new(p.r,p.y),new(profile[j-1].r,profile[j-1].y));
            for(int i=0;i<=sides;i++){
                float a=2*PI*i/sides;v.Add(new Vector3(Cos(a)*p.r,p.y,Sin(a)*p.r));uv.Add(new Vector2(i/(float)sides,arc));int k=v.Count-1,l=k-sides-1;
                if(i*j>0)t.AddRange(new[]{l-1,k-1,k,l-1,k,l});
            }
        }
        var m=new Mesh();m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(t,0);m.RecalculateNormals();
        var ns=m.normals;for(int i=0;i<ns.Length;i+=sides+1)ns[i]=ns[i+sides]=(ns[i]+ns[i+sides]).normalized;
        m.normals=ns;m.RecalculateTangents();m.RecalculateBounds();return m;
    }
    static Mesh CraftFPipe(IList<Vector3> path,float radius,int sides){
        var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();
        for(int j=0;j<path.Count;j++){
            Vector3 guide=(path[Min(j+1,path.Count-1)]-path[Max(0,j-1)]).normalized;
            Vector3 s=Vector3.Cross(guide,Vector3.forward).normalized;
            if(s.sqrMagnitude<.1f)s=Vector3.Cross(guide,Vector3.up).normalized;var b=Vector3.Cross(guide,s);
            for(int i=0;i<=sides;i++){
                float a=2*PI*i/sides;v.Add(path[j]+radius*(s*Cos(a)+b*Sin(a)));uv.Add(new Vector2(i/(float)sides,j/(float)(path.Count-1)));int k=v.Count-1,l=k-sides-1;
                if(j*i>0)t.AddRange(new[]{l-1,k-1,k,l-1,k,l});
            }
        }
        var m=new Mesh();m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();return m;
    }
    static List<(int start,int count,Bounds b)> CraftFChunks(MeshFilter f,int grid){
        int vertexCount=grid*grid*6,indexCount=(grid-1)*(grid-1)*36;
        var v=f.sharedMesh.vertices;var t=f.sharedMesh.triangles;var result=new List<(int,int,Bounds)>();
        for(int i=0;i+indexCount<=t.Length;i+=3){
            int first=t[i];int a=t[i+1]-first,b=t[i+2]-first;
            if(t[i+3]!=first||!((a==1&&b==grid+1)||(b==1&&a==grid+1)))continue;
            if(first<0||first+vertexCount>v.Length)continue;
            int min=Int32.MaxValue,max=-1;
            for(int j=i;j<i+indexCount;j++){min=Min(min,t[j]);max=Max(max,t[j]);}
            if(min!=first||max!=first+vertexCount-1)continue;
            Bounds bounds=new Bounds(f.transform.TransformPoint(v[first]),Vector3.zero);
            for(int j=first+1;j<first+vertexCount;j++)bounds.Encapsulate(f.transform.TransformPoint(v[j]));
            result.Add((i,indexCount,bounds));i+=indexCount-3;
        }
        return result;
    }
    static string CraftFSafe(string name)=>new string(name.Select(c=>char.IsLetterOrDigit(c)||c==' '?c:'-').ToArray());
    public static void ApplyInteriorCraftF(){
        var dir=InteriorReviewDirectory();
        var scene=EditorSceneManager.OpenScene(ScenePath);
        if(GameObject.Find("Interior craft F")||AssetDatabase.IsValidFolder(CraftFDir.TrimEnd('/')))throw new IOException("Review variant already exists");
        var originalDoor=UObj.FindObjectsByType<Home3DInteractable>().First(a=>a.action==Home3DInteractable.Kind.Door);
        var hinge=originalDoor.pivot;
        if(Vector3.Distance(hinge.position,new Vector3(-5.78f,hinge.position.y,5.76f))>.008f)throw new InvalidOperationException("Unexpected existing front-door pivot "+hinge.position);
        if(Quaternion.Angle(hinge.localRotation,Quaternion.identity)>.01f)throw new InvalidOperationException("Door is not at the audited closed pose");
        var doorBox=originalDoor.GetComponent<BoxCollider>();
        var woodDoor=hinge.Find("Wood").GetComponent<MeshRenderer>();
        var oldPivot=hinge.position;var children=Enumerable.Range(0,hinge.childCount).Select(i=>hinge.GetChild(i)).ToArray();
        var originalWorld=children.Select(t=>t.position).ToArray();var oldBoxSize=doorBox.size;
        var nearby=UObj.FindObjectsByType<Collider>().Where(c=>c!=doorBox&&c.enabled&&!c.isTrigger&&c.gameObject.layer==9&&c.bounds.SqrDistance(oldPivot)<16).ToArray();
        doorBox.size=new Vector3(oldBoxSize.x,oldBoxSize.y,woodDoor.bounds.size.z/Abs(doorBox.transform.lossyScale.z));
        float chosenDepth=float.MaxValue,chosenAxis=0,chosenClosed=0;
        Vector3 chosenPivot=default;
        void SeatDoor(float axisZ,float centerZ,float axisX){
            hinge.localRotation=Quaternion.identity;
            hinge.position=new Vector3(axisX,oldPivot.y,axisZ);
            for(int j=0;j<children.Length;j++)children[j].position=originalWorld[j]+Vector3.forward*(centerZ-oldPivot.z);
            Physics.SyncTransforms();
        }
        foreach(float axis in new[]{6.19f,6.22f,6.25f,6.28f,6.31f})
        foreach(float closed in new[]{6.01f,6.04f,6.07f,6.10f})
        foreach(float axisX in new[]{-5.78f,-5.75f,-5.73f}){
            SeatDoor(axis,closed,axisX);
            float worst=0;
            for(int k=0;k<=32;k++){
                hinge.localRotation=Quaternion.Euler(0,-97f*k/32,0);Physics.SyncTransforms();
                foreach(var c in nearby)if(doorBox.bounds.Intersects(c.bounds)&&Physics.ComputePenetration(doorBox,doorBox.transform.position,doorBox.transform.rotation,c,c.transform.position,c.transform.rotation,out _,out float d))worst=Max(worst,d);
            }
            if(worst<chosenDepth){chosenDepth=worst;chosenAxis=axis;chosenClosed=closed;chosenPivot=new Vector3(axisX,oldPivot.y,axis);}
            if(worst<.002f)goto DoorFound;
        }
        DoorFound:
        if(chosenDepth>.012f)throw new InvalidOperationException("No validated hinge clearance "+chosenDepth);
        SeatDoor(chosenAxis,chosenClosed,chosenPivot.x);
        Debug.Log(FormattableString.Invariant($"F_DOOR oldPivot={oldPivot} newPivot={hinge.position} closedZ={chosenClosed:F3} leaf={doorBox.bounds.size} sweep33MaxPenetration={chosenDepth:F5}"));
        AssetDatabase.CreateFolder("Assets/FieldStudio","InteriorCraftF");
        var parent=new GameObject("Interior craft F").transform;
        var ledger=new List<string>{"part\tcount\toldTrianglesRemoved\tnewTriangles"};
        var bins=new Dictionary<(string,Material),List<CombineInstance>>();
        var identity=Quaternion.identity;var Y=Vector3.up;var X=Vector3.right;var Z=Vector3.forward;
        Material Stock(string name)=>AssetDatabase.LoadAssetAtPath<Material>(MatDir+"/"+name+".mat");
        MeshFilter Find(string root,string child){
            var g=GameObject.Find(root);if(!g)throw new IOException(root);
            var t=g.transform.Find(child);if(!t||!t.TryGetComponent<MeshFilter>(out var f))throw new IOException(root+"/"+child);return f;
        }
        void Add(string zone,Material m,Mesh shape,Vector3 p,Quaternion rot){
            if(!m||!shape)throw new IOException(zone+" mesh/material");
            var key=(zone,m);if(!bins.TryGetValue(key,out var list))bins[key]=list=new();
            list.Add(new CombineInstance{mesh=shape,transform=Matrix4x4.TRS(p,rot,Vector3.one)});
        }
        void BoxF(string zone,Material m,Vector3 p,Vector3 size,float r=.004f,Quaternion? q=null)=>Add(zone,m,CraftFBox(size,r),p,q??identity);
        void LatheF(string zone,Material m,Vector3 p,Quaternion q,int sides,params (float r,float y)[] profile)=>Add(zone,m,CraftFSpin(sides,profile),p,q);
        void RingF(string zone,Material m,Vector3 p,Quaternion q,float radius,float tubeRadius,int sides=64){
            var profile=new(float,float)[13];for(int i=0;i<=12;i++){float a=2*PI*i/12;profile[i]=(radius+tubeRadius*Cos(a),tubeRadius*Sin(a));}
            LatheF(zone,m,p,q,sides,profile);
        }
        int serial=0;
        int Cut(MeshFilter f,HashSet<int> indices){
            var source=f.sharedMesh;var old=source.triangles;
            var keep=old.Where((v,i)=>!indices.Contains(i-i%3)).ToArray();
            if(old.Length-keep.Length!=indices.Count*3)throw new IOException("Unmatched mesh filter triangles "+f.name);
            if(keep.Length==0){f.GetComponent<MeshRenderer>().enabled=false;return old.Length/3;}
            var mesh=UObj.Instantiate(source);mesh.triangles=keep;mesh.RecalculateBounds();
            f.sharedMesh=CraftFSave(mesh,"F-cut-"+(serial++)+"-"+CraftFSafe(f.name));return indices.Count;
        }
        int CutWhere(MeshFilter f,Func<Vector3,bool> test){
            var v=f.sharedMesh.vertices;var t=f.sharedMesh.triangles;var rem=new HashSet<int>();
            for(int i=0;i<t.Length;i+=3)if(test(f.transform.TransformPoint((v[t[i]]+v[t[i+1]]+v[t[i+2]])/3)))rem.Add(i);
            if(rem.Count==0)throw new IOException("No matching geometry "+f.name);return Cut(f,rem);
        }
        Material Mat(string name,Color color,float metal=0,float smooth=.28f)=>CraftFMat(name,color,metal,smooth);
        var enamel=Mat("Almond vitreous enamel",new Color(.80f,.75f,.64f),.025f,.38f);
        var jade=Mat("Deep celadon enamel",new Color(.24f,.39f,.36f),.04f,.40f);
        var gasket=Mat("Soft charcoal rubber",new Color(.062f,.059f,.055f),0,.12f);
        var metal=Mat("Satin stainless nickel",new Color(.56f,.59f,.61f),.76f,.32f);
        var brassF=Mat("Brushed honey brass",new Color(.56f,.38f,.20f),.67f,.31f);
        var paper=Mat("Natural ivory page edge",new Color(.81f,.74f,.61f),0,.11f);
        var china=Mat("Ivory porcelain glaze",new Color(.86f,.78f,.63f),0,.45f);
        var chinaBlue=Mat("Smoke blue ceramic",new Color(.33f,.48f,.49f),0,.43f);
        var crock=Mat("Oatmeal stoneware",new Color(.71f,.63f,.49f),0,.25f);
        var coffee=Mat("Amber tea liquid",new Color(.326f,.145f,.049f),0,.78f);
        var walnut=AssetDatabase.LoadAssetAtPath<Material>(NaturalDir+"Pale ash.mat");if(!walnut)walnut=Stock("Wood");
        var slate=Mat("Desktop anodized charcoal",new Color(.18f,.20f,.205f),.36f,.33f);
        var key=Mat("Warm graphite key polymer",new Color(.18f,.19f,.19f),0,.19f);
        var keyAccent=Mat("Warm ivory key polymer",new Color(.68f,.63f,.53f),0,.22f);
        var printed=Mat("Keycap legends",new Color(.80f,.78f,.71f),0,.12f);
        var smoke=Mat("Low iron washer door glass",new Color(.57f,.66f,.66f,.19f),.08f,.88f);
        smoke.SetFloat("_Surface",1);smoke.SetFloat("_Blend",0);smoke.SetFloat("_SrcBlend",5);smoke.SetFloat("_DstBlend",10);smoke.SetFloat("_SrcBlendAlpha",1);smoke.SetFloat("_DstBlendAlpha",10);
        smoke.SetFloat("_ZWrite",0);smoke.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");smoke.SetOverrideTag("RenderType","Transparent");smoke.renderQueue=3000;
        smoke.DisableKeyword("_ALPHATEST_ON");smoke.SetShaderPassEnabled("ShadowCaster",false);

        // Existing refrigerator casing used worktop tiles; refinish as enamel, with
        // separate recessed gasket assemblies, hinges and lower ventilation slots.
        var coldBody=Find("Cottage • kitchen","Kiln glaze");var coldFace=Find("Estate • fitted joinery","Joinery Enamel");
        if(coldBody.sharedMesh.name!="Garden96"||coldFace.sharedMesh.vertexCount!=768)throw new IOException("Unexpected refrigerator source");
        coldBody.GetComponent<MeshRenderer>().sharedMaterial=enamel;coldFace.GetComponent<MeshRenderer>().sharedMaterial=jade;
        string zone="Refrigerator";
        foreach(var door in new[]{(3.268f,1.284f),(4.222f,.587f)}){
            float yc=door.Item1,h=door.Item2;
            foreach(int s in new[]{-1,1}){
                BoxF(zone,gasket,new Vector3(10.634f,yc,19.61f+s*.403f),new(.020f,h-.066f,.014f),.005f);
                BoxF(zone,gasket,new Vector3(10.634f,yc+s*(h*.5f-.022f),19.61f),new(.020f,.014f,.822f),.005f);
            }
            foreach(float y in new[]{yc-h*.34f,yc+h*.34f})
                BoxF(zone,metal,new Vector3(10.618f,y,20.034f),new(.079f,.042f,.031f),.009f);
        }
        BoxF(zone,gasket,new Vector3(10.641f,2.612f,19.61f),new(.102f,.042f,.794f),.009f);
        for(int j=-11;j<=11;j++)BoxF(zone,metal,new Vector3(10.585f,2.614f,19.61f+j*.026f),new(.009f,.019f,.008f),.003f);
        BoxF(zone,metal,new Vector3(10.501f,4.398f,19.61f),new(.004f,.026f,.117f),.006f);
        ledger.Add("refrigerator\t1\t0\tactual hinge and gasket assemblies / enamel steel");
        // Wooden-looking original washer front and black disc. Retain the original
        // counter top, nickel outer rim, control panel, interaction and footprint.
        zone="Laundry";var wash=Find("Cottage • base cabinets 0","Ivory");
        var carcass=wash.GetComponent<MeshRenderer>().bounds;
        if(Vector3.Distance(carcass.center,new Vector3(11.1185f,3.0026f,13.506f))>.006f)throw new IOException("Unexpected washer envelope "+carcass);
        int cutWash=(int)wash.sharedMesh.GetIndexCount(0)/3;wash.GetComponent<MeshRenderer>().enabled=false;
        var blackDisk=Find("Workshop joinery","Workshop laundry Spout holes");
        var drum=new Vector3(10.752f,2.957f,13.506f);
        int removed=CutWhere(blackDisk,p=>new Vector2(p.y-drum.y,p.z-drum.z).sqrMagnitude<.2244f*.2244f&&p.y<3.23f);
        var oldPane=Find("Workshop joinery","Workshop laundry Tea smoked glass");int oldPaneTris=(int)oldPane.sharedMesh.GetIndexCount(0)/3;oldPane.GetComponent<MeshRenderer>().enabled=false;
        float x0=carcass.min.x,x1=carcass.max.x,y0=carcass.min.y,y1=carcass.max.y,z0=carcass.min.z,z1=carcass.max.z;
        foreach(float zz in new[]{z0+.012f,z1-.012f})BoxF(zone,enamel,new Vector3((x0+x1)*.5f,(y0+y1)*.5f,zz),new(x1-x0,y1-y0,.024f),.008f);
        foreach(float yy in new[]{y0+.012f,y1-.012f})BoxF(zone,enamel,new Vector3((x0+x1)*.5f,yy,(z0+z1)*.5f),new(x1-x0,.024f,z1-z0-.037f),.007f);
        BoxF(zone,enamel,new Vector3(x1-.012f,(y0+y1)*.5f,(z0+z1)*.5f),new(.024f,y1-y0,z1-z0),.008f);
        var vertices=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();const int ringN=128;
        float centerY=drum.y,centerZ=drum.z,frontX=x0-.001f;
        for(int j=0;j<3;j++)for(int i=0;i<=ringN;i++){
            float a=2*PI*i/ringN,s=Cos(a),t=Sin(a);
            float reach=Min((s>=0?y1-centerY:centerY-y0)/Max(.00001f,Abs(s)),(t>=0?z1-centerZ:centerZ-z0)/Max(.00001f,Abs(t)));
            float r=j==0?.222f:j==1?.236f:reach;
            vertices.Add(new Vector3(frontX+(j==0?.007f:0),centerY+r*s,centerZ+r*t));
            uv.Add(new Vector2((centerZ+r*t-z0)/(z1-z0),(centerY+r*s-y0)/(y1-y0)));
            int k=vertices.Count-1,l=k-ringN-1;if(i*j>0)tris.AddRange(new[]{l-1,l,k,l-1,k,k-1});
        }
        var face=new Mesh();face.SetVertices(vertices);face.SetUVs(0,uv);face.SetTriangles(tris,0);face.RecalculateNormals();
        if(face.normals.Average(n=>n.x)>0){var inverted=face.triangles;for(int i=0;i<inverted.Length;i+=3)(inverted[i+1],inverted[i+2])=(inverted[i+2],inverted[i+1]);face.triangles=inverted;face.RecalculateNormals();}
        face.RecalculateTangents();Add(zone,enamel,face,Vector3.zero,identity);
        var front=Quaternion.FromToRotation(Y,-X);
        RingF(zone,gasket,drum-X*.056f,front,.217f,.010f,100);
        // Make 264 actual open apertures in the metal drum shell.
        vertices.Clear();uv.Clear();tris.Clear();const int sectors=44,rows=6;float rad=.202f,beginX=10.720f,endX=10.974f;
        Vector3 Inside(float angle,float dist)=>new Vector3(dist,centerY+rad*Cos(angle),centerZ+rad*Sin(angle));
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d){
            int k=vertices.Count;vertices.AddRange(new[]{a,b,c,d});uv.AddRange(new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(1,1),new Vector2(0,1)});
            tris.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
        }
        for(int j=0;j<rows;j++)for(int i=0;i<sectors;i++){
            float a=2*PI*i/sectors,b=2*PI*(i+1)/sectors,u=Lerp(beginX,endX,j/(float)rows),v=Lerp(beginX,endX,(j+1)/(float)rows);
            float ai=Lerp(a,b,.32f),bi=Lerp(a,b,.68f),ui=Lerp(u,v,.32f),vi=Lerp(u,v,.68f);
            Quad(Inside(a,u),Inside(b,u),Inside(b,ui),Inside(a,ui));Quad(Inside(a,vi),Inside(b,vi),Inside(b,v),Inside(a,v));
            Quad(Inside(a,ui),Inside(ai,ui),Inside(ai,vi),Inside(a,vi));Quad(Inside(bi,ui),Inside(b,ui),Inside(b,vi),Inside(bi,vi));
        }
        var drumMesh=new Mesh();drumMesh.SetVertices(vertices);drumMesh.SetUVs(0,uv);drumMesh.SetTriangles(tris,0);drumMesh.RecalculateNormals();
        float direction=0;var normals=drumMesh.normals;
        for(int i=0;i<vertices.Count;i++)direction+=Vector3.Dot(normals[i],new Vector3(0,vertices[i].y-centerY,vertices[i].z-centerZ));
        if(direction>0){var idx=drumMesh.triangles;for(int i=0;i<idx.Length;i+=3)(idx[i+1],idx[i+2])=(idx[i+2],idx[i+1]);drumMesh.triangles=idx;drumMesh.RecalculateNormals();}
        drumMesh.RecalculateTangents();Add(zone,metal,drumMesh,Vector3.zero,identity);
        // Remove the old opaque enclosure behind the real barrel, replacing its
        // visible motor-backed cavity with a low-lustre inset lining.
        var originalInside=Find("Cottage • base cabinets 0","Enamel");
        int oldInsideTris=(int)originalInside.sharedMesh.GetIndexCount(0)/3;originalInside.GetComponent<MeshRenderer>().enabled=false;
        LatheF(zone,gasket,drum,front,96,(.211f,.033f),(.211f,-.235f));
        LatheF(zone,metal,drum,front,96,(0,-.238f),(.061f,-.238f),(.098f,-.229f),(.153f,-.208f),(.193f,-.203f),(.202f,-.221f));
        for(int i=0;i<3;i++){
            float a=2*PI*i/3f;var p=drum+X*.099f+new Vector3(0,.187f*Cos(a),.187f*Sin(a));
            BoxF(zone,metal,p,new(.214f,.034f,.044f),.012f,Quaternion.Euler(a*Rad2Deg,0,0));
        }
        LatheF(zone,smoke,drum,front,100,(.208f,.060f),(.202f,.064f),(.187f,.062f),(.15f,.051f),(.102f,.046f),(0,.042f));
        BoxF(zone,metal,new Vector3(10.687f,3.366f,13.664f),new(.009f,.013f,.066f),.003f);
        ledger.Add($"washing machine\t1\t{cutWash+removed+oldPaneTris+oldInsideTris}\tfront aperture / 264 drum openings");
        // Replace the faceted mirror rim and reflective disk. Keep its reflection
        // renderer script and location, preserving a real camera-dependent mirror.
        zone="Bath";var rim=Find("Cottage • bathroom","Brass");var mirror=Find("Cottage • bathroom","Silver mirror");
        if(mirror.GetComponent<HomeVanityMirror>()==null||rim.sharedMesh.name!="Garden113"||mirror.sharedMesh.name!="Garden114")throw new IOException("Unexpected vanity mirror");
        var mirrorPos=mirror.GetComponent<MeshRenderer>().bounds.center;int oldMirrorTris=(int)mirror.sharedMesh.GetIndexCount(0)/3+(int)rim.sharedMesh.GetIndexCount(0)/3;
        rim.GetComponent<MeshRenderer>().enabled=false;
        LatheF(zone,brassF,rim.GetComponent<MeshRenderer>().bounds.center,front,128,(.460f,-.017f),(.482f,-.017f),(.491f,-.010f),(.495f,.002f),(.493f,.015f),(.484f,.023f),(.468f,.023f),(.460f,.015f),(.460f,-.017f));
        var newDisk=CraftFSpin(128,(0,-.009f),(.454f,-.009f),(.4605f,-.003f),(.4605f,.0085f),(.4575f,.009f),(0,.009f));
        var me=newDisk.vertices;var no=newDisk.normals;for(int i=0;i<me.Length;i++){
            me[i]=mirror.transform.InverseTransformPoint(mirrorPos+front*me[i]);
            no[i]=mirror.transform.InverseTransformDirection(front*no[i]).normalized;
        }
        newDisk.vertices=me;newDisk.normals=no;newDisk.RecalculateTangents();newDisk.RecalculateBounds();
        mirror.sharedMesh=CraftFSave(newDisk,"F-vanity-reflective-disc");
        ledger.Add($"bath mirror\t1\t{oldMirrorTris}\t{newDisk.triangles.Length/3} disc triangles + rounded rim");

        zone="Pantry";var jars=Find("Cottage • counters","Flax");var lids=Find("Cottage • counters","Wood");
        if(jars.sharedMesh.name!="Garden200"||lids.sharedMesh.name!="Garden201")throw new IOException("Unexpected canister source");
        int removedJars=(int)jars.sharedMesh.GetIndexCount(0)/3+(int)lids.sharedMesh.GetIndexCount(0)/3;
        jars.GetComponent<MeshRenderer>().enabled=false;lids.GetComponent<MeshRenderer>().enabled=false;
        for(int i=0;i<4;i++){
            var p=new Vector3(11.332f,3.4986f,21.74f+i*.22f);
            float h=.21f+i*.03f,r=.055f+(i%3)*.0028f;var ceramic=i==0?china:i==1?crock:i==2?chinaBlue:china;
            LatheF(zone,ceramic,p,identity,64,(0,0),(r*.79f,0),(r*.88f,.006f),(r*.85f,.015f),(r*.94f,.028f),(r,h*.33f),(r,h*.74f),(r*.95f,h-.019f),(r*.9f,h-.008f),(r*.93f,h),(r*.84f,h+.003f),(r*.765f,h-.004f),(r*.773f,h-.023f),(r*.77f,h*.25f),(0,h*.25f));
            RingF(zone,ceramic,p+Y*.031f,identity,r*.94f,.0019f);
            if(i%2==0)RingF(zone,chinaBlue,p+Y*(h-.029f),identity,r*.95f,.002f);
            LatheF(zone,walnut,p+Y*h,identity,64,(r*.76f,-.01f),(r*.76f,-.003f),(r*.99f,0),(r*1.02f,.007f),(r,.018f),(r*.88f,.024f),(.019f,.025f),(.017f,.030f),(.022f,.033f),(.02f,.041f),(0,.041f));
        }
        ledger.Add($"pantry canisters\t4\t{removedJars}\tseparate hollow walls / rounded lids");
        zone="Dining porcelain";
        var dish=Find("Cottage • Dining set","Kiln glaze");var teaOld=Find("Cottage • Dining set","Wood");
        if(dish.sharedMesh.name!="Garden202"||teaOld.sharedMesh.name!="Garden203")throw new IOException("Unexpected dining set");
        int oldMugs=(int)dish.sharedMesh.GetIndexCount(0)/3+(int)teaOld.sharedMesh.GetIndexCount(0)/3;
        dish.GetComponent<MeshRenderer>().enabled=false;teaOld.GetComponent<MeshRenderer>().enabled=false;
        for(int i=0;i<2;i++){
            var p=i==0?new Vector3(6.393f,3.3686f,23.378f):new Vector3(6.773f,3.3686f,23.938f);
            var mat=i==0?china:chinaBlue;
            LatheF(zone,mat,p,identity,80,(0,0),(.057f,0),(.061f,.006f),(.061f,.008f),(.071f,.011f),(.089f,.013f),(.102f,.02f),(.108f,.027f),(.109f,.030f),(.107f,.033f),(.101f,.032f),(.092f,.026f),(.073f,.019f),(.055f,.016f),(0,.016f));
            var cup=p+Y*.016f;
            LatheF(zone,mat,cup,identity,72,(0,0),(.038f,0),(.043f,.004f),(.043f,.012f),(.048f,.024f),(.054f,.052f),(.060f,.092f),(.061f,.111f),(.06f,.122f),(.055f,.124f),(.052f,.121f),(.055f,.111f),(.054f,.088f),(.047f,.051f),(.040f,.026f),(.029f,.015f),(0,.014f));
            RingF(zone,china,cup+Y*.119f,identity,.059f,.0018f,72);
            LatheF(zone,coffee,cup,identity,64,(0,.105f),(.043f,.105f),(.050f,.106f),(.053f,.108f));
            var curve=new List<Vector3>();for(int j=0;j<=32;j++){
                float a=-PI*.5f+PI*j/32;curve.Add(cup+new Vector3(.055f+.047f*Cos(a),.067f+.044f*Sin(a),0));
            }
            Add(zone,mat,CraftFPipe(curve,.0082f,12),Vector3.zero,identity);
        }
        ledger.Add($"dining table cup saucer sets\t2\t{oldMugs}\thollow cup / inner liquid / hollow handles");
        // Compact keyboard and mouse use old desk surface, while the monitor stand,
        // diary, chair, lamp and all functional anchors are preserved.
        zone="Study desktop";var keys=Find("Cottage • writing nook","Enamel");var keyboardBase=Find("Cottage • writing nook","Brushed nickel");
        int keyCut=CutWhere(keys,p=>p.x> -4.86f&&p.x< -4.30f&&p.y>3.455f&&p.y<3.49f&&p.z>22.58f&&p.z<22.75f);
        int baseCut=CutWhere(keyboardBase,p=>p.x> -4.85f&&p.x< -4.30f&&p.y>3.407f&&p.y<3.48f&&p.z>22.56f&&p.z<22.77f);
        var keyboard=new Vector3(-4.5761f,3.4326f,22.653f);
        BoxF(zone,slate,keyboard,new(.365f,.020f,.148f),.006f);
        BoxF(zone,gasket,keyboard+Y*.012f,new(.354f,.008f,.136f),.005f);
        var patterns=new Dictionary<char,string>{
            {'Q',"111101101111001"},{'W',"101101111111101"},{'E',"111100110100111"},{'R',"110101110101101"},{'T',"111010010010010"},{'Y',"101101010010010"},{'U',"101101101101111"},{'I',"111010010010111"},{'O',"111101101101111"},{'P',"110101110100100"},
            {'A',"010101111101101"},{'S',"111100111001111"},{'D',"110101101101110"},{'F',"111100110100100"},{'G',"111100101101111"},{'H',"101101111101101"},{'J',"001001001101111"},{'K',"101110100110101"},{'L',"100100100100111"},
            {'Z',"111001010100111"},{'X',"101101010101101"},{'C',"111100100100111"},{'V',"101101101101010"},{'B',"110101110101110"},{'N',"101111111111101"},{'M',"101111111101101"},
            {'1',"010110010010111"},{'2',"110001010100111"},{'3',"110001010001110"},{'4',"101101111001001"},{'5',"111100110001110"},{'6',"011100110101010"},{'7',"111001010100100"},{'8',"010101010101010"},{'9',"010101011001110"},{'0',"111101101101111"}};
        int keyCount=0;
        void Key(float x,float z,float units,Material mat,char glyph){
            var p=keyboard+new Vector3(x,.024f,z);
            float w=.0193f*units-.0020f;
            BoxF(zone,mat,p,new(w,.013f,.0168f),.0033f);
            if(patterns.TryGetValue(glyph,out string pixels)){
                var inkMat=mat==keyAccent?gasket:printed;
                for(int r=0;r<5;r++)for(int s=0;s<3;s++)if(pixels[r*3+s]=='1')
                    BoxF(zone,inkMat,p+new Vector3((s-1)*.00105f,.00655f,(2-r)*.00105f),new(.00105f,.00012f,.00105f),.00003f);
            }
            keyCount++;
        }
        string digits="1234567890";
        for(int i=0;i<13;i++)Key((i-6)*.0193f,.053f,1,i==0?keyAccent:key,i>=1&&i<=10?digits[i-1]:' ');
        string[] rowsText={"QWERTYUIOP","ASDFGHJKL","ZXCVBNM"};
        for(int row=0;row<3;row++){
            string line=rowsText[row];float shift=row*.006f;
            for(int i=0;i<line.Length;i++)Key(-.127f+shift+i*.0193f,.029f-row*.024f,1,key,line[i]);
            Key(-.151f+row*.003f,.029f-row*.024f,1.35f,keyAccent,' ');
            Key(.114f+row*.012f,.029f-row*.024f,row==2?2.1f:1.45f,keyAccent,' ');
        }
        foreach(var entry in new[]{(-.147f,1.4f),(-.112f,1.3f),(-.076f,1.2f),(.006f,5.1f),(.079f,1.1f),(.105f,1.1f),(.130f,1.1f),(.155f,1.1f)})Key(entry.Item1,-.046f,entry.Item2,keyAccent,' ');
        var mouse=keyboard+new Vector3(.265f,.004f,-.011f);
        BoxF(zone,gasket,mouse,new(.061f,.017f,.105f),.009f);
        BoxF(zone,key,mouse+Y*.014f,new(.061f,.028f,.101f),.013f);
        BoxF(zone,gasket,mouse+new Vector3(0,.028f,.018f),new(.0018f,.006f,.053f),.0008f);
        BoxF(zone,slate,mouse+new Vector3(0,.032f,.020f),new(.009f,.007f,.018f),.003f);
        var mon=Find("Cottage • writing nook","Midnight TV");var screenBounds=mon.GetComponent<MeshRenderer>().bounds;
        BoxF(zone,metal,new Vector3(screenBounds.center.x,screenBounds.min.y-.019f,screenBounds.min.z-.001f),new(.078f,.007f,.003f),.002f);
        ledger.Add($"desktop keyboard and mouse\t{keyCount} keys\t{keyCut+baseCut}\tindividual rounded keys, stamped legends");

        var coverCache=new Dictionary<Material,Material>();
        Material Cover(Material old){
            if(!coverCache.TryGetValue(old,out var c)){
                c=CraftFMat("Bookbinding "+CraftFSafe(old.name),old.color,0,.23f,old);
                c.DisableKeyword("_METALLICSPECGLOSSMAP");c.SetFloat("_Metallic",0);c.SetFloat("_Smoothness",.23f);
                coverCache[old]=c;
            }
            return c;
        }
        int booksMade=0,bookOld=0;
        void BookF(string room,Bounds b,Vector3 facing,Material old,int index){
            Quaternion q=Quaternion.LookRotation(facing,Y);float width=Abs(facing.z)>.5f?b.size.x:b.size.z;
            float fullDepth=Abs(facing.z)>.5f?b.size.z:b.size.x;
            float depth=fullDepth*(.92f+.08f*Sin(index*1.73f)*Sin(index*1.73f));
            float height=b.size.y-.003f;float w=Max(.028f,width-.0035f);float spine=Min(.018f,w*.39f);
            var cover=Cover(old);var position=b.center-Y*.001f+facing*(fullDepth-depth)*.5f;
            Vector3 P(float x,float y,float z)=>position+q*new Vector3(x,y,z);
            BoxF(room,paper,P(0,0,-.006f),new(w-.009f,height-.016f,depth-.022f),.0028f,q);
            foreach(int s in new[]{-1,1})BoxF(room,cover,P(s*(w*.5f-.0027f),0,-.003f),new(.0054f,height,depth-.004f),.0025f,q);
            BoxF(room,cover,P(0,0,depth*.5f-spine*.5f),new(w,height,spine),Min(.0065f,w*.17f),q);
            if(index%4!=0){
                float mid=height*(index%3==0?.27f:.31f);
                foreach(float y in new[]{-mid,mid}){
                    BoxF(room,brassF,P(0,y,depth*.5f+.0004f),new(w*.72f,.0042f,.0012f),.0004f,q);
                    if(index%5==0)BoxF(room,cover,P(0,y+.0065f,depth*.5f+.0014f),new(w*.92f,.007f,.003f),.0013f,q);
                }
            }
            if(index%3==0)BoxF(room,brassF,P(0,height*.035f,depth*.5f+.0004f),new(w*.51f,.009f,.0011f),.0005f,q);
            booksMade++;
        }
        var study=GameObject.Find("Cottage • study");
        var sb=study.GetComponentsInChildren<MeshFilter>().Where(f=>f.GetComponent<MeshRenderer>().enabled&&f.GetComponent<MeshRenderer>().sharedMaterial.name.StartsWith("Binding ")).ToArray();
        var studyPositions=new List<Bounds>();
        foreach(var f in sb){
            var rem=new HashSet<int>();
            foreach(var r in CraftFChunks(f,4)){
                var b=r.b;if(Abs(b.size.x-.079f)>.003f||Abs(b.size.z-.31f)>.004f||b.size.y<.215f||b.size.y>.416f||Abs(b.center.z-27.951f)>.005f)continue;
                for(int j=r.start;j<r.start+r.count;j+=3)rem.Add(j);
                BookF("Study books",b,-Z,f.GetComponent<MeshRenderer>().sharedMaterial,booksMade);studyPositions.Add(b);
            }
            if(rem.Count>0)bookOld+=Cut(f,rem);
        }
        var studyBrass=Find("Cottage • study","Brass");
        if(studyPositions.Count<45)throw new IOException("Too few matched existing study books "+studyPositions.Count);
        var brassOld=new HashSet<int>();
        var cubeGo=GameObject.CreatePrimitive(PrimitiveType.Cube);var cubeMesh=cubeGo.GetComponent<MeshFilter>().sharedMesh;UObj.DestroyImmediate(cubeGo);
        foreach(var r in PrimitiveRuns(studyBrass,cubeMesh)){
            var b=r.bounds;if(Abs(b.size.x-.065f)>.003f||Abs(b.size.y-.016f)>.002f||Abs(b.size.z-.01f)>.002f||!studyPositions.Any(t=>Abs(t.center.x-b.center.x)<.004f&&Abs(t.center.z-.157f-b.center.z)<.008f&&Abs(t.min.y+t.size.y*.78f-b.center.y)<.01f))continue;
            for(int j=r.start;j<r.start+r.length;j+=3)brassOld.Add(j);
        }
        if(brassOld.Count>0)bookOld+=Cut(studyBrass,brassOld);
        // Match the other batched book cases to their original spine trim: this
        // identifies the direction each book faces without changing shelf layouts.
        var library=GameObject.Find("Studio • house in use");
        var band=Find("Studio • house in use","Cedar Library Brass");
        var bands=CraftFChunks(band,8).Where(r=>r.b.size.y>.006f&&r.b.size.y<.012f&&Min(r.b.size.x,r.b.size.z)<.007f&&Max(r.b.size.x,r.b.size.z)>.027f&&Max(r.b.size.x,r.b.size.z)<.095f).ToArray();
        var used=new HashSet<int>();int libraryCount=0;
        foreach(var f in library.GetComponentsInChildren<MeshFilter>().Where(f=>f.name.StartsWith("Cedar Library ")&&f!=band&&f.GetComponent<MeshRenderer>().enabled)){
            var rem=new HashSet<int>();
            foreach(var r in CraftFChunks(f,8)){
                var b=r.b;float shortSide=Min(b.size.x,b.size.z),longSide=Max(b.size.x,b.size.z);
                if(shortSide<.036f||shortSide>.108f||Abs(longSide-.239f)>.004f||b.size.y<.208f||b.size.y>.38f)continue;
                bool longZ=b.size.z>b.size.x;
                var match=bands.Where(x=>!used.Contains(x.start)&&Abs(x.b.center.y-(b.min.y+b.size.y*.78f))<.006f&&Abs(longZ?x.b.center.x-b.center.x:x.b.center.z-b.center.z)<.006f&&Abs(Abs(longZ?x.b.center.z-b.center.z:x.b.center.x-b.center.x)-.121f)<.006f).OrderBy(x=>Vector3.Distance(b.center,x.b.center)).FirstOrDefault();
                if(match.count==0)continue;
                var facing=longZ?Z*Sign(match.b.center.z-b.center.z):X*Sign(match.b.center.x-b.center.x);
                for(int j=r.start;j<r.start+r.count;j+=3)rem.Add(j);
                used.Add(match.start);BookF("Library books",b,facing,f.GetComponent<MeshRenderer>().sharedMaterial,booksMade);libraryCount++;
            }
            if(rem.Count>0)bookOld+=Cut(f,rem);
        }
        if(libraryCount<25)throw new IOException("Too few registered library books "+libraryCount+" matching bands "+bands.Length);
        var allBandCuts=new HashSet<int>();foreach(var r in bands.Where(r=>used.Contains(r.start)))for(int j=r.start;j<r.start+r.count;j+=3)allBandCuts.Add(j);
        if(allBandCuts.Count>0)bookOld+=Cut(band,allBandCuts);
        ledger.Add($"constructed books\t{booksMade}\t{bookOld}\tstudy {studyPositions.Count} + other libraries {libraryCount}");
        // Group geometry by local feature and material so detail doesn't require
        // hundreds of independent rendering objects.
        int made=0,triangleTotal=0;
        foreach(var pair in bins){
            string name="F "+CraftFSafe(pair.Key.Item1)+" "+CraftFSafe(pair.Key.Item2.name);
            var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            mesh.CombineMeshes(pair.Value.ToArray(),true,true);int count=(int)mesh.GetIndexCount(0)/3;triangleTotal+=count;
            foreach(var c in pair.Value)UObj.DestroyImmediate(c.mesh);
            var go=new GameObject(name){layer=13};go.transform.SetParent(parent,false);
            go.AddComponent<MeshFilter>().sharedMesh=CraftFSave(mesh,name);
            var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=pair.Key.Item2;
            if(pair.Key.Item2==smoke)renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            made++;
        }
        ledger.Add($"combined mesh groups\t{made}\t0\t{triangleTotal}");
        ledger.Add($"door sweep 33 steps\t1\t0\tmax penetration {chosenDepth:F5} metres");
        File.WriteAllLines(Path.Combine(dir,"F-MeshLedger.tsv"),ledger);
        InteriorCollisionAudit(dir,"After");
        var zones=File.ReadAllLines(Path.Combine(dir,"After-Paths.tsv"));
        if(zones.Count(x=>x.EndsWith("False")&&!x.StartsWith("kitchen"))>0)throw new IOException("Existing route lost");
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene))throw new IOException("Could not save reviewed estate");
        Debug.Log($"INTERIOR_CRAFT_F saved scene books={booksMade} groups={made} triangles={triangleTotal} door={chosenDepth:F5}");
    }
}
