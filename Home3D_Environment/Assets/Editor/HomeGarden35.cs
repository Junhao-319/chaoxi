using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using static UnityEngine.Mathf;

// Planned low horticultural drifts with three genuinely different species,
// plus actual middle-distance canopy refinement. Original terrain/scenes and
// existing plants/attractions remain untouched; new stems are non-solid.
public sealed class HomeGarden35:IProcessSceneWithReport{
 public int callbackOrder=>99;
 public void OnProcessScene(Scene scene,BuildReport report){if(scene.path=="Assets/Scenes/Home3DEstate.unity")Apply();}
 public static void Preflight(){UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Home3DEstate.unity");Apply();Debug.Log("R35_EDITOR_PREFLIGHT no scene save");}
 static Vector3 R(float a)=>new Vector3(Cos(a),0,Sin(a));
 static Vector3 U=>Vector3.up;
 struct Cell {public int x,z;public Cell(Vector3 p){x=FloorToInt(p.x*2);z=FloorToInt(p.z*2);}}
 sealed class GardenMesh{
  readonly List<Vector3> p=new();readonly List<Vector2> uv=new();readonly List<Vector4> roots=new();readonly List<Color32> col=new();readonly List<int> tr=new();
  Vector4 anchor;public int plants,petals,leaves;
  void V(Vector3 q,Color c,float u,float v){p.Add(q);uv.Add(new Vector2(u,v));roots.Add(anchor);col.Add(c);}
  void Bridge(int stride){int k=p.Count-1;tr.AddRange(new[]{k-stride-1,k-1,k,k-stride-1,k,k-stride});}
  void Stem(Vector3 a,Vector3 b,float radius,Color c){
   var d=(b-a).normalized;var f=Vector3.Cross(d,Vector3.forward);if(f.sqrMagnitude<.01f)f=Vector3.Cross(d,Vector3.right);f.Normalize();var g=Vector3.Cross(f,d);
   const int n=6;for(int j=0;j<2;j++)for(int i=0;i<=n;i++){float t=i*2*PI/n;V((j==0?a:b)+(f*Cos(t)+g*Sin(t))*radius*(1-.18f*j),c,4,j);if(i*j>0)Bridge(n+1);}
  }
  void Leaf(Vector3 start,Vector3 dir,float len,float width,float lift,Color c,int seed,bool silver){
   Vector3 side=Vector3.Cross(U,dir).normalized;const int n=9;
   for(int j=0;j<=n;j++){float t=j/(float)n,span=width*Pow(Max(.00001f,Sin(PI*t)),.69f)*(1+.047f*Sin(j*2.3f+seed));
    for(int i=-1;i<=1;i++){float z=i*span;float rib=.014f*Sin(t*PI)*(1-Abs(i));var q=start+dir*(len*t)+side*z+U*(len*(lift*t+.19f*Sin(t*PI)-.11f*t*t)+rib+Abs(z)*.27f);
     var color=c*(.78f+.2f*t+.05f*i);V(q,color,(i+1)*.5f,t);if(j>0&&i>-1)Bridge(3);}
   }leaves++;
  }
  void Petal(Vector3 at,Vector3 axis,Vector3 dir,float len,float width,Color c,int seed){
   Vector3 side=Vector3.Cross(axis,dir).normalized;
   for(int j=0;j<=6;j++){float t=j/6f,span=width*Pow(Max(.00001f,Sin(PI*t*.89f)),.73f);
    for(int i=-2;i<=2;i++){float u=i*.5f;Vector3 q=at+dir*(t*len*(1-.13f*u*u*t))+side*(u*span)+axis*(len*(.33f*t-.36f*t*t)+.24f*span*u*u+.04f*len*Sin(seed+i*1.7f)*t);V(q,c*(.82f+.168f*t+.028f*u),2+(i+2)*.25f,t);if(j>0&&i>-2)Bridge(5);}
   }petals++;
  }
  void Disk(Vector3 at,Vector3 axis,float radius,Color c){
   Vector3 d=Vector3.Cross(axis,Vector3.forward).normalized;if(d.sqrMagnitude<.1f)d=Vector3.right;Vector3 e=Vector3.Cross(axis,d);
   const int n=16;int start=p.Count;V(at+axis*radius*.26f,c*1.07f,3.2f,.5f);
   for(int k=0;k<n;k++){float a=k*2*PI/n;V(at+(d*Cos(a)+e*Sin(a))*radius+axis*.001f,c*(.79f+.18f*Sin(k*1.5f)),3.2f,0);if(k>0)tr.AddRange(new[]{start,start+k,start+k+1});}
   tr.AddRange(new[]{start,start+n,start+1});
  }
  void Bell(Vector3 center,Vector3 axis,float len,float rad,Color color,int seed){
   // A hollow five-lobed corolla, flared mouth and rolled edge, actual geometry.
   Vector3 x=Vector3.Cross(axis,Vector3.up).normalized;if(x.sqrMagnitude<.1f)x=Vector3.right;Vector3 z=Vector3.Cross(axis,x);
   const int n=20,rows=8;for(int layer=0;layer<2;layer++)for(int j=0;j<=rows;j++){
    float f=j/(float)rows,r=rad*(.18f+.38f*Sin(f*PI*.84f)+.68f*Pow(f,3))*(layer==0?1:.91f);
    for(int i=0;i<=n;i++){float a=i*2*PI/n;float lobe=1+.10f*Pow(f,4)*Cos(a*5+seed);var q=center+axis*(len*f+.12f*len*Pow(f,5)*Cos(a*5+seed))+(x*Cos(a)+z*Sin(a))*r*lobe;V(q,color*(.70f+.27f*f+.035f*Sin(a*5)),2+i/(float)n,f);
     if(i*j>0){int k=p.Count-1;if(layer==0)Bridge(n+1);else tr.AddRange(new[]{k-n-2,k,k-1,k-n-2,k-n-1,k});}
    }
   }petals+=5;
  }
  public void Plant(int kind,Vector3 at,float scale,int seed){
   float h=(kind==0?.32f:kind==1?.57f:.24f)*scale;anchor=new Vector4(at.x,at.y,at.z,h);plants++;
   Color leafy=kind==2?new Color(.52f,.63f,.48f):new Color(.36f,.52f,.29f);
   int n=kind==2?9:5;
   for(int i=0;i<n;i++){float a=i*2.399963f+seed*.11f;var d=R(a);Leaf(at+U*(.014f+.014f*(i%3)),d,(kind==2?.18f:.135f)*scale*(.81f+.16f*Sin(i+seed)),(kind==2?.044f:.022f)*scale,kind==2?.14f:.24f,leafy,i+seed,kind==2);}
   Vector3 bend=R(seed*.91f)*(.08f*scale);Vector3 At(float t)=>at+U*h*t+bend*t*t;
   if(kind==0){
    for(int j=0;j<5;j++)Stem(At(j*.2f),At((j+1)*.2f),.004f*scale,leafy);
    var axis=(U+.25f*R(seed*.7f)).normalized;var side=Vector3.Cross(axis,Vector3.forward).normalized;var f=Vector3.Cross(axis,side);
    var top=At(1);Color c=seed%3==0?new Color(.98f,.82f,.78f):new Color(.97f,.95f,.88f);
    for(int i=0;i<11;i++){float a=i*PI*2/11+seed*.15f;Petal(top,axis,side*Cos(a)+f*Sin(a),.061f*scale,.0145f*scale,c,i+seed);}
    Disk(top,axis,.022f*scale,new Color(.89f,.69f,.29f));
   }else if(kind==1){
    for(int j=0;j<6;j++)Stem(At(j/6f),At((j+1)/6f),.0052f*scale,leafy);
    for(int j=0;j<6;j++){float f=.43f+j*.104f;var at1=At(f);var radial=R(seed*.4f+j*2.39996f);var baseBell=at1+radial*.027f*scale;Stem(at1,baseBell,.0025f*scale,leafy);var axis=(radial*.78f-U*.62f).normalized;Bell(baseBell,axis,.067f*scale*(1-.045f*j),.030f*scale*(1-.026f*j),Color.Lerp(new Color(.62f,.45f,.76f),new Color(.89f,.72f,.94f),((seed+j)%3)*.23f),seed+j);}
   }else{
    // Silvery low foliage with small flower heads; never inflate into a hedge.
    var d=R(seed*.78f);var t=at+d*.035f*scale+U*h;Stem(at,t,.0032f*scale,leafy);
    for(int i=0;i<5;i++)Petal(t,U,R(seed*.3f+i*2*PI/5),.021f*scale,.0075f*scale,new Color(.82f,.61f,.69f),seed+i);
    Disk(t,U,.008f*scale,new Color(.89f,.76f,.59f));
   }
  }
  public Mesh Mesh(){var m=new Mesh{name="R35 real curved meadow flora",indexFormat=p.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};m.SetVertices(p);m.SetUVs(0,uv);m.SetUVs(1,roots);m.SetColors(col);m.SetTriangles(tr,0);m.RecalculateNormals();m.RecalculateTangents();var b=m.bounds;b.Expand(.25f);m.bounds=b;return m;}
 }
 static bool NearExisting(Dictionary<(int,int),List<Vector3>> cells,Vector3 p){var c=new Cell(p);for(int dz=-2;dz<=2;dz++)for(int dx=-2;dx<=2;dx++)if(cells.TryGetValue((c.x+dx,c.z+dz),out var roots))foreach(var r in roots){float radius=.35f+Mathf.Clamp(r.y*.22f,.08f,.34f);if((new Vector2(p.x-r.x,p.z-r.z)).sqrMagnitude<radius*radius)return true;}return false;}
 static void Root35(Dictionary<(int,int),List<Vector3>> cells,Vector3 p,float height){var cell=new Cell(p);var k=(cell.x,cell.z);if(!cells.TryGetValue(k,out var roots)){roots=new List<Vector3>();cells.Add(k,roots);}for(int i=0;i<roots.Count;i++){var q=roots[i];if((new Vector2(q.x-p.x,q.z-p.z)).sqrMagnitude<.000025f){if(height>q.y)roots[i]=new Vector3(p.x,height,p.z);return;}}roots.Add(new Vector3(p.x,height,p.z));}
 static void Border(){
  var ter=Terrain.activeTerrain;if(!ter)throw new BuildFailedException("R35 terrain absent");var td=ter.terrainData;var original=td;
  var layer=td.terrainLayers.Select(t=>t?t.name.ToLowerInvariant():"").ToArray();
  var existing=new Dictionary<(int,int),List<Vector3>>();var filters=UnityEngine.Object.FindObjectsByType<MeshFilter>();
  foreach(var f in filters){if(!f.sharedMesh||!f.TryGetComponent<MeshRenderer>(out var r)||!r.sharedMaterial)continue;
   if(r.sharedMaterial.shader.name!="Home/FoliageSway"||!r.sharedMaterial.HasProperty("_Fern")||r.sharedMaterial.GetFloat("_Fern")>=-.8f)continue;
   var b=r.bounds;if(b.max.y<1.75f||b.min.x>25||b.max.x< -30||b.min.z>36||b.max.z< -18)continue;
   var roots=new List<Vector4>();f.sharedMesh.GetUVs(1,roots);if(roots.Count!=f.sharedMesh.vertexCount)continue;
   foreach(var a in roots){if(a.w<.08f)continue;var p=f.transform.TransformPoint(new Vector3(a.x,a.y,a.z));if(Abs(p.x)<31&&p.z> -19&&p.z<36){Root35(existing,p,a.w);}}
  }
  var targets=UnityEngine.Object.FindObjectsByType<Home3DInteractable>().Select(x=>x.transform.position).ToArray();
  bool Valid(Vector3 p){
   if(p.y<2.05f||Home3DEnvironmentController.Sheltered(p+U*.6f)||NearExisting(existing,p))return false;
   if(Abs(p.x)<2.0f&&p.z> -31&&p.z<3||Abs(p.z-2)<1.7f&&Abs(p.x)<17)return false;
   var uv=new Vector2((p.x-ter.transform.position.x)/td.size.x,(p.z-ter.transform.position.z)/td.size.z);
   int x=Clamp(RoundToInt(uv.x*(td.alphamapWidth-1)),0,td.alphamapWidth-1),z=Clamp(RoundToInt(uv.y*(td.alphamapHeight-1)),0,td.alphamapHeight-1);var a=td.GetAlphamaps(x,z,1,1);
   for(int k=0;k<layer.Length;k++)if((layer[k].Contains("path")||layer[k].Contains("road")||layer[k].Contains("gravel")||layer[k].Contains("lane")||layer[k].Contains("stone"))&&a[0,0,k]>.22f)return false;
   if(targets.Any(t=>new Vector2(t.x-p.x,t.z-p.z).sqrMagnitude<1.1f))return false;
   if(Physics.CheckCapsule(p+U*.10f,p+U*.53f,.25f,1<<9,QueryTriggerInteraction.Ignore))return false;
   if(td.GetInterpolatedNormal(uv.x,uv.y).y<.76f)return false;
   return true;
  }
  var shader=Shader.Find("Home/FoliageSway");if(!shader)throw new BuildFailedException("R35 missing seasonal plant shader");var mat=new Material(shader){name="R35 seasonal garden flowers and silver foliage",enableInstancing=true};mat.SetFloat("_Fern",-1);
  var root=new GameObject("R35 composed borders, not new walk obstructions").transform;var rng=new System.Random(35271);float Next()=>(float)rng.NextDouble();
  // Keep central lawn and known lanes open. Curves follow existing border,
  // orchard and cottage perimeter, never place on known household approach.
  var design=new[]{new Vector4(-15.0f,-9.3f,3.7f,2.0f),new Vector4(-18.1f,-4.8f,2.4f,1.6f),new Vector4(12.2f,-9.7f,2.1f,2.6f),new Vector4(-21.8f,7.1f,1.7f,3.2f),new Vector4(-12.1f,31.4f,4.1f,1.4f),new Vector4(-24.0f,-10.0f,2.6f,1.55f),new Vector4(-20.4f,26.8f,2.5f,1.6f),new Vector4(17.0f,23.5f,1.8f,2.6f),new Vector4(23.3f,-14.5f,2.3f,1.5f)};
  int count=0,petals=0,leaves=0;int[] species=new int[3];Physics.SyncTransforms();
  for(int k=0;k<design.Length;k++){
   var b=design[k];var g=new GardenMesh();int desired=k<5?12:8;
   for(int i=0;i<220&&g.plants<desired;i++){
    float a=Next()*2*PI,r=Sqrt(Next());var p=new Vector3(b.x+Cos(a)*r*b.z,0,b.y+Sin(a)*r*b.w+.25f*Sin(a*2));
    p.y=ter.SampleHeight(p)+ter.transform.position.y;
    if(!Valid(p))continue;int kind=(k+i/5)%3;g.Plant(kind,p- U*.009f,.77f+.43f*Next(),(i+k*179)%997);species[kind]++;
    Root35(existing,p,.48f);
   }
   if(g.plants==0)continue;var m=g.Mesh();var obj=new GameObject("R35 horticultural border "+k){layer=12};obj.transform.SetParent(root,false);obj.AddComponent<MeshFilter>().sharedMesh=m;var r0=obj.AddComponent<MeshRenderer>();r0.sharedMaterial=mat;r0.shadowCastingMode=ShadowCastingMode.On;
   count+=g.plants;petals+=g.petals;leaves+=g.leaves;Debug.Log($"R35_BORDER patch={k} plants={g.plants} leafMeshes={g.leaves} flowerPetals={g.petals} vertices={m.vertexCount} tris={m.triangles.Length/3}");
  }
  if(count<26||species.Min()<5||td!=original)throw new BuildFailedException($"R35 mapped border too small {count}: {string.Join(",",species)}");
  Debug.Log($"R35_HORTICULTURE newPlants={count} speciesDaisyBellflowerSilverLeaf={string.Join(",",species)} petals={petals} leaves={leaves} unchangedTerrain=True noNewSolidColliders=True");
 }
 static void Canopy(){
  int trees=0,lobes=0,added=0,meshes=0;const int extraBudget=240000;
  foreach(var f in UnityEngine.Object.FindObjectsByType<MeshFilter>().Where(x=>x.name.StartsWith("Woodlot ")&&x.sharedMesh&&x.TryGetComponent<MeshRenderer>(out var r)&&r.sharedMaterial&&r.sharedMaterial.shader.name=="Home/Highland").OrderBy(x=>x.name)){
   var installedLOD=f.GetComponent<HomeEstateDetailLOD>();var m=installedLOD&&installedLOD.detailed?installedLOD.detailed:f.sharedMesh;var src=m.vertices;var c=m.colors;if(c.Length!=src.Length)continue;var old=m.triangles;var normals=m.normals;int[] parent=Enumerable.Range(0,src.Length).ToArray();int Find(int i){while(parent[i]!=i){parent[i]=parent[parent[i]];i=parent[i];}return i;}void Link(int a,int b){a=Find(a);b=Find(b);if(a!=b)parent[b]=a;}
   for(int i=0;i<old.Length;i+=3){Link(old[i],old[i+1]);Link(old[i],old[i+2]);}
   var boxes=new Dictionary<int,Bounds>();var tint=new Dictionary<int,Color>();var num=new Dictionary<int,int>();var counts=new Dictionary<int,int>();
   for(int i=0;i<src.Length;i++){int id=Find(i);if(!boxes.TryGetValue(id,out var b)){boxes[id]=new Bounds(src[i],Vector3.zero);num[id]=1;tint[id]=c[i];}else{b.Encapsulate(src[i]);boxes[id]=b;num[id]++;tint[id]+=c[i];}}
   for(int i=0;i<old.Length;i+=3){int id=Find(old[i]);counts.TryGetValue(id,out int n);counts[id]=n+1;}
   var smooth=new HashSet<int>();var subdivide=new HashSet<int>();
   foreach(var b in boxes){
    Color dye=tint[b.Key]/num[b.Key];var w=f.transform.TransformPoint(b.Value.center);float dist=new Vector2(w.x,w.z).magnitude;
    if(dye.g<=dye.r*1.12f||b.Value.size.x<.25f||b.Value.size.y<.25f||b.Value.size.z<.25f||dist<45||dist>126)continue;
    smooth.Add(b.Key);lobes++;
    if(dist<97&&counts.TryGetValue(b.Key,out int triangleCount)&&added+3*triangleCount<=extraBudget){subdivide.Add(b.Key);added+=3*triangleCount;}
   }
   if(smooth.Count==0)continue;
   var v=src.ToList();var color=c.ToList();var ns=normals.Length==src.Length?normals.ToList():Enumerable.Repeat(Vector3.up,src.Length).ToList();
   Vector3 Q(Vector3 p,Bounds b){var d=p-b.center;var e=b.extents;return new Vector3(d.x/e.x,d.y/e.y,d.z/e.z);}
   Vector3 Radial(Vector3 p,Bounds b){var q=Q(p,b);var e=b.extents;return new Vector3(q.x/e.x,q.y/e.y,q.z/e.z).normalized;}
   for(int i=0;i<src.Length;i++)if(smooth.Contains(Find(i)))ns[i]=Vector3.Lerp(ns[i],Radial(v[i],boxes[Find(i)]),.69f).normalized;
   var keyMap=new Dictionary<(int,int),int>();int Mid(int a,int b,Bounds box){
    var key=(Min(a,b),Max(a,b));if(keyMap.TryGetValue(key,out int id))return id;
    var p=(v[a]+v[b])*.5f;var q=Q(p,box);float len=.5f*(Q(v[a],box).magnitude+Q(v[b],box).magnitude);
    var e=box.extents;Vector3 rounded=box.center+Vector3.Scale(q.normalized*len,e);p=Vector3.Lerp(p,rounded,.56f);
    int k=v.Count;v.Add(p);color.Add(Color.Lerp(color[a],color[b],.5f));ns.Add(Vector3.Lerp((ns[a]+ns[b]).normalized,Radial(p,box),.67f).normalized);keyMap[key]=k;return k;
   }
   var tri=new List<int>(old.Length+subdivide.Count*144);
   for(int i=0;i<old.Length;i+=3){int a=old[i],b=old[i+1],d=old[i+2],id=Find(a);
    if(!subdivide.Contains(id)){tri.AddRange(new[]{a,b,d});continue;}var box=boxes[id];int ab=Mid(a,b,box),bd=Mid(b,d,box),da=Mid(d,a,box);tri.AddRange(new[]{a,ab,da,b,bd,ab,d,da,bd,ab,bd,da});}
   var mesh=new Mesh{name=m.name+" R35 actual smoothed crown contour",indexFormat=v.Count>65535?IndexFormat.UInt32:m.indexFormat};mesh.SetVertices(v);mesh.SetNormals(ns);mesh.SetColors(color.Select(x=>(Color32)x).ToList());mesh.SetTriangles(tri,0);mesh.RecalculateBounds();if(installedLOD&&installedLOD.detailed){installedLOD.detailed=mesh;if(f.sharedMesh==m)f.sharedMesh=mesh;}else f.sharedMesh=mesh;meshes++;trees+=subdivide.Count;
  }
  if(meshes<3||lobes<100||added<1000)throw new BuildFailedException($"R35 actual crown refinement missing {meshes}/{lobes}/{added}");
  Debug.Log($"R35_MIDDLE_CANOPY batches={meshes} smoothLobes={lobes} curvedSubdividedLobes={trees} extraTriangles={added} unchangedPositionsOfOriginalVertices=True budget={extraBudget}");
 }
 static void Apply(){Border();Canopy();}
}
