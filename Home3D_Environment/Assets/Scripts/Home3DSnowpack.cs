using UnityEngine;
using static UnityEngine.Mathf;

public sealed class Home3DSnowpack:MonoBehaviour {
    const int N=256;
    readonly float[] depth=new float[N*N],gain=new float[N*N],sun=new float[N*N],height=new float[N*N];
    readonly byte[] map=new byte[N*N];
    readonly Vector4[] prints=new Vector4[64];
    Vector3 last;
    int tail,trackLimit;
    Texture2D data,ground;
    float elapsed,previous,baseY;
    void Awake(){
        data=new Texture2D(N,N,TextureFormat.R8,false,true){wrapMode=TextureWrapMode.Clamp};
        var terrain=Terrain.activeTerrain;baseY=terrain.transform.position.y;
        for(int j=0;j<N;j++)for(int i=0;i<N;i++){
            int k=j*N+i;
            float x=(i+.5f)/N,z=(j+.5f)/N;
            var p=new Vector3((x-.5f)*160,2,(z-.5f)*160);
            var n=terrain.terrainData.GetInterpolatedNormal(x,z);
            height[k]=terrain.SampleHeight(p);
            float eddy=PerlinNoise(x*57,z*57);
            // Fixed, metre-scale drifts gather in lee pockets rather than making a white blanket.
            float rib=PerlinNoise(x*71+z*21,z*19-x*11);
            float lee=Clamp01(.48f+.35f*n.x-.25f*n.z+.39f*(rib-.5f));
            bool underRoof=Home3DEnvironmentController.Sheltered(new Vector3(p.x,height[k]+baseY+.23f,p.z));
            gain[k]=underRoof?0:Clamp01(n.y*n.y)*(.32f+.53f*eddy+.22f*PerlinNoise(x*14,z*14)+.39f*lee);

            sun[k]=Clamp(.55f+.36f*eddy+.29f*n.x-.12f*n.z,.22f,1.22f);
        }
        ground=new Texture2D(N,N,TextureFormat.RFloat,false,true){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        ground.SetPixelData(height,0);ground.Apply(false,true);
        Shader.SetGlobalTexture("_GlenHeight",ground);
        Shader.SetGlobalFloat("_GlenBase",terrain.transform.position.y);
        Shader.SetGlobalInt("_SnowTrackCount",0);Upload();last=transform.position;
    }
    void Upload(){
        data.LoadRawTextureData(map);data.Apply(false);
        Shader.SetGlobalTexture("_DriftMap",data);
        Shader.SetGlobalVectorArray("_Tracks",prints);
    }
    public float GroundY(Vector3 p){
        float x=Clamp((p.x+80)*1.6f-.5f,0,N-1),z=Clamp((p.z+80)*1.6f-.5f,0,N-1);
        int i=(int)x,j=(int)z,a=j*N+i,b=j*N+Min(i+1,N-1),c=Min(j+1,N-1)*N+i,d=Min(j+1,N-1)*N+Min(i+1,N-1);
        return baseY+Lerp(Lerp(height[a]+.19f*depth[a],height[b]+.19f*depth[b],x-i),Lerp(height[c]+.19f*depth[c],height[d]+.19f*depth[d],x-i),z-j);
    }
    public float DepthAt(Vector3 p){int i=Clamp((int)((p.x+80)*1.6f),0,N-1),j=Clamp((int)((p.z+80)*1.6f),0,N-1);return .19f*depth[j*N+i];}
    bool compressed;float updateAt;
    public float Collect(Vector3 p,float cubicMetres){if(cubicMetres<=0||p.x< -79||p.x>79||p.z< -79||p.z>79)return 0;int x=Clamp((int)((p.x+80)*1.6f),0,255),z=Clamp((int)((p.z+80)*1.6f),0,255),i=z*N+x;float area=.625f*.625f;float available=depth[i]*.19f*area;float taken=Min(available,cubicMetres);if(taken<=.000001f)return 0;depth[i]=Max(0,depth[i]-taken/(area*.19f));map[i]=(byte)RoundToInt(255*depth[i]);compressed=true;return taken;}
    void LateUpdate(){if(compressed&&Time.unscaledTime>=updateAt){compressed=false;updateAt=Time.unscaledTime+.08f;Upload();}}
    public bool HitsGround(Vector3 p){
        int i=Clamp((int)((p.x+80)*1.6f),0,255),j=Clamp((int)((p.z+80)*1.6f),0,255);
        return p.y<baseY+height[j*N+i]+depth[j*N+i]*.19f;
    }
    public void Step(float delta,float snowfall,float rain,float temp,float sunAmount,float mass){
        elapsed+=delta;
        if(elapsed<.23f)return;
        float dt=elapsed;elapsed=0;
        if(mass<.0001f&&previous<=0)return;
        var p=transform.position;
        if(mass>.06f&&!GetComponent<Home3DFirstPersonController>().seated&&!Home3DEnvironmentController.Sheltered(p)&&Vector3.Distance(p,last)>.51f){
            var dir=(p-last).normalized;last=p;
            float side=tail%2==0?.091f:-.091f;
            prints[tail]=new Vector4(p.x+dir.z*side,p.z-dir.x*side,Atan2(dir.x,dir.z),1);
            tail=(tail+1)%prints.Length;
            if(trackLimit<prints.Length){trackLimit++;Shader.SetGlobalInt("_SnowTrackCount",trackLimit);}
        }
        for(int k=0;k<prints.Length;k++)prints[k].w=Max(0,prints[k].w-dt*(.001f+.016f*snowfall));
        if(mass==previous){
            Shader.SetGlobalVectorArray("_Tracks",prints);
            return;
        }
        float growth=Max(0,mass-previous),loss=Max(0,previous-mass);
        float baseThaw=.59f+.24f*rain+.01f*Max(0,temp),limit=Min(1,mass*1.48f);
        bool hasTent=HomeCampCanvas.Grid(out var x0,out var x1,out var z0,out var z1);bool hasDen=HomeRabbitGarden.Grid(out var dx0,out var dx1,out var dz0,out var dz1);bool hasGlass=HomeSeedhouse.Grid(out var gx0,out var gx1,out var gz0,out var gz1);bool hasLoft=HomeOrchardLoft.Grid(out var lx0,out var lx1,out var lz0,out var lz1);for(int k=0;k<depth.Length;k++){
            float accumulation=growth*gain[k];if(hasTent&&k>=z0*N&&k<(z1+1)*N&&k%N>=x0&&k%N<=x1||hasDen&&k>=dz0*N&&k<(dz1+1)*N&&k%N>=dx0&&k%N<=dx1||hasGlass&&k>=gz0*N&&k<(gz1+1)*N&&k%N>=gx0&&k%N<=gx1&&HomeSeedhouse.DryCell(new Vector3((k%N+.5f)/1.6f-80,0,(k/N+.5f)/1.6f-80))||hasLoft&&k>=lz0*N&&k<(lz1+1)*N&&k%N>=lx0&&k%N<=lx1)accumulation=0;
            float thaw=loss*(baseThaw+sun[k]*sunAmount);
            depth[k]=Clamp(depth[k]+accumulation-thaw,0,limit);
            map[k]=(byte)RoundToInt(255*depth[k]);
        }
        previous=mass;Upload();
    }

    // Exact 16-bit local snow cells (sub-3 micrometre equivalent depth). This
    // preserves footprints and collected depressions across an actual process restart.
    public void CaptureClimate31(HomeClimateArchive31.State s){
        var bytes=new byte[N*N*2];for(int k=0;k<depth.Length;k++){ushort v=(ushort)RoundToInt(Clamp01(depth[k])*65535);bytes[k*2]=(byte)(v&255);bytes[k*2+1]=(byte)(v>>8);}
        s.drifts=System.Convert.ToBase64String(bytes);s.footprints=(Vector4[])prints.Clone();s.tail=tail;s.trackCount=trackLimit;s.pendingStep=elapsed;s.previousMass=previous;
    }
    public void RestoreClimate31(HomeClimateArchive31.State s){
        if(!HomeClimateArchive31.State.Valid(s))throw new System.InvalidOperationException("Invalid climate depth map");
        byte[] bytes=System.Convert.FromBase64String(s.drifts);for(int k=0;k<depth.Length;k++){depth[k]=(bytes[k*2]+bytes[k*2+1]*256)/65535f;map[k]=(byte)RoundToInt(depth[k]*255);}
        System.Array.Copy(s.footprints,prints,64);tail=s.tail;trackLimit=s.trackCount;previous=s.previousMass;elapsed=s.pendingStep;last=transform.position;
        Shader.SetGlobalInt("_SnowTrackCount",trackLimit);Upload();
    }

    void OnDestroy(){if(data)Destroy(data);if(ground)Destroy(ground);}
}
