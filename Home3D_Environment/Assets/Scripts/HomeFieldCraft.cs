using UnityEngine;
using System.Linq;
using System.Collections.Generic;
using UObj=UnityEngine.Object;
public static class HomeFieldCraft{
 public static Mesh PressedShell(){var v=new List<Vector3>();var f=new List<int>();var uv=new List<Vector2>();
 // Profile follows outside, rolled rim, inner neck and cavity; top is not a solid cylinder.
 var p=new[]{new Vector2(.001f,0),new Vector2(.075f,.002f),new Vector2(.086f,.009f),new Vector2(.089f,.015f),new Vector2(.084f,.02f),new Vector2(.088f,.052f),new Vector2(.092f,.075f),new Vector2(.093f,.080f),new Vector2(.091f,.084f),new Vector2(.096f,.139f),new Vector2(.097f,.144f),new Vector2(.095f,.149f),new Vector2(.091f,.185f),new Vector2(.081f,.205f),new Vector2(.066f,.213f),new Vector2(.061f,.213f),new Vector2(.058f,.209f),new Vector2(.062f,.202f),new Vector2(.077f,.19f),new Vector2(.087f,.165f),new Vector2(.080f,.026f),new Vector2(.001f,.023f)};int N=40;
 for(int k=0;k<p.Length;k++)for(int j=0;j<=N;j++){float t=j*2*Mathf.PI/N;v.Add(new Vector3(p[k].x*Mathf.Cos(t),p[k].y,p[k].x*.83f*Mathf.Sin(t)));uv.Add(new Vector2(j/(float)N,p[k].y*4));if(k==0||j==0)continue;int i=v.Count-1;f.AddRange(new[]{i-N-2,i-1,i,i-N-2,i,i-N-1});}
 var m=new Mesh{name="Spun enamel shell · open lip and spun ribs"};m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(f,0);m.RecalculateNormals();m.RecalculateBounds();return m;}
 public static void FinishCan(HomeFieldStation field,Transform can,Transform level,Material glaze,Material brass){
 var body=can.Find("Pressed enamel body");var mouth=can.Find("Open mouth");if(body){body.localPosition=Vector3.zero;body.localScale=Vector3.one;body.GetComponent<MeshFilter>().sharedMesh=PressedShell();}if(mouth)mouth.gameObject.SetActive(false);
 glaze.SetFloat("_Metallic",.30f);glaze.SetFloat("_Smoothness",.48f);var speck=new Texture2D(64,64,TextureFormat.RGB24,true){wrapMode=TextureWrapMode.Repeat};var rng=new System.Random(172);for(int y=0;y<64;y++)for(int x=0;x<64;x++){float p=.91f+.065f*(float)rng.NextDouble()-.055f*(Mathf.PerlinNoise(x*.12f,y*.12f)-.5f);speck.SetPixel(x,y,new Color(p,p*.996f,p*.986f));}speck.Apply();glaze.mainTexture=speck;
 var rose=can.Find("Perforated brass rose");if(rose){rose.localPosition=new Vector3(.229f,.218f,0);var normal=new Vector3(.69f,.72f,0);var horiz=Vector3.forward;var up=Vector3.Cross(normal,horiz);var dot=HomeLivingRoom.Finish(new Color(.12f,.112f,.078f),.2f);
 for(int i=0;i<17;i++){float t=i*2.4f,r=.0047f*Mathf.Sqrt(i);field.Shape("Punched rose aperture",can,rose.localPosition+normal*.0115f+horiz*Mathf.Cos(t)*r+up*Mathf.Sin(t)*r,new Vector3(.0032f,.0032f,.0032f),PrimitiveType.Sphere,dot);}}
 var badge=HomeLivingRoom.Finish(new Color(.71f,.63f,.44f),.40f);var mark=HomeLivingRoom.Finish(new Color(.26f,.32f,.23f),.34f);
 field.Shape("Maker's brass oval",can,new Vector3(-.015f,.118f,-.079f),new Vector3(.062f,.040f,.004f),PrimitiveType.Sphere,badge);
 for(int i=0;i<3;i++){var at=new Vector3(-.026f+i*.010f,.109f+i*.005f,-.083f);field.Rod("Embossed leaf mark",can,at,at+new Vector3(.012f,.009f,0),.0018f,mark);}
 if(level)level.localScale=new Vector3(.109f,.002f,.082f);Batch(can,level);}
 public static void Batch(Transform root,params Transform[] keep){if(!root)return;var filters=root.GetComponentsInChildren<MeshFilter>(false).Where(f=>f.transform!=root&&f.sharedMesh&&f.sharedMesh.isReadable&&f.TryGetComponent<MeshRenderer>(out var r)&&r.enabled&&r.sharedMaterial&&f.sharedMesh.subMeshCount==1&&!keep.Any(k=>k&&(f.transform==k||f.transform.IsChildOf(k)))).ToArray();
 foreach(var g in filters.GroupBy(f=>f.GetComponent<MeshRenderer>().sharedMaterial)){var all=g.ToArray();if(all.Length<3)continue;var mesh=new Mesh{name="Joined physical detail: "+root.name};mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;var list=all.Select(f=>new CombineInstance{mesh=f.sharedMesh,transform=root.worldToLocalMatrix*f.transform.localToWorldMatrix}).ToArray();mesh.CombineMeshes(list,true,true,false);var part=HomeLivingRoom.Node("Joined · "+g.Key.name,root);part.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;part.gameObject.AddComponent<MeshRenderer>().sharedMaterial=g.Key;foreach(var f in all)f.GetComponent<MeshRenderer>().enabled=false;}}
 public static Mesh Minnow(){var v=new List<Vector3>();var c=new List<Color>();var tri=new List<int>();int N=32,sections=34;
 for(int i=0;i<=sections;i++){float u=i/(float)sections,z=.198f-.357f*u;
 float belly=Mathf.Pow(Mathf.Sin(u*Mathf.PI),.69f)*(.89f-.43f*u);float w=.058f*belly+.009f*u,h=.093f*belly+.012f*u;
 for(int j=0;j<=N;j++){float a=j*2*Mathf.PI/N,sy=Mathf.Sin(a);v.Add(new Vector3(w*Mathf.Cos(a),h*sy+(u<.3f?.005f:0),z));
 Color pigment=Color.Lerp(new Color(.83f,.79f,.65f),new Color(.32f,.40f,.31f),Mathf.SmoothStep(0,1,(sy+.58f)/1.40f));float scales=.94f+.055f*Mathf.Sin(i*2.4f+j*1.75f);if(Mathf.Abs(sy-.13f)<.15f&&u>.27f)pigment*=.83f;c.Add(pigment*scales);
 int t=v.Count-1;if(i*j>0)tri.AddRange(new[]{t-N-2,t-1,t,t-N-2,t,t-N-1});}}
 void Fin(Vector3 a,Vector3 b,Vector3 d,Color col){int n=v.Count;v.Add(a);v.Add(b);v.Add(d);c.Add(col);c.Add(col*.86f);c.Add(col*.78f);tri.AddRange(new[]{n,n+1,n+2,n+2,n+1,n});}
 Color fin=new Color(.46f,.48f,.35f);Fin(new Vector3(0,.012f,-.153f),new Vector3(0,.075f,-.232f),new Vector3(0,0,-.206f),fin);Fin(new Vector3(0,-.012f,-.153f),new Vector3(0,0,-.206f),new Vector3(0,-.062f,-.225f),fin);Fin(new Vector3(0,.011f,-.152f),new Vector3(0,0,-.206f),new Vector3(0,-.011f,-.152f),fin);
 Fin(new Vector3(0,.059f,.079f),new Vector3(0,.117f,.027f),new Vector3(0,.047f,-.079f),fin);Fin(new Vector3(0,-.038f,-.02f),new Vector3(0,-.083f,-.103f),new Vector3(0,-.025f,-.119f),fin);
 foreach(int s in new[]{-1,1}){Fin(new Vector3(s*.038f,-.007f,.078f),new Vector3(s*.089f,-.047f,.017f),new Vector3(s*.047f,-.014f,.012f),fin);
 void Disc(float size,float x,Color col){int n=v.Count;v.Add(new Vector3(s*x,.016f,.139f));c.Add(col);for(int j=0;j<=16;j++){float z=j*Mathf.PI/8;v.Add(new Vector3(s*x,.016f+Mathf.Sin(z)*size,.139f+Mathf.Cos(z)*size));c.Add(col);if(j>0)tri.AddRange(new[]{n,n+j,n+j+1,n,n+j+1,n+j});}}Disc(.0105f,.0250f,new Color(.84f,.75f,.45f));Disc(.0067f,.0262f,new Color(.11f,.12f,.1f));Disc(.0022f,.0273f,new Color(.93f,.94f,.83f));}
 var mesh=new Mesh{name="Pond crucian · scaled lateral line, forked caudal fin and iris"};mesh.SetVertices(v);mesh.SetColors(c);mesh.SetTriangles(tri,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;}
}
