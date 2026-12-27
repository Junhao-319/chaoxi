using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using static UnityEngine.Mathf;
// R30 residence fit-out: transient Player scene, original scene and source models untouched.
public sealed class HomeResidence30 : IProcessSceneWithReport {
 public int callbackOrder=>95;
 public void OnProcessScene(Scene scene,BuildReport report){if(scene.path=="Assets/Scenes/Home3DEstate.unity")HomeRoomFinish26.Residence30();}
}
public sealed partial class HomeRoomFinish26{
 static Texture2D Wood30(){
  const int w=512,h=256;var t=new Texture2D(w,h,TextureFormat.RGBA32,true){name="R30 quartersawn ash, longitudinal grain",anisoLevel=8};var data=new Color32[w*h];
  for(int y=0;y<h;y++)for(int x=0;x<w;x++){float u=x/(float)w,v=y/(float)h;float grain=Sin(v*82f+5.6f*PerlinNoise(u*2.6f,v*10.3f)+.7f*Sin(u*8+v*6));
   float med=PerlinNoise(u*6.7f,v*18.9f),fine=PerlinNoise(u*23f,v*102f);float band=1-.041f*Pow(Clamp01((grain+.18f)*1.15f),6);float d=(.91f+.10f*med+.040f*fine)*band;
   Color c=Tone(0xc2a37e)*d;c.a=1;data[y*w+x]=c;}
  t.SetPixels32(data);t.Apply(true,true);return t;
 }
 static Texture2D Textile30(int kind){
  const int w=512,h=640;var t=new Texture2D(w,h,TextureFormat.RGBA32,true){name="R30 woven tailoring "+kind,anisoLevel=6};var data=new Color32[w*h];
  Color bg=Tone(new[]{0xbdbfa6,0xb8c3b9,0xb8a58b,0xa6b7ad,0xb4b4a1}[kind]), dark=Tone(new[]{0x637b75,0x83948a,0x8c6e59,0x536f69,0x64756c}[kind]), silk=Tone(0xe5d7bf), clay=Tone(0xb07c66);
  for(int j=0;j<h;j++)for(int i=0;i<w;i++){
   int di=Min(i,w-1-i),dj=Min(j,h-1-j);int d=Min(di,dj),k=di<dj?j:i;Color c=bg;
   if(kind==1){if(d<5||d>=15&&d<18)c=dark;else if(d<30)c=Color.Lerp(bg,dark,.32f);else if(i%9<2)c=Color.Lerp(bg,dark,.11f);}
   else if(kind==4){if(d<5)c=dark;if(d>=10&&d<14)c=silk;if(d>20){float a=Abs((i%48)-24),b=Abs((j%48)-24);if(a<2||b<2)c=Color.Lerp(bg,dark,.18f);if(a<3&&b<3)c=Color.Lerp(bg,dark,.35f);}}
   else if(kind<3){if(d<3||d>=9&&d<13||d>=34&&d<37)c=dark;
    if(d>=18&&d<=30){int z=Abs((k+2)%30-15);if(z+Abs(d-24)<9)c=Color.Lerp(dark,silk,.67f);if(z+Abs(d-24)<4)c=clay;}
    if(d>43){int row=j/57;int a=Abs((i+(row%2)*29)%58-29),b=Abs(j%57-28);if((a+b<3)||(a<2&&b<6))c=Color.Lerp(bg,dark,.35f);}
   }else{
    if(d<6)c=dark;if(d>=9&&d<12)c=Color.Lerp(bg,silk,.72f);
    if(d>18&&((i+j/40)%13==0||(i+j/40)%13==1))c=Color.Lerp(bg,dark,.11f);
   }
   float thread=.956f+.03f*Cos(i*PI+j*.17f)+.022f*Sin(j*PI)+.018f*PerlinNoise(i*.17f,j*.52f);
   if(kind==1)thread-=.034f*(1+Cos(i*1.8f));
   c*=thread;c.a=1;data[j*w+i]=c;}
  t.SetPixels32(data);t.Apply(true,true);return t;
 }
 static Vector3 Local30(Transform a,Vector3 w)=>Quaternion.Inverse(a.rotation)*(w-a.position);
 static Vector3 World30(Transform a,Vector3 w)=>a.position+a.rotation*w;
 static Bounds MeshRange30(Transform a,MeshFilter f){var p=f.sharedMesh.vertices.Select(f.transform.TransformPoint).Select(s=>Local30(a,s)).ToArray();var b=new Bounds(p[0],Vector3.zero);foreach(var v in p)b.Encapsulate(v);return b;}
 static void AxisWood30(Transform owner,MeshFilter f,Material wood,Material panel,Material brass,bool door){
  var src=f.sharedMesh;var m=UnityEngine.Object.Instantiate(src);var vertices=m.vertices;var p=vertices.Select(f.transform.TransformPoint).Select(q=>Local30(owner,q)).ToArray();var uv=new Vector2[vertices.Length];
  var sums=new Dictionary<int,float>();var tris=m.triangles;
  for(int i=0;i<tris.Length;i+=3){int a=tris[i],b=tris[i+1],d=tris[i+2];var n=Vector3.Cross(p[b]-p[a],p[d]-p[a]);float z=(p[a].z+p[b].z+p[d].z)/3;
   if(z>.1f&&Abs(n.normalized.z)>.98f){int key=RoundToInt(z*1000);sums.TryGetValue(key,out float sum);sums[key]=sum+n.magnitude*.5f;}}
  float plane=0;
  if(sums.Count>0){
   // Imported door faces include multiple adjacent 1-mm quantization bins, not
   // one perfect plane. Aggregate nearby triangles so the logical outer face wins.
   float Near(int z)=>sums.Where(k=>Abs(k.Key-z)<=2).Sum(k=>k.Value);
   float peak=sums.Keys.Max(z=>Near(z));
   float broad=sums.Values.Max();
   var possible=sums.Where(k=>k.Value>broad*.18f && Near(k.Key)>peak*.55f).ToArray();
   if(possible.Length==0)throw new BuildFailedException("Missing broad panel face");
   int faceKey=possible.Max(k=>k.Key);float sum=Near(faceKey);
   plane=sums.Where(k=>Abs(k.Key-faceKey)<=2).Sum(k=>k.Key*k.Value)/sum*.001f;
  }
  var normal=m.normals;
  for(int i=0;i<p.Length;i++){var n=normal.Length==p.Length?Quaternion.Inverse(owner.rotation)*f.transform.TransformDirection(normal[i]):Vector3.forward;
    uv[i]=Abs(n.y)>.61f?new Vector2(p[i].x*1.22f,p[i].z*3.80f):Abs(n.x)>.75f?new Vector2(p[i].y*1.18f,p[i].z*3.7f):new Vector2(p[i].y*1.22f,p[i].x*2.85f);}
  m.uv=uv;
  if(!door){f.GetComponent<MeshRenderer>().sharedMaterial=wood;m.RecalculateTangents();f.sharedMesh=m;return;}
  var main=new List<int>();var insert=new List<int>();var metal=new List<int>();var box=MeshRange30(owner,f);
  for(int i=0;i<tris.Length;i+=3){int a=tris[i],b=tris[i+1],d=tris[i+2];var v=(p[a]+p[b]+p[d])/3;var cross=Vector3.Cross(p[b]-p[a],p[d]-p[a]).normalized;
   bool face=plane>.1f&&Abs(v.z-plane)<.003f&&Abs(cross.z)>.95f;
   bool handle=plane>.1f&&v.z>plane+.008f&&v.z>box.max.z-.040f&&Abs(v.x-box.center.x)<box.size.x*.46f&&v.y>box.min.y+.025f&&v.y<box.max.y-.025f;
   (handle?metal:face?insert:main).AddRange(new[]{a,b,d});}
  m.subMeshCount=3;m.SetTriangles(main,0);m.SetTriangles(insert,1);m.SetTriangles(metal,2);m.RecalculateTangents();f.sharedMesh=m;f.GetComponent<MeshRenderer>().sharedMaterials=new[]{wood,panel,brass};
  if(plane<.1f||insert.Count<6||metal.Count>tris.Length*.72f)throw new BuildFailedException("R30 cabinet lacked measured front panel "+f.name);
  // Full real door frame, inset on the measured face and behind the original metal handle.
  var g=new Trim(f.transform);var a0=MeshRange30(owner,f);float cx=a0.center.x,cy=a0.center.y;
  float wx=a0.size.x-.062f,hy=a0.size.y-.062f;bool drawer=f.name.Contains("drawer");if(drawer)hy=a0.size.y-.032f;
  if(wx>.08f&&hy>.04f){
   float z=plane+.008f,wi=drawer?.008f:.013f;
   foreach(int k in new[]{-1,1}){
    g.Part(wood,World30(owner,V(cx+k*wx*.5f,cy,z)),V(wi,hy,.010f),false,owner.rotation);
    g.Part(wood,World30(owner,V(cx,cy+k*hy*.5f,z)),V(wx+wi,wi,.010f),false,owner.rotation);
   }g.Save();
  }
  // Separate the four original real parts from a near-coincident fixed body. Keep their pivots, children and collision envelope.
  f.transform.position+=owner.forward*.010f;
  Debug.Log($"CABINET30 {f.name} front={plane:F3} panelTriangles={insert.Count/3} metalTriangles={metal.Count/3} faceOffset=.010");
 }
 static float Shelf30(Transform owner,MeshFilter body,float x,float z,float low,float high){
  var p=body.sharedMesh.vertices.Select(body.transform.TransformPoint).Select(w=>Local30(owner,w)).ToArray();var t=body.sharedMesh.triangles;float y=0;
  for(int i=0;i<t.Length;i+=3){var a=p[t[i]];var b=p[t[i+1]]-a;var c=p[t[i+2]]-a;if(a.y<low||a.y>high||Abs(b.y)>.003f||Abs(c.y)>.003f)continue;var n=Vector3.Cross(b,c);if(n.y<.000001f)continue;var q=V(x,0,z)-a;float u=Vector3.Cross(q,c).y/n.y,v=Vector3.Cross(b,q).y/n.y;if(u>=0&&v>=0&&u+v<=1)y=Max(y,a.y);}
  return y;
 }

 static void FamilyCabinets30(){
  var wood=Finish("R30 warm ash frame",Color.white,.27f);wood.SetTexture("_BaseMap",Wood30());
  var leaf=Finish("R30 hand rubbed moss lacquer",Tone(0xb0b3a0),.22f);
  var porcelain=Finish("R30 hand rubbed oat paint",Tone(0xd3c1a5),.24f);
  var metal=Finish("R30 burnished brass fittings",Tone(0xbb925c),.37f,.72f);
  var books=new[]{Finish("R30 oak linen",Tone(0xa58a6e),.24f),Finish("R30 sage book cloth",Tone(0x6d8178),.20f),Finish("R30 rose cloth",Tone(0xb57d6e),.22f),Finish("R30 indigo cloth",Tone(0x4d6370),.19f)};
  int roots=0,parts=0,filled=0;
  foreach(Transform owner in GameObject.Find("Studio • collected furniture").transform){
   if(owner.name!="Collection • chinese_cabinet")continue;roots++;
   var fs=owner.GetComponentsInChildren<MeshFilter>();var body=fs.Single(f=>f.name=="model(Clone)");
   foreach(var f in fs.Where(f=>f.name.StartsWith("chinese_cabinet_"))){bool door=f.name.Contains("door")||f.name.Contains("drawer");if(door){AxisWood30(owner,f,wood,roots%2==0?leaf:porcelain,metal,true);parts++;}}
   AxisWood30(owner,body,wood,leaf,metal,false);
   // The study's cabinet had visibly empty upper bays. Place bindings on measured broad shelf supports,
   // not on an estimated floating plane; leave the existing bedroom, living and kitchen contents.
   if(Abs(owner.position.x+7.31f)<.11f){
    var g=new Trim(owner);float prior=0;foreach(var band in new[]{(1.25f,1.75f),(1.77f,2.30f)}){
     float y=Shelf30(owner,body,-.20f,.04f,band.Item1,band.Item2);
     if(y<=prior+.05f)continue;prior=y;float x=-.34f;
     for(int i=0;i<5;i++){float w=.044f+.009f*(i%3),h=.17f+.014f*(i%4);float z=.04f;
      if(Abs(Shelf30(owner,body,x+w*.5f,z,y-.006f,y+.006f)-y)>.005f)continue;
      g.Part(books[(i+filled)%4],World30(owner,V(x+w*.5f,y+h*.5f,z)),V(w,h,.17f),false,owner.rotation);
      g.Part(porcelain,World30(owner,V(x+w*.5f,y+h-.006f,z)),V(w-.008f,.003f,.152f),false,owner.rotation);
      g.Part(metal,World30(owner,V(x+w*.5f,y+.044f,z+.087f)),V(w-.008f,.004f,.003f),false,owner.rotation);
      x+=w+.008f;filled++;}
    }g.Save();
   }
 
  }if(roots!=4||parts!=16)throw new BuildFailedException($"Unexpected cabinet family {roots} {parts}");
  Debug.Log($"CABINET30 family={roots} independentlyFittedDoorDrawerParts={parts} measuredShelfBooks={filled}");
 }
 static void Reweave30(string room,string[] labels,Vector4[] rectangles,int kind){
  var root=GameObject.Find(room);if(!root)return;var tex=Textile30(kind);var fabric=Cloth("R30 "+room+" woven field",0xffffff,tex);int count=0;
  foreach(var r in root.GetComponentsInChildren<MeshRenderer>()){
   if(!labels.Contains(r.name)||r.bounds.min.y<2.57f||r.bounds.max.y>2.66f)continue;
   var f=r.GetComponent<MeshFilter>();var mesh=UnityEngine.Object.Instantiate(f.sharedMesh);var v=mesh.vertices;var uv=new Vector2[v.Length];
   for(int i=0;i<v.Length;i++){var p=r.transform.TransformPoint(v[i]);
    var rect=rectangles.OrderBy(box=>Pow((p.x-box.x)/box.z,2)+Pow((p.z-box.y)/box.w,2)).First();
    uv[i]=new Vector2((p.x-rect.x)/rect.z+.5f,(p.z-rect.y)/rect.w+.5f);
   }
   mesh.uv=uv;f.sharedMesh=mesh;r.sharedMaterial=fabric;count++;
  }Debug.Log($"RUG30 {room} fieldMeshes={count}");
 }
 static void PersonalDesk30(){
  var root=GameObject.Find("Cottage • writing nook").transform;
  var desk=root.Find("Wood").GetComponent<MeshFilter>();if(Abs(desk.GetComponent<Renderer>().bounds.center.x+4.5761f)>.03f)throw new BuildFailedException("Changed study desk");
  var wood=Finish("R30 natural amber ash writing surface",Color.white,.26f);wood.SetTexture("_BaseMap",Wood30());
  var m=UnityEngine.Object.Instantiate(desk.sharedMesh);var v=m.vertices;var n=m.normals;var uv=new Vector2[v.Length];var face=new List<int>();var edge=new List<int>();var t=m.triangles;
  var edgeWood=Finish("R30 matched dark end-grain and lipping",Tone(0x9a7960),.27f);
  for(int i=0;i<v.Length;i++){var p=desk.transform.TransformPoint(v[i]);var norm=desk.transform.TransformDirection(n[i]);uv[i]=p.y>3.32f?new Vector2(p.x*1.27f,p.z*3.18f):new Vector2(p.y*1.6f,(p.x+p.z)*3.8f);}
  for(int i=0;i<t.Length;i+=3){var nn=desk.transform.TransformDirection((n[t[i]]+n[t[i+1]]+n[t[i+2]])/3);var p=desk.transform.TransformPoint((v[t[i]]+v[t[i+1]]+v[t[i+2]])/3);
   (p.y>3.32f&&Abs(nn.y)<.6f?edge:face).AddRange(new[]{t[i],t[i+1],t[i+2]});}
  m.uv=uv;m.subMeshCount=2;m.SetTriangles(face,0);m.SetTriangles(edge,1);m.RecalculateTangents();desk.sharedMesh=m;desk.GetComponent<MeshRenderer>().sharedMaterials=new[]{wood,edgeWood};
  // Real lipped shelf and wooden apron; within the desk's original footprint, above knee clearance.
  var g=new Trim(root);var dark=Finish("R30 drawer rail walnut",Tone(0x80624a),.27f);
  var brass=Finish("R30 drawer brass",Tone(0xbf9c6b),.38f,.72f);
  g.Part(dark,V(-4.5761f,3.321f,22.449f),V(1.72f,.032f,.017f));g.Part(wood,V(-4.5761f,3.290f,22.46f),V(1.64f,.026f,.022f));
  foreach(int k in new[]{-1,1})g.Part(wood,V(-4.5761f+k*.846f,3.329f,22.876f),V(.017f,.040f,.811f));
  g.Part(edgeWood,V(-4.5761f,3.275f,22.517f),V(.48f,.050f,.165f));
  g.Part(dark,V(-4.5761f,3.266f,22.428f),V(.43f,.041f,.020f));
  g.Rod(brass,V(-4.624f,3.268f,22.414f),V(-4.528f,3.268f,22.414f),.008f);
  g.Save();
  var study=GameObject.Find("Study and creative desk").transform;var mat=study.Find("Sage cloth").GetComponent<MeshRenderer>();Dress(mat,Cloth("R30 bound olive desktop linen",0xffffff,Textile30(3)),true);
  var matb=mat.bounds;var binding=new Trim(study);foreach(int sign in new[]{-1,1}){
   binding.Part(brass,V(matb.center.x+sign*(matb.extents.x-.008f),matb.max.y+.0006f,matb.max.z-.009f),V(.009f,.002f,.011f));}
  binding.Save();
  var chair=root.GetComponentsInChildren<MeshRenderer>().FirstOrDefault(r=>r.name=="model(Clone)"&&r.bounds.center.z<22.3f);
  if(chair){var mats=chair.sharedMaterials;for(int i=0;i<mats.Length;i++)if(mats[i].name.Contains("upholstery")){mats[i]=Cloth("R30 grain linen chair",0xd4c1a7,Textile(false,false));}chair.sharedMaterials=mats;}
  foreach(var l in UnityEngine.Object.FindObjectsByType<Light>()){
   var p=l.transform.position;if(l.name=="I aperture diffuse return"&&Abs(p.x+5.84f)<.08f){
    l.color=Tone(0xf1f4ef);l.transform.rotation=Quaternion.LookRotation(V(.20f,.27f,-1));l.intensity=3.8f;}
   if(l.name!="Candlelight")continue;
   if(Abs(p.x+5.2161f)<.04f&&Abs(p.z-22.936f)<.04f){l.color=Tone(0xffe4c5);l.useColorTemperature=true;l.colorTemperature=3450;l.intensity=1.06f;l.range=3.5f;}
   if(Abs(p.x+3.65f)<.05f&&Abs(p.z-23.01f)<.05f){l.type=LightType.Spot;l.transform.rotation=Quaternion.LookRotation(V(-.25f,-1,.14f));l.spotAngle=130;l.innerSpotAngle=70;l.color=Tone(0xffe6c7);l.intensity=3.45f;l.range=5.1f;}
  }
  Debug.Log("STUDY30 real desk surface, satin lipping, apron and unchanged desk/chair/lamp positions");
 }
 public static void Residence30(){
  FamilyCabinets30();PersonalDesk30();
  string h="Study and creative desk";Reweave30(h,new[]{"Wool main"},new[]{new Vector4(-4.55f,22.07f,3.16f,3.45f),new Vector4(-2.31f,25.84f,3.01f,2.27f),new Vector4(1.08f,24.76f,2.93f,3.17f)},0);
  Reweave30("Bathroom spa linen",new[]{"Wool main"},new[]{new Vector4(-15.61f,11.37f,.93f,2.98f),new Vector4(-20.20f,14.18f,1.03f,2.06f)},1);
  Reweave30("Laundry folding station",new[]{"Wool main"},new[]{new Vector4(8.65f,14.75f,1.37f,2.83f)},4);
  Reweave30("Waterside tea terrace",new[]{"Wool main"},new[]{new Vector4(8.42f,8.67f,2.93f,2.54f)},2);
  Physics.SyncTransforms();
 }
}