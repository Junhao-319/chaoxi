using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;

// Residence material identity and a fitted, usable linen nook. Operates on
// the transient Player scene, not imported models, base scene, or character.
public sealed class HomeInterior34:IProcessSceneWithReport{
 public int callbackOrder=>98;
 public static void Preflight(){UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Home3DEstate.unity");HomeRoomFinish26.Finish34();Debug.Log("R34_EDITOR_PREFLIGHT passed no scene save");}
 public void OnProcessScene(Scene scene,BuildReport report){if(scene.path=="Assets/Scenes/Home3DEstate.unity")HomeRoomFinish26.Finish34();}
}
public sealed partial class HomeRoomFinish26{
 static Texture2D Weave34(){
  const int w=512,h=384;var t=new Texture2D(w,h,TextureFormat.RGBA32,true){name="R34 oat and dried rose woven ticking",anisoLevel=6};var data=new Color32[w*h];
  Color oat=Tone(0xe2d2bd),rose=Tone(0xb17a76),sage=Tone(0x647f70);
  for(int j=0;j<h;j++)for(int i=0;i<w;i++){
   float u=i/(float)(w-1),v=j/(float)(h-1);int dx=Min(i,w-1-i),dz=Min(j,h-1-j);int edge=Min(dx,dz);
   var c=oat;if(edge<8)c=Color.Lerp(oat,rose,.60f);if(edge>=9&&edge<12)c=sage;
   if(edge>22){float grid=Abs((i%64)-32);if(grid<1)c=Color.Lerp(oat,rose,.24f);if(grid<4&&Abs((j%48)-24)<6)c=Color.Lerp(oat,sage,.20f);}
   float yarn=.955f+.034f*Cos(i*PI+j*.3f)+.022f*Sin(j*PI+i*.21f)+.022f*PerlinNoise(u*70,v*104);c*=yarn;c.a=1;data[j*w+i]=c;
  }t.SetPixels32(data);t.Apply(true,true);return t;
 }
 static Material Coat34(Material original,string name,Color tint,float gloss){
  var m=new Material(original){name=name};var c=m.color;c.r*=tint.r;c.g*=tint.g;c.b*=tint.b;m.color=c;
  if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",gloss);if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",0);
  return m;
 }
 static Material Palette34(Vector3 p){
  // Reserved for actual identified painted furniture; natural hand-rubbed
  // neutrals rather than an indiscriminate pink wash.
  return null;
 }
 static int PaintFamily34(){
  var group=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SingleOrDefault(g=>g.name.StartsWith("Studio")&&g.name.EndsWith("collected furniture"));if(!group)throw new BuildFailedException("R34 cabinet family missing");
  var brass=Finish("R34 brushed antique honey brass",Tone(0xa88858),.39f,.70f);int owners=0,parts=0,knobs=0,faces=0;
  var cache=new Dictionary<(Material,int,bool),Material>();
  foreach(Transform owner in group.transform){
   if(!owner.name.StartsWith("Collection")||(!owner.name.EndsWith("painted_wooden_cabinet")&&!owner.name.EndsWith("painted_wooden_cabinet_02")))continue;
   var fs=owner.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.sharedMesh&&f.GetComponent<MeshRenderer>()).ToArray();Debug.Log("R34_MATCH "+owner.name+" meshes="+string.Join("|",fs.Select(f=>f.name+":"+f.sharedMesh.isReadable)));
   var body=fs.FirstOrDefault(f=>f.name=="painted_wooden_cabinet"||f.name=="painted_wooden_cabinet_02");
   if(!body)continue;var box=body.GetComponent<Renderer>().bounds;var doors=fs.Where(f=>f.name.Contains("_door")).ToArray();if(doors.Length==0)continue;
   var avg=doors.Select(x=>x.GetComponent<Renderer>().bounds.center).Aggregate(Vector3.zero,(a,b)=>a+b)/doors.Length;
   var dir=avg-box.center;dir.y=0;var front=Abs(dir.x)>Abs(dir.z)?Vector3.right*Sign(dir.x):Vector3.forward*Sign(dir.z);
   if(dir.sqrMagnitude<.006f)throw new BuildFailedException("R34 cabinet forward ambiguous");
   Vector3 at=box.center;int zone=at.x< -13&&at.z<17.34f?0:at.x< -7&&at.z>17.34f?1:at.z>17.34f&&at.x<3.5f?2:at.z>17.34f?3:4;
   Color[] tones={new Color(.77f,.90f,.79f),new Color(.99f,.87f,.83f),new Color(.93f,.93f,.83f),new Color(.83f,.92f,.78f),new Color(1.02f,.98f,.90f)};
   Material M(Material origin,bool leaf){var key=(origin,zone,leaf);if(!cache.TryGetValue(key,out var m)){var tint=leaf?tones[zone]:Color.Lerp(Color.white,tones[zone],.42f);m=Coat34(origin,"R34 "+zone+" "+(leaf?"matte inset enamel":"hand-oiled casing"),tint,leaf?.18f:.25f);cache.Add(key,m);}return m;}
   foreach(var f in fs){
    var r=f.GetComponent<MeshRenderer>();var old=r.sharedMaterials;if(old.Length!=1||!old[0]||(!f.name.Contains("_door")&&!f.name.Contains("_drawer")&&f!=body))continue;
    var origin=old[0];if(f==body){r.sharedMaterial=M(origin,false);continue;}
    var mesh=f.sharedMesh;var v=mesh.vertices;var world=v.Select(f.transform.TransformPoint).ToArray();var tri=mesh.triangles;
    // Weld only for detecting physical hardware islands, never move the mesh.
    int[] parent=Enumerable.Range(0,v.Length).ToArray();int Find(int p){while(parent[p]!=p){parent[p]=parent[parent[p]];p=parent[p];}return p;}
    void Join(int a,int b){a=Find(a);b=Find(b);if(a!=b)parent[b]=a;}
    var keys=new Dictionary<Vector3Int,int>();for(int k=0;k<v.Length;k++){var key=new Vector3Int(RoundToInt(world[k].x*10000),RoundToInt(world[k].y*10000),RoundToInt(world[k].z*10000));if(keys.TryGetValue(key,out int prior))Join(k,prior);else keys[key]=k;}
    for(int k=0;k<tri.Length;k+=3){Join(tri[k],tri[k+1]);Join(tri[k],tri[k+2]);}
    var ranges=new Dictionary<int,Bounds>();var maxd=new Dictionary<int,float>();var mind=new Dictionary<int,float>();
    for(int i=0;i<v.Length;i++){int id=Find(i);float d=Vector3.Dot(world[i],front);if(!ranges.TryGetValue(id,out var b)){ranges[id]=new Bounds(world[i],Vector3.zero);maxd[id]=mind[id]=d;}else{b.Encapsulate(world[i]);ranges[id]=b;maxd[id]=Max(maxd[id],d);mind[id]=Min(mind[id],d);}}
    var part=r.bounds;var hist=new Dictionary<int,float>();
    for(int i=0;i<tri.Length;i+=3){var a=world[tri[i]];var b=world[tri[i+1]];var d=world[tri[i+2]];Vector3 n=Vector3.Cross(b-a,d-a);float area=n.magnitude*.5f;if(area<.00001f||Vector3.Dot(n.normalized,front)<.80f)continue;int key=RoundToInt(Vector3.Dot((a+b+d)/3,front)*1000);hist.TryGetValue(key,out float total);hist[key]=total+area;}
    if(hist.Count==0){r.sharedMaterial=M(origin,true);parts++;continue;}
    float broad=hist.OrderByDescending(x=>x.Value).First().Key*.001f;
    var hardware=new HashSet<int>();
    foreach(var a in ranges){var sz=a.Value.size;float wd=Abs(front.x)>.5f?sz.z:sz.x,depth=Abs(front.x)>.5f?sz.x:sz.z;
     float y=a.Value.center.y;float side=Abs(front.x)>.5f?Abs(a.Value.center.z-part.center.z):Abs(a.Value.center.x-part.center.x);float broadWidth=Abs(front.x)>.5f?part.size.z:part.size.x;
     if(wd>.008f&&wd<.26f&&sz.y>.007f&&sz.y<.16f&&depth<.13f&&maxd[a.Key]>broad+.009f&&side<broadWidth*.49f&&y>part.min.y+.018f&&y<part.max.y-.012f)hardware.Add(a.Key);
    }
    var face=new List<int>();var trim=new List<int>();var metal=new List<int>();
    for(int i=0;i<tri.Length;i+=3){int a=tri[i],b=tri[i+1],d=tri[i+2];Vector3 n=Vector3.Cross(world[b]-world[a],world[d]-world[a]).normalized;float facing=Vector3.Dot(n,front);float p=Vector3.Dot((world[a]+world[b]+world[d])/3,front);
     var list=hardware.Contains(Find(a))?metal:facing>.86f&&p>broad-.024f?face:trim;list.AddRange(new[]{a,b,d});
    }
    float GeoArea(List<int> idx){float area=0;for(int i=0;i<idx.Count;i+=3)area+=.5f*Vector3.Cross(world[idx[i+1]]-world[idx[i]],world[idx[i+2]]-world[idx[i]]).magnitude;return area;}float metalArea=GeoArea(metal),allArea=metalArea+GeoArea(face)+GeoArea(trim);if(metalArea>allArea*.075f){Debug.Log("R34_SKIP_AMBIGUOUS_HARDWARE "+f.name+" surfaceRatio="+(metalArea/allArea).ToString("F4"));trim.AddRange(metal);metal.Clear();hardware.Clear();}
    var m=UnityEngine.Object.Instantiate(mesh);m.name=mesh.name+" R34 separated actual finish";m.subMeshCount=3;m.SetTriangles(trim,0);m.SetTriangles(face,1);m.SetTriangles(metal,2);m.bounds=mesh.bounds;f.sharedMesh=m;r.sharedMaterials=new[]{M(origin,false),M(origin,true),brass};
    knobs+=hardware.Count;faces+=face.Count/3;parts++;
    Debug.Log($"R34_CABINET_PART zone={zone} at={at.ToString("F2")} {f.name} panel={face.Count/3} hardwareIslands={hardware.Count} brassFaces={metal.Count/3}");
   }
   owners++;
  }
  if(owners<7||parts<20||faces<100||knobs<2)throw new BuildFailedException($"R34 family too small owners={owners} parts={parts} panels={faces} knobs={knobs}");
  Debug.Log($"R34_PAINT_FAMILY owners={owners} parts={parts} physicalFaceTriangles={faces} knobHardwareIslands={knobs} preservePivots=True");return owners;
 }
 static float Shelf34(MeshFilter f,float x,float z,float bottom,float top){
  var v=f.sharedMesh.vertices.Select(f.transform.TransformPoint).ToArray();var tr=f.sharedMesh.triangles;float y=bottom-1;
  for(int i=0;i<tr.Length;i+=3){var a=v[tr[i]];var b=v[tr[i+1]]-a;var c=v[tr[i+2]]-a;var n=Vector3.Cross(b,c);if(n.y<.0000003f)continue;
   var q=V(x,0,z)-a;float u=Vector3.Cross(q,c).y/n.y,w=Vector3.Cross(b,q).y/n.y;if(u<-.0001f||w<-.0001f||u+w>1.0001f)continue;float h=a.y+u*b.y+w*c.y;if(h>=bottom&&h<=top)y=Max(y,h);
  }return y;
 }
 static float Wall34(float x,float y){
  var home=GameObject.Find("Cedar cottage");var p=V(x,y,12.72f);var d=Vector3.back;float nearest=2;
  foreach(var f in home.GetComponentsInChildren<MeshFilter>()){
   if(f.name!="Limewash"||!f.sharedMesh||!f.sharedMesh.isReadable||!f.transform.parent.name.Contains("cedar and ivory"))continue;
   var v=f.sharedMesh.vertices.Select(f.transform.TransformPoint).ToArray();var tr=f.sharedMesh.triangles;
   for(int i=0;i<tr.Length;i+=3){var a=v[tr[i]];var b=v[tr[i+1]]-a;var c=v[tr[i+2]]-a;var h=Vector3.Cross(d,c);float det=Vector3.Dot(b,h);if(Abs(det)<.000001f)continue;var s=p-a;float u=Vector3.Dot(s,h)/det;var q=Vector3.Cross(s,b);float w=Vector3.Dot(d,q)/det,t=Vector3.Dot(c,q)/det;if(u<0||w<0||u+w>1||t<=0||t>nearest)continue;nearest=t;}
  }return nearest<1.5f?p.z-nearest:-100;
 }
 static GameObject Render34(Transform root,string name,Mesh mesh,Material mat,Vector3 world,Quaternion q=default){
  var g=new GameObject(name){layer=13};g.transform.SetParent(root,false);g.transform.SetPositionAndRotation(world,q==default?Quaternion.identity:q);g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=mat;return g;
 }
 // A real closed, chamfered rectangular board; plane is XY, depth Z.
 static Mesh Board34(float width,float height,float depth,float radius){
  var v=new List<Vector3>();var uv=new List<Vector2>();var tr=new List<int>();const int N=32;
  foreach(var z in new[]{-depth*.5f,-depth*.5f+.004f,depth*.5f-.004f,depth*.5f}){
   float inset=Abs(z)>depth*.5f-.002f?.004f:0;
   for(int c=0;c<4;c++)for(int j=0;j<8;j++){
    float angle=(c*90+j*90f/7)*Deg2Rad;float cx=Sign(Cos((c*90+45)*Deg2Rad))*(width*.5f-radius),cy=Sign(Sin((c*90+45)*Deg2Rad))*(height*.5f-radius);
    float x=cx+(radius-inset)*Cos(angle),y=cy+(radius-inset)*Sin(angle);v.Add(V(x,y,z));uv.Add(new Vector2(x/width+.5f,y/height+.5f));
   }
  }
  for(int r=1;r<4;r++)for(int j=0;j<N;j++){int a=(r-1)*N+j,b=(r-1)*N+(j+1)%N,c=r*N+(j+1)%N,d=r*N+j;tr.AddRange(new[]{a,b,c,a,c,d});}
  for(int j=1;j<N-1;j++){tr.AddRange(new[]{0,j+1,j,3*N,3*N+j,3*N+j+1});}
  var mesh=new Mesh{name="R34 measured beveled furniture panel"};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(tr,0);mesh.RecalculateNormals();mesh.RecalculateTangents();return mesh;
 }
 static Mesh Towel34(float w,float h,int seed){
  const int nx=36,ny=48;var v=new List<Vector3>();var uv=new List<Vector2>();var tr=new List<int>();
  for(int side=0;side<2;side++)for(int j=0;j<=ny;j++)for(int i=0;i<=nx;i++){
   float u=i/(float)nx,t=j/(float)ny,x=(u-.5f)*w*(.92f+.08f*t);float y=-h*t+.007f*Sin(u*10+seed)*t*t;
   float z=.018f+.024f*Sin(u*PI*3+seed)*(1-.45f*t)+.013f*Sin(u*PI*7+t*4)*t+.014f*Sin(t*PI);
   z+=side*.0017f;v.Add(V(x,y,z));uv.Add(new Vector2(u,t));int k=v.Count-1;
   if(i*j>0){int a=k-nx-2,b=k-1,c=k,d=k-nx-1;tr.AddRange(side==0?new[]{a,c,b,a,d,c}:new[]{a,b,c,a,c,d});}
  }
  int n=(nx+1)*(ny+1);void Edge(int a,int b){tr.AddRange(new[]{a,b,b+n,a,b+n,a+n});}
  for(int i=0;i<nx;i++){Edge(i,i+1);Edge(n-(nx+1)+i+1,n-(nx+1)+i);}for(int j=0;j<ny;j++){Edge((j+1)*(nx+1),j*(nx+1));Edge(j*(nx+1)+nx,(j+1)*(nx+1)+nx);}
  var m=new Mesh{name="R34 wrapped and hemmed linen"};m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(tr,0);m.RecalculateNormals();m.RecalculateTangents();return m;
 }
 static Mesh Shade34(){
  var profile=new[]{new Vector2(.042f,.08f),new Vector2(.066f,.065f),new Vector2(.096f,.015f),new Vector2(.121f,-.062f),new Vector2(.121f,-.070f),new Vector2(.113f,-.070f),new Vector2(.113f,-.062f),new Vector2(.089f,.016f),new Vector2(.060f,.065f),new Vector2(.037f,.075f)};
  const int N=64;var v=new List<Vector3>();var uv=new List<Vector2>();var tr=new List<int>();
  for(int j=0;j<profile.Length;j++)for(int i=0;i<=N;i++){float a=i*2*PI/N,r=profile[j].x*(1+.026f*Cos(a*16));v.Add(V(r*Cos(a),profile[j].y,r*Sin(a)));uv.Add(new Vector2(i/(float)N,j/(float)(profile.Length-1)));int k=v.Count-1;if(i*j>0)tr.AddRange(new[]{k-N-2,k-1,k,k-N-2,k,k-N-1});}
  var m=new Mesh{name="R34 fluted opal ceramic shade, rolled lip"};m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(tr,0);m.RecalculateNormals();m.RecalculateTangents();return m;
 }
 static void Linen34(){
  var group=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().Single(g=>g.name.StartsWith("Studio")&&g.name.EndsWith("collected furniture")).transform;
  var bench=group.Cast<Transform>().Single(t=>t.name.StartsWith("Collection")&&t.name.EndsWith("painted_wooden_bench")&&Abs(t.position.x-9.34f)<.12f&&Abs(t.position.z-12.25f)<.12f);
  var bf=bench.GetComponentInChildren<MeshFilter>();var bounds=bf.GetComponent<Renderer>().bounds;
  if(Abs(bounds.size.x-1.54f)>.03f||Abs(bounds.size.z-.6564f)>.03f)throw new BuildFailedException("R34 measured linen bench drift");
  float cx=9.34f,cz=12.34f;var samples=new List<float>();foreach(float x in new[]{cx-.57f,cx,cx+.57f})foreach(float z in new[]{cz-.125f,cz,cz+.125f})samples.Add(Shelf34(bf,x,z,3.12f,3.63f));
  if(samples.Min()<3.12f||samples.Max()-samples.Min()>.018f)throw new BuildFailedException($"R34 unsupported seat {string.Join(",",samples.Select(x=>x.ToString("F4")))}");
  float seat=samples.Average();var texture=Weave34();var fabric=Cloth("R34 linen bench tailored ticking",0xffffff,texture);var seam=Finish("R34 sage rolled piping",Tone(0x697e6b),.19f);
  var oat=Finish("R34 warm oat lacquer",Tone(0xd9c7ab),.23f);var rose=Finish("R34 dried rose enamel",Tone(0xb98a85),.18f);
  var ash=Finish("R34 ash joinery",Color.white,.26f);ash.SetTexture("_BaseMap",Wood30());
  var brass=Finish("R34 aged satin brass",Tone(0xb28960),.40f,.70f);var paper=Finish("R34 warm botanical cotton paper",Tone(0xe8deca),.15f);
  var green=Finish("R34 botanical moss",Tone(0x708c75),.18f);var leaf2=Finish("R34 botanical soft fern",Tone(0xa4b59b),.16f);
  // Same existing bench, no enlarged footprint and no new floor collision.
  Pad(bench,V(cx,seat+.0335f,cz),1.27f,.386f,.076f,fabric,seam);
  var wallRoot=new GameObject("R34 fitted linen care wall").transform;float refz=Wall34(cx,4.28f);
  foreach(float x in new[]{8.70f,cx,9.99f})foreach(float y in new[]{4.14f,4.50f,4.76f})if(Abs(Wall34(x,y)-refz)>.012f||refz<11.72f||refz>11.99f)throw new BuildFailedException($"R34 wall not continuous at {x},{y} z={refz}");
  // A traditional soft-edged wall board with a brass peg rail, fabric care,
  // original tiny dimensional botanical framed artwork and paired opal lamp.
  Render34(wallRoot,"R34 shaped linen peg backboard",Board34(1.31f,.185f,.027f,.027f),ash,V(cx,4.14f,refz+.0155f));
  var tr=new Trim(wallRoot);for(int j=0;j<4;j++){float x=cx-.49f+j*.326f;tr.Rod(brass,V(x,4.138f,refz+.029f),V(x,4.140f,refz+.102f),.012f);tr.Rod(brass,V(x,4.140f,refz+.102f),V(x,4.176f,refz+.126f),.010f);tr.Part(oat,V(x,4.178f,refz+.126f),V(.033f,.023f,.033f),true);}
  Render34(wallRoot,"R34 hemmed hanging hand linen",Towel34(.246f,.342f,4),fabric,V(cx-.49f,4.161f,refz+.115f));
  var plain=Cloth("R34 rose linen with hand-stitched ticking",0xd6b5b1,texture);
  Render34(wallRoot,"R34 hemmed rose cleaning cloth",Towel34(.205f,.295f,7),plain,V(cx+.162f,4.16f,refz+.119f));
  float px=cx-.22f,py=4.51f;Render34(wallRoot,"R34 hand-oiled botanical frame",Board34(.44f,.45f,.025f,.024f),ash,V(px,py,refz+.015f));
  Render34(wallRoot,"R34 actual inset paper mount",Board34(.39f,.40f,.012f,.012f),paper,V(px,py,refz+.033f));
  for(int i=0;i<3;i++){float t=i*.062f-.062f;var from=V(px+t*.18f,py-.147f,refz+.041f);var to=V(px+t,py+.126f-.025f*Abs(i-1),refz+.041f);tr.Rod(green,from,to,.0022f);
   for(int j=1;j<=5;j++){float s=.13f+j*.14f;var p=Vector3.Lerp(from,to,s);float dir=(i+j)%2==0?1:-1;tr.Part((i+j)%2==0?green:leaf2,p+V(dir*.017f,0,.0012f),V(.048f,.014f,.004f),false,Quaternion.Euler(0,0,dir*31));}
  }
  float sx=cx+.52f,sy=4.53f;tr.Part(brass,V(sx,sy+.08f,refz+.015f),V(.103f,.033f,.103f),true,Quaternion.Euler(90,0,0));
  var a0=V(sx,sy+.08f,refz+.031f);var a1=V(sx,sy+.105f,refz+.09f);var a2=V(sx,sy+.097f,refz+.156f);var a3=V(sx,sy+.052f,refz+.197f);tr.Rod(brass,a0,a1,.010f);tr.Rod(brass,a1,a2,.010f);tr.Rod(brass,a2,a3,.010f);
  tr.Save();
  var opal=Finish("R34 fluted opal ceramic",Tone(0xf5e8cf),.33f);opal.EnableKeyword("_EMISSION");opal.SetColor("_EmissionColor",Color.black);
  var shade=Render34(wallRoot,"R34 scalloped fluted opal wall shade",Shade34(),opal,V(sx,sy-.022f,refz+.197f)).GetComponent<Renderer>();
  var primary=UnityEngine.Object.FindObjectsByType<Light>().SingleOrDefault(l=>l.name=="Candlelight"&&Vector3.Distance(l.transform.position,V(11.31f,4.64f,15.08f))<.12f);if(!primary)throw new BuildFailedException("R34 original user-controlled utility lamp missing");
  var lamp=new GameObject("R34 paired task sconce").AddComponent<Light>();lamp.transform.SetParent(wallRoot,false);lamp.transform.SetPositionAndRotation(V(sx,sy-.088f,refz+.211f),Quaternion.LookRotation(V(-.15f,-.91f,.36f)));
  lamp.type=LightType.Spot;lamp.range=2.65f;lamp.spotAngle=91;lamp.innerSpotAngle=38;lamp.intensity=0;lamp.shadows=LightShadows.None;lamp.color=Tone(0xffd9ab);lamp.enabled=false;
  var link=wallRoot.gameObject.AddComponent<HomeLinkedSconce34>();link.primary=primary;link.secondary=lamp;link.shade=shade;
  // Lower shelf receives two customized linen storage cases only if every
  // corner is supported by the actual original bench mesh.
  int cases=0;
  foreach(float x in new[]{cx-.31f,cx+.31f}){
   var ys=new List<float>();foreach(float xx in new[]{x-.19f,x+.19f})foreach(float z in new[]{12.22f,12.44f})ys.Add(Shelf34(bf,xx,z,2.65f,seat-.20f));
   if(ys.Min()<2.65f||ys.Max()-ys.Min()>.013f)continue;float support=ys.Average();
   if(support+.183f>seat-.025f)continue;
   var boxroot=new GameObject("R34 removable canvas linen box").transform;boxroot.SetParent(bench,true);
   Render34(boxroot,"R34 textile storage case",Board34(.412f,.154f,.28f,.025f),fabric,V(x,support+.077f,12.33f));
   Render34(boxroot,"R34 tailored canvas lid",Board34(.426f,.026f,.292f,.014f),x<cx?rose:oat,V(x,support+.164f,12.33f));
   var g=new Trim(boxroot);g.Part(brass,V(x,support+.084f,12.477f),V(.093f,.042f,.006f));g.Part(paper,V(x,support+.084f,12.481f),V(.079f,.029f,.003f));g.Rod(seam,V(x-.028f,support+.084f,12.484f),V(x+.028f,support+.084f,12.484f),.002f);g.Save();cases++;
  }
  Debug.Log($"R34_LINEN_NOOK seatSupport={seat:F4} seatSampleSpread={samples.Max()-samples.Min():F5} benchWidth={bounds.size.x:F3} wallPlane={refz:F4} wallGap={bounds.min.z-refz:F4} casesSupported={cases} wallLightLinked=True newFloorFootprint=False");
 }

 static Texture2D Upholstery34(Color ground,int design){
  const int n=512;var t=new Texture2D(n,n,TextureFormat.RGBA32,true){name="R34 natural interior textile "+design,anisoLevel=8};var data=new Color32[n*n];
  for(int y=0;y<n;y++)for(int x=0;x<n;x++){
   float a=x/(float)n,b=y/(float)n;float yarn=.957f+.024f*Cos(x*PI+y*.187f)+.024f*Sin(y*PI+x*.233f)+.031f*PerlinNoise(a*57,b*69);
   Color q=ground;if(design==2){int d=Min(Min(x,n-1-x),Min(y,n-1-y));if(d<5||d>=15&&d<18)q=Color.Lerp(ground,Tone(0xb38d83),.38f);if(d>30&&Abs(x%64-32)+Abs(y%52-26)<6)q=Color.Lerp(ground,Tone(0xd8bbad),.28f);}
   if(design==3){if(Abs(x%93-46)<2)q=Color.Lerp(ground,Tone(0xe2d0b7),.21f);}
   q*=yarn;q.a=1;data[y*n+x]=q;
  }t.SetPixels32(data);t.Apply(true,true);return t;
 }
 static void Sofa34(){
  var room=GameObject.Find("H2 quiet sofa");if(!room)throw new BuildFailedException("R34 actual fitted sofa not present");
  var items=new[]{("Oat fabric",0xb6bfae,0),("Cream linen",0xe8deca,1),("Rose linen",0xc3a09a,2),("Sage cloth",0x98ac96,3)};int n=0;
  foreach(var item in items){var r=room.GetComponentsInChildren<MeshRenderer>().SingleOrDefault(x=>x.name==item.Item1);if(!r||!r.sharedMaterial)continue;
   var m=new Material(r.sharedMaterial){name="R34 softly woven "+item.Item1,color=Color.white};m.SetTexture("_BaseMap",Upholstery34(Tone(item.Item2),item.Item3));
   m.SetFloat("_Smoothness",.115f);m.SetFloat("_Metallic",0);r.sharedMaterial=m;n++;
  }
  if(n!=4)throw new BuildFailedException("R34 actual sofa fabric parts drift "+n);
  var shared=room.GetComponentsInChildren<MeshRenderer>().Single(r=>r.name=="Oat fabric").sharedMaterial;var estate=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().Single(g=>g.name.StartsWith("Estate")&&g.name.EndsWith("natural surfaces"));var seats=estate.transform.Cast<Transform>().Where(t=>t.name.StartsWith("Welted seat")&&Abs(t.GetComponent<Renderer>().bounds.center.x+8.35f)<.12f).ToArray();if(seats.Length!=3)throw new BuildFailedException("R34 physical seat cushion count");foreach(var t in seats)t.GetComponent<MeshRenderer>().sharedMaterial=shared;
  Debug.Log("R34_SOFA textileParts=7 matchingActualWeltedSeats=3 naturalWarmSageOatRose preservedOriginalSeams=True noSeatAnchorChange=True");
 }
 static float FixedHit34(Vector3 p,Vector3 direction,float maxDistance,params string[] names){
  var h=GameObject.Find("Cedar cottage");float closest=maxDistance;
  foreach(var f in h.GetComponentsInChildren<MeshFilter>()){
   if(!names.Contains(f.name)||!f.sharedMesh)continue;var world=f.sharedMesh.vertices.Select(f.transform.TransformPoint).ToArray();var t=f.sharedMesh.triangles;
   for(int i=0;i<t.Length;i+=3){var a=world[t[i]];var b=world[t[i+1]]-a;var c=world[t[i+2]]-a;var cross=Vector3.Cross(direction,c);float det=Vector3.Dot(b,cross);if(Abs(det)<1e-7f)continue;var s=p-a;float u=Vector3.Dot(s,cross)/det;var q=Vector3.Cross(s,b);float w=Vector3.Dot(direction,q)/det,dist=Vector3.Dot(c,q)/det;if(u<0||w<0||u+w>1||dist<0||dist>=closest)continue;closest=dist;}
  }return closest;
 }
 static void StudyGallery34(){
  float z=23.38f,y=4.70f,start=-6.5f;float plane=start-FixedHit34(V(start,y,z),Vector3.left,1.9f,"Limewash");
  if(plane< -7.80f||plane> -7.48f)throw new BuildFailedException("R34 study art wall missing "+plane);
  foreach(float dz in new[]{-.36f,0,.36f})foreach(float dy in new[]{-.24f,.24f})if(Abs((start-FixedHit34(V(start,y+dy,z+dz),Vector3.left,1.9f,"Limewash"))-plane)>.013f)throw new BuildFailedException("R34 study mounted gallery support discontinuous");
  // The measured plant crown ends around y=4.23; cabinet side edges leave
  // z=22.41..24.30 free. The actual panel bottom is 4.46, no props overlap.
  var g=new GameObject("R34 herbarium of her own garden, study wall").transform;g.position=V(plane+.018f,y,z);g.rotation=Quaternion.Euler(0,90,0);
  var walnut=Finish("R34 herbarium smoked ash",Tone(0x89715a),.25f);walnut.SetTexture("_BaseMap",Wood30());
  var paper=Finish("R34 cotton-backed warm mat",Tone(0xf1e7d1),.17f);var linen=Cloth("R34 unbleached archival cloth",0xffffff,Upholstery34(Tone(0xd5c7af),0));
  var olive=Finish("R34 pressed sage leaves",Tone(0x83927b),.16f);var faded=Finish("R34 dried cream petals",Tone(0xd1b7a2),.14f);var metal=Finish("R34 page pins",Tone(0xb69869),.33f,.52f);var ink=Finish("R34 ink umber",Tone(0x77664e),.16f);
  Vector3 W(float x,float y0,float depth)=>g.TransformPoint(V(x,y0,depth));
  Render34(g,"R34 mitered gallery frame",Board34(.72f,.48f,.032f,.026f),walnut,W(0,0,0),g.rotation);
  Render34(g,"R34 fabric herbarium mounting",Board34(.672f,.432f,.010f,.018f),linen,W(0,0,.020f),g.rotation);
  var k=new Trim(g);for(int card=0;card<2;card++){float x=card==0?-.162f:.145f;float angle=card==0?-4f:5f;Quaternion q=g.rotation*Quaternion.Euler(0,0,angle);
   Render34(g,"R34 pinned original field card "+card,Board34(.257f,.340f,.012f,.012f),paper,W(x,-.004f,.029f),q);
   k.Part(metal,W(x,.141f,.042f),V(.014f,.013f,.005f),false,g.rotation);
   var baseStem=W(x,-.124f,.039f);var tip=W(x+.025f,.106f,.039f);k.Rod(olive,baseStem,tip,.0022f);
   for(int i=0;i<6;i++){float t=.16f+i*.12f,sgn=i%2==0?1:-1;var p=Vector3.Lerp(baseStem,tip,t);
    k.Part(card==0?olive:faded,p+g.right*(sgn*.033f),V(.064f,.017f,.004f),false,g.rotation*Quaternion.Euler(0,0,sgn*(28+i*3)));
   }
   for(int j=0;j<3;j++)k.Rod(ink,W(x-.075f,-.143f-j*.009f,.042f),W(x+.066f-j*.009f,-.143f-j*.009f,.042f),.0013f);
  }k.Save();
  Debug.Log($"R34_STUDY_GALLERY fixedWall={plane:F4} boardWidth=.72 bottom=4.46 framedOriginalFieldArt=True noNewFloorFootprint=True");
 }

 public static void Finish34(){PaintFamily34();Linen34();Sofa34();StudyGallery34();Physics.SyncTransforms();}
}
