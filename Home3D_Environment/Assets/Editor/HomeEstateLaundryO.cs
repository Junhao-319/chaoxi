using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UObj=UnityEngine.Object;
using K=Home3DInteractable.Kind;

public static partial class Home3DShowcaseBuilder {
 const string ODir="Assets/FieldStudio/EstateLaundryO/";
 static MeshRenderer OPart(Transform root,string name,Mesh mesh,Vector3 p,Quaternion q,Material mat){
   mesh.name=name;AssetDatabase.CreateAsset(mesh,ODir+CraftFSafe(name)+".asset");var g=new GameObject(name){layer=13};g.transform.SetParent(root,false);g.transform.SetPositionAndRotation(p,q);g.AddComponent<MeshFilter>().sharedMesh=mesh;var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=mat;return r;
 }
 // Actual folded cloth surfaces with closed hem thickness and uneven woven folds.
 static Mesh OFold(float width,float depth,float height,int seed){
   int nx=22,nz=18;var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();
   for(int side=0;side<2;side++)for(int j=0;j<=nz;j++)for(int i=0;i<=nx;i++){
      float a=i/(float)nx,b=j/(float)nz,x=(a-.5f)*width,z=(b-.5f)*depth;
      float edge=Mathf.Sin(Mathf.PI*a)*Mathf.Sin(Mathf.PI*b);float y=height*(.32f+.62f*edge+.14f*Mathf.Sin(a*17+b*5+seed)+.10f*Mathf.Sin(b*19+a*3+seed))+side*-.004f;
      v.Add(new Vector3(x,y,z));uv.Add(new Vector2(x,z));int k=v.Count-1;
      if(i*j>0)t.AddRange(side==0?new[]{k-nx-2,k,k-1,k,k-nx-2,k-nx-1}:new[]{k-nx-2,k-1,k,k,k-nx-1,k-nx-2});
   }
   int n=(nx+1)*(nz+1);void Edge(int a,int b)=>t.AddRange(new[]{a,b,b+n,a,b+n,a+n});
   for(int i=0;i<nx;i++){Edge(i,i+1);Edge(nz*(nx+1)+i+1,nz*(nx+1)+i);}
   for(int j=0;j<nz;j++){Edge((j+1)*(nx+1),j*(nx+1));Edge(j*(nx+1)+nx,(j+1)*(nx+1)+nx);}
   var mesh=new Mesh();mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateTangents();return mesh;
 }
 static Mesh ODrape(float width,float length){
   var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();const int cols=30,rows=34;
   // Drape wraps over actual rail at top; two sides hang with different hems.
   for(int side=0;side<2;side++)for(int j=0;j<=rows;j++)for(int i=0;i<=cols;i++){
       float u=i/(float)cols,q=j/(float)rows;float z=(u-.5f)*width;
       float seam=.003f*Mathf.Sin(u*18)*q;float x=(side==0?1:-1)*(.017f+.010f*q)+.008f*Mathf.Sin(u*17+q*4)*q;
       float y=-length*q*(side==0?1:.77f)+seam;v.Add(new Vector3(x,y,z));uv.Add(new Vector2(z,-y));int k=v.Count-1;
       if(i*j>0)t.AddRange(side==0?new[]{k-cols-2,k-1,k,k,k-cols-1,k-cols-2}:new[]{k-cols-2,k,k-1,k,k-cols-2,k-cols-1});
   }
   int n=(rows+1)*(cols+1);for(int i=0;i<cols;i++)t.AddRange(new[]{i,i+1,i+1+n,i,i+1+n,i+n});
   var m=new Mesh();m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateTangents();return m;
 }
 public static void ApplyEstateLaundryO(){
   string folder=InteriorReviewDirectory();var scene=EditorSceneManager.OpenScene(ScenePath);if(AssetDatabase.IsValidFolder(ODir.TrimEnd('/')))throw new IOException("O exists");AssetDatabase.CreateFolder("Assets/FieldStudio","EstateLaundryO");
   var report=new List<string>();var root=new GameObject("O actual laundry activities").transform;var runtime=Camera.main.gameObject.AddComponent<HomeLaundryUse>();
   var old=UObj.FindObjectsByType<Home3DInteractable>().Single(a=>a.action==K.Wash);runtime.washer=old;var washer=new GameObject("O actual drum axle").transform;washer.SetParent(root,true);Vector3 center=new(10.752f,2.957f,13.506f);washer.position=center;runtime.washerCenter=washer;
   var drum=new GameObject("O moving single laundry batch");drum.transform.SetParent(washer,false);runtime.drumCloth=drum;
   var linen=NStock("Ivory cotton");var blush=NStock("Muted pink linen");
   OPart(drum.transform,"O folded pink cloth in barrel",OFold(.104f,.108f,.043f,4),center+new Vector3(.095f,-.075f,-.065f),Quaternion.Euler(-24,14,0),blush);
   OPart(drum.transform,"O undyed cloth in barrel",OFold(.103f,.102f,.038f,6),center+new Vector3(.098f,.032f,.073f),Quaternion.Euler(73,-7,39),linen);
   float maxRadius=0,minX=99,maxX=0;foreach(var f in drum.GetComponentsInChildren<MeshFilter>())foreach(var v in f.sharedMesh.vertices){var p=f.transform.TransformPoint(v);maxRadius=Mathf.Max(maxRadius,new Vector2(p.y-center.y,p.z-center.z).magnitude);minX=Mathf.Min(minX,p.x);maxX=Mathf.Max(maxX,p.x);}
   if(maxRadius>.166f||minX<10.72f||maxX>10.965f)throw new IOException($"O cloth violates actual drum volume radius={maxRadius} x={minX}..{maxX}");
   var basket=new GameObject("O single batch in supported folding basket");basket.transform.SetParent(root,false);runtime.basketCloth=basket;float bx=9.19f,bz=16.07f;
   float by=NSupport(bx,bz,2.880f,out var support);basket.transform.position=new Vector3(bx,by,bz);
   OPart(basket.transform,"O real folded pink basket linen",OFold(.245f,.204f,.029f,3),basket.transform.position,Quaternion.Euler(0,8,0),blush);
   OPart(basket.transform,"O real folded cotton basket linen",OFold(.20f,.16f,.022f,7),basket.transform.position+Vector3.up*.027f,Quaternion.Euler(0,-11,0),linen);
   float rx=4.010f,rz=0,ry=0;string rail="";bool found=false;
   foreach(float z in new[]{15.07f,15.22f,13.35f,13.20f,15.34f}){
       try{float y=NSupport(rx,z,4.02f,out string owner);if(!owner.Contains("Brushed nickel"))continue;var lower=new Bounds(new Vector3(rx,y-.245f,z),new Vector3(.07f,.37f,.245f));if(!NVolumeClear(lower,out _))continue;rz=z;ry=y;rail=owner;found=true;break;}catch(IOException){}
   }
   if(!found)throw new IOException("No unoccupied real laundry rail segment");
   var r=new GameObject("O same batch hung over real drying rail");r.transform.SetParent(root,false);r.transform.position=new Vector3(rx,ry,rz);runtime.rackCloth=r;
   runtime.rackFabric=OPart(r.transform,"O draped active drying cloth",ODrape(.235f,.435f),r.transform.position,Quaternion.identity,blush);
   var rack=NTrigger(root,"O functional drying rail",K.Wash,r.transform.position+new Vector3(.145f,-.26f,0),new Vector3(.075f,.48f,.25f),"晾衣区");runtime.rack=rack;
   drum.SetActive(false);r.SetActive(false);Physics.SyncTransforms();var door=UObj.FindObjectsByType<Home3DInteractable>().First(a=>a.action==K.Door);var prior=door.pivot.localRotation;door.pivot.localRotation=Quaternion.Euler(0,-97,0);Physics.SyncTransforms();var map=new HomeEstateGrid(Camera.main.transform.position);
   foreach(var a in new[]{old,rack}){if(map.Ray(a,out var eye,out var dist)<0)throw new IOException("Laundry actual user ray unavailable "+a.name);report.Add($"{a.name} actual user ray {dist:F3} from {V3i(eye)}");}
   door.pivot.localRotation=prior;Physics.SyncTransforms();
   report.Add($"Actual original steel drum radius .202 m with lifter clearance; new moving cloth radius={maxRadius:F4} m, x=[{minX:F4},{maxX:F4}] inside original barrel; clothing basket supported on {support}, height={by:F4}");report.Add($"Drying cloth physically over {rail}, point {V3i(r.transform.position)}, body clear verified by actual triangles; no role assets or existing garments modified");
   EditorUtility.SetDirty(runtime);File.WriteAllLines(Path.Combine(folder,"O-Changes.tsv"),report);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("O save failed");Debug.Log("ESTATE_LAUNDRY_O "+report.Count);
 }
}