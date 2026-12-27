using System.Linq;
using System.Collections.Generic;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;

// Operate on Unity's transient player scene only. Original scene and imported meshes stay intact.
public sealed partial class HomeRoomFinish26 : IProcessSceneWithReport {
 public int callbackOrder=>80;
 static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
 static Material Finish(string name, Color tint,float gloss,float metal=0){
  var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name,color=tint};
  m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",gloss);return m;
 }
 // Batch trim by material and by moving parent. Coordinates are measured in world metres.
 sealed class Trim {
  readonly Transform parent;
  readonly Dictionary<Material,List<CombineInstance>> parts=new();
  public Trim(Transform p){parent=p;}
  public void Part(Material m,Vector3 pos,Vector3 size,bool round=false,Quaternion rotation=default){
   var g=GameObject.CreatePrimitive(round?PrimitiveType.Cylinder:PrimitiveType.Cube);
   if(!parts.ContainsKey(m))parts[m]=new();
   parts[m].Add(new CombineInstance{mesh=g.GetComponent<MeshFilter>().sharedMesh,
     transform=parent.worldToLocalMatrix*Matrix4x4.TRS(pos,rotation==default?Quaternion.identity:rotation,size)});
   Object.DestroyImmediate(g);
  }
  public void Rod(Material m,Vector3 a,Vector3 b,float diameter){
   Part(m,(a+b)*.5f,V(diameter,(b-a).magnitude*.5f,diameter),true,Quaternion.FromToRotation(Vector3.up,b-a));
  }
  public void Save(){
   foreach(var pair in parts){
    var g=new GameObject("Joinery • "+pair.Key.name){layer=parent.gameObject.layer};
    g.transform.SetParent(parent,false);
    var mesh=new Mesh{name=g.name};mesh.CombineMeshes(pair.Value.ToArray());
    g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=pair.Key;
   }
  }
 }
 static void Hardware(Transform hinge,Material brass, Material dark){
  var filter=hinge.Find("Brass").GetComponent<MeshFilter>();
  var mesh=Object.Instantiate(filter.sharedMesh);
  var v=mesh.vertices.Select(filter.transform.TransformPoint).ToArray();
  bool IsGrip(Vector3 p)=>p.x> -4.53f && p.x< -4.30f && Abs(p.y-3.979f)<.115f && Abs(p.z-6.04f)>.11f;
  var keep=new List<int>();var tri=mesh.triangles;int removed=0;
  for(int i=0;i<tri.Length;i+=3){
   if(IsGrip(v[tri[i]])&&IsGrip(v[tri[i+1]])&&IsGrip(v[tri[i+2]])){removed++;continue;}
   keep.Add(tri[i]);keep.Add(tri[i+1]);keep.Add(tri[i+2]);
  }
  if(removed<1000)throw new BuildFailedException("Unexpected door hardware "+removed);
  mesh.triangles=keep.ToArray();filter.sharedMesh=mesh;
  var trim=new Trim(hinge);
  foreach(int side in new[]{-1,1}){
   Vector3 P(float x,float depth)=>V(-4.405f+x,3.715f,6.04f+side*depth);
   trim.Rod(dark,P(0,.136f),P(0,.144f),.075f);
   trim.Rod(brass,P(0,.144f),P(0,.151f),.067f);
   trim.Rod(brass,P(0,.151f),P(0,.204f),.026f);
   trim.Rod(brass,P(.012f,.198f),P(-.149f,.198f),.023f);
   trim.Rod(dark,P(-.032f,.198f),P(-.135f,.198f),.026f);
  }
  trim.Save();Debug.Log("R26 hardware triangles removed="+removed);
 }
 static void Laundry(Material brass,Material dark){
  var unit=GameObject.Find("I integrated laundry operation").transform;
  var trim=new Trim(unit);
  var oak=unit.Find("Oak joinery").GetComponent<Renderer>().sharedMaterial;
  var sage=unit.Find("Sage lacquer").GetComponent<Renderer>().sharedMaterial;
  foreach(int sign in new[]{-1,1}){
   float edge=sign<0?13.04f:14.01f;
   float stop=13.506f+sign*.398f;
   float mid=(edge+stop)*.5f,width=Abs(edge-stop);
   trim.Part(oak,V(10.759f,3.095f,mid),V(.078f,.818f,width));
   trim.Part(dark,V(10.862f,2.641f,mid),V(.044f,.104f,width));
   trim.Part(brass,V(10.718f,3.095f,mid),V(.005f,.80f,.004f));
   // Raised drawer mouldings inset from the outer edge.
   foreach(float y in new[]{2.91f,3.23f}){
    trim.Part(sage,V(10.675f,y+sign*.121f,14.59f),V(.009f,.012f,.974f));
    trim.Part(sage,V(10.675f,y,14.59f+sign*.481f),V(.009f,.232f,.012f));
   }
   // Slatted fronts on the existing pair of pull-out baskets.
   foreach(float y in new[]{2.8586f,3.1886f}){
    for(int k=1;k<=5;k++)
      trim.Part(oak,V(10.800f,y+sign*(.009f+k*.014f),12.67f),V(.011f,.008f,.484f));
   }
  }
  trim.Part(dark,V(10.741f,3.503f,13.506f),V(.08f,.009f,.79f));
  Physics.SyncTransforms();
  foreach(float z in new[]{14.85f,15.31f}){
   var p=V(11.39f,4.755f,z);
   // Ceiling trim has no physics collider. Find the actual overhead triangle.
   float nearest=3.5f;
   foreach(var r in Object.FindObjectsByType<MeshRenderer>()){
    var bounds=r.bounds;
    if(!r.enabled||bounds.max.y<=p.y||bounds.min.y>p.y+nearest||p.x<bounds.min.x||p.x>bounds.max.x||p.z<bounds.min.z||p.z>bounds.max.z)continue;
    if(!r.TryGetComponent<MeshFilter>(out var f)||!f.sharedMesh)continue;
    var vertices=f.sharedMesh.vertices;var indices=f.sharedMesh.triangles;
    var ray=new Ray(f.transform.InverseTransformPoint(p),f.transform.InverseTransformVector(Vector3.up));
    var d=f.transform.InverseTransformVector(Vector3.up);
    for(int i=0;i<indices.Length;i+=3){
     var a=vertices[indices[i]];var e=vertices[indices[i+1]]-a;var h=vertices[indices[i+2]]-a;
     var cross=Vector3.Cross(d,h);float det=Vector3.Dot(e,cross);if(Abs(det)<1e-8f)continue;
     var s=ray.origin-a;float u=Vector3.Dot(s,cross)/det;if(u<0||u>1)continue;
     var q=Vector3.Cross(s,e);float v=Vector3.Dot(d,q)/det;if(v<0||u+v>1)continue;
     float t=Vector3.Dot(h,q)/det;if(t>.055f&&t<nearest)nearest=t;
    }
   }
   if(nearest<3.5f){
    var end=p+Vector3.up*nearest;
    trim.Rod(brass,p,end,.014f);trim.Rod(dark,end-Vector3.up*.024f,end,.054f);
    Debug.Log("R26 pendant support length "+nearest);
   }
  }
  trim.Save();
 }
 public void OnProcessScene(Scene scene,BuildReport report){
  if(scene.path!="Assets/Scenes/Home3DEstate.unity")return;
  var brass=Finish("Satin honey brass",new Color(.75f,.53f,.30f),.42f,.69f);
  var dark=Finish("Oiled walnut",new Color(.28f,.155f,.095f),.31f);
  var door=GameObject.Find("Cedar cottage").GetComponentsInChildren<Home3DInteractable>().First(x=>x.action==Home3DInteractable.Kind.Door);
  Hardware(door.pivot,brass,dark);Laundry(brass,dark);
  foreach(Transform chair in GameObject.Find("Studio • collected furniture").transform){
   if(chair.name!="Collection • modern_arm_chair_01"||Abs(chair.position.x+10.32f)>.04f)continue;
   // Open the approach from the entrance, with a slight angle towards the tea tray.
   if(Abs(chair.position.z-10.11f)<.04f){
    chair.position+=V(-.24f,0,.19f);
    chair.Rotate(Vector3.up,-7,Space.World);
    Debug.Log("R26 reading chair "+chair.position+" colliders="+chair.GetComponentsInChildren<Collider>().Length);
   }
  }
  Rooms27();var sofa=GameObject.Find("H2 quiet sofa").transform;
  foreach(Transform pillow in sofa){
   if(pillow.name=="Rose linen"||pillow.name=="Sage cloth"){
    var r=pillow.GetComponent<Renderer>();var c=r.bounds.center;
    pillow.RotateAround(c,Vector3.right,pillow.name=="Rose linen"?-10:7);
    pillow.position+=V(-.024f,-.012f,.015f);
   }
  }
 }
}

