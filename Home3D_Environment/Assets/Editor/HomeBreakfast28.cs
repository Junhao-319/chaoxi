using System.Collections.Generic;
using System.Linq;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;

// The cups, mats and breakfast tray came from three separate furnishing passes.
// Reconcile their geometry on the transient scene without altering the original assets.
public sealed class HomeBreakfast28 : IProcessSceneWithReport {
 public int callbackOrder=>91;
 const float X=6.583f,Z=23.658f,Y=3.3685f;
 static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
 static Color C(int n)=>new Color((n>>16)/255f,((n>>8)&255)/255f,(n&255)/255f);
 static Material Finish(string label,int rgb,float shine=.22f,float metal=0){
  var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=label,color=C(rgb)};
  m.SetFloat("_Smoothness",shine);m.SetFloat("_Metallic",metal);return m;
 }
 readonly Dictionary<Material,List<CombineInstance>> pieces=new();
 readonly List<Rect> places=new();
 void Reserve(float x,float z,float w,float d){
  var r=new Rect(x-w/2,z-d/2,w,d);
  if(Abs(x)+w/2>.465f||Abs(z)+d/2>.865f||places.Any(v=>v.Overlaps(r)))throw new BuildFailedException("Breakfast clearance "+r);
  places.Add(r);
 }
 void Add(Material m,Mesh shape,Vector3 p,Quaternion q){
  if(!pieces.ContainsKey(m))pieces[m]=new();
  pieces[m].Add(new CombineInstance{mesh=shape,transform=Matrix4x4.TRS(p,q,Vector3.one)});
 }
 // Rounded cross sections with a closed seam. Profiles run from the underside to the inner lip.
 static Mesh Shape(float w,float d,float exponent,(float r,float y)[] profile,int segments=64,float flutes=0,float dent=0){
  var mesh=new Mesh();var v=new List<Vector3>();var uv=new List<Vector2>();var idx=new List<int>();
  float Curve(float f)=>Abs(f)<.00001f?0:Sign(f)*Pow(Abs(f),exponent);
  for(int j=0;j<profile.Length;j++)for(int i=0;i<segments;i++){
   float a=2*PI*i/segments,r=profile[j].r*(1+flutes*Cos(20*a));
   float x=Curve(Cos(a))*r,z=Curve(Sin(a))*r;
   float y=profile[j].y+dent*(.42f*Cos(5*a)*r-.8f*Exp(-r*r*9));
   v.Add(V(x*w*.5f,y,z*d*.5f));uv.Add(new Vector2(.5f+x*.5f,.5f+z*.5f));
   if(j==0)continue;int k=j*segments+i,l=j*segments+(i+1)%segments;
   idx.AddRange(new[]{k-segments,k,l,k-segments,l,l-segments});
  }
  mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(idx,0);mesh.RecalculateNormals();mesh.RecalculateTangents();return mesh;
 }
 static Mesh Pad(float w,float d,float thickness,float round=.2f)=>Shape(w,d,round,new[]{(0f,0f),(.97f,0f),(1f,.001f),(.998f,thickness-.0006f),(.975f,thickness),(0f,thickness)});
 static Texture2D Weave(){
  const int n=384;var tex=new Texture2D(n,n,TextureFormat.RGBA32,true){name="Herringbone & hemstitch",anisoLevel=8};
  var px=new Color32[n*n];for(int j=0;j<n;j++)for(int i=0;i<n;i++){
   int edge=Min(Min(i,n-1-i),Min(j,n-1-j));float u=i/(float)n-.5f,v=j/(float)n-.5f;
   float radius=Sqrt(u*u*.434f*.434f+v*v*.286f*.286f);
   float contact=.69f+.31f*SmoothStep(0,1,(radius-.072f)/.051f);
   float thread=((i+(i/12%2==1?j:-j)+n)%4==0?.91f:1.015f);
   Color c=edge<5||edge==12||edge==13?C(0x718b82):C(0xe2d6bb);
   c*=thread*contact;c.a=1;px[j*n+i]=c;
  }
  tex.SetPixels32(px);tex.Apply(true,true);return tex;
 }
 static int Cut(Transform root,bool old){
  int count=0;
  foreach(var f in root.GetComponentsInChildren<MeshFilter>()){
   if(old&&!(f.name is "Cream linen" or "White ceramic" or "Warm ceramic" or "Aged brass" or "Rose linen"))continue;
   if(!old&&!(f.name is "Off-white porcelain" or "Rim glaze" or "Oat upholstery" or "Muted pink linen" or "Nickel metal" or "Bread crumb" or "Bread crust" or "Walnut edge"))continue;
   var mesh=f.sharedMesh;var v=mesh.vertices.Select(f.transform.TransformPoint).ToArray();
   bool Inside(Vector3 p)=>Abs(p.x-X)<.503f&&Abs(p.z-Z)<.87f&&p.y>(f.name=="Walnut edge"?3.35f:3.36f)&&p.y<3.51f;
   var keep=new List<int>();var ix=mesh.triangles;
   for(int i=0;i<ix.Length;i+=3){
    if(Inside(v[ix[i]])&&Inside(v[ix[i+1]])&&Inside(v[ix[i+2]])){count++;continue;}
    keep.Add(ix[i]);keep.Add(ix[i+1]);keep.Add(ix[i+2]);
   }
   if(keep.Count==ix.Length)continue;
   if(keep.Count==0)f.GetComponent<MeshRenderer>().enabled=false;
   else {var copy=Object.Instantiate(mesh);copy.triangles=keep.ToArray();f.sharedMesh=copy;}
  }
  return count;
 }
 void Cups(){
  int changed=0;
  foreach(var f in GameObject.Find("Interior craft F").GetComponentsInChildren<MeshFilter>()){
   if(!f.name.StartsWith("F Dining porcelain"))continue;
   var mesh=Object.Instantiate(f.sharedMesh);var v=mesh.vertices;
   for(int i=0;i<v.Length;i++){
    var p=f.transform.TransformPoint(v[i]);float s=p.z<Z?-1:1;
    var pivot=V(X+s*.19f,3.3686f,Z+s*.28f);
    // Keep tea, hollow handle and saucer together. Handles point away from the serving dish.
    p=V(X+s*.286f,Y,Z+s*.331f)+Quaternion.Euler(0,s<0?180:0,0)*(p-pivot)*.84f;
    v[i]=f.transform.InverseTransformPoint(p);
   }
   mesh.vertices=v;mesh.RecalculateBounds();mesh.RecalculateNormals();mesh.RecalculateTangents();f.sharedMesh=mesh;changed++;
  }
  if(changed!=3)throw new BuildFailedException("Unexpected dining cup groups: "+changed);
  foreach(int s in new[]{-1,1})Reserve(.286f*s,.331f*s,.19f,.19f);
 }
 void Breakfast(Transform parent){
  var cotton=Finish("Hemstitched flax",0xffffff,.09f);cotton.SetTexture("_BaseMap",Weave());
  var napkin=Finish("Dusty rose cotton",0xb77969,.12f);var ivory=Finish("Rice glaze",0xe8ddc6,.38f);
  var jade=Finish("Celadon rim",0x527f77,.4f);var brass=Finish("Satin brass",0xc89c5a,.38f,.58f);
  var steel=Finish("Brushed cutlery",0xbfc2c3,.52f,.65f);
  var mat=Pad(.434f,.286f,.0035f,.16f);
  var plate=Shape(.211f,.211f,1,new[]{(0f,0f),(.61f,0f),(.68f,.003f),(.91f,.013f),(1f,.021f),(.995f,.024f),(.97f,.025f),(.935f,.024f),(.76f,.012f),(.62f,.009f),(0f,.009f)},120,.005f);
  var rim=Shape(.211f,.211f,1,new[]{(.996f,.0246f),(.975f,.0257f),(.95f,.0251f),(.921f,.0237f)},120,.005f);
  var fold=Shape(.065f,.157f,.22f,new[]{(0f,0f),(.94f,0f),(1f,.002f),(.97f,.004f),(.74f,.005f),(.4f,.0043f),(0f,.004f)});
  var linen=Finish("Blush linen",0xd59e88,.08f);
  var hem=Pad(.056f,.0028f,.0018f);
  var stem=Pad(.011f,.125f,.004f,.42f);
  var spoon=Shape(.032f,.048f,1,new[]{(0f,0f),(.45f,.001f),(.98f,.007f),(1f,.009f),(.92f,.009f),(.55f,.004f),(0f,.002f)},32);
  foreach(int s in new[]{-1,1})foreach(bool side in new[]{false,true}){
   float x=side?s*.283f:0,z=side?0:s*.633f;
   Reserve(x,z,side?.286f:.434f,side?.434f:.286f);
   var q=Quaternion.LookRotation(V(-x,0,-z));var p=V(X+x,Y,Z+z);
   void Put(Material m,Mesh mesh,float dx,float y,float dz,float yaw=0)=>Add(m,mesh,p+q*V(dx,y,dz),q*Quaternion.Euler(0,yaw,0));
   Put(cotton,mat,0,0,0);Put(ivory,plate,0,.0035f,0);Put(jade,rim,0,.0035f,0);
   Put(napkin,fold,-.158f,.0035f,0);Put(linen,fold,-.156f,.00755f,.003f,2);
   Put(ivory,hem,-.157f,.0121f,-.053f,2);Put(ivory,hem,-.157f,.0121f,-.047f,2);
   Put(steel,stem,.151f,.0035f,-.022f);Put(steel,spoon,.151f,.0035f,.061f);
   Put(brass,Pad(.012f,.035f,.002f),.151f,.0075f,-.061f);
  }
  // One low fruit dish replaces the bread board that intersected the old saucer.
  Reserve(0,0,.21f,.336f);
  var center=V(X,Y,Z);var id=Quaternion.identity;
  Add(jade,Shape(.208f,.334f,.86f,new[]{(0f,0f),(.7f,0f),(.8f,.005f),(1f,.036f),(.998f,.041f),(.965f,.042f),(.86f,.021f),(.75f,.010f),(0f,.010f)}),center,id);
  Add(brass,Shape(.208f,.334f,.86f,new[]{(.996f,.0412f),(.98f,.0428f),(.964f,.0422f)}),center,id);
  var red=Finish("Apple skin",0xb6412e,.32f);var amber=Finish("Golden pear",0xdba749,.21f);
  var leaf=Finish("Orchard leaf",0x4d7438,.18f);var wood=Finish("Stem",0x583725);
  var fruit=Shape(.082f,.081f,1,new[]{(0f,.004f),(.45f,.002f),(.72f,.009f),(.94f,.023f),(1f,.045f),(.9f,.063f),(.63f,.075f),(.39f,.076f),(.19f,.071f),(0f,.063f)},40,0,.002f);
  int j=0;
  foreach(var offset in new[]{V(-.039f,.009f,-.045f),V(.044f,.009f,-.030f),V(-.043f,.009f,.045f),V(.040f,.009f,.061f)}){
   var p=center+offset;var q=Quaternion.Euler(0,j*104,0);
   Add(j++%2==0?red:amber,fruit,p,q);
   Add(wood,Shape(.004f,.004f,1,new[]{(1f,0f),(.7f,.025f),(0f,.025f)},10),p+Vector3.up*.064f,q*Quaternion.Euler(12,0,5));
   Add(leaf,Shape(.046f,.018f,1,new[]{(0f,0f),(1f,.002f),(0f,.005f)},16),p+q*V(.017f,.083f,.004f),q*Quaternion.Euler(0,0,13));
  }
  // Cabinet pulls stand off the paint, tied to the existing screw locations.
  var original=GameObject.Find("Estate • fitted joinery").transform.Find("Joinery Brass").GetComponent<MeshFilter>();
  var hardware=Object.Instantiate(original.sharedMesh);
  var vertices=hardware.vertices.Select(original.transform.TransformPoint).ToArray();
  bool OldBar(Vector3 a)=>a.x>10.54f&&a.x<10.61f&&Abs(a.y-3.35f)<.013f&&a.z>22.90f&&a.z<24.73f;
  var indices=hardware.triangles;var retain=new List<int>();
  for(int k=0;k<indices.Length;k+=3){
   if(OldBar(vertices[indices[k]])&&OldBar(vertices[indices[k+1]])&&OldBar(vertices[indices[k+2]]))continue;
   retain.Add(indices[k]);retain.Add(indices[k+1]);retain.Add(indices[k+2]);
  }
  if(retain.Count==indices.Length)throw new BuildFailedException("Missing kitchen pulls");
  hardware.triangles=retain.ToArray();original.sharedMesh=hardware;
  var handle=Shape(.022f,.022f,1,new[]{(0f,-.128f),(.8f,-.128f),(1f,-.125f),(1f,.125f),(.8f,.128f),(0f,.128f)},24);
  var post=Shape(.026f,.026f,1,new[]{(0f,0f),(1f,0f),(.78f,.006f),(.66f,.045f),(0f,.045f)},20);
  foreach(float z in new[]{23.07f,23.82f,24.57f}){
   Add(steel,handle,V(10.557f,3.35f,z),Quaternion.Euler(90,0,0));
   foreach(float side in new[]{-1,1})Add(brass,post,V(10.602f,3.35f,z+side*.106f),Quaternion.Euler(0,0,90));
  }
  foreach(var pair in pieces){
   var go=new GameObject("Breakfast · "+pair.Key.name){layer=parent.gameObject.layer};go.transform.SetParent(parent,true);
   var mesh=new Mesh{name=go.name};mesh.CombineMeshes(pair.Value.ToArray());
   go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=pair.Key;
  }
 }
 public void OnProcessScene(Scene scene,BuildReport report){
  if(scene.path!="Assets/Scenes/Home3DEstate.unity")return;
  pieces.Clear();places.Clear();
  var root=GameObject.Find("I everyday dining").transform;
  int h=Cut(GameObject.Find("Interior decor H").transform.Find("Kitchen and dining"),true),i=Cut(root,false);
  if(h<100||i<100)throw new BuildFailedException("Unexpected table geometry");
  Cups();Breakfast(root);
  Debug.Log($"BREAKFAST28 old triangles={h}+{i} separate footprints={places.Count} top={Y}");
 }
}

