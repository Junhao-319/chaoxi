using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.Collections;
using UObj=UnityEngine.Object;

public static partial class Home3DShowcaseBuilder{
 const string LDir="Assets/FieldStudio/EstateLightL/";
 sealed class LGlassRegion {public readonly List<Vector3> vertices=new();public float area;}
 static void LReflectEntry(List<string> report){
    var root=UObj.FindObjectsByType<Transform>().Single(t=>t.name.Contains("Fitted")&&t.name.EndsWith("ornate_mirror_01"));
    var renderer=root.GetComponentsInChildren<MeshRenderer>().Single(r=>r.enabled&&r.GetComponent<MeshFilter>()&&AssetDatabase.GetAssetPath(r.GetComponent<MeshFilter>().sharedMesh).Contains("/ornate_mirror_01/model.fbx"));
    var source=renderer.GetComponent<MeshFilter>().sharedMesh;
    var groups=new Dictionary<int,LGlassRegion>();
    float ratio=renderer.bounds.size.x/.486496f;
    using(var all=UnityEditor.MeshUtility.AcquireReadOnlyMeshData(source)){
      var md=all[0];using var points=new NativeArray<Vector3>(md.vertexCount,Allocator.Temp);md.GetVertices(points);
      for(int sub=0;sub<md.subMeshCount;sub++){
        using var ids=new NativeArray<int>(md.GetSubMesh(sub).indexCount,Allocator.Temp);md.GetIndices(ids,sub,true);
        for(int j=0;j<ids.Length;j+=3){
            var a=renderer.transform.TransformPoint(points[ids[j]]);var b=renderer.transform.TransformPoint(points[ids[j+1]]);var c=renderer.transform.TransformPoint(points[ids[j+2]]);
            var normal=Vector3.Cross(b-a,c-a);float area=normal.magnitude*.5f;
            if(area<1e-9f||normal.z<area*1.998f||Mathf.Max(a.z,b.z,c.z)-Mathf.Min(a.z,b.z,c.z)>.0003f)continue;
            int plane=Mathf.RoundToInt((a.z+b.z+c.z)*10000/3);
            if(!groups.TryGetValue(plane,out var region))groups[plane]=region=new LGlassRegion();
            region.vertices.Add(a);region.vertices.Add(b);region.vertices.Add(c);region.area+=area;
        }
      }
    }
    float expected=.26324925f*ratio*ratio;
    foreach(var g in groups.OrderByDescending(a=>a.Value.area).Take(8))report.Add($"Entry imported front coplanar group depth={g.Key/10000f:F4} area={g.Value.area:F5} triangles={g.Value.vertices.Count/3}");
    var chosen=groups.Values.OrderBy(g=>Mathf.Abs(g.area-expected)).FirstOrDefault();
    if(chosen==null||Mathf.Abs(chosen.area/expected-1)>.07f||chosen.vertices.Count<100)throw new IOException("Could not isolate the real imported arched glass geometry; expected m2="+expected);
    var go=new GameObject("L real silvered mirror aperture");go.layer=renderer.gameObject.layer;go.transform.SetParent(root,false);
    var v=chosen.vertices.Select(w=>go.transform.InverseTransformPoint(w+Vector3.forward*.0011f)).ToArray();
    var mesh=new Mesh(){name="Actual arched mirror front triangles"};mesh.vertices=v;mesh.triangles=Enumerable.Range(0,v.Length).ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();
    AssetDatabase.CreateAsset(mesh,LDir+"L entry actual silver aperture.asset");go.AddComponent<MeshFilter>().sharedMesh=mesh;
    var r=go.AddComponent<MeshRenderer>();r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
    var shader=Shader.Find("Home/Silvered glass");if(!shader)throw new IOException("Mirror shader missing");
    var mat=new Material(shader){name="L silvered entry glass"};AssetDatabase.CreateAsset(mat,LDir+"L silvered entry glass.mat");r.sharedMaterial=mat;
    var m=go.AddComponent<HomeVanityMirror>();m.surface=shader;m.faceNormal=Vector3.forward;
    var bath=UObj.FindObjectsByType<HomeVanityMirror>().Single(x=>x!=m);bath.faceNormal=Vector3.left;EditorUtility.SetDirty(bath);
    report.Add($"Entry silver: exact imported front triangles={v.Length/3} original expected area={expected:F5} actual={chosen.area:F5} m2; original ornate frame untouched; front shift .0011m; world bounds={r.bounds}");
 }
 static float LNoise(int k)=>Mathf.Repeat(Mathf.Sin(k*1.732f+3.57f)*5378.184f,1);
 static Mesh LLog(int variant){
    int sectors=18,rings=6;var v=new List<Vector3>();var uv=new List<Vector2>();var rind=new List<int>();var cut=new List<int>();
    float Radius(int j,int a)=>.5f*(.84f+.19f*LNoise(a+variant*240)+.07f*LNoise(j*179+a*41+variant*63)+.07f*Mathf.Sin(a*2.3f+j*.74f));
    float End(int a,int sign)=>sign*(.97f-.08f*LNoise(a*31+variant*87+(sign+1)*213));
    for(int j=0;j<rings;j++)for(int a=0;a<=sectors;a++){
       int i=a%sectors;float angle=2*Mathf.PI*i/sectors;float y=j==0?End(i,-1):j==rings-1?End(i,1):Mathf.Lerp(-.79f,.79f,(j-1)/(rings-3f));
       float radius=Radius(j,i)*(j==0||j==rings-1?.94f:1);
       v.Add(new Vector3(Mathf.Cos(angle)*radius,y,Mathf.Sin(angle)*radius));uv.Add(new Vector2(a/(float)sectors*1.5f,(y+1)*.52f));
    }
    for(int j=0;j<rings-1;j++)for(int a=0;a<sectors;a++){
       int i=j*(sectors+1)+a,k=i+sectors+1;rind.AddRange(new[]{i,k,k+1,i,k+1,i+1});
    }
    foreach(int sign in new[]{-1,1}){
       int center=v.Count;v.Add(new Vector3(.028f*(variant-1.5f),.935f*sign,.014f));uv.Add(Vector2.one*.5f);
       for(int r=1;r<=3;r++)for(int a=0;a<=sectors;a++){
         int i=a%sectors;float angle=2*Mathf.PI*i/sectors;float rr=Radius(sign<0?0:rings-1,i)*.94f*r/3f;
         float y=End(i,sign)+(r==3?0:sign*(-.018f+.022f*LNoise(i*32+r*17+variant*83)));
         v.Add(new Vector3(rr*Mathf.Cos(angle),y,rr*Mathf.Sin(angle)));uv.Add(new Vector2(.5f+rr*Mathf.Cos(angle),.5f+rr*Mathf.Sin(angle)));
       }
       for(int a=0;a<sectors;a++){
         int i=center+1+a;int next=i+1;
         if(sign<0)cut.AddRange(new[]{center,i,next});else cut.AddRange(new[]{center,next,i});
         for(int r=0;r<2;r++){
            int p=i+r*(sectors+1),q=p+sectors+1;
            if(sign<0)cut.AddRange(new[]{p,q,q+1,p,q+1,p+1});else cut.AddRange(new[]{p,q+1,q,p,p+1,q+1});
         }
       }
    }
    var m=new Mesh(){name="L irregular split kindling "+variant};m.SetVertices(v);m.SetUVs(0,uv);m.subMeshCount=2;m.SetTriangles(rind,0);m.SetTriangles(cut,1);m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();return m;
 }
 static Mesh LChunk(int seed){
    const int n=9;float[] yy={-.43f,-.29f,.08f,.34f,.48f};float[] rr={.12f,.39f,.49f,.33f,.035f};
    var v=new List<Vector3>();var uv=new List<Vector2>();var solid=new List<int>();var seam=new List<int>();
    for(int j=0;j<yy.Length;j++)for(int a=0;a<n;a++){
        float angle=2*Mathf.PI*a/n+.14f*(LNoise(seed*117+j*39+a)-.5f);float r=rr[j]*(.72f+.44f*LNoise(seed*333+j*23+a*111));
        v.Add(new Vector3(Mathf.Sin(angle)*r,yy[j]+(LNoise(seed*73+j*87+a*19)-.5f)*.13f,Mathf.Cos(angle)*r));uv.Add(new Vector2(a/(float)n,j/4f));
    }
    for(int j=0;j<yy.Length-1;j++)for(int a=0;a<n;a++){
       int i=j*n+a,k=j*n+(a+1)%n,t=i+n,u=k+n;var tris=j==1&&((a+seed)%7==0)?seam:solid;tris.AddRange(new[]{i,k,t,k,u,t});
    }
    for(int a=1;a<n-1;a++){solid.AddRange(new[]{0,a+1,a,(yy.Length-1)*n,(yy.Length-1)*n+a,(yy.Length-1)*n+a+1});}
    // Duplicate each triangle for authentic faceted fracture planes instead of smoothly shaded beads.
    var points=new List<Vector3>();var tex=new List<Vector2>();var aIds=new List<int>();var bIds=new List<int>();
    void Copy(List<int> src,List<int> ids){foreach(int i in src){ids.Add(points.Count);points.Add(v[i]);tex.Add(uv[i]);}}
    Copy(solid,aIds);Copy(seam,bIds);
    var m=new Mesh(){name="L hardwood charcoal fracture "+seed};m.SetVertices(points);m.SetUVs(0,tex);m.subMeshCount=2;m.SetTriangles(aIds,0);m.SetTriangles(bIds,1);m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();return m;
 }
 static void LHearth(List<string> report){
    var fire=GameObject.Find("FirePit");if(!fire)throw new IOException("Firepit missing");
    var objects=fire.GetComponentsInChildren<MeshRenderer>();
    var logs=objects.Where(r=>r.name=="Cylinder").OrderBy(r=>r.transform.GetSiblingIndex()).ToArray();
    var coals=objects.Where(r=>r.name=="Sphere").OrderBy(r=>r.transform.GetSiblingIndex()).ToArray();
    if(logs.Length!=4||coals.Length!=86)throw new IOException($"Fire geometry unexpected logs={logs.Length} coals={coals.Length}");
    Material Make(Material source,string label,Color c,float rough,Color? emission=null){
      var m=new Material(source){name=label};m.color=c;m.SetFloat("_Smoothness",rough);m.SetFloat("_Metallic",0);m.SetFloat("_SpecularHighlights",0);m.SetFloat("_EnvironmentReflections",0);m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
      if(emission.HasValue){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",emission.Value);}else{m.DisableKeyword("_EMISSION");m.SetColor("_EmissionColor",Color.black);}
      AssetDatabase.CreateAsset(m,LDir+label+".mat");return m;
    }
    var src=logs[0].sharedMaterial;
    var bark=Make(src,"L rough scorched bark",new Color(.27f,.205f,.154f),.12f);
    var end=Make(src,"L split hardwood end",new Color(.51f,.37f,.23f),.16f);
    var charcoal=Make(src,"L coarse hardwood carbon",new Color(.115f,.104f,.092f),.08f);
    var ashes=Make(src,"L weathered pale ash",new Color(.27f,.242f,.212f),.09f);
    var glow=Make(src,"L ember fracture",new Color(.16f,.09f,.05f),.10f,new Color(1.18f,.093f,.009f));
    for(int i=0;i<logs.Length;i++){
        var r=logs[i];var m=LLog(i);AssetDatabase.CreateAsset(m,LDir+$"L kindling {i}.asset");r.GetComponent<MeshFilter>().sharedMesh=m;r.sharedMaterials=new[]{bark,end};
        var t=r.transform;float angle=i<2?12:98;var orient=Quaternion.Euler(0,angle,0);float offset=i%2==0?-.082f:.082f;
        t.localPosition=orient*Vector3.right*offset+Vector3.up*(i<2?.105f:.212f);t.localRotation=Quaternion.Euler(90+(i%2==0?2:-2),angle,0);t.localScale=new Vector3(.129f+.012f*(i%2),.34f+.018f*i,.131f);
    }
    var chunks=new Mesh[5];for(int i=0;i<chunks.Length;i++){chunks[i]=LChunk(i+1);AssetDatabase.CreateAsset(chunks[i],LDir+$"L carbon chunk {i}.asset");}
    for(int i=0;i<coals.Length;i++){
      var r=coals[i];var t=r.transform;var p=t.localPosition;var scale=t.localScale;float f=.78f+.43f*LNoise(i*23);t.localScale=Vector3.Scale(scale,new Vector3(f,.82f+.39f*LNoise(i*11+9),.82f+.4f*LNoise(i*71+12)));t.localRotation=Quaternion.Euler(LNoise(i+31)*33,i*137.51f,LNoise(i+13)*24);r.GetComponent<MeshFilter>().sharedMesh=chunks[i%chunks.Length];
      var a=i%4==0?ashes:charcoal;var b=p.x*p.x+p.z*p.z<.1225f&&i%3!=0?glow:a;r.sharedMaterials=new[]{a,b};
    }
    foreach(var ps in fire.GetComponentsInChildren<ParticleSystem>()){
      var r=ps.GetComponent<ParticleSystemRenderer>();if(!r||!r.sharedMaterial||r.sharedMaterial.shader.name!="Home/Flame")continue;
      var m=new Material(r.sharedMaterial){name="L campfire "+ps.name};var em=ps.emission;var main=ps.main;
      switch(ps.name){
        case "Amber":m.SetFloat("_Campfire",1);m.SetColor("_Tint",new Color(5.7f,1.06f,.12f,.70f));em.rateOverTime=65;main.startSizeX=.38f;main.startSizeY=.74f;break;
        case "Core":m.SetFloat("_Campfire",1);m.SetColor("_Tint",new Color(9.6f,4.8f,1.6f,.86f));em.rateOverTime=52;main.startSizeX=.31f;main.startSizeY=.54f;break;
        case "Smoke":m.SetColor("_Tint",new Color(.39f,.36f,.33f,.035f));em.rateOverTime=12;break;
        case "Sparks":m.SetColor("_Tint",new Color(5.8f,1.32f,.18f,.79f));em.rateOverTime=27;main.startSizeX=.022f;main.startSizeY=.045f;break;
        default:continue;
      }
      AssetDatabase.CreateAsset(m,LDir+m.name+".mat");r.sharedMaterial=m;EditorUtility.SetDirty(ps);EditorUtility.SetDirty(r);
    }
    var light=fire.GetComponentInChildren<Light>();light.color=new Color(1,.63f,.30f);light.range=5.6f;light.intensity=3.5f;EditorUtility.SetDirty(light);
    var cooling=fire.AddComponent<HomeHearthEmber>();cooling.source=glow;cooling.lamp=light;
    report.Add($"Fire actual mesh replacements: four split-log meshes with independent bark/end faces; 86 irregular faceted carbon chunks (5 variants), limited hot fractures; no old geometry/interaction assets overwritten; real campfire particles and light retained.");
 }
 public static void ApplyEstateLightL(){
    string dir=InteriorReviewDirectory();var scene=EditorSceneManager.OpenScene(ScenePath);
    if(AssetDatabase.IsValidFolder(LDir.TrimEnd('/')))throw new IOException("L already exists");
    var report=new List<string>();AssetDatabase.CreateFolder("Assets/FieldStudio","EstateLightL");
    LReflectEntry(report);LHearth(report);
    File.WriteAllLines(Path.Combine(dir,"L-Changes.tsv"),report);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
    if(!EditorSceneManager.SaveScene(scene))throw new IOException("Scene save failed");
    Debug.Log("ESTATE_LIGHT_L actual surface and fire geometry complete "+report.Count);
 }
}