using UnityEngine;
using static UnityEngine.Mathf;
using UnityEngine.Rendering;
public static partial class Home3DShowcaseBuilder {
    static Mesh spruce;
    static void Copse(Vector3 p,float h,Material m){
        if(!spruce){
            spruce=new Mesh();
            var v=new Vector3[13];var t=new int[36];v[12]=U;
            for(int i=0;i<12;i++){
                v[i]=Rad(PI*i/6)*(.28f+.04f*Sin(i*13))+U*(.08f*Cos(i*5));
                t[i*3]=12;t[i*3+1]=(i+1)%12;t[i*3+2]=i;
            }
            spruce.vertices=v;spruce.triangles=t;spruce.RecalculateNormals();
        }
        if(!batches.ContainsKey(m))batches[m]=new();
        batches[m].Add(new CombineInstance{mesh=spruce,transform=Matrix4x4.TRS(p,Quaternion.Euler(0,h*30,0),Vector3.one*h)});
    }
    static void SnowLayers(){
        var surface=new Material(Shader.Find("Home/SeasonSurface"));
        surface.SetTexture("_Powder",FieldTexture("snow_02/Diffuse"));surface.SetTexture("_Crystal",FieldTexture("snow_02/nor_gl",true));
        surface.SetTexture("_Crust",FieldTexture("snow_02/Displacement",false,true));surface.SetTexture("_Rough",FieldTexture("snow_02/Rough",false,true));
        UnityEditor.AssetDatabase.CreateAsset(surface,MatDir+"/Weather film.mat");
        var v=new System.Collections.Generic.List<Vector3>();
        var t=new System.Collections.Generic.List<int>();
        var weatherKind=new System.Collections.Generic.List<Vector2>();
        for(int z=0;z<=400;z++)for(int x=0;x<=400;x++){
            var p=Ground(x*.4f-80,z*.4f-80);
            int k=v.Count;v.Add(p);weatherKind.Add(Vector2.zero);
            if(x*z==0||Pond(p.x,p.z)<1.03f||Home3DEnvironmentController.Sheltered(p+U*2))continue;
            t.AddRange(new[]{k-402,k-1,k,k-402,k,k-401});
        }
        foreach(var mf in Object.FindObjectsByType<MeshFilter>()){
            if(!mf.transform.parent||!mf.sharedMesh||!mf.sharedMesh.isReadable)continue;
            string g=mf.transform.parent.name;
            if(!(g=="Lift roof"||g=="Paddock"||g=="Pond pavilion"||g.StartsWith("Her home")||g=="Courtyard"))continue;
            var mat=mf.GetComponent<Renderer>().sharedMaterial;
            if(g=="Lift roof"&&mat!=tile)continue;
            if(mat!=tile&&mat!=trim&&mat!=rock&&mat!=oak)continue;
            var a=mf.sharedMesh.vertices;var indices=mf.sharedMesh.triangles;
            for(int j=0;j<indices.Length;j+=3){
                Vector3 Point(int k)=>mf.transform.TransformPoint(a[indices[j+k]])-2*U;
                var b=Point(0);var c=Point(1);var d=Point(2);
                if(Vector3.Cross(c-b,d-b).normalized.y<.66f)continue;
                var p=(b+c+d)/3;
                if(mat!=tile&&Home3DEnvironmentController.Sheltered(p+U*2))continue;
                if(g=="Pond pavilion"&&mat!=tile)continue;
                int k=v.Count;v.Add(b);v.Add(c);v.Add(d);
                float slope=Vector3.Cross(c-b,d-b).normalized.y;var kind=new Vector2(mat==tile?2:1,slope);weatherKind.Add(kind);weatherKind.Add(kind);weatherKind.Add(kind);
                t.Add(k);t.Add(k+1);t.Add(k+2);
            }
        }
        var mesh=new Mesh{indexFormat=IndexFormat.UInt32};mesh.SetVertices(v);mesh.SetUVs(1,weatherKind);mesh.SetTriangles(t,0);
        SaveMesh(mesh,surface);
        var wet=new Material(Shader.Find("Home/RainFilm"));UnityEditor.AssetDatabase.CreateAsset(wet,MatDir+"/Rain sheen.mat");var rainObject=new GameObject("Rain sheen");rainObject.transform.SetParent(group.transform,false);rainObject.AddComponent<MeshFilter>().sharedMesh=mesh;rainObject.AddComponent<MeshRenderer>().sharedMaterial=wet;rainObject.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
        group.GetComponentInChildren<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
    }
    static void Valley(){
        Begin("Cottage borders");
        // Plant in drifts. Leave the middle lawn and crossing paths free.
        foreach(int s in signs){
            for(int i=0;i<24;i++){
                float z=-15+i*.69f;
                float x=PathX(z)+s*(1.17f+.17f*Sin(i*.45f));
                if(Bare(x,z)||Pond(x,z)<1.1f||Abs(z+2)<1.7f)continue;
                var p=Ground(x,z);
                for(int j=0;j<5;j++){
                    if(verts.Count>160000)FinishBeds();
                    var foot=p+Rad(j*2.4f)*R()*.24f;
                    float h=.21f+.26f*R();
                    var d=Rad(i+j)*.063f;
                    root=new Vector4(foot.x,foot.y,foot.z,h);
                    Stem(foot,U*h,d,.004f,new Color(.32f,.45f,.18f));
                    for(int k=0;k<5;k++)LeafArc(foot+U*h*.05f*k,U*.14f,Rad(k*2.4f+i)*.129f,.014f,new Color(.45f,.56f,.31f));
                    for(int k=0;k<6;k++)Bloom(foot+d+U*(h-.018f*k),U,.015f+.002f*k,Color.Lerp(new Color(.48f,.35f,.69f),new Color(.84f,.74f,.96f),R()),true,4);
                }
            }
            for(int i=0;i<8;i++){
                float x=-5+s*(3.75f+i*.39f),z=4.05f+.31f*Cos(i);
                var p=Ground(x,z);
                for(int k=0;k<4;k++){
                    if(verts.Count>160000)FinishBeds();
                    var foot=p+Rad(k*2.4f)*.22f;
                    float h=.49f+R()*.31f;
                    root=new Vector4(foot.x,foot.y,foot.z,h);
                    Stem(foot,U*h,Vector3.zero,.008f,new Color(.25f,.42f,.19f));
                    for(int j=0;j<6;j++)LeafArc(foot+U*h*.114f*j,U*.176f,Rad(j*2.4f+k)*.238f,.076f,new Color(.29f,.51f,.24f));
                    for(int j=0;j<19;j++){
                        float y=j/19f;
                        var d=Rad(j*2.4f)*Sqrt(1-y*y)+U*y;
                        Bloom(foot+U*h+d*.112f,d,.048f,Color.Lerp(s<0?new Color(.55f,.67f,.95f):new Color(.94f,.56f,.68f),Color.white,.45f*R()),false,4);
                    }
                }
            }
        }
        FinishBeds();
        var meadow=Dye("Pasture","758553");
        var hill=Dye("Heather ridge","536C61");
        var path=Dye("Chalk lane","B79C77",rock);
        var pine=Dye("Spruce","385849");
        var window=Dye("Village windows","FFC586",null,.8f);
        float Height(float x,float z){
            float r=Max(Abs(x),Abs(z));
            float n=PerlinNoise(15+x*.013f,7+z*.013f);
            return -2.2f+SmoothStep(0,1,(r-73)/21)*(3+n*12)+SmoothStep(0,1,(r-102)/70)*(7+56*PerlinNoise(42+x*.009f,z*.009f+49));
        }
        for(int iz=-4;iz<4;iz++)for(int ix=-4;ix<4;ix++){
            Begin("Valley "+ix+" "+iz);
            var mesh=new Mesh();var v=new Vector3[289];var t=new int[1536];int k=0;
            for(int j=0;j<=16;j++)for(int i=0;i<=16;i++){
                float x=ix*56+i*3.5f,z=iz*56+j*3.5f;
                int a=j*17+i;v[a]=V(x,Height(x,z),z);
                if(i*j==0)continue;
                t[k++]=a-18;t[k++]=a-1;t[k++]=a;t[k++]=a-18;t[k++]=a;t[k++]=a-17;
            }
            mesh.vertices=v;mesh.triangles=t;mesh.RecalculateNormals();
            SaveMesh(mesh,Abs(ix+.5f)+Abs(iz+.5f)>3?hill:meadow);
            group.GetComponentInChildren<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
            for(int j=0;j<32;j++){
                float x=(ix+R())*56,z=(iz+R())*56;
                if(Max(Abs(x),Abs(z))<81||Abs(z-99)<10)continue;
                var p=V(x,Height(x,z)-1,z);
                float h=3+R()*7;
                for(int l=0;l<3;l++)Copse(p+U*(h*.24f*l),h*(.85f-.16f*l),pine);
            }
        }
        Begin("Orchard lane");
        Vector3 Lane(float x){float z=99+4*Sin(x*.05f);return V(x,Height(x,z)+.05f,z);}
        for(int i=-36;i<36;i++){
            var a=Lane(i*3);var b=Lane(i*3+3);
            Shape((a+b)*.5f,V((b-a).magnitude+.19f,.17f,3.5f),path,Quaternion.FromToRotation(X,b-a));
            if(i%4!=0 || i==0 || i==12 || i==-20)continue;
            var p=a+Z*(i%8==0?7+Sin(i)*2:-8+Sin(2*i)*3)+X*Sin(i)*1.74f;p.y=Height(p.x,p.z);
            float lift=Sin(i*7)*.83f;
            p+=U*lift;
            B(p+U*.45f,7,7.3f,5,paint);
            if(i%3==0){
                B(p+V(4,.3f,.8f),3.2f,6.2f,3,rock);
                B(p+V(4,3.68f,.8f),3.85f,.3f,3.7f,tile,-12);
            }
            for(int k=1;k<=6;k++){
                float z=Mathf.Lerp(p.z,a.z,k/7f);
                B(V(p.x,Height(p.x,z)+.04f,z),1.53f,.13f,2.1f,path);
            }
            for(int k=0;k<3;k++){
                var spot=p+X*(4.6f+.23f*k)+Z*(3+k*1.81f);
                spot.y=Height(spot.x,spot.z)-.23f;
                Copse(spot,5+2*Sin(i+k),pine);
            }
            foreach(int s in signs){
                B(p+V(s*1.88f,5.03f,0),4.54f,.32f,5.95f,tile,-s*29);
                B(p+V(s*2,2.38f,-2.52f),1.15f,1.44f,.11f,window);
            }
            for(int j=0;j<8;j++)B(p+U*(4.18f+.24f*j),6.97f-.86f*j,.26f,4.94f,paint);
            B(p+V(2,5.55f,.8f),.84f,2.7f,.81f,rock);
            B(p+V(0,1,-2.51f),1.31f,2.8f,.14f,oak);
        }
        Begin("Valley end");SnowLayers();
        var probe=new GameObject("Hearth reflections").AddComponent<ReflectionProbe>();
        probe.transform.position=V(-5,5,10);probe.size=V(12,5,9);probe.boxProjection=true;
        probe.mode=ReflectionProbeMode.Realtime;probe.resolution=128;
        probe.refreshMode=ReflectionProbeRefreshMode.ViaScripting;
        probe.timeSlicingMode=ReflectionProbeTimeSlicingMode.IndividualFaces;
    }
}
