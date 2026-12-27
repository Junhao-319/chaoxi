using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;

// R29: local bedroom alterations on the temporary Player scene only.
public sealed class HomeBedroom29 : IProcessSceneWithReport {
 public int callbackOrder=>93;
 public void OnProcessScene(Scene scene,BuildReport report){if(scene.path=="Assets/Scenes/Home3DEstate.unity")HomeRoomFinish26.Bedroom29();}
}
public sealed partial class HomeRoomFinish26 {
 // Two-sided slipped pillowcase: broad pressure pocket, gathered corners and a rolled cord on the edge.
 static Mesh Case29(int seed){
  const int nx=56,nz=36;var vv=new List<Vector3>();var uv=new List<Vector2>();var faces=new List<int>();var edge=new List<int>();
  Vector3 Surface(float x,float z,float s){
   float ax=Abs(x),az=Abs(z),line=Max(0,(1-x*x)*(1-z*z));
   float dx=.407f*x*(1-.046f*Pow(az,5))+.0045f*Sin(z*7+seed)*ax*ax;
   float dz=.28f*z*(1-.060f*Pow(ax,6))+.005f*Sin(x*5+seed)*az*az;
   float dome=(s>0?.126f:.095f)*Pow(line,.47f);
   float hollow=.019f*Exp(-4.5f*(x-.18f)*(x-.18f)-5*(z-.03f)*(z-.03f));
   float folds=.0045f*Sin(15*z+4*x+seed)*Pow(ax,3)+.0032f*Sin(20*x-3*z+seed)*Pow(az,4);
   return V(dx,s*(dome-hollow*line+.0015f)+folds+.007f*x*z,dz);
  }
  for(int s=0;s<2;s++)for(int j=0;j<=nz;j++)for(int i=0;i<=nx;i++){
   float x=i*2f/nx-1,z=j*2f/nz-1;vv.Add(Surface(x,z,s==0?1:-1));uv.Add(new Vector2(i/(float)nx,j/(float)nz));
   int k=vv.Count-1;if(i*j>0){int a=k-nx-2,b=k-1,c=k,d=k-nx-1;
    faces.AddRange(s==0?new[]{a,b,c,a,c,d}:new[]{a,c,b,a,d,c});}
  }
  var ring=new List<Vector3>();
  for(int i=0;i<nx;i++)ring.Add(Surface(-1+2f*i/nx,-1,1));
  for(int j=0;j<nz;j++)ring.Add(Surface(1,-1+2f*j/nz,1));
  for(int i=0;i<nx;i++)ring.Add(Surface(1-2f*i/nx,1,1));
  for(int j=0;j<nz;j++)ring.Add(Surface(-1,1-2f*j/nz,1));
  int o=vv.Count;const int q=6;
  for(int i=0;i<ring.Count;i++){
   var dir=(ring[(i+1)%ring.Count]-ring[(i-1+ring.Count)%ring.Count]).normalized;var side=Vector3.Cross(dir,Vector3.up).normalized;
   for(int k=0;k<q;k++){
    float t=k*2*PI/q;vv.Add(ring[i]+.0034f*(Vector3.up*Cos(t)+side*Sin(t)));uv.Add(new Vector2(i*.012f,k/(float)q));
    int a=o+i*q+k,b=o+((i+1)%ring.Count)*q+k,c=o+((i+1)%ring.Count)*q+(k+1)%q,d=o+i*q+(k+1)%q;
    edge.AddRange(new[]{a,b,c,a,c,d});}
  }
  var m=new Mesh{name="R29 rolled Oxford pillowcase"};m.SetVertices(vv);m.SetUVs(0,uv);m.subMeshCount=2;m.SetTriangles(faces,0);m.SetTriangles(edge,1);
  m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();return m;
 }
 static Texture2D Pattern29(bool rug,bool accent=false){
  int w=rug?640:384,h=rug?720:256;
  var tex=new Texture2D(w,h,TextureFormat.RGBA32,true){name=rug?"Clover and linen striped bedside kilim":"Oxford ticking, woven bands",anisoLevel=4};
  var raw=new Color32[w*h];Color ground=Tone(rug?0xd1b497:accent?0xc78b81:0xf1e2cb);
  Color sage=Tone(rug?0x77817a:accent?0xbb7d72:0xa99e88),milk=Tone(0xefe2c7),clay=Tone(0xaa7966);
  for(int j=0;j<h;j++)for(int i=0;i<w;i++){
   float u=i/(float)(w-1),v=j/(float)(h-1);Color c=ground;
   if(rug){
    int k=Min(Min(i,w-1-i),Min(j,h-1-j));int along=Min(i,w-1-i)<Min(j,h-1-j)?j:i;
    if(k<5||k>=14&&k<18||k>=44&&k<47)c=sage;
    if(k>=23&&k<39){int wave=Abs(along%34-17);if(Abs(k-30)+wave<9)c=clay;if(Abs(k-30)+wave<4)c=milk;}
    if(k>52){int row=j/49;int a=Abs((i+(row%2)*34)%68-34),b=Abs(j%49-24);if((a<2&&b<5)||(a+b<4))c=Color.Lerp(ground,sage,.43f);}
   }else{
    float stripe=Abs(u-.125f);float fine=Abs(u-.154f);if(stripe<.008f||fine<.0022f)c=Color.Lerp(ground,sage,.65f);
    if(accent){float s=Abs(u-.85f);if(s<.018f&&((int)(v*26)%2==0))c=Color.Lerp(ground,milk,.48f);}
   }
   float thread=.971f+.028f*Sin(i*PI*.76f+Sin(j*.47f))+.015f*Cos(j*2.18f)+.013f*PerlinNoise(i*.16f,j*.53f);
   c*=thread;c.a=1;raw[j*w+i]=c;
  }
  tex.SetPixels32(raw);tex.Apply(true,true);return tex;
 }
 static int MoveParts29(Transform root,Func<Vector3,bool> inPiece,Vector3 d,bool lampOnly=false){
  int total=0;
  foreach(var f in root.GetComponentsInChildren<MeshFilter>()){
   var src=f.sharedMesh;if(!src || (lampOnly && f.GetComponent<Renderer>().bounds.max.y<3.20f))continue;var v=src.vertices;
   for(int i=0;i<v.Length;i++){var w=f.transform.TransformPoint(v[i]);if(!inPiece(w))continue;v[i]=f.transform.InverseTransformPoint(w+d);total++;}
   if(v.Length>0 && src.vertices.Where((p,i)=>(p-v[i]).sqrMagnitude>.000001f).Any()){
    var m=UnityEngine.Object.Instantiate(src);m.vertices=v;m.RecalculateBounds();f.sharedMesh=m;
   }
  }return total;
 }
 // Keep the original folds and border submeshes; soften only high-frequency ridges in the visible shell.
 static void Smooth29(MeshFilter f){
  var m=UnityEngine.Object.Instantiate(f.sharedMesh);var v=m.vertices;
  var near=new HashSet<int>[v.Length];for(int i=0;i<v.Length;i++)near[i]=new HashSet<int>();
  var t=m.triangles;for(int i=0;i<t.Length;i+=3){int a=t[i],b=t[i+1],c=t[i+2];near[a].Add(b);near[a].Add(c);near[b].Add(a);near[b].Add(c);near[c].Add(a);near[c].Add(b);}
  for(int pass=0;pass<4;pass++){var n=(Vector3[])v.Clone();
   for(int i=0;i<v.Length;i++){if(near[i].Count<5)continue;float sum=0;int k=0;foreach(int b in near[i])if((v[b]-v[i]).sqrMagnitude<.0225f){sum+=v[b].y;k++;}
    if(k>3)n[i].y=Lerp(v[i].y,sum/k,.57f);}
   v=n;
  }
  m.vertices=v;m.RecalculateBounds();m.RecalculateNormals();m.RecalculateTangents();f.sharedMesh=m;
 }
 public static void Bedroom29(){
  var night=GameObject.Find("Cottage • Nightstand").transform;
  var fixture=night.GetComponentInChildren<Light>();if(!fixture||Vector3.Distance(fixture.transform.position,V(-16.04f,3.44f,28.02f))>.13f)throw new BuildFailedException("Unexpected bedroom fixture");
  var native=GameObject.Find("Estate • natural surfaces").transform;var group=GameObject.Find("I restful bedroom").transform;
  Vector3 delta=V(-.68f,0,0),original=fixture.transform.position;
  night.position+=delta;int shades=0;
  foreach(Transform n in GameObject.Find("Workshop joinery").transform)if(n.name.Contains("Cottage • Nightstand")){n.position+=delta;shades++;}
  var gallery=GameObject.Find("H3 bedroom personal botanical gallery").transform;
  int photo=MoveParts29(gallery,p=>Abs(p.x+15.82f)<.16f&&Abs(p.z-27.794f)<.18f&&p.y>3.16f&&p.y<3.47f,delta);
  int tray=MoveParts29(group,p=>Abs(p.x+15.99f)<.09f&&Abs(p.z-27.785f)<.09f&&p.y>3.175f&&p.y<3.25f,delta);
  if(photo==0||tray==0||shades==0)throw new BuildFailedException($"Bedroom loose prop check photo={photo} tray={tray} lampshades={shades}");

  // Leave the cabinet against the wall, and set the lamp nearer the front of its top.
  // Read the frontmost cloth in a conservative envelope from open through closed,
  // including the extreme wind tilts from Home3DVoile. Stay on the actual tabletop.
  Vector3 lp=fixture.transform.position;
  var drapes=UnityEngine.Object.FindObjectsByType<Home3DVoile>().Where(c=>c.name.StartsWith("Linen drape ")&&Abs(c.transform.position.x-lp.x)<5f&&Abs(c.transform.position.z-lp.z)<1.2f).ToArray();
  float clothZ=float.MaxValue;
  void Sample(){
   clothZ=float.MaxValue;
   foreach(var c in drapes){var t=c.transform;var verts=c.GetComponent<MeshFilter>().sharedMesh.vertices;var parent=t.parent;
    foreach(float wide in new[]{1f,1.55f,2.1f,2.65f,3.13f})foreach(float ax in new[]{-5.7f,-3f,-.3f})foreach(float az in new[]{-1.5f,0f,1.5f}){
     var w=parent.localToWorldMatrix*Matrix4x4.TRS(t.localPosition,Quaternion.Euler(ax,0,az),V(wide,1,1));
     foreach(var v in verts){var a=w.MultiplyPoint3x4(v);if(Abs(a.x-lp.x)<.285f&&a.y>3.42f&&a.y<3.95f)clothZ=Min(clothZ,a.z);}
    }
   }
  }
  Sample();if(clothZ==float.MaxValue)throw new BuildFailedException("No bedroom linen envelope");
  float beforeCloth=clothZ;float backR=.226f,need=Max(0,lp.z+backR+.035f-clothZ);
  // North-wall rail was installed 34 cm inside the window. Move its complete bracket
  // and attached pleated leaves closer to the reveal only when required.
  float rail=Clamp(need-.155f,0,.16f);
  if(rail>.001f){foreach(var p in drapes.Select(c=>c.transform.parent).Distinct())p.position+=Vector3.forward*rail;Sample();}
  float reach=Max(.09f,lp.z+backR+.032f-clothZ);
  float topStep=Min(.163f,reach),unitStep=Max(0,reach-topStep);
  if(unitStep>.22f)throw new BuildFailedException($"Outside bedside allowance initialCloth={beforeCloth:F4} adjusted={clothZ:F4} reach={reach:F4}");
  Vector3 cabinetSlide=Vector3.back*unitStep, lampSlide=Vector3.back*topStep;
  bool LampPoint(Vector3 p)=>Abs(p.x-lp.x)<.27f&&Abs(p.z-lp.z)<.28f&&p.y>=3.177f;
  int lampVerts=MoveParts29(night,LampPoint,lampSlide,true);
  fixture.transform.position+=lampSlide;
  if(lampVerts<30)throw new BuildFailedException("Bedside lamp mesh did not move with fitting");
  night.position+=cabinetSlide;
  foreach(Transform n in GameObject.Find("Workshop joinery").transform)if(n.name.Contains("Cottage • Nightstand"))n.position+=lampSlide+cabinetSlide;
  MoveParts29(gallery,p=>Abs(p.x+16.50f)<.16f&&Abs(p.z-27.794f)<.18f&&p.y>3.16f&&p.y<3.47f,cabinetSlide);
  MoveParts29(group,p=>Abs(p.x+16.67f)<.09f&&Abs(p.z-27.785f)<.09f&&p.y>3.175f&&p.y<3.25f,cabinetSlide);
  var anchor=fixture.gameObject.AddComponent<HomeBedsideIdentity29>();anchor.originalKeyPosition=original;
  float gap=clothZ-fixture.transform.position.z-backR;
  if(gap<.026f)throw new BuildFailedException($"Bedside shade intersects curtain envelope {gap}");
  Debug.Log($"LINEN29 curtain front={beforeCloth:F4}->{clothZ:F4} railDepthChange={rail:F4} lampSetForward={topStep:F4} cabinetSetForward={unitStep:F4} clearance={gap:F4} samples=45 per drape drapes={drapes.Length}");
  fixture.color=Tone(0xffe8cd);fixture.useColorTemperature=true;fixture.colorTemperature=3560;fixture.intensity*=.62f;fixture.range=3.75f;
  foreach(var l in UnityEngine.Object.FindObjectsByType<Light>()){
   var p=l.transform.position;
   if(l.name=="Candlelight"&&Abs(p.x+19.61f)<.11f&&p.z>27.5f&&p.z<28.4f){l.color=Tone(0xffe9cd);l.intensity*=.78f;l.range=3.25f;}
   if(l.name=="I aperture diffuse return"&&Abs(p.x+14.8f)<.06f){l.color=Tone(0xf4f5ef);l.intensity=3.55f;l.transform.rotation=Quaternion.LookRotation(V(-.31f,.18f,-1));}
  }
  var ticking=Cloth("R29 flax ticking",0xffffff,Pattern29(false));
  var rose=Cloth("R29 rose ticking",0xffffff,Pattern29(false,true));
  var cord=Finish("R29 flax rolled cord",Tone(0xc3ad92),.16f);
  int pillows=0;
  foreach(Transform n in native){
   if(n.name.StartsWith("Feather pillow")||n.name=="Breakfast cushion"){
    bool small=n.name=="Breakfast cushion";n.GetComponent<MeshFilter>().sharedMesh=Case29(pillows+2);n.GetComponent<MeshRenderer>().sharedMaterials=new[]{small?rose:ticking,cord};
    if(small){n.RotateAround(n.position,n.forward,-5f);n.localScale=Vector3.Scale(n.localScale,V(.96f,1,.92f));}
    pillows++;
   }else if(n.name=="Down duvet"||n.name=="Woven throw"){Smooth29(n.GetComponent<MeshFilter>());if(n.name=="Woven throw")n.position+=Vector3.up*.014f;}
  }
  if(pillows!=3)throw new BuildFailedException("Expected three real pillows, got "+pillows);
  var rug=group.Find("Rug wool field").GetComponent<MeshRenderer>();Dress(rug,Cloth("R29 clover woven bedside rug",0xffffff,Pattern29(true)),true);
  var bench=group.Find("Oat upholstery").GetComponent<MeshRenderer>();
  var linen=Cloth("R29 moss ottoman upholstery",0xb6beb0,Textile(false,false));Dress(bench,linen);
  Physics.SyncTransforms();
  var box=night.GetComponentsInChildren<BoxCollider>().FirstOrDefault(x=>!x.isTrigger&&x.bounds.size.x>.45f);
  if(!box)throw new BuildFailedException("Missing moved bedside cabinet collision");
  var bounds=box.bounds;
  Debug.Log($"BEDROOM29 oldLamp={original:F4} newLamp={fixture.transform.position:F4} cabinet={bounds.ToString("F4")} movedPhotoVertices={photo} movedTrayVertices={tray} trimGroups={shades} pillows={pillows} stableLightKey=True");
 }
}