using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UObj=UnityEngine.Object;

public static partial class Home3DShowcaseBuilder {
 const string PDir="Assets/FieldStudio/EstateLandscapeP2/";
 static Vector3 PCatmull(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float t)=>
   .5f*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t);
 static Mesh PRefineBorder(Mesh old,ref int petalBudget,ref int leafBudget,out int petals,out int leaves){
   var v=old.vertices;var n=old.normals;var c=old.colors32;var t=old.triangles;var foot=new List<Vector4>();old.GetUVs(1,foot);
   if(v.Length!=c.Length||v.Length!=n.Length||v.Length!=foot.Count){petals=leaves=0;return null;}
   var union=Enumerable.Range(0,v.Length).ToArray();
   int Find(int i){while(union[i]!=i){union[i]=union[union[i]];i=union[i];}return i;}
   void Merge(int a,int b){a=Find(a);b=Find(b);if(a!=b)union[b]=a;}
   for(int i=0;i<t.Length;i+=3){Merge(t[i],t[i+1]);Merge(t[i],t[i+2]);}
   var groups=new Dictionary<int,List<int>>();var counts=new Dictionary<int,int>();
   for(int i=0;i<v.Length;i++){int id=Find(i);if(!groups.TryGetValue(id,out var g))groups[id]=g=new List<int>();g.Add(i);}
   for(int i=0;i<t.Length;i+=3){int id=Find(t[i]);counts[id]=counts.TryGetValue(id,out int count)?count+1:1;}
   var vv=new List<Vector3>(v);var nn=new List<Vector3>(n);var cc=new List<Color32>(c);var ff=new List<Vector4>(foot);var tris=new List<int>();var replaced=new HashSet<int>();
   var uv=new List<Vector2>();old.GetUVs(0,uv);if(uv.Count!=v.Length)uv=Enumerable.Repeat(Vector2.zero,v.Length).ToList();
   petals=leaves=0;
   foreach(var entry in groups.OrderBy(g=>Mathf.Min(Vector3.Distance((Vector3)foot[g.Value[0]],new Vector3(5.9f,2,-7.5f)),Vector3.Distance((Vector3)foot[g.Value[0]],new Vector3(-7.3f,2,4.5f))))){
      var g=entry.Value;int first=g[0];var root=foot[first];if(g.Count!=24&&g.Count!=30||g[g.Count-1]-first!=g.Count-1||!counts.TryGetValue(entry.Key,out int ct))continue;
      bool nearBank=root.x>=.8f&&root.x<=12.4f&&root.z>=-12&&root.z<=.8f;
      bool nearHome=root.x>=-12.2f&&root.x<=-1.5f&&root.z>=2.8f&&root.z<=6.7f;
      if(!nearBank&&!nearHome||g.Any(i=>foot[i]!=root))continue;
      Vector3 dye=Vector3.zero;foreach(int i in g)dye+=new Vector3(c[i].r,c[i].g,c[i].b)/255f;dye/=g.Count;
      bool flower=g.Count==30&&ct==40&&(dye.x>dye.y*1.17f||dye.z>dye.y*1.12f||dye.x>.63f&&dye.y>.55f&&dye.z>.43f)&&petalBudget>0;
      bool blade=g.Count==24&&ct==28&&dye.y>dye.x*1.07f&&leafBudget>0;if(!flower&&!blade)continue;
      int rows=flower?6:8,cols=flower?5:3,hr=flower?10:12,hc=flower?9:5;
      Vector3 sample(float u,float q){
        float f=q*(rows-1),x=u*(cols-1);int j=Mathf.Min(rows-2,Mathf.FloorToInt(f)),i=Mathf.Min(cols-2,Mathf.FloorToInt(x));float a=x-i,b=f-j;
        Vector3 row(int z){int k=first+Mathf.Clamp(z,0,rows-1)*cols;return PCatmull(v[k+Mathf.Clamp(i-1,0,cols-1)],v[k+i],v[k+i+1],v[k+Mathf.Clamp(i+2,0,cols-1)],a);}
        return PCatmull(row(j-1),row(j),row(j+1),row(j+2),b);
      }
      float len=(sample(.5f,1)-sample(.5f,0)).magnitude;
      if(len<.018f||len>.36f)continue;
      int begin=vv.Count;for(int j=0;j<hr;j++)for(int i=0;i<hc;i++){
         float q=j/(float)(hr-1),u=i/(float)(hc-1);
         float fu=u*(cols-1),fq=q*(rows-1);int ri=Mathf.Min(rows-2,Mathf.FloorToInt(fq)),ci=Mathf.Min(cols-2,Mathf.FloorToInt(fu)),k=first+ri*cols+ci;
         float du=fu-ci,dq=fq-ri;
         var normal=Vector3.Lerp(Vector3.Lerp(n[k],n[k+1],du),Vector3.Lerp(n[k+cols],n[k+cols+1],du),dq).normalized;
         var shade=Color.Lerp(Color.Lerp(c[k],c[k+1],du),Color.Lerp(c[k+cols],c[k+cols+1],du),dq);
         var pos=sample(u,q);float edge=Mathf.Abs(2*u-1),mid=Mathf.Sin(q*Mathf.PI);
         // real geometrical veins, soft edge roll, asymmetric serration. Keep attachment at the base.
         var lateral=sample(1,q)-sample(0,q);
         if(flower){pos+=normal*len*mid*(.041f*edge*edge*Mathf.Sin(q*12.7f+first*.023f)+.032f*Mathf.Exp(-29*(u-.5f)*(u-.5f)));shade*=1+.036f*mid*Mathf.Cos((u-.5f)*26+q*7);}
         else{pos+=normal*len*mid*(.019f*Mathf.Exp(-35*(u-.5f)*(u-.5f))+.019f*edge*edge*Mathf.Sin(q*30.7f));pos+=lateral.normalized*(len*.012f*mid*edge*edge*Mathf.Sin(q*35.3f+first*.021f)*Mathf.Sign(u-.5f));shade*=1+.065f*Mathf.Exp(-25*(u-.5f)*(u-.5f))*mid;}
         vv.Add(pos);nn.Add(normal);cc.Add(shade);ff.Add(root);uv.Add(new Vector2(flower?2+u:4+u,q));
         if(i*j>0){int at=vv.Count-1;tris.AddRange(new[]{at-hc-1,at-1,at,at,at-hc,at-hc-1});}
      }
      // Only smooth the new isolated components; all older normals/colors/foot anchors remain exact.
      for(int j=0;j<hr;j++)for(int i=0;i<hc;i++){
         int at=begin+j*hc+i;var a=vv[begin+j*hc+Mathf.Max(0,i-1)];var b=vv[begin+j*hc+Mathf.Min(hc-1,i+1)];var d=vv[begin+Mathf.Max(0,j-1)*hc+i];var e=vv[begin+Mathf.Min(hr-1,j+1)*hc+i];var norm=Vector3.Cross(b-a,e-d).normalized;
         if(norm.sqrMagnitude>.5f){if(Vector3.Dot(norm,nn[at])<0)norm=-norm;nn[at]=norm;}
      }
      replaced.Add(entry.Key);if(flower){petals++;petalBudget--;}else{leaves++;leafBudget--;}if(petalBudget<=0&&leafBudget<=0)break;
   }
   if(petals+leaves==0)return null;
   for(int i=0;i<t.Length;i+=3)if(!replaced.Contains(Find(t[i])))tris.AddRange(new[]{t[i],t[i+1],t[i+2]});
   var result=new Mesh(){name="P curled close flowers "+old.name,indexFormat=IndexFormat.UInt32};result.SetVertices(vv);result.SetNormals(nn);result.SetColors(cc);result.SetUVs(0,uv);result.SetUVs(1,ff);result.SetTriangles(tris,0);result.bounds=old.bounds;return result;
 }
 static void PFlowerGeometry(List<string> report){
   var vis=UObj.FindObjectsByType<Home3DVisibility>().Single();var cells=vis.cells;int pp=680,ll=310,total=0;long net=0;
   foreach(int i in Enumerable.Range(0,cells.Length).OrderBy(i=>Mathf.Min(cells[i].high.bounds.SqrDistance(new Vector3(5.95f,2,-7.5f)),cells[i].high.bounds.SqrDistance(new Vector3(-7.3f,2,4.5f))))){
      var cell=cells[i];if(pp+ll<=0||total>=7)break;if(!cell.high||!cell.high.isReadable)continue;var b=cell.high.bounds;
      if(Mathf.Min(b.SqrDistance(new Vector3(5.95f,2,-7.5f)),b.SqrDistance(new Vector3(-7.3f,2,4.5f)))>85)continue;
      int batchP=Mathf.Min(pp,245),batchL=Mathf.Min(ll,115);var refined=PRefineBorder(cell.high,ref batchP,ref batchL,out int petals,out int leaves);if(!refined)continue;pp-=petals;ll-=leaves;
      var old=cell.high;AssetDatabase.CreateAsset(refined,PDir+"P high flower cell "+i+".asset");cell.high=refined;cell.filter.sharedMesh=refined;cells[i]=cell;
      long more=(long)refined.GetIndexCount(0)/3-(long)old.GetIndexCount(0)/3;net+=more;total++;
      report.Add($"Actual close flower cell {cell.filter.name}: {petals} curved petals, {leaves} detailed serrated leaves; +{more} real triangles; exact original plant anchor, original low LOD retained");
   }
   if(total<2||680-pp<180||310-ll<35||net>160000)throw new IOException($"Insufficient actual botanical targets cells={total} petals={680-pp} leaves={310-ll} triangles={net}");
   vis.cells=cells;EditorUtility.SetDirty(vis);report.Add($"Botanical totals: cells={total} petals={680-pp} leaves={310-ll}; net triangles={net}");
 }
 sealed class PBatch{
   public readonly List<Vector3> v=new();public readonly List<int> t=new();public readonly List<Color32> c=new();public readonly List<Vector2> uv=new();
   public int Put(Vector3 p,Color tint,Vector2 tc){int r=v.Count;v.Add(p);c.Add(tint);uv.Add(tc);return r;}
   public void Quad(Vector3 a,Vector3 b,Vector3 d,Vector3 e,Color dye){
      int k=v.Count;Put(a,dye,new(a.x*.48f,a.z*.48f));Put(b,dye,new(b.x*.48f,b.z*.48f));Put(d,dye,new(d.x*.48f,d.z*.48f));Put(e,dye,new(e.x*.48f,e.z*.48f));t.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
   }
   public Mesh Finish(string name){var m=new Mesh(){name=name,indexFormat=IndexFormat.UInt32};m.SetVertices(v);m.SetColors(c);m.SetUVs(0,uv);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateTangents();return m;}
 }
 static void PSave(PBatch batch,Transform parent,string label,Material mat){
   var mesh=batch.Finish(label);AssetDatabase.CreateAsset(mesh,PDir+label+".asset");var g=new GameObject(label);g.transform.SetParent(parent,false);g.AddComponent<MeshFilter>().sharedMesh=mesh;var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.Off;
 }
 static void PRoofs(Transform parent,List<string> report){
   var f=UObj.FindObjectsByType<MeshFilter>().Single(x=>x.name=="Hamlet Roof");var r=f.GetComponent<MeshRenderer>();if(!r.enabled||!f.sharedMesh.isReadable)throw new IOException("Actual hamlet roof not available");
   var mesh=f.sharedMesh;var pos=mesh.vertices;var normals=mesh.normals;int stride=Resources.GetBuiltinResource<Mesh>("Cube.fbx").vertexCount;
   if(stride<20||pos.Length%stride!=0)throw new IOException("Actual combined roof topology mismatch "+pos.Length+"/"+stride);
   var panels=new List<(Vector3 origin,Vector3 up,Vector3 across,Vector3 normal,float length,float width)>();
   for(int k=0;k<pos.Length;k+=stride){
      for(int fi=0;fi<stride;fi++){
         var no=f.transform.TransformDirection(normals[k+fi]).normalized;if(no.y<.68f||no.y>.94f)continue;
         var corners=new List<Vector3>();for(int j=0;j<stride;j++)if(Vector3.Dot(no,f.transform.TransformDirection(normals[k+j]).normalized)>.9995f){var p=f.transform.TransformPoint(pos[k+j]);if(!corners.Any(x=>(x-p).sqrMagnitude<1e-6f))corners.Add(p);}
         if(corners.Count!=4)continue;var low=corners.OrderBy(x=>x.y).ThenBy(x=>x.x).First();var other=corners.Where(x=>(x-low).sqrMagnitude>.001f).OrderBy(x=>(x-low).sqrMagnitude).ToArray();
         var incline=other.Take(2).OrderByDescending(x=>x.y).First()-low;var across=other.Take(2).OrderBy(x=>x.y).First()-low;
         float length=incline.magnitude,width=across.magnitude;if(length*width<19||incline.y<1.1f||Mathf.Abs(across.y)>.2f||low.x< -69||low.x>26||low.z<80||low.z>115)break;
         panels.Add((low,incline.normalized,across.normalized,no,length,width));break;
      }
   }
   if(panels.Count<6)throw new IOException("Fewer than six verified real sloped roof faces "+panels.Count);
   panels=panels.OrderBy(x=>Vector3.Distance(x.origin,new Vector3(-22,8,101))).Take(16).ToList();
   var batches=new[]{new PBatch(),new PBatch(),new PBatch()};var gutter=new PBatch();int tiles=0,gutters=0;var rng=new System.Random(7192);
   foreach(var p in panels){
      int rows=Mathf.CeilToInt(p.length/.47f),cols=Mathf.CeilToInt(p.width/.58f);float dy=p.length/rows,dx=p.width/cols;
      if(rows<3||cols<3)continue;
      Vector3 At(float a,float b,float top)=>p.origin+p.up*a+p.across*b+p.normal*top;
      for(int j=0;j<rows;j++)for(int i=-1;i<=cols;i++){
         float lo=Mathf.Max(0,(i+(j%2)*.5f)*dx+.008f),hi=Mathf.Min(p.width,(i+1+(j%2)*.5f)*dx-.008f);
         if(hi-lo<.055f)continue;float bottom=j*dy,upper=Mathf.Min(p.length,(j+1)*dy+.042f);
         Vector3 a=At(bottom,lo,.047f),b=At(bottom,hi,.047f),d=At(upper,hi,.017f),e=At(upper,lo,.017f);
         var batch=batches[rng.Next(3)];if(Vector3.Dot(Vector3.Cross(b-a,d-a),p.normal)<0) (b,e)=(e,b);
         batch.Quad(a,b,d,e,Color.white);var f0=At(bottom,lo,.011f);var f1=At(bottom,hi,.011f);batch.Quad(f0,f1,At(bottom,hi,.047f),At(bottom,lo,.047f),Color.white);tiles++;
      }
      // Continuous open zinc eaves channel referenced to the exact low edge.
      var outward=Vector3.ProjectOnPlane(-p.up,Vector3.up).normalized;var basePoint=p.origin+outward*.075f-Vector3.up*.045f;
      for(int i=0;i<9;i++){
         float a=Mathf.PI*i/9,b=Mathf.PI*(i+1)/9;
         Vector3 A(float theta,float w)=>basePoint+p.across*w+outward*(Mathf.Cos(theta)*.102f)-Vector3.up*(Mathf.Sin(theta)*.103f);
         gutter.Quad(A(a,0),A(b,0),A(b,p.width),A(a,p.width),Color.white);
      }gutters++;
   }
   var source=r.sharedMaterial;for(int i=0;i<3;i++){var m=new Material(source){name="P natural slate tone "+i};if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",m.GetColor("_BaseColor")*new[]{.90f,1f,1.07f}[i]);AssetDatabase.CreateAsset(m,PDir+m.name+".mat");PSave(batches[i],parent,"P staggered village slate "+i,m);}
   var metal=new Material(source){name="P dark weathered zinc"};if(metal.HasProperty("_BaseColor"))metal.SetColor("_BaseColor",new Color(.24f,.27f,.26f));if(metal.HasProperty("_Smoothness"))metal.SetFloat("_Smoothness",.30f);AssetDatabase.CreateAsset(metal,PDir+metal.name+".mat");PSave(gutter,parent,"P village real open eave gutters",metal);
   report.Add($"Village existing exact roof mesh {mesh.name}; {panels.Count} actual slopes from actual normals/corners, {tiles} staggered raised slate tiles and {gutters} modeled open eave gutters (not texture). Original roof shells/structures retained.");
 }
 sealed class PGround{
   readonly List<(Vector3 a,Vector3 b,Vector3 c)> triangles=new();readonly Dictionary<Vector2Int,List<int>> map=new();
   Vector2Int Key(float x,float z)=>new(Mathf.FloorToInt(x/5),Mathf.FloorToInt(z/5));
   public PGround(){
      foreach(var f in UObj.FindObjectsByType<MeshFilter>().Where(x=>x.transform.parent&&x.transform.parent.name.StartsWith("Valley ")&&(x.name=="Pasture"||x.name=="Heather ridge")&&x.sharedMesh&&x.sharedMesh.isReadable)){
         var v=f.sharedMesh.vertices;var tr=f.sharedMesh.triangles;
         for(int i=0;i<tr.Length;i+=3){var a=f.transform.TransformPoint(v[tr[i]]);var b=f.transform.TransformPoint(v[tr[i+1]]);var c=f.transform.TransformPoint(v[tr[i+2]]);var lo=Key(Mathf.Min(a.x,b.x,c.x),Mathf.Min(a.z,b.z,c.z));var hi=Key(Mathf.Max(a.x,b.x,c.x),Mathf.Max(a.z,b.z,c.z));if(hi.x< -18||lo.x>14||hi.y<15||lo.y>32)continue;int id=triangles.Count;triangles.Add((a,b,c));for(int x=lo.x;x<=hi.x;x++)for(int z=lo.y;z<=hi.y;z++){var key=new Vector2Int(x,z);if(!map.TryGetValue(key,out var list))map[key]=list=new();list.Add(id);}}
      }
      if(triangles.Count<300)throw new IOException("Actual valley field ground missing");
   }
   public bool Surface(float x,float z,out Vector3 p){p=new Vector3(x,-999,z);if(!map.TryGetValue(Key(x,z),out var list))return false;
      foreach(int i in list){var t=triangles[i];float ux=t.b.x-t.a.x,uz=t.b.z-t.a.z,vx=t.c.x-t.a.x,vz=t.c.z-t.a.z,qx=x-t.a.x,qz=z-t.a.z,den=ux*vz-uz*vx;if(Mathf.Abs(den)<1e-8f)continue;float s=(qx*vz-qz*vx)/den,zeta=(ux*qz-uz*qx)/den;if(s<-.0001f||zeta<-.0001f||s+zeta>1.0001f)continue;float y=t.a.y+s*(t.b.y-t.a.y)+zeta*(t.c.y-t.a.y);if(y>p.y)p.y=y;}
      return p.y>-998;
   }
 }
 static void PFields(Transform parent,List<string> report){
    var ground=new PGround();var old=UObj.FindObjectsByType<MeshRenderer>().First(x=>x.name.StartsWith("Woodlot ")&&x.sharedMaterial&&x.sharedMaterial.shader.name=="Home/Highland");
    var occupied=new HashSet<Vector2Int>();Vector2Int Key(float x,float z)=>new(Mathf.RoundToInt(x/2),Mathf.RoundToInt(z/2));
    foreach(var f in UObj.FindObjectsByType<MeshFilter>().Where(x=>x.name.StartsWith("Woodlot ")&&x.sharedMesh&&x.sharedMesh.isReadable)){
      var rb=f.GetComponent<MeshRenderer>().bounds;if(rb.max.z<76||rb.min.z>155||rb.max.x< -80||rb.min.x>35)continue;var vs=f.sharedMesh.vertices;var cs=f.sharedMesh.colors32;if(vs.Length!=cs.Length)continue;
      for(int i=0;i<vs.Length;i++){var col=cs[i];if(col.r<=col.g*1.12f||col.g<col.b)continue;var p=f.transform.TransformPoint(vs[i]);var key=Key(p.x,p.z);for(int a=-1;a<=1;a++)for(int b=-1;b<=1;b++)occupied.Add(key+new Vector2Int(a,b));}
    }
    var homes=new List<Vector2>();for(int i=-36;i<36;i+=4)if(i!=0&&i!=12&&i!=-20)homes.Add(new Vector2(i*3+Mathf.Sin(i)*1.74f,99+4*Mathf.Sin(i*3*.05f)+(i%8==0?7+Mathf.Sin(i)*2:-8+Mathf.Sin(2*i)*3)));
    bool Free(Vector3 p)=>p.z>81&&p.z<151&&p.x> -70&&p.x<30&&!occupied.Contains(Key(p.x,p.z))&&!homes.Any(h=>(h-new Vector2(p.x,p.z)).sqrMagnitude<67)&&Mathf.Abs(p.z-(99+4*Mathf.Sin(p.x*.05f)))>3.2f;
    var warp=new Vector2(.841f,.54f);Vector2 Lane(Vector2 w)=>new(w.x*warp.x+w.y*warp.y,-w.x*warp.y+w.y*warp.x);
    Vector2 World(Vector2 st)=>new(st.x*warp.x-st.y*warp.y,st.x*warp.y+st.y*warp.x);
    var batch=new PBatch();int total=0,actualPatches=0;var used=new HashSet<Vector2Int>();var rng=new System.Random(58322);
    foreach(var target in new[]{new Vector2(-31,124),new Vector2(-5,129),new Vector2(14,112),new Vector2(-22,86),new Vector2(11,86),new Vector2(-50,116)}){
       var l=Lane(target);var cell=new Vector2Int(Mathf.FloorToInt(l.x/37),Mathf.FloorToInt(l.y/22));if(!used.Add(cell))continue;float cx=cell.x*37+17.4f,cz=cell.y*22+9.3f;int count=0;
       // Raised rows follow the actual triangulated valley surface; no new flat texture and no road or house overlap.
       Color tint=Color.Lerp(new Color(.25f,.32f,.12f),new Color(.33f,.38f,.16f),(float)rng.NextDouble());
       for(int row=-5;row<=5;row++)for(int s=0;s<21;s++){
          float xx=cx+(s-10)*1.16f,zz=cz+row*1.13f;var world=World(new Vector2(xx,zz));if(!ground.Surface(world.x,world.y,out var p)||!Free(p))continue;
          var axis=new Vector3(warp.x,0,warp.y);var side=Vector3.Cross(Vector3.up,axis);var a=p-axis*.56f;var b=p+axis*.56f;if(!ground.Surface(a.x,a.z,out a)||!ground.Surface(b.x,b.z,out b)||!Free(a)||!Free(b))continue;
          Vector3 L(Vector3 at,float offset){var q=at+side*offset;return ground.Surface(q.x,q.z,out var floor)?floor:q;}
          var a0=L(a,-.29f)+Vector3.up*.015f;var a1=L(a,.29f)+Vector3.up*.015f;var b0=L(b,-.29f)+Vector3.up*.015f;var b1=L(b,.29f)+Vector3.up*.015f;
          float rise=.25f+.12f*(float)rng.NextDouble();var aa=a+Vector3.up*rise;var bb=b+Vector3.up*(rise*.91f);
          batch.Quad(a0,b0,bb,aa,tint*.83f);batch.Quad(aa,bb,b1,a1,tint*.99f);
          for(int leaf=0;leaf<2;leaf++){float u=.29f+leaf*.42f;var baseP=Vector3.Lerp(a,b,u)+Vector3.up*(rise*.51f);float roll=(leaf==0?-1:1)*(.18f+.08f*(float)rng.NextDouble());var tip=baseP+side*roll+Vector3.up*.21f;batch.Quad(baseP-axis*.08f,baseP+axis*.08f,tip+axis*.033f,tip-axis*.033f,tint*1.1f);}
          count++;total++;
       }if(count>=22){actualPatches++;report.Add($"Valley agricultural terrace parcel {cell}: {count} physical raised crop-row segments; actual triangle surface and tree/house/road clearance");}
    }
    if(actualPatches<2||total<90)throw new IOException($"Insufficient actual valley rows {actualPatches}/{total}");
    var m=new Material(old.sharedMaterial){name="P hillside cropped hedgerows"};m.SetFloat("_Kind",1);AssetDatabase.CreateAsset(m,PDir+m.name+".mat");PSave(batch,parent,"P valley real cultivated rows",m);
    report.Add($"Actual field geometry total {total} segments in {actualPatches} parcels, triangles {batch.t.Count/3}; climate/fog existing Highland shader, no fake paste or player colliders");
 }
 public static void ApplyEstateLandscapeP(){
   string dir=InteriorReviewDirectory();var scene=EditorSceneManager.OpenScene(ScenePath);if(AssetDatabase.IsValidFolder(PDir.TrimEnd('/')))throw new IOException("P already exists");AssetDatabase.CreateFolder("Assets/FieldStudio","EstateLandscapeP2");
   var notes=new List<string>();PFlowerGeometry(notes);
   var root=new GameObject("P architecture and cultivated valley details").transform;PRoofs(root,notes);PFields(root,notes);
   File.WriteAllLines(Path.Combine(dir,"P-Changes.tsv"),notes);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("P scene save");Debug.Log("ESTATE_LANDSCAPE_P "+notes.Count);
 }
 public static void RefineEstateLandscapePFields(){
   string dir=InteriorReviewDirectory();var scene=EditorSceneManager.OpenScene(ScenePath);const string folder="Assets/FieldStudio/EstateLandscapeP3/";
   if(AssetDatabase.IsValidFolder(folder.TrimEnd('/')))throw new IOException("P3 already exists");AssetDatabase.CreateFolder("Assets/FieldStudio","EstateLandscapeP3");
   var original=UObj.FindObjectsByType<MeshFilter>().Single(f=>f.name=="P valley real cultivated rows");var rr=original.GetComponent<MeshRenderer>();var old=original.sharedMesh;
   if(!rr.enabled||!old.isReadable)throw new IOException("P crop source not enabled");
   var v=old.vertices;var color=old.colors32;if(v.Length%16!=0||v.Length!=color.Length)throw new IOException("Actual P field segments no longer match");
   Vector2 Lane(Vector3 w)=>new(.841f*w.x+.54f*w.z,-.54f*w.x+.841f*w.z);
   var clusters=new Dictionary<Vector2Int,List<(int first,Vector2 lane)>>();
   for(int i=0;i<v.Length;i+=16){Vector3 center=Vector3.zero;for(int j=0;j<16;j++)center+=original.transform.TransformPoint(v[i+j]);center/=16;var lane=Lane(center);var key=new Vector2Int(Mathf.FloorToInt(lane.x/37),Mathf.FloorToInt(lane.y/22));if(!clusters.TryGetValue(key,out var list))clusters[key]=list=new();list.Add((i,lane));}
   var coherent=clusters.OrderByDescending(c=>c.Value.Count).First();if(coherent.Value.Count<100)throw new IOException("No coherent planted field");
   float centerZ=coherent.Key.y*22+9.3f;
   var rows=coherent.Value.GroupBy(p=>Mathf.RoundToInt((p.lane.y-centerZ)/1.13f)).OrderBy(x=>x.Key).ToArray();
   var geometry=new PBatch();var ground=new PGround();int segments=0;
   foreach(var row in rows){
      var seq=row.OrderBy(x=>x.lane.x).ToArray();if(seq.Length<7)continue;
      int trimA=Mathf.Abs(row.Key*13+77)%3,trimB=Mathf.Abs(row.Key*31+45)%3;
      for(int i=trimA;i<seq.Length-trimB;i++){
         int k=seq[i].first;float variation=.48f+.058f*Mathf.Sin(k*.711f)+.035f*Mathf.Cos(row.Key*1.7f);
         var points=new Vector3[16];for(int n=0;n<16;n++){
            var p=original.transform.TransformPoint(v[k+n]);
            if(!ground.Surface(p.x,p.z,out var basePoint))throw new IOException("Crop point lost actual ground");
            p.y=basePoint.y+Mathf.Max(.012f,(p.y-basePoint.y)*.65f);
            points[n]=p;
         }
         for(int n=0;n<16;n+=4){Color shade=((Color)color[k+n])*variation;geometry.Quad(points[n],points[n+1],points[n+2],points[n+3],shade);}
         segments++;
      }
   }
   if(segments<120||segments>=v.Length/16)throw new IOException("Coherent field reduction invalid "+segments);
   var mesh=geometry.Finish("P3 coherent natural terraced rows");AssetDatabase.CreateAsset(mesh,folder+mesh.name+".asset");
   var g=new GameObject("P3 coherent planted field");g.transform.SetParent(original.transform.parent,false);g.AddComponent<MeshFilter>().sharedMesh=mesh;var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=rr.sharedMaterial;r.shadowCastingMode=ShadowCastingMode.Off;
   rr.enabled=false;EditorUtility.SetDirty(rr);
   File.WriteAllLines(Path.Combine(dir,"P3-crop-refinement.tsv"),new[]{$"Actual P2 field segments {v.Length/16}; retained {segments} coherent raised rows in actual parcel {coherent.Key}, removed only rendering disjoint fragments (old P2 mesh and package retained); reduced height to 65%, irregular trimmed ends and muted subtle vertex-pigment variation. {mesh.GetIndexCount(0)/3} real final triangles; original terrain and obstacles unchanged."});
   AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("P3 save failed");Debug.Log("ESTATE_P3 actual crop geometry refined "+segments);
 }

}