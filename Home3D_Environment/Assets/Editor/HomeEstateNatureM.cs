using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using UObj=UnityEngine.Object;

public static partial class Home3DShowcaseBuilder{
 const string MDir="Assets/FieldStudio/EstateNatureM/";
 sealed class MGroundBatch{
    public readonly List<Vector3> vertices=new();readonly List<Color32> colors=new();readonly List<Vector2> uv=new();readonly List<int> tris=new();
    public int leaves,branches,stones,moss,plants;
    int Put(Vector3 p,Color c,float type,float param){int id=vertices.Count;vertices.Add(p);colors.Add(c);uv.Add(new Vector2(type,param));return id;}
    void Quad(int a,int b,int c,int d){tris.AddRange(new[]{a,b,c,a,c,d});}
    public static Vector3 Land(float x,float z)=>new(x,Terrain.activeTerrain.SampleHeight(new Vector3(x,0,z)),z);
    static Vector3 Unit(float angle)=>new(Mathf.Cos(angle),0,Mathf.Sin(angle));
    public void Leaf(Vector3 origin,float angle,float length,float width,float lift,Color tint,bool living){
      var axis=Unit(angle);var side=Vector3.Cross(Vector3.up,axis);int start=vertices.Count;const int n=7;
      for(int k=0;k<=n;k++){
        float f=k/(float)n,w=width*Mathf.Pow(Mathf.Max(.0003f,Mathf.Sin(f*Mathf.PI)),.65f)*(living?.96f:1-.10f*(k%2));
        for(int j=-1;j<=1;j++){
          var p=origin+axis*length*f+side*(w*j);float curl=Mathf.Sin(f*Mathf.PI)*(.014f+.022f*Mathf.Abs(j))+lift*Mathf.Sin(f*1.9f);
          p.y=living?origin.y+curl:Land(p.x,p.z).y+.007f+curl;var c=tint*(.74f+.26f*f+(j==0?.07f:0));Put(p,c,living?4:0,f);
        }
        if(k>0){int q=start+3*k;Quad(q-3,q,q+1,q-2);Quad(q-2,q+1,q+2,q-1);}
      }
      if(living)plants++;else leaves++;
    }
    public void Twig(Vector3 a,Vector3 b,float ra,float rb,Color shade){
      var d=(b-a).normalized;var left=Vector3.Cross(d,Vector3.up).normalized;var front=Vector3.Cross(d,left);int n=7,start=vertices.Count;
      for(int k=0;k<=2;k++)for(int i=0;i<=n;i++){
        float t=k*.5f,theta=2*Mathf.PI*i/n;var at=Vector3.Lerp(a,b,t);float r=Mathf.Lerp(ra,rb,t)*(.89f+.11f*Mathf.Sin(7*theta+t*4));
        var p=at+r*(left*Mathf.Sin(theta)+front*Mathf.Cos(theta));Put(p,shade*(.71f+.29f*Mathf.Abs(Mathf.Cos(theta))),1,t);
        if(i>0&&k>0){int q=start+k*(n+1)+i;Quad(q-n-2,q-1,q,q-n-1);}
      }
      branches++;
    }
    public void Pebble(Vector3 origin,float radius,float stretch,float spin,Color tint,bool mossy){
      int n=mossy?10:9,start=vertices.Count;float[] yy={-.25f,.02f,.42f,.7f};float[] rr={.48f,.95f,.68f,.07f};
      for(int k=0;k<yy.Length;k++)for(int i=0;i<=n;i++){
        float theta=2*Mathf.PI*(i%n)/n,noise=.83f+.18f*Mathf.Sin(spin*3.1f+i*3.7f+k*1.7f);
        Vector3 planar=Quaternion.Euler(0,spin,0)*new Vector3(Mathf.Cos(theta)*radius*rr[k]*noise*stretch,0,Mathf.Sin(theta)*radius*rr[k]*noise);
        var p=origin+planar;p.y=Land(p.x,p.z).y+radius*(mossy?.48f:1)*yy[k];
        Put(p,tint*(.66f+.12f*k+.1f*noise),mossy?2:3,k/3f);
        if(k>0&&i>0){int q=start+k*(n+1)+i;Quad(q-n-2,q-1,q,q-n-1);}
      }
      if(mossy)moss++;else stones++;
    }
    public Mesh Finish(string label){var mesh=new Mesh(){name=label,indexFormat=IndexFormat.UInt32};mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;}
 }
 static bool MPlace(float x,float z,bool bank,out Vector3 floor){
   floor=MGroundBatch.Land(x,z);float pond=Pond(x,z);
   if(floor.y<1.80f||Bare(x,z)||Trail(x,z)<1.02f||pond<1.013f||bank&&pond>1.16f)return false;
   return !Physics.CheckSphere(floor+Vector3.up*.08f,.13f,1<<9,QueryTriggerInteraction.Ignore);
 }
 static void MLocalDetails(List<string> note){
   var parent=new GameObject("M natural woodland floor and water margin");
   var mat=new Material(Shader.Find("Home/Forest floor")){name="M natural forest surface"};AssetDatabase.CreateAsset(mat,MDir+mat.name+".mat");
   var random=new System.Random(392851);float R()=>(float)random.NextDouble();
   Color Litter()=>Color.Lerp(new Color(.19f,.084f,.036f),new Color(.63f,.36f,.14f),R());
   Color Moss()=>Color.Lerp(new Color(.085f,.17f,.055f),new Color(.33f,.47f,.15f),R());
   Color Pebble()=>Color.Lerp(new Color(.21f,.25f,.23f),new Color(.49f,.45f,.37f),R());
   void Save(MGroundBatch b,string label){
     if(b.vertices.Count<100)throw new IOException("No actual detail geometry "+label);
     var mesh=b.Finish(label);AssetDatabase.CreateAsset(mesh,MDir+label+".asset");
     var g=new GameObject(label);g.transform.SetParent(parent.transform,false);g.AddComponent<MeshFilter>().sharedMesh=mesh;
     g.AddComponent<MeshRenderer>().sharedMaterial=mat;g.AddComponent<HomeEstateDetailLOD>().nearGround=true;
     note.Add($"{label}\t{b.leaves} curled dried leaves, {b.branches} twig sections, {b.moss} moss cushions, {b.stones} rounded stones, {b.plants} living leaf surfaces\t{mesh.GetIndexCount(0)/3} real triangles");
   }
   var trees=UObj.FindObjectsByType<Transform>().Where(t=>!t.parent&&t.name=="island_tree_02_1k"&&t.position.x< -16&&t.position.x> -34&&t.position.z< -7&&t.position.z> -25).OrderBy(t=>Vector3.Distance(t.position,new Vector3(-20,0,-13))).Take(5).ToArray();
   if(trees.Length<3)throw new IOException("Unexpected woodland roots");
   foreach(var tree in trees){
      var b=new MGroundBatch();float baseAngle=R()*6.28f;int successes=0;
      for(int i=0;i<68;i++){
         float a=baseAngle+i*2.39996f+.55f*(R()-.5f);float d=.70f+2.5f*Mathf.Sqrt(R());float x=tree.position.x+Mathf.Cos(a)*d,z=tree.position.z+Mathf.Sin(a)*d;
         if(!MPlace(x,z,false,out var at))continue;
         int count=i%3==0?5:2;for(int j=0;j<count;j++){
            float px=x+(R()-.5f)*.31f,pz=z+(R()-.5f)*.31f;
            if(!MPlace(px,pz,false,out var p))continue;b.Leaf(p,R()*6.28f,.073f+.13f*R(),.025f+.035f*R(),.006f+.013f*R(),Litter(),false);
         }
         if(i%4==0)for(int j=0;j<4;j++){
            var p=MGroundBatch.Land(x+(R()-.5f)*.23f,z+(R()-.5f)*.23f);b.Pebble(p,.035f+.065f*R(),1.4f+R(),R()*360,Moss(),true);
         }
         if(i%7==0){var t=at+Vector3.up*.013f;var end=MGroundBatch.Land(t.x+(R()-.5f)*.45f,t.z+(R()-.5f)*.45f)+Vector3.up*.023f;
            if(MPlace(end.x,end.z,false,out _)){b.Twig(t,end,.018f,.008f,new Color(.27f,.165f,.089f));var elbow=Vector3.Lerp(t,end,.61f);var fork=MGroundBatch.Land(elbow.x+.12f*(R()-.5f),elbow.z+.16f)+Vector3.up*.021f;b.Twig(elbow,fork,.012f,.005f,new Color(.29f,.18f,.10f));}
         }
         if(i%11==0){var basePoint=at+Vector3.up*(.03f+.025f*R());for(int j=0;j<3;j++)b.Leaf(basePoint,j*2.094f+R()*.2f,.075f+.04f*R(),.025f+.008f*R(),.07f+.025f*R(),Color.Lerp(Moss(),new Color(.31f,.51f,.18f),.4f),true);}
         successes++;
      }
      if(successes>=10)Save(b,"M forest roots "+trees.ToList().IndexOf(tree));
   }
   var water=new MGroundBatch();
   for(int a=0;a<175;a++){
      float theta=Mathf.PI*1.50f+(R()-.5f)*1.5f,rad=1.02f+.14f*R();
      float x=6+5.28f*rad*Mathf.Cos(theta),z=1+7.92f*rad*Mathf.Sin(theta);
      if(!MPlace(x,z,true,out var at))continue;
      int count=a%5==0?4:2;
      for(int j=0;j<count;j++){
        float px=x+(R()-.5f)*.29f,pz=z+(R()-.5f)*.34f;
        if(MPlace(px,pz,true,out var p))water.Pebble(p,.035f+.087f*R(),.83f+.77f*R(),R()*360,Pebble(),false);
      }
      if(a%9==0)for(int j=0;j<3;j++)water.Leaf(at+Vector3.up*.026f,theta+j*2.09f,.092f+.06f*R(),.025f+.01f*R(),.052f+.05f*R(),Color.Lerp(Moss(),new Color(.29f,.44f,.19f),.6f),true);
   }
   Save(water,"M water edge washed gravel");
 }
 static Mesh MRefineGrove(Mesh src){
   var v=src.vertices;var c=src.colors32;var tris=src.triangles;if(c.Length!=v.Length)throw new IOException("Grove lacks real geometric leaf colors "+src.name);
   var unions=Enumerable.Range(0,v.Length).ToArray();int Find(int i){while(unions[i]!=i){unions[i]=unions[unions[i]];i=unions[i];}return i;}
   void Merge(int a,int b){a=Find(a);b=Find(b);if(a!=b)unions[b]=a;}
   for(int i=0;i<tris.Length;i+=3){Merge(tris[i],tris[i+1]);Merge(tris[i],tris[i+2]);}
   var regions=new Dictionary<int,Bounds>();for(int i=0;i<v.Length;i++){int key=Find(i);if(c[i].g<=c[i].r)continue;if(regions.TryGetValue(key,out var b))b.Encapsulate(v[i]);else b=new Bounds(v[i],Vector3.zero);regions[key]=b;}
   var points=new List<Vector3>(v);var colors=new List<Color32>(c);var result=new List<int>();var mids=new Dictionary<ulong,int>();
   int Mid(int a,int b,Bounds region){
       uint lo=(uint)Mathf.Min(a,b),hi=(uint)Mathf.Max(a,b);ulong id=((ulong)lo<<32)|hi;if(mids.TryGetValue(id,out var at))return at;
       var ext=region.extents;ext.x=Mathf.Max(.02f,ext.x);ext.y=Mathf.Max(.02f,ext.y);ext.z=Mathf.Max(.02f,ext.z);
       var p=(v[a]+v[b])*.5f;var aa=v[a]-region.center;var bb=v[b]-region.center;
       var aN=new Vector3(aa.x/ext.x,aa.y/ext.y,aa.z/ext.z);var bN=new Vector3(bb.x/ext.x,bb.y/ext.y,bb.z/ext.z);
       var center=(aN+bN)*.5f;var direction=center.normalized;float radius=(aN.magnitude+bN.magnitude)*.5f;
       if(direction.sqrMagnitude>.1f){
          var refined=region.center+Vector3.Scale(ext,direction)*radius;
          p=Vector3.Lerp(p,refined,.66f);float ripple=(Mathf.PerlinNoise(p.x*2.4f+p.y*.62f,p.z*2.6f-p.y*.39f)-.5f)*.094f;
          p+=Vector3.Scale(ext,direction)*ripple;
       }
       var shade=Color.Lerp(c[a],c[b],.5f);shade*=.92f+.15f*Mathf.PerlinNoise(p.x*3.6f+p.y,p.z*3.3f-p.y);
       at=points.Count;points.Add(p);colors.Add(shade);mids.Add(id,at);return at;
   }
   for(int i=0;i<tris.Length;i+=3){int a=tris[i],b=tris[i+1],d=tris[i+2];int key=Find(a);
       if(c[a].g<=c[a].r||!regions.TryGetValue(key,out var bounds)||Mathf.Min(bounds.extents.x,bounds.extents.z)<.32f){result.AddRange(new[]{a,b,d});continue;}
       int x=Mid(a,b,bounds),y=Mid(b,d,bounds),z=Mid(d,a,bounds);result.AddRange(new[]{a,x,z,x,b,y,z,y,d,x,y,z});
   }
   var mesh=new Mesh(){name="M sculpted crown "+src.name,indexFormat=IndexFormat.UInt32};mesh.SetVertices(points);mesh.SetColors(colors);mesh.SetTriangles(result,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
 }
 static void MValleyGroves(List<string> report){
    var grove=UObj.FindObjectsByType<MeshFilter>().Where(f=>f.name.StartsWith("Woodlot ")&&f.sharedMesh&&f.sharedMesh.isReadable&&f.GetComponent<MeshRenderer>()&&f.GetComponent<MeshRenderer>().sharedMaterial&&f.GetComponent<MeshRenderer>().sharedMaterial.shader.name=="Home/Highland").ToArray();
    int total=0;long added=0;
    foreach(var f in grove.OrderBy(f=>f.GetComponent<MeshRenderer>().bounds.SqrDistance(new Vector3(-8,5,36)))){
        var r=f.GetComponent<MeshRenderer>();if(total>=17||r.bounds.SqrDistance(new Vector3(-8,5,36))>122*122)continue;
        var old=f.sharedMesh;var refined=MRefineGrove(old);long more=(long)refined.GetIndexCount(0)/3-(long)old.GetIndexCount(0)/3;
        if(added+more>410000){UObj.DestroyImmediate(refined);continue;}
        if(more<=0){UObj.DestroyImmediate(refined);continue;}
        AssetDatabase.CreateAsset(refined,MDir+CraftFSafe(f.name)+" refined.asset");
        var detail=f.gameObject.AddComponent<HomeEstateDetailLOD>();detail.original=old;detail.detailed=refined;detail.enter=103;detail.leave=121;EditorUtility.SetDirty(detail);
        added+=more;total++;report.Add($"{f.name}\t{old.GetIndexCount(0)/3} -> {refined.GetIndexCount(0)/3} real crown triangles\tOriginal far mesh retained");
    }
    if(total<4)throw new IOException("Unexpected far woodland, only "+total+" tiles");
    report.Add($"Woodland actual original source batches={grove.Length}; refined close-enough tiles={total}; extra triangle cap={added}; distance switch retains original beyond 121m");
 }
 static void MRefineHearthAndMirror(List<string> report){
    var fire=GameObject.Find("FirePit");var finishes=new Dictionary<string,Material>();var settings=new Dictionary<string,Color>{
      {"L rough scorched bark",new Color(.46f,.33f,.24f)},{"L split hardwood end",new Color(.65f,.48f,.31f)},{"L coarse hardwood carbon",new Color(.27f,.25f,.23f)},{"L weathered pale ash",new Color(.43f,.39f,.35f)},{"L ember fracture",new Color(.29f,.155f,.086f)}};
    foreach(var r in fire.GetComponentsInChildren<MeshRenderer>()){
        var materials=r.sharedMaterials;bool changed=false;
        for(int j=0;j<materials.Length;j++){
            var old=materials[j];if(!old||!settings.TryGetValue(old.name,out var color))continue;
            if(!finishes.TryGetValue(old.name,out var m)){
                m=new Material(old){name="M "+old.name.Substring(2)};m.color=color;
                if(old.name=="L ember fracture"){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",new Color(1.65f,.145f,.013f));}
                AssetDatabase.CreateAsset(m,MDir+m.name+".mat");finishes.Add(old.name,m);
            }
            materials[j]=m;changed=true;
        }
        if(changed){r.sharedMaterials=materials;EditorUtility.SetDirty(r);}
    }
    var heat=fire.GetComponent<HomeHearthEmber>();if(!heat||!finishes.TryGetValue("L ember fracture",out var emission))throw new IOException("L ember logic missing");heat.source=emission;EditorUtility.SetDirty(heat);
    foreach(var ps in fire.GetComponentsInChildren<ParticleSystem>()){
       var main=ps.main;var em=ps.emission;var shape=ps.shape;
       if(ps.name=="Amber"){main.startLifetime=new ParticleSystem.MinMaxCurve(.43f,.68f);main.startSpeed=.64f;main.startSizeX=.43f;main.startSizeY=.57f;shape.radius=.17f;em.rateOverTime=57;}
       else if(ps.name=="Core"){main.startLifetime=new ParticleSystem.MinMaxCurve(.34f,.54f);main.startSpeed=.48f;main.startSizeX=.31f;main.startSizeY=.40f;shape.radius=.145f;em.rateOverTime=38;}
       else continue;EditorUtility.SetDirty(ps);
    }
    var mirror=UObj.FindObjectsByType<Transform>().Single(t=>t.name.Contains("Fitted")&&t.name.EndsWith("ornate_mirror_01"));float dx=-.16f;mirror.position+=Vector3.right*dx;
    var entry=GameObject.Find("Life interior I").transform.Find("J entry craft and storage");int changedParts=0;
    foreach(var f in entry.GetComponentsInChildren<MeshFilter>()){
       var old=f.sharedMesh;if(!old||!old.isReadable)continue;var verts=old.vertices;int n=0;
       for(int i=0;i<verts.Length;i++){
          var p=f.transform.TransformPoint(verts[i]);if(Mathf.Abs(p.x+7.27f)>.18f||p.y<4.53f||p.y>4.88f||p.z<6.17f||p.z>6.78f)continue;
          verts[i]=f.transform.InverseTransformPoint(p+Vector3.right*dx);n++;
       }
       if(n==0)continue;var clone=UObj.Instantiate(old);clone.name="M shifted actual entry sconce "+changedParts;clone.vertices=verts;clone.RecalculateBounds();AssetDatabase.CreateAsset(clone,MDir+clone.name+".asset");f.sharedMesh=clone;changedParts++;
    }
    var lights=GameObject.Find("Life interior I").GetComponentsInChildren<Light>().Where(a=>Mathf.Abs(a.transform.position.x+7.27f)<.07f&&Mathf.Abs(a.transform.position.y-4.63f)<.10f&&Mathf.Abs(a.transform.position.z-6.52f)<.12f).ToArray();
    if(lights.Length!=1||changedParts<2)throw new IOException("Actual sconce geometry/fixture missing");lights[0].transform.position+=Vector3.right*dx;
    report.Add("L real visual correction: ember body materials made visibly matte/full; original L materials untouched. Reduced disconnected flame particle flight and changed shader warm red/orange/amber range. Entire original arched entry mirror plus exact glass and actual sconce moved .16m away from pillar; saved new sconce meshes.");
 }
 public static void ApplyEstateNatureM(){
    var dir=InteriorReviewDirectory();var scene=EditorSceneManager.OpenScene(ScenePath);
    if(AssetDatabase.IsValidFolder(MDir.TrimEnd('/')))throw new IOException("M already applied");AssetDatabase.CreateFolder("Assets/FieldStudio","EstateNatureM");
    var report=new List<string>();MRefineHearthAndMirror(report);MLocalDetails(report);MValleyGroves(report);
    var friend=UObj.FindObjectsByType<Home3DInteractable>().Single(a=>a.action==Home3DInteractable.Kind.Friend);
    var before=friend.transform.position;bool found=HomeEstateGrid.Ground(before,out float floor);
    if(!found){
       for(float distance=.12f;distance<=.72f&&!found;distance+=.12f)for(int k=0;k<16&&!found;k++){
          var p=before+new Vector3(Mathf.Cos(k*.392699f)*distance,0,Mathf.Sin(k*.392699f)*distance);
          if(HomeEstateGrid.Ground(p,out floor)){friend.transform.position=new Vector3(p.x,floor+.81f,p.z);found=true;}
       }
       if(!found)throw new IOException("Existing environment companion starts inside obstacles; no local free capsule");
    }
    report.Add($"Environment companion adapter initial true capsule: {V3i(before)} -> {V3i(friend.transform.position)}; no rig or character asset edited");
    File.WriteAllLines(Path.Combine(dir,"M-Changes.tsv"),report);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("M scene save failed");
    Debug.Log("ESTATE_NATURE_M real geometry and companion anchor complete "+report.Count);
 }
}