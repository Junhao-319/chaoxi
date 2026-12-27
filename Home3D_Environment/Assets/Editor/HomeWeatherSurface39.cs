using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

// Existing protected scene and baked weather mesh predate the exposed-roof
// UV channel. Upgrade only the transient Player scene, from its real roof
// geometry, not by regenerating the original source scene or guessing by height.
public sealed class HomeWeatherSurface39:IProcessSceneWithReport{
 public int callbackOrder=>-100;
 const int Grid=401*401;
 struct Tri{
  public Vector3 a,b,c,n;
  public Tri(Vector3 a,Vector3 b,Vector3 c){this.a=a;this.b=b;this.c=c;n=Vector3.Cross(b-a,c-a).normalized;}
 }
 static Vector3Int Point(Vector3 p)=>new(Mathf.RoundToInt(p.x*5000),Mathf.RoundToInt(p.y*5000),Mathf.RoundToInt(p.z*5000));
 static bool Before(Vector3Int a,Vector3Int b)=>a.x<b.x||a.x==b.x&&(a.y<b.y||a.y==b.y&&a.z<b.z);
 static (Vector3Int,Vector3Int,Vector3Int) Key(Tri t){
  var a=Point(t.a);var b=Point(t.b);var c=Point(t.c);
  if(Before(b,a))(a,b)=(b,a);if(Before(c,b))(b,c)=(c,b);if(Before(b,a))(a,b)=(b,a);return(a,b,c);
 }
 static Vector2Int Cell(float x,float z)=>new(Mathf.FloorToInt(x*2),Mathf.FloorToInt(z*2));
 static bool On(Tri t,Vector3 p,float tolerance){
  var u=t.b-t.a;var v=t.c-t.a;float den=u.x*v.z-u.z*v.x;if(Mathf.Abs(den)<1e-7f)return false;
  float qx=p.x-t.a.x,qz=p.z-t.a.z,s=(qx*v.z-qz*v.x)/den,k=(u.x*qz-u.z*qx)/den;if(s<-.012f||k<-.012f||s+k>1.012f)return false;
  float y=t.a.y+s*u.y+k*v.y;return Mathf.Abs(p.y-y)<=tolerance;
 }
 static bool RoofMaterial(Material m)=>m&&(m.name=="Roof"||m.name=="Blue slate"||m.name.StartsWith("Roof "));
 public void OnProcessScene(Scene scene,BuildReport report){
  if(scene.path!="Assets/Scenes/Home3DEstate.unity")return;
  var filters=UnityEngine.Object.FindObjectsByType<MeshFilter>();
  var weather=filters.SingleOrDefault(f=>f.name=="Weather film"&&f.TryGetComponent<MeshRenderer>(out var r)&&r.sharedMaterial&&r.sharedMaterial.shader.name=="Home/SeasonSurface");
  var rain=filters.SingleOrDefault(f=>f.name=="Rain sheen"&&f.TryGetComponent<MeshRenderer>(out var r)&&r.sharedMaterial&&r.sharedMaterial.shader.name=="Home/RainFilm");
  if(!weather||!rain||!weather.sharedMesh||!rain.sharedMesh||!weather.sharedMesh.isReadable||!rain.sharedMesh.isReadable)throw new BuildFailedException("Actual seasonal snow or rain mesh unavailable");
  var originalRain=rain.sharedMesh;Debug.Log($"WEATHER39_SOURCE snow={weather.sharedMesh.name} rain={originalRain.name} inputShared={weather.sharedMesh==originalRain} vertices={weather.sharedMesh.vertexCount}/{originalRain.vertexCount}");
  var source=weather.sharedMesh;var vertices=source.vertices;var indices=source.triangles;var uv=new List<Vector2>(source.vertexCount);source.GetUVs(1,uv);
  if(vertices.Length<Grid||((vertices.Length-Grid)%3)!=0)throw new BuildFailedException("Weather grid and exposed triangle layout changed");
  for(int i=0;i<Grid;i+=73){var q=weather.transform.TransformPoint(vertices[i]);float x=(i%401)*.4f-80,z=(i/401)*.4f-80;if(Mathf.Abs(q.x-x)>.012f||Mathf.Abs(q.z-z)>.012f)throw new BuildFailedException("Original weather terrain coordinate grid no longer matches");}
  if(uv.Count==source.vertexCount&&uv.Count(x=>x.x>1.5f)>300){
   Debug.Log($"WEATHER39_ACTUAL_MESH original already tagged vertices={vertices.Length} realRoofVertices={uv.Count(x=>x.x>1.5f)} noSourceWrite=True");return;
  }
  // Candidate actual roof surfaces are measured before later room/geometry
  // callbacks. Exact quantized vertex keys first, then actual coplanar roof
  // triangle coverage with centimetre tolerance for equivalent tessellation.
  var keys=new HashSet<(Vector3Int,Vector3Int,Vector3Int)>();var roofs=new List<Tri>();var grid=new Dictionary<Vector2Int,List<int>>();
  foreach(var f in filters){
   if(!f||f==weather||f==rain||!f.sharedMesh||!f.sharedMesh.isReadable||!f.TryGetComponent<MeshRenderer>(out var r)||!r.enabled||!f.gameObject.activeInHierarchy)continue;
   var mats=r.sharedMaterials;if(f.name!="Roof"&&!mats.Any(RoofMaterial))continue;var mesh=f.sharedMesh;var v=mesh.vertices;
   for(int sub=0;sub<mesh.subMeshCount&&sub<mats.Length;sub++){
    if(!RoofMaterial(mats[sub])&&f.name!="Roof")continue;var t=mesh.GetTriangles(sub);
    for(int i=0;i<t.Length;i+=3){
     var tr=new Tri(f.transform.TransformPoint(v[t[i]]),f.transform.TransformPoint(v[t[i+1]]),f.transform.TransformPoint(v[t[i+2]]));
     if(tr.n.y<.63f)continue;var p=(tr.a+tr.b+tr.c)/3;if(p.y<3.5f||Mathf.Abs(p.x)>36||p.z< -20||p.z>47)continue;
     if(!keys.Add(Key(tr)))continue;int id=roofs.Count;roofs.Add(tr);
     var low=Cell(Mathf.Min(tr.a.x,Mathf.Min(tr.b.x,tr.c.x)),Mathf.Min(tr.a.z,Mathf.Min(tr.b.z,tr.c.z)));var high=Cell(Mathf.Max(tr.a.x,Mathf.Max(tr.b.x,tr.c.x)),Mathf.Max(tr.a.z,Mathf.Max(tr.b.z,tr.c.z)));
     for(int x=low.x;x<=high.x;x++)for(int z=low.y;z<=high.y;z++){var cell=new Vector2Int(x,z);if(!grid.TryGetValue(cell,out var list))grid[cell]=list=new();list.Add(id);}
    }
   }
  }
  if(roofs.Count<100)throw new BuildFailedException("Real source roof material surfaces not found: "+roofs.Count);
  // Keep only upper visible actual roof faces. Rebuild their weather
  // surface from the current roof geometry, because the old baked weather
  // asset was made against an earlier residential tessellation.
  bool AtHeight(Tri tr,Vector3 p,out float y){
   y=0;var u=tr.b-tr.a;var v=tr.c-tr.a;float den=u.x*v.z-u.z*v.x;if(Mathf.Abs(den)<1e-7f)return false;
   float qx=p.x-tr.a.x,qz=p.z-tr.a.z,s=(qx*v.z-qz*v.x)/den,k=(u.x*qz-u.z*qx)/den;if(s<-.002f||k<-.002f||s+k>1.002f)return false;
   y=tr.a.y+s*u.y+k*v.y;return true;
  }
  bool Exposed(Tri tr){
   Vector3 p=(tr.a+tr.b+tr.c)/3;if(!grid.TryGetValue(Cell(p.x,p.z),out var list))return false;
   foreach(int j in list){var top=roofs[j];if(AtHeight(top,p,out float y)&&y>p.y+.018f)return false;}return true;
  }
  var upper=roofs.Where(Exposed).ToArray();var publicKeys=new HashSet<(Vector3Int,Vector3Int,Vector3Int)>();
  var upperMap=new Dictionary<Vector2Int,List<int>>();float area=0,homeArea=0,pavilionArea=0;int homeRoof=0,pavilionRoof=0;
  for(int i=0;i<upper.Length;i++){
   var tr=upper[i];publicKeys.Add(Key(tr));var p=(tr.a+tr.b+tr.c)/3;float m=Vector3.Cross(tr.b-tr.a,tr.c-tr.a).magnitude*.5f;area+=m;
   if(p.x>-21&&p.x<10&&p.z>4&&p.z<31&&p.y>5){homeArea+=m;homeRoof++;}
   if(Mathf.Abs(p.x-6)<4&&Mathf.Abs(p.z-2)<4&&p.y>4){pavilionArea+=m;pavilionRoof++;}
   var low=Cell(Mathf.Min(tr.a.x,Mathf.Min(tr.b.x,tr.c.x)),Mathf.Min(tr.a.z,Mathf.Min(tr.b.z,tr.c.z)));var high=Cell(Mathf.Max(tr.a.x,Mathf.Max(tr.b.x,tr.c.x)),Mathf.Max(tr.a.z,Mathf.Max(tr.b.z,tr.c.z)));
   for(int x=low.x;x<=high.x;x++)for(int z=low.y;z<=high.y;z++){var cell=new Vector2Int(x,z);if(!upperMap.TryGetValue(cell,out var list))upperMap[cell]=list=new();list.Add(i);}
  }
  // Count area, not an assumed number of old triangles: a full coarse
  // roof panel may correspond to many new tiles, or the reverse.
  if(upper.Length<40||homeRoof<20||homeArea<35f)throw new BuildFailedException($"Actual visible roof area inadequate upper={upper.Length}, house={homeRoof}/{homeArea:F2} m2");
  bool OnExposedRoof(Vector3 p,Vector3 n){
   if(!upperMap.TryGetValue(Cell(p.x,p.z),out var list))return false;
   foreach(int i in list){var tr=upper[i];if(Vector3.Dot(tr.n,n)>.78f&&AtHeight(tr,p,out float h)&&Mathf.Abs(h-p.y)<=.175f)return true;}return false;
  }
  uv.Clear();for(int i=0;i<Grid;i++)uv.Add(Vector2.zero);
  bool[] remove=new bool[vertices.Length];int exact=0,covered=0,other=0;
  for(int k=Grid;k<vertices.Length;k+=3){
   var tr=new Tri(weather.transform.TransformPoint(vertices[k]),weather.transform.TransformPoint(vertices[k+1]),weather.transform.TransformPoint(vertices[k+2]));float slope=tr.n.y;var p=(tr.a+tr.b+tr.c)/3;
   bool oldRoof=false;
   if(slope>.60f){
    if(publicKeys.Contains(Key(tr))){exact++;oldRoof=true;}
    else if(OnExposedRoof(p,tr.n)&&OnExposedRoof(Vector3.Lerp(p,tr.a,.65f),tr.n)&&OnExposedRoof(Vector3.Lerp(p,tr.b,.65f),tr.n)&&OnExposedRoof(Vector3.Lerp(p,tr.c,.65f),tr.n)){covered++;oldRoof=true;}
   }
   if(oldRoof)remove[k]=true;else other++;
   var tag=new Vector2(1,Mathf.Clamp01(slope));uv.Add(tag);uv.Add(tag);uv.Add(tag);
  }
  var newVerts=vertices.ToList();var newIndices=new List<int>(indices.Length+upper.Length*3);int removed=0,groundIndices=0;
  for(int k=0;k<indices.Length;k+=3){int a=indices[k],b=indices[k+1],c=indices[k+2];
   if(a>=Grid){int start=Grid+((a-Grid)/3)*3;if(b<start||b>start+2||c<start||c>start+2)throw new BuildFailedException("Unexpected old exposed triangle connectivity");if(remove[start]){removed++;continue;}}
   else if(b<Grid&&c<Grid)groundIndices+=3;
   newIndices.Add(a);newIndices.Add(b);newIndices.Add(c);
  }
  if(removed!=exact+covered||groundIndices<800000)throw new BuildFailedException("Weather original ground/exposed triangle integrity failed");
  foreach(var tr in upper){int i=newVerts.Count;newVerts.Add(weather.transform.InverseTransformPoint(tr.a));newVerts.Add(weather.transform.InverseTransformPoint(tr.b));newVerts.Add(weather.transform.InverseTransformPoint(tr.c));var tag=new Vector2(2,tr.n.y);uv.Add(tag);uv.Add(tag);uv.Add(tag);newIndices.Add(i);newIndices.Add(i+1);newIndices.Add(i+2);}
  // Original saved vertices and every original ground triangle are retained
  // verbatim. Only the obsolete overlapping roof triangles are exchanged.
  var clone=new Mesh{name=source.name+" R39 player-only actual roof surfaces",indexFormat=IndexFormat.UInt32};clone.SetVertices(newVerts);clone.SetUVs(1,uv);clone.SetTriangles(newIndices,0);clone.RecalculateBounds();
  if(clone.vertexCount!=source.vertexCount+upper.Length*3||clone.GetIndexCount(0)!=(uint)(indices.Length-removed*3+upper.Length*3))throw new BuildFailedException("Weather replacement topology invariant failed");
  weather.sharedMesh=clone;if(rain.sharedMesh!=originalRain)throw new BuildFailedException("Protected rain mesh identity changed");
  Debug.Log($"WEATHER39_ACTUAL_MESH originalVerts={vertices.Length} playerVerts={newVerts.Count} sourceRoofFaces={roofs.Count} actualUpperRoofTriangles={upper.Length} actualRoofArea={area:F3} houseRoofTriangles={homeRoof} homeRoofArea={homeArea:F3} pavilionRoofTriangles={pavilionRoof} pavilionRoofArea={pavilionArea:F3} oldRoofExact={exact} oldRoofCovered={covered} removedOldRoof={removed} retainedOriginalGroundIndices={groundIndices} otherExposedTriangles={other} groundVertices={Grid} originalRainMeshPreserved=True noSourceWrite=True");
 }
}
