using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using static UnityEngine.Mathf;
public static partial class Home3DShowcaseBuilder{
    public static void RefreshWatershed(){
        var scene=EditorSceneManager.OpenScene(ScenePath);
        var ridge=GameObject.Find("Beyond the valley").GetComponent<MeshFilter>();
        const int steps=1536,rows=83;
        var verts=new Vector3[(steps+1)*rows];
        var tris=new int[steps*(rows-1)*6];int k=0;
        float Noise(Vector3 v,float scale)=>PerlinNoise(47.216f+v.x*scale,67.32f+v.z*scale);
        float Crest(Vector3 v,float scale)=>1-Abs(Noise(v,scale)*2-1);
        for(int i=0;i<steps;i++){
            float angle=i*2*PI/steps;
            var dir=Rad(angle);
            float shoulders=Noise(dir*231,.016f);
            float high=Noise(dir*276,.019f);
            float pass=SmoothStep(0,1,(shoulders-.13f)*1.67f);
            float peak=217+18*shoulders;
            for(int j=0;j<rows;j++){
                float radius=181+j*2.08f;
                var p=dir*radius;
                var q=dir*(215+.42f*(radius-215));
                q+=Rad(angle+PI*.5f)*(Noise(p,.027f)-.5f)*6;
                float channel=Pow(Crest(q,.065f),2);
                float shard=Crest(q,.151f)+.43f*Crest(p,.298f);
                float toe=SmoothStep(0,1,(radius-181)/23);
                float first=SmoothStep(0,1,(radius-181)/(peak-181))*(1-SmoothStep(0,1,(radius-peak)/39));
                float second=SmoothStep(0,1,(radius-229)/62);
                float h=toe*(20+Noise(p,.031f)*13)+first*(21+pass*22+8*channel+shard*4)
                        +second*(30+32*high+17*Crest(p,.034f)+7*channel+4*shard);
                verts[j*steps+i]=p+Vector3.up*(h-4);
                if(j==0)continue;
                int a=(j-1)*steps+i,b=(j-1)*steps+(i+1)%steps;
                tris[k++]=a;tris[k++]=b;tris[k++]=a+steps;
                tris[k++]=b;tris[k++]=b+steps;tris[k++]=a+steps;
            }
        }
        // Soften knife edges along the contour while retaining the broad saddles.
        var scratch=new float[steps];
        for(int j=0;j<rows;j++){
            int a=j*steps;
            for(int i=0;i<steps;i++){
                float y=0;
                for(int t=-5;t<=5;t++)y+=verts[a+(i+t+steps)%steps].y*(6-Abs(t));
                scratch[i]=y/36;
            }
            for(int i=0;i<steps;i++)verts[a+i].y=Lerp(verts[a+i].y,scratch[i],.82f);
        }
        var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32,vertices=verts,triangles=tris};
        mesh.RecalculateNormals();mesh.RecalculateBounds();
        ridge.sharedMesh=StoreNatural(mesh,"Watershed cirques");
        Debug.Log($"RIDGE triangles={k/3} range={ridge.sharedMesh.bounds}");
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("Ridge save failed");
        BuildWindowsPlayer();
    }
}
