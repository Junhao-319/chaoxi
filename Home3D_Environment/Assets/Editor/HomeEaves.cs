using UnityEngine;
using UnityEditor;
using Unity.Collections;
using System.Linq;
using System.Collections.Generic;
using static UnityEngine.Mathf;

public static partial class Home3DShowcaseBuilder {
    static Mesh EdgeSlate(Vector3 size,float radius){
        var half=size*.5f;
        float r=Mathf.Min(radius,.96f*Mathf.Min(half.x,half.y,half.z));
        var core=half-Vector3.one*r;
        var pos=new List<Vector3>();var normals=new List<Vector3>();
        var uv=new List<Vector2>();var tris=new List<int>();
        float Edge(int i,float extent)=>i<2?-extent+r*i:extent-r*(3-i);
        for(int a=0;a<3;a++)foreach(int side in new[]{1,-1}){
            int u=(a+1)%3,v=(a+2)%3;
            for(int j=0;j<4;j++)for(int i=0;i<4;i++){
                Vector3 p=Vector3.zero;
                p[a]=side*half[a];p[u]=side*Edge(i,half[u]);p[v]=Edge(j,half[v]);
                var center=Vector3.Max(-core,Vector3.Min(core,p));
                var n=(p-center).normalized;
                pos.Add(p=center+n*r);normals.Add(n);
                uv.Add(half[u]>half[v]?new Vector2(p[u],p[v]):new Vector2(p[v],-p[u]));
                int k=pos.Count-1;
                if(i*j>0)tris.AddRange(new[]{k-5,k-4,k,k-5,k,k-1});
            }
        }
        var mesh=new Mesh();mesh.SetVertices(pos);mesh.SetNormals(normals);mesh.SetUVs(0,uv);
        mesh.SetTriangles(tris,0);mesh.RecalculateTangents();return mesh;
    }
    static void EavesAndVerge(){
        const string label="Porch sheet metal";
        var prior=GameObject.Find(label);
        if(prior)Object.DestroyImmediate(prior);
        var root=new GameObject(label).transform;
        var parts=new List<CombineInstance>();
        void Piece(Mesh mesh,Vector3 p,Quaternion q){
            parts.Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.TRS(p,q,Vector3.one)});
        }
        void FinishBatch(string name,string surface){
            var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            mesh.CombineMeshes(parts.ToArray());
            var mat=AssetDatabase.LoadAssetAtPath<Material>(Outside+surface+".mat");
            if(name=="slates"){
                string path=NaturalDir+"Split roof slate.mat";
                var split=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!split){split=new Material(mat);AssetDatabase.CreateAsset(split,path);}
                split.CopyPropertiesFromMaterial(mat);
                split.SetFloat("_Kind",7);split.SetFloat("_Bump",.43f);
                EditorUtility.SetDirty(split);mat=split;
            }
            NaturalMesh(root,mesh,mat,"Cornice "+name).layer=0;
            foreach(var part in parts)Object.DestroyImmediate(part.mesh);
            parts.Clear();
        }
        // Half round folded gutter with a rolled leading lip, plus raised joints.
        void Bend(float x,float length,float radius,float y,float z,float arc){
            var v=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
            for(int i=0;i<=24;i++){
                float angle=arc*i/24;
                for(int s=-1;s<=1;s+=2){
                    v.Add(new Vector3(length*.5f*s,-radius*Sin(angle),radius*Cos(angle)));
                    uv.Add(new Vector2(length*s*.34f,angle*radius));
                }
                if(i==0)continue;
                int k=i*2;
                tri.AddRange(new[]{k-2,k,k-1,k-1,k,k+1});
                if(arc<4)tri.AddRange(new[]{k-2,k-1,k,k-1,k+1,k});
            }
            var m=new Mesh();m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(tri,0);
            var normals=v.Select(a=>new Vector3(0,a.y,a.z).normalized).ToList();
            m.SetNormals(normals);m.RecalculateTangents();
            Piece(m,new Vector3(x,y,z),Quaternion.identity);
        }
        Bend(-5,12.92f,.106f,5.993f,-.797f,PI);
        Bend(-5,12.934f,.014f,5.993f,-.903f,2*PI);
        for(int i=-8;i<=8;i++){
            float x=-5+.804f*i;
            Bend(x,.042f,.116f,5.993f,-.797f,PI);
            Piece(MillPanel(new Vector3(.043f,.036f,.228f),.006f),new Vector3(x,5.912f,-.694f),Quaternion.Euler(-15,0,0));
        }
        Piece(MillPanel(new Vector3(12.92f,.024f,.22f),.006f),new Vector3(-5,6.083f,-.687f),Quaternion.Euler(-18,0,0));
        FinishBatch("drip edge","Patinated copper");
        // Staggered slate courses. Each course bears on the roof and laps its neighbour.
        var slope=Quaternion.Euler(-12.7f,0,0);
        var rng=new System.Random(155);
        // Centres of individual scanned slates in the 25-course atlas, in top-down image space.
        Vector2[] centres={new(49,21),new(67,21),new(80,21),new(123,21),new(185,33),new(111,46),new(198,46),new(285,72)};
        for(int row=0;row<15;row++){
            float left=-6.417f;
            for(int tile=0;left<6.41f;tile++){
                float span=Min(6.417f-left,(tile==0&&row%2==1)?.189f:.378f);
                if(span<.018f)break;
                float jitter=(float)rng.NextDouble()-.5f;
                var stone=EdgeSlate(new Vector3(span-.004f,.029f,.431f),.004f);
                var uv=stone.uv;
                var swatch=centres[rng.Next(centres.Length)];
                var local=stone.vertices;
                for(int j=0;j<uv.Length;j++)uv[j]=new Vector2(swatch.x/320f+local[j].x*.041f,1-swatch.y/320f+local[j].z*.058f+local[j].y*.038f);
                stone.uv=uv;stone.RecalculateTangents();
                var p=new Vector3(-5+left+span*.5f,6.118f,-.593f)+slope*new Vector3(0,.023f+jitter*.005f,.155f+row*.368f+jitter*.017f);
                Piece(stone,p,Quaternion.Euler(-8.15f+jitter,0,0));
                left+=span;
            }
        }
        FinishBatch("slates","Blue slate");
        for(int sign=-1;sign<=1;sign+=2){
            var q=Quaternion.Euler(0,0,-sign*32.57f);
            var at=new Vector3(-5+sign*5.15f,11.19f,5.309f);
            Piece(MillPanel(new Vector3(12.42f,.047f,.051f),.009f),at+q*new Vector3(0,.086f,0),q);
            for(int j=0;j<14;j++){
                var p=at+q*new Vector3(-5.86f+j*.896f,-.038f,0);
                Piece(MillPanel(new Vector3(.071f,.071f,.041f),.012f),p,q);
            }
        }
        FinishBatch("bargeboard","Patinated copper");
        int adjusted=0;
        foreach(var r in Object.FindObjectsByType<MeshRenderer>()){
            foreach(var mat in r.sharedMaterials){
                if(!mat||mat.shader.name!="Universal Render Pipeline/Lit")continue;
                string path=AssetDatabase.GetAssetPath(mat);
                if(!path.StartsWith("Assets/FieldStudio/")||!path.EndsWith("/Surface.mat"))continue;
                float gloss=path.Contains("wicker")?.26f:path.Contains("book")?.36f:
                    path.Contains("chair")||path.Contains("sofa")?.45f:
                    path.Contains("wood")||path.Contains("table")||path.Contains("cabinet")||path.Contains("stool")?.54f:
                    path.Contains("tea_set")||path.Contains("ceramic")?.735f:-1;
                if(gloss<0||mat.GetFloat("_Smoothness")==gloss)continue;
                mat.SetFloat("_Smoothness",gloss);EditorUtility.SetDirty(mat);adjusted++;
            }
        }
        Debug.Log($"CRAFT adjusted={adjusted}");
        CrownVariation();
        VergeMask();
    }
    static void CrownVariation(){
        int changed=0,leafCount=0;
        var sprays=Object.FindObjectsByType<MeshFilter>().Where(f=>f.name.StartsWith("Tree sprays ")||f.name=="Farm sprays").ToDictionary(f=>f.name);
        foreach(var f in Object.FindObjectsByType<MeshFilter>()){
            if(!f.name.StartsWith("Woodlot ")&&f.name!="Garden orchards")continue;
            var original=AssetDatabase.LoadAssetAtPath<Mesh>(NaturalDir+f.name+".asset");
            if(!original)continue;
            var v=original.vertices;var colors=original.colors32;
            string id=f.name=="Garden orchards"?"Farm sprays":f.name.Replace("Woodlot ","Tree sprays ");
            var leaf=AssetDatabase.LoadAssetAtPath<Mesh>(NaturalDir+id+".asset");
            var tips=leaf?leaf.vertices:null;
            int cursor=0;
            // Trunk, central crown and smaller branch clusters have 25, 45 and 35 vertices.
            int i=0;
            while(i<v.Length){
                if(colors[i].r<=colors[i].g||i+70>v.Length)throw new System.Exception("Unexpected woodland mesh "+f.name);
                var foot=v[i];
                var center=(v[i]+v[i+1]+v[i+2]+v[i+3])*.25f;
                i+=25;
                float h=(v[i-1].y-foot.y)/.818f;
                float seed=PerlinNoise(44+foot.x*.418f,62+foot.z*.385f);
                float narrow=SmoothStep(0,1,(seed-.46f)*4.9f);
                int end=i+45;
                while(end<v.Length&&colors[end].g>colors[end].r)end+=35;
                Vector3 ShapeBranch(Vector3 p){
                    float level=Clamp01((p.y-foot.y)/h-.35f);
                    float width=1.05f-narrow*level*.53f;
                    float ripple=PerlinNoise(121+p.x*1.93f+p.y,95+p.z*1.57f)-.5f;
                    p.x=foot.x+(p.x-foot.x)*width+h*level*(seed-.5f)*.26f;
                    p.z=foot.z+(p.z-foot.z)*width;
                    p.y+=h*(ripple*.135f+level*(.34f*narrow-.09f));
                    return p;
                }
                for(int k=i;k<end;k++)v[k]=ShapeBranch(v[k]);
                center.y+=h*.14f;
                if(tips!=null&&center.sqrMagnitude<30250){
                    var crownCenter=center+Vector3.up*(h*.633f);
                    int stop=cursor+(crownCenter.sqrMagnitude<13000?26:12)*6;
                    if(stop>tips.Length)throw new System.Exception("Spray alignment "+id);
                    for(;cursor<stop;cursor++)tips[cursor]=ShapeBranch(tips[cursor]);
                }
                i=end;changed++;
            }
            if(tips!=null){
                if(cursor!=tips.Length)throw new System.Exception("Unmatched leaf sprays "+id);
                var blades=Object.Instantiate(leaf);blades.vertices=tips;blades.RecalculateBounds();
                sprays[id].sharedMesh=StoreNatural(blades,"Branch "+id);
                leafCount+=cursor/6;
            }
            var m=Object.Instantiate(original);m.vertices=v;m.RecalculateBounds();m.RecalculateNormals();
            f.sharedMesh=StoreNatural(m,"Branch "+f.name);
        }
        Debug.Log($"CRAFT crowns={changed} sprays={leafCount}");
    }
    static void VergeMask(){
        const int n=1024;
        var pixels=new byte[n*n];
        int stones=0;
        // Rasterise stone projections in the same coordinates as the grass roots.
        foreach(var f in GameObject.Find("Paddock").GetComponentsInChildren<MeshFilter>()){
            if(!f.name.EndsWith("LOD3")||f.GetComponent<Renderer>().sharedMaterial.name!="Moss setts")continue;
            using var data=MeshUtility.AcquireReadOnlyMeshData(f.sharedMesh);
            var src=data[0];
            using var inputVertices=new NativeArray<Vector3>(src.vertexCount,Allocator.Temp);
            using var ids=new NativeArray<int>(src.GetSubMesh(0).indexCount,Allocator.Temp);
            src.GetVertices(inputVertices);src.GetIndices(ids,0);
            var v=inputVertices.ToArray();
            for(int k=0;k<v.Length;k++)v[k]=f.transform.TransformPoint(v[k]);
            for(int k=0;k<ids.Length;k+=3){
                Vector3 a=v[ids[k]],b=v[ids[k+1]],c=v[ids[k+2]];
                int steps=CeilToInt(Max((a-b).magnitude,(a-c).magnitude,(b-c).magnitude)*52)+1;
                for(int i=0;i<=steps;i++)for(int j=0;j<=steps-i;j++){
                    var p=a+((b-a)*i+(c-a)*j)/steps;
                    int x=FloorToInt((p.x+18)*n/36),y=FloorToInt((p.z+32)*n/36);
                    if(x>=0&&y>=0&&x<n&&y<n)pixels[y*n+x]=255;
                }
            }
            stones++;
        }
        if(stones==0)throw new System.Exception("Paving missing");
        string path=NaturalDir+"Lane clearance.asset";
        var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(!tex){tex=new Texture2D(n,n,TextureFormat.R8,true,true){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};AssetDatabase.CreateAsset(tex,path);}
        tex.SetPixelData(pixels,0);tex.Apply();EditorUtility.SetDirty(tex);
        foreach(string name in new[]{"Bent fescue","Meadow rye"}){
            var m=AssetDatabase.LoadAssetAtPath<Material>(NaturalDir+name+".mat");
            m.SetTexture("_LaneMask",tex);EditorUtility.SetDirty(m);
        }
        Debug.Log($"CRAFT stones={stones} mask={pixels.Count(p=>p>0)}");
    }
}
