using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using static UnityEngine.Mathf;

// Real fitted joins, sewn edging and metre-calibrated native URP PBR material
// microstructure. Only the transient built house is finished; original meshes,
// clothing, terrain and authored textures remain unchanged.
public sealed class HomeInteriorLuxury41:IProcessSceneWithReport{
 public int callbackOrder=>102;
 public void OnProcessScene(Scene scene,BuildReport report){if(scene.path=="Assets/Scenes/Home3DEstate.unity")HomeRoomFinish26.Luxury41();}
}
public sealed partial class HomeRoomFinish26{
 static bool ResidenceZone41(Bounds b)=>b.max.x> -22f&&b.min.x<12.25f&&b.max.z>5.7f&&b.min.z<29f&&b.max.y>2.55f&&b.min.y<7.62f;
 static bool ResidenceRoot41(Transform t){
  string n=t.root.name;
  return n=="Cedar cottage"||n.StartsWith("Cottage")||n.StartsWith("Studio")||n.StartsWith("Estate")&&n.Contains("joinery")||
   n.StartsWith("Estate")&&n.Contains("natural surfaces")||n.StartsWith("Interior craft")||n.StartsWith("Life interior")||
   n.StartsWith("H2 ")||n.StartsWith("I ")||n.StartsWith("J ")||n.StartsWith("R2")||n.StartsWith("R30")||n.StartsWith("R34")||
   n.StartsWith("Study")||n.StartsWith("Bathroom")||n.StartsWith("Laundry")||n.StartsWith("Waterside tea terrace");
 }
 static int FinishClass41(Material m,Transform t){
  if(!m||m.shader.name!="Universal Render Pipeline/Lit"||m.renderQueue>2500||m.IsKeywordEnabled("_DETAIL_MULX2")||m.IsKeywordEnabled("_DETAIL_SCALED"))return -1;
  string n=m.name.ToLowerInvariant();
  if(n.Contains("brass")||n.Contains("brushed cutlery")||n.Contains("nickel"))return m.GetFloat("_Metallic")>.25f?5:-1;
  if(n.Contains("linen")||n.Contains("wool")||n.Contains("cloth")||n.Contains("cotton")||n.Contains("fabric")||n.Contains("upholstery")||n.Contains("ticking")||n.Contains("woven")||n.Contains("welted")||n.Contains("piping"))return 1;
  if(n=="ivory plaster"||n=="warm chalk"||n=="ceiling milk"||n=="limewash")return 2;
  if(n.Contains("paint")||n.Contains("sage lacquer")||n.Contains("inset enamel")||n=="pale sage"||n=="sea salt panelling"||n.Contains("sage beading")||n.Contains("hand rubbed moss lacquer"))return 3;
  if(n.Contains("porcelain")||n.Contains("ceramic")||n.Contains("limestone")||n.Contains("marble")||n=="rice glaze"||n=="rim glaze")return 4;
  if(n.Contains("oak")||n.Contains("walnut")||n.Contains("ash frame")||n.Contains("ash writing")||n.Contains("ash joinery")||n.Contains("end-grain")||n.Contains("sawn beams")||n.Contains("oiled casing")||n.Contains("hand-oiled casing")||n=="wood")return 0;
  if(n=="surface"&&t.root.name.StartsWith("Studio")&&t.parent&&t.parent.name.Contains("wooden")&&m.GetFloat("_Metallic")<.08f)return 0;
  return -1;
 }
 static float LoopNoise41(float u,float v,int sx,int sy,int seed){
  u*=sx;v*=sy;int x=FloorToInt(u),y=FloorToInt(v);float a=u-x,b=v-y;a=a*a*(3-2*a);b=b*b*(3-2*b);
  float Hash(int i,int j){unchecked{uint h=(uint)((i%sx+sx)%sx)*374761393u+(uint)((j%sy+sy)%sy)*668265263u+(uint)seed*2246822519u;h=(h^(h>>13))*1274126177u;return (h^(h>>16)&16777215u)%65536/65535f;}}
  return Lerp(Lerp(Hash(x,y),Hash(x+1,y),a),Lerp(Hash(x,y+1),Hash(x+1,y+1),a),b);
 }
 static (Texture2D,Texture2D) Detail41(int kind){
  const int n=256;var h=new float[n*n];var a=new float[n*n];
  for(int j=0;j<n;j++)for(int i=0;i<n;i++){
   float u=i/(float)n,v=j/(float)n;
   float broad=LoopNoise41(u,v,7,7,kind+11),fine=LoopNoise41(u,v,46,46,kind+37),tiny=LoopNoise41(u,v,89,92,kind+67);
   float p=0,shade=0;
   if(kind==0){
    float warp=.065f*Sin(2*PI*u)+.023f*Sin(4*PI*u+2*PI*v)+.039f*(LoopNoise41(u,v,3,13,14)-.5f);
    float grain=v+warp;
    float rings=Pow(.5f+.5f*Cos(2*PI*grain*19+1.3f*Sin(2*PI*u)),8);
    float vessels=LoopNoise41(u,grain,16,71,54);float pores=Pow(vessels,5);
    float late=Pow(.5f+.5f*Sin(2*PI*grain*6+2*Sin(2*PI*u)),3);
    p=.33f*late-.56f*rings-.37f*pores+.045f*fine;
    shade=.047f*(late-.4f)-.057f*rings-.038f*pores+.031f*(broad-.5f);
   }else if(kind==1){
    // Warp and weft physically cross, with threads alternating above/below.
    const int threads=32;float x=u*threads,y=v*threads;float px=Cos(2*PI*x),py=Cos(2*PI*y);
    float wr=Pow(.5f+.5f*px,2),wf=Pow(.5f+.5f*py,2);
    float over=.5f+.5f*Cos(PI*x)*Cos(PI*y);p=.92f*Max(wr*(.57f+.43f*over),wf*(1-.43f*over))+.075f*tiny;
    shade=.095f*(p-.45f)+.037f*(broad-.5f)+.025f*(tiny-.5f);
   }else if(kind==2){
    float trowel=LoopNoise41(u,v,7,15,43),pores=Pow(LoopNoise41(u,v,74,77,24),8);
    p=.26f*broad+.12f*trowel+.14f*fine-.24f*pores;shade=.022f*(broad-.5f)+.021f*(trowel-.5f)-.023f*pores+.009f*(tiny-.5f);
   }else if(kind==3){
    float brush=LoopNoise41(u,v,53,9,72),pore=Pow(fine,5);
    p=.22f*brush+.16f*broad-.16f*pore;shade=.044f*(brush-.5f)+.027f*(broad-.5f)-.025f*pore;
   }else if(kind==4){
    float vein=Pow(.5f+.5f*Sin(2*PI*(u+v+.08f*Sin(2*PI*u)+.09f*Sin(2*PI*v))),11);
    p=.23f*broad+.19f*fine-.11f*Pow(tiny,6);shade=.035f*(broad-.5f)+.028f*(fine-.5f)-.025f*vein;
   }else{
    float streak=LoopNoise41(u,v,11,79,49);p=.35f*streak+.075f*fine;shade=.042f*(streak-.5f)+.018f*(broad-.5f);
   }
   int k=j*n+i;h[k]=p;a[k]=Clamp(.5f+shade,.31f,.68f);
  }
  string label=new[]{"longitudinal open timber pores","alternating linen warp and weft","mineral lime and trowel","hand rubbed enamel","honed mineral and glaze","fine directional brushed metal"}[kind];
  var albedo=new Texture2D(n,n,TextureFormat.RGBA32,true,true){name="R41 detail albedo "+label,wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=8};
  var normals=new Texture2D(n,n,TextureFormat.RGBA32,true,true){name="R41 tangent micro normal "+label,wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=8};
  var ap=new Color32[n*n];var np=new Color32[n*n];
  float factor=new[]{1.05f,.77f,.82f,1.18f,.80f,.62f}[kind];
  for(int j=0;j<n;j++)for(int i=0;i<n;i++){
   int k=j*n+i;float dx=(h[j*n+(i+1)%n]-h[j*n+(i+n-1)%n])*factor,dy=(h[((j+1)%n)*n+i]-h[((j+n-1)%n)*n+i])*factor;
   var normal=new Vector3(-dx,-dy,1).normalized;byte b=(byte)RoundToInt(a[k]*255);
   ap[k]=new Color32(b,b,b,255);np[k]=new Color32((byte)RoundToInt((normal.x*.5f+.5f)*255),(byte)RoundToInt((normal.y*.5f+.5f)*255),(byte)RoundToInt((normal.z*.5f+.5f)*255),255);
  }
  albedo.SetPixels32(ap);albedo.Apply(true,true);normals.SetPixels32(np);normals.Apply(true,true);return (albedo,normals);
 }
 static Vector2 MeterUV41(MeshFilter f,int sub,Material m){
  var mesh=f.sharedMesh;var indices=mesh.GetTriangles(sub);var verts=mesh.vertices;var uv=mesh.uv;
  if(uv.Length!=verts.Length||indices.Length<3)return Vector2.zero;
  var samples=new List<(float w,float u,float v)>();var scale=m.GetTextureScale("_BaseMap");
  int step=Max(1,indices.Length/3/350);
  for(int i=0;i<indices.Length;i+=step*3){
   int a=indices[i],b=indices[i+1],c=indices[i+2];var e1=f.transform.TransformVector(verts[b]-verts[a]);var e2=f.transform.TransformVector(verts[c]-verts[a]);var cross=Vector3.Cross(e1,e2);float area=cross.magnitude;if(area<1e-8f)continue;
   var n=cross/area;var u1=uv[b]-uv[a];var u2=uv[c]-uv[a];Vector3 d1=Vector3.Cross(e2,n)/area,d2=Vector3.Cross(n,e1)/area;
   float gu=(u1.x*d1+u2.x*d2).magnitude*Abs(scale.x),gv=(u1.y*d1+u2.y*d2).magnitude*Abs(scale.y);
   if(gu>.002f&&gv>.002f&&gu<10000&&gv<10000)samples.Add((area,gu,gv));
  }
  if(samples.Count==0)return Vector2.zero;
  float total=samples.Sum(x=>x.w)*.5f;
  float Median(bool u){float sum=0;foreach(var x in samples.OrderBy(x=>u?x.u:x.v)){sum+=x.w;if(sum>=total)return u?x.u:x.v;}return 1;}
  return new Vector2(Median(true),Median(false));
 }
 static float Quant41(float a)=>Pow(2,Round(Log(Clamp(a,.125f,96f),2)*3)/3);
 static void Materials41(){
  var maps=Enumerable.Range(0,6).Select(Detail41).ToArray();var cache=new Dictionary<(Material,int,float,float),Material>();var tangents=new Dictionary<Mesh,Mesh>();int slots=0,renderers=0,cloned=0;var counts=new int[6];var homes=new HashSet<int>();
  foreach(var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include)){
   if(!r.enabled||!ResidenceZone41(r.bounds)||!ResidenceRoot41(r.transform)||!r.TryGetComponent<MeshFilter>(out var f)||!f.sharedMesh||!f.sharedMesh.isReadable)continue;
   var mesh=f.sharedMesh;var old=r.sharedMaterials;if(old.Length!=mesh.subMeshCount)continue;bool changed=false,calc=false;
   for(int s=0;s<old.Length;s++){
    var origin=old[s];int k=FinishClass41(origin,r.transform);if(k<0)continue;
    Vector2 density=MeterUV41(f,s,origin);if(density.x<=0||density.y<=0)continue;
    var tile=new[]{new Vector2(.64f,.14f),new Vector2(.075f,.075f),new Vector2(.46f,.46f),new Vector2(.17f,.23f),new Vector2(.25f,.25f),new Vector2(.15f,.07f)}[k];
    if(k==1&&(origin.name.ToLowerInvariant().Contains("wool")||origin.name.ToLowerInvariant().Contains("rug")))tile=new Vector2(.112f,.112f);
    float x=Quant41(1/(density.x*tile.x)),y=Quant41(1/(density.y*tile.y));var key=(origin,k,x,y);
    if(!cache.TryGetValue(key,out var m)){
     m=new Material(origin){name=$"R41 tactile [{k}] {origin.name} {x:F2}x{y:F2}"};
     m.SetTexture("_DetailAlbedoMap",maps[k].Item1);m.SetTexture("_DetailNormalMap",maps[k].Item2);m.SetTextureScale("_DetailAlbedoMap",new Vector2(x,y));m.SetTextureOffset("_DetailAlbedoMap",Vector2.zero);
     m.SetFloat("_DetailAlbedoMapScale",1);m.SetFloat("_DetailNormalMapScale",new[]{.78f,.72f,.52f,.53f,.32f,.51f}[k]);m.EnableKeyword("_DETAIL_MULX2");
     if(!m.IsKeywordEnabled("_METALLICSPECGLOSSMAP")&&!m.IsKeywordEnabled("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A")){
      float gloss=m.GetFloat("_Smoothness");
      m.SetFloat("_Smoothness",k==1?Clamp(gloss,.08f,.17f):k==2?Min(gloss,.18f):k==0?Clamp(gloss,.21f,.38f):k==3?Clamp(gloss,.16f,.32f):gloss);
     }cache[key]=m;
    }
    old[s]=m;changed=true;counts[k]++;slots++;
    if(!origin.IsKeywordEnabled("_NORMALMAP")&&(k==1||mesh.tangents.Length!=mesh.vertexCount))calc=true;
   }
   if(!changed)continue;
   if(calc&&mesh.vertexCount<330000&&old.All(x=>!x||!x.IsKeywordEnabled("_NORMALMAP"))){
    if(!tangents.TryGetValue(mesh,out var rebuilt)){rebuilt=UnityEngine.Object.Instantiate(mesh);rebuilt.name=mesh.name+" R41 true current UV tangents";rebuilt.RecalculateTangents();tangents[mesh]=rebuilt;cloned++;}
    f.sharedMesh=rebuilt;
   }
   r.sharedMaterials=old;renderers++;var at=r.bounds.center;int zone=at.x< -13.5f&&at.z<17.34f?0:at.x< -7.8f&&at.z>17.34f?1:at.z>17.34f&&at.x<3.5f?2:at.z>17.34f?3:at.x>3.5f&&at.z>11.67f?4:at.x>3.5f?5:at.z<8.8f?6:7;homes.Add(zone);
  }
  if(renderers<90||counts[0]<15||counts[1]<15||counts[2]<1||counts[3]<8||homes.Count<8)throw new BuildFailedException($"R41 material fit incomplete {renderers} {string.Join(",",counts)} zones={homes.Count}");
  Debug.Log($"R41_PBR nativeLitRenderers={renderers} materialSlots={slots} distinctMaterialVariants={cache.Count} materialClasses={string.Join(",",counts)} actualZones={homes.Count} rebuiltCurrentTangents={cloned} originalAlbedoAndNormalMapsPreserved=True generatedDetailNormalMaps=6");
 }
 // Read exact already-split inward painted wall faces; test each bead's full
 // support against triangles and ensure it doesn't encroach on furniture.
 sealed class Face41{public Vector2 a,b,c;public bool Has(Vector2 p){float Cross(Vector2 u,Vector2 v)=>u.x*v.y-u.y*v.x;float q=Cross(b-a,c-a);if(Abs(q)<1e-8f)return false;float x=Cross(p-a,c-a)/q,y=Cross(b-a,p-a)/q;return x>=-.0001f&&y>=-.0001f&&x+y<=1.0001f;}}
 static Mesh Bead41(){
  var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();Vector2[] outline={new(-.5f,-.5f),new(.5f,-.5f),new(.5f,.22f),new(.37f,.5f),new(-.37f,.5f),new(-.5f,.22f)};
  for(int end=0;end<2;end++)for(int k=0;k<outline.Length;k++){var p=outline[k];v.Add(V(p.x,end-.5f,p.y));uv.Add(new Vector2(k/(float)outline.Length,end));}
  int n=outline.Length;for(int k=0;k<n;k++){int j=(k+1)%n;t.AddRange(new[]{k,j,j+n,k,j+n,k+n});}for(int k=1;k<n-1;k++){t.AddRange(new[]{0,k+1,k,n,n+k,n+k+1});}
  for(int k=0;k<t.Count;k+=3){int swap=t[k+1];t[k+1]=t[k+2];t[k+2]=swap;}
  var m=new Mesh{name="R41 rounded actual timber bead"};m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateTangents();return m;
 }
 static void Wainscot41(){
  var home=GameObject.Find("Cedar cottage");var shape=Bead41();int placed=0,blocked=0,planes=0;float length=0;
  var obstruction=UnityEngine.Object.FindObjectsByType<MeshRenderer>().Where(r=>r.enabled&&ResidenceZone41(r.bounds)&&r.transform.root!=home.transform&&ResidenceRoot41(r.transform)&&r.bounds.size.y>.1f&&r.bounds.size.y<3.4f&&r.bounds.size.x<7f&&r.bounds.size.z<7f).Select(r=>r.bounds).ToArray();
  foreach(var f in home.GetComponentsInChildren<MeshFilter>(true).Where(x=>x.name=="Sea salt panelling")){
   var mesh=f.sharedMesh;if(!mesh||!mesh.isReadable)continue;var r=f.GetComponent<MeshRenderer>();var mats=r.sharedMaterials;var verts=mesh.vertices.Select(f.transform.TransformPoint).ToArray();
   var map=new Dictionary<(int axis,int sign,int plane),List<Face41>>();Material paint=null;
   for(int s=0;s<mats.Length&&s<mesh.subMeshCount;s++){
    if(!mats[s]||mats[s].name!="Pale sage")continue;paint=mats[s];var ix=mesh.GetTriangles(s);
    for(int j=0;j<ix.Length;j+=3){
     var a=verts[ix[j]];var b=verts[ix[j+1]];var c=verts[ix[j+2]];var n=Vector3.Cross(b-a,c-a).normalized;
     if(Abs(n.y)>.015f||Max(Abs(n.x),Abs(n.z))<.9999f)continue;int axis=Abs(n.x)>Abs(n.z)?0:2,sign=n[axis]>0?1:-1;
     float lo=Min(a.y,Min(b.y,c.y)),hi=Max(a.y,Max(b.y,c.y));if(lo<2.60f||hi>3.50f||hi-lo<.075f)continue;
     int plane=RoundToInt((a[axis]+b[axis]+c[axis])/3*10000);var key=(axis,sign,plane);if(!map.ContainsKey(key))map[key]=new List<Face41>();
     Vector2 UV(Vector3 p)=>new Vector2(axis==0?p.z:p.x,p.y);map[key].Add(new Face41{a=UV(a),b=UV(b),c=UV(c)});
    }
   }
   if(!paint)continue;var parts=new List<CombineInstance>();
   foreach(var pair in map){
    var key=pair.Key;var faces=pair.Value;float lo=faces.Min(x=>Min(x.a.y,Min(x.b.y,x.c.y))),hi=faces.Max(x=>Max(x.a.y,Max(x.b.y,x.c.y)));
    if(hi-lo<.28f||hi-lo>.64f)continue;float yl=lo+.032f,yh=hi-.034f,mid=(yl+yh)/2;
    var cuts=new List<(float lo,float hi)>();
    foreach(var face in faces){var v=new[]{face.a,face.b,face.c};var x=new List<float>();for(int k=0;k<3;k++){var a=v[k];var b=v[(k+1)%3];if((a.y<=mid&&b.y>mid)||(b.y<=mid&&a.y>mid))x.Add(Lerp(a.x,b.x,(mid-a.y)/(b.y-a.y)));}if(x.Count==2)cuts.Add((x.Min(),x.Max()));}
    var merged=new List<(float lo,float hi)>();foreach(var c in cuts.OrderBy(x=>x.lo)){if(merged.Count==0||c.lo>merged.Last().hi+.002f)merged.Add(c);else{var prior=merged.Last();merged[merged.Count-1]=(prior.lo,Max(prior.hi,c.hi));}}
    Vector3 normal=key.axis==0?Vector3.right*key.sign:Vector3.forward*key.sign;float plane=key.plane*.0001f;
    foreach(var range in merged){float width=range.hi-range.lo;if(width<1.06f)continue;int n=Clamp(RoundToInt(width/.70f),2,32);
     for(int k=1;k<n;k++){float x=Lerp(range.lo,range.hi,k/(float)n);if(x-range.lo<.17f||range.hi-x<.17f)continue;
      bool fit=true;foreach(float yy in new[]{yl,mid,yh})foreach(float xx in new[]{x-.008f,x,x+.008f})fit&=faces.Any(a=>a.Has(new Vector2(xx,yy)));
      if(!fit)continue;
      Vector3 point=key.axis==0?V(plane,mid,x):V(x,mid,plane);
      var ctr=point+normal*.004f;var box=new Bounds(ctr,key.axis==0?V(.021f,yh-yl,.021f):V(.021f,yh-yl,.021f));
      if(obstruction.Any(a=>a.Intersects(box))){blocked++;continue;}
      parts.Add(new CombineInstance{mesh=shape,transform=f.transform.parent.worldToLocalMatrix*Matrix4x4.TRS(ctr,Quaternion.LookRotation(normal,Vector3.up),V(.016f,yh-yl,.009f))});placed++;length+=yh-yl;
     }
    }planes++;
   }
   if(parts.Count==0)continue;
   var go=new GameObject("R41 fitted inward wainscot beading"){layer=f.gameObject.layer};go.transform.SetParent(f.transform.parent,false);
   var m=new Mesh{name="R41 actual wall bead geometry"};m.CombineMeshes(parts.ToArray());go.AddComponent<MeshFilter>().sharedMesh=m;
   var material=new Material(paint){name="R41 hand-painted fitted bead"};var tone41=material.color;material.color=new Color(tone41.r*.978f,tone41.g*.994f,tone41.b*.982f,tone41.a);material.SetFloat("_Smoothness",.23f);go.AddComponent<MeshRenderer>().sharedMaterial=material;
  }
  if(placed<24||planes<8)throw new BuildFailedException($"R41 insufficient supported wall beading {placed} {planes}");
  Debug.Log($"R41_JOINERY wallPlanes={planes} physicalInwardStiles={placed} fittedLengthM={length:F3} obstructedSkipped={blocked} maxProjectionM=.0085 noNewColliders=True");
 }
 // Find the exact original structured two-sided H2 pillows from the measured
 // triangle pattern, then sew a slender physical cord into the existing edge.
 static void PillowWelts41(){
  var root=GameObject.Find("H2 quiet sofa");if(!root)throw new BuildFailedException("R41 sofa missing");
  int pillows=0,segments=0;const int w=32,h=24,layer=(w+1)*(h+1);
  foreach(var r in root.GetComponentsInChildren<MeshRenderer>()){
   if(!r.TryGetComponent<MeshFilter>(out var f)||!f.sharedMesh||!f.sharedMesh.isReadable)continue;
   var mesh=f.sharedMesh;var p=mesh.vertices;var ix=mesh.triangles;var starts=new List<int>();
   for(int i=0;i+11<ix.Length;i+=3){
    int a=ix[i];if(a<0||a+2*layer>p.Length||ix[i+1]!=a+w+1||ix[i+2]!=a+w+2||ix[i+3]!=a||ix[i+4]!=a+w+2||ix[i+5]!=a+1||ix[i+6]!=a+1||ix[i+7]!=a+w+2||ix[i+8]!=a+w+3)continue;
    if(starts.Any(s=>Abs(a-s)<2*layer))continue;starts.Add(a);
   }
   if(starts.Count==0)continue;
   var vv=new List<Vector3>();var uv=new List<Vector2>();var ti=new List<int>();var perimeter=new List<int>();
   for(int i=0;i<=w;i++)perimeter.Add(i);for(int j=1;j<=h;j++)perimeter.Add(j*(w+1)+w);for(int i=w-1;i>=0;i--)perimeter.Add(h*(w+1)+i);for(int j=h-1;j>=1;j--)perimeter.Add(j*(w+1));int N=perimeter.Count;const int ring=8;
   foreach(int a in starts){
    int mid=h/2*(w+1)+w/2;Vector3 front=f.transform.TransformPoint(p[a+mid]),back=f.transform.TransformPoint(p[a+layer+mid]),center=(front+back)*.5f,axis=(front-back).normalized;
    float thick=Vector3.Distance(front,back);if(thick<.04f||thick>.48f)continue;
    var line=perimeter.Select(k=>{Vector3 q=(f.transform.TransformPoint(p[a+k])+f.transform.TransformPoint(p[a+layer+k]))*.5f;return q+Vector3.ProjectOnPlane(q-center,axis).normalized*.0018f;}).ToArray();
    if(line.Any(q=>Vector3.Distance(q,center)>.81f))continue;int start=vv.Count;int triStart=ti.Count;float dist=0;
    for(int j=0;j<N;j++){
     Vector3 q=line[j];if(j>0)dist+=Vector3.Distance(q,line[j-1]);Vector3 dir=(line[(j+1)%N]-line[(j+N-1)%N]).normalized,outward=Vector3.Cross(dir,axis).normalized;
     if(Vector3.Dot(outward,q-center)<0)outward=-outward;
     for(int k=0;k<ring;k++){float b=2*PI*k/ring;var v=q+.0028f*(outward*Cos(b)+axis*Sin(b));vv.Add(f.transform.InverseTransformPoint(v));uv.Add(new Vector2(dist/.055f,k/(float)ring));}
     for(int k=0;k<ring;k++){int l=(k+1)%ring,a0=start+j*ring+k,b0=start+j*ring+l,c0=start+((j+1)%N)*ring+l,d0=start+((j+1)%N)*ring+k;ti.AddRange(new[]{a0,b0,c0,a0,c0,d0});}
    }
    Vector3 va=f.transform.TransformPoint(vv[ti[triStart]]),vb=f.transform.TransformPoint(vv[ti[triStart+1]]),vc=f.transform.TransformPoint(vv[ti[triStart+2]]);if(Vector3.Dot(Vector3.Cross(vb-va,vc-va),va-line[0])<0)for(int j=triStart;j<ti.Count;j+=3){int swap=ti[j+1];ti[j+1]=ti[j+2];ti[j+2]=swap;}
    pillows++;segments+=N;
   }
   if(vv.Count==0)continue;
   var m=new Mesh{name="R41 fitted stitched actual pillow cord"};m.SetVertices(vv);m.SetUVs(0,uv);m.SetTriangles(ti,0);m.RecalculateNormals();m.RecalculateTangents();
   var mat=Finish("R41 linen piping "+r.name,Color.Lerp(r.sharedMaterial.color,Tone(0x687e78),r.name.Contains("Rose")?.11f:.23f),.12f);
   var go=new GameObject("R41 measured sofa welt"){layer=r.gameObject.layer};go.transform.SetParent(f.transform,false);go.AddComponent<MeshFilter>().sharedMesh=m;go.AddComponent<MeshRenderer>().sharedMaterial=mat;
  }
  if(pillows<3)throw new BuildFailedException($"R41 expected actual H2 cushion seams {pillows}");
  Debug.Log($"R41_UPHOLSTERY actualPillows={pillows} actualWeltSegments={segments} cordDiameterMM=5.6 originalCushionSurfaceUnchanged=True noNewColliders=True");
 }
 static bool Moves41(Transform t){
  foreach(var i in t.GetComponentsInParent<Home3DInteractable>(true))if(i.action is Home3DInteractable.Kind.Door or Home3DInteractable.Kind.Window or Home3DInteractable.Kind.Curtain or Home3DInteractable.Kind.Chair)return true;
  return false;
 }
 static void Contact41(){
  const int W=1792,H=1280;const float ppm=50;float[] nearest=Enumerable.Repeat(2f,W*H).ToArray();int meshes=0,triangles=0,movingSkipped=0;
  foreach(var f in UnityEngine.Object.FindObjectsByType<MeshFilter>()){
   var r=f.GetComponent<MeshRenderer>();var m=f.sharedMesh;if(!r||!r.enabled||!m||!m.isReadable||!ResidenceRoot41(f.transform)||!ResidenceZone41(r.bounds))continue;
   var b=r.bounds;if(b.min.y>3.53f||b.max.y<2.68f||b.size.y<.065f||b.size.x>23||b.size.z>20||f.transform.root.name=="Cedar cottage"||f.transform.root.name.Contains("natural surfaces"))continue;
   if(Moves41(f.transform)){movingSkipped++;continue;}
   if(r.sharedMaterials.Any(x=>x&&x.renderQueue>2500))continue;
   var v=m.vertices.Select(f.transform.TransformPoint).Select(p=>V((p.x+23)*ppm,p.y-2.59f,(p.z-5)*ppm)).ToArray();
   foreach(int s in Enumerable.Range(0,m.subMeshCount)){
    if(m.GetTopology(s)!=MeshTopology.Triangles)continue;var ix=m.GetTriangles(s);
    for(int i=0;i<ix.Length;i+=3){
     var a=v[ix[i]];var b0=v[ix[i+1]];var c0=v[ix[i+2]];
     if(Min(a.y,Min(b0.y,c0.y))>.93f||Max(a.y,Max(b0.y,c0.y))<.024f)continue;
     var lo=Vector3.Min(a,Vector3.Min(b0,c0));var hi=Vector3.Max(a,Vector3.Max(b0,c0));var d=b0-a;var e=c0-a;float cross=d.x*e.z-d.z*e.x;if(Abs(cross)<.0001f)continue;
     for(int z=Max(0,FloorToInt(lo.z));z<=Min(H-1,CeilToInt(hi.z));z++)for(int x=Max(0,FloorToInt(lo.x));x<=Min(W-1,CeilToInt(hi.x));x++){
      float u=((x+.5f-a.x)*e.z-(z+.5f-a.z)*e.x)/cross,w=((z+.5f-a.z)*d.x-(x+.5f-a.x)*d.z)/cross;
      if(u<0||w<0||u+w>1)continue;float y=a.y+u*d.y+w*e.y;if(y>.012f&&y<.93f){int k=z*W+x;nearest[k]=Min(nearest[k],y);}
     }triangles++;
    }
   }meshes++;
  }
  var mask=new float[W*H];var p0=new float[mask.Length];var p1=new float[mask.Length];
  void Blur(int radius){
   float inv=1f/(2*radius+1);
   for(int y=0;y<H;y++){int off=y*W;float sum=0;for(int x=-radius;x<W;x++){if(x+radius<W)sum+=p0[off+x+radius];if(x-radius>0)sum-=p0[off+x-radius-1];if(x>=0)p1[off+x]=sum*inv;}}
   for(int x=0;x<W;x++){float sum=0;for(int y=-radius;y<H;y++){if(y+radius<H)sum+=p1[(y+radius)*W+x];if(y-radius>0)sum-=p1[(y-radius-1)*W+x];if(y>=0)p0[y*W+x]=sum*inv;}}
  }
  foreach(var pair in new[]{(1,.11f,.37f),(4,.31f,.27f),(10,.65f,.23f),(20,.95f,.13f)}){
   for(int i=0;i<mask.Length;i++)p0[i]=nearest[i]>.93f?0:Exp(-Max(0,nearest[i]-.038f)/pair.Item2);
   Blur(pair.Item1);Blur(pair.Item1);for(int i=0;i<mask.Length;i++)mask[i]+=p0[i]*pair.Item3;
  }
  var m0=UnityEngine.Object.FindObjectsByType<MeshRenderer>().FirstOrDefault(x=>x.sharedMaterial&&x.sharedMaterial.shader.name=="Home/FurnitureContact");
  int contact=nearest.Count(n=>n<.2f);if(!m0||meshes<75||contact<20000||triangles<10000)throw new BuildFailedException($"R41 actual static contact source insufficient {meshes} {contact} {triangles}");
  var mat=new Material(m0.sharedMaterial){name="R41 real measured current-floor contact"};
  var tex=new Texture2D(W,H,TextureFormat.R8,true,true){name="R41 lowest actual static geometry visibility",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp,anisoLevel=4};
  tex.SetPixelData(mask.Select(x=>(byte)RoundToInt(255*Clamp01(x*.89f))).ToArray(),0);tex.Apply(true,true);mat.SetTexture("_Visibility",tex);m0.sharedMaterial=mat;
  Debug.Log($"R41_CONTACT actualStaticMeshes={meshes} trianglesProjected={triangles} nearFloorTexels={contact} movingCandidatesSkipped={movingSkipped} actualResolution={W}x{H} currentGeometry=True existingAreaLightingRetained=True");
 }
 static void ReflectiveMaterials41(){
  var shader=Resources.Load<Shader>("RoomRadiance41");if(!shader)throw new BuildFailedException("R41 actual room material shader not found");
  var cache=new Dictionary<Material,Material>();int slots=0,renderers=0;
  foreach(var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>()){
   if(!r.enabled||!ResidenceZone41(r.bounds)||!ResidenceRoot41(r.transform))continue;var mats=r.sharedMaterials;bool changed=false;
   for(int i=0;i<mats.Length;i++){var m=mats[i];if(!m||!m.name.StartsWith("R41 tactile"))continue;
    bool selected=m.name.Contains("[5]")||m.name.Contains("[4]")&&m.GetFloat("_Smoothness")>=.24f||m.name.Contains("[0]")&&(m.name.Contains("ash writing")||m.name.Contains("Honey oak")&&m.GetFloat("_Smoothness")>.34f);
    if(!selected||m.IsKeywordEnabled("_ENVIRONMENTREFLECTIONS_OFF"))continue;
    if(!cache.TryGetValue(m,out var next)){
     var keywords=m.shaderKeywords;next=new Material(m){name=m.name+" true local room radiance"};next.shader=shader;next.shaderKeywords=keywords.Where(k=>shader.keywordSpace.FindKeyword(k).isValid).ToArray();cache.Add(m,next);
    }mats[i]=next;changed=true;slots++;
   }if(changed){r.sharedMaterials=mats;renderers++;}
  }
  if(slots<25)throw new BuildFailedException($"R41 actual local reflective material slots too few {slots}");
  Debug.Log($"R41_REFLECTIVE_PBR actualLocalMaterialSlots={slots} actualRenderers={renderers} preservedBaseNormalRoughness=True shader=Home/RoomRadiance41");
 }
 public static void Luxury41(){Wainscot41();PillowWelts41();Materials41();Contact41();ReflectiveMaterials41();Physics.SyncTransforms();}
}
