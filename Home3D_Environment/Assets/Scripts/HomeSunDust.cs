using UnityEngine;
using UnityEngine.Rendering;

// One world-space batch. Illumination is evaluated from the shadow map as the motes drift.
public sealed class HomeSunDust : MonoBehaviour {
    Mesh cloud;
    Material dust;
    GameObject field;
    void Start(){
        var shader=Resources.Load<Shader>("HomeSunDust");
        if(!shader)return;
        const int count=1850;
        var pos=new Vector3[count*4];
        var uv=new Vector4[count*4];
        var faces=new int[count*6];
        var rng=new System.Random(31415);
        float Rand()=>(float)rng.NextDouble();
        for(int i=0;i<count;i++){
            var center=i<1070?new Vector3(-18+Rand()*32,2.24f+Rand()*5,-11+Rand()*16):
                new Vector3(-21+Rand()*32,2.76f+Rand()*3.1f,6.5f+Rand()*21);
            float seed=Rand()*62.8f;
            float size=.017f+.036f*Mathf.Pow(Rand(),4);
            for(int j=0;j<4;j++){
                pos[i*4+j]=center;
                uv[i*4+j]=new Vector4((j%2)*2-1,(j/2)*2-1,seed,size);
            }
            int a=i*4,t=i*6;
            faces[t]=a;faces[t+1]=a+1;faces[t+2]=a+2;
            faces[t+3]=a+2;faces[t+4]=a+1;faces[t+5]=a+3;
        }
        cloud=new Mesh{name="Sunlit pollen",vertices=pos,triangles=faces};
        cloud.SetUVs(0,uv);cloud.bounds=new Bounds(new Vector3(-4,5,8),new Vector3(42,10,44));
        dust=new Material(shader);
        field=new GameObject("Light in the air"){layer=13};
        field.AddComponent<MeshFilter>().sharedMesh=cloud;
        var renderer=field.AddComponent<MeshRenderer>();
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.sharedMaterial=dust;
    }
    void OnDestroy(){
        if(field)Destroy(field);
        if(cloud)Destroy(cloud);
        if(dust)Destroy(dust);
    }
}
