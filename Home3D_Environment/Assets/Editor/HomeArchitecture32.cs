using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine.Rendering;

// Repair genuinely coincident opaque shell triangles in the transient player scene.
// Prefer timber/wainscot over the coplanar plaster substrate, preserving the exact
// union, original coordinates, materials, UVs and collision/portal dimensions.
public sealed class HomeArchitecture32:IProcessSceneWithReport{
 public int callbackOrder=>97;
 const float PlaneTol=.000065f,MinFace=.00030f,MinOverlap=.00006f,PolyEps=.00000001f;
 sealed class Source{
  public MeshFilter f;public Mesh m;public Vector3[] world;public string[] mats;public int type,id;
  public int[][] tris;public Dictionary<(int,int),List<List<Vector2>>> cuts=new();
 }
 sealed class Face{
  public Source src;public int sub,index,axis,sign,priority;public float plane;public Vector2 a,b,c,lo,hi;
  public List<Vector2> Triangle()=>new List<Vector2>{a,b,c};
  public float Area=>Mathf.Abs(Cross(b-a,c-a))*.5f;
 }
 static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
 static Vector2 Proj(Vector3 v,int axis)=>axis==0?new Vector2(v.z,v.y):axis==1?new Vector2(v.x,v.z):new Vector2(v.x,v.y);
 static float Area(List<Vector2> p){float a=0;for(int j=1;j+1<p.Count;j++)a+=Cross(p[j]-p[0],p[j+1]-p[0]);return Mathf.Abs(a)*.5f;}
 static bool Touch(Face a,Face b)=>a.hi.x>b.lo.x&&b.hi.x>a.lo.x&&a.hi.y>b.lo.y&&b.hi.y>a.lo.y;
 static int Rank(string s)=>s switch{
  "Blue slate"=>7,"Sawn beams"=>6,"Honey oak"=>6,"Pale sage"=>5,"Sea salt panelling"=>5,
  "Faded milk paint"=>4,"Ceiling milk"=>4,"Ivory plaster"=>3,"Warm chalk"=>3,"Exterior render"=>3,_=>0};
 static void Split(List<Vector2> poly,Vector2 start,Vector2 dir,float sign,out List<Vector2> inside,out List<Vector2> outside){
  inside=new List<Vector2>();outside=new List<Vector2>();
  for(int i=0;i<poly.Count;i++){
   var a=poly[i];var b=poly[(i+1)%poly.Count];float u=Cross(dir,a-start)*sign,v=Cross(dir,b-start)*sign;
   bool ia=u>=0,ib=v>=0;
   if(ia)inside.Add(a);else outside.Add(a);
   if(ia!=ib&&Mathf.Abs(u-v)>1e-12f){var q=Vector2.LerpUnclamped(a,b,u/(u-v));inside.Add(q);outside.Add(q);}
  }
 }
 static float Intersection(List<Vector2> subject,Face b){
  var current=subject;var v=new[]{b.a,b.b,b.c};float sign=Mathf.Sign(Cross(v[1]-v[0],v[2]-v[0]));
  for(int i=0;i<3;i++){Split(current,v[i],v[(i+1)%3]-v[i],sign,out current,out var _);if(current.Count<3)return 0;}
  return Area(current);
 }
 static void Difference(List<Vector2> subject,Face b,List<List<Vector2>> output){
  var cur=subject;var v=new[]{b.a,b.b,b.c};float sign=Mathf.Sign(Cross(v[1]-v[0],v[2]-v[0]));
  if(Intersection(subject,b)<PolyEps){output.Add(subject);return;}
  for(int i=0;i<3&&cur.Count>=3;i++){
   Split(cur,v[i],v[(i+1)%3]-v[i],sign,out cur,out var outside);
   if(outside.Count>=3&&Area(outside)>PolyEps)output.Add(outside);
  }
 }
 static List<Source> Sources(){
  var home=GameObject.Find("Cedar cottage");if(!home)throw new BuildFailedException("R32 missing cottage");
  var sources=new List<Source>();
  foreach(Transform group in home.transform){
   int type=group.name=="Lift roof"?2:group.name.StartsWith("Her home")&&group.name.Contains("cedar and ivory")?1:0;
   if(type==0)continue;
   foreach(var f in group.GetComponentsInChildren<MeshFilter>(true)){
    // Only known fixed shell meshes. Exclude moving doors, window glass, imported
    // furniture, external garden, and any other unknown mesh/material family.
    if(f.transform.parent!=group||!f.sharedMesh||!f.sharedMesh.isReadable||!f.TryGetComponent<MeshRenderer>(out var r))continue;
    var m=f.sharedMesh;var mats=r.sharedMaterials.Select(x=>x?x.name:"").ToArray();if(!mats.Any(x=>Rank(x)>0)||mats.Length!=m.subMeshCount)continue;
    if(!new[]{"Wood","Ivory","Limewash","Sea salt panelling","Plaster","Roof"}.Contains(f.name))continue;
    if(m.blendShapeCount!=0||m.bindposes.Length!=0||m.subMeshCount==0)throw new BuildFailedException("Unexpected animated shell");
    var world=m.vertices.Select(f.transform.TransformPoint).ToArray();
    int[][] t=Enumerable.Range(0,m.subMeshCount).Select(j=>m.GetTriangles(j)).ToArray();
    sources.Add(new Source{f=f,m=m,world=world,mats=mats,type=type,id=sources.Count,tris=t});
   }
  }
  return sources;
 }
 static List<Face> Faces(List<Source> sources){
  var result=new List<Face>();
  foreach(var s in sources){for(int sub=0;sub<s.tris.Length;sub++){int rank=Rank(s.mats[sub]);if(rank==0)continue;var t=s.tris[sub];
   for(int j=0;j+2<t.Length;j+=3){Vector3 a=s.world[t[j]],b=s.world[t[j+1]],c=s.world[t[j+2]],d=Vector3.Cross(b-a,c-a);float len=d.magnitude;
    if(len*.5f<MinFace)continue;
    int ax=Mathf.Abs(d.x)>Mathf.Abs(d.y)?(Mathf.Abs(d.x)>Mathf.Abs(d.z)?0:2):(Mathf.Abs(d.y)>Mathf.Abs(d.z)?1:2);
    if(Mathf.Abs(d[ax])/len<.999999f||Mathf.Abs(a[ax]-b[ax])>PlaneTol||Mathf.Abs(a[ax]-c[ax])>PlaneTol)continue;
    var pa=Proj(a,ax);var pb=Proj(b,ax);var pc=Proj(c,ax);result.Add(new Face{src=s,sub=sub,index=j/3,axis=ax,sign=d[ax]>0?1:-1,priority=rank,plane=(a[ax]+b[ax]+c[ax])/3,a=pa,b=pb,c=pc,lo=Vector2.Min(pa,Vector2.Min(pb,pc)),hi=Vector2.Max(pa,Vector2.Max(pb,pc))});
   }}}
  return result;
 }
 static IEnumerable<List<Face>> Groups(List<Face> faces){
  foreach(var bucket in faces.GroupBy(x=>(x.src.type,x.axis,x.sign))){
   var list=bucket.OrderBy(x=>x.plane).ToArray();for(int i=0;i<list.Length;){int j=i+1;while(j<list.Length&&list[j].plane-list[i].plane<=PlaneTol)j++;
    if(j-i>1)yield return list.Skip(i).Take(j-i).OrderByDescending(x=>x.priority).ThenBy(x=>x.src.id).ThenBy(x=>x.sub).ThenBy(x=>x.index).ToList();i=j;}
  }
 }
 static (int,float) PairArea(List<Face> faces){int count=0;float area=0;
  foreach(var g in Groups(faces))for(int i=0;i<g.Count;i++)for(int j=0;j<i;j++){var a=g[i];var b=g[j];if(!Touch(a,b))continue;float ov=Intersection(a.Triangle(),b);if(ov>=MinOverlap){count++;area+=ov;}}
  return (count,area);
 }
 static void Rebuild(Source s,Dictionary<(int,int),Face> ids,ref int added,ref int removed,ref int split){
  if(s.cuts.Count==0)return;
  var m=s.m;var old=m.vertexCount;var v=m.vertices.ToList();var normal=m.normals.ToList();var tangent=m.tangents.ToList();var colors=m.colors.ToList();
  bool hasN=normal.Count==old,hasT=tangent.Count==old,hasC=colors.Count==old;
  var channels=new List<Vector4>[8];int[] dims=new int[8];for(int k=0;k<8;k++){channels[k]=new List<Vector4>();m.GetUVs(k,channels[k]);dims[k]=channels[k].Count==old?m.GetVertexAttributeDimension((VertexAttribute)((int)VertexAttribute.TexCoord0+k)):0;}
  var outTris=new List<int>[s.tris.Length];for(int sub=0;sub<s.tris.Length;sub++){var t=s.tris[sub];var result=outTris[sub]=new List<int>(t.Length);
   for(int j=0;j<t.Length;j+=3){var key=(sub,j/3);int ia=t[j],ib=t[j+1],ic=t[j+2];if(!s.cuts.TryGetValue(key,out var polygons)){result.AddRange(new[]{ia,ib,ic});continue;}
    Face f=ids[key];float cross=Cross(f.b-f.a,f.c-f.a);
    int Vert(Vector2 p){
     if((p-f.a).sqrMagnitude<1e-12f)return ia;if((p-f.b).sqrMagnitude<1e-12f)return ib;if((p-f.c).sqrMagnitude<1e-12f)return ic;
     float beta=Cross(p-f.a,f.c-f.a)/cross,gamma=Cross(f.b-f.a,p-f.a)/cross,alpha=1-beta-gamma;int id=v.Count;
     v.Add(v[ia]*alpha+v[ib]*beta+v[ic]*gamma);if(hasN)normal.Add((normal[ia]*alpha+normal[ib]*beta+normal[ic]*gamma).normalized);
     if(hasT){var tt=tangent[ia]*alpha+tangent[ib]*beta+tangent[ic]*gamma;var xyz=new Vector3(tt.x,tt.y,tt.z).normalized;tangent.Add(new Vector4(xyz.x,xyz.y,xyz.z,Mathf.Sign(tt.w)));}
     if(hasC)colors.Add(colors[ia]*alpha+colors[ib]*beta+colors[ic]*gamma);
     for(int k=0;k<8;k++)if(dims[k]>0){var q=channels[k];q.Add(q[ia]*alpha+q[ib]*beta+q[ic]*gamma);}return id;
    }
    if(polygons.Count==0){removed++;continue;}split++;
    foreach(var poly in polygons){if(poly.Count<3)continue;int a=Vert(poly[0]);for(int k=1;k+1<poly.Count;k++){
      if(Mathf.Abs(Cross(poly[k]-poly[0],poly[k+1]-poly[0]))*.5f<PolyEps)continue;
      int b=Vert(poly[k]),c=Vert(poly[k+1]);if(a!=b&&b!=c&&a!=c){if((Cross(poly[k]-poly[0],poly[k+1]-poly[0])>0)==(cross>0))result.AddRange(new[]{a,b,c});else result.AddRange(new[]{a,c,b});added++;}
    }}
   }
  }
  var mesh=new Mesh{name=m.name+" exact shell union 32",indexFormat=v.Count>65535?IndexFormat.UInt32:m.indexFormat};mesh.SetVertices(v);
  if(hasN)mesh.SetNormals(normal);if(hasT)mesh.SetTangents(tangent);if(hasC)mesh.SetColors(colors);
  for(int k=0;k<8;k++){var ch=channels[k];if(dims[k]==2)mesh.SetUVs(k,ch.Select(x=>new Vector2(x.x,x.y)).ToList());else if(dims[k]==3)mesh.SetUVs(k,ch.Select(x=>new Vector3(x.x,x.y,x.z)).ToList());else if(dims[k]==4)mesh.SetUVs(k,ch);else if(dims[k]!=0)throw new BuildFailedException("Unexpected shell UV dimension");}
  mesh.subMeshCount=outTris.Length;for(int k=0;k<outTris.Length;k++)mesh.SetTriangles(outTris[k],k,false);mesh.bounds=m.bounds;s.f.sharedMesh=mesh;
  Debug.Log($"ARCH32_MESH {s.type} {s.f.name} {old}->{v.Count} vertices tris={s.tris.Sum(x=>x.Length)/3}->{outTris.Sum(x=>x.Count)/3}");
 }
 public void OnProcessScene(Scene scene,BuildReport report){
  if(scene.path!="Assets/Scenes/Home3DEstate.unity")return;
  var sources=Sources();var before=Faces(sources);var baseArea=PairArea(before);float discarded=0;int altered=0;
  foreach(var g in Groups(before))for(int i=0;i<g.Count;i++){
   Face a=g[i];var pieces=new List<List<Vector2>>{a.Triangle()};bool changed=false;
   for(int j=0;j<i&&pieces.Count>0;j++){Face b=g[j];if(!Touch(a,b)||Intersection(a.Triangle(),b)<MinOverlap)continue;
    var next=new List<List<Vector2>>();foreach(var poly in pieces)Difference(poly,b,next);
    float delta=pieces.Sum(Area)-next.Sum(Area);if(delta>PolyEps)changed=true;pieces=next;
   }
   if(changed){float loss=a.Area-pieces.Sum(Area);if(loss<-.00003f||loss>a.Area+.00003f)throw new BuildFailedException("Invalid shell coverage");discarded+=Mathf.Max(0,loss);altered++;a.src.cuts[(a.sub,a.index)]=pieces;}
  }
  int added=0,removed=0,split=0;foreach(var s in sources)Rebuild(s,before.Where(x=>x.src==s).ToDictionary(x=>(x.sub,x.index)),ref added,ref removed,ref split);
  var after=PairArea(Faces(Sources()));
  if(sources.Count<8||altered<10||discarded<.5f||after.Item2>baseArea.Item2*.12f)throw new BuildFailedException($"R32 expected measurable overlap reduction {baseArea.Item2:F4}->{after.Item2:F4}");
  Debug.Log($"ARCH32_EXACT_SHELL sourceMeshes={sources.Count} facesBefore={before.Count} pairs={baseArea.Item1}->{after.Item1} pairAreaM2={baseArea.Item2:F5}->{after.Item2:F5} trueRemovedRedundantM2={discarded:F5} cutFaces={altered} fullyRemoved={removed} split={split} outputTris={added} unchangedCollision=True preserveCutawayGroups=True");
 }
}
