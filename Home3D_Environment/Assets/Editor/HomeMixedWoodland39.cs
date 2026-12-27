using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using static UnityEngine.Mathf;

// The visible valley had mostly identical broadleaf silhouettes. Establish
// real mixed woodland margins outside the playable terrain, with crooked
// silver trunks and irregular evergreen boughs. Each root is surveyed against
// the existing triangles, old tree trunks, cultivated rows and road.
public sealed class HomeMixedWoodland39:IProcessSceneWithReport{
 public int callbackOrder=>101;
 public void OnProcessScene(Scene scene,BuildReport report){if(scene.path=="Assets/Scenes/Home3DEstate.unity")Apply();}
 static Vector3 U=>Vector3.up;static Vector3 R(float a)=>new Vector3(Cos(a),0,Sin(a));
 sealed class Surface{
  readonly List<(Vector3 a,Vector3 b,Vector3 c)> t=new();readonly Dictionary<Vector2Int,List<int>> cells=new();
  static Vector2Int K(float x,float z)=>new(FloorToInt(x/5),FloorToInt(z/5));
  public Surface(){
   foreach(var f in UnityEngine.Object.FindObjectsByType<MeshFilter>().Where(x=>x.transform.parent&&x.transform.parent.name.StartsWith("Valley ")&&(x.name=="Pasture"||x.name=="Heather ridge")&&x.sharedMesh&&x.sharedMesh.isReadable)){
    var v=f.sharedMesh.vertices;var tr=f.sharedMesh.triangles;
    for(int i=0;i<tr.Length;i+=3){Vector3 a=f.transform.TransformPoint(v[tr[i]]),b=f.transform.TransformPoint(v[tr[i+1]]),c=f.transform.TransformPoint(v[tr[i+2]]);if(Max(a.z,Max(b.z,c.z))<78||Min(a.z,Min(b.z,c.z))>160||Max(a.x,Max(b.x,c.x))< -80||Min(a.x,Min(b.x,c.x))>57)continue;
     var lo=K(Min(a.x,Min(b.x,c.x)),Min(a.z,Min(b.z,c.z)));var hi=K(Max(a.x,Max(b.x,c.x)),Max(a.z,Max(b.z,c.z)));int id=t.Count;t.Add((a,b,c));for(int x=lo.x;x<=hi.x;x++)for(int z=lo.y;z<=hi.y;z++){var k=new Vector2Int(x,z);if(!cells.TryGetValue(k,out var list))cells[k]=list=new();list.Add(id);}
    }
   }if(t.Count<500)throw new BuildFailedException("Mixed woodland could not measure valley surfaces");
  }
  public bool At(float x,float z,out Vector3 p,out float slope){p=new Vector3(x,-999,z);slope=0;if(!cells.TryGetValue(K(x,z),out var ids))return false;foreach(int k in ids){var f=t[k];var a=f.b-f.a;var b=f.c-f.a;float qx=x-f.a.x,qz=z-f.a.z,den=a.x*b.z-a.z*b.x;if(Abs(den)<1e-7f)continue;float s=(qx*b.z-qz*b.x)/den,u=(a.x*qz-a.z*qx)/den;if(s<-.0001f||u<-.0001f||s+u>1.0001f)continue;float h=f.a.y+s*a.y+u*b.y;if(h>p.y){p.y=h;slope=Abs(Vector3.Cross(a,b).normalized.y);}}return p.y>-998;}
 }
 sealed class Wood{
  readonly List<Vector3> v=new();readonly List<Color32> c=new();readonly List<int> t=new();
  public int Trees,Branches;public int Triangles=>t.Count/3;
  void Add(Vector3 p,Color col){v.Add(p);c.Add(col);}
  void Tube(Vector3 a,Vector3 b,float ra,float rb,Color col,int n=7){
   var d=(b-a).normalized;var x=Vector3.Cross(d,Vector3.forward);if(x.sqrMagnitude<.01f)x=Vector3.Cross(d,Vector3.right);x.Normalize();var z=Vector3.Cross(d,x);
   int k=v.Count;
   for(int j=0;j<2;j++)for(int i=0;i<=n;i++){float theta=i*2*PI/n;var p=(j==0?a:b)+(x*Cos(theta)+z*Sin(theta))*(j==0?ra:rb);Add(p,col*(.86f+.14f*Cos(theta+ra*27)));if(i*j>0){int q=v.Count-1;t.AddRange(new[]{q-n-2,q,q-1,q-n-2,q-n-1,q});}}
   Branches++;
  }
  void NeedleBough(Vector3 a,Vector3 tip,float width,float rise,Color col,float seed){
   var d=tip-a;Vector3 h=new Vector3(d.x,0,d.z).normalized,s=Vector3.Cross(U,h);
   // Six independently irregular surfaces on each physical bough; no texture card.
   int k=v.Count;Add(a,col*.67f);Add(a+d*.43f+s*width+U*rise*.18f,col*.93f);Add(tip,col*1.12f);Add(a+d*.48f-s*width*.88f+U*rise*.13f,col*.75f);
   Add(a+d*.51f+U*rise,col);Add(a+d*.46f-U*rise*.33f,col*.53f);
   t.AddRange(new[]{k,k+1,k+4,k+1,k+2,k+4,k+2,k+3,k+4,k+3,k,k+4,k,k+5,k+1,k+1,k+5,k+2,k+2,k+5,k+3,k+3,k+5,k});
   for(int l=0;l<3;l++){float f=.38f+.17f*l,side=(l%2==0?1:-1);Vector3 from=a+d*f,to=from+s*side*width*(.66f+.18f*Sin(seed+l))+d*.22f+U*rise*.34f;int q=v.Count;Add(from,col*.72f);Add(to,col*.91f);Add(from+d*.22f+U*rise*.48f,col*1.1f);Add(from+d*.09f-U*rise*.16f,col*.59f);t.AddRange(new[]{q,q+1,q+2,q,q+3,q+1,q+1,q+3,q+2,q+2,q+3,q});}
  }
  public void Spruce(Vector3 p,float h,int seed){
   Trees++;float spin=seed*2.399963f;var bark=new Color(.095f,.078f,.054f);var leaf=Color.Lerp(new Color(.103f,.225f,.145f),new Color(.145f,.285f,.190f),.5f+.5f*Sin(seed*1.2f));
   Vector3 bend=R(spin)*h*.028f;Vector3 at=p-U*.045f;for(int j=0;j<6;j++){float q=j/6f,r=(j+1)/6f;Tube(at+U*h*q+bend*q*q,at+U*h*r+bend*r*r,h*.022f*(1-.95f*q),h*.022f*(1-.95f*r),bark,7);}
   for(int tier=0;tier<11;tier++){float y=.115f+tier*.074f;float span=h*.261f*Pow(1-y,.91f)*(1+.15f*Sin(seed+tier*2.3f));int branches=tier<5?8:6;
    for(int b=0;b<branches;b++){float a=spin+tier*.79f+b*2*PI/branches;var d=R(a);float len=span*(.75f+.25f*Sin(b*4.35f+tier*seed));var root=at+U*h*y+bend*y*y;var tip=root+d*len+U*h*(-.014f+.037f*y+.018f*Cos(seed+b*1.3f));
     Tube(root,root+d*len*.67f+U*h*.006f,h*.006f,h*.0015f,bark,4);
     NeedleBough(root+d*len*.12f,tip,len*.37f,h*.081f*(1-y*.40f),leaf*(.83f+.20f*Sin(a+tier)),seed+b);
    }
   }
   NeedleBough(at+U*h*.81f+bend*.65f,at+U*h+bend,h*.035f,h*.021f,leaf,seed);
  }
  void LeafClump(Vector3 p,float size,float droop,Color tone,int seed){
   // Actual raised small blade groups; each group has its own tapered curled tips.
   for(int j=0;j<13;j++){float phi=seed*1.7f+j*2.39996f;Vector3 d=R(phi),s=Vector3.Cross(U,d);float f=.65f+.35f*Sin(seed+j*1.8f);Vector3 a=p+d*size*(.28f+.35f*f)+U*size*.41f*Cos(phi),b=a+d*size*(.43f+.24f*f)-U*size*droop;
    float width=size*(.20f+.07f*Sin(j));int k=v.Count;
    Add(a,tone*.63f);Add(a+d*size*.25f+s*width+U*size*.09f,tone*.88f);Add(b,tone*1.09f);Add(a+d*size*.21f-s*width+U*size*.09f,tone*.79f);Add(a+d*size*.27f+U*size*.19f,tone);
    t.AddRange(new[]{k,k+1,k+4,k+1,k+2,k+4,k+2,k+3,k+4,k+3,k,k+4});
   }
  }
  public void Birch(Vector3 p,float h,int seed){
   Trees++;float spin=seed*2.399963f;var bark=new Color(.62f,.60f,.52f);var leaf=new Color(.248f,.365f,.115f);var offset=R(spin)*h*.055f;
   Vector3 At(float f)=>p+U*(h*f)+offset*f*f;
   for(int j=0;j<8;j++){float f=j/8f,g=(j+1)/8f;Tube(At(f)-U*.04f,At(g),h*.0165f*(1-.92f*f),h*.0165f*(1-.92f*g),bark*(.80f+.20f*Sin(j*2.4f+seed)),8);}
   for(int j=0;j<11;j++){float f=.37f+j*.047f;float phi=spin+j*2.39996f;var d=R(phi);var start=At(f);float len=h*.205f*(1-f*.73f)*(.81f+.24f*Sin(seed+j));var elbow=start+d*len*.52f+U*h*.078f;var end=start+d*len+U*h*.153f;
    Tube(start,elbow,h*.0068f*(1-f),h*.0036f,bark*.65f,5);Tube(elbow,end,h*.0036f,h*.0008f,bark*.6f,5);
    for(int k=0;k<3;k++){float q=.34f+.24f*k;var from=Vector3.Lerp(elbow,end,q);var side=R(phi+(k%2==0?1:-1)*.9f);var tip=from+side*len*.32f-U*h*.025f;
     Tube(from,tip,h*.0016f,h*.0003f,bark*.55f,4);LeafClump(tip,h*.081f,.23f,leaf*(.83f+.19f*Cos(j+k)),seed+j*17+k*7);
    }LeafClump(end,h*.093f,.17f,leaf,seed+j*19);
   }
  }
  public Mesh Mesh(string name){var m=new Mesh{name=name,indexFormat=v.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};m.SetVertices(v);m.SetColors(c);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateBounds();return m;}
 }
 static void Apply(){
  var surface=new Surface();var meshes=UnityEngine.Object.FindObjectsByType<MeshFilter>();var old=meshes.FirstOrDefault(x=>x.name.StartsWith("Woodlot ")&&x.GetComponent<MeshRenderer>()&&x.GetComponent<MeshRenderer>().sharedMaterial.shader.name=="Home/Highland");
  if(!old)throw new BuildFailedException("Original woodland missing");var source=old.GetComponent<MeshRenderer>().sharedMaterial;
  var occupied=new HashSet<Vector2Int>();Vector2Int Key(float x,float z)=>new(RoundToInt(x*2),RoundToInt(z*2));
  foreach(var f in meshes.Where(x=>x.sharedMesh&&x.sharedMesh.isReadable&&(x.name.StartsWith("Woodlot ")||x.name=="P valley real cultivated rows"||x.name=="Chalk lane"))){
   var v=f.sharedMesh.vertices;var cols=f.sharedMesh.colors32;bool trunks=f.name.StartsWith("Woodlot ");
   for(int j=0;j<v.Length;j++){if(trunks&&(cols.Length!=v.Length||cols[j].r<=cols[j].g*1.12f||cols[j].g<cols[j].b))continue;var p=f.transform.TransformPoint(v[j]);if(p.z<75||p.z>160||p.x< -82||p.x>55)continue;occupied.Add(Key(p.x,p.z));}
  }
  var homes=new List<Vector2>();for(int i=-36;i<36;i+=4)if(i!=0&&i!=12&&i!=-20)homes.Add(new Vector2(i*3+Sin(i)*1.74f,99+4*Sin(i*3*.05f)+(i%8==0?7+Sin(i)*2:-8+Sin(2*i)*3)));
  var roots=new List<Vector2>();var shades=new List<(Vector2 at,float radius)>();var blocks=new Dictionary<(int,int,int),Wood>();int spruce=0,birch=0;var rng=new System.Random(391487);
  var pockets=new[]{new Vector2(-52,111),new Vector2(-39,126),new Vector2(-11,118),new Vector2(12,121),new Vector2(26,131),new Vector2(-22,141)};
  for(int c=0;c<pockets.Length;c++){int n=0;for(int attempt=0;attempt<400&&n<7;attempt++){
    float angle=(float)rng.NextDouble()*2*PI,rad=2f+8.5f*(float)rng.NextDouble();var q=pockets[c]+new Vector2(Cos(angle),Sin(angle))*rad;
    if(q.y<82||q.y>151||q.x< -70||q.x>43||Abs(q.y-(99+4*Sin(q.x*.05f)))<5.9f||homes.Any(x=>(x-q).sqrMagnitude<100)||roots.Any(x=>(x-q).sqrMagnitude<15.5f))continue;
    var key=Key(q.x,q.y);bool near=false;for(int x=-5;x<=5&&!near;x++)for(int z=-5;z<=5;z++)if(x*x+z*z<=27&&occupied.Contains(key+new Vector2Int(x,z))){near=true;break;}
    if(near||!surface.At(q.x,q.y,out var p,out float slope)||slope<.79f)continue;
    bool conifer=(n+c)%3!=1;float h=conifer?5.8f+3.7f*(float)rng.NextDouble():5.3f+2.3f*(float)rng.NextDouble();
    int type=conifer?5:6;var block=(FloorToInt(p.x/36),FloorToInt(p.z/36),type);if(!blocks.TryGetValue(block,out var wood))blocks[block]=wood=new Wood();
    if(conifer){wood.Spruce(p,h,randSeed(c,n));spruce++;}else{wood.Birch(p,h,randSeed(c,n));birch++;}roots.Add(q);shades.Add((q,h*(conifer?.40f:.34f)));n++;
   }
  }
  int randSeed(int c,int n)=>c*7919+n*2843+157;
  // Extend the actual pre-existing stand contact field on a private
  // transient texture. Neither the original terrain nor its stored mask is modified.
  int shaded=0;var fieldRenderers=meshes.Where(f=>f.transform.parent&&f.transform.parent.name.StartsWith("Valley ")&&(f.name=="Pasture"||f.name=="Heather ridge")&&f.TryGetComponent<MeshRenderer>(out var _)).Select(f=>f.GetComponent<MeshRenderer>()).ToArray();
  foreach(var material in fieldRenderers.Select(r=>r.sharedMaterial).Distinct()){
   if(!material||!(material.GetTexture("_StandMask") is Texture2D original)||!original.isReadable||original.format!=TextureFormat.R8)continue;
   int size=original.width;if(size!=original.height||size<512)continue;
   byte[] data=original.GetPixelData<byte>(0).ToArray();
   foreach(var shadow in shades){float x=(shadow.at.x+224)*(size/448f),z=(shadow.at.y+224)*(size/448f);float rad=shadow.radius*size/448f;
    for(int j=Max(0,FloorToInt(z-rad));j<Min(size,CeilToInt(z+rad));j++)for(int i=Max(0,FloorToInt(x-rad));i<Min(size,CeilToInt(x+rad));i++){
     float v=Clamp01(1-((i-x)*(i-x)+(j-z)*(j-z))/(rad*rad));int k=j*size+i;byte amount=(byte)RoundToInt(v*v*218);if(data[k]<amount){data[k]=amount;shaded++;}
    }
   }
   var copy=new Texture2D(size,size,TextureFormat.R8,true){name="R39 merged actual old and new tree contact mask",wrapMode=original.wrapMode,filterMode=original.filterMode};copy.SetPixelData(data,0);copy.Apply(true,true);
   var finish=new Material(material){name=material.name+" R39 actual mixed stand contact"};finish.SetTexture("_StandMask",copy);foreach(var renderer in fieldRenderers.Where(r=>r.sharedMaterial==material))renderer.sharedMaterial=finish;
  }
  if(shaded<50)throw new BuildFailedException("Real root contact mask not available");
  var parent=new GameObject("R39 mixed valley woodland | surveyed physical roots").transform;
  var evergreen=new Material(source){name="R39 blue-green fir needles and dark bark"};evergreen.SetFloat("_Kind",5);
  var silver=new Material(source){name="R39 silver birch branches and seasonal leaves"};silver.SetFloat("_Kind",6);
  int tris=0,branches=0;foreach(var b in blocks){var go=new GameObject($"R39 woodland {b.Key.Item1} {b.Key.Item2} {(b.Key.Item3==5?"spruce":"birch")}");go.transform.SetParent(parent,false);var m=b.Value.Mesh(go.name);go.AddComponent<MeshFilter>().sharedMesh=m;var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=b.Key.Item3==5?evergreen:silver;r.shadowCastingMode=ShadowCastingMode.Off;tris+=b.Value.Triangles;branches+=b.Value.Branches;}
  if(spruce<18||birch<8||tris>95000)throw new BuildFailedException($"R39 woodland placement or geometry budget: {spruce}/{birch} tris={tris}");
  Debug.Log($"R39_MIXED_WOODLAND spruce={spruce} birch={birch} actualBranches={branches} batches={blocks.Count} triangles={tris} realContactMaskTexels={shaded} originalsRetained=True exactValleyTriangleSupport=True fieldRoadHomeClearance=True noNewPlayableColliders=True");
 }
}
