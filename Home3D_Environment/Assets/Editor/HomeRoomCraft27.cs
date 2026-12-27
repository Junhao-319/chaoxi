using UnityEngine;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine.SceneManagement;
using System.Linq;
using System.Collections.Generic;
using static UnityEngine.Mathf;

// Applied to the transient copy, after the door and laundry fit-out.
public sealed partial class HomeRoomFinish26 {
 static Color Tone(int rgb)=>new Color(((rgb>>16)&255)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f);
 static Texture2D Textile(bool border,bool tea){
  int w=border?768:256,h=border?896:256;
  var tex=new Texture2D(w,h,TextureFormat.RGBA32,true){name=border?"Kilim • river flowers":"Two thread linen",anisoLevel=6};
  var pixels=new Color32[w*h];
  var ground=Tone(tea?0xe1c59b:0xd6c5aa);var herb=Tone(tea?0x55726a:0x7c5645);
  var clay=Tone(tea?0xae6040:0x598078);var cream=Tone(0xffe7bc);
  for(int j=0;j<h;j++)for(int i=0;i<w;i++){
    int x=Min(i,w-1-i),y=Min(j,h-1-j),d=Min(x,y);
    var c=Color.white;
    if(border){
     c=ground;
     if(d<7||d>=13&&d<17||d>=54&&d<58)c=herb;
     if(d>=20&&d<51){
      c=clay;
      int a=(x<y?y:x);int u=Abs(a%42-21),v=Abs(d-35);
      if(u+v<=13)c=cream;
      if(u+v<=8)c=herb;
      if(u+v<=3)c=ground;
      if(u>17&&v<3)c=cream;
     }
     if(d>66){
      int row=j/76;int u=Abs((i+(row%2)*48)%96-48),v=Abs(j%76-38);
      if(u+v<5||u==0&&v<9||v==0&&u<9)c=Color.Lerp(ground,clay,.57f);
      else if(u+v==28)c=Color.Lerp(ground,cream,.44f);
     }
    }
    float thread=(((i/2+j/2)%2==0?i:j)%2==0?.953f:1.03f);
    float yarn=.954f+.081f*Mathf.PerlinNoise(i*.08f,j*.37f)+.023f*Sin((i+j)*.39f);
    c*=thread*yarn;c.a=1;pixels[j*w+i]=c;
  }
  tex.SetPixels32(pixels);tex.Apply(true,true);return tex;
 }
 static Material Cloth(string name,int color,Texture2D weave){
  var m=Finish(name,Tone(color),.105f);m.SetTexture("_BaseMap",weave);return m;
 }
 static void Dress(MeshRenderer r,Material m,bool carpet=false){
  var f=r.GetComponent<MeshFilter>();var mesh=Object.Instantiate(f.sharedMesh);
  var v=mesh.vertices;var uv=new Vector2[v.Length];var b=r.bounds;
  for(int i=0;i<v.Length;i++){
   var p=f.transform.TransformPoint(v[i]);
   uv[i]=carpet?new Vector2((p.x-b.min.x)/b.size.x,(p.z-b.min.z)/b.size.z):
      new Vector2(p.z*2.65f+p.x*1.21f,p.y*2.65f-p.x*1.84f);
  }
  mesh.uv=uv;f.sharedMesh=mesh;r.sharedMaterial=m;
 }
 static void Lights(){
  foreach(var l in Object.FindObjectsByType<Light>()){
   var p=l.transform.position;
   bool At(float x,float z)=>Abs(p.x-x)<.03f&&Abs(p.z-z)<.03f;
   if(l.name=="I aperture diffuse return"){
     // Match the colour of diffuse sky, and leave the warmer sunlight to the key.
     l.color=Tone(0xfff2e3);
     if(At(-10.7f,7.32f)){l.intensity=4.8f;l.range=7.9f;}
     continue;
   }
   if(l.name!="Candlelight")continue;
   if(At(-10.82f,14.12f)){
    l.intensity=.69f;l.range=2.65f;l.spotAngle=108;l.innerSpotAngle=48;
    l.transform.rotation=Quaternion.LookRotation(V(-.14f,-.66f,-.74f));
    l.color=Tone(0xffcd93);
   }
   if(At(-8.81f,13.47f)){l.intensity=1.02f;l.range=3.85f;l.color=Tone(0xffdaab);}
   if(At(-10.85f,11.25f)){
    l.transform.rotation=Quaternion.LookRotation(V(1.07f,-1.73f,.5f));
    l.spotAngle=104;l.innerSpotAngle=52;l.intensity=4.27f;l.color=Tone(0xffe2bf);
   }
   if(At(6.58f,23.66f)){
    l.intensity=3.18f;l.color=Tone(0xffe0bb);l.range=5.65f;
   }
   if(At(9.92f,23.79f)){l.intensity=3.12f;l.color=Tone(0xffe6c9);}
   if(At(-7.43f,6.52f)){
    l.transform.rotation=Quaternion.LookRotation(V(-.45f,-1.28f,.4f));
    l.innerSpotAngle=54;l.range=3.45f;l.intensity=2.92f;l.color=Tone(0xffd9a4);
   }
  }
 }
 // Find the upward facing seat surface beneath a point, excluding the arms and back.
 static float SeatTop(MeshFilter f, Vector3 point){
  var v=f.sharedMesh.vertices.Select(f.transform.TransformPoint).ToArray();var t=f.sharedMesh.triangles;
  float top=0;
  for(int i=0;i<t.Length;i+=3){
   var a=v[t[i]];var b=v[t[i+1]]-a;var c=v[t[i+2]]-a;
   var n=Vector3.Cross(b,c);if(Abs(n.y)<.000001f)continue;
   var q=point-a;float u=Vector3.Cross(q,c).y/n.y,w=Vector3.Cross(b,q).y/n.y;
   if(u<0||w<0||u+w>1)continue;
   float y=a.y+u*b.y+w*c.y;if(y<3.82f)top=Max(top,y);
  }
  return top;
 }
 // A tailored pad with rolled edges, subtle tufting and a separate welt.
 static void Pad(Transform parent,Vector3 center,float width,float depth,float height,Material fabric,Material seam){
  var go=new GameObject("Tufted window seat"){layer=parent.gameObject.layer};go.transform.position=center;go.transform.SetParent(parent,true);
  var vv=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();var piping=new List<int>();
  const int N=96;
  for(int j=0;j<=32;j++){
   float a=PI*j/32-PI*.5f;
   float radius=j==0||j==32?0:Pow(Max(0,Cos(a)),.24f);
   for(int i=0;i<=N;i++){
    float angle=2*PI*i/N;
    float Curve(float f)=>Abs(f)<.00001f?0:Sign(f)*Pow(Abs(f),.19f);
    float x=Curve(Cos(angle))*radius,z=Curve(Sin(angle))*radius;
    float y=Sign(a)*Pow(Abs(Sin(a)),.63f)*height*.5f;
    if(a>0)foreach(float offset in new[]{-.52f,0,.52f})y-=.012f*Exp(-95*(x-offset)*(x-offset)-14*z*z);
    float lip=j==16?.003f:0;
    vv.Add(V(x*(width*.5f+lip),y,z*(depth*.5f+lip)));
    uv.Add(new Vector2(x*width,z*depth));
    int k=vv.Count-1;
    if(j*i!=0)(j==16||j==17?piping:triangles).AddRange(new[]{k-N-2,k-1,k,k-N-2,k,k-N-1});
   }
  }
  var mesh=new Mesh{name="Window cushion"};mesh.SetVertices(vv);mesh.SetUVs(0,uv);mesh.subMeshCount=2;
  mesh.SetTriangles(triangles,0);mesh.SetTriangles(piping,1);mesh.RecalculateNormals();mesh.RecalculateTangents();
  go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterials=new[]{fabric,seam};
 }
 static void LibraryShelf(Transform cabinet,Material sage,Material clay,Material paper,Material gold){
  // Probe the shelf boards in world space and place only on supported spans.
  var supports=new List<float>();
  foreach(var f in cabinet.GetComponentsInChildren<MeshFilter>()){
   var v=f.sharedMesh.vertices.Select(f.transform.TransformPoint).ToArray();var ids=f.sharedMesh.triangles;
   for(int i=0;i<ids.Length;i+=3){
    var a=v[ids[i]];var b=v[ids[i+1]]-a;var c=v[ids[i+2]]-a;
    if(a.y<3.6f||a.y>4.93f||Abs(b.y)>.005f||Abs(c.y)>.005f)continue;
    var n=Vector3.Cross(b,c);if(Abs(n.y)<.00001f)continue;
    var q=V(-8.31f,0,16.79f)-a;float u=Vector3.Cross(q,c).y/n.y,w=Vector3.Cross(b,q).y/n.y;
    if(u>=0&&w>=0&&u+w<=1)supports.Add(a.y);
   }
  }
  var boards=new List<float>();
  foreach(var y in supports.OrderByDescending(h=>h))if(boards.All(k=>Abs(k-y)>.095f))boards.Add(y);
  var trim=new Trim(cabinet);var ink=Finish("Linen indigo",Tone(0x374c58),.23f);
  foreach(float y in boards.OrderBy(k=>k).Take(2)){
   bool lower=Abs(y-boards.Min())<.01f;float x=lower?-8.19f:-8.74f;
   var colors=new[]{ink,clay,paper,sage,ink,gold,sage};
   for(int i=0;i<(lower?6:4);i++){
    float w=.036f+.008f*(i%3),h=.188f+.013f*((i*7)%6);
    var color=colors[i];float z=16.8f+.012f*Sin(3*i);
    trim.Part(color,V(x+w/2,y+h/2,z),V(w,h,.158f));
    trim.Part(paper,V(x+w/2,y+h-.002f,z+.003f),V(w-.006f,.006f,.144f));
    trim.Part(gold,V(x+w/2,y+.04f,z-.080f),V(w-.003f,.006f,.003f));x+=w+.003f;
   }
   if(lower){
    var p=V(-8.68f,y,16.8f);
    trim.Rod(sage,p,p+Vector3.up*.111f,.135f);
    trim.Rod(gold,p+Vector3.up*.104f,p+Vector3.up*.118f,.144f);
    for(int i=-2;i<=2;i++){
     var tip=p+V(i*.039f,.236f-.012f*Abs(i),.014f*i);
     trim.Rod(sage,p+Vector3.up*.102f,tip,.004f);
     trim.Part(i%2==0?clay:paper,tip,V(.042f,.022f,.042f),true,Quaternion.Euler(10,0,-i*14));
    }
   }
   Debug.Log("ROOM27 measured cabinet board "+y);
  }
  trim.Save();
 }
 static void EntryShade(){
  // The curtain and the sconce shared cotton. Split the shade triangles before applying local emission.
  var r=GameObject.Find("J entry craft and storage").transform.Find("Ivory cotton").GetComponent<MeshRenderer>();
  var f=r.GetComponent<MeshFilter>();var m=Object.Instantiate(f.sharedMesh);
  var v=m.vertices.Select(f.transform.TransformPoint).ToArray();var t=m.triangles;
  var shade=new List<int>();var rest=new List<int>();
  for(int i=0;i<t.Length;i+=3){
   var c=(v[t[i]]+v[t[i+1]]+v[t[i+2]])/3;
   var group=Abs(c.x+7.43f)<.11f&&Abs(c.z-6.505f)<.11f&&c.y>4.60f?shade:rest;
   group.Add(t[i]);group.Add(t[i+1]);group.Add(t[i+2]);
  }
  if(shade.Count==0||rest.Count==0)throw new BuildFailedException("Sconce geometry unavailable");
  var glow=Finish("Porcelain sconce",Tone(0xffebc8),.22f);
  glow.EnableKeyword("_EMISSION");glow.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
  m.subMeshCount=2;m.SetTriangles(rest,0);m.SetTriangles(shade,1);f.sharedMesh=m;
  r.sharedMaterials=new[]{r.sharedMaterial,glow};
  var rig=Object.FindFirstObjectByType<HomeLifeIndoorLight>();
  rig.shadeRenderer=r;rig.entryLight=Object.FindObjectsByType<Light>().Single(l=>Vector3.Distance(l.transform.position,V(-7.43f,4.63f,6.52f))<.04f);
  Debug.Log("ROOM27 sconce triangles "+shade.Count/3+" separate from cloth "+rest.Count/3);
 }
 static void Rooms27(){
  EntryShade();
  Lights();
  var weave=Textile(false,false);var teal=Cloth("Eucalyptus linen",0x8ea99a,weave);
  var linen=Cloth("Oat piping",0xe9d5ad,weave);var rose=Cloth("Clay linen",0xcb795c,weave);
  var honey=Cloth("Acacia",0xe8b365,weave);
  foreach(var room in new[]{"I conversation and tea","I everyday dining"}){
   var rug=GameObject.Find(room).transform.Find("Rug wool field").GetComponent<MeshRenderer>();
   Dress(rug,Cloth("Wool • "+room,0xffffff,Textile(true,room.Contains("tea"))),true);
  }
  foreach(var r in GameObject.Find("H2 quiet sofa").GetComponentsInChildren<MeshRenderer>()){
   if(r.name=="Oat fabric")Dress(r,teal);
   if(r.name=="Sage cloth")Dress(r,honey);
   if(r.name=="Cream linen")Dress(r,linen);
   if(r.name=="Rose linen")Dress(r,rose);
  }
  foreach(Transform t in GameObject.Find("Estate • natural surfaces").transform)
   if(t.name.StartsWith("Welted seat"))Dress(t.GetComponent<MeshRenderer>(),teal);
  foreach(Transform t in GameObject.Find("Studio • collected furniture").transform){
   if(t.name=="Collection • modern_arm_chair_01"&&Vector3.Distance(t.position,V(-10.32f,2.59f,13.25f))<.1f){
    t.position+=V(-.21f,0,-.14f);t.Rotate(Vector3.up,9,Space.World);
    Debug.Log("ROOM27 rear chair "+t.position);
   }
   if(t.name=="Collection • painted_wooden_bench"&&Abs(t.position.z-27.63f)<.1f){
    var f=t.GetComponentInChildren<MeshFilter>();float y=SeatTop(f,V(6.39f,0,27.58f));
    if(y<2.87f||y>3.78f)throw new BuildFailedException("Window bench height "+y);
    Debug.Log("ROOM27 bench original "+y);
    // Keep feet on the floor. The imported upper board was at worktop height.
    float ratio=(3.045f-2.5886f)/(y-2.5886f);
    var mesh=Object.Instantiate(f.sharedMesh);var v=mesh.vertices;
    for(int i=0;i<v.Length;i++){
     var p=f.transform.TransformPoint(v[i]);
     p.y=p.y>y?3.045f+(p.y-y):2.5886f+(p.y-2.5886f)*ratio;
     v[i]=f.transform.InverseTransformPoint(p);
    }
    mesh.vertices=v;mesh.RecalculateBounds();mesh.RecalculateNormals();mesh.RecalculateTangents();f.sharedMesh=mesh;
    y=SeatTop(f,V(6.39f,0,27.58f));
    if(Abs(y-3.045f)>.008f)throw new BuildFailedException("Window seat support drift");
    bool matched=false;
    foreach(var box in t.GetComponentsInChildren<BoxCollider>()){
     if(box.isTrigger||box.name!="Body • painted_wooden_bench")continue;
     var low=box.bounds.min.y;
     float height=f.GetComponent<Renderer>().bounds.max.y-low;
     var size=box.size;size.y=height/Abs(box.transform.lossyScale.y);box.size=size;
     var center=box.bounds.center;center.y=low+height*.5f;box.center=box.transform.InverseTransformPoint(center);
     Physics.SyncTransforms();matched=Abs(box.bounds.max.y-f.GetComponent<Renderer>().bounds.max.y)<.004f;
     Debug.Log("ROOM27 aligned seat collision "+box.bounds.ToString("F4")+" top="+box.bounds.max.y);
    }
    if(!matched)throw new BuildFailedException("Window seat body mismatch");
    Pad(t,V(6.39f,y+.027f,27.58f),1.39f,.45f,.054f,teal,linen);
    Debug.Log("ROOM27 bench seat y="+y);
   }
  }
  var bench=GameObject.Find("J entry craft and storage").transform;
  Dress(bench.Find("Oat upholstery").GetComponent<MeshRenderer>(),teal);
  var brass=Finish("Antique brass",Tone(0xc89450),.37f,.59f);
  foreach(Transform t in GameObject.Find("Studio • collected furniture").transform)
   if(t.name=="Collection • chinese_cabinet"&&Abs(t.position.x+8.31f)<.06f&&Abs(t.position.z-16.82f)<.08f)
    LibraryShelf(t,teal,rose,linen,brass);
  var feet=new Trim(GameObject.Find("I conversation and tea").transform);
  foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1}){
   var p=V(-9.442f+x*.305f,2.5886f,11.486f+z*.595f);
   feet.Rod(brass,p+Vector3.up*.032f,p+Vector3.up*.066f,.063f);
   feet.Rod(brass,p+Vector3.up*.361f,p+Vector3.up*.377f,.082f);
  }
  feet.Save();
  var trim=new Trim(GameObject.Find("I everyday dining").transform);
  foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1}){
   var p=V(6.583f+a*.36f,2.5886f,23.658f+b*.714f);
   trim.Rod(brass,p+Vector3.up*.025f,p+Vector3.up*.079f,.088f);
   trim.Rod(brass,p+Vector3.up*.619f,p+Vector3.up*.636f,.096f);
  }
  trim.Save();
  Debug.Log("ROOM27 fabric, trim and local lighting applied");
 }
}

